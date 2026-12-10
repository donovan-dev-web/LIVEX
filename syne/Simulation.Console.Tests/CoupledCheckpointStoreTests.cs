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
