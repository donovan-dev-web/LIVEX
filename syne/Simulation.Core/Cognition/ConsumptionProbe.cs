// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;

namespace Simulation.Core.Cognition;

/// <summary>Contexte d'une consommation externe, transmis à la sonde en lecture seule.</summary>
public sealed record ConsumptionProbeContext(
    string CommandId,
    string CommandKind,
    string EventKind,
    string DecisionKind,
    string DecisionState,
    string? TargetLabel,
    string? TargetType,
    bool ItemConsumed,
    string CodePath);

/// <summary>
/// Sonde des baisses de faim (REV-93 § 16), en <b>lecture seule</b> : chaque baisse
/// appliquée est écrite avec son tick, son agent, l'action en cours, les valeurs
/// avant/après, l'inventaire de galettes observé avant et après l'action, la
/// présence d'un <c>item_consumed</c> et le chemin de code qui l'a appliquée.
/// </summary>
/// <remarks>
/// Inerte hors <c>LIVEX_CONSUMPTION_PROBE</c>. Elle ne modifie ni les besoins, ni
/// les décisions, ni les commandes : elle compte les repas réels par les deux
/// voies (avec et sans <c>item_consumed</c>) et les baisses sous 50.
/// </remarks>
public static class ConsumptionProbe
{
    private static readonly string? FilePath =
        Environment.GetEnvironmentVariable("LIVEX_CONSUMPTION_PROBE");

    private static readonly object Gate = new();

    private static readonly List<PendingDrop> Pending = [];

    private static readonly List<PendingDrop> Completed = [];

    private static readonly Dictionary<long, NeedAccumulator> NeedSums = [];

    private static readonly HashSet<long> NeedCheckpoints = [499, 999, 1499, 1999];

    public static bool IsEnabled => !string.IsNullOrWhiteSpace(FilePath);

    public static void RecordHungerDrop(
        ulong tick,
        ulong agentId,
        string need,
        double before,
        double after,
        int flatbreadBefore,
        ConsumptionProbeContext context)
    {
        if (!IsEnabled || need != "faim")
        {
            return;
        }

        lock (Gate)
        {
            Pending.Add(new PendingDrop(
                (long)tick,
                agentId,
                context,
                before,
                after,
                flatbreadBefore,
                FlatbreadAfter: -1));
        }
    }

    /// <summary>Fixe l'inventaire de galettes observé à la fin du tick, pour les baisses du tick.</summary>
    public static void FlushTick(long tick, Func<ulong, int> flatbreadAfter)
    {
        if (!IsEnabled)
        {
            return;
        }

        lock (Gate)
        {
            for (var index = 0; index < Pending.Count;)
            {
                PendingDrop drop = Pending[index];
                if (drop.Tick != tick)
                {
                    index++;
                    continue;
                }

                Pending.RemoveAt(index);
                WriteDrop(drop with { FlatbreadAfter = flatbreadAfter(drop.AgentId) });
            }
        }
    }

    public static void ObserveNeeds(ulong tick, ulong agentId, BodyNeeds needs)
    {
        if (!IsEnabled || !NeedCheckpoints.Contains((long)tick))
        {
            return;
        }

        lock (Gate)
        {
            if (!NeedSums.TryGetValue((long)tick, out NeedAccumulator? accumulator))
            {
                accumulator = new NeedAccumulator();
                NeedSums[(long)tick] = accumulator;
            }

            accumulator.Add(needs);
        }
    }

    public static void WriteSummary()
    {
        if (!IsEnabled)
        {
            return;
        }

        lock (Gate)
        {
            foreach (PendingDrop drop in Pending)
            {
                WriteDrop(drop);
            }

            Pending.Clear();

            int total = Completed.Count;
            int realDrops = Completed.Count(static drop => drop.After < drop.Before);
            int noDrop = total - realDrops;
            int itemConsumed = Completed.Count(static drop => drop.Context.ItemConsumed);
            int withoutItemConsumed = total - itemConsumed;
            int below50 = Completed.Count(static drop => drop.Before < 50.0);
            int below50WithItemConsumed = Completed.Count(static drop => drop.Context.ItemConsumed && drop.Before < 50.0);
            int below50WithoutItemConsumed = below50 - below50WithItemConsumed;
            int flatbreadDown = Completed.Count(static drop => drop.FlatbreadAfter >= 0 && drop.FlatbreadAfter < drop.FlatbreadBefore);
            int flatbreadStable = Completed.Count(static drop => drop.FlatbreadAfter == drop.FlatbreadBefore);
            int flatbreadUp = Completed.Count(static drop => drop.FlatbreadAfter > drop.FlatbreadBefore);
            int actionConsommer = Completed.Count(static drop => drop.Context.CommandKind == "Consommer");
            int actionObtenir = Completed.Count(static drop => drop.Context.CommandKind == "ObtenirObjet");
            int sameTickConsommer = Completed.Count(drop =>
                !drop.Context.ItemConsumed &&
                Completed.Any(other =>
                    !ReferenceEquals(other, drop) &&
                    other.Tick == drop.Tick &&
                    other.AgentId == drop.AgentId &&
                    other.Context.ItemConsumed));

            WriteOnly(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"SUMMARY applications={total} baisses_reelles={realDrops} sans_baisse={noDrop} " +
                    $"repas_item_consumed={itemConsumed} sans_item_consumed={withoutItemConsumed} " +
                    $"sous50={below50} sous50_item_consumed={below50WithItemConsumed} " +
                    $"sous50_sans_item_consumed={below50WithoutItemConsumed} " +
                    $"galette_baisse={flatbreadDown} galette_stable={flatbreadStable} galette_hausse={flatbreadUp} " +
                    $"action_consommer={actionConsommer} action_obtenir={actionObtenir} " +
                    $"sans_item_consumed_meme_tick_consommer={sameTickConsommer}"));

            foreach ((long tick, NeedAccumulator accumulator) in NeedSums.OrderBy(static pair => pair.Key))
            {
                WriteOnly(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"NEEDS t={tick} n={accumulator.Count} faim_moy={accumulator.HungerSum / accumulator.Count:0.##} " +
                        $"faim100={accumulator.Hunger100} soif_moy={accumulator.ThirstSum / accumulator.Count:0.##} " +
                        $"soif100={accumulator.Thirst100}"));
            }
        }
    }

    private static void WriteDrop(PendingDrop drop)
    {
        Completed.Add(drop);
        WriteOnly(
            string.Create(
                CultureInfo.InvariantCulture,
                $"DROP t={drop.Tick} a={drop.AgentId} chemin={drop.Context.CodePath} " +
                $"action={drop.Context.CommandKind} decision={drop.Context.DecisionKind} " +
                $"etat={drop.Context.DecisionState} cible={drop.Context.TargetLabel ?? "-"} " +
                $"type_cible={drop.Context.TargetType ?? "-"} commande={drop.Context.CommandId} " +
                $"evenement={drop.Context.EventKind} item_consumed={(drop.Context.ItemConsumed ? 1 : 0)} " +
                $"faim_avant={drop.Before:0.##} faim_apres={drop.After:0.##} " +
                $"faim_baisse={drop.Before - drop.After:0.##} baisse_reelle={(drop.After < drop.Before ? 1 : 0)} " +
                $"galette_avant={drop.FlatbreadBefore} galette_apres={drop.FlatbreadAfter}"));
    }

    private static void WriteOnly(string line)
    {
        File.AppendAllText(FilePath!, line + Environment.NewLine);
    }

    private sealed record PendingDrop(
        long Tick,
        ulong AgentId,
        ConsumptionProbeContext Context,
        double Before,
        double After,
        int FlatbreadBefore,
        int FlatbreadAfter);

    private sealed class NeedAccumulator
    {
        public int Count { get; private set; }

        public double HungerSum { get; private set; }

        public double ThirstSum { get; private set; }

        public int Hunger100 { get; private set; }

        public int Thirst100 { get; private set; }

        public void Add(BodyNeeds needs)
        {
            Count++;
            HungerSum += needs.Hunger;
            ThirstSum += needs.Thirst;
            if (needs.Hunger >= 99.995)
            {
                Hunger100++;
            }

            if (needs.Thirst >= 99.995)
            {
                Thirst100++;
            }
        }
    }
}
