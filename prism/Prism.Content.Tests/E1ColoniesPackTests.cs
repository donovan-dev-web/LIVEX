// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using Prism.Content;
using Prism.Core.World;

namespace Prism.Content.Tests;

/// <summary>
/// Pack PRISM de l'expérience E1 — Colonies (REV-49) : contenu valide, ressources distribuées,
/// outils et graines par les règles du monde, mises à jour déclarées, loi de survie du
/// 13 décembre sur les graines de campagne, empreinte scellée.
/// </summary>
public sealed class E1ColoniesPackTests
{
    private const string SealedContentHash = "3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90";

    private static readonly ulong[] CampaignWorldSeeds = [1101, 1201, 1202, 1203, 1204, 1205];

    [Fact]
    public void E1PackIsValidAndDeclaresWorldRules()
    {
        var compilation = CompileE1();
        Assert.True(compilation.Succeeded, string.Join("; ", compilation.Errors.Select(static error => error.Code)));
        var pack = compilation.Pack!;
        Assert.Equal("livex_e1_colonies", pack.Manifest.Id);
        Assert.Equal("0.1.0", pack.Manifest.Version);

        var root = Path.Combine(FindPrismRoot(), "content", "e1-colonies");
        using var paramsDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "params.json")));
        var parameters = paramsDocument.RootElement;
        Assert.True(parameters.TryGetProperty("updates", out var updates));
        Assert.Equal(JsonValueKind.Object, updates.ValueKind);
        Assert.True(updates.TryGetProperty("randomTicksPerRegionPerTick", out _));
        Assert.True(updates.TryGetProperty("grassSpreadChancePermille", out _));
        if (updates.TryGetProperty("enabled", out var enabled))
        {
            Assert.Equal(1, enabled.GetInt32());
        }

        Assert.Contains(pack.Materials, static material => material.Id == "grass");
        Assert.Contains(pack.Materials, static material => material.Id == "dirt");
        var grass = pack.Materials.Single(static material => material.Id == "grass");
        Assert.Contains(grass.Drops, static drop => drop.Item == "wheat_seed" && drop.ChancePermille == 1000);

        // Aucun champ de colonie, de chef ou de groupe : le monde ne code pas la réponse.
        foreach (var file in Directory.GetFiles(root, "*.json", SearchOption.AllDirectories))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            foreach (var name in CollectPropertyNames(document.RootElement))
            {
                var lower = name.ToLowerInvariant();
                Assert.DoesNotContain("colony", lower);
                Assert.DoesNotContain("leader", lower);
                Assert.DoesNotContain("chief", lower);
                Assert.DoesNotContain("group", lower);
            }
        }
    }

    [Fact]
    public void E1ToolsAreCraftableWorldElementsAndSeedsComeFromGrass()
    {
        var compilation = CompileE1();
        Assert.True(compilation.Succeeded);
        var pack = compilation.Pack!;
        foreach (var tool in new[] { "stone_pickaxe", "iron_pickaxe", "stone_hoe" })
        {
            var item = Assert.Single(pack.Items, candidate => candidate.Id == tool);
            Assert.Contains("tool", item.Tags);
            Assert.Contains(pack.Recipes, recipe => recipe.Outputs.Any(output => output.Item == tool));
        }

        foreach (var (recipeId, expectedItem) in new[]
                 {
                     ("craft_stone_pickaxe", "stone_pickaxe"),
                     ("craft_iron_pickaxe", "iron_pickaxe"),
                     ("craft_stone_hoe", "stone_hoe"),
                     ("craft_workbench", "workbench"),
                     ("craft_furnace", "furnace"),
                 })
        {
            var recipe = Assert.Single(pack.Recipes, candidate => candidate.Id == recipeId);
            Assert.Contains(recipe.Outputs, output => output.Item == expectedItem);
        }

        var toolIds = pack.Items.Where(static item => item.Tags.Contains("tool")).Select(static item => item.Id).ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain(toolIds, static id => id is "wheat_seed");
        var paramsJson = File.ReadAllText(Path.Combine(FindPrismRoot(), "content", "e1-colonies", "params.json"));
        using var document = JsonDocument.Parse(paramsJson);
        var initialResources = document.RootElement.GetProperty("initialResources");
        foreach (var resource in initialResources.EnumerateArray())
        {
            var item = resource.GetProperty("item").GetString()!;
            Assert.DoesNotContain(item, toolIds);
            Assert.NotEqual("wheat_seed", item);
        }
    }

    [Fact]
    public void E1PackKeepsTheWaterAndFoodLawOnCampaignSeeds()
    {
        var compilation = CompileE1();
        Assert.True(compilation.Succeeded);
        var pack = compilation.Pack!;
        var config = WorldGenerationConfigCompiler.Compile(pack);
        var movementRules = MovementRuleRuntimeCompiler.Compile(pack);
        var failures = new List<string>();
        foreach (var seed in CampaignWorldSeeds)
        {
            var world = WorldGenerator.Generate(seed, config);
            var movement = new MovementGraph(world.Grid, movementRules);
            var components = ComponentLabels.Build(world.Grid, movement);
            var waterComponents = CollectWaterComponents(world, config.WaterMaterialId, movement, components);
            var foodComponents = CollectFoodComponents(world, components);
            for (var label = 0; label < components.ComponentCount; label++)
            {
                if (!waterComponents.Contains(label) || !foodComponents.Contains(label))
                {
                    failures.Add(
                        $"seed {seed} component {label} ({components.SizeOf(label)} cells): water={waterComponents.Contains(label)} food={foodComponents.Contains(label)}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void E1PackDistributesWaterAndFoodInAtLeastSixSeparatedReachableZones()
    {
        var compilation = CompileE1();
        Assert.True(compilation.Succeeded);
        var pack = compilation.Pack!;
        var config = WorldGenerationConfigCompiler.Compile(pack);
        var world = WorldGenerator.Generate(1101, config);
        var movement = new MovementGraph(world.Grid, MovementRuleRuntimeCompiler.Compile(pack));

        var waterColumns = new HashSet<(int X, int Y)>();
        foreach (var entry in world.Grid.EnumerateOverrides())
        {
            if (!entry.Value.IsAir && entry.Value.MaterialId == config.WaterMaterialId)
            {
                waterColumns.Add((entry.Key.X, entry.Key.Y));
            }
        }

        var ponds = FindGridPonds(waterColumns);
        Assert.True(ponds.Count >= 6, $"Expected at least 6 pond zones, found {ponds.Count}.");
        for (var i = 0; i < ponds.Count; i++)
        {
            var centerI = Centroid(ponds[i]);
            for (var j = i + 1; j < ponds.Count; j++)
            {
                var centerJ = Centroid(ponds[j]);
                var distance = Math.Sqrt(
                    Math.Pow(centerI.X - centerJ.X, 2) + Math.Pow(centerI.Y - centerJ.Y, 2));
                Assert.True(distance > 50, $"Pond zones {i} and {j} are only {distance:F1} cells apart.");
            }

            Assert.True(
                PondZoneHasReachableTarget(world, movement, pack, ponds[i], isFood: true, maxSteps: 64),
                $"Pond zone {i} has no food pile within 64 walking steps.");
            Assert.True(
                PondZoneHasReachableTarget(world, movement, pack, ponds[i], isFood: false, maxSteps: 64),
                $"Pond zone {i} has no grass seed source within 64 walking steps.");
        }

        // Les piles de nourriture ne sont pas regroupées : au moins six secteurs de 64 × 64 en portent.
        var food = world.InitialGroundItems;
        var occupiedSectors = food
            .Select(static item => (item.Position.X / 64) + 4 * (item.Position.Y / 64))
            .Distinct()
            .Count();
        Assert.True(occupiedSectors >= 6, $"Food piles only occupy {occupiedSectors} of 16 map sectors.");
    }

    [Fact]
    public void E1PackIsSealed()
    {
        var compilation = CompileE1();
        Assert.True(compilation.Succeeded);
        Assert.Equal(SealedContentHash, compilation.Pack!.ContentHash);
    }

    private static ContentCompilationResult CompileE1() =>
        new ContentPackCompiler().CompileDirectory(
            Path.Combine(FindPrismRoot(), "content", "e1-colonies"));

    private static IEnumerable<string> CollectPropertyNames(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                yield return property.Name;
                foreach (var nested in CollectPropertyNames(property.Value))
                {
                    yield return nested;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                foreach (var nested in CollectPropertyNames(item))
                {
                    yield return nested;
                }
            }
        }
    }

    private static List<List<(int X, int Y)>> FindGridPonds(
        HashSet<(int X, int Y)> water)
    {
        var visited = new HashSet<(int X, int Y)>();
        var ponds = new List<List<(int X, int Y)>>();
        foreach (var start in water.OrderBy(static cell => cell.X).ThenBy(static cell => cell.Y))
        {
            if (!visited.Add(start))
            {
                continue;
            }

            var cells = new List<(int X, int Y)> { start };
            var queue = new Queue<(int X, int Y)>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach ((int dx, int dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
                {
                    var next = (current.X + dx, current.Y + dy);
                    if (water.Contains(next) && visited.Add(next))
                    {
                        cells.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            // Un disque de rayon 2 (config world.ponds) compte 13 colonnes d'eau.
            if (cells.Count == 13)
            {
                ponds.Add(cells);
            }
        }

        return ponds;
    }

    private static (double X, double Y) Centroid(List<(int X, int Y)> cells) =>
        (cells.Average(static cell => cell.X), cells.Average(static cell => cell.Y));

    private static bool PondZoneHasReachableTarget(
        WorldGenerationResult world,
        MovementGraph movement,
        CompiledContentPack pack,
        List<(int X, int Y)> pond,
        bool isFood,
        int maxSteps)
    {
        pack.Registries.Materials.TryGetId("grass", out var grassId);
        (int X, int Y) start = (-1, -1);
        foreach (var cell in pond)
        {
            foreach ((int dx, int dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
            {
                if (movement.CanStandAt(cell.X + dx, cell.Y + dy, out _))
                {
                    start = (cell.X + dx, cell.Y + dy);
                    break;
                }
            }

            if (start.X >= 0)
            {
                break;
            }
        }

        if (start.X < 0)
        {
            return false;
        }

        var foodCells = world.InitialGroundItems
            .Select(static item => (item.Position.X, item.Position.Y))
            .ToHashSet();
        var visited = new HashSet<(int X, int Y)> { start };
        var queue = new Queue<((int X, int Y) Cell, int Distance)>();
        queue.Enqueue((start, 0));
        while (queue.Count > 0)
        {
            var (cell, distance) = queue.Dequeue();
            if (isFood ? foodCells.Contains(cell) : world.Grid.GetSurfaceColumn(cell.X, cell.Y).MaterialId == grassId)
            {
                return true;
            }

            if (distance >= maxSteps)
            {
                continue;
            }

            foreach ((int dx, int dy) in new[] { (-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1) })
            {
                int nx = cell.X + dx;
                int ny = cell.Y + dy;
                if (nx < 0 || ny < 0 || nx >= world.Grid.Width || ny >= world.Grid.Height)
                {
                    continue;
                }

                var next = (nx, ny);
                if (visited.Add(next) && movement.CanStep(cell.X, cell.Y, nx, ny))
                {
                    queue.Enqueue((next, distance + 1));
                }
            }
        }

        return false;
    }

    private static HashSet<int> CollectWaterComponents(
        WorldGenerationResult world,
        ushort waterMaterial,
        MovementGraph movement,
        ComponentLabels components)
    {
        var found = new HashSet<int>();
        foreach (var entry in world.Grid.EnumerateOverrides())
        {
            if (entry.Value.IsAir || entry.Value.MaterialId != waterMaterial)
            {
                continue;
            }

            var block = entry.Key;
            foreach ((int dx, int dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
            {
                if (!movement.CanStandAt(block.X + dx, block.Y + dy, out int feetZ) ||
                    Math.Abs(feetZ - block.Z) > 1)
                {
                    continue;
                }

                int label = components.LabelOf(block.X + dx, block.Y + dy);
                if (label >= 0)
                {
                    found.Add(label);
                }
            }
        }

        return found;
    }

    private static HashSet<int> CollectFoodComponents(WorldGenerationResult world, ComponentLabels components)
    {
        var found = new HashSet<int>();
        foreach (var item in world.InitialGroundItems)
        {
            int label = components.LabelOf(item.Position.X, item.Position.Y);
            if (label >= 0)
            {
                found.Add(label);
            }
        }

        return found;
    }

    private static string FindPrismRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Prism.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate Prism.sln from the content test output directory.");
    }
}
