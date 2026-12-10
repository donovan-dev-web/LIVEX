// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Entities;
using Simulation.Core.World;
using Xunit;
using WorldType = Simulation.Core.World.PrismWorldAdapter;

namespace Simulation.Core.Tests;

public sealed class PrismWorldAdapterTests
{
    [Fact]
    public void SpatialCellSizeIsPassedToTheGrid()
    {
        var world = new WorldType(new WorldSize(500, 500), spatialCellSize: 50);

        Assert.Equal(50, world.Grid.CellSize);
    }

    [Fact]
    public void ApplyAgentStatesMovesTheEntityInTheSpatialGrid()
    {
        var world = new WorldType(new WorldSize(500, 500), spatialCellSize: 50);
        Entity entity = CreateEntity(1, new Position(20, 20));
        world.AddEntity(entity);

        int moved = world.ApplyAgentStates([(1, new Position(180, 180))]);

        Assert.Equal(1, moved);
        Assert.Empty(world.Grid.QueryCircle(new Position(20, 20), 5));
        Assert.Contains(entity, world.Grid.QueryCircle(new Position(180, 180), 5));
    }

    [Fact]
    public void SyncEntitiesMovesExistingReferencesInTheSpatialGrid()
    {
        var world = new WorldType(new WorldSize(500, 500), spatialCellSize: 50);
        Entity tracked = CreateEntity(1, new Position(20, 20));
        world.AddEntity(tracked);

        world.SyncEntities([CreateEntity(1, new Position(180, 180))]);

        Assert.Equal(new Position(180, 180), tracked.Position);
        Assert.Empty(world.Grid.QueryCircle(new Position(20, 20), 5));
        Assert.Contains(tracked, world.Grid.QueryCircle(new Position(180, 180), 5));
    }

    private static Entity CreateEntity(ulong id, Position position) =>
        new(new EntityId(id), "Agent", null, position, TraitSet.NeutralAll, bornAt: 0);
}
