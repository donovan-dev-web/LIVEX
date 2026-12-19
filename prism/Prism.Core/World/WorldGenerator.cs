using Prism.Core.Determinism;

namespace Prism.Core.World;

public sealed record WorldGenerationConfig(
    int Width,
    int Height,
    int VerticalSize,
    int RegionSize,
    int WorldGenVersion,
    SurfaceHeightConfig HeightConfig,
    WorldZoneConfig Zones,
    WorldSurfaceMaterialIds Materials,
    IReadOnlyList<OreVeinDefinition> OreVeins,
    ushort WaterMaterialId,
    IReadOnlyList<WorldTreeTemplate> TreeTemplates,
    ForestPlacementConfig Forest,
    WorldResourceMaterials? SpawnResources = null,
    SpawnSiteConfig? SpawnConfig = null,
    string ContentHash = "",
    IReadOnlyList<InitialGroundResourceDefinition>? InitialResources = null,
    StoneOutcropConfig? StoneOutcrops = null,
    PondConfig? Ponds = null,
    ComponentResourceGuaranteeConfig? ComponentResources = null);

public sealed record InitialGroundResourceDefinition(
    string Id,
    ushort ItemTypeId,
    int MaxStackSize,
    int Quantity,
    int Count,
    int X,
    int Y,
    int Width,
    int Height,
    int ShelfLifeTicks = 0);

public sealed record InitialGroundItemSpawn(AgentItemStack Stack, BlockCoordinate Position);

public sealed record WorldGenerationResult(
    WorldGrid Grid,
    WorldZone[] Zones,
    IReadOnlyList<StrataProfile> StrataProfiles,
    IReadOnlyList<PlacedTree> Trees,
    int OreBlocksPlaced,
    int WaterBlocksPlaced,
    int WorldGenVersion,
    ulong Seed,
    int Attempt,
    IReadOnlyList<BlockCoordinate> SpawnSites,
    string ContentHash,
    ulong WorldHash,
    IReadOnlyList<InitialGroundItemSpawn> InitialGroundItems,
    int StoneBlocksPlaced = 0,
    int PondBlocksPlaced = 0);

public sealed class WorldGenerationException(
    string code,
    int attempts,
    string message) : Exception(message)
{
    public string Code { get; } = code;
    public int Attempts { get; } = attempts;
}

public static class WorldGenerator
{
    private const int MaximumAttempts = 8;

    public static WorldGenerationResult Generate(ulong seed, WorldGenerationConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.WorldGenVersion);
        ArgumentNullException.ThrowIfNull(config.OreVeins);
        ArgumentNullException.ThrowIfNull(config.TreeTemplates);
        if ((config.SpawnResources is null) != (config.SpawnConfig is null))
        {
            throw new ArgumentException("Spawn resources and spawn selection configuration must be provided together.",
                nameof(config));
        }

        var attempts = config.SpawnConfig is null ? 1 : MaximumAttempts;
        string? lastSpawnError = null;
        var lastErrorCode = "world.spawn.unsatisfied";
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var attemptSeed = attempt == 0
                ? seed
                : DeterministicRandom.Mix64(seed ^ DeterministicRandom.Mix64((ulong)attempt));
            var surface = WorldSurfaceGenerator.Generate(
                config.Width,
                config.Height,
                config.RegionSize,
                config.VerticalSize,
                attemptSeed,
                config.HeightConfig,
                config.Zones,
                config.Materials);
            var oreBlocksPlaced = OreDepositGenerator.Generate(surface.Grid, attemptSeed, config.OreVeins);
            var waterBlocksPlaced = WaterBodyGenerator.FillBelowSeaLevel(
                surface.Grid, config.WaterMaterialId, config.Zones.SeaLevelZ);

            // REV-79 : les mares intérieures sont posées avant les arbres et les sites
            // d'apparition, pour que les uns et les autres les évitent (zone Shore).
            var pondBlocksPlaced = config.Ponds is null
                ? 0
                : PondGenerator.Place(surface.Grid, surface.Zones, config.WaterMaterialId, config.Ponds);
            IReadOnlyList<PlacedTree> trees = config.TreeTemplates.Count == 0
                ? Array.Empty<PlacedTree>()
                : TreePlacementGenerator.Place(
                    surface.Grid, surface.Zones, attemptSeed, config.TreeTemplates, config.Forest);
            IReadOnlyList<BlockCoordinate> spawnSites = [];
            if (config.SpawnResources is not null && config.SpawnConfig is not null)
            {
                var selection = SpawnSiteSelector.Select(
                    surface.Grid, surface.Zones, config.SpawnResources, attemptSeed, config.SpawnConfig);
                if (!selection.Succeeded)
                {
                    lastSpawnError = selection.Error;
                    lastErrorCode = selection.ErrorCode ?? lastErrorCode;
                    continue;
                }

                spawnSites = selection.Sites;
            }

            // REV-43 : la pierre du sous-sol n'est pas une surcharge, donc jamais un
            // gisement. Une croix de pierre posée en surcharge près de chaque zone
            // d'apparition rend la récolte de pierre possible.
            var stoneBlocksPlaced = config.StoneOutcrops is not null &&
                                    config.SpawnResources is not null &&
                                    spawnSites.Count > 0
                ? StoneOutcropGenerator.Place(
                    surface.Grid,
                    spawnSites,
                    config.SpawnResources.Stone,
                    config.SpawnResources,
                    config.StoneOutcrops)
                : 0;

            // REV-80 : les piles de départ sont posées après la sélection des sites
            // d'apparition, et recentrées sur eux. Elles sont filtrées sur les
            // composantes peuplées quand les règles de marche sont connues.
            MovementRules? initialMovementRules = config.SpawnResources is null
                ? null
                : new MovementRules(config.SpawnResources.SolidMaterials, [config.WaterMaterialId]);
            var initialGroundItems = InitialGroundResourceGenerator.Generate(
                surface.Grid,
                seed,
                config.InitialResources ?? [],
                spawnSites,
                initialMovementRules).ToList();

            // REV-142 (loi du 13 décembre) : chaque composante de marche praticable reçoit
            // au moins un accès à l'eau et une nourriture atteignables. La couronne de
            // bordure et les petites composantes échappaient aux mares et aux sites
            // d'apparition.
            if (config.ComponentResources is not null && config.SpawnResources is not null)
            {
                var guarantee = ComponentResourceGuarantee.Apply(
                    surface.Grid,
                    surface.Zones,
                    config.SpawnResources,
                    config.ComponentResources,
                    spawnSites,
                    initialGroundItems);
                pondBlocksPlaced += guarantee.PondBlocksPlaced;
            }
            var metadataHash = WorldGridHasher.ComputeWorldHash(
                surface.Grid,
                config.WorldGenVersion,
                seed,
                attempt,
                surface.Zones,
                spawnSites,
                config.ContentHash);
            return new WorldGenerationResult(
                surface.Grid,
                surface.Zones,
                surface.Profiles,
                trees,
                oreBlocksPlaced,
                waterBlocksPlaced,
                config.WorldGenVersion,
                seed,
                attempt,
                spawnSites,
                config.ContentHash,
                metadataHash,
                initialGroundItems.ToArray(),
                stoneBlocksPlaced,
                pondBlocksPlaced);
        }

        throw new WorldGenerationException(
            lastErrorCode,
            attempts,
            $"No generated world met spawn-site requirements after {attempts} attempts. {lastSpawnError}");
    }
}
