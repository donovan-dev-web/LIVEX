using Prism.Core.World;

namespace Prism.Content.Tests;

/// <summary>
/// Empreinte de monde <c>WorldGenVersion 2</c> produite par le pack minimal, sur les trois graines
/// de référence (lot L5 / G2). Les valeurs sont celles du relevé du 29 novembre 2026
/// (Windows x64, .NET 10) et sont rejouées telles quelles par la matrice CI Windows/Linux.
/// </summary>
public sealed class WorldV2FingerprintTests
{
    // Relevé du 11 décembre 2026 (REV-43) — pack minimal, 256 × 256 × 64. L'empreinte de monde
    // dépend du `contentHash` du pack : l'affleurement de pierre (`world.stoneOutcrops`) a
    // changé le pack, donc le hash, et cinq blocs de pierre sont désormais posés en surcharge
    // près de la zone d'apparition. Anciennes valeurs du 10 décembre 2026 :
    // 5 736 469 057 491 437 186 / 8 854 212 592 826 731 653 / 12 819 276 740 778 726 720.
    // 12 décembre 2026 (REV-77) : le pack minimal porte `initialResources` (80 piles de 8
    // galettes, REV-76). L'empreinte de monde dépend du `contentHash` du pack : elle est
    // re-mesurée ici, deux runs identiques. Anciennes valeurs (REV-43) :
    // 4 944 269 235 643 745 336 / 610 198 352 612 439 893 / 4 159 988 830 176 041 141.
    // 12 décembre 2026 (REV-79) : `world.ponds` pose une mare d'eau douce tous les 32 blocs
    // dans les zones habitables ; 611, 585 et 676 cellules d'eau pour les trois graines. Le
    // pack change donc l'empreinte par construction. Anciennes valeurs (REV-77) :
    // 13 022 077 028 325 251 179 / 16 024 789 307 129 025 158 / 49 827 160 773 889 158.
    // 18 décembre 2026 (REV-142, loi du 13 décembre) : chaque composante de marche praticable
    // reçoit au moins un accès à l'eau et une nourriture atteignables. La couronne de bordure
    // (rocheuse, isolée, 6 000 cases, sans mare) gagne une mare d'une colonne et les petites
    // composantes sans nourriture une pile d'un objet comestible ; le `contentHash` du pack
    // ne change pas. Mesuré deux fois, Release Windows x64. Anciennes valeurs (REV-79) :
    // 9 821 255 460 518 593 637 / 12 513 332 674 605 027 051 / 6 452 583 147 341 294 330.
    // 18 décembre 2026 (décision de Donovan du 18 décembre, issue de REV-144) : la mare
    // garantie est posée au centre de graphe de la composante et répétée pour que toute la
    // composante soit à 64 pas de marche au plus d'une case d'approche ; la nourriture
    // garantie est posée à 64 pas au plus d'une approche d'eau. La couronne de bordure
    // passe d'une mare à huit et les empreintes de monde sont recalées une fois ; le
    // `contentHash` du pack ne change pas. Anciennes valeurs (REV-142) :
    // 1 609 441 484 941 450 332 / 16 542 610 147 175 108 735 / 14 775 798 478 994 139 528.
    // 19 décembre 2026 (lot 2, décision Donovan) : 417 piles initiales de galettes (3 336
    // unités) et filtre des ressources initiales sur les composantes peuplées. contentHash et
    // empreintes re-mesurés. Anciennes valeurs (REV-144) :
    // 6 687 859 431 950 343 370 / 3 793 211 542 493 685 483 / 15 843 328 827 675 763 657.
    private const ulong Seed12345Hash = 13_299_013_960_493_768_570UL;
    private const ulong Seed424242Hash = 15_968_916_071_318_242_691UL;
    private const ulong Seed999Hash = 16_943_263_418_596_290_129UL;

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
