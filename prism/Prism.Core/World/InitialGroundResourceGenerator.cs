using Prism.Core.Determinism;

namespace Prism.Core.World;

public static class InitialGroundResourceGenerator
{
    private const string RandomStreamPrefix = "world.initial-resources";

    public static IReadOnlyList<InitialGroundItemSpawn> Generate(
        WorldGrid world,
        ulong seed,
        IReadOnlyList<InitialGroundResourceDefinition> resources)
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

            var candidates = new List<BlockCoordinate>();
            for (var y = resource.Y; y < resource.Y + resource.Height; y++)
            {
                for (var x = resource.X; x < resource.X + resource.Width; x++)
                {
                    var position = new BlockCoordinate(x, y, world.GetSurfaceColumn(x, y).SurfaceZ + 1);
                    if (position.Z < world.VerticalSize &&
                        (!world.TryGetBlockOverride(position, out var block) || block.IsAir))
                    {
                        candidates.Add(position);
                    }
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
