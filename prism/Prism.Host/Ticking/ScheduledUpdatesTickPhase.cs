// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Prism.Host.Ticking;

using System.Text.Json;
using Prism.Contracts;
using Prism.Core.World;

/// <summary>
/// Phase des mises à jour planifiées : croissance des cultures, puis perturbations exogènes
/// datées du pack de contenu. Les deux sont déterministes et n'écrivent que des surcharges de
/// blocs, déjà comprises dans l'instantané et les checkpoints du monde.
/// </summary>
/// <remarks>
/// Une perturbation s'applique au tick exact qu'elle déclare, une seule fois. Elle n'a donc
/// pas d'état à checkpoint : restaurer un monde déjà avancé retrouve ses blocs modifiés dans
/// l'instantané, et restaurer avant le tick laisse la perturbation à venir.
/// </remarks>
public sealed class ScheduledUpdatesTickPhase(
    CropGrowthTickPhase growth,
    WorldGrid? world,
    IReadOnlyList<WorldPerturbationRule> perturbations) : IOptionalCheckpointableWorldTickPhaseHandler
{
    public WorldTickPhase Phase => WorldTickPhase.ScheduledUpdates;

    public void Execute(WorldTickContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        growth.Execute(context);
        if (world is null || perturbations.Count == 0)
        {
            return;
        }

        foreach (var rule in perturbations)
        {
            if (rule.Tick != context.Tick)
            {
                continue;
            }

            var changed = rule.Mode == WorldPerturbationMode.Fill
                ? Fill(rule)
                : Clear(rule);
            var payload = JsonSerializer.SerializeToElement(
                new
                {
                    id = rule.Id,
                    mode = rule.Mode == WorldPerturbationMode.Fill ? "fill" : "clear",
                    blocksChanged = changed,
                },
                ProtocolJson.Options);
            context.AddEvent(new EventEnvelope(
                ProtocolVersion.Current.ToString(),
                context.Tick,
                $"perturbation_applied:{rule.Id}:{context.Tick}",
                "perturbation_applied",
                null,
                payload));
        }
    }

    public JsonElement CaptureState() => growth.CaptureState();

    public void RestoreState(JsonElement state) => growth.RestoreState(state);

    public void RestoreEmptyState() => growth.RestoreEmptyState();

    private int Fill(WorldPerturbationRule rule)
    {
        if (rule.MaterialId is not { } materialId)
        {
            return 0;
        }

        var block = new BlockOverride(materialId, 0, IsAir: false);
        var changed = 0;
        for (var y = rule.Y; y < rule.Y + rule.Height; y++)
        {
            for (var x = rule.X; x < rule.X + rule.Width; x++)
            {
                for (var z = rule.MinZ; z <= rule.MaxZ; z++)
                {
                    var coordinate = new BlockCoordinate(x, y, z);
                    if (world!.TryGetBlockOverride(coordinate, out var existing) && existing == block)
                    {
                        continue;
                    }

                    world!.SetBlockOverride(coordinate, block);
                    changed++;
                }
            }
        }

        return changed;
    }

    private int Clear(WorldPerturbationRule rule)
    {
        var targets = world!.EnumerateOverrides()
            .Where(entry =>
                entry.Key.X >= rule.X &&
                entry.Key.X < rule.X + rule.Width &&
                entry.Key.Y >= rule.Y &&
                entry.Key.Y < rule.Y + rule.Height &&
                entry.Key.Z >= rule.MinZ &&
                entry.Key.Z <= rule.MaxZ &&
                (rule.MaterialId is not { } filter || entry.Value.MaterialId == filter))
            .Select(static entry => entry.Key)
            .OrderBy(static coordinate => coordinate.X)
            .ThenBy(static coordinate => coordinate.Y)
            .ThenBy(static coordinate => coordinate.Z)
            .ToArray();
        var changed = 0;
        foreach (var coordinate in targets)
        {
            if (world.RemoveBlockOverride(coordinate))
            {
                changed++;
            }
        }

        return changed;
    }
}
