// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using Simulation.Core.Configuration;
using Simulation.Core.World;

namespace Simulation.Core.Cognition;

/// <summary>
/// Trace en lecture seule de tous les désirs candidats évalués lors d'une
/// délibération (REV-140), avec les termes exacts de la formule d'utilité.
/// </summary>
/// <remarks>
/// Inerte hors <c>LIVEX_SCORE_PROBE</c>. Ne décide rien et ne modifie aucun
/// score : c'est un instrument, pas une règle.
/// </remarks>
public static class ScoreProbe
{
    private static readonly string? Path = Environment.GetEnvironmentVariable("LIVEX_SCORE_PROBE");
    private static readonly object Gate = new();

    public static bool Enabled => !string.IsNullOrWhiteSpace(Path);

    public static void Emit(
        ulong tick,
        ulong agentId,
        Goal goal,
        Feasibility verdict,
        UtilityScore score,
        DesireKind? alignment,
        DesireKind? currentIntention,
        double baseBenefit,
        double? epistemic,
        BodyNeeds needs,
        ActionSettings actions,
        Position self)
    {
        if (!Enabled)
        {
            return;
        }

        double declared = actions.BenefitDelayTicks.TryGetValue(goal.Kind.ToString(), out double ticks)
            ? ticks
            : 0.0;
        double distance = -1.0;
        string label = "-";
        string targetType = "-";
        string tx = "-";
        string ty = "-";
        if (goal.Target is { } target)
        {
            label = target.Label;
            targetType = target.TargetType;
            tx = target.Position.X.ToString("0.###", CultureInfo.InvariantCulture);
            ty = target.Position.Y.ToString("0.###", CultureInfo.InvariantCulture);
            distance = Math.Max(
                Math.Abs(target.Position.X - self.X),
                Math.Abs(target.Position.Y - self.Y));
        }

        static string N(double? value) =>
            value is { } number ? number.ToString("0.######", CultureInfo.InvariantCulture) : "-";

        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"SCORE t={tick} a={agentId} kind={goal.Kind} label={label} ttype={targetType} tx={tx} ty={ty} " +
            $"dist={N(distance)} declared={N(declared)} delay={N(verdict.DelayTicks)} horizon={N(verdict.HorizonTicks)} permits={(verdict.Permits ? "oui" : "non")} " +
            $"age={goal.Age(tick)} base={N(baseBenefit)} benefit={N(score.Benefit)} cost={N(score.Cost)} risk={N(score.Risk)} " +
            $"succ={N(score.SuccessRate)} conf={N(score.Confidence)} pers={N(score.PersonalityModifier)} urgency={N(score.Urgency)} util={N(score.Utility)} " +
            $"epistemic={N(epistemic)} intention={(currentIntention?.ToString() ?? "-")} align={(alignment?.ToString() ?? "-")} aligned={(alignment == goal.Kind ? "oui" : "non")} " +
            $"faim={N(needs.Hunger)} soif={N(needs.Thirst)}");

        lock (Gate)
        {
            File.AppendAllText(Path!, line + Environment.NewLine);
        }
    }
}
