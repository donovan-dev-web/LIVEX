// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Text.Json;
using Prism.Contracts;
using Simulation.Core.Cognition;
using Simulation.Core.World;

namespace Simulation.Console.Integration;

/// <summary>Coordonnée de bloc PRISM (ADR-013 : 1 bloc = 1 m = 1 unité SYNE).</summary>
public readonly record struct PrismBlockPosition(int X, int Y, int Z);

/// <summary>
/// Ce que le pont sait en plus du désir, pour émettre une commande <b>exécutable</b>
/// (étape 3b de SYNE-220) : le catalogue d'objets de l'hôte et les objets que
/// l'agent porte d'après sa dernière observation.
/// </summary>
/// <remarks>
/// Sans vocabulaire, le pont reste au minimum historique (<c>Aller</c>,
/// <c>Consommer</c> à la source) : aucun comportement nouveau n'apparaît pour un
/// run dont le contenu n'est pas lisible. C'est aussi ce qui rend le mode couplé
/// testable sans pack de contenu.
/// </remarks>
public sealed record PrismCommandVocabulary(
    PrismItemCatalog Items,
    IReadOnlyCollection<ushort>? CarriedItemIds = null)
{
    /// <summary>Plus petit identifiant comestible effectivement porté, s'il y en a un.</summary>
    public ushort? CarriedFoodItemId
    {
        get
        {
            if (CarriedItemIds is not { Count: > 0 } carried)
            {
                return null;
            }

            ushort? smallest = null;
            foreach (ushort itemTypeId in carried)
            {
                if (!Items.IsFood(itemTypeId))
                {
                    continue;
                }

                if (smallest is null || itemTypeId < smallest)
                {
                    smallest = itemTypeId;
                }
            }

            return smallest;
        }
    }
}

/// <summary>
/// Traduit les décisions BDI du tick en commandes PRISM (P9, write-back) : c'est
/// la seconde moitié du couplage — jusqu'ici SYNE lisait le monde de PRISM sans
/// jamais lui dire quoi faire, donc les agents restaient immobiles.
/// </summary>
/// <remarks>
/// <para>
/// Le vocabulaire est volontairement étroit et le restera : une décision n'est
/// traduite que si PRISM sait exécuter exactement ce qu'elle demande.
/// <list type="bullet">
/// <item><c>SeekFood</c>, <c>SecureFood</c> → <b><c>ObtenirObjet</c></b> (tag
/// <c>edible</c>, quantité 1, indice de position) quand le catalogue de contenu
/// est lisible ; sinon <c>Aller</c> vers la cible, comme avant.</item>
/// <item><c>SeekWater</c>, <c>Explore</c>, <c>Socialize</c>, <c>Flee</c> →
/// <c>Aller</c> vers la cible.</item>
/// <item><c>Drink</c> → <c>Consommer</c> sur le bloc d'eau (payload par
/// coordonnée : PRISM boit à la source, sans identifiant d'objet).</item>
/// <item><c>Eat</c> → <c>Consommer</c> sur un <b>objet porté</b> : SYNE choisit le
/// plus petit identifiant comestible de l'inventaire observé (catalogue +
/// <c>self.inventory</c>), donc il ne demande que ce qu'il porte réellement.</item>
/// </list>
/// Rien d'autre : les actions collectives (Give/Trade/Work/Build) n'ont pas
/// d'équivalent dans le contrat, et <c>Rest</c>/<c>Attack</c>/<c>Defend</c> n'ont
/// aucune commande PRISM correspondante.
/// </para>
/// <para>
/// <c>ObtenirObjet</c> est une <b>macro-action</b> de l'hôte : PRISM cherche la
/// source la plus proche du point indiqué, la rejoint, y prélève la quantité
/// demandée. SYNE cesse donc d'avoir besoin de connaître la géométrie du gisement
/// pour se nourrir — c'est exactement ce que l'étape 3b doit déplacer — tout en
/// gardant son opinion sur <i>où</i> il croit qu'elle se trouve (l'indice).
/// </para>
/// <para>
/// Une décision <b>sans cible</b> n'est pas traduite : sans destination, une
/// commande <c>Aller</c> n'aurait pas de sens et un <c>Consommer</c> viserait le
/// néant. Ce n'est pas une erreur du couplage, c'est un agent qui ignore encore
/// où aller — l'appelant peut compter ces cas.
/// </para>
/// </remarks>
public static class PrismDecisionCommandMapper
{
    /// <summary>
    /// Rayon de l'indice transmis à <c>ObtenirObjet</c>, en blocs. Calibrage
    /// explicite : assez large pour que la source crue soit retrouvée après
    /// dérive de croyance, assez étroit pour que l'acquisition reste <i>cette</i>
    /// source et non la plus proche du monde entier.
    /// </summary>
    public const int AcquisitionHintRadius = 8;

    /// <summary>
    /// Kinds de décision que ce pont sait traduire en commande PRISM sans rien
    /// savoir du contenu : les poursuites et la consommation à la source.
    /// </summary>
    public static bool IsMappable(DecisionRecord decision) => IsMappable(decision, vocabulary: null);

    /// <summary>
    /// Kinds traduisibles <b>avec</b> le vocabulaire disponible. <c>Eat</c> n'est
    /// traduisible que si l'agent porte un objet comestible identifié — sinon la
    /// commande viserait un objet qu'il n'a pas.
    /// </summary>
    public static bool IsMappable(DecisionRecord decision, PrismCommandVocabulary? vocabulary)
    {
        ArgumentNullException.ThrowIfNull(decision);
        if (decision.Missing || decision.State == DecisionState.None)
        {
            return false;
        }

        return decision.Chosen switch
        {
            // Loi de la chaîne (REV-119) : un désir qui exige une ressource qu'on ne
            // porte pas se déplie en **prendre puis consommer**. Manger devant une
            // source connue sans rien porter est donc traduisible : la première
            // commande est la prise, la consommation suit quand l'objet est porté.
            // Uniforme : la règle parle de « ressource non portée », pas de repas.
            DesireKind.Eat => vocabulary?.CarriedFoodItemId is not null ||
                              (decision.Target is { TargetType: "node" } &&
                               vocabulary?.Items.HasFood == true),
            // SecureFood (SYNE-222) est une poursuite vers une source de nourriture
            // connue ; en mode couplé l'hôte sait l'exécuter jusqu'au prélèvement
            // (ObtenirObjet), sinon un simple déplacement.
            DesireKind.SeekFood or DesireKind.SeekWater or DesireKind.Explore or
                DesireKind.Socialize or DesireKind.Flee or DesireKind.SecureFood => decision.Target is not null,
            DesireKind.Drink => decision.Target is not null,
            // Agriculture (REV-92) : la cible porte le libellé de la parcelle
            // (`parcel-<x>-<y>-<z>`) ; sans lui, aucune coordonnée à viser.
            // REV-93 : la cible est soit la parcelle (on porte une graine, on sème),
            // soit le bloc qui rend une graine (il faut d'abord en obtenir une).
            // Pour une graine, l'objet doit être **identifié** dans le catalogue :
            // `ObtenirObjet` attend un identifiant numérique, pas un nom de contenu.
            // Pour une graine, l'objet doit être **identifié** dans le catalogue :
            // `ObtenirObjet` attend un identifiant numérique, pas un nom de contenu.
            // REV-94 : et pour `Cultiver`, l'agent doit **porter** la graine d'après
            // l'inventaire observé. Un but qui survit au tick où la graine a été
            // plantée ne doit pas produire une seconde commande : le monde la
            // refusait en `invalid_payload` (mesuré : 83 sur 600 ticks).
            DesireKind.Cultivate => decision.Target switch
            {
                { TargetType: "parcel" } => vocabulary is not null &&
                    vocabulary.Items.TryGetId(
                        Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey, out ushort heldSeed) &&
                    vocabulary.CarriedItemIds is { Count: > 0 } held &&
                    held.Contains(heldSeed),
                { TargetType: "seed" } => vocabulary is not null &&
                    vocabulary.Items.TryGetId(
                        Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey, out _),
                _ => false,
            },
            _ => false,
        };
    }

    /// <summary>
    /// Traduit les décisions d'un tick. Une décision intraduisible est ignorée
    /// (voir <see cref="IsMappable(DecisionRecord, PrismCommandVocabulary?)"/>) ; deux décisions du même agent ou un tick
    /// incohérent restent des erreurs de programmation et lèvent.
    /// </summary>
    public static IReadOnlyList<CommandEnvelope> Map(
        long tick,
        IEnumerable<DecisionRecord> decisions,
        Func<Position, PrismBlockPosition> mapPosition,
        Func<GoalTarget, PrismBlockPosition?>? mapSource = null,
        PrismCommandVocabulary? vocabulary = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentNullException.ThrowIfNull(decisions);
        ArgumentNullException.ThrowIfNull(mapPosition);

        var commands = new List<CommandEnvelope>();
        var agents = new HashSet<ulong>();
        foreach (var decision in decisions.OrderBy(static decision => decision.EntityId))
        {
            if (decision.Tick != (ulong)tick)
            {
                throw new ArgumentException("Every BDI decision must match the requested PRISM tick.", nameof(decisions));
            }

            if (!agents.Add(decision.EntityId))
            {
                throw new ArgumentException("At most one BDI decision per agent may be mapped per tick.", nameof(decisions));
            }

            var command = MapOne(tick, decision, mapPosition, mapSource, vocabulary);
            if (command is not null)
            {
                commands.Add(command);
            }
        }

        return commands;
    }

    /// <summary>
    /// Traduit une décision, ou <c>null</c> si elle n'a pas d'équivalent PRISM.
    /// <paramref name="mapSource"/> résout le bloc à viser pour une consommation
    /// (boire) ; à défaut, la position de la cible sert de source.
    /// </summary>
    public static CommandEnvelope? MapOne(
        long tick,
        DecisionRecord decision,
        Func<Position, PrismBlockPosition> mapPosition,
        Func<GoalTarget, PrismBlockPosition?>? mapSource = null,
        PrismCommandVocabulary? vocabulary = null,
        int acquisitionQuantity = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentNullException.ThrowIfNull(decision);
        ArgumentNullException.ThrowIfNull(mapPosition);

        if (!IsMappable(decision, vocabulary))
        {
            return null;
        }

        string kind;
        JsonElement payload;
        switch (decision.Chosen)
        {
            // Agriculture (REV-92) : `Cultiver` est une macro-action du monde —
            // labourer (si le sol est labourrable), semer, attendre la maturité,
            // récolter. SYNE ne scripte aucune étape : il nomme une parcelle et
            // laisse le monde faire son travail. La graine n'est pas nommée :
            // l'hôte choisit celle que l'agent porte (`TryResolveSeed`), et le
            // désir n'existe déjà qu'avec une graine en main.
            case DesireKind.Cultivate when decision.Target is { TargetType: "parcel" } parcel:
            {
                // Le niveau du sol vient du libellé (`parcel-<x>-<y>-<z>`) : la
                // Position de SYNE est en 2D, `mapPosition` ne peut pas le donner.
                PrismBlockPosition support = mapPosition(parcel.Position);
                int supportZ = support.Z;
                string[] parts = parcel.Label.Split('-');
                if (parts.Length >= 4 &&
                    int.TryParse(parts[^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedZ) &&
                    int.TryParse(parts[^2], NumberStyles.Integer, CultureInfo.InvariantCulture, out _) &&
                    int.TryParse(parts[^3], NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    supportZ = parsedZ;
                }

                kind = "Cultiver";
                payload = JsonSerializer.SerializeToElement(
                    new
                    {
                        // La parcelle est la case d'air **au-dessus** du sol perçu
                        // (`parcel.Z == surfaceZ + 1`, contrat PRISM).
                        parcel = new { x = support.X, y = support.Y, z = supportZ + 1 },
                    },
                    ProtocolJson.Options);
                break;
            }

            // Agriculture (REV-93) : pas encore de graine en main — on demande à
            // l'hôte d'en obtenir une au bloc cru qui en rend (`ObtenirObjet`
            // nomme l'objet, l'indice est la croyance de l'agent). C'est un moyen :
            // la graine ne sert qu'à ce que la parcelle permet, manger plus tard.
            case DesireKind.Cultivate when decision.Target is { TargetType: "seed" } seed:
            {
                PrismBlockPosition hint = mapPosition(seed.Position);
                int seedZ = hint.Z;
                string[] seedParts = seed.Label.Split('-');
                if (seedParts.Length >= 4 &&
                    int.TryParse(seedParts[^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedSeedZ))
                {
                    seedZ = parsedSeedZ;
                }

                // `item` est l'identifiant **numérique** du registre de contenu
                // (le validateur refuse une chaîne : `invalid_payload`, mesuré
                // 90 fois au premier essai). Le nom de contenu reste dans le
                // cœur ; le pont le résout par le catalogue du pack.
                vocabulary!.Items.TryGetId(
                    Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey,
                    out ushort seedItemId);
                kind = "ObtenirObjet";
                payload = JsonSerializer.SerializeToElement(
                    new
                    {
                        item = seedItemId,
                        quantity = 1,
                        hint = new { x = hint.X, y = hint.Y, z = seedZ },
                        hintRadius = AcquisitionHintRadius,
                    },
                    ProtocolJson.Options);
                break;
            }

            // Loi de la chaîne (REV-119) : rien de comestible en main devant une
            // source connue — l'étape est la **prise**, pas la consommation. Le
            // monde a déjà ce verbe (`ObtenirObjet`) ; le pont ne fait que nommer
            // l'étape qui manquait.
            case DesireKind.Eat
                when vocabulary?.CarriedFoodItemId is null &&
                     decision.Target is { TargetType: "node" }:
            {
                PrismBlockPosition hint = mapPosition(decision.Target.Value.Position);
                kind = "ObtenirObjet";
                payload = JsonSerializer.SerializeToElement(
                    new
                    {
                        tag = PrismItemCatalog.FoodTag,
                        quantity = 1,
                        hint = new { x = hint.X, y = hint.Y, z = hint.Z },
                        hintRadius = AcquisitionHintRadius,
                    },
                    ProtocolJson.Options);
                break;
            }

            // Manger : consommer un objet **porté** (l'identifiant vient du
            // catalogue de contenu et de l'inventaire observé, jamais d'une
            // supposition sur le pack).
            case DesireKind.Eat:
                kind = "Consommer";
                payload = JsonSerializer.SerializeToElement(
                    new { item = vocabulary!.CarriedFoodItemId!.Value },
                    ProtocolJson.Options);
                break;

            // Une **recherche** (`search-SeekFood`) n'est pas un gisement : le point
            // est une direction à parcourir, pas une source où prélever. La viser
            // comme une acquisition demandait à l'hôte de trouver un objet là où
            // l'agent n'a rien perçu : refus `source_not_found` toutes les 30 ticks,
            // agent immobile, faim à 100 (REV-83, graine 23 dès t≈1 500 : 250
            // décisions `SeekFood` par tranche, 0 marche, 0 repas). Un point se
            // parcourt (`Aller`) ; arrivé, l'agent perçoit la pile et la vise comme
            // un nœud.
            case DesireKind.SeekFood or DesireKind.SecureFood
                when vocabulary?.Items.HasFood == true &&
                     !string.Equals(decision.Target!.Value.TargetType, "node", StringComparison.Ordinal):
                goto default;

            // Nourriture : acquisition par tag. `hint` reste l'opinion de SYNE sur
            // l'emplacement de la source, `hintRadius` borne la recherche autour.
            case DesireKind.SeekFood or DesireKind.SecureFood when vocabulary?.Items.HasFood == true:
            {
                PrismBlockPosition hint = mapPosition(decision.Target!.Value.Position);
                kind = "ObtenirObjet";
                payload = JsonSerializer.SerializeToElement(
                    new
                    {
                        tag = PrismItemCatalog.FoodTag,
                        // Cycle de vie d'une acquisition (REV-79) : deux désirs, deux
                        // quantités. `SecureFood` remplit la réserve — la capacité de portage
                        // du pack. `SeekFood` veut manger maintenant : un objet, et la macro
                        // suivante part dès la fin de celle-ci (plus de fenêtre de 30 ticks).
                        // Demander douze objets à une faim faisait durer la macro des
                        // dizaines de ticks et la faisait interrompre (mesuré : 31 repas
                        // contre 76 avec un objet).
                        quantity = decision.Chosen == DesireKind.SecureFood
                            ? Math.Max(1, acquisitionQuantity)
                            : 1,
                        hint = new { x = hint.X, y = hint.Y, z = hint.Z },
                        hintRadius = AcquisitionHintRadius,
                    },
                    ProtocolJson.Options);
                break;
            }

            default:
            {
                // Le contrat PRISM attend la coordonnée **directement** sous `target`
                // (`CommandPayloadValidator.TryRequireCoordinate` : x/y/z numériques) ;
                // l'enveloppe `{ type, id, position }` que produisait ce pont n'était
                // jamais validée et toute commande aurait été refusée `invalid_payload`.
                GoalTarget target = decision.Target!.Value;
                bool consumes = decision.Chosen is DesireKind.Drink;
                kind = consumes ? "Consommer" : "Aller";
                PrismBlockPosition position = consumes
                    ? mapSource?.Invoke(target) ?? mapPosition(target.Position)
                    : mapPosition(target.Position);
                payload = JsonSerializer.SerializeToElement(
                    new { target = new { x = position.X, y = position.Y, z = position.Z } },
                    ProtocolJson.Options);
                break;
            }
        }

        var commandId = string.Concat(
            "syne:",
            tick.ToString(CultureInfo.InvariantCulture),
            ":",
            decision.EntityId.ToString(CultureInfo.InvariantCulture),
            ":",
            kind);
        return new CommandEnvelope(
            ProtocolVersion.Current.ToString(),
            tick,
            commandId,
            decision.EntityId,
            kind,
            payload);
    }
}
