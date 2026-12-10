using Prism.Core.World;

namespace Prism.Content.Tests;

/// <summary>
/// Empreinte de monde <c>WorldGenVersion 2</c> produite par le pack minimal, sur les trois graines
/// de référence (lot L5 / G2). Les valeurs sont celles du relevé du 29 novembre 2026
/// (Windows x64, .NET 10) et sont rejouées telles quelles par la matrice CI Windows/Linux.
/// </summary>
public sealed class WorldV2FingerprintTests
{
    // Relevé du 10 décembre 2026 (REV-39) — pack minimal, 256 × 256 × 64. L'empreinte de monde
    // dépend du `contentHash` du pack, donc la déclaration des mises à jour l'a déplacée.
    private const ulong Seed12345Hash = 5_736_469_057_491_437_186UL;
    private const ulong Seed424242Hash = 8_854_212_592_826_731_653UL;
    private const ulong Seed999Hash = 12_819_276_740_778_726_720UL;

    [Fact]
    public void MinimalPackGeneratesWorldGenVersion2()
    {
        var config = CompileMinimalWorldConfig();

        Assert.Equal(2, config.WorldGenVersion);
    }

    [Fact]
    public void ReferenceSeedsProduceGoldenWorldV2Hashes()
    {
        var config = CompileMinimalWorldConfig();

        var expected = new Dictionary<ulong, ulong>
        {
            [12_345UL] = Seed12345Hash,
            [424_242UL] = Seed424242Hash,
            [999UL] = Seed999Hash,
        };

        foreach (var (seed, hash) in expected)
        {
            var world = WorldGenerator.Generate(seed, config);
            Assert.Equal(2, world.WorldGenVersion);
            Assert.Equal(seed, world.Seed);
            Assert.Equal(hash, world.WorldHash);
            // Jouabilité : la génération trouve ses sites d'apparition (aucune tentative dérivée).
            Assert.Equal(0, world.Attempt);
            Assert.NotEmpty(world.SpawnSites);
        }
    }

    [Fact]
    public void WorldV2GenerationIsReproducibleWithinTheSameBuild()
    {
        var config = CompileMinimalWorldConfig();

        foreach (var seed in new ulong[] { 12_345UL, 424_242UL, 999UL })
        {
            var first = WorldGenerator.Generate(seed, config);
            var second = WorldGenerator.Generate(seed, config);

            Assert.Equal(first.WorldHash, second.WorldHash);
            Assert.Equal(first.SpawnSites, second.SpawnSites);
            Assert.Equal(first.OreBlocksPlaced, second.OreBlocksPlaced);
            Assert.Equal(first.WaterBlocksPlaced, second.WaterBlocksPlaced);
            Assert.Equal(first.Trees, second.Trees);
        }
    }

    private static WorldGenerationConfig CompileMinimalWorldConfig()
    {
        var root = Path.Combine(FindPrismRoot(), "content", "minimal");
        var compilation = new ContentPackCompiler().CompileDirectory(root);
        Assert.True(compilation.Succeeded, string.Join(Environment.NewLine, compilation.Errors));
        Assert.NotNull(compilation.Pack);

        return WorldGenerationConfigCompiler.Compile(compilation.Pack!);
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
