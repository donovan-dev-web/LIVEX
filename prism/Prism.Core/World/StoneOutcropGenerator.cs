namespace Prism.Core.World;

/// <summary>
/// Affleurement de pierre par zone d'apparition (REV-43, 11 décembre 2026).
/// </summary>
/// <remarks>
/// <para>
/// Pourquoi : la table des gisements (`PrismResourceSites.Build`) ne lit que les
/// <b>surcharges</b> non aériennes du monde. La pierre du sous-sol n'en est jamais une, donc
/// elle n'est jamais un gisement, donc jamais une source perçable — la récolte de pierre
/// rendait `source_not_found` dans tous les cas, mesuré sur 85 dispatches le 11 décembre.
/// </para>
/// <para>
/// L'affleurement pose donc de la <b>vraie pierre en surcharge</b>, à l'altitude des pieds,
/// pour qu'elle remplisse deux conditions à la fois :
/// </para>
/// <list type="bullet">
/// <item>la règle des gisements : un bloc est un gisement si une colonne voisine a ses
/// pieds à son niveau (`feetZ == block.Z`) ;</item>
/// <item>la règle de récolte : l'agent agit sur un bloc à Manhattan ≤ 1, altitude
/// comprise, donc il doit pouvoir se tenir sur une case de côté <b>au même niveau</b>.</item>
/// </list>
/// <para>
/// Géométrie choisie : seize blocs <b>isolés</b>, à pas de 2 dans un carré de 7 × 7, à plat
/// sur le sol. Chaque bloc a ses quatre côtés libres, donc il est perçu et récoltable comme
/// une veine de minerai exposée. Une plaque pleine a été essayée le 11 décembre : ses blocs
/// de bord sont entourés de pierre sur trois côtés et la récolte rendait `not_perceived`.
/// Seize blocs parce que cent agents se disputent la même zone d'apparition et que l'étape
/// du plan demande deux pierres.
/// </para>
/// </remarks>
public sealed record StoneOutcropConfig(
    int SearchRadius = StoneOutcropGenerator.DefaultSearchRadius,
    int MinimumDistanceFromSite = StoneOutcropGenerator.DefaultMinimumDistance)
{
    /// <summary>Rayon de recherche autour de la zone d'apparition, en blocs.</summary>
    public int SearchRadius { get; } = SearchRadius;

    /// <summary>Distance minimale de la zone d'apparition, pour ne pas la bloquer.</summary>
    public int MinimumDistanceFromSite { get; } = MinimumDistanceFromSite;

    /// <summary>Vérifie les bornes ; refuse une recherche qui ne peut rien trouver.</summary>
    public void Validate()
    {
        if (SearchRadius < 3 || SearchRadius > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(SearchRadius), "Stone outcrop search radius must be between 3 and 32 blocks.");
        }

        // L'emprise fait 2 × HalfSide + 1 cases de large : une distance plus courte laisserait
        // l'affleurement recouvrir la case d'apparition, et l'agent naîtrait dans la pierre.
        if (MinimumDistanceFromSite < StoneOutcropGenerator.HalfSide + 1 || MinimumDistanceFromSite > SearchRadius)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MinimumDistanceFromSite),
                "Stone outcrop minimum distance must be at least 2 and not greater than the search radius.");
        }
    }
}

public static class StoneOutcropGenerator
{
    /// <summary>Rayon par défaut : douze blocs autour de la zone d'apparition.</summary>
    public const int DefaultSearchRadius = 12;

    /// <summary>
    /// Distance minimale par défaut : quatre blocs, soit un de plus que le demi-côté, pour que
    /// l'emprise ne recouvre jamais la case d'apparition.
    /// </summary>
    public const int DefaultMinimumDistance = 4;

    /// <summary>Demi-côté de l'emprise : 3, donc un carré de 7 × 7 cases.</summary>
    public const int HalfSide = 3;

    /// <summary>
    /// Pas entre deux blocs : 2, donc chaque bloc est <b>isolé</b>, avec ses quatre côtés
    /// libres. Mesuré le 11 décembre : une plaque pleine de 5 × 5 laissait les blocs du
    /// bord entourés de pierre sur trois côtés, et la récolte rendait `not_perceived`
    /// (23 refus, un seul bloc miné). Un bloc isolé a la même géométrie qu'une veine de
    /// minerai exposée, celle qui était perçue 59 fois sur 59 par la sonde.
    /// </summary>
    public const int Spacing = 2;

    /// <summary>Blocs posés par affleurement (seize blocs isolés, 4 × 4).</summary>
    public const int BlocksPerOutcrop = 16;

    /// <summary>
    /// Pose un affleurement près de chaque zone d'apparition, dans l'ordre canonique.
    /// </summary>
    /// <returns>Nombre de blocs de pierre posés.</returns>
    public static int Place(
        WorldGrid world,
        IReadOnlyList<BlockCoordinate> sites,
        ushort stoneMaterialId,
        WorldResourceMaterials materials,
        StoneOutcropConfig config)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(sites);
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(config);
        config.Validate();
        if (sites.Count == 0)
        {
            return 0;
        }

        (int Dx, int Dy, int Distance)[] offsets = BuildOffsets(config);
        var placed = 0;
        foreach (BlockCoordinate site in sites)
        {
            foreach ((int dx, int dy, _) in offsets)
            {
                if (TryPlace(world, site.X + dx, site.Y + dy, stoneMaterialId, materials))
                {
                    placed += BlocksPerOutcrop;
                    break;
                }
            }
        }

        return placed;
    }

    private static (int Dx, int Dy, int Distance)[] BuildOffsets(StoneOutcropConfig config)
    {
        var offsets = new List<(int Dx, int Dy, int Distance)>();
        for (var dy = -config.SearchRadius; dy <= config.SearchRadius; dy++)
        {
            for (var dx = -config.SearchRadius; dx <= config.SearchRadius; dx++)
            {
                // Distance de Chebyshev, pas de Manhattan : l'emprise est un carré. Un centre
                // à (3, 3) est à Manhattan 6 mais son carré de 7 × 7 recouvre la case
                // d'apparition — mesuré le 11 décembre : l'agent naissait dans la pierre et ne
                // bougeait plus (quatre campagnes dorées rendaient la même empreinte vide).
                int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
                if (distance < config.MinimumDistanceFromSite || distance > config.SearchRadius)
                {
                    continue;
                }

                offsets.Add((dx, dy, distance));
            }
        }

        offsets.Sort(static (left, right) =>
        {
            var comparison = left.Distance.CompareTo(right.Distance);
            if (comparison != 0)
            {
                return comparison;
            }

            comparison = left.Dy.CompareTo(right.Dy);
            return comparison != 0 ? comparison : left.Dx.CompareTo(right.Dx);
        });
        return offsets.ToArray();
    }

    /// <summary>
    /// Pose la croix au centre demandé, si le carré de 3 × 3 est plat, sec et vide.
    /// </summary>
    private static bool TryPlace(
        WorldGrid world,
        int centerX,
        int centerY,
        ushort stoneMaterialId,
        WorldResourceMaterials materials)
    {
        if (!world.TryGetSurfaceColumn(centerX, centerY, out SurfaceColumn center))
        {
            return false;
        }

        int feetZ = center.SurfaceZ + 1;
        if (feetZ + 2 >= world.VerticalSize)
        {
            return false;
        }

        int surfaceZ = center.SurfaceZ;
        for (var dy = -HalfSide; dy <= HalfSide; dy++)
        for (var dx = -HalfSide; dx <= HalfSide; dx++)
        {
            if (!world.TryGetSurfaceColumn(centerX + dx, centerY + dy, out SurfaceColumn column))
            {
                return false;
            }

            // Le sol doit être plat : une pente changerait l'altitude des pieds d'un bras,
            // et le gisement ne serait plus à portée (Manhattan ≤ 1, altitude comprise).
            if (column.SurfaceZ != surfaceZ || column.MaterialId != materials.Farmland)
            {
                return false;
            }

            // Rien à déplacer : ni eau, ni arbre, ni minerai, ni construction sur les cases
            // que l'affleurement va occuper, ni juste au-dessus de sa tête.
            for (var z = feetZ; z <= feetZ + 1; z++)
            {
                if (world.TryGetBlockOverride(new BlockCoordinate(centerX + dx, centerY + dy, z), out var block) &&
                    !block.IsAir)
                {
                    return false;
                }
            }
        }

        var stone = new BlockOverride(stoneMaterialId, 0, IsAir: false);
        for (var dy = -HalfSide; dy <= HalfSide; dy += Spacing)
        {
            for (var dx = -HalfSide; dx <= HalfSide; dx += Spacing)
            {
                world.SetBlockOverride(new BlockCoordinate(centerX + dx, centerY + dy, feetZ), stone);
            }
        }

        return true;
    }
}
