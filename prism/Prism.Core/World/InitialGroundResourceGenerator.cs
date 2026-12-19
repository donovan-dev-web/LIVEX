using Prism.Core.Determinism;

namespace Prism.Core.World;

public static class InitialGroundResourceGenerator
{
    private const string RandomStreamPrefix = "world.initial-resources";

    // Les piles de départ sont filtrées sur les composantes peuplées (celles qui
    // contiennent au moins un site d'apparition) : une pile sur un plateau isolé
    // n'est atteignable par aucun agent.

    /// <summary>
    /// Pose les piles déclarées. Quand des sites d'apparition sont fournis (REV-80), la
    /// zone de chaque ressource est <b>recentrée</b> sur leur moyenne : le monde (mares,
    /// relief) déplace les sites, et la réserve de départ suit les agents là où ils
    /// apparaissent. La zone garde sa taille ; elle est seulement décalée et bornée au
    /// monde. Aucun tirage nouveau : le flux aléatoire par ressource est inchangé.
    /// </summary>
    public static IReadOnlyList<InitialGroundItemSpawn> Generate(
        WorldGrid world,
        ulong seed,
        IReadOnlyList<InitialGroundResourceDefinition> resources,
        IReadOnlyList<BlockCoordinate>? spawnSites = null,
        MovementRules? movementRules = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(resources);

        if (resources.Count == 0)
        {
            return [];
        }

        var result = new List<InitialGroundItemSpawn>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var resource in resources.OrderBy(static resource => resource.Id, StringComparer.Ordinal))
        {
            Validate(resource, world);
            if (!ids.Add(resource.Id))
            {
                throw new InvalidDataException($"Initial resource id '{resource.Id}' is duplicated.");
            }

            int areaX = resource.X;
            int areaY = resource.Y;
            if (spawnSites is { Count: > 0 })
            {
                long sumX = 0;
                long sumY = 0;
                foreach (BlockCoordinate site in spawnSites)
                {
                    sumX += site.X;
                    sumY += site.Y;
                }

                int meanX = (int)(sumX / spawnSites.Count);
                int meanY = (int)(sumY / spawnSites.Count);
                areaX = Math.Clamp(meanX - (resource.Width / 2), 0, world.Width - resource.Width);
                areaY = Math.Clamp(meanY - (resource.Height / 2), 0, world.Height - resource.Height);
            }

            var candidates = new List<BlockCoordinate>();
            for (var y = areaY; y < areaY + resource.Height; y++)
            {
                for (var x = areaX; x < areaX + resource.Width; x++)
                {
                    var position = new BlockCoordinate(x, y, world.GetSurfaceColumn(x, y).SurfaceZ + 1);
                    if (position.Z < world.VerticalSize &&
                        (!world.TryGetBlockOverride(position, out var block) || block.IsAir))
                    {
                        candidates.Add(position);
                    }
                }
            }

            if (spawnSites is { Count: > 0 } && movementRules is not null)
            {
                var components = ComponentLabels.Build(world, new MovementGraph(world, movementRules));
                var populated = new HashSet<int>();
                foreach (BlockCoordinate site in spawnSites)
                {
                    int label = components.LabelOf(site.X, site.Y);
                    if (label >= 0)
                    {
                        populated.Add(label);
                    }
                }

                if (populated.Count > 0)
                {
                    candidates.RemoveAll(candidate =>
                        !populated.Contains(components.LabelOf(candidate.X, candidate.Y)));
                }
            }

            if (resource.Count > candidates.Count)
            {
                throw new InvalidDataException(
                    $"Initial resource '{resource.Id}' requests {resource.Count} stacks but only " +
                    $"{candidates.Count} clear ground positions are available in its area.");
            }

            var random = new Xoshiro256StarStar(
                DeterministicRandom.DeriveStreamSeed(seed, $"{RandomStreamPrefix}.{resource.Id}"));
            for (var index = candidates.Count - 1; index > 0; index--)
            {
                var swapIndex = random.NextInt(0, index + 1);
                (candidates[index], candidates[swapIndex]) = (candidates[swapIndex], candidates[index]);
            }

            int? freshness = resource.ShelfLifeTicks == 0
                ? null
                : checked(resource.ShelfLifeTicks * 1000);
            for (var index = 0; index < resource.Count; index++)
            {
                result.Add(new InitialGroundItemSpawn(
                    new AgentItemStack(
                        resource.ItemTypeId,
                        resource.Quantity,
                        resource.MaxStackSize,
                        FreshnessPermilleTicks: freshness,
                        FreshnessUpdatedTick: 0),
                    candidates[index]));
            }
        }

        return result;
    }

    private static void Validate(InitialGroundResourceDefinition resource, WorldGrid world)
    {
        if (string.IsNullOrWhiteSpace(resource.Id) ||
            resource.MaxStackSize <= 0 ||
            resource.Quantity <= 0 ||
            resource.Quantity > resource.MaxStackSize ||
            resource.Count <= 0 ||
            resource.X < 0 ||
            resource.Y < 0 ||
            resource.Width <= 0 ||
            resource.Height <= 0 ||
            resource.X > world.Width - resource.Width ||
            resource.Y > world.Height - resource.Height ||
            resource.ShelfLifeTicks is < 0 or > int.MaxValue / 1000)
        {
            throw new InvalidDataException($"Initial resource '{resource.Id}' has invalid placement or item data.");
        }
    }
}
