// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;

namespace Simulation.Core.Cognition;

/// <summary>
/// Trace de délibération (REV-125), en <b>lecture seule</b> : pour un agent qui
/// poursuit un but de production non porté, une ligne par tick dit ce que la
/// délibération a rendu — délibéré ou report, désir choisi, utilité, état,
/// absence — afin de savoir pourquoi la décision ne sort plus.
/// </summary>
/// <remarks>
/// Inerte hors <c>LIVEX_DELIB_PROBE</c>. Elle ne décide rien et ne modifie aucun
/// score : c'est un instrument, pas une règle.
/// </remarks>
public static class DelibProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_DELIB_PROBE");

    private static readonly object Gate = new();

    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    public static void Emit(
        ulong tick,
        ulong agentId,
        string? productionGoal,
        DecisionRecord? record,
        DesireKind? lastDecision,
        bool deliberated)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(productionGoal))
        {
            return;
        }

        string produceScore = "-";
        if (record is not null)
        {
            foreach (UtilityScore score in record.Scores)
            {
                if (score.Kind == DesireKind.Produce)
                {
                    produceScore = score.Utility.ToString("0.###", CultureInfo.InvariantCulture);
                }
            }
        }

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"DELIB t={tick} a={agentId} goal={productionGoal} " +
            $"delibere={(deliberated ? "oui" : "non")} " +
            $"dernier={(lastDecision?.ToString() ?? "-")} " +
            $"choisi={(record is null ? "-" : record.Chosen.ToString())} " +
            $"util={(record?.Utility is { } value ? value.ToString("0.###", CultureInfo.InvariantCulture) : "-")} " +
            $"etat={(record is null ? "-" : record.State.ToString())} " +
            $"absent={(record is null ? "-" : record.Missing ? "oui" : "non")} " +
            $"produce={produceScore} " +
            $"cible={(record?.Target?.Label ?? "-")}");

        lock (Gate)
        {
            File.AppendAllText(Path!, line + Environment.NewLine);
        }
    }
}
