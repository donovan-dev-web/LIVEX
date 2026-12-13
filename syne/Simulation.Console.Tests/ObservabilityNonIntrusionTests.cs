// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Preuves de clôture de l'observabilité (SYNE-081 / SYNE-082) : SYNE-081 — anti-triche : l'observation
//        (capture snapshot + événements + diffusion) ne modifie rien du monde simulé ; un run observé et un run
//        témoin identiques produisent la même trajectoire bit-à-bit.

using System.Globalization;
using System.Text;
using Prism.Contracts;
using Simulation.Console.Integration;
using Simulation.Console.Observability;
using Simulation.Core.Cognition;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Persistence;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;
using WorldType = Simulation.Core.World.PrismWorldAdapter;

namespace Simulation.Console.Tests;

/// <summary>
/// Preuves de clôture de l'observabilité (SYNE-081 / SYNE-082) :
/// <list type="bullet">
/// <item>SYNE-081 — anti-triche : l'observation (capture snapshot + événements +
/// diffusion) ne modifie **rien** du monde simulé ; un run observé et un run
/// témoin identiques produisent la même trajectoire bit-à-bit.</item>
/// <item>SYNE-082 — le flux diffusé est déterministe : deux runs observés de même
/// seed produisent des trames JSON **textuellement identiques**, donc un flux
/// consommable par ECHOS de façon reproductible.</item>
/// </list>
/// Le sink en mémoire exerce le chemin complet de production (WorldSnapshot.Capture,
/// EventSensor, ObservabilitySerializer) sans réseau — la diffusion socket étant
/// triviale côté mutation (testée indépendamment par ObservabilityServerWireTests).
/// </summary>
public class ObservabilityNonIntrusionTests
{
    private const ulong FnvOffsetBasis = 14695981039346656037UL;
    private const ulong FnvPrime = 1099511628211UL;

    /// <summary>Sink de diffusion en mémoire (enregistre la séquence exacte des trames).</summary>
    private sealed class RecordingSink : IObservabilitySink
    {
        public List<string> Frames { get; } = new();

        public Task BroadcastAsync(string text)
        {
            Frames.Add(text);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Journal de trajectoire (déterministe) : mêmes lignes que
    /// <c>DeterminismRegressionTests.BuildPerceptionLog</c>, mais recueillies par
    /// incrément pour pouvoir intercaler l'émission sur le run observé.
    /// </summary>
    private sealed class TrajectoryRecorder
    {
        private readonly StringBuilder _log = new();

        public string Text => _log.ToString();

        /// <summary>Append une ligne par entité à partir de l'état courant.</summary>
        public void Record(SimulationLoop loop)
        {
            foreach (Entity entity in loop.World.Entities.OrderBy(e => e.Id.Value))
            {
                MindState mind = loop.Cognition.MindOf(entity.Id.Value);
                _log.Append(loop.CurrentTick.ToString(CultureInfo.InvariantCulture));
                _log.Append(';');
                _log.Append(entity.Id.Value);
                _log.Append(';');
                _log.Append(mind.Memory.Recall(loop.CurrentTick).Count.ToString(CultureInfo.InvariantCulture));
                _log.Append(';');
                _log.Append(mind.Intention?.Kind ?? DesireKind.Idle);
                _log.Append(';');
                foreach (MemoryRecall recall in mind.Memory.Recall(MemoryCategory.Observation, loop.CurrentTick).Take(8))
                {
                    _log.Append(recall.Entry.Content);
                    _log.Append('|');
                }

                _log.Append('\n');
            }
        }
    }

    private static SimulationLoop BuildScenario(
        ulong seed,
        ulong entityCount,
        Action<SimulationOptions>? configure = null)
    {
        var world = new WorldType(new WorldSize(500, 500), spatialCellSize: 50);

        Xoshiro256StarStar rng = Xoshiro256StarStar.Create(seed);
        for (ulong i = 1; i <= entityCount; i++)
        {
            (Entity entity, rng) = EntityFactory.CreateNext(EntityTemplate.DefaultA, world, rng, i, bornAt: 0);
            world.AddEntity(entity);
        }

        SimulationOptions options = ConfigLoader.LoadDefaults();
        configure?.Invoke(options);
        return new SimulationLoop(world, rng, options);
    }

    private static ulong Fnv1a(string text)
    {
        ulong hash = FnvOffsetBasis;
        foreach (byte value in Encoding.UTF8.GetBytes(text))
        {
            hash ^= value;
            hash *= FnvPrime;
        }

        return hash;
    }

    [Fact]
    public async Task ObservedRun_MatchesTwinPlainRun_TrajectoryUnchanged()
    {
        // SYNE-081 : brancher l'émetteur complet ne modifie pas la trajectoire.
        SimulationLoop plain = BuildScenario(12345, entityCount: 25);
        var plainRec = new TrajectoryRecorder();
        for (int tick = 1; tick <= 150; tick++)
        {
            plain.AdvanceOneTick();
            plainRec.Record(plain);
        }

        SimulationLoop observed = BuildScenario(12345, entityCount: 25);
        var sink = new RecordingSink();
        var emitter = new ObservabilityTickEmitter(observed, seed: 12345, sink);
        var observedRec = new TrajectoryRecorder();
        for (int tick = 1; tick <= 150; tick++)
        {
            observed.AdvanceOneTick();
            observedRec.Record(observed);
            await emitter.EmitCurrentTickAsync();
        }

        Assert.Equal(150ul, observed.CurrentTick);
        Assert.True(sink.Frames.Count > 10, "le flux observé doit contenir des trames diffusées");
        Assert.Equal(plainRec.Text, observedRec.Text);           // bit-à-bit
        Assert.Equal(Fnv1a(plainRec.Text), Fnv1a(observedRec.Text)); // hash épinglable
    }

    [Fact]
    public void PlainRun_StillReproducesThePinnedPerceptionChecksum()
    {
        // Garde-fou transverse : la preuve d'anti-intrusion s'appuie sur un journal
        // identique à celui de DeterminismRegressionTests ; vérifie la cohérence.
        // Empreinte recalée par REV-73 (12 décembre 2026) : la pile COMPLÈTE est
        // devenue le défaut (connaissance, planificateur, plans, inventaire,
        // saillance, engagements, désirs instrumentaux, saisons, territoires,
        // co-présence, relais). 0x61d66ce1d9143f2d (REV-39) → **0x1154163047aa036c**.
        // Empreinte recalée par REV-78 (12 décembre 2026) : la recherche motivée,
        // la règle « une intention sans exécution n'est pas candidate » et le repère
        // d'exploration (le plus ancien gisement cru) changent la trajectoire locale de
        // ce scénario. 0x1154163047aa036c → **0x67b8fcc909665b19**, mesurée deux fois.
        // Le `stateChecksum` de la CLI de référence et l'ablation `salience` ne bougent
        // pas (modèle global). Historique antérieur : 0xc8116c934c424b28
        // (réalignement 0.16.0), 0xf4aaa2733e491935 (calibration B1),
        // 0x46769cfb11c8b3a7 (D1), 0xdb57f58566418f5d (0.12.0). Toute divergence avec
        // la trajectoire de référence est un signal d'intrusion de l'observabilité.
        SimulationLoop loop = BuildScenario(12345, entityCount: 25);
        var rec = new TrajectoryRecorder();
        for (int tick = 1; tick <= 200; tick++)
        {
            loop.AdvanceOneTick();
            rec.Record(loop);
        }

        // Empreinte recalée par REV-99 : le récit mémorisé d'un fait de terrain
        // porte son libellé, et la mémoire peut désormais rendre une parcelle ou
        // une source de graine. La forme des traces change, pas la loi de décision.
        // 0x67b8fcc909665b19 → **0xc541fa8de3bd75fb**, mesurée deux fois.
        Assert.Equal("0xc541fa8de3bd75fb", $"0x{Fnv1a(rec.Text):x16}");
    }

    [Fact]
    public async Task ObservedRuns_SameSeed_ProduceIdenticalFrameStream()
    {
        // SYNE-082 : le flux (snapshot + événements) est déterministe → le même
        // seed produit des trames identiques, donc une ingestion ECHOS reproductible.
        var sinkA = new RecordingSink();
        var emitterA = new ObservabilityTickEmitter(BuildScenario(7, entityCount: 20), seed: 7, sinkA);
        await emitterA.RunAsync(120);

        var sinkB = new RecordingSink();
        var emitterB = new ObservabilityTickEmitter(BuildScenario(7, entityCount: 20), seed: 7, sinkB);
        await emitterB.RunAsync(120);

        Assert.Equal(120ul, emitterA.TicksEmitted);
        Assert.Equal(120ul, emitterB.TicksEmitted);
        Assert.Equal(sinkA.Frames.Count, sinkB.Frames.Count);
        Assert.True(sinkA.Frames.Count > 100, "un run 120 ticks doit produire un flux volumineux");

        for (int i = 0; i < sinkA.Frames.Count; i++)
        {
            Assert.Equal(sinkA.Frames[i], sinkB.Frames[i]);
        }

        Assert.Equal(Fnv1a(string.Concat(sinkA.Frames)), Fnv1a(string.Concat(sinkB.Frames)));
    }

    // ── Observableur du run couplé (REV-02, décision P4) ──

    /// <summary>Sink sans abonné : l'émetteur doit alors sauter la capture du snapshot.</summary>
    private sealed class MuteSink : IObservabilitySink, IObservabilityDemand
    {
        public bool HasSubscribers => false;

        public Task BroadcastAsync(string text) => Task.CompletedTask;
    }

    /// <summary>
    /// Exécute une boucle couplée minimale — délibération seule, hôte muet, aucune
    /// commande — avec ou sans émission d'observabilité après chaque tick. C'est
    /// exactement la forme du chemin de production, sans réseau ni PRISM réel.
    /// </summary>
    private static async Task<(SimulationLoop Loop, PrismCoupledRunResult Run)> RunCoupledTicksAsync(
        ulong seed,
        int ticks,
        IObservabilitySink? sink)
    {
        SimulationLoop loop = BuildScenario(seed, entityCount: 5);
        ObservabilityTickEmitter? emitter = sink is null
            ? null
            : new ObservabilityTickEmitter(loop, seed, sink);

        Func<long, IReadOnlyList<ObservationEnvelope>, IReadOnlyList<CommandEnvelope>> decide =
            (tick, _) =>
            {
                loop.Cognition.StepCoupled((ulong)tick);
                return [];
            };
        Func<TickRequest, CancellationToken, Task<TickResult>> step =
            (request, _) => Task.FromResult(
                new TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], []));

        var runner = new PrismCoupledRunner(
            step,
            decide: decide,
            onTickApplied: emitter is null ? null : (_, _) => emitter.EmitCurrentTickAsync());

        PrismCoupledRunResult run = await runner.RunAsync(ticks, startTick: 1);
        return (loop, run);
    }

    [Fact]
    public async Task CoupledTickPublishesSnapshotDecisionsAndMessages()
    {
        SimulationLoop loop = BuildScenario(4242, entityCount: 4);
        var sink = new RecordingSink();
        var emitter = new ObservabilityTickEmitter(loop, seed: 4242, sink);

        Entity first = loop.World.Entities.OrderBy(entity => entity.Id.Value).First();
        loop.Cognition.StepCoupled(currentTick: 1);

        // Pulsation produite par le système, pas injectée dans la file de ticks :
        // on vérifie le flux émis, pas la décision qui l'a créée.
        loop.Cognition.MindOf(first.Id.Value).Communication.Enqueue(
            CommunicationSystem.CreateMessage(
                first.Id.Value,
                targetId: null,
                MessageType.Information,
                "entity|1|10.00|10.00|1.000",
                tick: 2,
                sequence: 1));
        loop.Cognition.StepCoupled(currentTick: 2);

        await emitter.EmitCurrentTickAsync();

        string stream = string.Concat(sink.Frames);
        Assert.Contains("\"snapshot\"", stream, StringComparison.Ordinal);
        Assert.Contains("\"tick_summary\"", stream, StringComparison.Ordinal);
        Assert.Contains("\"decision_made\"", stream, StringComparison.Ordinal);
        Assert.Contains("\"message_sent\"", stream, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CoupledRunWithAndWithoutSubscriberHasTheSameFingerprint()
    {
        (SimulationLoop muted, PrismCoupledRunResult mutedRun) =
            await RunCoupledTicksAsync(seed: 99, ticks: 20, sink: new MuteSink());
        (SimulationLoop observed, PrismCoupledRunResult observedRun) =
            await RunCoupledTicksAsync(seed: 99, ticks: 20, sink: new RecordingSink());

        Assert.True(mutedRun.Succeeded);
        Assert.True(observedRun.Succeeded);
        Assert.Equal(CoupledFingerprint.Compute(muted, 20), CoupledFingerprint.Compute(observed, 20));
        Assert.Equal(RunIdentity.StateHash(muted), RunIdentity.StateHash(observed));
    }

    [Fact]
    public async Task PublishingConsumesNoRandomDraw()
    {
        (SimulationLoop muted, _) = await RunCoupledTicksAsync(seed: 31, ticks: 15, sink: new MuteSink());
        (SimulationLoop observed, _) = await RunCoupledTicksAsync(seed: 31, ticks: 15, sink: new RecordingSink());

        muted.Rng.NextUInt64(out ulong plainTail);
        observed.Rng.NextUInt64(out ulong observedTail);

        Assert.Equal(plainTail, observedTail);
    }

    [Fact]
    public async Task EmitterAdvancesNoTick()
    {
        // `RunAsync` avancerait la simulation ; le chemin couplé appelle
        // `EmitCurrentTickAsync`, qui publie le tick courant sans le déplacer.
        SimulationLoop loop = BuildScenario(5, entityCount: 3);
        var emitter = new ObservabilityTickEmitter(loop, seed: 5, new RecordingSink());

        await emitter.EmitCurrentTickAsync();

        Assert.Equal(0UL, loop.CurrentTick);
        Assert.Equal(1UL, emitter.TicksEmitted);
    }

    [Fact]
    public async Task TickBuffersAreDrainedWithoutSubscriber()
    {
        var world = new WorldType(new WorldSize(500, 500));
        var options = new SimulationOptions();
        // Une saison par tick : le tick 1 produit un changement de saison, donc
        // une entrée dans le tampon d'observabilité à drainer.
        options.World.Seasons.SeasonLengthTicks = 1;
        world.AddEntity(new Entity(
            new EntityId(1), "Entité", null, new Position(10, 10), TraitSet.NeutralAll, bornAt: 0));
        var loop = new SimulationLoop(world, Xoshiro256StarStar.Create(11), options);
        loop.AdvanceOneTick();

        Assert.NotEmpty(loop.LastSeasonChanges);

        var emitter = new ObservabilityTickEmitter(loop, seed: 11, new MuteSink());
        await emitter.EmitCurrentTickAsync();

        Assert.Empty(loop.LastSeasonChanges);
    }
}
