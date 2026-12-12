// SPDX-License-Identifier: GPL-3.0-or-later
using System.Reflection;
using System.Text.Json;

namespace Setup.Core.Distribution;

/// <summary>
/// Une entrée du manifeste livré (`installer/build/components.json`), telle qu'elle
/// est écrite dans le dépôt. Aucune valeur n'est recopiée : le préflight et le monde
/// de démonstration lisent cette source.
/// </summary>
public sealed record ShippedComponent(
    string Id,
    string Version,
    bool Mandatory,
    string NameFr,
    string NameEn,
    string DescriptionFr,
    string DescriptionEn,
    string License,
    IReadOnlyList<string> Requires,
    string InstallRoot,
    string? ManifestPath,
    IReadOnlyDictionary<string, string> Executables);

/// <summary>
/// Le manifeste réellement livré, embarqué dans l'assembly. Il décrit les composants
/// que la distribution installe : identifiants, versions, dépendances et racines.
/// </summary>
public sealed class ShippedManifest
{
    /// <summary>Nom de la ressource embarquée (voir `Setup.Core.csproj`).</summary>
    public const string ResourceName = "LIVEX.components.json";

    private ShippedManifest(string productVersion, IReadOnlyList<ShippedComponent> components)
    {
        ProductVersion = productVersion;
        Components = components;
    }

    /// <summary>Version du produit, telle que le manifeste la porte.</summary>
    public string ProductVersion { get; }

    public IReadOnlyList<ShippedComponent> Components { get; }

    /// <summary>Charge le manifeste embarqué. Lève si la ressource manque.</summary>
    public static ShippedManifest Load()
    {
        var assembly = typeof(ShippedManifest).Assembly;
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException(
                $"Ressource embarquée absente : {ResourceName}. Vérifier Setup.Core.csproj.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Lit un manifeste depuis son JSON. Sert aussi aux tests.</summary>
    public static ShippedManifest Parse(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var version = root.TryGetProperty("version", out var versionElement)
            ? versionElement.GetString() ?? string.Empty
            : string.Empty;

        var components = new List<ShippedComponent>();
        if (root.TryGetProperty("components", out var array) && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in array.EnumerateArray())
            {
                components.Add(new ShippedComponent(
                    Id: Text(item, "id"),
                    Version: Text(item, "version"),
                    Mandatory: item.TryGetProperty("mandatory", out var mandatory) &&
                               mandatory.ValueKind == JsonValueKind.True,
                    NameFr: Text(item, "nameFr"),
                    NameEn: Text(item, "nameEn"),
                    DescriptionFr: Text(item, "descriptionFr"),
                    DescriptionEn: Text(item, "descriptionEn"),
                    License: Text(item, "license"),
                    Requires: Strings(item, "requires"),
                    InstallRoot: Text(item, "installRoot"),
                    ManifestPath: item.TryGetProperty("manifest", out var manifest) &&
                                  manifest.ValueKind == JsonValueKind.String
                        ? manifest.GetString()
                        : null,
                    Executables: Map(item, "executables")));
            }
        }

        return new ShippedManifest(version, components);
    }

    /// <summary>
    /// Contrôles du manifeste livré. Quand <paramref name="root"/> est fourni, chaque
    /// composant qui déclare un manifeste est recoupé avec ce fichier : identifiant et
    /// version doivent concorder. C'est ce recoupement qui attrape une version qui
    /// dérive entre le manifeste et le composant.
    /// </summary>
    public IReadOnlyList<string> Validate(string? root = null)
    {
        var issues = new List<string>();

        if (string.IsNullOrWhiteSpace(ProductVersion))
        {
            issues.Add("version du produit absente");
        }

        if (Components.Count == 0)
        {
            issues.Add("aucun composant déclaré");
            return issues;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var component in Components)
        {
            if (string.IsNullOrWhiteSpace(component.Id))
            {
                issues.Add("composant sans identifiant");
                continue;
            }

            if (!ids.Add(component.Id))
            {
                issues.Add($"identifiant de composant dupliqué : {component.Id}");
            }

            if (string.IsNullOrWhiteSpace(component.Version))
            {
                issues.Add($"version absente pour {component.Id}");
            }

            if (string.IsNullOrWhiteSpace(component.InstallRoot))
            {
                issues.Add($"racine d'installation absente pour {component.Id}");
            }

            if (string.IsNullOrWhiteSpace(component.License))
            {
                issues.Add($"licence absente pour {component.Id}");
            }

            if (string.IsNullOrWhiteSpace(component.NameFr) || string.IsNullOrWhiteSpace(component.NameEn))
            {
                issues.Add($"libellé manquant : {component.Id}");
            }
        }

        foreach (var component in Components)
        {
            foreach (var required in component.Requires)
            {
                var target = Components.FirstOrDefault(c => c.Id == required);
                if (target is null)
                {
                    issues.Add($"{component.Id} requiert un composant absent du manifeste : {required}");
                    continue;
                }

                if (component.Mandatory && !target.Mandatory)
                {
                    issues.Add($"un composant obligatoire dépend d'un composant facultatif : {component.Id} → {required}");
                }
            }
        }

        if (root is not null)
        {
            issues.AddRange(ValidateComponentManifests(root));
        }

        return issues;
    }

    /// <summary>Recoupement avec les manifestes de composant du dépôt.</summary>
    private IReadOnlyList<string> ValidateComponentManifests(string root)
    {
        var issues = new List<string>();
        foreach (var component in Components.Where(c => !string.IsNullOrWhiteSpace(c.ManifestPath)))
        {
            var path = Path.Combine(root, component.ManifestPath!);
            if (!File.Exists(path))
            {
                issues.Add($"{component.Id} : manifeste déclaré introuvable ({component.ManifestPath})");
                continue;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (IOException exception)
            {
                issues.Add($"{component.Id} : manifeste illisible ({component.ManifestPath}) : {exception.Message}");
                continue;
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(text);
            }
            catch (JsonException exception)
            {
                issues.Add($"{component.Id} : manifeste illisible ({component.ManifestPath}) : {exception.Message}");
                continue;
            }

            using (document)
            {
                var manifestId = Text(document.RootElement, "id");
                var manifestVersion = Text(document.RootElement, "version");

                if (!string.Equals(manifestId, component.Id, StringComparison.Ordinal))
                {
                    issues.Add($"{component.Id} : le manifeste {component.ManifestPath} déclare « {manifestId} »");
                }

                if (!string.Equals(manifestVersion, component.Version, StringComparison.Ordinal))
                {
                    issues.Add($"{component.Id} : version {component.Version} au manifeste, " +
                               $"{manifestVersion} dans {component.ManifestPath}");
                }
            }
        }

        return issues;
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;

    private static IReadOnlyList<string> Strings(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString() ?? string.Empty)
                .ToArray()
            : [];

    private static IReadOnlyDictionary<string, string> Map(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        return value.EnumerateObject()
            .Where(property => property.Value.ValueKind == JsonValueKind.String)
            .ToDictionary(
                property => property.Name,
                property => property.Value.GetString() ?? string.Empty,
                StringComparer.Ordinal);
    }
}
