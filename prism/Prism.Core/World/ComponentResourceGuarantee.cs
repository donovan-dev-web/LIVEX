// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Prism.Core.World;

/// <summary>
/// Nourriture de secours posée dans une composante de marche qui n'en a aucune (REV-142).
/// </summary>
public sealed record ComponentResourceGuaranteeConfig(
    ushort FoodItemTypeId,
    int FoodMaxStackSize,
    int FoodQuantity,
    int FoodShelfLifeTicks);

public sealed record ComponentResourceResult(
    int PondBlocksPlaced,
    int FoodPilesAdded);

/// <summary>
/// Loi du 13 décembre (REV-142) : chaque composante de marche où un agent peut être incarné
/// doit offrir au moins un accès à l'eau et une nourriture atteignables. Les mares et les
/// sites d'apparition ne couvraient que les plaines et forêts ; la couronne de bordure
/// (rocheuse, haute, large de 6 cellules) et les petites composantes restaient hors loi.
/// </summary>
/// <remarks>
/// Déterministe, sans tirage : les composantes sont étiquetées par <see cref="ComponentLabels"/>
/// avec la règle de pas du monde, une composante sans eau reçoit une mare d'une colonne
/// (deux blocs d'eau comme <see cref="PondGenerator"/>), une composante sans nourriture reçoit
/// une pile d'un objet comestible. Aucune colonne choisie n'est un point d'articulation : la
/// mare ne coupe pas la composante.
/// </remarks>
public static class ComponentResourceGuarantee
{
    private static readonly (int X, int Y)[] CardinalNeighbors =
    [
        (0, -1),
        (-1, 0),
        (1, 0),
        (0, 1),
    ];

    private static readonly (int X, int Y)[] AllNeighbors =
    [
        (-1, -1), (0, -1), (1, -1),
        (-1, 0), (1, 0),
        (-1, 1), (0, 1), (1, 1),
    ];

    public static ComponentResourceResult Apply(
        WorldGrid world,
        WorldZone[] zones,
        WorldResourceMaterials materials,
        ComponentResourceGuaranteeConfig food,
        IReadOnlyList<BlockCoordinate> spawnSites,
        List<InitialGroundItemSpawn> groundItems)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(zones);
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(food);
        ArgumentNullException.ThrowIfNull(spawnSites);
        ArgumentNullException.ThrowIfNull(groundItems);

        var movement = new MovementGraph(
            world,
            new MovementRules(materials.SolidMaterials, [materials.Water]));
        var components = ComponentLabels.Build(world, movement);
        if (components.ComponentCount == 0)
        {
            return new ComponentResourceResult(0, 0);
        }

        int width = world.Width;
        int height = world.Height;
        var cellsByLabel = new List<int>[components.ComponentCount];
        for (var label = 0; label < cellsByLabel.Length; label++)
        {
            cellsByLabel[label] = [];
        }

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                int label = components.LabelOf(x, y);
                if (label >= 0)
                {
                    cellsByLabel[label].Add(x + width * y);
                }
            }
        }

        var waterComponents = CollectWaterComponents(world, materials.Water, movement, components);
        var foodComponents = new HashSet<int>();
        var occupiedColumns = new HashSet<long>();
        foreach (var item in groundItems)
        {
            occupiedColumns.Add(ColumnKey(item.Position.X, item.Position.Y));
            int label = components.LabelOf(item.Position.X, item.Position.Y);
            if (label >= 0)
            {
                foodComponents.Add(label);
            }
        }

        var spawnColumns = new HashSet<long>();
        foreach (var site in spawnSites)
        {
            spawnColumns.Add(ColumnKey(site.X, site.Y));
        }

        var pondBlocks = 0;
        var foodPiles = 0;
        for (var label = 0; label < components.ComponentCount; label++)
        {
            if (!waterComponents.Contains(label))
            {
                int pondIndex = FindPondColumn(
                    world,
                    movement,
                    components,
                    cellsByLabel[label],
                    label,
                    spawnColumns,
                    occupiedColumns);
                if (pondIndex >= 0)
                {
                    int x = pondIndex % width;
                    int y = pondIndex / width;
                    var surface = world.GetSurfaceColumn(x, y);
                    world.SetSurfaceColumn(
                        x,
                        y,
                        new SurfaceColumn(
                            (byte)(surface.SurfaceZ - 2),
                            surface.MaterialId,
                            0,
                            surface.StrataProfileId));
                    world.SetBlockOverride(
                        new BlockCoordinate(x, y, surface.SurfaceZ - 1),
                        new BlockOverride(materials.Water, 0, IsAir: false));
                    world.SetBlockOverride(
                        new BlockCoordinate(x, y, surface.SurfaceZ),
                        new BlockOverride(materials.Water, 0, IsAir: false));
                    zones[x + width * y] = WorldZone.Shore;
                    pondBlocks += 2;
                    waterComponents.Add(label);
                }
            }

            if (!foodComponents.Contains(label))
            {
                int foodIndex = FindFoodColumn(world, movement, components, cellsByLabel[label], occupiedColumns);
                if (foodIndex >= 0)
                {
                    int x = foodIndex % width;
                    int y = foodIndex / width;
                    if (movement.CanStandAt(x, y, out int feetZ))
                    {
                        int? freshness = food.FoodShelfLifeTicks == 0
                            ? null
                            : checked(food.FoodShelfLifeTicks * 1000);
                        groundItems.Add(new InitialGroundItemSpawn(
                            new AgentItemStack(
                                food.FoodItemTypeId,
                                food.FoodQuantity,
                                food.FoodMaxStackSize,
                                FreshnessPermilleTicks: freshness,
                                FreshnessUpdatedTick: 0),
                            new BlockCoordinate(x, y, feetZ)));
                        occupiedColumns.Add(ColumnKey(x, y));
                        foodComponents.Add(label);
                        foodPiles++;
                    }
                }
            }
        }

        return new ComponentResourceResult(pondBlocks, foodPiles);
    }

    private static HashSet<int> CollectWaterComponents(
        WorldGrid world,
        ushort waterMaterialId,
        MovementGraph movement,
        ComponentLabels components)
    {
        var found = new HashSet<int>();
        foreach (var entry in world.EnumerateOverrides())
        {
            if (entry.Value.IsAir || entry.Value.MaterialId != waterMaterialId)
            {
                continue;
            }

            var block = entry.Key;
            foreach ((int dx, int dy) in CardinalNeighbors)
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

    private static int FindPondColumn(
        WorldGrid world,
        MovementGraph movement,
        ComponentLabels components,
        List<int> componentCells,
        int label,
        HashSet<long> spawnColumns,
        HashSet<long> occupiedColumns)
    {
        if (componentCells.Count < 2)
        {
            return -1;
        }

        int width = world.Width;
        foreach (int index in componentCells)
        {
            int x = index % width;
            int y = index / width;
            long key = ColumnKey(x, y);
            if (spawnColumns.Contains(key) || occupiedColumns.Contains(key))
            {
                continue;
            }

            var surface = world.GetSurfaceColumn(x, y);
            if (surface.SurfaceZ < 3 || surface.SurfaceZ + 1 >= world.VerticalSize)
            {
                continue;
            }

            if (HasOverrideAtOrAbove(world, x, y, surface.SurfaceZ - 1))
            {
                continue;
            }

            bool hasApproach = false;
            foreach ((int dx, int dy) in CardinalNeighbors)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (components.LabelOf(nx, ny) != label)
                {
                    continue;
                }

                if (!movement.CanStandAt(nx, ny, out int feetZ))
                {
                    continue;
                }

                if (Math.Abs(feetZ - (surface.SurfaceZ - 1)) <= 1 ||
                    Math.Abs(feetZ - surface.SurfaceZ) <= 1)
                {
                    hasApproach = true;
                    break;
                }
            }

            if (!hasApproach)
            {
                continue;
            }

            if (!RemovingKeepsComponentConnected(world, movement, components, componentCells, label, x, y))
            {
                continue;
            }

            return index;
        }

        return -1;
    }

    private static bool RemovingKeepsComponentConnected(
        WorldGrid world,
        MovementGraph movement,
        ComponentLabels components,
        List<int> componentCells,
        int label,
        int removedX,
        int removedY)
    {
        int width = world.Width;
        int height = world.Height;
        int expected = componentCells.Count - 1;
        var visited = new HashSet<int>();
        var queue = new Queue<int>();
        int startX = -1;
        int startY = -1;
        foreach ((int dx, int dy) in AllNeighbors)
        {
            int nx = removedX + dx;
            int ny = removedY + dy;
            if (nx >= 0 && ny >= 0 && nx < width && ny < height &&
                components.LabelOf(nx, ny) == label)
            {
                startX = nx;
                startY = ny;
                break;
            }
        }

        if (startX < 0)
        {
            return false;
        }

        if (!movement.CanStandAt(startX, startY, out int startFeet))
        {
            return false;
        }

        int startIndex = startX + width * startY;
        visited.Add(startIndex);
        queue.Enqueue(startIndex);
        while (queue.TryDequeue(out int index))
        {
            int x = index % width;
            int y = index / width;
            if (!movement.CanStandAt(x, y, out int feetZ))
            {
                continue;
            }

            foreach ((int dx, int dy) in AllNeighbors)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx == removedX && ny == removedY)
                {
                    continue;
                }

                if (nx < 0 || ny < 0 || nx >= width || ny >= height ||
                    components.LabelOf(nx, ny) != label)
                {
                    continue;
                }

                int nextIndex = nx + width * ny;
                if (visited.Contains(nextIndex) || !movement.CanStandAt(nx, ny, out int nextFeet))
                {
                    continue;
                }

                int delta = nextFeet - feetZ;
                if (delta > movement.Rules.MaximumAscent || delta < -movement.Rules.MaximumDescent)
                {
                    continue;
                }

                visited.Add(nextIndex);
                queue.Enqueue(nextIndex);
            }
        }

        return visited.Count == expected;
    }

    private static bool HasOverrideAtOrAbove(WorldGrid world, int x, int y, int minimumZ)
    {
        int count = world.GetColumnOverrideCount(x, y);
        for (var index = 0; index < count; index++)
        {
            if (world.GetColumnOverrideAt(x, y, index).Z >= minimumZ)
            {
                return true;
            }
        }

        return false;
    }

    private static int FindFoodColumn(
        WorldGrid world,
        MovementGraph movement,
        ComponentLabels components,
        List<int> componentCells,
        HashSet<long> occupiedColumns)
    {
        int width = world.Width;
        foreach (int index in componentCells)
        {
            int x = index % width;
            int y = index / width;
            if (occupiedColumns.Contains(ColumnKey(x, y)))
            {
                continue;
            }

            if (movement.CanStandAt(x, y, out _))
            {
                return index;
            }
        }

        return -1;
    }

    private static long ColumnKey(int x, int y) => ((long)x << 32) | (uint)y;
}
