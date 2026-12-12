// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Coût attendu de la contention d'une cible (REV-61) — brique de calcul, pas une règle.

namespace Simulation.Core.Cognition;

/// <summary>
/// Coût attendu de la contention d'une cible : « cette cible est occupée par un autre, et je le
/// sais depuis N ticks » (REV-61).
/// </summary>
/// <remarks>
/// <para>
/// Ce n'est <b>pas</b> une règle de comportement (« si un autre mine ce bloc, alors prends-en un
/// autre ») : c'est un <b>terme de coût</b> que l'appelant ajoute au score de chaque cible
/// candidate. La décision reste une comparaison de scores ; si la cible occupée reste la meilleure,
/// elle gagne et l'agent attend — ce n'est pas un cas d'erreur.
/// </para>
/// <para>
/// <b>Unités.</b> Le score d'une cible se lit comme une distance au carré, multipliée par
/// <see cref="Scale"/> pour garder l'arithmétique entière : une cible occupée depuis 0 tick vaut
/// « <see cref="DefaultDetourCells"/> cases plus loin ». À poids nul, le score est exactement la
/// distance au carré d'aujourd'hui : l'ordre des cibles ne change donc pas quand l'agent ne croit
/// personne sur sa route.
/// </para>
/// <para>
/// <b>Âge.</b> Le poids décroît linéairement avec l'âge de la croyance (<see cref="WeightPermille"/>)
/// et s'annule à <see cref="DefaultStaleAfterTicks"/> : un bloc libéré depuis longtemps ne pèse
/// plus rien, sans quoi l'agent l'éviterait pour toujours. La valeur par défaut reprend l'échelle du
/// cooldown d'approche mesuré le 11 décembre 2026 (120 ticks : la macro productive la plus longue du
/// profil minimal dure 81 ticks).
/// </para>
/// </remarks>
public static class ContentionCost
{
    /// <summary>Nombre de cases de détour qu'un agent est prêt à faire pour éviter une attente de 0 tick.</summary>
    public const int DefaultDetourCells = 8;

    /// <summary>Âge à partir duquel une croyance d'occupation ne pèse plus rien.</summary>
    public const int DefaultStaleAfterTicks = 120;

    /// <summary>Échelle entière du score (distance × 1000) — évite tout calcul flottant.</summary>
    public const int Scale = 1000;

    /// <summary>
    /// Poids de l'occupation, de <see cref="Scale"/> (croyance fraîche) à 0 (croyance périmée).
    /// L'âge négatif (croyance du futur, impossible en pratique) et l'âge au-delà du seuil valent 0.
    /// </summary>
    public static int WeightPermille(long ageTicks, int staleAfterTicks = DefaultStaleAfterTicks)
    {
        if (ageTicks <= 0)
        {
            return ageTicks == 0 ? Scale : 0;
        }

        if (staleAfterTicks <= 0 || ageTicks >= staleAfterTicks)
        {
            return 0;
        }

        long remaining = staleAfterTicks - ageTicks;
        return (int)Math.Clamp(remaining * Scale / staleAfterTicks, 0, Scale);
    }

    /// <summary>
    /// Score d'une cible candidate : <c>distance² × 1000 + poids × détour²</c>. À poids nul, c'est
    /// la distance au carré d'avant, à l'échelle près — l'ordre est identique.
    /// </summary>
    public static long Score(
        long distanceSquared,
        int weightPermille,
        int detourCellsEquivalent = DefaultDetourCells)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceSquared);
        long detour = Math.Max(0, detourCellsEquivalent);
        return (distanceSquared * Scale) +
               (Math.Clamp(weightPermille, 0, Scale) * detour * detour);
    }

    /// <summary>
    /// Case cible d'une activité crue : valeur <c>action|x,y,z|agentVisé</c> (REV-60). Rend
    /// <c>false</c> quand l'action ne nomme aucune case (<c>-</c>) ou quand la valeur est illisible.
    /// </summary>
    public static bool TryParseTarget(string value, out int x, out int y, out int z)
    {
        x = 0;
        y = 0;
        z = 0;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        int firstBar = value.IndexOf('|', StringComparison.Ordinal);
        if (firstBar < 0)
        {
            return false;
        }

        int secondBar = value.IndexOf('|', firstBar + 1);
        string target = secondBar < 0
            ? value[(firstBar + 1)..]
            : value[(firstBar + 1)..secondBar];
        if (target.Length == 0 || target[0] == '-')
        {
            return false;
        }

        string[] parts = target.Split(',');
        if (parts.Length != 3)
        {
            return false;
        }

        return int.TryParse(parts[0], System.Globalization.NumberStyles.Integer,
                   System.Globalization.CultureInfo.InvariantCulture, out x) &&
               int.TryParse(parts[1], System.Globalization.NumberStyles.Integer,
                   System.Globalization.CultureInfo.InvariantCulture, out y) &&
               int.TryParse(parts[2], System.Globalization.NumberStyles.Integer,
                   System.Globalization.CultureInfo.InvariantCulture, out z);
    }

    /// <summary>
    /// Âge de la croyance la plus fraîche qui place un autre agent sur cette case, ou <c>null</c>
    /// quand aucune croyance d'activité non expirée ne vise cette case.
    /// </summary>
    public static long? FreshestOccupationAge(
        IEnumerable<Belief> beliefs,
        ulong currentTick,
        int x,
        int y,
        int z)
    {
        ArgumentNullException.ThrowIfNull(beliefs);

        long? freshest = null;
        foreach (Belief belief in beliefs)
        {
            if (!string.Equals(
                    belief.Fact.Predicate,
                    KnowledgeBuilder.AgentActivityPredicate,
                    StringComparison.Ordinal) ||
                belief.IsExpired(currentTick) ||
                !TryParseTarget(belief.Fact.Value, out int targetX, out int targetY, out int targetZ) ||
                targetX != x ||
                targetY != y ||
                targetZ != z)
            {
                continue;
            }

            long age = currentTick >= belief.UpdatedTick ? (long)(currentTick - belief.UpdatedTick) : 0L;
            if (freshest is null || age < freshest.Value)
            {
                freshest = age;
            }
        }

        return freshest;
    }
}
