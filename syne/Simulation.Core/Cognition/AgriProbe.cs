// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Rôle : sonde de lecture (REV-98) — présence des croyances agricoles par tick.

using System.Globalization;

namespace Simulation.Core.Cognition;

/// <summary>
/// Sonde temporaire de lecture (REV-98). Elle n'influence rien : elle écrit une
/// ligne par agent et par délibération quand la variable d'environnement
/// <c>LIVEX_AGRITRACE</c> vaut <c>1</c>, et rien sinon.
/// </summary>
/// <remarks>
/// Ce qu'elle sert à trancher : la précondition agricole exige-t-elle que deux
/// perceptions tombent sur la même trame ? Les compteurs disent si la croyance
/// de parcelle et la croyance de source de graine se recouvrent, ou si chacune
/// est présente par intermittence.
/// </remarks>
public static class AgriProbe
{
    /// <summary>Vrai si la sonde est demandée par l'environnement.</summary>
    public static readonly bool Enabled =
        string.Equals(Environment.GetEnvironmentVariable("LIVEX_AGRITRACE"), "1", StringComparison.Ordinal);

    /// <summary>Confiance du fait agricole candidat, pour l'arbitrage (REV-100).</summary>
    public static void EmitArbitration(ulong tick, ulong agentId, double confidence)
    {
        if (!Enabled)
        {
            return;
        }

        Console.Error.WriteLine(
            string.Concat(
                "AGU t=", tick.ToString(CultureInfo.InvariantCulture),
                " a=", agentId.ToString(CultureInfo.InvariantCulture),
                " conf=", confidence.ToString("0.000", CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Détail du score de chaque candidat quand l'agriculture est candidate
    /// (REV-101) : bénéfice, coût, risque, confiance, modificateur, urgence et
    /// utilité — de quoi savoir ce qui fait la différence, pas seulement qui gagne.
    /// </summary>
    public static void EmitScores(ulong tick, ulong agentId, IReadOnlyList<UtilityScore> scores)
    {
        if (!Enabled)
        {
            return;
        }

        bool agriculture = false;
        foreach (UtilityScore score in scores)
        {
            if (score.Kind == DesireKind.Cultivate)
            {
                agriculture = true;
                break;
            }
        }

        if (!agriculture)
        {
            return;
        }

        foreach (UtilityScore score in scores)
        {
            Console.Error.WriteLine(
                string.Concat(
                    "AGS t=", tick.ToString(CultureInfo.InvariantCulture),
                    " a=", agentId.ToString(CultureInfo.InvariantCulture),
                    " k=", score.Kind.ToString(),
                    " ben=", score.Benefit.ToString("0.00", CultureInfo.InvariantCulture),
                    " cost=", score.Cost.ToString("0.00", CultureInfo.InvariantCulture),
                    " risk=", score.Risk.ToString("0.00", CultureInfo.InvariantCulture),
                    " conf=", score.Confidence.ToString("0.000", CultureInfo.InvariantCulture),
                    " pers=", score.PersonalityModifier.ToString("0.000", CultureInfo.InvariantCulture),
                    " urg=", score.Urgency.ToString("0.00", CultureInfo.InvariantCulture),
                    " u=", score.Utility.ToString("0.000", CultureInfo.InvariantCulture)));
        }
    }

    /// <summary>
    /// Faisabilité d'un candidat (REV-106) : délai de réalisation du bénéfice et
    /// horizon de survie restant, au tick de la délibération. Permet de dire en
    /// points pourquoi un bénéfice est tombé à zéro ou pourquoi il a gagné.
    /// </summary>
    public static void EmitFeasibility(ulong tick, ulong agentId, DesireKind kind, double delay, double horizon)
    {
        if (!Enabled)
        {
            return;
        }

        Console.Error.WriteLine(
            string.Concat(
                "AGF t=", tick.ToString(CultureInfo.InvariantCulture),
                " a=", agentId.ToString(CultureInfo.InvariantCulture),
                " k=", kind.ToString(),
                " delay=", delay.ToString("0.0", CultureInfo.InvariantCulture),
                " horizon=", horizon.ToString("0.0", CultureInfo.InvariantCulture)));
    }

    /// <summary>Désir effectivement retenu au tick, pour joindre l'arbitrage.</summary>
    public static void EmitWinner(ulong tick, ulong agentId, DesireKind kind)
    {
        if (!Enabled)
        {
            return;
        }

        Console.Error.WriteLine(
            string.Concat(
                "AGW t=", tick.ToString(CultureInfo.InvariantCulture),
                " a=", agentId.ToString(CultureInfo.InvariantCulture),
                " won=", kind.ToString()));
    }

    /// <summary>Une ligne de lecture : faits crus, graine portée, verdict de l'évaluation.</summary>
    public static void Emit(
        ulong tick,
        ulong agentId,
        bool parcel,
        bool seedSource,
        bool seedHeld,
        string verdict)
    {
        if (!Enabled)
        {
            return;
        }

        Console.Error.WriteLine(
            string.Concat(
                "AGT t=", tick.ToString(CultureInfo.InvariantCulture),
                " a=", agentId.ToString(CultureInfo.InvariantCulture),
                " parcel=", parcel ? "1" : "0",
                " src=", seedSource ? "1" : "0",
                " held=", seedHeld ? "1" : "0",
                " eval=", verdict));
    }
}
