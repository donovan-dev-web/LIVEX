using System.Text.Json;
using Prism.Core.World;

namespace Prism.Content;

public static class WorldGenerationConfigCompiler
{
    private const int MinimumHorizontalSize = 16;
    private const int MaximumHorizontalSize = 512;
    private const int MinimumVerticalSize = 48;
    private const int MaximumVerticalSize = 256;

    public static WorldGenerationConfig Compile(CompiledContentPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        var (width, height, verticalSize, regionSize) = ReadWorldSize(pack.Parameters);
        var materials = new WorldSurfaceMaterialIds(
            GetMaterialId(pack, "grass"),
            GetMaterialId(pack, "sand"),
            GetMaterialId(pack, "stone"),
            GetMaterialId(pack, "dirt"),
            GetMaterialId(pack, "bedrock"));
        var waterMaterialId = GetMaterialId(pack, "water");
        var treeTemplates = pack.Templates
            .Where(static template => template.IsTree)
            .Select(template => new WorldTreeTemplate(
                template.Id,
                template.Blocks.Select(block => new WorldTreeBlock(
                    block.At[0],
                    block.At[1],
                    block.At[2],
                    GetMaterialId(pack, block.Block))).ToArray()))
            .ToArray();
        var oreVeins = pack.Materials
            .Where(static material => material.Tags.Contains("ore", StringComparer.Ordinal))
            .OrderBy(static material => material.Id, StringComparer.Ordinal)
            .Select(material => new OreVeinDefinition(
                material.Id,
                GetMaterialId(pack, material.Id),
                MinimumDepthBelowSurface: 2,
                MaximumDepthBelowSurface: Math.Max(2, Math.Min(verticalSize / 2, 24)),
                LatticeScale: 18,
                Threshold: 10_000))
            .ToArray();

        var seaLevel = verticalSize * 26 / 64;
        var spawnResources = TryCreateSpawnResources(pack, waterMaterialId);
        var spawnConfig = spawnResources is null ? null : new SpawnSiteConfig();
        var initialResources = ReadInitialResources(pack, width, height);
        var componentResources = ReadComponentResources(pack, initialResources);
        var stoneOutcrops = ReadStoneOutcrops(pack.Parameters);
        var ponds = ReadPonds(pack.Parameters);
        return new WorldGenerationConfig(
            width,
            height,
            verticalSize,
            regionSize,
            WorldGenVersion: 2,
            HeightConfig: new SurfaceHeightConfig(
                BaseHeight: verticalSize * 30 / 64,
                Amplitude: verticalSize * 12 / 64,
                BorderWidth: Math.Min(6, Math.Min(width, height) / 4)),
            Zones: new WorldZoneConfig(
                SeaLevelZ: seaLevel,
                RockyMinHeight: verticalSize * 42 / 64),
            Materials: materials,
            OreVeins: oreVeins,
            WaterMaterialId: waterMaterialId,
            TreeTemplates: treeTemplates,
            Forest: new ForestPlacementConfig(),
            SpawnResources: spawnResources,
            SpawnConfig: spawnConfig,
            ContentHash: pack.ContentHash,
            InitialResources: initialResources,
            StoneOutcrops: stoneOutcrops,
            Ponds: ponds,
            ComponentResources: componentResources);
    }

    /// <summary>
    /// Nourriture de la loi du 13 décembre (REV-142) : premier champ `initialResources` dont
    /// l'objet est comestible (tag `edible`), par identifiant croissant ; à défaut, le premier
    /// objet comestible du pack, pose de 4 unités au plus. Déterministe, sans nouveau paramètre.
    /// </summary>
    private static ComponentResourceGuaranteeConfig? ReadComponentResources(
        CompiledContentPack pack,
        IReadOnlyList<InitialGroundResourceDefinition> initialResources)
    {
        var edibleIds = pack.Items
            .Where(static item => item.Tags.Contains("edible", StringComparer.Ordinal))
            .Select(static item => item.Id)
            .ToHashSet(StringComparer.Ordinal);
        if (edibleIds.Count == 0)
        {
            return null;
        }

        foreach (var resource in initialResources.OrderBy(static resource => resource.Id, StringComparer.Ordinal))
        {
            if (pack.Registries.Items.TryGetKey(resource.ItemTypeId, out var itemKey) &&
                itemKey is not null &&
                edibleIds.Contains(itemKey))
            {
                return new ComponentResourceGuaranteeConfig(
                    resource.ItemTypeId,
                    resource.MaxStackSize,
                    resource.Quantity,
                    resource.ShelfLifeTicks);
            }
        }

        var fallback = pack.Items.FirstOrDefault(item => edibleIds.Contains(item.Id));
        if (fallback is null ||
            !pack.Registries.Items.TryGetId(fallback.Id, out var fallbackId))
        {
            return null;
        }

        return new ComponentResourceGuaranteeConfig(
            fallbackId,
            fallback.MaxStack,
            Math.Min(fallback.MaxStack, 4),
            fallback.ShelfLifeTicks);
    }

    /// <summary>
    /// Lit <c>world.stoneOutcrops</c> : l'affleurement de pierre posé près de chaque zone
    /// d'apparition (REV-43). La section absente désactive l'affleurement, ce qui garde les
    /// mondes des packs qui ne la déclarent pas tels quels.
    /// </summary>
    private static StoneOutcropConfig? ReadStoneOutcrops(JsonElement? parameters)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } root ||
            !root.TryGetProperty("world", out var world) ||
            world.ValueKind != JsonValueKind.Object ||
            !world.TryGetProperty("stoneOutcrops", out var section))
        {
            return null;
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("World parameter 'stoneOutcrops' must be an object.");
        }

        var radius = StoneOutcropGenerator.DefaultSearchRadius;
        var minimumDistance = StoneOutcropGenerator.DefaultMinimumDistance;
        foreach (var property in section.EnumerateObject())
        {
            switch (property.Name)
            {
                case "radius" when property.Value.TryGetInt32(out var value):
                    radius = value;
                    break;
                case "minimumDistance" when property.Value.TryGetInt32(out var value):
                    minimumDistance = value;
                    break;
                default:
                    throw new InvalidDataException(
                        $"Stone outcrop parameter '{property.Name}' is unknown or not an integer.");
            }
        }

        var config = new StoneOutcropConfig(radius, minimumDistance);
        config.Validate();
        return config;
    }

    /// <summary>
    /// Lit <c>world.ponds</c> : les mares intérieures (REV-79). La section absente laisse
    /// le monde sans mares, donc les packs existants inchangés.
    /// </summary>
    private static PondConfig? ReadPonds(JsonElement? parameters)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } root ||
            !root.TryGetProperty("world", out var world) ||
            world.ValueKind != JsonValueKind.Object ||
            !world.TryGetProperty("ponds", out var section))
        {
            return null;
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("World parameter 'ponds' must be an object.");
        }

        var config = new PondConfig();
        foreach (var property in section.EnumerateObject())
        {
            config = property.Name switch
            {
                "spacingRegions" when property.Value.TryGetInt32(out var spacing) =>
                    config with { SpacingRegions = spacing },
                "radius" when property.Value.TryGetInt32(out var radius) =>
                    config with { Radius = radius },
                _ => throw new InvalidDataException(
                    $"Pond parameter '{property.Name}' is unknown or not an integer."),
            };
        }

        config.Validate();
        return config;
    }

    private static IReadOnlyList<InitialGroundResourceDefinition> ReadInitialResources(
        CompiledContentPack pack,
        int worldWidth,
        int worldHeight)
    {
        if (pack.Parameters is not { ValueKind: JsonValueKind.Object } parameters ||
            !parameters.TryGetProperty("initialResources", out var resources))
        {
            return [];
        }

        if (resources.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("World parameter 'initialResources' must be an array.");
        }

        var result = new List<InitialGroundResourceDefinition>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var resource in resources.EnumerateArray())
        {
            if (resource.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Each initial resource must be a JSON object.");
            }

            var propertyNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in resource.EnumerateObject())
            {
                if (!propertyNames.Add(property.Name))
                {
                    throw new InvalidDataException(
                        $"Initial resource contains duplicate property '{property.Name}'.");
                }

                if (property.Name is not ("id" or "item" or "quantity" or "count" or "area"))
                {
                    throw new InvalidDataException(
                        $"Initial resource contains unknown property '{property.Name}'.");
                }
            }

            if (!TryGetRequiredString(resource, "id", out var id) ||
                !TryGetRequiredString(resource, "item", out var itemId) ||
                !TryGetRequiredInt32(resource, "quantity", out var quantity) ||
                !TryGetRequiredInt32(resource, "count", out var count))
            {
                throw new InvalidDataException(
                    "Each initial resource must be an object with id, item, quantity, and count.");
            }

            var area = ReadIntegerArray(resource, "area", [0, 0, 0, 0], 4);
            if (!ids.Add(id))
            {
                throw new InvalidDataException($"Initial resource id '{id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(itemId) ||
                !pack.Registries.Items.TryGetId(itemId, out var itemTypeId))
            {
                throw new InvalidDataException($"Initial resource '{id}' references unknown item '{itemId}'.");
            }

            var item = pack.Items.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, itemId, StringComparison.Ordinal));
            if (item is null)
            {
                throw new InvalidDataException($"Initial resource '{id}' references unknown item '{itemId}'.");
            }

            if (area[0] < 0 ||
                area[1] < 0 ||
                area[2] <= 0 ||
                area[3] <= 0 ||
                area[0] > worldWidth - area[2] ||
                area[1] > worldHeight - area[3] ||
                count <= 0 ||
                (long)count > (long)area[2] * area[3] ||
                quantity <= 0 ||
                quantity > item.MaxStack ||
                item.ShelfLifeTicks < 0 ||
                item.ShelfLifeTicks > int.MaxValue / 1000)
            {
                throw new InvalidDataException($"Initial resource '{id}' has invalid quantity or area.");
            }

            result.Add(new InitialGroundResourceDefinition(
                id,
                itemTypeId,
                item.MaxStack,
                quantity,
                count,
                area[0],
                area[1],
                area[2],
                area[3],
                item.ShelfLifeTicks));
        }

        return result;
    }

    private static bool TryGetRequiredString(JsonElement parent, string propertyName, out string value)
    {
        value = string.Empty;
        if (!parent.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryGetRequiredInt32(JsonElement parent, string propertyName, out int value)
    {
        value = 0;
        return parent.TryGetProperty(propertyName, out var property) &&
               property.TryGetInt32(out value);
    }

    private static (int Width, int Height, int VerticalSize, int RegionSize) ReadWorldSize(
        JsonElement? parameters)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } root ||
            !root.TryGetProperty("world", out var world) ||
            world.ValueKind != JsonValueKind.Object)
        {
            return (96, 96, 64, 16);
        }

        var size = ReadIntegerArray(world, "size", [96, 96, 64], 3);
        var regionSizes = ReadIntegerArray(world, "regionSize", [16, 16], 2);
        if (size[0] is < MinimumHorizontalSize or > MaximumHorizontalSize ||
            size[1] is < MinimumHorizontalSize or > MaximumHorizontalSize ||
            size[2] is < MinimumVerticalSize or > MaximumVerticalSize ||
            regionSizes[0] <= 0 ||
            regionSizes[0] > MaximumHorizontalSize ||
            regionSizes[1] != regionSizes[0])
        {
            throw new InvalidDataException("World dimensions or square regionSize are outside supported bounds.");
        }

        return (size[0], size[1], size[2], regionSizes[0]);
    }

    private static int[] ReadIntegerArray(JsonElement parent, string propertyName, int[] fallback, int length)
    {
        if (!parent.TryGetProperty(propertyName, out var value))
        {
            return fallback;
        }

        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != length)
        {
            throw new InvalidDataException($"World parameter '{propertyName}' must contain {length} integers.");
        }

        var result = new int[length];
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (!item.TryGetInt32(out result[index++]))
            {
                throw new InvalidDataException($"World parameter '{propertyName}' must contain only integers.");
            }
        }

        return result;
    }

    private static WorldResourceMaterials? TryCreateSpawnResources(
        CompiledContentPack pack,
        ushort waterMaterialId)
    {
        if (!pack.Registries.Materials.TryGetId("stone", out var stone) ||
            !pack.Registries.Materials.TryGetId("coal_ore", out var coal) ||
            !pack.Registries.Materials.TryGetId("iron_ore", out var iron) ||
            !pack.Registries.Materials.TryGetId("grass", out _))
        {
            return null;
        }

        var wood = pack.Materials
            .Where(static material => material.Tags.Contains("wood", StringComparer.Ordinal))
            .Select(material => GetMaterialId(pack, material.Id))
            .ToHashSet();
        var solidMaterials = pack.Materials
            .Where(static material => material.Solid)
            .Select(material => GetMaterialId(pack, material.Id))
            .ToHashSet();
        if (wood.Count == 0)
        {
            return null;
        }

        return new WorldResourceMaterials(
            waterMaterialId,
            wood,
            stone,
            coal,
            iron,
            GetMaterialId(pack, "grass"),
            solidMaterials);
    }

    private static ushort GetMaterialId(CompiledContentPack pack, string key) =>
        pack.Registries.Materials.TryGetId(key, out var materialId)
            ? materialId
            : throw new InvalidDataException($"World generation requires material '{key}'.");
}
