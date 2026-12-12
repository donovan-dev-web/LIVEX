// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests de l'étape cognitive du mode couplé (P9) : délibération seule,
//        aucune exécution locale, décisions retournées au monde externe.

using Simulation.Core.Cognition;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Perception;
using Simulation.Core.Prng;
using Simulation.Core.Social;
using Simulation.Core.World;
using Xunit;
using WorldType = Simulation.Core.World.PrismWorldAdapter;

namespace Simulation.Core.Tests;

public sealed class CoupledStepTests
{
    private static SimulationOptions Options() => ConfigLoader.LoadDefaults();

    private static Entity MakeEntity(ulong id, Position position, TraitSet traits) =>
        new(new EntityId(id), "Entité A", name: null, position, traits, bornAt: 0);

    private static (WorldType World, SimulationLoop Loop, Entity[] Entities) BuildLoop(
        Action<SimulationOptions>? configure = null,
        Func<ulong, TraitSet>? traits = null)
    {
        var world = new WorldType(new WorldSize(500, 500));
        SimulationOptions options = Options();
        configure?.Invoke(options);
        Entity[] entities =
        [
            MakeEntity(1, new Position(50, 50), traits?.Invoke(1) ?? TraitSet.NeutralAll),
            MakeEntity(2, new Position(80, 50), traits?.Invoke(2) ?? TraitSet.NeutralAll),
            MakeEntity(3, new Position(300, 300), traits?.Invoke(3) ?? TraitSet.NeutralAll),
        ];
        foreach (Entity entity in entities)
        {
            world.AddEntity(entity);
        }

        return (world, new SimulationLoop(world, Xoshiro256StarStar.Create(7), options), entities);
    }

    [Fact]
    public void CoupledClock_AdvancesWorldTickAndTracksSeasonChange()
    {
        (_, SimulationLoop loop, _) = BuildLoop(options =>
        {
            options.World.Seasons.Enabled = true;
            options.World.Seasons.SeasonLengthTicks = 2;
        });

        loop.SetCoupledTick(1);
        loop.TrackCoupledObservations();
        Assert.Equal(1UL, loop.CurrentTick);
        Assert.Empty(loop.LastSeasonChanges);

        loop.ClearSeasonChanges();
        loop.SetCoupledTick(2);
        loop.TrackCoupledObservations();

        Assert.Equal(2UL, loop.CurrentTick);
        Assert.Single(loop.LastSeasonChanges);
    }

    [Fact]
    public void StepCoupled_ReturnsOneDecisionPerAgent()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop();
        Assert.Equal(entities.Length, loop.World.Entities.Count);

        // Délibération à fréquence configurable — 10 ticks, (tick + id) % 10 == 0 —
        // donc chaque agent délibère une fois sur la fenêtre.
        var decisions = new List<DecisionRecord>();
        for (ulong tick = 1; tick <= 10; tick++)
        {
            decisions.AddRange(loop.Cognition.StepCoupled(tick));
        }

        Assert.Equal(
            [1UL, 2UL, 3UL],
            decisions.Select(decision => decision.EntityId).Distinct().Order().ToArray());
        Assert.All(decisions, decision => Assert.False(decision.Missing));
        Assert.All(decisions, decision => Assert.True(decision.Tick is >= 1 and <= 10));
    }

    [Fact]
    public void StepCoupled_ReportsNoDecisionOnAHoldoverTick()
    {
        // Un tick où l'agent ne délibère pas et n'a aucune décision antérieure est
        // une ABSENCE de décision, pas une commande : rien à envoyer à PRISM.
        (_, SimulationLoop loop, _) = BuildLoop();

        Assert.Empty(loop.Cognition.StepCoupled(currentTick: 1));
        Assert.True(loop.Cognition.HasMind(1));
    }

    [Fact]
    public void StepCoupled_NeverMovesAnythingLocally()
    {
        // L'action appartient à PRISM : SYNE décide, il ne déplace pas une seconde
        // fois les agents dans un monde miroir.
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop();
        Position[] before = entities.Select(entity => entity.Position).ToArray();

        for (ulong tick = 1; tick <= 20; tick++)
        {
            loop.Cognition.StepCoupled(tick);
        }

        Assert.Equal(before, entities.Select(entity => entity.Position).ToArray());
    }

    [Fact]
    public void StepCoupled_AdvancesBodyNeeds()
    {
        (_, SimulationLoop loop, _) = BuildLoop();

        loop.Cognition.StepCoupled(currentTick: 1);
        double hungerAfterFirstTick = loop.Cognition.MindOf(1).Needs.Hunger;
        loop.Cognition.StepCoupled(currentTick: 2);

        Assert.True(loop.Cognition.MindOf(1).Needs.Hunger > hungerAfterFirstTick);
    }

    [Fact]
    public void StepCoupled_DeliversMessagesAndUpdatesBeliefs()
    {
        (_, SimulationLoop loop, _) = BuildLoop();
        loop.Cognition.StepCoupled(currentTick: 1);
        loop.Cognition.MindOf(1).Communication.Enqueue(
            CommunicationSystem.CreateMessage(
                senderId: 1,
                targetId: null,
                MessageType.Information,
                "entity|1|50|50|1",
                tick: 2,
                sequence: 1));

        loop.Cognition.StepCoupled(currentTick: 2);

        Assert.Contains(
            loop.Cognition.MindOf(2).Beliefs.All,
            belief => belief.Fact.Subject == "entity-1" && belief.Fact.Predicate == KnowledgeBuilder.EntityPositionPredicate);
    }

    [Fact]
    public void StepCoupled_UsesReceivedResourceKnowledgeOnTheFollowingDecision()
    {
        (_, SimulationLoop informed, _) = BuildLoop(options =>
        {
            options.Resources.Localized = true;
            options.Agents.Actions.Deliberation.IntervalTicks = 1;
            options.Agents.Needs.HungerRate = 100;
        });
        (_, SimulationLoop control, _) = BuildLoop(options =>
        {
            options.Resources.Localized = true;
            options.Agents.Actions.Deliberation.IntervalTicks = 1;
            options.Agents.Needs.HungerRate = 100;
        });
        informed.Cognition.StepCoupled(currentTick: 1);
        control.Cognition.StepCoupled(currentTick: 1);
        informed.Cognition.MindOf(1).Communication.Enqueue(
            CommunicationSystem.CreateMessage(
                senderId: 1,
                targetId: 2,
                MessageType.Information,
                "node|resource-food-1|300.00|300.00|10.0|1.000",
                tick: 2,
                sequence: 1));

        informed.Cognition.StepCoupled(currentTick: 2);
        control.Cognition.StepCoupled(currentTick: 2);
        var informedDecision = informed.Cognition.StepCoupled(currentTick: 3)
            .Single(decision => decision.EntityId == 2);
        var controlDecision = control.Cognition.StepCoupled(currentTick: 3)
            .Single(decision => decision.EntityId == 2);

        // REV-78 : les deux agents poursuivent la faim ; ce qui change, c'est la
        // DESTINATION — le gisement reçu d'un côté, un point de recherche de l'autre.
        Assert.Equal(DesireKind.SeekFood, informedDecision.Chosen);
        Assert.Equal(DesireKind.SeekFood, controlDecision.Chosen);
        Assert.Equal("resource-food-1", informedDecision.Target?.Label);
        Assert.Equal("point", controlDecision.Target?.TargetType);
        Assert.Contains(
            informed.Cognition.MindOf(2).Beliefs.All,
            belief => belief.Fact.Subject == "node-resource-food-1" &&
                      belief.Fact.Predicate == KnowledgeBuilder.NodeStatePredicate);
    }

    [Fact]
    public void StepCoupled_UsesGroupConsensusOnlyWhenAnAgentHasNoValidIndividualChoice()
    {
        (_, SimulationLoop loop, _) = BuildLoop(options =>
        {
            options.Groups.ReviewIntervalTicks = 10;
            options.Groups.MinGroupSize = 3;
        });
        loop.Cognition.StepCoupled(currentTick: 1);

        var minds = new Dictionary<ulong, MindState>();
        foreach (ulong id in new ulong[] { 1, 2, 3 })
        {
            minds[id] = loop.Cognition.MindOf(id);
            minds[id].Intention = new Goal(DesireKind.SeekFood, 1);
            foreach (ulong peerId in new ulong[] { 1, 2, 3 }.Where(peerId => peerId != id))
            {
                minds[id].Trust.Interact(peerId);
            }
        }

        MindState follower = minds[3];
        follower.Beliefs.ApplyObservation(
            new Fact("node-resource-food-1", KnowledgeBuilder.NodeStatePredicate, "300.00,300.00,10"),
            1.0,
            "test",
            loop.Cognition.EffectiveOptions.Agents.Beliefs,
            tick: 10);
        loop.Cognition.Groups.Step(10, minds);
        follower.Intention = null;

        IReadOnlyList<DecisionRecord> decisions = loop.Cognition.StepCoupled(currentTick: 11);

        DecisionRecord decision = Assert.Single(decisions, record => record.EntityId == 3);
        // La décision collective est SeekFood, et le planificateur (actif par
        // défaut depuis ce lot) publie l'étape RÉELLEMENT exécutée : l'agent est
        // déjà à portée du gisement cru, donc l'étape de poursuite est franchie
        // et c'est la consommation sur place (Eat) qui part.
        Assert.Equal(DesireKind.Eat, decision.Chosen);
        Assert.Contains(decision.Evidence!, evidence => evidence.Source == "group_consensus");
        Assert.Equal("node", decision.Target?.TargetType);
    }

    [Fact]
    public void StepCoupled_DecisionsCarryTheExecutedAction()
    {
        // La décision publiée porte l'action retenue (étape de plan comprise),
        // pas seulement l'intention délibérée : c'est elle que le write-back
        // traduit en commande.
        (_, SimulationLoop loop, _) = BuildLoop();

        var decisions = new List<DecisionRecord>();
        for (ulong tick = 1; tick <= 10; tick++)
        {
            decisions.AddRange(loop.Cognition.StepCoupled(tick));
        }

        Assert.NotEmpty(decisions);
        foreach (DecisionRecord decision in decisions)
        {
            MindState mind = loop.Cognition.MindOf(decision.EntityId);
            Assert.Equal(mind.LastDecision!.Value.Kind, decision.Chosen);
        }
    }

    [Fact]
    public void StepCoupled_KeepsTheLocalTrajectoryUntouched()
    {
        // Un run local ne doit pas changer parce que le chemin couplé existe :
        // même graine, mêmes positions, mêmes besoins après le même nombre de
        // ticks de la boucle locale.
        (WorldType worldA, SimulationLoop loopA, _) = BuildLoop();
        (_, SimulationLoop loopB, _) = BuildLoop();

        loopA.AdvanceOneTick();
        loopA.AdvanceOneTick();
        loopB.AdvanceOneTick();
        loopB.AdvanceOneTick();

        Assert.Equal(
            worldA.Entities.Select(entity => entity.Position).ToArray(),
            loopB.World.Entities.Select(entity => entity.Position).ToArray());
        Assert.Equal(loopA.Cognition.MindOf(1).Needs.Hunger, loopB.Cognition.MindOf(1).Needs.Hunger);
    }

    // ── Partage d'une perception en pulsation Information (REV-02, P1 et P3) ──

    private static Observation Seen(ulong entityId, string entityType, double x, double y, ulong tick) =>
        new(entityId, entityType, new Position(x, y), confidence: 1.0, tick,
            new Dictionary<string, string>(StringComparer.Ordinal));

    private static TraitSet Silent()
    {
        var values = TraitSet.TraitNames.ToDictionary(name => name, _ => TraitSet.Neutral, StringComparer.Ordinal);
        values["sociability"] = 0.0;
        return new TraitSet(values);
    }

    [Fact]
    public void EntityObservationRecordsWhatTheOtherAgentDoesWithItsAge()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop();
        var activity = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["x"] = "220",
            ["y"] = "240",
            ["action"] = "Miner",
            ["targetX"] = "221",
            ["targetY"] = "241",
            ["targetZ"] = "31",
        };

        loop.Cognition.ApplyExternalObservations(
            entities[0],
            [new Observation(95, "entity", new Position(220, 240), 1.0, 1, activity)],
            currentTick: 1);

        // REV-60 : le savoir sur autrui vit dans le magasin de croyances, sur le même sujet que sa
        // position, avec la même formule de révision et le même cycle de vie.
        Belief belief = Assert.Single(
            loop.Cognition.MindOf(1).Beliefs.All,
            candidate => candidate.Fact.Subject == "entity-95" &&
                         candidate.Fact.Predicate == KnowledgeBuilder.AgentActivityPredicate);
        Assert.Equal("Miner|221,241,31|0", belief.Fact.Value);
        Assert.Equal(1UL, belief.UpdatedTick);

        loop.Cognition.ApplyExternalObservations(
            entities[0],
            [new Observation(95, "entity", new Position(220, 240), 1.0, 7, activity)],
            currentTick: 7);

        // Une réobservation du même fait confirme le savoir et remet son âge à zéro.
        Assert.Equal(7UL, belief.UpdatedTick);
        Assert.False(belief.IsExpired(7));
        Assert.True(belief.IsExpired(100_000));
    }

    [Fact]
    public void StepCoupled_EmitsInformationPulsesFromAppliedObservations()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(options => options.Communication.ShareObservedFacts = true);
        loop.Cognition.ApplyExternalObservations(
            entities[0], [Seen(99, "node", 120, 120, tick: 1)], currentTick: 1);

        loop.Cognition.StepCoupled(currentTick: 1);

        MessageSent pulse = Assert.Single(loop.Cognition.Communication.LastSent, sent => sent.SenderId == 1);
        Assert.Equal(MessageType.Information, pulse.Type);
        Assert.StartsWith("node|99|", pulse.Payload, StringComparison.Ordinal);
        Assert.Contains(
            loop.Cognition.MindOf(2).Beliefs.All,
            belief => belief.Fact.Subject == "node-99");
    }

    [Fact]
    public void StepCoupled_DoesNotShareAFactItAlreadyBelieves()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(options => options.Communication.ShareObservedFacts = true);
        loop.Cognition.ApplyExternalObservations(
            entities[0], [Seen(2, "entity", 80, 50, tick: 1)], currentTick: 1);
        loop.Cognition.StepCoupled(currentTick: 1);
        Assert.NotEmpty(loop.Cognition.Communication.LastSent);

        // Le même fait est désormais cru : une seconde pulsation n'apprendrait rien.
        loop.Cognition.ApplyExternalObservations(
            entities[0], [Seen(2, "entity", 80, 50, tick: 2)], currentTick: 2);
        loop.Cognition.StepCoupled(currentTick: 2);

        Assert.Empty(loop.Cognition.Communication.LastSent);
    }

    [Fact]
    public void StepCoupled_EmitsAtMostOnePulsePerAgentPerTick()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(options => options.Communication.ShareObservedFacts = true);
        loop.Cognition.ApplyExternalObservations(
            entities[0],
            [Seen(2, "entity", 80, 50, tick: 1), Seen(3, "entity", 300, 300, tick: 1)],
            currentTick: 1);

        loop.Cognition.StepCoupled(currentTick: 1);

        Assert.Single(loop.Cognition.Communication.LastSent, sent => sent.SenderId == 1);
    }

    [Fact]
    public void StepCoupled_EmitsNothingBelowSociabilityThreshold()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(
            options => options.Communication.ShareObservedFacts = true,
            _ => Silent());
        loop.Cognition.ApplyExternalObservations(
            entities[0], [Seen(2, "entity", 80, 50, tick: 1)], currentTick: 1);

        loop.Cognition.StepCoupled(currentTick: 1);

        Assert.Empty(loop.Cognition.Communication.LastSent);
    }

    [Fact]
    public void StepCoupled_SharingDisabled_KeepsNoMessageAndNoTrust()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop();

        for (ulong tick = 1; tick <= 10; tick++)
        {
            loop.Cognition.ApplyExternalObservations(
                entities[0], [Seen(2, "entity", 80, 50, tick)], currentTick: tick);
            loop.Cognition.StepCoupled(tick);
            Assert.Empty(loop.Cognition.Communication.LastSent);
        }

        Assert.Equal(0.0, loop.Cognition.MindOf(1).Trust.TrustWith(2));
    }

    [Fact]
    public void StepCoupled_BeliefFromAPulseCarriesTheSenderAsSource()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(options => options.Communication.ShareObservedFacts = true);
        loop.Cognition.ApplyExternalObservations(
            entities[0], [Seen(99, "node", 120, 120, tick: 1)], currentTick: 1);

        loop.Cognition.StepCoupled(currentTick: 1);

        Belief belief = Assert.Single(
            loop.Cognition.MindOf(2).Beliefs.All,
            candidate => candidate.Fact.Subject == "node-99" &&
                         candidate.Fact.Predicate == KnowledgeBuilder.NodeStatePredicate);
        Assert.Equal("message-1", belief.Source);
    }

    [Fact]
    public void StepCoupled_SharingAndHelpRequestShareTheSameSendBudget()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(options =>
        {
            options.Communication.ShareObservedFacts = true;
            options.Communication.MaxSendsPerTick = 1;
            options.Agents.Actions.Commitments.Enabled = true;
            options.Agents.Needs.HungerRate = 100;
        });

        for (ulong tick = 1; tick <= 19; tick++)
        {
            if (tick == 19)
            {
                // Pulsation de partage déjà en file quand la demande d'aide est créée.
                loop.Cognition.ApplyExternalObservations(
                    entities[0], [Seen(2, "entity", 80, 50, tick)], currentTick: tick);
            }

            loop.Cognition.StepCoupled(tick);
        }

        // Un seul budget : la demande d'aide prend la place du partage au même tick.
        MessageSent only = Assert.Single(loop.Cognition.Communication.LastSent, sent => sent.SenderId == 1);
        Assert.Equal(MessageType.Request, only.Type);
    }

    // ── Confiance par co-présence (REV-02, P2) ──

    private static void ConfigureCoPresence(SimulationOptions options, double radius)
    {
        options.Groups.CoPresenceTrust.Enabled = true;
        options.Groups.CoPresenceTrust.Radius = radius;
        options.Groups.CoPresenceTrust.BonusPerTick = 0.1;
        options.Groups.CoPresenceTrust.Ceiling = 0.5;
    }

    [Fact]
    public void StepCoupled_CoPresenceTrustIsOffByDefault()
    {
        (_, SimulationLoop loop, _) = BuildLoop();

        for (ulong tick = 1; tick <= 30; tick++)
        {
            loop.Cognition.StepCoupled(tick);
        }

        Assert.Equal(0.0, loop.Cognition.MindOf(1).Trust.TrustWith(2));
        Assert.Empty(loop.Cognition.Groups.Active);
    }

    [Fact]
    public void StepCoupled_CoPresenceTrustRaisesReciprocalTrustWithinRadius()
    {
        (_, SimulationLoop loop, _) = BuildLoop(options => ConfigureCoPresence(options, radius: 40));

        for (ulong tick = 1; tick <= 30; tick++)
        {
            loop.Cognition.StepCoupled(tick);
        }

        double near = loop.Cognition.MindOf(1).Trust.TrustWith(2);
        Assert.True(near > 0.0, "deux voisins doivent gagner une confiance réciproque");
        Assert.True(near <= loop.Cognition.EffectiveOptions.Groups.CoPresenceTrust.Ceiling);
        Assert.Equal(near, loop.Cognition.MindOf(2).Trust.TrustWith(1), 12);
        Assert.Equal(0.0, loop.Cognition.MindOf(1).Trust.TrustWith(3));
    }

    [Fact]
    public void StepCoupled_CoPresenceTrustIgnoresAgentsOutOfRadius()
    {
        (_, SimulationLoop loop, _) = BuildLoop(options => ConfigureCoPresence(options, radius: 10));

        for (ulong tick = 1; tick <= 30; tick++)
        {
            loop.Cognition.StepCoupled(tick);
        }

        Assert.Equal(0.0, loop.Cognition.MindOf(1).Trust.TrustWith(2));
        Assert.Equal(0.0, loop.Cognition.MindOf(2).Trust.TrustWith(1));
    }

    [Fact]
    public void StepCoupled_CoPresenceTrustFormsAGroupWithoutAnyMessage()
    {
        (_, SimulationLoop loop, Entity[] entities) = BuildLoop(options => ConfigureCoPresence(options, radius: 400));

        // Une croyance commune (même gisement) fournit l'affinité exigée par la
        // liaison : la co-présence seule ne lie pas deux agents sans partage.
        Observation node = Seen(99, "node", 120, 120, tick: 1);
        foreach (Entity entity in entities)
        {
            loop.Cognition.ApplyExternalObservations(entity, [node], currentTick: 1);
        }

        for (ulong tick = 1; tick <= 20; tick++)
        {
            loop.Cognition.StepCoupled(tick);
            Assert.Empty(loop.Cognition.Communication.LastSent);
        }

        Group group = Assert.Single(loop.Cognition.Groups.Active);
        Assert.Equal(3, group.Members.Count);
    }
}
