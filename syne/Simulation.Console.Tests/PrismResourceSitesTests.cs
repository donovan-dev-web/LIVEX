// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using Prism.Contracts;
using Simulation.Console.Integration;
using Simulation.Core.Cognition;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class PrismResourceSitesTests
{
    private const ushort WaterMaterialId = 14;
    private const ushort LogMaterialId = 8;
    private const ushort StoneMaterialId = 3;

    private static PrismWorldGrid Grid(
        int width,
        int height,
        int surfaceZ,
        params (int X, int Y, int Z, ushort Material)[] overrides)
    {
        var columns = new object[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                columns[x + (width * y)] = new { surfaceZ, materialId = 1, state = 0, strataProfileId = 1 };
            }
        }

        JsonElement snapshot = JsonSerializer.SerializeToElement(
            new
            {
                width,
                height,
                verticalSize = 64,
                surfaceColumns = columns,
                overrides = overrides
                    .Select(cell => new
                    {
                        key = new { x = cell.X, y = cell.Y, z = cell.Z },
                        value = new { materialId = cell.Material, state = 0, isAir = false },
                    })
                    .ToArray(),
            },
            ProtocolJson.Options);

        Assert.True(PrismWorldGrid.TryParse(snapshot, out PrismWorldGrid? grid, out string? error), error);
        return grid!;
    }

    private static IReadOnlyDictionary<ushort, ResourceKind> Materials() => new Dictionary<ushort, ResourceKind>
    {
        [WaterMaterialId] = ResourceKind.Water,
        [LogMaterialId] = ResourceKind.Wood,
    };

    [Fact]
    public void AnOccupiedDepositLosesToAFartherOneOnlyWhenTheBeliefIsFresh()
    {
        // Deux veines de pierre : une proche (2,0), une loin (7,0). Le coût de contention
        // est un terme de score (REV-61) : à croyance périmée (poids 0) il ne pèse rien et
        // la plus proche gagne comme avant ; à croyance fraîche il peut la faire perdre.
        PrismWorldGrid grid = Grid(
            9, 9, surfaceZ: 10, (2, 0, 11, StoneMaterialId), (7, 0, 11, StoneMaterialId));
        var materials = new Dictionary<ushort, ResourceKind> { [StoneMaterialId] = ResourceKind.Mineral };
        PrismResourceSites sites = PrismResourceSites.Build(grid, materials);
        var near = new PrismBlockPosition(2, 0, 11);
        var far = new PrismBlockPosition(7, 0, 11);

        Assert.True(sites.TryNearestForItem("stone", ResourceKind.Mineral, 0, 0, out var baseline));

        Assert.True(sites.TryNearestForItem(
            "stone",
            ResourceKind.Mineral,
            0,
            0,
            out var stale,
            contentionPenalty: site => site.Block == near
                ? ContentionCost.Score(0, ContentionCost.WeightPermille(ContentionCost.DefaultStaleAfterTicks))
                : 0));
        Assert.Equal(baseline, stale);

        Assert.True(sites.TryNearestForItem(
            "stone",
            ResourceKind.Mineral,
            0,
            0,
            out var avoided,
            contentionPenalty: site => site.Block == near
                ? ContentionCost.Score(0, ContentionCost.WeightPermille(0))
                : 0));
        Assert.NotEqual(baseline, avoided);

        Assert.True(sites.TryNearestForItem(
            "stone",
            ResourceKind.Mineral,
            0,
            0,
            out var unchanged,
            contentionPenalty: site => site.Block == far
                ? ContentionCost.Score(0, ContentionCost.WeightPermille(0))
                : 0));
        Assert.Equal(baseline, unchanged);
    }

    [Fact]
    public void Build_PutsTheNodeOnTheContactCellOfTheSourceBlock()
    {
        // L'eau est posée en surcharge au-dessus de la surface : l'agent ne peut pas
        // s'y tenir. Depuis REV-91 le point publié est la case de contact (le voisin
        // praticable, nord en premier) — la seule case dont le monde garantit qu'elle
        // est dans le cube 3×3×3 de la consommation.
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 10, (3, 3, 11, WaterMaterialId));

        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());

        ResourceNode node = Assert.Single(sites.Nodes);
        Assert.Equal("resource-water-1", node.Id);
        Assert.Equal(ResourceKind.Water, node.Kind);
        Assert.Equal(new Position(3.5, 2.5), node.Position);
        Assert.Equal(1.0, node.Amount);
        Assert.Equal(1, sites.DrinkableCount);
        Assert.True(sites.TrySource(node.Id, out PrismBlockPosition source));
        Assert.Equal(new PrismBlockPosition(3, 3, 11), source);
    }

    [Fact]
    public void Build_KeepsWoodAsALandmarkWithoutADrinkTarget()
    {
        // Le bois n'est pas buvable : il donne un repère de déplacement, jamais une
        // cible de consommation.
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 10, (4, 4, 11, LogMaterialId));

        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());

        ResourceNode node = Assert.Single(sites.Nodes);
        Assert.Equal("resource-wood-1", node.Id);
        Assert.Equal(ResourceKind.Wood, node.Kind);
        Assert.Equal(0, sites.DrinkableCount);
        Assert.False(sites.TrySource(node.Id, out _));
    }

        [Fact]
    public void TryDescribe_RecognisesThePerceivedBlockAndPublishesItsContactCell()
    {
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 10, (3, 3, 11, WaterMaterialId));
        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());


        Assert.True(sites.TryDescribe(3, 3, 11, out string label, out Position approach));
        Assert.Equal("resource-water-1", label);
        // REV-91 : le point publié est la case de contact, celle où le monde attend
        // l'agent pour boire.
        Assert.Equal(new Position(3.5, 2.5), approach);

        // La case d'approche n'est pas une source : elle ne porte pas d'eau.
        Assert.False(sites.TryDescribe(3, 2, 11, out _, out _));
    }

    [Fact]
    public void Build_SkipsWaterWithoutAnyStandableNeighbour()
    {
        // Colonne isolée : les quatre voisins sont bloqués par de la pierre.
        PrismWorldGrid grid = Grid(
            3,
            3,
            surfaceZ: 10,
            (1, 1, 11, WaterMaterialId),
            (0, 1, 11, StoneMaterialId),
            (2, 1, 11, StoneMaterialId),
            (1, 0, 11, StoneMaterialId),
            (1, 2, 11, StoneMaterialId));

        Assert.Equal(0, PrismResourceSites.Build(grid, Materials()).Count);
    }

    [Fact]
    public void Build_SkipsBuriedWaterWhoseOnlyNeighboursAreHigher()
    {
        // Nappe enterrée : le voisin praticable est à 29 niveaux au-dessus du bloc,
        // bien au-delà du cube d'adjacence de PRISM, donc `Consommer` serait refusé
        // `not_adjacent`. Un bloc inatteignable n'est pas un gisement.
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 40, (3, 3, 11, WaterMaterialId));

        Assert.Equal(0, PrismResourceSites.Build(grid, Materials()).Count);
    }

    [Fact]
    public void Build_AcceptsARiverBankOneLevelAboveTheWater()
    {
        // Rive naturelle du pack minimal (REV-76) : le bloc d'eau affleure au niveau
        // de la surface (z = 10) et la colonne voisine a ses pieds à 11 — un niveau
        // au-dessus, dans le cube 3×3×3 que `Consommer` accepte. Sans cette
        // tolérance, la mer et les lacs ne portaient aucun gisement buvable.
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 10, (3, 3, 10, WaterMaterialId));

        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());

        ResourceNode node = Assert.Single(sites.Nodes);
        Assert.Equal(ResourceKind.Water, node.Kind);
        Assert.Equal(new Position(3.5, 2.5), node.Position);
        Assert.Equal(1, sites.DrinkableCount);
        Assert.True(sites.TrySource(node.Id, out PrismBlockPosition source));
        Assert.Equal(new PrismBlockPosition(3, 3, 10), source);
    }

    [Fact]
    public void Build_ClaimsAWaterColumnForItsReachableBlockEvenWhenDeeperBlocksComeFirst()
    {
        // REV-81 : une colonne d'eau porte plusieurs blocs, et l'ordre canonique
        // (Y, X, Z) présente le plus **profond** en premier. Réclamer la colonne sur ce
        // bloc-là la brûlait : le bloc de surface, buvable, ne pouvait plus revendiquer,
        // donc la mer et les mares ne publiaient aucune source alors que 713 blocs
        // d'eau de la graine 7 avaient un voisin praticable (262 gisements avant).
        PrismWorldGrid grid = Grid(
            8,
            8,
            surfaceZ: 10,
            (3, 3, 4, WaterMaterialId),
            (3, 3, 11, WaterMaterialId));

        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());

        ResourceNode node = Assert.Single(sites.Nodes);
        Assert.Equal(ResourceKind.Water, node.Kind);
        Assert.Equal(1, sites.DrinkableCount);
        Assert.True(sites.TrySource(node.Id, out PrismBlockPosition source));
        Assert.Equal(new PrismBlockPosition(3, 3, 11), source);
    }

    [Fact]
    public void Build_IgnoresBlocksWhoseMaterialIsNotAResource()
    {
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 10, (3, 3, 11, StoneMaterialId));

        Assert.Equal(0, PrismResourceSites.Build(grid, Materials()).Count);
    }

    [Fact]
    public void Build_WithoutContentTableExposesNothing()
    {
        PrismWorldGrid grid = Grid(8, 8, surfaceZ: 10, (3, 3, 11, WaterMaterialId));

        Assert.Equal(0, PrismResourceSites.Build(grid, PrismContentMaterials.Empty).Count);
    }

    [Fact]
    public void Build_LabelsAreCanonicalAndOrdered()
    {
        PrismWorldGrid grid = Grid(
            8,
            8,
            surfaceZ: 10,
            (5, 5, 11, WaterMaterialId),
            (2, 2, 11, WaterMaterialId));

        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());

        Assert.Equal(["resource-water-1", "resource-water-2"], sites.Nodes.Select(node => node.Id).ToArray());
        // Ordre canonique (y puis x) : (2,2) avant (5,5).
        Assert.Equal(new Position(2.5, 1.5), sites.Nodes[0].Position);
    }

    [Fact]
    public void Build_ExposesOneSitePerColumnAndKind()
    {
        // Une colonne de bois (tronc + feuillage) est un seul gisement : une forêt ne
        // doit pas créer un repère par bloc.
        PrismWorldGrid grid = Grid(
            8,
            8,
            surfaceZ: 10,
            (4, 4, 11, LogMaterialId),
            (4, 4, 12, LogMaterialId),
            (4, 4, 13, LogMaterialId),
            (3, 4, 11, LogMaterialId));

        PrismResourceSites sites = PrismResourceSites.Build(grid, Materials());

        Assert.Equal(2, sites.Count);
        Assert.All(sites.Nodes, node => Assert.Equal(ResourceKind.Wood, node.Kind));
    }

    [Fact]
    public void TryNearest_ReturnsTheClosestApproachCellOfThatFamily()
    {
        // Prospection : la matière manquante désigne une famille, pas un bloc. Le
        // plus proche départage par libellé, pour que deux runs choisissent pareil.
        PrismWorldGrid grid = Grid(
            12,
            12,
            surfaceZ: 10,
            (2, 2, 11, WaterMaterialId),
            (9, 9, 11, LogMaterialId),
            (3, 9, 11, StoneMaterialId));
        var materials = new Dictionary<ushort, ResourceKind>
        {
            [WaterMaterialId] = ResourceKind.Water,
            [LogMaterialId] = ResourceKind.Wood,
            [StoneMaterialId] = ResourceKind.Mineral,
        };

        PrismResourceSites sites = PrismResourceSites.Build(grid, materials);

        Assert.True(sites.TryNearest(ResourceKind.Mineral, 0, 0, out PrismBlockPosition mineral));
        Assert.Equal(1, Math.Abs(mineral.X - 3) + Math.Abs(mineral.Y - 9));
        Assert.Equal(11, mineral.Z);
        Assert.True(sites.TryNearest(ResourceKind.Wood, 0, 0, out PrismBlockPosition wood));
        Assert.Equal(1, Math.Abs(wood.X - 9) + Math.Abs(wood.Y - 9));
        Assert.False(sites.TryNearest(ResourceKind.Food, 0, 0, out _));
    }
}
