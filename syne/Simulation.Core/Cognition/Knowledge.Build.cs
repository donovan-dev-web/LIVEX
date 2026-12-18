// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// RÃ´le : Knowledge - partie Build.

using System.Globalization;
using Simulation.Core.Configuration;
using Simulation.Core.Prng;
using Simulation.Core.World;

namespace Simulation.Core.Cognition;

public static partial class KnowledgeBuilder
{

    public static CognitionKnowledge Build(
        MindState mind,
        Position self,
        ulong currentTick,
        BeliefSettings settings,
        IReachabilityKnowledge? reachability = null)
    {
        ArgumentNullException.ThrowIfNull(mind);
        ArgumentNullException.ThrowIfNull(settings);

        // REV-131 : une cible connue hors de la composante de marche de l'agent n'est
        // pas une cible — c'est un fait du terrain, pas une consigne. La croyance reste
        // (l'agent sait que l'eau existe là-bas) ; seule la cible active l'écarte.
        bool Reachable(Position position) =>
            reachability is null ||
            reachability.CanReach(BlockOf(self.X), BlockOf(self.Y), BlockOf(position.X), BlockOf(position.Y));

        GoalTarget? food = null;
        double foodDistance = double.MaxValue;
        GoalTarget? water = null;
        double waterDistance = double.MaxValue;
        GoalTarget? landmark = null;
        // Repère d'exploration (REV-78) : le gisement cru le plus ANCIEN, pas le plus
        // lointain. « Le plus lointain » était un biais de comportement (il poussait
        // l'agent vers le bord de la carte) ; « le plus ancien » est une information :
        // on va revoir ce qu'on sait le moins récemment. Départage par libellé.
        ulong landmarkTick = ulong.MaxValue;
        GoalTarget? peer = null;
        double peerDistance = double.MaxValue;
        // Agriculture (REV-92) : la parcelle crue la plus proche. Une parcelle
        // n'est pas un gisement : le sol ne se consomme pas, il se travaille.
        GoalTarget? parcel = null;
        double parcelDistance = double.MaxValue;
        bool atParcel = false;
        // Graine (REV-93) : le bloc cru qui rend une graine est le moyen d'entrer
        // dans l'agriculture. Même nature qu'une parcelle : un lieu, pas un gisement.
        GoalTarget? seedSource = null;
        double seedDistance = double.MaxValue;
        bool atSeed = false;
        bool atFood = false;
        bool atWater = false;

        foreach (Belief belief in mind.Beliefs.AllInPlace)
        {
            if (belief.IsExpired(currentTick) || belief.Confidence < MinConfidence)
            {
                continue;
            }

            Fact fact = belief.Fact;
            if (string.Equals(fact.Predicate, NodeStatePredicate, StringComparison.Ordinal) &&
                fact.Subject.StartsWith("node-", StringComparison.Ordinal))
            {
                if (!TryParseNodeState(fact.Value, out Position position, out double amount))
                {
                    continue;
                }

                if (!Reachable(position))
                {
                    continue;
                }

                string label = fact.Subject["node-".Length..];
                double distance = self.DistanceTo(position);
                // Contact (REV-91) : la case du gisement, pas un rayon autour d'un
                // point. La croyance « je suis au contact » est celle du monde.
                bool atHand = IsAtContact(self, position) && amount > 0.0;

                // Un gisement dont on croit la quantitÃ© Ã©puisÃ©e n'est pas une
                // destination : la cible est invalide et l'objectif doit Ãªtre rÃ©visÃ©.
                if (amount <= 0.0)
                {
                    continue;
                }

                var target = new GoalTarget("node", Fnv1a64.HashUtf8(label), label, position, belief.UpdatedTick, belief.Confidence);
                ResourceKind? kind = KindFromLabel(label);
                if (kind == ResourceKind.Food && IsCloser(distance, label, foodDistance, food))
                {
                    food = target;
                    foodDistance = distance;
                    atFood = atHand;
                }
                else if (kind == ResourceKind.Water && IsCloser(distance, label, waterDistance, water))
                {
                    water = target;
                    waterDistance = distance;
                    atWater = atHand;
                }

                if (belief.UpdatedTick < landmarkTick ||
                    (belief.UpdatedTick == landmarkTick &&
                     string.CompareOrdinal(label, landmark?.Label ?? string.Empty) < 0))
                {
                    landmark = target;
                    landmarkTick = belief.UpdatedTick;
                }
            }
            else if (string.Equals(fact.Predicate, ParcelStatePredicate, StringComparison.Ordinal) &&
                     fact.Subject.StartsWith("parcel-", StringComparison.Ordinal))
            {
                if (!TryParseParcelState(fact.Value, out Position position, out double _))
                {
                    continue;
                }

                if (!Reachable(position))
                {
                    continue;
                }

                string label = fact.Subject;
                double distance = self.DistanceTo(position);
                if (IsCloser(distance, label, parcelDistance, parcel))
                {
                    parcel = new GoalTarget(
                        "parcel",
                        Fnv1a64.HashUtf8(label),
                        label,
                        position,
                        belief.UpdatedTick,
                        belief.Confidence);
                    parcelDistance = distance;
                    atParcel = IsAtContact(self, position);
                }
            }
            else if (string.Equals(fact.Predicate, SeedStatePredicate, StringComparison.Ordinal) &&
                     fact.Subject.StartsWith("seed-", StringComparison.Ordinal))
            {
                if (!TryParseParcelState(fact.Value, out Position position, out double _))
                {
                    continue;
                }

                if (!Reachable(position))
                {
                    continue;
                }

                string label = fact.Subject;
                double distance = self.DistanceTo(position);
                if (IsCloser(distance, label, seedDistance, seedSource))
                {
                    seedSource = new GoalTarget(
                        "seed",
                        Fnv1a64.HashUtf8(label),
                        label,
                        position,
                        belief.UpdatedTick,
                        belief.Confidence);
                    seedDistance = distance;
                    atSeed = IsAtContact(self, position);
                }
            }
            else if (string.Equals(fact.Predicate, EntityPositionPredicate, StringComparison.Ordinal) &&
                     fact.Subject.StartsWith("entity-", StringComparison.Ordinal))
            {
                if (!TryParsePosition(fact.Value, out Position position))
                {
                    continue;
                }

                double distance = self.DistanceTo(position);
                if (IsCloser(distance, fact.Subject, peerDistance, peer))
                {
                    peer = new GoalTarget(
                        "entity",
                        ParseEntityId(fact.Subject),
                        fact.Subject,
                        position,
                        belief.UpdatedTick,
                        belief.Confidence);
                    peerDistance = distance;
                }
            }
        }

        if (food is null || water is null || landmark is null)
        {
            FillFromMemory(
                mind,
                self,
                currentTick,
                ref food,
                ref water,
                ref landmark,
                ref atFood,
                ref atWater,
                ref parcel,
                ref seedSource,
                ref atParcel,
                ref atSeed,
                reachability);
        }

        // REV-80 : manger ce qu'on porte est un **fait certain**, pas une croyance.
        // Sans cela `AtFoodSource` tombait faux dès qu'on quittait le gisement, `Eat`
        // n'avait aucune confiance épistémique et perdait toujours contre `SeekFood` :
        // l'agent remplissait son sac puis réclamait encore à manger sur des piles qu'il
        // ne pouvait plus prendre (mesuré graine 7 : 918 refus `capacity_reached`, 13
        // galettes en main, faim 96, 35 consommations en 2 000 ticks). Loi : un besoin
        // servi par un stock porté n'est pas une recherche.
        if (mind.Inventory is { } pack && pack.Amount(World.ResourceKind.Food) > 0.0)
        {
            atFood = true;
        }

        return new CognitionKnowledge(
            food, water, peer, landmark, atFood, atWater, parcel, atParcel, seedSource, atSeed);
    }


    /// <summary>
    /// Départage déterministe des cibles à égale distance : le libellé ordinal le plus
    /// petit gagne. Sans cela, l'égalité était tranchée par l'ordre du dictionnaire
    /// des croyances — ordre d'insertion qui change après restauration (le snapshot
    /// trie par fait), donc une reprise pouvait choisir une autre parcelle équidistante
    /// et changer la confiance épistémique du candidat (REV-12, preuve prolongée).
    /// </summary>
    private static bool IsCloser(double distance, string label, double bestDistance, GoalTarget? best) =>
        distance < bestDistance ||
        (best is not null &&
         distance == bestDistance &&
         string.CompareOrdinal(label, best.Value.Label) < 0);

    /// <summary>
    /// État d'une parcelle (« x,y,z,amount ») : le sol perçu, repéré par sa case.
    /// </summary>
    private static bool TryParseParcelState(string value, out Position position, out double amount)
    {
        position = default;
        amount = 0.0;
        string[] parts = value.Split(',');
        if (parts.Length < 3 ||
            !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double x) ||
            !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double y))
        {
            return false;
        }

        if (parts.Length >= 4)
        {
            double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out amount);
        }

        position = new Position(x, y);
        return true;
    }

    /// <summary>
    /// Récit mémorisé d'un <b>fait de terrain</b> (REV-99) :
    /// <c>type|entité|x.xx|y.yy|conf|libellé</c>. Le libellé est le dernier champ ;
    /// un souvenir ancien (sans libellé) n'est simplement pas reconstruit.
    /// </summary>
    internal static bool TryParseTerrainMemory(
        string content,
        out string kind,
        out string label,
        out Position position,
        out double confidence)
    {
        kind = string.Empty;
        label = string.Empty;
        position = default;
        confidence = 0.0;
        if (string.IsNullOrEmpty(content))
        {
            return false;
        }

        string[] parts = content.Split('|');
        if (parts.Length < 6 ||
            string.Equals(parts[0], "node", StringComparison.Ordinal) ||
            string.Equals(parts[0], "entity", StringComparison.Ordinal) ||
            parts[5].Length == 0 ||
            !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double x) ||
            !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double y) ||
            !double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedConfidence))
        {
            return false;
        }

        kind = parts[0];
        label = parts[5];
        position = new Position(x, y);
        confidence = parsedConfidence;
        return true;
    }

    /// <summary>
    /// Repli mÃ©moire : les observations de gisements encore assez saillantes
    /// (<c>Memory.Recall</c>) fournissent des cibles que la croyance n'a pas
    /// conservÃ©es (expiration, Ã©viction de capacitÃ©). La plus rÃ©cente par
    /// identifiant gagne â€” <c>Recall</c> est triÃ© par (StoredAt, Sequence)
    /// croissants, la derniÃ¨re vue Ã©crase donc les prÃ©cÃ©dentes.
    /// </summary>
    private static void FillFromMemory(
        MindState mind,
        Position self,
        ulong currentTick,
        ref GoalTarget? food,
        ref GoalTarget? water,
        ref GoalTarget? landmark,
        ref bool atFood,
        ref bool atWater,
        ref GoalTarget? parcel,
        ref GoalTarget? seedSource,
        ref bool atParcel,
        ref bool atSeed,
        IReachabilityKnowledge? reachability)
    {
        // REV-131 : un souvenir n'est pas plus une cible qu'une croyance quand le
        // lieu est hors de la composante de marche de l'agent.
        bool Reachable(Position position) =>
            reachability is null ||
            reachability.CanReach(BlockOf(self.X), BlockOf(self.Y), BlockOf(position.X), BlockOf(position.Y));

        // REV-99 : les faits de terrain reviennent de la mémoire comme les
        // gisements — même mécanisme, pas une seconde façon de croire. Ce qui a
        // été vu du terrain reste vrai tant que rien ne le contredit.
        if (parcel is null || seedSource is null)
        {
            foreach (MemoryRecall recall in mind.Memory.Recall(MemoryCategory.Observation, currentTick))
            {
                if (!TryParseTerrainMemory(recall.Entry.Content, out string kind, out string label, out Position position, out double confidence))
                {
                    continue;
                }

                // Loi de datation (REV-115) : un refus plus récent que le souvenir
                // le contredit ; la mémoire ne rétablit pas la croyance.
                if (mind.IsRefutedAt(label, recall.Entry.StoredAt))
                {
                    continue;
                }

                if (!Reachable(position))
                {
                    continue;
                }

                GoalTarget target = new(
                    kind,
                    Fnv1a64.HashUtf8(label),
                    label,
                    position,
                    recall.Entry.StoredAt,
                    Math.Min(confidence, recall.Salience));
                if (string.Equals(kind, "parcel", StringComparison.Ordinal) && parcel is null)
                {
                    parcel = target;
                    atParcel = IsAtContact(self, position);
                }
                else if (string.Equals(kind, "seed", StringComparison.Ordinal) && seedSource is null)
                {
                    seedSource = target;
                    atSeed = IsAtContact(self, position);
                }
            }
        }

        if (food is not null && water is not null && landmark is not null)
        {
            return;
        }

        var remembered = new Dictionary<string, MemoryRecall>(StringComparer.Ordinal);
        foreach (MemoryRecall recall in mind.Memory.Recall(MemoryCategory.Observation, currentTick))
        {
            if (!TryParseNodeMemory(recall.Entry.Content, out string label, out Position _, out double amount, out double _) || amount <= 0.0)
            {
                continue;
            }

            remembered[label] = recall;
        }

        foreach ((string label, MemoryRecall recall) in remembered.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            MemoryEntry entry = recall.Entry;
            if (!TryParseNodeMemory(entry.Content, out string _, out Position position, out double _, out double confidence))
            {
                continue;
            }

            // Loi de datation (REV-115) : le refus le plus récent bat le souvenir.
            if (mind.IsRefutedAt(label, entry.StoredAt))
            {
                continue;
            }

            if (!Reachable(position))
            {
                continue;
            }

            var target = new GoalTarget(
                "node",
                Fnv1a64.HashUtf8(label),
                label,
                position,
                entry.StoredAt,
                // La confiance d'un souvenir rappelÃ© est bornÃ©e par sa salience :
                // une mÃ©moire qui s'efface ne peut pas produire une croyance ferme.
                Math.Min(confidence, recall.Salience));

            ResourceKind? kind = KindFromLabel(label);
            if (kind == ResourceKind.Food && food is null)
            {
                food = target;
                atFood = IsAtContact(self, position);
            }
            else if (kind == ResourceKind.Water && water is null)
            {
                water = target;
                atWater = IsAtContact(self, position);
            }
            else if (landmark is null)
            {
                landmark = target;
            }
        }
    }
}
