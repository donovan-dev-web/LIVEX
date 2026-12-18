using System.Text.Json;

namespace Prism.Content;

/// <summary>Description d'un pack installé, avec son empreinte de contenu.</summary>
public sealed record ContentPackSummary(
    string Id,
    string Version,
    string Directory,
    string? ContentHash,
    bool Valid,
    IReadOnlyList<ContentValidationError> Errors);

/// <summary>
/// Catalogue des packs disponibles sous un répertoire de contenu. Chaque pack est
/// compilé à la demande, sans lancer de monde ni de simulation : l'empreinte
/// <c>contentHash</c> est celle qui est publiée par l'hôte et vérifiée à la reprise.
/// </summary>
public static class ContentPackCatalog
{
    /// <summary>
    /// Liste les packs sous <paramref name="rootDirectory"/> : le répertoire lui-même
    /// s'il porte un <c>pack.json</c>, puis tout sous-répertoire qui en porte un.
    /// Ordre déterministe par chemin relatif. Un pack invalide reste listé avec ses
    /// erreurs pour que le Launcher puisse afficher la cause.
    /// </summary>
    public static IReadOnlyList<ContentPackSummary> List(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        string root = Path.GetFullPath(rootDirectory);
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException($"Le répertoire de contenu n'existe pas : {root}");
        }

        var candidates = new List<string>();
        if (File.Exists(Path.Combine(root, "pack.json")))
        {
            candidates.Add(root);
        }

        candidates.AddRange(Directory
            .EnumerateFiles(root, "pack.json", SearchOption.AllDirectories)
            .Select(path => Path.GetDirectoryName(path)!)
            .Where(directory => !string.Equals(directory, root, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal));

        var compiler = new ContentPackCompiler();
        var packs = new List<ContentPackSummary>(candidates.Count);
        foreach (string directory in candidates
                     .OrderBy(candidate => Path.GetRelativePath(root, candidate), StringComparer.Ordinal))
        {
            string? id = null;
            string? version = null;
            bool metadataRead = false;
            string packJson = Path.Combine(directory, "pack.json");
            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(packJson));
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    id = document.RootElement.TryGetProperty("id", out JsonElement idElement)
                        ? idElement.GetString()
                        : null;
                    version = document.RootElement.TryGetProperty("version", out JsonElement versionElement)
                        ? versionElement.GetString()
                        : null;
                    metadataRead = !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(version);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                // Le compilateur rendra l'erreur nommée du pack ; le catalogue garde la ligne.
            }

            ContentCompilationResult compilation = compiler.CompileDirectory(directory);
            if (compilation.Succeeded && compilation.Pack is not null)
            {
                packs.Add(new ContentPackSummary(
                    compilation.Pack.Manifest.Id,
                    compilation.Pack.Manifest.Version,
                    directory,
                    compilation.Pack.ContentHash,
                    true,
                    []));
                continue;
            }

            packs.Add(new ContentPackSummary(
                metadataRead ? id! : string.Empty,
                metadataRead ? version! : string.Empty,
                directory,
                null,
                false,
                compilation.Errors));
        }

        return packs;
    }
}
