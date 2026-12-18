// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests du point de reprise couplé (SYNE-225) : snapshot SYNE aligné sur un checkpoint PRISM.

using System.Text.Json;
using Prism.Contracts;
using Simulation.Console.Integration;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Persistence;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class CoupledCheckpointStoreTests : IDisposable
{
    private const string TestContentHash = "test-content-hash";
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "livex-coupled-tests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static (SimulationLoop Loop, Entity Entity) Build()
    {
        SimulationOptions options = ConfigLoader.LoadDefaults();
        var world = new PrismWorldAdapter(new WorldSize(500, 500), spatialCellSize: 50);
        Xoshiro256StarStar rng = Xoshiro256StarStar.Create(77);
        (Entity entity, Xoshiro256StarStar next) =
            EntityFactory.CreateNext(EntityTemplate.DefaultA, world, rng, 1, bornAt: 0);
        world.AddEntity(entity);
        var loop = new SimulationLoop(world, next, options);
        loop.AdvanceOneTick();
        return (loop, entity);
    }

    private string SaveCheckpoint(
        string checkpointId,
        long tick,
        SimulationLoop loop,
        IReadOnlyList<ObservationEnvelope>? previousObservations = null)
    {
        string path = CoupledCheckpointStore.Save(
            _directory,
            checkpointId,
            tick,
            loop,
            TestContentHash,
            previousObservations);
        CoupledCheckpointStore.Commit(_directory, checkpointId, tick, TestContentHash);
        return path;
    }

    [Fact]
    public void SaveThenLoadReturnsTheSameState()
    {
        (SimulationLoop loop, Entity entity) = Build();
        loop.Cognition.MindOf(entity.Id.Value).Needs.ExertEnergy(7.0);

        string path = SaveCheckpoint("r2-2499", tick: 2499, loop);

        Assert.True(File.Exists(path));
        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "r2-2499", expectedTick: 2499, expectedContentHash: TestContentHash);
        Assert.True(load.Succeeded, load.Error);
        Assert.Equal("r2-2499", load.Checkpoint!.CheckpointId);
        Assert.Equal(2499, load.Checkpoint.Tick);
        Assert.Equal(CoupledFingerprint.Compute(loop, lastTick: 2499), load.Checkpoint.Fingerprint);
    }

    [Fact]
    public void SaveThenLoadPreservesTheObservationsNeededByTheNextDecision()
    {
        (SimulationLoop loop, Entity entity) = Build();
        ObservationEnvelope observation = CreateObservation(tick: 2499, entity.Id.Value);

        SaveCheckpoint("r2-2499", tick: 2499, loop, [observation]);
        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "r2-2499", expectedTick: 2499, expectedContentHash: TestContentHash);

        Assert.True(load.Succeeded, load.Error);
        ObservationEnvelope restored = Assert.Single(load.Checkpoint!.PreviousObservations!);
        Assert.Equal(observation.Tick, restored.Tick);
        Assert.Equal(observation.AgentId, restored.AgentId);
        Assert.Equal(observation.Changes.GetRawText(), restored.Changes.GetRawText());
        Assert.Equal(observation.Self.GetRawText(), restored.Self.GetRawText());
    }

    [Fact]
    public async Task RestoredCheckpointFeedsItsLastObservationsToTheFirstDecision()
    {
        (SimulationLoop loop, Entity entity) = Build();
        ObservationEnvelope observation = CreateObservation(tick: 0, entity.Id.Value);
        SaveCheckpoint("point", tick: 0, loop, [observation]);
        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 0, expectedContentHash: TestContentHash);
        Assert.True(load.Succeeded, load.Error);

        IReadOnlyList<ObservationEnvelope>? decisionObservations = null;
        var runner = new PrismCoupledRunner(
            (request, _) => Task.FromResult(
                new Prism.Contracts.TickResult(ProtocolVersion.Current.ToString(), request.Tick, [], [])),
            decide: (_, observations) =>
            {
                decisionObservations = observations;
                return [];
            });

        PrismCoupledRunResult run = await runner.RunAsync(
            1,
            startTick: 1,
            initialObservations: load.Checkpoint!.PreviousObservations);

        Assert.True(run.Succeeded);
        ObservationEnvelope received = Assert.Single(decisionObservations!);
        Assert.Equal(observation.Tick, received.Tick);
        Assert.Equal(observation.AgentId, received.AgentId);
        Assert.Equal(observation.Self.GetRawText(), received.Self.GetRawText());
    }

    [Fact]
    public void ARestoredSnapshotBringsTheCognitionBackIntoAnotherLoop()
    {
        (SimulationLoop source, Entity entity) = Build();
        source.Cognition.MindOf(entity.Id.Value).Needs.ExertEnergy(9.0);
        double expectedEnergy = source.Cognition.MindOf(entity.Id.Value).Needs.Energy;
        SaveCheckpoint("point", tick: 5, source);
        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 5, expectedContentHash: TestContentHash);

        // Boucle "fraîche" du même profil : la cognition revient, le monde local n'est pas touché.
        (SimulationLoop target, Entity targetEntity) = Build();
        double beforeEnergy = target.Cognition.MindOf(targetEntity.Id.Value).Needs.Energy;
        Assert.NotEqual(expectedEnergy, beforeEnergy);

        SimulationSnapshot snapshot = SimulationSnapshotCodec.FromJson(load.Checkpoint!.SnapshotJson);
        SimulationSnapshotRestorer.RestoreCognition(target, snapshot);

        Assert.Equal(expectedEnergy, target.Cognition.MindOf(entity.Id.Value).Needs.Energy, 10);
    }

    [Fact]
    public void SavePersistsTheCognitionOnly_AndLeavesTheWorldToPrism()
    {
        (SimulationLoop loop, _) = Build();

        string path = SaveCheckpoint("point", tick: 2, loop);

        CoupledCheckpointFile file = JsonSerializer.Deserialize<CoupledCheckpointFile>(File.ReadAllText(path))!;
        SimulationSnapshot snapshot = SimulationSnapshotCodec.FromJson(file.SnapshotJson);

        // Étape 3a : le monde appartient à PRISM, la copie locale ne doit plus voyager.
        Assert.Null(snapshot.World);
        Assert.NotNull(snapshot.WorldReference);
        Assert.DoesNotContain("\"world\":", file.SnapshotJson, StringComparison.Ordinal);
        Assert.Single(snapshot.Minds);
    }

    [Fact]
    public void LoadRefusesATickThatDoesNotMatchThePrismCheckpoint()
    {
        (SimulationLoop loop, _) = Build();
        SaveCheckpoint("point", tick: 10, loop);

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 11, expectedContentHash: TestContentHash);

        Assert.False(load.Succeeded);
        Assert.Contains("reprise refusée", load.Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadRefusesAContentHashThatDoesNotMatchThePrismCheckpoint()
    {
        (SimulationLoop loop, _) = Build();
        SaveCheckpoint("point", tick: 10, loop);

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 10, expectedContentHash: "different-content");

        Assert.False(load.Succeeded);
        Assert.Contains("contentHash", load.Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadRefusesASnapshotWithoutACommittedPairManifest()
    {
        (SimulationLoop loop, _) = Build();
        CoupledCheckpointStore.Save(_directory, "uncommitted", tick: 10, loop, TestContentHash);

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "uncommitted", expectedTick: 10, expectedContentHash: TestContentHash);

        Assert.False(load.Succeeded);
        Assert.Contains("manifeste", load.Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadRefusesAManifestWhoseTickDoesNotMatchTheSnapshot()
    {
        (SimulationLoop loop, _) = Build();
        SaveCheckpoint("point", tick: 10, loop);
        string manifestPath = CoupledCheckpointStore.ManifestPathFor(_directory, "point");
        CoupledCheckpointManifest manifest =
            JsonSerializer.Deserialize<CoupledCheckpointManifest>(File.ReadAllText(manifestPath))!;
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest with { Tick = 11 }));

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 10, expectedContentHash: TestContentHash);

        Assert.False(load.Succeeded);
        Assert.Contains("manifeste", load.Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void ACommittedCheckpointIdentifierCannotBeReused()
    {
        (SimulationLoop loop, _) = Build();
        SaveCheckpoint("point", tick: 1, loop);

        Assert.Throws<IOException>(
            () => CoupledCheckpointStore.EnsureCheckpointIdAvailable(_directory, "point"));
    }

    [Fact]
    public void LoadReportsAMissingSnapshot()
    {
        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "absent", expectedTick: 0, expectedContentHash: TestContentHash);

        Assert.False(load.Succeeded);
        Assert.Contains("aucun snapshot", load.Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadRefusesACorruptedSnapshot()
    {
        (SimulationLoop loop, Entity entity) = Build();
        string path = SaveCheckpoint("point", tick: 3, loop);

        // On modifie le snapshot sans retoucher l'empreinte : le chargement doit refuser.
        string json = File.ReadAllText(path);
        int index = json.IndexOf("hunger", StringComparison.Ordinal);
        Assert.True(index > 0);
        File.WriteAllText(path, json.Replace("hunger", "hungen", StringComparison.Ordinal));

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 3, expectedContentHash: TestContentHash);
        Assert.False(load.Succeeded);
        Assert.NotNull(load.Error);
    }

    [Fact]
    public void LoadRefusesCorruptedPreviousObservations()
    {
        (SimulationLoop loop, Entity entity) = Build();
        string path = SaveCheckpoint(
            "point",
            tick: 3,
            loop,
            [CreateObservation(tick: 3, entity.Id.Value)]);
        CoupledCheckpointFile file = JsonSerializer.Deserialize<CoupledCheckpointFile>(File.ReadAllText(path))!;
        File.WriteAllText(
            path,
            JsonSerializer.Serialize(file with { PreviousObservationsHash = 0 }));

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "point", expectedTick: 3, expectedContentHash: TestContentHash);

        Assert.False(load.Succeeded);
        Assert.Contains("observations", load.Error!, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTickAfterARestoreIsTheOneFollowingTheLastCompletedTick()
    {
        // PRISM refuse de rejouer le tick achevé : la reprise commence au suivant.
        Assert.Equal(2500, CoupledCheckpointStore.NextTickAfterRestore(2499));
        Assert.Equal(1, CoupledCheckpointStore.NextTickAfterRestore(0));
    }

    [Fact]
    public void SaveThenLoadPreservesBridgeStateAndIdentity()
    {
        (SimulationLoop loop, Entity entity) = Build();
        var bridge = new CoupledBridgeSnapshot
        {
            Schema = 1,
            LastCommands =
            [
                new BridgeLastCommand { AgentId = entity.Id.Value, Kind = "Aller", Payload = "p", Tick = 12 },
            ],
            PendingProduction =
            [
                new BridgePendingProduction
                {
                    CommandId = "cmd-1",
                    AgentId = entity.Id.Value,
                    Command = new BridgeProductionCommand { Kind = "gather", Item = "stone", Quantity = 2 },
                    Cell = new BridgeCell { X = 3, Y = 4, Z = 5 },
                },
            ],
            FailureMemory = new FailureMemoryState
            {
                FailureCount = 2,
                Entries =
                [
                    new BridgeFailureMemoryEntry
                    {
                        AgentId = entity.Id.Value,
                        Kind = "Aller",
                        Payload = "payload-a",
                        FailedAtTick = 9,
                    },
                ],
                CountsByReason = [new BridgeCarriedKeyEntry { Item = "source_not_found", Quantity = 2 }],
            },
        };
        var identity = new CoupledCheckpointIdentity("RUN-0001", 77, 2, "livex_minimal", "0.1.0", "manual");
        string path = CoupledCheckpointStore.Save(
            _directory,
            "bridge-1",
            tick: 5,
            loop,
            TestContentHash,
            bridgeState: bridge,
            identity: identity);
        CoupledCheckpointStore.Commit(_directory, "bridge-1", tick: 5, TestContentHash, identity);

        CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
            _directory, "bridge-1", expectedTick: 5, expectedContentHash: TestContentHash);

        Assert.True(load.Succeeded, load.Error);
        CoupledBridgeSnapshot restored = load.Checkpoint!.BridgeState!;
        Assert.Equal(bridge.PendingProduction[0].CommandId, Assert.Single(restored.PendingProduction).CommandId);
        Assert.Equal("stone", restored.PendingProduction[0].Command.Item);
        Assert.Equal(2, restored.FailureMemory!.FailureCount);
        Assert.Equal("RUN-0001", load.Checkpoint.Identity!.RunId);
        Assert.Equal((ulong)77, load.Checkpoint.Identity.Seed);
        CoupledManifestLoad manifest = CoupledCheckpointStore.InspectManifest(_directory, "bridge-1");
        Assert.True(manifest.Succeeded, manifest.Error);
        Assert.Equal(identity, manifest.Manifest!.Identity);
    }

    [Fact]
    public void ListReturnsReliableSummariesSortedByTickWithLatestComplete()
    {
        (SimulationLoop loop, Entity entity) = Build();
        var identity = new CoupledCheckpointIdentity("RUN-0001", 77, 2, "livex_minimal", "0.1.0", "automatic");
        CoupledCheckpointStore.Save(_directory, "older", 10, loop, TestContentHash, identity: identity);
        CoupledCheckpointStore.Commit(_directory, "older", 10, TestContentHash, identity);
        CoupledCheckpointStore.Save(_directory, "newer", 20, loop, TestContentHash, identity: identity);
        CoupledCheckpointStore.Commit(_directory, "newer", 20, TestContentHash, identity);
        // Snapshot orphelin (sans manifeste) : listé mais incomplet, jamais « latest ».
        CoupledCheckpointStore.Save(_directory, "orphan", 30, loop, TestContentHash);

        IReadOnlyList<CoupledCheckpointSummary> list = CoupledCheckpointStore.List(_directory);

        Assert.Equal(3, list.Count);
        CoupledCheckpointSummary orphan = list.Single(entry => entry.CheckpointId == "orphan");
        Assert.False(orphan.Complete);
        Assert.Null(orphan.Tick);
        Assert.Contains("manifeste", orphan.Error!, StringComparison.Ordinal);
        Assert.NotEqual("orphan", list.First(entry => entry.Complete).CheckpointId);
        CoupledCheckpointSummary newer = list.Single(entry => entry.CheckpointId == "newer");
        Assert.True(newer.Complete);
        Assert.Equal(20, newer.Tick);
        Assert.NotNull(newer.SizeBytes);
        Assert.True(newer.SizeBytes > 0);
        Assert.False(string.IsNullOrWhiteSpace(newer.SavedAtUtc));
        Assert.Equal("RUN-0001", newer.RunId);
        Assert.Equal("automatic", newer.Origin);
        Assert.Equal("newer", list.First(entry => entry.Complete).CheckpointId);
    }

    [Fact]
    public void ListReturnsEmptyForMissingDirectory()
    {
        Assert.Empty(CoupledCheckpointStore.List(Path.Combine(_directory, "absent")));
    }

    [Fact]
    public void StatusTrackerReportsQueuedRunningSucceededAndFailed()
    {
        var tracker = new CoupledCheckpointStatusTracker();
        Assert.Equal("idle", tracker.Manual.State);

        tracker.MarkQueued("manual-1");
        Assert.Equal("queued", tracker.Manual.State);
        Assert.Equal("manual-1", tracker.Manual.CheckpointId);

        tracker.MarkRunning(CoupledCheckpointOrigins.Manual, "manual-1", 12);
        Assert.Equal("running", tracker.Manual.State);
        Assert.Equal(12, tracker.Manual.Tick);

        tracker.MarkSucceeded(CoupledCheckpointOrigins.Manual, "manual-1", 12);
        Assert.Equal("succeeded", tracker.Manual.State);
        Assert.Null(tracker.Manual.Error);

        tracker.MarkFailed(CoupledCheckpointOrigins.Manual, "manual-2", 13, "disque plein");
        Assert.Equal("failed", tracker.Manual.State);
        Assert.Equal("disque plein", tracker.Manual.Error);

        tracker.MarkFailed(CoupledCheckpointOrigins.Automatic, "auto-1", 20, "PRISM indisponible");
        Assert.Equal("failed", tracker.Automatic.State);
        Assert.Equal("failed", tracker.Manual.State);
        Assert.Equal("disque plein", tracker.Manual.Error);
        Assert.Equal("PRISM indisponible", tracker.Automatic.Error);
    }

    [Fact]
    public void FailureMemoryCaptureRestoresEntriesAndCounters()
    {
        var memory = new PrismCommandFailureMemory();
        memory.Record(1, "Aller", "payload-a", "path_not_found", 10);
        memory.Record(2, "Aller", "payload-b", "source_not_found", 11);
        FailureMemoryState state = memory.CaptureState();

        var restored = new PrismCommandFailureMemory();
        restored.RestoreState(state);

        Assert.Equal(memory.Describe(), restored.Describe());
    }

    [Fact]
    public void SaveDoesNotLeaveATemporaryFileBehind()
    {
        (SimulationLoop loop, _) = Build();
        SaveCheckpoint("point", tick: 1, loop);

        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    private static ObservationEnvelope CreateObservation(long tick, ulong agentId) => new(
        ProtocolVersion.Current.ToString(),
        tick,
        agentId,
        JsonSerializer.SerializeToElement(new { changes = Array.Empty<object>() }, ProtocolJson.Options),
        JsonSerializer.SerializeToElement(new { position = new { x = 1, y = 2, z = 3 } }, ProtocolJson.Options));
}
