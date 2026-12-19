// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;
using Simulation.Core.World;

namespace Simulation.Console.Integration;

/// <summary>
/// Gisements du monde PRISM (P9) : un bloc ressource déclaré par l'instantané de
/// monde, sa <b>case d'approche</b> praticable et un libellé canonique.
/// </summary>
/// <remarks>
/// <para>
/// Pourquoi une case d'approche : un agent PRISM ne peut pas se tenir <b>dans</b>
/// un bloc ressource (<c>MovementGraph.CanStandAt</c> exige un plancher solide et
/// deux blocs libres ; l'eau n'est pas solide). La cible d'un déplacement est
/// donc la case praticable voisine, pas le bloc lui-même.
/// </para>
/// <para>
/// La case d'approche est un voisin latéral dont les pieds sont à <b>un niveau</b>
/// du bloc : <c>ConsumptionSystem.DrinkFromSource</c> exige
/// <c>BlockActionSystem.IsAdjacent</c>, un cube 3×3×3 centré sur les pieds
/// (dz de −1 à +1). C'est exactement la rive naturelle du pack minimal : le bloc
/// d'eau affleure au niveau marin et la colonne d'herbe voisine a ses pieds un
/// niveau au-dessus (son bloc de surface partage sa face avec l'eau). Exiger
/// l'égalité stricte d'altitude écartait donc toute la mer et les lacs : mesuré
/// 0 gisement buvable avant la règle, 201 après, sur le même monde (REV-76,
/// 12 décembre 2026). Un voisin
/// à plus d'un niveau — une nappe enterrée sous un plateau — reste refusé :
/// <c>Consommer</c> échouerait en <c>not_adjacent</c>. Un bloc sans rive
/// praticable à sa portée n'est donc <b>pas</b> un gisement : une cible
/// inatteignable n'est pas une cible.
/// </para>
/// <para>
/// REV-91 (13 décembre 2026) : le <b>point publié</b> d'un gisement est sa case
/// d'approche — la seule case dont le monde garantit qu'elle est dans le cube 3×3×3 de
/// la consommation (pieds à un niveau du bloc). La croyance « au contact » est
/// l'égalité de case avec ce point, et la marche le vise : plus de rayon de 2 blocs
/// autour d'un point, qui croyait au contact depuis une case où le monde refuse.
/// </para>
/// <para>
/// Le libellé suit la convention des gisements SYNE
/// (<c>resource-&lt;kind&gt;-&lt;n&gt;</c>) : <c>KnowledgeBuilder.KindFromLabel</c> en
/// déduit le <see cref="ResourceKind"/> sans table supplémentaire, et la
/// croyance correspondante est <c>node-resource-water-3</c>. Seule l'eau porte
/// en plus un <see cref="Site.Source"/> (le bloc buvable visé par
/// <c>Consommer</c>) : le bois et le minerai ne sont que des repères de
/// déplacement (aucun désir moteur ne les consomme encore).
/// </para>
/// </remarks>
public sealed class PrismResourceSites
{
    /// <summary>
    /// Un gisement : libellé, nature, case d'approche et — pour l'eau — le bloc
    /// buvable visé par une commande <c>Consommer</c>.
    /// </summary>
    public readonly record struct Site(
        string Label,
        ResourceKind Kind,
        PrismBlockPosition Block,
        PrismBlockPosition Approach,
        PrismBlockPosition? Source,
        IReadOnlySet<string> DropItems);

    private static readonly IReadOnlySet<string> NoDrops = new HashSet<string>(StringComparer.Ordinal);

    private static readonly (int Dx, int Dy)[] Neighbourhood =
    [
        (0, -1),
        (-1, 0),
        (1, 0),
        (0, 1),
    ];

    /// <summary>
    /// Voisinage d'exposition d'un bloc ressource (REV-43, 10 décembre 2026).
    /// </summary>
    /// <remarks>
    /// Les huit cases du même niveau ont été essayées le 10 décembre 2026 : elles portent le
    /// pack minimal de 35 à 45 gisements minéraux. La règle est refusée parce qu'elle est
    /// <b>fausse</b> : l'exécution exige une adjacence de Manhattan ≤ 1 (une case de côté),
    /// donc une case en diagonale est à distance 2 et la récolte rendrait `not_adjacent`. Un
    /// gisement qu'on peut nommer mais pas exploiter n'est pas un gisement, et la même règle
    /// aurait fait compter une eau entièrement ceinturée de pierre (`Build_SkipsWater…`).
    /// Le voisinage reste donc latéral, et l'exposition relève de la perception, pas d'ici.
    /// </remarks>
    private static readonly (int Dx, int Dy)[] ExposureNeighbourhood =
    [
        (0, -1),
        (-1, 0),
        (1, 0),
        (0, 1),
    ];

    private readonly Dictionary<(int X, int Y, int Z), Site> _byBlock;
    private readonly Dictionary<string, Site> _byLabel;
    private readonly List<ResourceNode> _nodes;

    private PrismResourceSites(
        Dictionary<(int X, int Y, int Z), Site> byBlock,
        Dictionary<string, Site> byLabel,
        List<ResourceNode> nodes)
    {
        _byBlock = byBlock;
        _byLabel = byLabel;
        _nodes = nodes;
        DrinkableCount = nodes.Count(node => node.Kind == ResourceKind.Water);
    }

    /// <summary>Aucun gisement connu (contenu absent ou monde sans ressource atteignable).</summary>
    public static PrismResourceSites Empty { get; } = new([], new(StringComparer.Ordinal), []);

    /// <summary>Gisements exposés au monde SYNE, dans l'ordre canonique.</summary>
    public IReadOnlyList<ResourceNode> Nodes => _nodes;

    public int Count => _nodes.Count;

    /// <summary>Nombre de gisements buvables (seuls à porter une cible <c>Consommer</c>).</summary>
    public int DrinkableCount { get; private set; }

    /// <summary>Nombre de gisements d'une famille (compteur de diagnostic, REV-43).</summary>
    public int CountOf(ResourceKind kind) => _nodes.Count(node => node.Kind == kind);

    /// <summary>
    /// Construit les gisements d'un monde : pour chaque bloc ressource, la
    /// première case praticable du voisinage (nord, ouest, est, sud) dont les
    /// pieds sont <b>à un niveau du bloc</b> (dz de −1 à +1, règle d'adjacence de
    /// PRISM). Un bloc sans un tel voisin est ignoré ; une colonne ne produit
    /// qu'un gisement par nature (une forêt ne crée pas un gisement par feuille).
    /// </summary>
    public static PrismResourceSites Build(
        PrismWorldGrid grid,
        IReadOnlyDictionary<ushort, ResourceKind> materialKinds,
        IReadOnlyDictionary<ushort, IReadOnlySet<string>>? dropItemsByMaterial = null)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(materialKinds);
        if (materialKinds.Count == 0)
        {
            return Empty;
        }

        var byBlock = new Dictionary<(int X, int Y, int Z), Site>();
        var byLabel = new Dictionary<string, Site>(StringComparer.Ordinal);
        var nodes = new List<ResourceNode>();
        var claimedColumns = new HashSet<(int X, int Y, ResourceKind)>();
        var countsByKind = new Dictionary<ResourceKind, int>();
        // REV-43 (11 décembre 2026) : une case d'approche ne sert qu'à un bloc. Sans ce
        // contrôle, deux blocs distants de 2 revendiquaient la même case (« premier voisin
        // praticable »), et douze agents s'entassaient sur une case qui ne dessert que deux
        // blocs. Mesuré : 26 dispatches de pierre sur 6 cases, dont 12 sur (104,71,35).
        var claimedApproach = new HashSet<(int X, int Y, int Z)>();

        foreach (PrismBlockCell block in grid.Blocks
                     .OrderBy(block => block.Y)
                     .ThenBy(block => block.X)
                     .ThenBy(block => block.Z))
        {
            // REV-81 : une colonne n'est « prise » que lorsqu'elle a produit un gisement
            // **atteignable**. La réclamer d'avance condamnait les colonnes d'eau : le
            // premier bloc de la colonne dans l'ordre (Y, X, Z) est le plus profond, donc
            // le plus éloigné de la rive, et son refus brûlait la colonne entière — la
            // surface, elle buvable, ne pouvait plus revendiquer. Mesuré graine 7 :
            // 4 957 blocs d'eau, 1 320 avec un voisin praticable, 713 à |dz| ≤ 1, mais
            // 262 gisements buvables seulement ; après, 713.
            if (!materialKinds.TryGetValue(block.MaterialId, out ResourceKind kind) ||
                claimedColumns.Contains((block.X, block.Y, kind)))
            {
                continue;
            }

            PrismBlockPosition? approach = null;
            PrismBlockPosition? shareable = null;
            foreach ((int dx, int dy) in ExposureNeighbourhood)
            {
                int x = block.X + dx;
                int y = block.Y + dy;
                if (grid.TryFeetZ(x, y, out int feetZ) && Math.Abs(feetZ - block.Z) <= 1)
                {
                    var candidate = new PrismBlockPosition(x, y, feetZ);
                    // Repli : si toutes les cases voisines sont déjà revendiquées, mieux
                    // vaut partager une case que perdre le bloc.
                    shareable ??= candidate;
                    if (claimedApproach.Add((x, y, feetZ)))
                    {
                        approach = candidate;
                        break;
                    }
                }
            }

            approach ??= shareable;
            if (approach is not { } cell)
            {
                continue;
            }

            // Le gisement existe : la colonne est désormais servie pour cette nature.
            if (!claimedColumns.Add((block.X, block.Y, kind)))
            {
                continue;
            }

            int ordinal = countsByKind.GetValueOrDefault(kind) + 1;
            countsByKind[kind] = ordinal;
            string label = string.Concat(
                "resource-",
                ResourceNodePlacement.KindName(kind),
                "-",
                ordinal.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var source = new PrismBlockPosition(block.X, block.Y, block.Z);
            // REV-43 (11 décembre 2026) : les produits du bloc, pour qu'une demande d'objet
            // (« stone ») ne parte plus vers une veine qui produit autre chose.
            IReadOnlySet<string> drops = dropItemsByMaterial is not null &&
                                         dropItemsByMaterial.TryGetValue(block.MaterialId, out IReadOnlySet<string>? produced)
                ? produced
                : NoDrops;
            var site = new Site(
                label,
                kind,
                new PrismBlockPosition(block.X, block.Y, block.Z),
                cell,
                kind == ResourceKind.Water ? source : null,
                drops);
            byBlock[(block.X, block.Y, block.Z)] = site;
            byLabel[label] = site;
            nodes.Add(new ResourceNode(
                label,
                kind,
                // REV-91 : la case de contact (la rive praticable), pas le bloc :
                // c'est la seule case du cube que le monde garantit.
                WorldSpace.CellCenter(cell.X, cell.Y),
                amount: 1.0,
                capacity: 1.0,
                regenerationRate: 0.0));
        }

        return nodes.Count == 0 ? Empty : new PrismResourceSites(byBlock, byLabel, nodes);
    }

    /// <summary>
    /// Gisement connu le plus proche d'une famille de ressources : la case
    /// d'approche à viser par un déplacement, ou <c>false</c> si aucun gisement de
    /// cette famille n'existe. Départage canonique (distance, puis libellé) pour
    /// que deux exécutions choisissent le même.
    /// </summary>
    /// <remarks>
    /// Sert la prospection : quand l'hôte refuse une récolte <c>source_not_found</c>,
    /// l'agent ne perçoit aucune source. Un gisement connu lui donne une direction
    /// honnête — un lieu qu'il sait atteindre, pas une matière devinée.
    /// </remarks>
    public bool TryNearest(ResourceKind kind, int fromX, int fromY, out PrismBlockPosition approach) =>
        TryNearestMatching(kind, fromX, fromY, static _ => true, out approach);

    /// <summary>Gisement le plus proche d'une famille, restreint par un prédicat.</summary>
    private bool TryNearestMatching(
        ResourceKind kind,
        int fromX,
        int fromY,
        Func<Site, bool> predicate,
        out PrismBlockPosition approach,
        Func<Site, long>? contentionPenalty = null)
    {
        approach = default;
        bool found = false;
        long best = long.MaxValue;
        string bestLabel = string.Empty;
        foreach (ResourceNode node in _nodes)
        {
            if (node.Kind != kind ||
                !_byLabel.TryGetValue(node.Id, out Site site) ||
                !predicate(site))
            {
                continue;
            }

            long dx = site.Approach.X - fromX;
            long dy = site.Approach.Y - fromY;
            long distance = (dx * dx) + (dy * dy);
            // REV-61 : le coût de contention s'ajoute au score de la cible, dans la même unité
            // (distance au carré × 1000). À pénalité nulle le score est la distance d'avant à
            // l'échelle près : l'ordre des cibles ne bouge pas.
            long score = distance * ContentionCost.Scale +
                         (contentionPenalty is null ? 0L : contentionPenalty(site));
            if (score < best ||
                score == best && string.CompareOrdinal(site.Label, bestLabel) < 0)
            {
                best = score;
                bestLabel = site.Label;
                approach = site.Approach;
                found = true;
            }
        }

        return found;
    }

    /// <summary>
    /// Gisement connu le plus proche d'une famille <b>qui produit réellement cet objet</b>
    /// (REV-43, 11 décembre 2026).
    /// </summary>
    /// <remarks>
    /// La famille <see cref="ResourceKind.Mineral"/> range la pierre et les minerais sous le
    /// même nom : sans ce filtre, une demande de <c>stone</c> envoyait l'agent vers la veine
    /// de charbon la plus proche, où il n'y a pas de pierre à prélever. Le repli sur la
    /// famille garde le comportement d'avant quand aucun gisement ne produit l'objet demandé.
    /// </remarks>
    public bool TryNearestForItem(
        string item,
        ResourceKind kind,
        int fromX,
        int fromY,
        out PrismBlockPosition approach,
        Func<PrismBlockPosition, bool>? allow = null,
        Func<Site, long>? contentionPenalty = null,
        Func<PrismBlockPosition, bool>? reject = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(item);
        // REV-43 (11 décembre 2026) : `allow` sert à écarter, POUR UN AGENT ET POUR UN TEMPS
        // BORNÉ, la seule case d'approche qui vient d'échouer. Le repli sur la recherche sans
        // filtre garantit qu'une exclusion n'est jamais définitive : si toutes les cases sont
        // écartées, la plus proche revient.
        // REV-133 : `reject` est un filtre DUR, appliqué aussi aux replis : il porte la
        // connaissance d'atteignabilité (REV-131). Une case hors de la composante de marche
        // de l'agent n'est pas une source : elle ne revient pas par un repli. S'il n'existe
        // aucune source atteignable, la recherche rend `false` — aucune cible inventée.
        bool Allowed(PrismBlockPosition cell) => reject is null || !reject(cell);
        if (TryNearestMatching(
                kind,
                fromX,
                fromY,
                site => site.DropItems.Contains(item) &&
                        (allow is null || allow(site.Approach)) &&
                        Allowed(site.Approach),
                out approach,
                contentionPenalty))
        {
            return true;
        }

        if (allow is not null &&
            TryNearestMatching(
                kind,
                fromX,
                fromY,
                site => site.DropItems.Contains(item) && Allowed(site.Approach),
                out approach,
                contentionPenalty))
        {
            return true;
        }

        return TryNearestMatching(
            kind,
            fromX,
            fromY,
            site => Allowed(site.Approach),
            out approach,
            contentionPenalty);
    }

    /// <summary>
    /// Décrit un bloc ressource perçu : libellé du gisement et position de sa
    /// <b>case de contact</b> (la rive praticable, REV-91) — le point que la
    /// cognition porte et la destination de la marche.
    /// </summary>
    public bool TryDescribe(int x, int y, int z, out string label, out Position approach)
    {
        if (_byBlock.TryGetValue((x, y, z), out Site site))
        {
            label = site.Label;
            approach = WorldSpace.CellCenter(site.Approach.X, site.Approach.Y);
            return true;
        }

        label = string.Empty;
        approach = default;
        return false;
    }

    /// <summary>
    /// Retire un gisement épuisé par son libellé : le bloc n'est plus proposé comme
    /// indice après un prélèvement réussi. Rend <c>true</c> si le site existait.
    /// </summary>
    public bool Remove(string label)
    {
        if (string.IsNullOrEmpty(label) ||
            !_byLabel.Remove(label, out Site site))
        {
            return false;
        }

        _byBlock.Remove((site.Block.X, site.Block.Y, site.Block.Z));
        _nodes.RemoveAll(node => string.Equals(node.Id, label, StringComparison.Ordinal));
        if (site.Kind == ResourceKind.Water)
        {
            DrinkableCount = Math.Max(0, DrinkableCount - 1);
        }

        return true;
    }

    /// <summary>Retire les sites dont la case d'approche vient d'être épuisée.</summary>
    public int RemoveByApproach(PrismBlockPosition approach)
    {
        string[] labels = _byLabel
            .Where(pair => pair.Value.Approach == approach)
            .Select(static pair => pair.Key)
            .OrderBy(static label => label, StringComparer.Ordinal)
            .ToArray();
        int removed = 0;
        foreach (string label in labels)
        {
            if (Remove(label))
            {
                removed++;
            }
        }

        return removed;
    }

    /// <summary>
    /// Bloc à viser par une commande <c>Consommer</c> pour ce gisement. Faux pour
    /// un gisement non buvable : il n'y a rien à consommer dans une forêt.
    /// </summary>
    public bool TrySource(string label, out PrismBlockPosition source)
    {
        if (!string.IsNullOrEmpty(label) &&
            _byLabel.TryGetValue(label, out Site site) &&
            site.Source is { } block)
        {
            source = block;
            return true;
        }

        source = default;
        return false;
    }
}
