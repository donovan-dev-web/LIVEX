// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Rôle : Tests de préparation E5/E7 — application unique des perturbations PRISM
//        sur les packs réels, absence de source résiduelle après sécheresse,
//        reprise par checkpoint au tick de perturbation, mur et corridor E7.

using System.Diagnostics;
using System.Text.Json;
using Prism.Content;
using Prism.Contracts;
using Prism.Core.World;
using Prism.Host.Hosting;
using Prism.Host.Persistence;
using Xunit;
using Xunit.Abstractions;

namespace Simulation.Console.Tests;

public sealed class ExperimentPerturbationTests
{
    private readonly ITestOutputHelper _output;

    public ExperimentPerturbationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void E5Drought_AppliesOnceAtTick10000LeavesNoWaterAndDoesNotReplayAfterCheckpointRestore()
    {
        string packDirectory = Path.Combine(FindRepoRoot(), "prism", "content", "e5-resilience");
        ContentCompilationResult compilation = new ContentPackCompiler().CompileDirectory(packDirectory);
        Assert.True(
            compilation.Succeeded,
            string.Join("; ", compilation.Errors.Select(static error => error.Code)));
        CompiledContentPack pack = compilation.Pack!;
        Assert.True(pack.Registries.Materials.TryGetId("water", out ushort waterId));

        string temporaryDirectory = Path.Combine(
            Path.GetTempPath(), $"livex-e5-drought-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporaryDirectory);
        try
        {
            string databasePath = Path.Combine(temporaryDirectory, "world.sqlite");
            var store = new WorldCheckpointStore(databasePath);
            var runtime = new PrismHostRuntime(
                checkpointStore: store,
                automaticCheckpointingEnabled: false,
                checkpointOnStop: false);
            runtime.Prepare(new PrepareWorldRequest(1501, pack.ContentHash, packDirectory));
            runtime.Start(new StartWorldRequest());

            int waterBefore = CountWaterOverrides(runtime.WorldSnapshot!, waterId);
            _output.WriteLine($"E5 avant sécheresse : blocs d'eau (overrides)={waterBefore}");
            Assert.True(waterBefore > 0, "Le monde E5 doit contenir de l'eau avant la sécheresse.");

            var stopwatch = Stopwatch.StartNew();
            var perturbations = new List<(long Tick, string Id, string Mode, int BlocksChanged)>();
            for (long tick = 0; tick <= 10000; tick++)
            {
                TickResult result = Step(runtime, tick);
                CollectPerturbations(result, perturbations);
                if (tick == 9999)
                {
                    Assert.Empty(perturbations);
                    Assert.Equal(waterBefore, CountWaterOverrides(runtime.WorldSnapshot!, waterId));
                }
            }

            stopwatch.Stop();
            (long Tick, string Id, string Mode, int BlocksChanged) drought = Assert.Single(perturbations);
            Assert.Equal(10000, drought.Tick);
            Assert.Equal("drought", drought.Id);
            Assert.Equal("clear", drought.Mode);
            Assert.Equal(waterBefore, drought.BlocksChanged);
            Assert.Equal(0, CountWaterOverrides(runtime.WorldSnapshot!, waterId));

            runtime.SaveCheckpoint("e5-after-drought");
            using JsonDocument beforeRestore = JsonDocument.Parse(
                JsonSerializer.Serialize(runtime.WorldSnapshot!, ProtocolJson.Options));
            int overridesAfterDrought = CountOverrides(runtime.WorldSnapshot!);

            var restored = new PrismHostRuntime(
                checkpointStore: store,
                automaticCheckpointingEnabled: false,
                checkpointOnStop: false);
            restored.RestoreCheckpoint("e5-after-drought", pack.ContentHash);
            Assert.Equal(10000, restored.Status.LastCompletedTick);
            Assert.Equal(0, CountWaterOverrides(restored.WorldSnapshot!, waterId));

            restored.Start(new StartWorldRequest());
            var replayEvents = new List<(long Tick, string Id, string Mode, int BlocksChanged)>();
            foreach (long tick in new long[] { 10001, 10002 })
            {
                TickResult result = Step(restored, tick);
                replayEvents.AddRange(PerturbationEvents(result));
            }

            Assert.Empty(replayEvents);
            Assert.Equal(0, CountWaterOverrides(restored.WorldSnapshot!, waterId));
            _output.WriteLine(
                $"E5 sécheresse : tick={drought.Tick}, blocs changés={drought.BlocksChanged}, " +
                $"eau après={CountWaterOverrides(runtime.WorldSnapshot!, waterId)}, " +
                $"overrides après={overridesAfterDrought}, durée={stopwatch.Elapsed.TotalSeconds:F2}s, " +
                $"événements après reprise={replayEvents.Count}");
        }
        finally
        {
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void E7WallAndCorridor_ApplyOnceWithExpectedTicksParametersAndBlocks()
    {
        string packDirectory = Path.Combine(
            FindRepoRoot(), "prism", "content", "e7-cooperation-conflict");
        ContentCompilationResult compilation = new ContentPackCompiler().CompileDirectory(packDirectory);
        Assert.True(
            compilation.Succeeded,
            string.Join("; ", compilation.Errors.Select(static error => error.Code)));
        CompiledContentPack pack = compilation.Pack!;
        Assert.True(pack.Registries.Materials.TryGetId("stone", out ushort stoneId));

        IReadOnlyList<WorldPerturbationRule> rules = WorldPerturbationCompiler.Compile(pack);
        Assert.Equal(2, rules.Count);
        WorldPerturbationRule wallRule = rules[0];
        Assert.Equal("isolation-wall", wallRule.Id);
        Assert.Equal(0, wallRule.Tick);
        Assert.Equal(128, wallRule.X);
        Assert.Equal(0, wallRule.Y);
        Assert.Equal(1, wallRule.Width);
        Assert.Equal(256, wallRule.Height);
        Assert.Equal(0, wallRule.MinZ);
        Assert.Equal(63, wallRule.MaxZ);
        Assert.Equal(WorldPerturbationMode.Fill, wallRule.Mode);
        Assert.Equal(stoneId, wallRule.MaterialId);

        WorldPerturbationRule corridorRule = rules[1];
        Assert.Equal("corridor-opening", corridorRule.Id);
        Assert.Equal(5000, corridorRule.Tick);
        Assert.Equal(128, corridorRule.X);
        Assert.Equal(96, corridorRule.Y);
        Assert.Equal(1, corridorRule.Width);
        Assert.Equal(64, corridorRule.Height);
        Assert.Equal(0, corridorRule.MinZ);
        Assert.Equal(63, corridorRule.MaxZ);
        Assert.Equal(WorldPerturbationMode.Clear, corridorRule.Mode);
        Assert.Equal(stoneId, corridorRule.MaterialId);

        string overlayPath = Path.Combine(
            FindRepoRoot(), "configs", "simulation", "experiments", "e7-cooperation-conflict.json");
        using (JsonDocument overlay = JsonDocument.Parse(File.ReadAllText(overlayPath)))
        {
            JsonElement root = overlay.RootElement;
            Assert.Equal(2, root.GetProperty("communication").GetProperty("maxSendsPerTick").GetInt32());
            Assert.Equal(2, root.GetProperty("communication").GetProperty("maxReceivesPerTick").GetInt32());
            Assert.True(root.GetProperty("groups").GetProperty("enabled").GetBoolean());
            Assert.Equal(3, root.GetProperty("groups").GetProperty("minGroupSize").GetInt32());
            Assert.True(root.GetProperty("world").GetProperty("shuffleSpawnAssignment").GetBoolean());
        }

        var runtime = new PrismHostRuntime(
            automaticCheckpointingEnabled: false,
            checkpointOnStop: false);
        runtime.Prepare(new PrepareWorldRequest(1701, pack.ContentHash, packDirectory));
        runtime.Start(new StartWorldRequest());

        var stopwatch = Stopwatch.StartNew();
        var perturbations = new List<(long Tick, string Id, string Mode, int BlocksChanged)>();
        for (long tick = 0; tick <= 5001; tick++)
        {
            TickResult result = Step(runtime, tick);
            CollectPerturbations(result, perturbations);

            if (tick == 0)
            {
                Assert.Single(perturbations);
                Assert.Equal(16384, CountStoneBlocksAtX(runtime.WorldSnapshot!, stoneId, 128));
            }
            else if (tick == 4999)
            {
                Assert.Single(perturbations);
                Assert.Equal(16384, CountStoneBlocksAtX(runtime.WorldSnapshot!, stoneId, 128));
                Assert.Equal(4096, CountStoneBlocksInCorridor(runtime.WorldSnapshot!, stoneId));
            }
            else if (tick == 5000)
            {
                Assert.Equal(2, perturbations.Count);
                Assert.Equal(12288, CountStoneBlocksAtX(runtime.WorldSnapshot!, stoneId, 128));
                Assert.Equal(0, CountStoneBlocksInCorridor(runtime.WorldSnapshot!, stoneId));
            }
            else if (tick == 5001)
            {
                Assert.Equal(2, perturbations.Count);
            }
            else if (tick < 5000)
            {
                Assert.Single(perturbations);
            }
        }

        stopwatch.Stop();
        Assert.Equal(
            [(0L, "isolation-wall", "fill", 16384), (5000L, "corridor-opening", "clear", 4096)],
            perturbations);
        _output.WriteLine(
            $"E7 perturbations : {string.Join(" | ", perturbations.Select(static p => $"{p.Id} tick={p.Tick} {p.Mode} blocs={p.BlocksChanged}"))} ; " +
            $"mur restant=12288, durée={stopwatch.Elapsed.TotalSeconds:F2}s");
    }

    private static TickResult Step(PrismHostRuntime runtime, long tick) =>
        runtime.Step(new TickRequest(ProtocolVersion.Current.ToString(), tick, []));

    private static IReadOnlyList<(long Tick, string Id, string Mode, int BlocksChanged)> PerturbationEvents(
        TickResult result)
    {
        var perturbations = new List<(long Tick, string Id, string Mode, int BlocksChanged)>();
        CollectPerturbations(result, perturbations);
        return perturbations;
    }

    private static void CollectPerturbations(
        TickResult result,
        List<(long Tick, string Id, string Mode, int BlocksChanged)> destination)
    {
        foreach (EventEnvelope entry in result.Events)
        {
            if (entry.Kind != "perturbation_applied")
            {
                continue;
            }

            JsonElement payload = entry.Payload;
            destination.Add((
                entry.Tick,
                payload.GetProperty("id").GetString() ?? string.Empty,
                payload.GetProperty("mode").GetString() ?? string.Empty,
                payload.GetProperty("blocksChanged").GetInt32()));
        }
    }

    private static int CountWaterOverrides(GeneratedWorldSnapshot snapshot, ushort waterId) =>
        snapshot.Overrides.Count(entry =>
            entry.Value.MaterialId == waterId && !entry.Value.IsAir);

    private static int CountOverrides(GeneratedWorldSnapshot snapshot) => snapshot.Overrides.Length;

    private static int CountStoneBlocksAtX(GeneratedWorldSnapshot snapshot, ushort stoneId, int x) =>
        snapshot.Overrides.Count(entry =>
            entry.Key.X == x && entry.Value.MaterialId == stoneId && !entry.Value.IsAir);

    private static int CountStoneBlocksInCorridor(GeneratedWorldSnapshot snapshot, ushort stoneId) =>
        snapshot.Overrides.Count(entry =>
            entry.Key.X == 128 &&
            entry.Key.Y >= 96 && entry.Key.Y < 160 &&
            entry.Value.MaterialId == stoneId && !entry.Value.IsAir);

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "prism", "content")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Racine du dépôt introuvable depuis les tests SYNE.");
    }
}
