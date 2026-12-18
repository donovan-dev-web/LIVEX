// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Text.Json;
using Prism.Contracts;
using Simulation.Console.Integration;
using Simulation.Core.Cognition;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Perception;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;
using WorldType = Simulation.Core.World.PrismWorldAdapter;

namespace Simulation.Console.Tests;

/// <summary>
/// REV-145 : le rayon de perception de PRISM est un disque 2D qui ignore la
/// composante de marche. Le filtre à l'écriture (observation → croyance) ne crée
/// plus de croyance de gisement hors composante — cas de la mesa de REV-144,
/// reconstitué ici par deux plateaux séparés d'une marche infranchissable — et
/// ne change ni les décisions ni l'empreinte couplée, car `Reachable` écartait
/// déjà ces croyances comme cibles.
/// </summary>
public sealed class PrismComponentBeliefFilterTests
{
    private static PrismWorldGrid TwoComponentGrid()
    {
        const int width = 8;
        const int height = 8;
        var columns = new object[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // Deux plateaux : x 0–3 à z=10 (pieds 11), x 4–7 à z=20 (pieds 21).
                // L'écart de 10 blocs dépasse la montée maximale de 1 : deux composantes.
                columns[(y * width) + x] = new { surfaceZ = x < 4 ? 10 : 20, materialId = 1 };
            }
        }

        JsonElement snapshot = JsonSerializer.SerializeToElement(
            new { width, height, verticalSize = 64, surfaceColumns = columns },
            ProtocolJson.Options);
        Assert.True(PrismWorldGrid.TryParse(snapshot, out PrismWorldGrid? grid, out string? error), error);
        return grid!;
    }

    private static (SimulationLoop Loop, Entity Entity) BuildLoop(Position position)
    {
        SimulationOptions options = ConfigLoader.LoadDefaults();
        options.Resources.Localized = true;
        var world = new WorldType(new WorldSize(64, 64), spatialCellSize: 8);
        var entity = new Entity(
            new EntityId(7),
            "Entité A",
            name: null,
            position,
            TraitSet.NeutralAll,
            bornAt: 0);
        world.AddEntity(entity);
        return (new SimulationLoop(world, Xoshiro256StarStar.Create(7), options), entity);
    }

    private static Observation Node(string label, Position position, ulong tick) =>
        new(
            entityId: 0,
            entityType: "node",
            position,
            confidence: 1.0,
            tick,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["label"] = label,
                ["amount"] = "1",
            });

    [Fact]
    public void OutOfComponentNodeObservation_CreatesNoBelief()
    {
        PrismWalkableMap map = PrismWalkableMap.Build(TwoComponentGrid());
        Assert.Equal(2, map.ComponentCount);
        Assert.True(map.CanReach(1, 1, 2, 1));
        Assert.False(map.CanReach(1, 1, 5, 5));

        (SimulationLoop loop, Entity entity) = BuildLoop(new Position(1.5, 1.5));
        loop.Cognition.Reachability = map;

        Observation inComponent = Node("resource-water-1", new Position(2.5, 1.5), tick: 1);
        Observation outOfComponent = Node("resource-water-2", new Position(5.5, 5.5), tick: 1);
        loop.Cognition.ApplyExternalObservations(
            entity,
            [inComponent, outOfComponent],
            currentTick: 1);

        MindState mind = loop.Cognition.MindOf(entity.Id.Value);
        Assert.True(mind.Beliefs.TryGetCurrent("node-resource-water-1", KnowledgeBuilder.NodeStatePredicate, out _));
        Assert.False(mind.Beliefs.TryGetCurrent("node-resource-water-2", KnowledgeBuilder.NodeStatePredicate, out _));
        Assert.DoesNotContain(mind.Beliefs.All, belief => belief.Fact.Subject == "node-resource-water-2");

        // Le souvenir d'observation reste écrit comme avant (la mémoire est bornée et
        // relit ses gisements à travers `Reachable`) : le filtre ne touche que la croyance.
        IReadOnlyList<MemoryRecall> memories = mind.Memory.Recall(MemoryCategory.Observation, 1);
        Assert.Contains(memories, recall => recall.Entry.Content.Contains("resource-water-1", StringComparison.Ordinal));
        Assert.Contains(memories, recall => recall.Entry.Content.Contains("resource-water-2", StringComparison.Ordinal));
    }

    [Fact]
    public void WithoutAReachabilityMap_OutOfComponentObservation_IsStillStored()
    {
        (SimulationLoop loop, Entity entity) = BuildLoop(new Position(1.5, 1.5));
        Observation outOfComponent = Node("resource-water-2", new Position(5.5, 5.5), tick: 1);
        loop.Cognition.ApplyExternalObservations(entity, [outOfComponent], currentTick: 1);

        MindState mind = loop.Cognition.MindOf(entity.Id.Value);
        Assert.True(mind.Beliefs.TryGetCurrent("node-resource-water-2", KnowledgeBuilder.NodeStatePredicate, out _));
    }

    [Fact]
    public void FilteringOutOfComponentBeliefs_DoesNotChangeDecisionsOrCoupledFingerprint()
    {
        PrismWalkableMap map = PrismWalkableMap.Build(TwoComponentGrid());
        const ulong lastTick = 30;
        Observation inComponent = Node("resource-water-1", new Position(2.5, 1.5), tick: 1);
        Observation outOfComponent = Node("resource-water-2", new Position(5.5, 5.5), tick: 1);

        // Ancien comportement : les deux croyances naissent (la carte n'est pas
        // consultée à l'écriture), puis la cognition décide avec la carte.
        (SimulationLoop oldLoop, Entity oldEntity) = BuildLoop(new Position(1.5, 1.5));
        oldLoop.Cognition.ApplyExternalObservations(oldEntity, [inComponent, outOfComponent], currentTick: 1);
        oldLoop.Cognition.Reachability = map;

        // Nouveau comportement : la carte est posée avant l'application, la
        // croyance hors composante n'est pas créée.
        (SimulationLoop newLoop, Entity newEntity) = BuildLoop(new Position(1.5, 1.5));
        newLoop.Cognition.Reachability = map;
        newLoop.Cognition.ApplyExternalObservations(newEntity, [inComponent, outOfComponent], currentTick: 1);

        Assert.Contains(
            oldLoop.Cognition.MindOf(oldEntity.Id.Value).Beliefs.All,
            belief => belief.Fact.Subject == "node-resource-water-2");
        Assert.DoesNotContain(
            newLoop.Cognition.MindOf(newEntity.Id.Value).Beliefs.All,
            belief => belief.Fact.Subject == "node-resource-water-2");

        for (ulong tick = 1; tick <= lastTick; tick++)
        {
            IReadOnlyList<DecisionRecord> oldDecisions = oldLoop.Cognition.StepCoupled(tick);
            IReadOnlyList<DecisionRecord> newDecisions = newLoop.Cognition.StepCoupled(tick);
            Assert.Equal(oldDecisions.Count, newDecisions.Count);
            for (int index = 0; index < oldDecisions.Count; index++)
            {
                Assert.Equal(Describe(oldDecisions[index]), Describe(newDecisions[index]));
            }
        }

        Assert.Equal(
            CoupledFingerprint.Compute(oldLoop, lastTick),
            CoupledFingerprint.Compute(newLoop, lastTick));
    }

    private static string Describe(DecisionRecord decision) =>
        string.Join(
            "|",
            decision.Tick.ToString(CultureInfo.InvariantCulture),
            decision.EntityId.ToString(CultureInfo.InvariantCulture),
            decision.State.ToString(),
            decision.Chosen.ToString(),
            decision.Missing ? "1" : "0",
            decision.Utility?.ToString("R", CultureInfo.InvariantCulture) ?? "-",
            decision.Target?.Canonical ?? "-",
            string.Join(
                ",",
                decision.Scores.Select(score => string.Create(
                    CultureInfo.InvariantCulture,
                    $"{score.Kind}:{score.Benefit:R}:{score.Cost:R}:{score.Risk:R}:{score.Confidence:R}:{score.Urgency:R}:{score.Utility:R}"))),
            string.Join(",", decision.RejectedKinds.Select(kind => kind.ToString())));
}
