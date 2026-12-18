using Prism.Content;

namespace Prism.Content.Tests;

public sealed class ContentPackCatalogTests
{
    private static string RepositoryContentRoot()
    {
        string? directory = AppContext.BaseDirectory;
        for (int depth = 0; depth < 8 && directory is not null; depth++)
        {
            string candidate = Path.Combine(directory, "content");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "minimal", "pack.json")))
            {
                return candidate;
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        throw new DirectoryNotFoundException("content/ minimal introuvable depuis le répertoire de test");
    }

    [Fact]
    public void ListsInstalledPacksWithTheirContentHash()
    {
        string root = RepositoryContentRoot();

        IReadOnlyList<ContentPackSummary> packs = ContentPackCatalog.List(root);

        ContentPackSummary minimal = Assert.Single(packs, pack => pack.Id == "livex_minimal");
        Assert.Equal("0.1.0", minimal.Version);
        Assert.True(minimal.Valid);
        Assert.Matches("^[0-9A-F]{64}$", minimal.ContentHash);
        Assert.Empty(minimal.Errors);
        Assert.All(packs.Where(pack => pack.Valid), pack => Assert.Matches("^[0-9A-F]{64}$", pack.ContentHash!));
    }

    [Fact]
    public void TheSamePackGivesTheSameHashOnTwoListings()
    {
        string root = RepositoryContentRoot();

        string? first = ContentPackCatalog.List(root)
            .Single(pack => pack.Id == "livex_minimal").ContentHash;
        string? second = ContentPackCatalog.List(root)
            .Single(pack => pack.Id == "livex_minimal").ContentHash;

        Assert.Equal(first, second);
        Assert.NotNull(first);
    }

    [Fact]
    public void AnInvalidPackIsStillListedWithItsErrors()
    {
        string root = Path.Combine(Path.GetTempPath(), $"prism-packs-{Guid.NewGuid():N}");
        string pack = Path.Combine(root, "broken");
        Directory.CreateDirectory(pack);
        File.WriteAllText(Path.Combine(pack, "pack.json"),
            """{"id":"broken_pack","version":"0.0.1","schemaVersion":"1.0.0"}""");
        try
        {
            IReadOnlyList<ContentPackSummary> packs = ContentPackCatalog.List(root);

            ContentPackSummary summary = Assert.Single(packs);
            Assert.Equal("broken_pack", summary.Id);
            Assert.Equal("0.0.1", summary.Version);
            Assert.False(summary.Valid);
            Assert.Null(summary.ContentHash);
            Assert.NotEmpty(summary.Errors);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void MissingContentDirectoryThrows()
    {
        string missing = Path.Combine(Path.GetTempPath(), $"prism-no-packs-{Guid.NewGuid():N}");
        Assert.Throws<DirectoryNotFoundException>(() => ContentPackCatalog.List(missing));
    }
}
