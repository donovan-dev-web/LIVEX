// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Prism.Core.World;

/// <summary>
/// Mares intérieures (REV-79) : de l'eau douce hors de la mer, pour que l'eau soit
/// à portée de marche là où les agents vivent.
/// </summary>
/// <param name="SpacingRegions">
/// Pas de la grille de mares, en régions : une mare par <c>SpacingRegions × SpacingRegions</c>
/// régions, centrée sur la région. Un pas de 2 (32 cellules) place une mare à moins de
/// 23 cellules de tout point du monde.
/// </param>
/// <param name="Radius">Rayon du disque de mares, en cellules.</param>
/// <remarks>
/// Le nombre de mares se déduit du monde et du pas : aucune graine, aucun tirage.
/// </remarks>
public sealed record PondConfig(int SpacingRegions = 2, int Radius = 2)
{
    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(SpacingRegions);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Radius);
    }
}

/// <summary>
/// Générateur de mares (REV-79) : creuse un disque d'eau douce dans les zones
/// habitables, régulièrement espacé.
/// </summary>
/// <remarks>
/// <para>
/// Pourquoi une loi de génération et non un réglage de comportement : la soif monte de
/// 0,7 point par tick et un <c>Drink</c> rend 30 points (loi du monde), donc un agent
/// doit boire toutes les 43 ticks environ. À une cellule par tick, cela borne le
/// trajet utile à une vingtaine de cellules : une carte où l'eau n'existe qu'au bord
/// (17 à 120 cellules du départ) rend la survie impossible, quel que soit l'algorithme
/// de décision. C'est le monde qui doit mettre l'eau à portée.
/// </para>
/// <para>
/// Règles, toutes déterministes :
/// <list type="bullet">
/// <item>une mare par centre de région dont les deux indices sont multiples du pas ;</item>
/// <item>seulement sur un disque entièrement <see cref="WorldZone.Plains"/> ou
/// <see cref="WorldZone.Forest"/> et sec — on ne perce pas une falaise, une plage ni
/// une mare existante ;</item>
/// <item>le bassin est creusé de deux blocs et rempli d'eau en <b>surcharge</b> jusqu'au
/// niveau du sol : la berge est la case voisine, à un niveau, exactement ce que
/// <c>ConsumptionSystem.DrinkFromSource</c> accepte (<c>IsAdjacent</c>, cube 3×3×3) ;
/// l'eau est une surcharge comme celle de la mer, donc visible dans l'instantané de
/// monde et dans le masque de région — une colonne de surface en eau, essayée d'abord,
/// ne produisait aucun gisement visible (mesuré : 201 buvables, ceux de la mer) ;</item>
/// <item>chaque cellule de mare prend la zone <see cref="WorldZone.Shore"/> : les sites
/// d'apparition (qui exigent <see cref="WorldZone.Plains"/>) et les arbres l'évitent.</item>
/// </list>
/// </para>
/// </remarks>
public static class PondGenerator
{
    /// <summary>Creuse les mares et rend le nombre de cellules d'eau posées.</summary>
    public static int Place(
        WorldGrid world,
        WorldZone[] zones,
        ushort waterMaterialId,
        PondConfig? config = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(zones);
        if (zones.Length != checked(world.Width * world.Height))
        {
            throw new ArgumentException("Zone map length must match world dimensions.", nameof(zones));
        }

        config ??= new PondConfig();
        config.Validate();

        var step = config.SpacingRegions * world.RegionSize;
        var radiusSquared = config.Radius * config.Radius;
        var placed = 0;
        for (var centerY = step / 2; centerY < world.Height; centerY += step)
        {
            for (var centerX = step / 2; centerX < world.Width; centerX += step)
            {
                if (!IsDryHabitableDisc(world, zones, centerX, centerY, config.Radius, radiusSquared))
                {
                    continue;
                }

                for (var dy = -config.Radius; dy <= config.Radius; dy++)
                {
                    for (var dx = -config.Radius; dx <= config.Radius; dx++)
                    {
                        if (dx * dx + dy * dy > radiusSquared)
                        {
                            continue;
                        }

                        var x = centerX + dx;
                        var y = centerY + dy;
                        var surface = world.GetSurfaceColumn(x, y);
                        // Creux de deux blocs : le fond reste de la terre, l'eau remplit
                        // jusqu'au niveau du sol (deux surcharges).
                        world.SetSurfaceColumn(
                            x,
                            y,
                            new SurfaceColumn((byte)(surface.SurfaceZ - 2), surface.MaterialId, 0, surface.StrataProfileId));
                        world.SetBlockOverride(
                            new BlockCoordinate(x, y, surface.SurfaceZ - 1),
                            new BlockOverride(waterMaterialId, 0, IsAir: false));
                        world.SetBlockOverride(
                            new BlockCoordinate(x, y, surface.SurfaceZ),
                            new BlockOverride(waterMaterialId, 0, IsAir: false));
                        zones[x + world.Width * y] = WorldZone.Shore;
                        placed += 2;
                    }
                }
            }
        }

        return placed;
    }

    private static bool IsDryHabitableDisc(
        WorldGrid world,
        WorldZone[] zones,
        int centerX,
        int centerY,
        int radius,
        int radiusSquared)
    {
        for (var dy = -radius; dy <= radius; dy++)
        {
            for (var dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy > radiusSquared)
                {
                    continue;
                }

                var x = centerX + dx;
                var y = centerY + dy;
                if (!world.TryGetSurfaceColumn(x, y, out var surface) ||
                    surface.SurfaceZ < 3 ||
                    surface.SurfaceZ + 2 >= world.VerticalSize ||
                    zones[x + world.Width * y] is not (WorldZone.Plains or WorldZone.Forest) ||
                    world.TryGetBlockOverride(new BlockCoordinate(x, y, surface.SurfaceZ), out _))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
