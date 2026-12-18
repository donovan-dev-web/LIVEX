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
/// Loi du 13 décembre (REV-142), complétée par la décision du 18 décembre 2026 : chaque
/// composante de marche où un agent peut être incarné doit offrir au moins un accès à l'eau et
/// une nourriture atteignables, et l'eau doit être répartie dans toute la composante.
/// </summary>
/// <remarks>
/// <para>
/// Déterministe, sans tirage : l'ordre de parcours est l'ordre canonique des colonnes
/// (lignes puis colonnes), les files de parcours sont FIFO et les égalités sont départagées par
/// l'indice canonique. Aucun hasard, aucune horloge, aucun tri non stable.
/// </para>
/// <para>
/// Eau garantie : dans une composante sans eau buvable, la première mare est posée au point le
/// mieux desservi de la composante — le centre de graphe au sens du nombre de pas de marche,
/// c'est-à-dire la colonne qui minimise la distance de marche maximale à toutes les cases
/// praticables. Si le rayon de la composante dépasse 64 pas de marche depuis ce point, des mares
/// supplémentaires sont posées de proche en proche sur la case la plus éloignée des mares
/// existantes, jusqu'à ce que toute la composante soit à 64 pas de marche au plus d'une case
/// d'approche d'une mare garantie. Chaque mare est une colonne hors point d'articulation (la
/// retirer ne coupe pas la composante), avec une case voisine à portée de boisson.
/// </para>
/// <para>
/// Nourriture garantie : dans une composante sans nourriture, la pile est posée sur une case
/// praticable de la même composante à 64 pas de marche au plus de la case d'approche d'une mare
/// garantie (ou, si la composante avait déjà de l'eau, d'une case d'approche de cette eau). Rien
/// n'est ajouté quand la composante a déjà de la nourriture.
/// </para>
/// </remarks>
public static class ComponentResourceGuarantee
{
    /// <summary>Rayon de couverture de la loi, en pas de marche.</summary>
    public const int MaximumWalkSteps = 64;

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

    private static readonly (int X, int Y)[] WaveNeighbors =
    [
        (0, -1), (-1, 0), (1, 0), (0, 1),
        (-1, -1), (1, -1), (-1, 1), (1, 1),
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

        // Cases d'approche de l'eau déjà présente : servent d'ancrage à la nourriture garantie
        // quand la composante avait déjà de l'eau mais aucune nourriture.
        var waterApproachesByLabel = CollectWaterApproaches(
            world,
            materials.Water,
            movement,
            components);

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
            var componentCells = cellsByLabel[label];
            var guaranteedApproachCells = new List<int>();
            if (!waterApproachesByLabel.ContainsKey(label))
            {
                var placement = PlaceGuaranteedPonds(
                    world,
                    zones,
                    movement,
                    components,
                    componentCells,
                    label,
                    materials.Water,
                    spawnColumns,
                    occupiedColumns);
                if (placement.PondCount > 0)
                {
                    pondBlocks += placement.PondCount * 2;
                    guaranteedApproachCells.AddRange(placement.ApproachCells);
                    waterApproachesByLabel[label] = placement.ApproachCells.ToHashSet();
                }
            }

            if (!foodComponents.Contains(label))
            {
                IReadOnlyList<int> anchors = guaranteedApproachCells.Count > 0
                    ? guaranteedApproachCells
                    : waterApproachesByLabel.TryGetValue(label, out var existing)
                        ? existing.ToArray()
                        : [];
                int foodIndex = FindFoodColumn(
                    world,
                    movement,
                    components,
                    componentCells,
                    label,
                    occupiedColumns,
                    anchors);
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

    private static Dictionary<int, HashSet<int>> CollectWaterApproaches(
        WorldGrid world,
        ushort waterMaterialId,
        MovementGraph movement,
        ComponentLabels components)
    {
        var found = new Dictionary<int, HashSet<int>>();
        int width = world.Width;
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
                if (label < 0)
                {
                    continue;
                }

                if (!found.TryGetValue(label, out var cells))
                {
                    cells = [];
                    found[label] = cells;
                }

                cells.Add(x + width * y);
            }
        }

        return found;
    }

    private readonly record struct PondPlacement(int PondCount, List<int> ApproachCells);

    private static PondPlacement PlaceGuaranteedPonds(
        WorldGrid world,
        WorldZone[] zones,
        MovementGraph movement,
        ComponentLabels components,
        List<int> componentCells,
        int label,
        ushort waterMaterialId,
        HashSet<long> spawnColumns,
        HashSet<long> occupiedColumns)
    {
        if (componentCells.Count < 2)
        {
            return new PondPlacement(0, []);
        }

        int width = world.Width;
        int cellCount = componentCells.Count;
        var active = new bool[cellCount];
        Array.Fill(active, true);
        var localByCell = BuildLocalIndex(world, componentCells);

        // Graphe de marche initial (règle de pas du monde, coins compris).
        var graph = BuildGraph(world, movement, componentCells, active, localByCell);
        var eccentricity = ComputeEccentricities(graph);

        var eligible = new bool[cellCount];
        for (var local = 0; local < cellCount; local++)
        {
            int cell = componentCells[local];
            int x = cell % width;
            int y = cell / width;
            eligible[local] = IsPondColumnEligible(
                world,
                movement,
                components,
                label,
                x,
                y,
                spawnColumns,
                occupiedColumns,
                out _);
        }

        // Point le mieux desservi : plus petite distance de marche maximale, puis ordre
        // canonique (les indices locaux suivent déjà l'ordre canonique des colonnes).
        var candidateOrder = Enumerable.Range(0, cellCount)
            .Where(local => eligible[local] && eccentricity[local] < int.MaxValue)
            .OrderBy(local => eccentricity[local])
            .ThenBy(local => local)
            .ToArray();

        int firstLocal = -1;
        int firstApproach = -1;
        foreach (int local in candidateOrder)
        {
            if (!RemovingKeepsComponentConnected(
                    world,
                    graph,
                    components,
                    componentCells,
                    active,
                    localByCell,
                    local))
            {
                continue;
            }

            int cell = componentCells[local];
            int approach = FindApproachCell(
                world,
                movement,
                components,
                label,
                cell % width,
                cell / width,
                localByCell,
                active);
            if (approach < 0)
            {
                continue;
            }

            firstLocal = local;
            firstApproach = approach;
            break;
        }

        if (firstLocal < 0)
        {
            return new PondPlacement(0, []);
        }

        var approachCells = new List<int>();
        var approachSet = new HashSet<int>();
        var pondCount = 0;
        PlacePond(
            world,
            zones,
            componentCells[firstLocal] % width,
            componentCells[firstLocal] / width,
            waterMaterialId);
        active[firstLocal] = false;
        approachCells.Add(firstApproach);
        approachSet.Add(firstApproach);
        pondCount++;

        // Une composante dont le centre est à 64 pas de marche au plus de toutes ses cases
        // n'a pas besoin d'une autre mare : la première suffit à la loi.
        if (eccentricity[firstLocal] > MaximumWalkSteps)
        {
            while (true)
            {
                graph = BuildGraph(world, movement, componentCells, active, localByCell);
                var coverage = ComputeApproachDistances(graph, approachCells, localByCell, world.Width);
                int farthestDistance = -1;
                for (var local = 0; local < cellCount; local++)
                {
                    if (!active[local])
                    {
                        continue;
                    }

                    if (coverage[local] > farthestDistance)
                    {
                        farthestDistance = coverage[local];
                    }
                }

                if (farthestDistance <= MaximumWalkSteps)
                {
                    break;
                }

                // Mares suivantes : la case praticable la plus éloignée des mares garanties
                // (ordre canonique à égalité), parmi les colonnes éligibles et hors point
                // d'articulation. On essaie la plus éloignée d'abord.
                var nextOrder = Enumerable.Range(0, cellCount)
                    .Where(local => active[local] &&
                                    coverage[local] > 0 &&
                                    !approachSet.Contains(componentCells[local]))
                    .OrderByDescending(local => coverage[local])
                    .ThenBy(local => local)
                    .ToArray();
                int nextLocal = -1;
                int nextApproach = -1;
                foreach (int local in nextOrder)
                {
                    int cell = componentCells[local];
                    int x = cell % width;
                    int y = cell / width;
                    if (!IsPondColumnEligible(
                            world,
                            movement,
                            components,
                            label,
                            x,
                            y,
                            spawnColumns,
                            occupiedColumns,
                            out _))
                    {
                        continue;
                    }

                    if (!RemovingKeepsComponentConnected(
                            world,
                            graph,
                            components,
                            componentCells,
                            active,
                            localByCell,
                            local))
                    {
                        continue;
                    }

                    int approach = FindApproachCell(
                        world,
                        movement,
                        components,
                        label,
                        x,
                        y,
                        localByCell,
                        active);
                    if (approach < 0)
                    {
                        continue;
                    }

                    nextLocal = local;
                    nextApproach = approach;
                    break;
                }

                if (nextLocal < 0)
                {
                    break;
                }

                PlacePond(
                    world,
                    zones,
                    componentCells[nextLocal] % width,
                    componentCells[nextLocal] / width,
                    waterMaterialId);
                active[nextLocal] = false;
                approachCells.Add(nextApproach);
                approachSet.Add(nextApproach);
                pondCount++;
            }
        }

        return new PondPlacement(pondCount, approachCells);
    }

    private static int[] BuildLocalIndex(WorldGrid world, List<int> componentCells)
    {
        var localByCell = new int[checked(world.Width * world.Height)];
        Array.Fill(localByCell, -1);
        for (var local = 0; local < componentCells.Count; local++)
        {
            localByCell[componentCells[local]] = local;
        }

        return localByCell;
    }

    private sealed record WalkGraph(
        List<int>[] Adjacency,
        List<int>[] Incoming,
        int[] Cells);

    private static WalkGraph BuildGraph(
        WorldGrid world,
        MovementGraph movement,
        List<int> componentCells,
        bool[] active,
        int[] localByCell)
    {
        int width = world.Width;
        int height = world.Height;
        var adjacency = new List<int>[componentCells.Count];
        var incoming = new List<int>[componentCells.Count];
        for (var local = 0; local < componentCells.Count; local++)
        {
            adjacency[local] = [];
            incoming[local] = [];
        }

        for (var local = 0; local < componentCells.Count; local++)
        {
            if (!active[local])
            {
                continue;
            }

            int cell = componentCells[local];
            int x = cell % width;
            int y = cell / width;
            foreach ((int dx, int dy) in WaveNeighbors)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                {
                    continue;
                }

                int next = localByCell[nx + width * ny];
                if (next < 0 || !active[next] || !movement.CanStep(x, y, nx, ny))
                {
                    continue;
                }

                adjacency[local].Add(next);
                incoming[next].Add(local);
            }
        }

        return new WalkGraph(adjacency, incoming, [.. componentCells]);
    }

    private static int[] ComputeEccentricities(WalkGraph graph)
    {
        int count = graph.Cells.Length;
        var eccentricity = new int[count];
        var queue = new int[count];
        var distance = new int[count];
        var seen = new int[count];
        var stamp = 0;
        for (var start = 0; start < count; start++)
        {
            stamp++;
            int head = 0;
            int tail = 0;
            queue[tail++] = start;
            seen[start] = stamp;
            distance[start] = 0;
            int visited = 0;
            int maximum = 0;
            while (head < tail)
            {
                int current = queue[head++];
                visited++;
                int currentDistance = distance[current];
                if (currentDistance > maximum)
                {
                    maximum = currentDistance;
                }

                foreach (int next in graph.Adjacency[current])
                {
                    if (seen[next] != stamp)
                    {
                        seen[next] = stamp;
                        distance[next] = currentDistance + 1;
                        queue[tail++] = next;
                    }
                }
            }

            eccentricity[start] = visited == count ? maximum : int.MaxValue;
        }

        return eccentricity;
    }

    private static int[] ComputeApproachDistances(
        WalkGraph graph,
        List<int> approachCells,
        int[] localByCell,
        int width)
    {
        int count = graph.Cells.Length;
        var distance = new int[count];
        Array.Fill(distance, int.MaxValue);
        var queue = new int[count];
        int head = 0;
        int tail = 0;
        foreach (int approach in approachCells)
        {
            int local = localByCell[approach];
            if (local < 0 || distance[local] == 0)
            {
                continue;
            }

            distance[local] = 0;
            queue[tail++] = local;
        }

        while (head < tail)
        {
            int current = queue[head++];
            int nextDistance = distance[current] + 1;
            foreach (int next in graph.Adjacency[current])
            {
                if (distance[next] > nextDistance)
                {
                    distance[next] = nextDistance;
                    queue[tail++] = next;
                }
            }
        }

        return distance;
    }

    private static bool RemovingKeepsComponentConnected(
        WorldGrid world,
        WalkGraph graph,
        ComponentLabels components,
        List<int> componentCells,
        bool[] active,
        int[] localByCell,
        int candidateLocal)
    {
        int remaining = 0;
        for (var local = 0; local < active.Length; local++)
        {
            if (active[local] && local != candidateLocal)
            {
                remaining++;
            }
        }

        if (remaining == 0)
        {
            return false;
        }

        int width = world.Width;
        int height = world.Height;
        int candidateCell = componentCells[candidateLocal];
        int candidateX = candidateCell % width;
        int candidateY = candidateCell / width;
        int start = -1;
        foreach ((int dx, int dy) in AllNeighbors)
        {
            int nx = candidateX + dx;
            int ny = candidateY + dy;
            if (nx < 0 || ny < 0 || nx >= width || ny >= height)
            {
                continue;
            }

            int local = localByCell[nx + width * ny];
            if (local >= 0 && active[local] && local != candidateLocal)
            {
                start = local;
                break;
            }
        }

        if (start < 0)
        {
            return false;
        }

        var visited = new bool[componentCells.Count];
        var queue = new Queue<int>();
        visited[start] = true;
        queue.Enqueue(start);
        int count = 1;
        while (queue.TryDequeue(out int current))
        {
            int currentCell = componentCells[current];
            int currentX = currentCell % width;
            int currentY = currentCell / width;
            foreach (int next in graph.Adjacency[current])
            {
                if (!active[next] || next == candidateLocal || visited[next])
                {
                    continue;
                }

                int nextCell = componentCells[next];
                int nextX = nextCell % width;
                int nextY = nextCell / width;
                int dx = nextX - currentX;
                int dy = nextY - currentY;
                if (dx != 0 && dy != 0)
                {
                    // Une mare en (candidateX, candidateY) bloque le passage en coin : les
                    // deux cases cardinales intermédiaires ne sont plus praticables.
                    int cornerX = currentX + dx + width * currentY;
                    int cornerY = currentX + width * (currentY + dy);
                    if (cornerX == candidateCell || cornerY == candidateCell)
                    {
                        continue;
                    }
                }

                visited[next] = true;
                queue.Enqueue(next);
                count++;
            }
        }

        return count == remaining;
    }

    private static bool IsPondColumnEligible(
        WorldGrid world,
        MovementGraph movement,
        ComponentLabels components,
        int label,
        int x,
        int y,
        HashSet<long> spawnColumns,
        HashSet<long> occupiedColumns,
        out int approachCell)
    {
        approachCell = -1;
        long key = ColumnKey(x, y);
        if (spawnColumns.Contains(key) || occupiedColumns.Contains(key))
        {
            return false;
        }

        var surface = world.GetSurfaceColumn(x, y);
        if (surface.SurfaceZ < 3 || surface.SurfaceZ + 1 >= world.VerticalSize)
        {
            return false;
        }

        if (HasOverrideAtOrAbove(world, x, y, surface.SurfaceZ - 1))
        {
            return false;
        }

        approachCell = FindApproachCellCore(
            world,
            movement,
            components,
            label,
            x,
            y,
            surface);
        return approachCell >= 0;
    }

    private static int FindApproachCell(
        WorldGrid world,
        MovementGraph movement,
        ComponentLabels components,
        int label,
        int x,
        int y,
        int[] localByCell,
        bool[] active)
    {
        var surface = world.GetSurfaceColumn(x, y);
        int best = -1;
        int width = world.Width;
        foreach ((int dx, int dy) in CardinalNeighbors)
        {
            int nx = x + dx;
            int ny = y + dy;
            if (nx < 0 || ny < 0 || nx >= width || ny >= world.Height)
            {
                continue;
            }

            int cell = nx + width * ny;
            int local = localByCell[cell];
            if (local < 0 || !active[local] || components.LabelOf(nx, ny) != label)
            {
                continue;
            }

            if (!movement.CanStandAt(nx, ny, out int feetZ))
            {
                continue;
            }

            if (Math.Abs(feetZ - (surface.SurfaceZ - 1)) > 1 &&
                Math.Abs(feetZ - surface.SurfaceZ) > 1)
            {
                continue;
            }

            if (best < 0 || cell < best)
            {
                best = cell;
            }
        }

        return best;
    }

    private static int FindApproachCellCore(
        WorldGrid world,
        MovementGraph movement,
        ComponentLabels components,
        int label,
        int x,
        int y,
        SurfaceColumn surface)
    {
        int best = -1;
        int width = world.Width;
        foreach ((int dx, int dy) in CardinalNeighbors)
        {
            int nx = x + dx;
            int ny = y + dy;
            if (nx < 0 || ny < 0 || nx >= width || ny >= world.Height)
            {
                continue;
            }

            if (components.LabelOf(nx, ny) != label)
            {
                continue;
            }

            if (!movement.CanStandAt(nx, ny, out int feetZ))
            {
                continue;
            }

            if (Math.Abs(feetZ - (surface.SurfaceZ - 1)) > 1 &&
                Math.Abs(feetZ - surface.SurfaceZ) > 1)
            {
                continue;
            }

            int cell = nx + width * ny;
            if (best < 0 || cell < best)
            {
                best = cell;
            }
        }

        return best;
    }

    private static void PlacePond(WorldGrid world, WorldZone[] zones, int x, int y, ushort waterMaterialId)
    {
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
            new BlockOverride(waterMaterialId, 0, IsAir: false));
        world.SetBlockOverride(
            new BlockCoordinate(x, y, surface.SurfaceZ),
            new BlockOverride(waterMaterialId, 0, IsAir: false));
        zones[x + world.Width * y] = WorldZone.Shore;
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
        int label,
        HashSet<long> occupiedColumns,
        IReadOnlyList<int> anchorCells)
    {
        int width = world.Width;
        int height = world.Height;
        int[]? distance = null;
        if (anchorCells.Count > 0)
        {
            distance = new int[checked(width * height)];
            Array.Fill(distance, -1);
            var queue = new Queue<int>();
            foreach (int cell in anchorCells)
            {
                int x = cell % width;
                int y = cell / width;
                if (components.LabelOf(x, y) != label || !movement.CanStandAt(x, y, out _))
                {
                    continue;
                }

                if (distance[cell] < 0)
                {
                    distance[cell] = 0;
                    queue.Enqueue(cell);
                }
            }

            while (queue.TryDequeue(out int current))
            {
                int currentDistance = distance[current];
                if (currentDistance >= MaximumWalkSteps)
                {
                    continue;
                }

                int x = current % width;
                int y = current / width;
                foreach ((int dx, int dy) in WaveNeighbors)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                    {
                        continue;
                    }

                    int next = nx + width * ny;
                    if (distance[next] >= 0 || components.LabelOf(nx, ny) != label)
                    {
                        continue;
                    }

                    if (!movement.CanStep(x, y, nx, ny))
                    {
                        continue;
                    }

                    distance[next] = currentDistance + 1;
                    queue.Enqueue(next);
                }
            }
        }

        int fallback = -1;
        foreach (int index in componentCells)
        {
            int x = index % width;
            int y = index / width;
            if (occupiedColumns.Contains(ColumnKey(x, y)) || !movement.CanStandAt(x, y, out _))
            {
                continue;
            }

            if (fallback < 0)
            {
                fallback = index;
            }

            if (distance is null || (distance[index] >= 0 && distance[index] <= MaximumWalkSteps))
            {
                return index;
            }
        }

        return fallback;
    }

    private static long ColumnKey(int x, int y) => ((long)x << 32) | (uint)y;
}
