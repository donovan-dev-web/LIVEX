using Prism.Content;
using Prism.Core.World;

namespace Prism.Content.Tests;

public sealed class WorldGenerationConfigCompilerTests
{
    [Fact]
    public void CompilesMinimalPackWorldParametersAndTreeTemplates()
    {
        var root = Path.Combine(FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));

        var config = WorldGenerationConfigCompiler.Compile(compilation.Pack!);

        Assert.Equal((256, 256, 64, 16), (config.Width, config.Height, config.VerticalSize, config.RegionSize));
        Assert.Equal(compilation.Pack!.ContentHash, config.ContentHash);
        Assert.Contains(config.TreeTemplates, template => template.Id == "tree_oak_small");
        Assert.Contains(config.OreVeins, vein => vein.Id == "iron_ore");
        Assert.NotNull(config.SpawnResources);
        Assert.NotNull(config.SpawnConfig);
        Assert.Equal(compilation.Pack.Registries.Materials.GetId("grass"), config.Materials.Grass);
    }

    [Fact]
    public void RejectsUnsupportedWorldDimensions()
    {
        var root = Path.Combine(FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));
        using var parameters = System.Text.Json.JsonDocument.Parse(
            """{"world":{"size":[8,256,64],"regionSize":[16,16]}}""");

        var exception = Assert.Throws<InvalidDataException>(() =>
            WorldGenerationConfigCompiler.Compile(compilation.Pack! with
            {
                Parameters = parameters.RootElement.Clone(),
            }));

        Assert.Contains("dimensions", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CompilesValidatedInitialResourceFieldsFromPackParameters()
    {
        var root = Path.Combine(FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));
        using var parameters = System.Text.Json.JsonDocument.Parse(
            """{"world":{"size":[96,96,64],"regionSize":[16,16]},"initialResources":[{"id":"food-west","item":"flatbread","quantity":2,"count":8,"area":[10,20,16,12]}]}""");

        var config = WorldGenerationConfigCompiler.Compile(compilation.Pack! with
        {
            Parameters = parameters.RootElement.Clone(),
        });

        var resource = Assert.Single(config.InitialResources!);
        Assert.Equal("food-west", resource.Id);
        Assert.Equal(compilation.Pack.Registries.Items.GetId("flatbread"), resource.ItemTypeId);
        Assert.Equal(2, resource.Quantity);
        Assert.Equal(8, resource.Count);
        Assert.Equal((10, 20, 16, 12), (resource.X, resource.Y, resource.Width, resource.Height));
        Assert.Equal(compilation.Pack.Items.Single(item => item.Id == "flatbread").ShelfLifeTicks,
            resource.ShelfLifeTicks);
    }

    [Theory]
    [InlineData("""{"initialResources":[{"id":"bad-item","item":"unknown","quantity":1,"count":1,"area":[0,0,1,1]}]}""", "unknown item")]
    [InlineData("""{"initialResources":[{"id":"bad-area","item":"flatbread","quantity":1,"count":2,"area":[0,0,1,1]}]}""", "invalid quantity or area")]
    [InlineData("""{"initialResources":[{"id":"missing-area","item":"flatbread","quantity":1,"count":1}]}""", "invalid quantity or area")]
    [InlineData("""{"initialResources":[{"id":"unknown-field","item":"flatbread","quantity":1,"count":1,"area":[0,0,1,1],"extra":true}]}""", "unknown property")]
    [InlineData("""{"initialResources":[{"id":"first","id":"second","item":"flatbread","quantity":1,"count":1,"area":[0,0,1,1]}]}""", "duplicate property")]
    [InlineData("""{"initialResources":{}}""", "must be an array")]
    public void RejectsInvalidInitialResourceDefinitions(string json, string expectedMessage)
    {
        var root = Path.Combine(FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));
        using var parameters = System.Text.Json.JsonDocument.Parse(json);

        var exception = Assert.Throws<InvalidDataException>(() =>
            WorldGenerationConfigCompiler.Compile(compilation.Pack! with
            {
                Parameters = parameters.RootElement.Clone(),
            }));

        Assert.Contains(expectedMessage, exception.Message, StringComparison.Ordinal);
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
