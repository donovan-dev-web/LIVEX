// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Prism.Core.World;

namespace Prism.Core.Tests;

/// <summary>
/// Mares intérieures (REV-79) : le monde pose de l'eau douce là où les agents vivent, de
/// façon déterministe, sans percer les falaises ni les plages.
/// </summary>
public sealed class PondGeneratorTests
{
    private const ushort Grass = 1;
    private const ushort Stone = 2;
    private const ushort Water = 9;

    [Fact]
    public void Place_CarvesOneDiscPerSpacingGridCellAndMarksItShore()
    {
        var (world, zones) = FlatWorld(width: 64, height: 64, surfaceZ: 20);

        var placed = PondGenerator.Place(world, zones, Water, new PondConfig(SpacingRegions: 2, Radius: 1));

        // Pas de 2 régions de 16 cellules = 32 : centres à 16 et 48 sur chaque axe, disque de
        // rayon 1 = 5 cellules, deux blocs d'eau par cellule, donc 4 mares et 40 blocs d'eau.
        Assert.Equal(40, placed);
        foreach ((int centerX, int centerY) in new[] { (16, 16), (48, 16), (16, 48), (48, 48) })
        {
            // Le fond descend de deux blocs et l'eau occupe les deux surcharges au-dessus,
            // jusqu'au niveau du sol d'origine (20).
            Assert.Equal(18, world.GetSurfaceColumn(centerX, centerY).SurfaceZ);
            Assert.True(world.TryGetBlockOverride(new BlockCoordinate(centerX, centerY, 19), out var lower));
            Assert.True(world.TryGetBlockOverride(new BlockCoordinate(centerX, centerY, 20), out var upper));
            Assert.Equal(Water, lower.MaterialId);
            Assert.Equal(Water, upper.MaterialId);
            Assert.Equal(WorldZone.Shore, zones[centerX + 64 * centerY]);
        }

        Assert.Equal(Grass, world.GetSurfaceColumn(0, 0).MaterialId);
        Assert.Equal(WorldZone.Plains, zones[0]);
    }

    [Fact]
    public void Place_LeavesARockyOrShoreDiscAlone()
    {
        var (world, zones) = FlatWorld(width: 64, height: 64, surfaceZ: 20);
        // La région du centre (16,16) est rocheuse : elle ne doit pas être percée ; l'autre reste.
        zones[16 + 64 * 16] = WorldZone.Rocky;
        world.SetSurfaceColumn(16, 16, new SurfaceColumn(20, Stone, 0, 0));

        var placed = PondGenerator.Place(world, zones, Water, new PondConfig(SpacingRegions: 2, Radius: 1));

        Assert.Equal(30, placed);
        Assert.Equal(Stone, world.GetSurfaceColumn(16, 16).MaterialId);
        Assert.Equal(WorldZone.Rocky, zones[16 + 64 * 16]);
    }

    [Fact]
    public void Place_IsDeterministic()
    {
        var (firstWorld, firstZones) = FlatWorld(width: 64, height: 64, surfaceZ: 20);
        var (secondWorld, secondZones) = FlatWorld(width: 64, height: 64, surfaceZ: 20);

        var first = PondGenerator.Place(firstWorld, firstZones, Water, new PondConfig());
        var second = PondGenerator.Place(secondWorld, secondZones, Water, new PondConfig());

        Assert.Equal(first, second);
        for (var y = 0; y < 64; y++)
        {
            for (var x = 0; x < 64; x++)
            {
                Assert.Equal(
                    firstWorld.GetSurfaceColumn(x, y).MaterialId,
                    secondWorld.GetSurfaceColumn(x, y).MaterialId);
            }
        }
    }

    [Fact]
    public void Place_RejectsAnInvalidSpacing()
    {
        var (world, zones) = FlatWorld(width: 32, height: 32, surfaceZ: 20);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => PondGenerator.Place(world, zones, Water, new PondConfig(SpacingRegions: 0)));
    }

    private static (WorldGrid World, WorldZone[] Zones) FlatWorld(int width, int height, int surfaceZ)
    {
        var world = new WorldGrid(width, height, 16, 48);
        var zones = new WorldZone[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                world.SetSurfaceColumn(x, y, new SurfaceColumn((byte)surfaceZ, Grass, 0, 0));
            }
        }

        return (world, zones);
    }
}
