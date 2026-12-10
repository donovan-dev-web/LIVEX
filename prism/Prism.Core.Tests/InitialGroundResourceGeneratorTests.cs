using Prism.Core.World;

namespace Prism.Core.Tests;

public sealed class InitialGroundResourceGeneratorTests
{
    [Fact]
    public void PlacesUniqueStacksDeterministicallyOnClearSurfaceCells()
    {
        var world = CreateFlatWorld(4, 4);
        world.SetBlockOverride(new BlockCoordinate(0, 0, 5), new BlockOverride(2, 0, false));
        var resources = new[]
        {
            new InitialGroundResourceDefinition(
                "food-west",
                ItemTypeId: 7,
                MaxStackSize: 16,
                Quantity: 2,
                Count: 3,
                X: 0,
                Y: 0,
                Width: 2,
                Height: 2,
                ShelfLifeTicks: 50),
        };

        var first = InitialGroundResourceGenerator.Generate(world, 123, resources);
        var second = InitialGroundResourceGenerator.Generate(world, 123, resources);

        Assert.Equal(first, second);
        Assert.Equal(3, first.Count);
        Assert.Equal(3, first.Select(item => item.Position).Distinct().Count());
        Assert.DoesNotContain(first, item => item.Position == new BlockCoordinate(0, 0, 5));
        Assert.All(first, item =>
        {
            Assert.Equal(7, item.Stack.ItemTypeId);
            Assert.Equal(2, item.Stack.Quantity);
            Assert.Equal(50_000, item.Stack.FreshnessPermilleTicks);
            Assert.InRange(item.Position.X, 0, 1);
            Assert.InRange(item.Position.Y, 0, 1);
            Assert.Equal(5, item.Position.Z);
        });
    }

    [Fact]
    public void RejectsResourceCountsThatExceedClearPositions()
    {
        var world = CreateFlatWorld(2, 2);
        var resource = new InitialGroundResourceDefinition(
            "food-west",
            ItemTypeId: 7,
            MaxStackSize: 16,
            Quantity: 2,
            Count: 5,
            X: 0,
            Y: 0,
            Width: 2,
            Height: 2);

        var exception = Assert.Throws<InvalidDataException>(() =>
            InitialGroundResourceGenerator.Generate(world, 123, [resource]));

        Assert.Contains("only 4 clear ground positions", exception.Message, StringComparison.Ordinal);
    }

    private static WorldGrid CreateFlatWorld(int width, int height)
    {
        var world = new WorldGrid(width, height, regionSize: 2, verticalSize: 16);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                world.SetSurfaceColumn(x, y, new SurfaceColumn(4, 1, 0, 0));
            }
        }

        return world;
    }
}
