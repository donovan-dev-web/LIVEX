// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Prism.Core.World;
using Prism.Content;

namespace Prism.Content.Tests;

/// <summary>
/// Loi du 13 décembre (REV-142), complétée le 18 décembre 2026 : chaque composante de marche
/// peuplable doit offrir au moins un accès à l'eau et une nourriture atteignables, et l'eau
/// garantie doit desservir toute la composante à 64 pas de marche au plus. Un agent SYNE peut
/// être incarné sur n'importe quelle colonne praticable de l'instantané (répartition
/// régulière sur tout le monde), pas seulement sur les sites d'apparition PRISM : la
/// vérification couvre donc toutes les composantes praticables des neuf packs livrés.
/// </summary>
public sealed class WorldComponentResourceLawTests
{
    private const ulong ReferenceSeed = 23;

    [Fact]
    public void EveryWalkableComponentOfEveryPackHasReachableWaterAndFood()
    {
        var root = Path.Combine(FindPrismRoot(), "content");
        var packDirectories = Directory.GetDirectories(root)
            .OrderBy(static directory => directory, StringComparer.Ordinal)
            .ToArray();
        Assert.NotEmpty(packDirectories);

        var failures = new List<string>();
        foreach (var directory in packDirectories)
        {
            var packName = Path.GetFileName(directory);
            var compilation = new ContentPackCompiler().CompileDirectory(directory);
            Assert.True(compilation.Succeeded, $"{packName}: {string.Join("; ", compilation.Errors.Select(static error => error.Code))}");
            var pack = compilation.Pack!;
            var config = WorldGenerationConfigCompiler.Compile(pack);
            var world = WorldGenerator.Generate(ReferenceSeed, config);
            var movement = new MovementGraph(world.Grid, MovementRuleRuntimeCompiler.Compile(pack));
            var components = ComponentLabels.Build(world.Grid, movement);

            var waterComponents = CollectWaterComponents(world, config.WaterMaterialId, movement, components);
            var foodComponents = CollectFoodComponents(world, components);
            for (var label = 0; label < components.ComponentCount; label++)
            {
                var missing = new List<string>();
                if (!waterComponents.Contains(label))
                {
                    missing.Add("water");
                }

                if (!foodComponents.Contains(label))
                {
                    missing.Add("food");
                }

                if (missing.Count > 0)
                {
                    failures.Add($"{packName} seed {ReferenceSeed} component {label} ({components.SizeOf(label)} cells): missing {string.Join("+", missing)}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void ComponentWithin64WalkStepsGetsOnePondAtItsGraphCenterAndFoodNearIt()
    {
        var (world, zones, materials, food, items) = CreateSyntheticWorld(width: 129, height: 3);

        var result = ComponentResourceGuarantee.Apply(world, zones, materials, food, [], items);

        Assert.Equal(2, result.PondBlocksPlaced);
        Assert.Equal(1, result.FoodPilesAdded);
        var ponds = WaterColumns(world, materials.Water);
        var pond = Assert.Single(ponds);
        Assert.Equal((64, 0), pond);
        Assert.Single(items);
        var movement = CreateMovement(world, materials);
        var approaches = FindApproachCells(world, movement, materials.Water);
        Assert.Contains(ponds, _ => approaches.Count > 0);
        var distances = DistancesFrom(movement, approaches);
        Assert.True(distances[items[0].Position.X, items[0].Position.Y] <= ComponentResourceGuarantee.MaximumWalkSteps);
    }

    [Fact]
    public void ComponentBeyond64WalkStepsGetsSpacedPondsAndStaysConnectedAndDeterministic()
    {
        var first = GenerateGuaranteedSynthetic(width: 200, height: 3);
        var second = GenerateGuaranteedSynthetic(width: 200, height: 3);

        Assert.True(first.Result.PondBlocksPlaced >= 4, $"Expected at least two ponds, got {first.Result.PondBlocksPlaced} water blocks.");
        Assert.Equal(1, first.Result.FoodPilesAdded);
        Assert.Equal(first.Ponds, second.Ponds);
        Assert.Equal(first.FoodPosition, second.FoodPosition);

        var movement = CreateMovement(first.World, first.Materials);
        var components = ComponentLabels.Build(first.World, movement);
        Assert.Equal(1, components.ComponentCount);
        var approaches = FindApproachCells(first.World, movement, first.Materials.Water);
        Assert.NotEmpty(approaches);
        var distances = DistancesFrom(movement, approaches);
        for (var y = 0; y < first.World.Height; y++)
        {
            for (var x = 0; x < first.World.Width; x++)
            {
                if (movement.CanStandAt(x, y, out _))
                {
                    Assert.True(
                        distances[x, y] <= ComponentResourceGuarantee.MaximumWalkSteps,
                        $"Cell ({x},{y}) is at {distances[x, y]} walking steps from a guaranteed pond approach.");
                }
            }
        }

        Assert.NotNull(first.FoodPosition);
        Assert.True(
            distances[first.FoodPosition!.Value.X, first.FoodPosition.Value.Y] <= ComponentResourceGuarantee.MaximumWalkSteps);
    }

    [Fact]
    public void ComponentWithoutWaterButWithFoodGetsWaterAndKeepsItsFood()
    {
        var (world, zones, materials, food, items) = CreateSyntheticWorld(width: 40, height: 3);
        var initial = new InitialGroundItemSpawn(
            new AgentItemStack(food.FoodItemTypeId, 1, food.FoodMaxStackSize, null, 0),
            new BlockCoordinate(0, 0, 6));
        items.Add(initial);

        var result = ComponentResourceGuarantee.Apply(world, zones, materials, food, [], items);

        Assert.True(result.PondBlocksPlaced >= 2);
        Assert.Equal(0, result.FoodPilesAdded);
        Assert.Single(items);
        Assert.Equal(initial.Position, items[0].Position);
    }

    [Fact]
    public void ComponentWithoutFoodButWithWaterGetsFoodWithin64StepsOfWater()
    {
        var (world, zones, materials, food, items) = CreateSyntheticWorld(width: 40, height: 3);
        world.SetSurfaceColumn(0, 0, new SurfaceColumn(3, 1, 0, 0));
        world.SetBlockOverride(new BlockCoordinate(0, 0, 4), new BlockOverride(materials.Water, 0, IsAir: false));
        world.SetBlockOverride(new BlockCoordinate(0, 0, 5), new BlockOverride(materials.Water, 0, IsAir: false));

        var result = ComponentResourceGuarantee.Apply(world, zones, materials, food, [], items);

        Assert.Equal(0, result.PondBlocksPlaced);
        Assert.Equal(1, result.FoodPilesAdded);
        var movement = CreateMovement(world, materials);
        var approaches = FindApproachCells(world, movement, materials.Water);
        Assert.NotEmpty(approaches);
        var distances = DistancesFrom(movement, approaches);
        var pile = Assert.Single(items);
        Assert.True(distances[pile.Position.X, pile.Position.Y] <= ComponentResourceGuarantee.MaximumWalkSteps);
    }

    private static (WorldGrid World, WorldZone[] Zones, WorldResourceMaterials Materials, ComponentResourceGuaranteeConfig Food, List<InitialGroundItemSpawn> Items) CreateSyntheticWorld(int width, int height)
    {
        var world = new WorldGrid(width, height, regionSize: 16, verticalSize: 16);
        var zones = new WorldZone[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                world.SetSurfaceColumn(x, y, new SurfaceColumn(5, 1, 0, 0));
                zones[x + width * y] = WorldZone.Plains;
            }
        }

        var materials = new WorldResourceMaterials(
            Water: 2,
            Wood: new HashSet<ushort> { 1 },
            Stone: 1,
            Coal: 1,
            IronOre: 1,
            Farmland: 1,
            SolidMaterials: new HashSet<ushort> { 1 });
        var food = new ComponentResourceGuaranteeConfig(10, 8, 4, 0);
        return (world, zones, materials, food, []);
    }

    private static (WorldGrid World, WorldResourceMaterials Materials, ComponentResourceResult Result, List<(int X, int Y)> Ponds, (int X, int Y)? FoodPosition) GenerateGuaranteedSynthetic(int width, int height)
    {
        var (world, zones, materials, food, items) = CreateSyntheticWorld(width, height);
        var result = ComponentResourceGuarantee.Apply(world, zones, materials, food, [], items);
        var ponds = WaterColumns(world, materials.Water);
        return (world, materials, result, ponds, items.Count == 0 ? null : (items[0].Position.X, items[0].Position.Y));
    }

    private static List<(int X, int Y)> WaterColumns(WorldGrid world, ushort waterMaterialId) =>
        world.EnumerateOverrides()
            .Where(entry => !entry.Value.IsAir && entry.Value.MaterialId == waterMaterialId)
            .Select(static entry => (entry.Key.X, entry.Key.Y))
            .Distinct()
            .OrderBy(static cell => cell.X)
            .ThenBy(static cell => cell.Y)
            .ToList();

    private static MovementGraph CreateMovement(WorldGrid world, WorldResourceMaterials materials) =>
        new(world, new MovementRules(materials.SolidMaterials, [materials.Water]));

    private static List<(int X, int Y)> FindApproachCells(WorldGrid world, MovementGraph movement, ushort waterMaterialId)
    {
        var approaches = new HashSet<(int X, int Y)>();
        foreach (var entry in world.EnumerateOverrides())
        {
            if (entry.Value.IsAir || entry.Value.MaterialId != waterMaterialId)
            {
                continue;
            }

            var block = entry.Key;
            foreach ((int dx, int dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
            {
                int x = block.X + dx;
                int y = block.Y + dy;
                if (movement.CanStandAt(x, y, out int feetZ) && Math.Abs(feetZ - block.Z) <= 1)
                {
                    approaches.Add((x, y));
                }
            }
        }

        return approaches.OrderBy(static cell => cell.X).ThenBy(static cell => cell.Y).ToList();
    }

    private static int[,] DistancesFrom(MovementGraph movement, IReadOnlyList<(int X, int Y)> sources)
    {
        int width = movement.World.Width;
        int height = movement.World.Height;
        var distances = new int[width, height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                distances[x, y] = int.MaxValue;
            }
        }

        var queue = new Queue<(int X, int Y)>();
        foreach (var (x, y) in sources)
        {
            if (distances[x, y] != 0)
            {
                distances[x, y] = 0;
                queue.Enqueue((x, y));
            }
        }

        while (queue.TryDequeue(out var current))
        {
            int currentDistance = distances[current.X, current.Y];
            foreach ((int dx, int dy) in new[] { (-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1) })
            {
                int nx = current.X + dx;
                int ny = current.Y + dy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height || distances[nx, ny] != int.MaxValue)
                {
                    continue;
                }

                if (!movement.CanStep(current.X, current.Y, nx, ny))
                {
                    continue;
                }

                distances[nx, ny] = currentDistance + 1;
                queue.Enqueue((nx, ny));
            }
        }

        return distances;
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
                int x = block.X + dx;
                int y = block.Y + dy;
                if (!movement.CanStandAt(x, y, out int feetZ) || Math.Abs(feetZ - block.Z) > 1)
                {
                    continue;
                }

                int label = components.LabelOf(x, y);
                if (label >= 0)
                {
                    found.Add(label);
                }
            }
        }

        return found;
    }

    private static HashSet<int> CollectFoodComponents(
        WorldGenerationResult world,
        ComponentLabels components)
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
