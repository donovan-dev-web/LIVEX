// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Console.Control;
using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class SimulationFactoryInitialTraitsTests
{
    [Fact]
    public void Build_AppliesConfiguredTraitRangesToInitialPopulation()
    {
        var options = ConfigLoader.LoadDefaults();
        options.Agents.InitialCount = 3;
        options.Agents.TraitRanges["bravery"] = new TraitRangeSettings { Min = 1.4, Max = 1.4 };

        (Simulation.Core.World.IWorld world, _) = SimulationFactory.Build(options, seed: 42);

        Assert.Equal(3, world.Entities.Count);
        Assert.All(world.Entities, entity => Assert.Equal(1.4, entity.Traits["bravery"]));
    }
}
