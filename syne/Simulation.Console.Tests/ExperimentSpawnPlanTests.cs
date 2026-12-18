// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Rôle : Tests de préparation E1/E7 — dispersion des places d'apparition sur le pack
//        réel, répartition des deux côtés du mur E7, et permutation optionnelle des
//        places d'apparition (option de campagne REV-146).

using System.Text.Json;
using Prism.Contracts;
using Prism.Content;
using Prism.Core.World;
using Simulation.Console.Integration;
using Xunit;
using Xunit.Abstractions;

namespace Simulation.Console.Tests;

public sealed class ExperimentSpawnPlanTests
{
    private readonly ITestOutputHelper _output;

    public ExperimentSpawnPlanTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void E1Incarnation_DispersesAgentsAcrossSectorsDeterministically()
    {
        PrismWorldGrid grid = BuildPackGrid("e1-colonies", seed: 1101);
        _output.WriteLine($"E1 spawn cells={grid.SpawnCells.Count}");

        IReadOnlyList<PrismSpawnCell> plan = grid.PlanSpawns(100);
        int[] sectors = plan
            .Select(static cell => (cell.X / 64) + (4 * (cell.Y / 64)))
            .Distinct()
            .Order()
            .ToArray();
        _output.WriteLine(
            $"E1 plan=100 sectors={sectors.Length}/16 [{string.Join(",", sectors)}] " +
            $"first={plan[0]} last={plan[^1]}");
        Assert.True(
            sectors.Length >= 12,
            $"100 agents doivent occuper plusieurs secteurs 64×64 (obtenu : {sectors.Length}/16).");
        Assert.Equal(plan, grid.PlanSpawns(100));

        // L'option de campagne (profil E1) permute l'affectation sans changer les cases.
        IReadOnlyList<PrismSpawnCell> shuffled = grid.PlanSpawns(100, shuffleAssignment: true, shuffleSeed: 1201);
        _output.WriteLine($"E1 shuffled(1201) first={shuffled[0]} last={shuffled[^1]}");
        Assert.Equal(shuffled, grid.PlanSpawns(100, shuffleAssignment: true, shuffleSeed: 1201));
        Assert.Equal(Canonical(plan), Canonical(shuffled));
        Assert.NotEqual(plan, shuffled);
    }

    [Fact]
    public void E7SpawnPlan_HasAgentsOnBothSidesOfTheIsolationWall()
    {
        // Le mur est une perturbation PRISM appliquée au tick 0 (fill stone, x=128,
        // z 0..63). On le simule dans l'instantané pour vérifier que le plan d'apparition
        // SYNE ne pose aucune case sur la colonne du mur et peuple les deux côtés.
        PrismWorldGrid grid = BuildPackGrid("e7-cooperation-conflict", seed: 1701, simulateWallAtX: 128);
        _output.WriteLine($"E7 spawn cells={grid.SpawnCells.Count}");
        Assert.Contains(grid.SpawnCells, static cell => cell.X < 128);
        Assert.Contains(grid.SpawnCells, static cell => cell.X > 128);
        Assert.DoesNotContain(grid.SpawnCells, static cell => cell.X == 128);

        for (ulong campaignSeed = 7201; campaignSeed <= 7205; campaignSeed++)
        {
            IReadOnlyList<PrismSpawnCell> plan = grid.PlanSpawns(
                100, shuffleAssignment: true, shuffleSeed: campaignSeed);
            int left = plan.Count(static cell => cell.X < 128);
            int right = plan.Count(static cell => cell.X > 128);
            _output.WriteLine($"E7 seed={campaignSeed} left={left} right={right} atX128={plan.Count(static cell => cell.X == 128)}");
            Assert.True(left > 0 && right > 0, $"graine {campaignSeed} : gauche={left}, droite={right}.");
            Assert.DoesNotContain(plan, static cell => cell.X == 128);
            Assert.Equal(100, plan.Distinct().Count());
        }
    }

    [Fact]
    public void PlanSpawns_ShuffleIsDeterministicForTheSameCampaignSeed()
    {
        PrismWorldGrid grid = BuildGrid();

        IReadOnlyList<PrismSpawnCell> first = grid.PlanSpawns(50, shuffleAssignment: true, shuffleSeed: 1201);
        IReadOnlyList<PrismSpawnCell> second = grid.PlanSpawns(50, shuffleAssignment: true, shuffleSeed: 1201);
        IReadOnlyList<PrismSpawnCell> otherSeed = grid.PlanSpawns(50, shuffleAssignment: true, shuffleSeed: 1202);
        IReadOnlyList<PrismSpawnCell> canonical = grid.PlanSpawns(50);

        Assert.Equal(first, second);
        Assert.NotEqual(first, canonical);
        Assert.NotEqual(first, otherSeed);
        Assert.Equal(Canonical(canonical), Canonical(first));
    }

    [Fact]
    public void PlanSpawns_WithoutTheCampaignOptionLeavesTheEngineUnchanged()
    {
        PrismWorldGrid grid = BuildGrid();
        IReadOnlyList<PrismSpawnCell> defaultPlan = grid.PlanSpawns(50);

        // Option absente/inactive : la graine passée est ignorée et l'ordre canonique reste intact.
        Assert.Equal(defaultPlan, grid.PlanSpawns(50, shuffleAssignment: false, shuffleSeed: 1201));
        Assert.Equal(defaultPlan, grid.PlanSpawns(50, shuffleAssignment: false, shuffleSeed: 9999));
        for (int i = 1; i < defaultPlan.Count; i++)
        {
            Assert.True(
                defaultPlan[i].Y > defaultPlan[i - 1].Y ||
                (defaultPlan[i].Y == defaultPlan[i - 1].Y && defaultPlan[i].X > defaultPlan[i - 1].X));
        }

        Assert.False(new Simulation.Core.Configuration.WorldSettings().ShuffleSpawnAssignment);
    }

    private static PrismWorldGrid BuildGrid()
    {
        int width = 32;
        int height = 32;
        int verticalSize = 64;
        object[] columns = Enumerable.Range(0, width * height)
            .Select(_ => new { surfaceZ = 10, materialId = 1, state = 0, strataProfileId = 1 })
            .ToArray<object>();
        JsonElement snapshot = JsonSerializer.SerializeToElement(
            new { width, height, verticalSize, surfaceColumns = columns, overrides = Array.Empty<object>() },
            ProtocolJson.Options);
        Assert.True(PrismWorldGrid.TryParse(snapshot, out PrismWorldGrid? grid, out string? error), error);
        return grid!;
    }

    private static PrismWorldGrid BuildPackGrid(string packDirectory, ulong seed, int? simulateWallAtX = null)
    {
        string contentRoot = Path.Combine(FindRepoRoot(), "prism", "content", packDirectory);
        ContentCompilationResult compilation = new ContentPackCompiler().CompileDirectory(contentRoot);
        Assert.True(
            compilation.Succeeded,
            string.Join("; ", compilation.Errors.Select(static error => error.Code)));
        CompiledContentPack pack = compilation.Pack!;
        WorldGenerationConfig config = WorldGenerationConfigCompiler.Compile(pack);
        WorldGenerationResult world = WorldGenerator.Generate(seed, config);
        ushort stoneId = 0;
        if (simulateWallAtX is not null)
        {
            Assert.True(pack.Registries.Materials.TryGetId("stone", out stoneId));
        }

        WorldGrid grid = world.Grid;
        var columns = new object[grid.Width * grid.Height];
        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                SurfaceColumn column = grid.GetSurfaceColumn(x, y);
                columns[x + (grid.Width * y)] = new
                {
                    surfaceZ = column.SurfaceZ,
                    materialId = column.MaterialId,
                    state = column.State,
                    strataProfileId = column.StrataProfileId,
                };
            }
        }

        // Seules les surcharges aux pieds et à la tête d'une colonne changent les
        // cases d'apparition (PrismWorldGrid.TryParse) : on les garde pour un instantané
        // fidèle au plan d'incarnation, sans sérialiser tout le sous-sol.
        var overrides = new List<object>();
        foreach (KeyValuePair<BlockCoordinate, BlockOverride> entry in grid.EnumerateOverrides())
        {
            int surfaceZ = grid.GetSurfaceColumn(entry.Key.X, entry.Key.Y).SurfaceZ;
            if (entry.Key.Z != surfaceZ + 1 && entry.Key.Z != surfaceZ + 2)
            {
                continue;
            }

            overrides.Add(new
            {
                key = new { x = entry.Key.X, y = entry.Key.Y, z = entry.Key.Z },
                value = new { materialId = entry.Value.MaterialId, state = entry.Value.State, isAir = entry.Value.IsAir },
            });
        }

        if (simulateWallAtX is int wallX)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                int feetZ = grid.GetSurfaceColumn(wallX, y).SurfaceZ + 1;
                overrides.Add(new
                {
                    key = new { x = wallX, y, z = feetZ },
                    value = new { materialId = stoneId, state = 0, isAir = false },
                });
                overrides.Add(new
                {
                    key = new { x = wallX, y, z = feetZ + 1 },
                    value = new { materialId = stoneId, state = 0, isAir = false },
                });
            }
        }

        JsonElement snapshot = JsonSerializer.SerializeToElement(
            new
            {
                width = grid.Width,
                height = grid.Height,
                verticalSize = grid.VerticalSize,
                surfaceColumns = columns,
                overrides,
            },
            ProtocolJson.Options);
        Assert.True(PrismWorldGrid.TryParse(snapshot, out PrismWorldGrid? parsed, out string? error), error);
        return parsed!;
    }

    private static PrismSpawnCell[] Canonical(IEnumerable<PrismSpawnCell> cells) =>
        cells.OrderBy(static cell => cell.Y).ThenBy(static cell => cell.X).ToArray();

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
