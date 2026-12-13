// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using Simulation.Core.World;

namespace Simulation.Console.Integration;

/// <summary>
/// Table <c>materialId PRISM → ResourceKind SYNE</c>, lue dans le pack de contenu
/// PRISM (<c>materials/*.json</c>).
/// </summary>
/// <remarks>
/// <para>
/// Pourquoi lire le contenu plutôt que deviner : PRISM publie ses blocs par
/// <b>identifiant de matériau</b> (un nombre) et SYNE ne peut pas en déduire la
/// nature. Le pack, lui, porte les tags de gameplay (<c>drinkable</c>,
/// <c>wood</c>, <c>ore</c>…) : c'est la seule table honnête.
/// </para>
/// <para>
/// L'identifiant est <b>l'index du nom après tri ordinal</b> : c'est la règle de
/// <c>StableIdRegistry</c> côté PRISM (contrat de contenu, pas un détail
/// d'implémentation — les identifiants doivent être stables entre versions de
/// pack). La table est donc reproductible à partir des seuls fichiers.
/// </para>
/// <para>
/// Quatre tags sont exploités : <c>drinkable</c> → <see cref="ResourceKind.Water"/>
/// (seule ressource à porter un désir moteur, boire), <c>wood</c> →
/// <see cref="ResourceKind.Wood"/>, <c>ore</c> et <c>stone</c> →
/// <see cref="ResourceKind.Mineral"/>. Le bois et le minéral ne nourrissent aucun
/// désir : ils donnent des <b>repères</b> — sans eux, un monde PRISM sans eau
/// atteignable laisse l'exploration sans cible et le write-back sans commande.
/// La pierre compte comme du minéral parce qu'une chaîne d'outils commence par
/// elle : sans ce repère, un agent ne peut pas aller la chercher.
/// </para>
/// </remarks>
public static class PrismContentMaterials
{
    /// <summary>Table vide : aucun gisement ne sera exposé (dégradation explicite).</summary>
    public static IReadOnlyDictionary<ushort, ResourceKind> Empty { get; } =
        new Dictionary<ushort, ResourceKind>();

    /// <summary>
    /// Charge la table des matériaux d'un pack. Un répertoire absent ou illisible
    /// renvoie une table vide plutôt que de lever : le couplage reste possible
    /// sans contenu (les agents n'ont simplement aucune cible de ressource).
    /// </summary>
    public static IReadOnlyDictionary<ushort, ResourceKind> Load(string? contentDirectory)
    {
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return Empty;
        }

        string materialsDirectory = Path.Combine(contentDirectory, "materials");
        if (!Directory.Exists(materialsDirectory))
        {
            return Empty;
        }

        var materialIds = new List<string>();
        var kindByMaterial = new Dictionary<string, ResourceKind?>(StringComparer.Ordinal);
        foreach (string file in Directory.EnumerateFiles(materialsDirectory, "*.json").OrderBy(path => path, StringComparer.Ordinal))
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(File.ReadAllText(file));
            }
            catch (Exception exception) when (exception is JsonException or IOException)
            {
                return Empty;
            }

            using (document)
            {
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement material in document.RootElement.EnumerateArray())
                {
                    if (material.ValueKind != JsonValueKind.Object ||
                        !material.TryGetProperty("id", out JsonElement idElement) ||
                        idElement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    string id = idElement.GetString()!;
                    materialIds.Add(id);
                    kindByMaterial[id] = KindFromTags(material);
                }
            }
        }

        if (materialIds.Count == 0 || materialIds.Count > ushort.MaxValue + 1)
        {
            return Empty;
        }

        // `StableIdRegistry` trie les clés par ordinal puis les indexe : c'est la
        // définition de l'identifiant, pas une convention locale à ce fichier.
        materialIds.Sort(StringComparer.Ordinal);
        var table = new Dictionary<ushort, ResourceKind>();
        for (int index = 0; index < materialIds.Count; index++)
        {
            if (kindByMaterial[materialIds[index]] is { } kind)
            {
                table[(ushort)index] = kind;
            }
        }

        return table;
    }

    /// <summary>
    /// Nature SYNE du <b>matériau qui produit un objet</b>, indexée par nom
    /// d'objet de contenu : c'est la seule table qui relie un objet à récolter
    /// (« stone ») à la famille de gisements qui le porte.
    /// </summary>
    /// <remarks>
    /// Un objet peut être produit par plusieurs blocs (la pierre vient du bloc
    /// <c>stone</c> ; le minerai de fer du bloc <c>iron_ore</c>, qui porte aussi le
    /// tag <c>stone</c>) : la première déclaration en ordre canonique gagne, comme
    /// pour <see cref="Load"/>. Sert à la prospection (SYNE-223) : quand une
    /// récolte échoue faute de source perçue, l'agent va vers un gisement de cette
    /// famille.
    /// </remarks>
    public static IReadOnlyDictionary<string, ResourceKind> LoadDropItemKinds(string? contentDirectory)
    {
        IReadOnlyList<MaterialFile> materials = ReadMaterials(contentDirectory);
        var table = new Dictionary<string, ResourceKind>(StringComparer.Ordinal);
        foreach (MaterialFile material in materials)
        {
            if (material.Kind is not { } kind)
            {
                continue;
            }

            foreach (string item in material.DropItems)
            {
                table.TryAdd(item, kind);
            }
        }

        return table;
    }

    /// <summary>
    /// Matériaux <b>labourables</b> du pack (REV-92) : ceux que le contenu déclare
    /// <c>"tillable": true</c> (le pack minimal : la terre). C'est la seule table
    /// qui dise qu'un bloc perçu peut devenir une parcelle ; sans elle, SYNE ne
    /// pourrait que deviner. Vide si le pack est absent ou illisible.
    /// </summary>
    public static IReadOnlySet<ushort> LoadTillable(string? contentDirectory)
    {
        var none = new HashSet<ushort>();
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return none;
        }

        string materialsDirectory = Path.Combine(contentDirectory, "materials");
        if (!Directory.Exists(materialsDirectory))
        {
            return none;
        }

        var ids = new List<string>();
        var tillable = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in Directory.EnumerateFiles(materialsDirectory, "*.json").OrderBy(path => path, StringComparer.Ordinal))
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(File.ReadAllText(file));
            }
            catch (Exception exception) when (exception is JsonException or IOException)
            {
                return none;
            }

            using (document)
            {
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement material in document.RootElement.EnumerateArray())
                {
                    if (material.ValueKind != JsonValueKind.Object ||
                        !material.TryGetProperty("id", out JsonElement idElement) ||
                        idElement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    string id = idElement.GetString()!;
                    ids.Add(id);
                    if (material.TryGetProperty("tillable", out JsonElement flag) &&
                        flag.ValueKind == JsonValueKind.True)
                    {
                        tillable.Add(id);
                    }
                }
            }
        }

        if (ids.Count == 0 || ids.Count > ushort.MaxValue + 1)
        {
            return none;
        }

        ids.Sort(StringComparer.Ordinal);
        var result = new HashSet<ushort>();
        for (int index = 0; index < ids.Count; index++)
        {
            if (tillable.Contains(ids[index]))
            {
                result.Add((ushort)index);
            }
        }

        return result;
    }

    /// <summary>
    /// Matériaux qui <b>rendent une graine</b> quand on les mine (REV-93) : ceux
    /// dont la liste de produits du pack contient l'objet de graine. C'est la loi
    /// du monde qui dit qu'un bloc donne une graine ; SYNE ne la suppose pas.
    /// </summary>
    /// <remarks>
    /// Le pack minimal : l'herbe rend <c>wheat_seed</c> à 1 000 ‰. Sans cette
    /// table, aucun agent ne peut croire qu'un bloc lui donnera une graine, et
    /// l'agriculture reste sans entrée (REV-92, mesuré : 0 décision).
    /// </remarks>
    public static IReadOnlySet<ushort> LoadSeedSources(string? contentDirectory, string seedItem)
    {
        var none = new HashSet<ushort>();
        if (string.IsNullOrWhiteSpace(seedItem))
        {
            return none;
        }

        IReadOnlyList<MaterialFile> materials = ReadMaterials(contentDirectory);
        if (materials.Count == 0)
        {
            return none;
        }

        var ids = materials.Select(material => material.Id).ToList();
        ids.Sort(StringComparer.Ordinal);
        var result = new HashSet<ushort>();
        for (int index = 0; index < ids.Count; index++)
        {
            MaterialFile material = materials.First(candidate =>
                string.Equals(candidate.Id, ids[index], StringComparison.Ordinal));
            if (material.DropItems.Any(item => string.Equals(item, seedItem, StringComparison.OrdinalIgnoreCase)))
            {
                result.Add((ushort)index);
            }
        }

        return result;
    }

    /// <summary>
    /// Bit du tag <c>drinkable</c> dans le masque de région de PRISM (REV-79), lu dans
    /// <c>tags.json</c>.
    /// </summary>
    /// <remarks>
    /// PRISM publie cette correspondance (<c>Prism.Core.Perception.RegionTagMask</c>) : le bit
    /// d'un tag est son identifiant de registre, c'est-à-dire l'index de son nom après tri
    /// ordinal (<c>StableIdRegistry</c>). SYNE applique la même règle sur le même fichier ; le
    /// pack minimal donne <c>drinkable</c> = 2, donc le masque <c>0b100</c>. Rend <c>0</c> si
    /// le tag n'existe pas : la recherche d'eau reste alors aveugle, sans supposition.
    /// </remarks>
    public static uint LoadDrinkableTagMask(string? contentDirectory)
    {
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return 0u;
        }

        string tagsPath = Path.Combine(contentDirectory, "tags.json");
        if (!File.Exists(tagsPath))
        {
            return 0u;
        }

        var names = new List<string>();
        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(tagsPath));
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return 0u;
            }

            foreach (JsonElement tag in document.RootElement.EnumerateArray())
            {
                if (tag.ValueKind == JsonValueKind.Object &&
                    tag.TryGetProperty("id", out JsonElement idElement) &&
                    idElement.ValueKind == JsonValueKind.String)
                {
                    names.Add(idElement.GetString()!);
                }
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            return 0u;
        }

        names.Sort(StringComparer.Ordinal);
        int index = names.IndexOf("drinkable");
        return index < 0 ? 0u : 1u << index;
    }

    /// <summary>
    /// Côté d'une région PRISM en cellules, lu dans <c>params.json</c>
    /// (<c>world.regionSize</c>, REV-79). Défaut 16 : c'est la valeur du pack minimal.
    /// </summary>
    public static int LoadWorldRegionSize(string? contentDirectory)
    {
        if (ReadWorldParameters(contentDirectory) is not { } parameters)
        {
            return 16;
        }

        return parameters.TryGetProperty("regionSize", out JsonElement regionSize) &&
               regionSize.ValueKind == JsonValueKind.Array &&
               regionSize.GetArrayLength() > 0 &&
               regionSize[0].TryGetInt32(out int size) && size > 0
            ? size
            : 16;
    }

    /// <summary>
    /// Capacité de portage annoncée par le pack (<c>agent.inventorySlots</c>, REV-79) :
    /// la quantité qu'une acquisition cherche à ramener pour remplir une réserve.
    /// </summary>
    public static int LoadCarrySlots(string? contentDirectory)
    {
        if (ReadParametersRoot(contentDirectory) is not { } parameters ||
            !parameters.TryGetProperty("agent", out JsonElement agent) ||
            agent.ValueKind != JsonValueKind.Object ||
            !agent.TryGetProperty("inventorySlots", out JsonElement slots) ||
            !slots.TryGetInt32(out int value) ||
            value <= 0)
        {
            return 1;
        }

        return value;
    }

    private static JsonElement? ReadParametersRoot(string? contentDirectory)
    {
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return null;
        }

        string paramsPath = Path.Combine(contentDirectory, "params.json");
        if (!File.Exists(paramsPath))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(paramsPath));
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.Clone()
                : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            return null;
        }
    }

    private static JsonElement? ReadWorldParameters(string? contentDirectory)
    {
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return null;
        }

        string paramsPath = Path.Combine(contentDirectory, "params.json");
        if (!File.Exists(paramsPath))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(paramsPath));
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("world", out JsonElement world) &&
                   world.ValueKind == JsonValueKind.Object
                ? world.Clone()
                : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// Produits de chaque matériau, indexés par son identifiant PRISM (REV-43).
    /// </summary>
    /// <remarks>
    /// La famille ne suffit pas : `Mineral` range la pierre et les minerais ensemble. Avec
    /// cette table, une demande de `stone` peut viser un bloc qui produit vraiment de la
    /// pierre, au lieu de la veine la plus proche.
    /// </remarks>
    public static IReadOnlyDictionary<ushort, IReadOnlySet<string>> LoadDropItems(string? contentDirectory)
    {
        IReadOnlyList<MaterialFile> materials = ReadMaterials(contentDirectory);
        if (materials.Count == 0)
        {
            return EmptyDropsByMaterial;
        }

        // Même règle d'identifiant que `Load` : index après tri ordinal des noms.
        var ids = materials.Select(material => material.Id).ToList();
        ids.Sort(StringComparer.Ordinal);
        var table = new Dictionary<ushort, IReadOnlySet<string>>();
        for (int index = 0; index < ids.Count; index++)
        {
            MaterialFile material = materials.First(candidate =>
                string.Equals(candidate.Id, ids[index], StringComparison.Ordinal));
            if (material.DropItems.Count == 0)
            {
                continue;
            }

            table[(ushort)index] = new HashSet<string>(material.DropItems, StringComparer.Ordinal);
        }

        return table;
    }

    /// <summary>Table de produits vide : aucune demande ne sera filtrée par objet.</summary>
    public static IReadOnlyDictionary<ushort, IReadOnlySet<string>> EmptyDropsByMaterial { get; } =
        new Dictionary<ushort, IReadOnlySet<string>>();

    private readonly record struct MaterialFile(string Id, ResourceKind? Kind, IReadOnlyList<string> DropItems);

    private static IReadOnlyList<MaterialFile> ReadMaterials(string? contentDirectory)
    {
        var materials = new List<MaterialFile>();
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return materials;
        }

        string materialsDirectory = Path.Combine(contentDirectory, "materials");
        if (!Directory.Exists(materialsDirectory))
        {
            return materials;
        }

        foreach (string file in Directory.EnumerateFiles(materialsDirectory, "*.json").OrderBy(path => path, StringComparer.Ordinal))
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(File.ReadAllText(file));
            }
            catch (Exception exception) when (exception is JsonException or IOException)
            {
                return [];
            }

            using (document)
            {
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement material in document.RootElement.EnumerateArray())
                {
                    if (material.ValueKind != JsonValueKind.Object ||
                        !material.TryGetProperty("id", out JsonElement idElement) ||
                        idElement.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    var drops = new List<string>();
                    if (material.TryGetProperty("drops", out JsonElement dropArray) &&
                        dropArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement drop in dropArray.EnumerateArray())
                        {
                            if (drop.ValueKind == JsonValueKind.Object &&
                                drop.TryGetProperty("item", out JsonElement item) &&
                                item.ValueKind == JsonValueKind.String)
                            {
                                drops.Add(item.GetString()!);
                            }
                        }
                    }

                    materials.Add(new MaterialFile(idElement.GetString()!, KindFromTags(material), drops));
                }
            }
        }

        return materials;
    }

    /// <summary>
    /// Nature SYNE d'un matériau, déduite de ses tags de gameplay.
    /// </summary>
    private static ResourceKind? KindFromTags(JsonElement material)
    {
        if (!material.TryGetProperty("tags", out JsonElement tags) || tags.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (JsonElement tag in tags.EnumerateArray())
        {
            if (tag.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            switch (tag.GetString())
            {
                case "drinkable":
                    return ResourceKind.Water;
                case "wood":
                    return ResourceKind.Wood;
                case "ore":
                // La pierre est un gisement minéral au même titre que le minerai :
                // sans elle, aucune cible d'exploration ne porte la pierre et une
                // chaîne d'outils ne peut pas trouver sa matière.
                case "stone":
                    return ResourceKind.Mineral;
                default:
                    break;
            }
        }

        return null;
    }
}
