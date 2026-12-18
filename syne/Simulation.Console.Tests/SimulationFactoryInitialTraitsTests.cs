// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Console.Control;
using Simulation.Core.Cognition;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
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

    [Fact]
    public void E3Overlay_GivesEveryAgentTheSameInitialTraitsAndStartingInventory()
    {
        SimulationOptions options = ConfigLoader.MergeJson(
            SimulationProfiles.Reference(),
            File.ReadAllText(LocateOverlay("e3-identical-initial-traits.json")));
        options.Agents.InitialCount = 100;

        (Simulation.Core.World.IWorld world, SimulationLoop loop) = SimulationFactory.Build(options, seed: 3201);

        Assert.Equal(100, world.Entities.Count);
        Assert.Equal(8, TraitSet.TraitNames.Count);
        foreach (Entity entity in world.Entities)
        {
            Assert.Equal(8, entity.Traits.Values.Count());
            foreach (string name in TraitSet.TraitNames)
            {
                Assert.Equal(TraitSet.Neutral, entity.Traits[name]);
            }
        }

        // Crée l'état cognitif initial (tick 0) sans aucune observation externe :
        // tous les agents portent le même inventaire vide et la même capacité.
        loop.Cognition.StepCoupled(0);
        var initialInventories = world.Entities
            .OrderBy(static entity => entity.Id.Value)
            .Select(entity =>
            {
                MindState mind = loop.Cognition.MindOf(entity.Id.Value);
                Assert.NotNull(mind.Inventory);
                Assert.Empty(mind.Carried);
                Assert.Equal(0.0, mind.Inventory!.CurrentWeight);
                return mind.Inventory.CapacityWeight;
            })
            .ToArray();
        Assert.All(initialInventories, capacity => Assert.Equal(initialInventories[0], capacity));
        Assert.Equal(100, initialInventories.Length);
    }

    private static string LocateOverlay(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "configs", "simulation", "experiments", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"configs/simulation/experiments/{fileName} introuvable.");
    }
}
