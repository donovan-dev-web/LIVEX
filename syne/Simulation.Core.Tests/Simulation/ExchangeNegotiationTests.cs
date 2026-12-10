// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Cognition;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Persistence;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Core.Tests;

public sealed class ExchangeNegotiationTests
{
    [Fact]
    public void BilateralExchangeRequiresUsefulOfferAndPersistsAcceptedSettlement()
    {
        SimulationOptions options = ConfigLoader.LoadDefaults();
        options.Agents.Needs.HungerRate = 100;
        options.Agents.Needs.ThirstRate = 100;
        options.Communication.IncomprehensionRate = 0;
        options.Communication.MaxSendsPerTick = 10;
        options.Communication.TransmissionRange = 100;
        options.Agents.Actions.Inventory.Enabled = true;
        options.Agents.Actions.Plans.Enabled = true;
        SimulationLoop loop = BuildLoop(options);
        IReadOnlyDictionary<string, ExchangeItemProfile> items = new Dictionary<string, ExchangeItemProfile>(StringComparer.Ordinal)
        {
            ["water_bucket"] = new("water_bucket", SatisfiesHunger: false, SatisfiesThirst: true),
            ["wheat"] = new("wheat", SatisfiesHunger: true, SatisfiesThirst: false),
        };

        loop.Cognition.StepCoupled(1, items);
        loop.Cognition.ApplyExternalInventory(loop.World.Entities[0], new Dictionary<string, int>
        {
            ["water_bucket"] = 2,
        });
        loop.Cognition.ApplyExternalInventory(loop.World.Entities[1], new Dictionary<string, int>
        {
            ["wheat"] = 2,
        });
        loop.Cognition.MindOf(1).Trust.Reward(2, 1.0);

        var target = new GoalTarget("entity", 2, "entity-2", new Position(80, 50), 1, 1.0);
        var decision = new DecisionRecord(
            1,
            1,
            Deliberated: true,
            Interrupted: false,
            DesireKind.Trade,
            Utility: 1.0,
            Scores: [],
            Target: target);
        Assert.True(loop.Cognition.TryCreateTradeOffer(decision, recipientId: 2));

        loop.Cognition.StepCoupled(2, items);
        Assert.Single(loop.Cognition.MindOf(2).Communication.ReceivedThisTick());
        loop.Cognition.StepCoupled(3, items);
        ExchangeSettlement settlement = Assert.Single(loop.Cognition.PendingExchangeSettlements);
        Assert.Equal("water_bucket", settlement.Offer.OfferedItem);
        Assert.Equal("wheat", settlement.RequestedItem);
        Assert.Equal(2UL, settlement.Offer.RecipientId);

        SimulationSnapshot snapshot = SimulationSnapshotCodec.CaptureCognition(loop);
        SimulationSnapshot roundTrip = SimulationSnapshotCodec.FromJson(SimulationSnapshotCodec.ToJson(snapshot));
        SimulationLoop restored = BuildLoop(options);
        SimulationSnapshotRestorer.RestoreCognition(restored, roundTrip);

        ExchangeSettlement restoredSettlement = Assert.Single(restored.Cognition.PendingExchangeSettlements);
        Assert.Equal(settlement, restoredSettlement);
        restored.Cognition.CompleteExchangeSettlement(settlement.Offer.OfferId);
        Assert.Empty(restored.Cognition.PendingExchangeSettlements);
    }

    [Fact]
    public void TradeOfferIsNotCreatedWithoutAnObservedSurplus()
    {
        SimulationOptions options = ConfigLoader.LoadDefaults();
        options.Agents.Needs.HungerRate = 100;
        options.Agents.Actions.Inventory.Enabled = true;
        options.Agents.Actions.Plans.Enabled = true;
        SimulationLoop loop = BuildLoop(options);
        loop.Cognition.StepCoupled(1, new Dictionary<string, ExchangeItemProfile>(StringComparer.Ordinal)
        {
            ["water_bucket"] = new("water_bucket", SatisfiesHunger: false, SatisfiesThirst: true),
        });
        loop.Cognition.ApplyExternalInventory(loop.World.Entities[0], new Dictionary<string, int>
        {
            ["water_bucket"] = 1,
        });
        loop.Cognition.MindOf(1).Trust.Reward(2, 1.0);

        var target = new GoalTarget("entity", 2, "entity-2", new Position(80, 50), 1, 1.0);
        var decision = new DecisionRecord(
            1,
            1,
            Deliberated: true,
            Interrupted: false,
            DesireKind.Trade,
            Utility: 1.0,
            Scores: [],
            Target: target);

        Assert.False(loop.Cognition.TryCreateTradeOffer(decision, recipientId: 2));
        Assert.Equal(0, loop.Cognition.MindOf(1).Communication.OutgoingCount);
    }

    private static SimulationLoop BuildLoop(SimulationOptions options)
    {
        var world = new PrismWorldAdapter(new WorldSize(500, 500));
        world.AddEntity(MakeEntity(1, new Position(50, 50)));
        world.AddEntity(MakeEntity(2, new Position(80, 50)));
        return new SimulationLoop(world, Xoshiro256StarStar.Create(7), options);
    }

    private static Entity MakeEntity(ulong id, Position position) =>
        new(new EntityId(id), "Agent", name: null, position, TraitSet.NeutralAll, bornAt: 0);
}
