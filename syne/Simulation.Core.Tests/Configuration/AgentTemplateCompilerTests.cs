// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;

namespace Simulation.Core.Tests.Configuration;

public class AgentTemplateCompilerTests
{
    [Fact]
    public void Compile_WithoutRanges_PreservesDefaultTemplate()
    {
        EntityTemplate template = AgentTemplateCompiler.Compile(new AgentSettings());

        Assert.Equal(EntityTemplate.DefaultA.TraitRanges, template.TraitRanges);
    }

    [Fact]
    public void Compile_ConstantRanges_ProducesIdenticalInitialTraits()
    {
        var settings = new AgentSettings();
        foreach (string name in TraitSet.TraitNames)
        {
            double value = name == "bravery" ? 1.75 : 0.8;
            settings.TraitRanges[name] = new TraitRangeSettings { Min = value, Max = value };
        }

        EntityTemplate template = AgentTemplateCompiler.Compile(settings);
        var world = new PrismWorldAdapter(new WorldSize(500, 500));
        Xoshiro256StarStar rng = Xoshiro256StarStar.Create(42);

        (Entity first, rng) = EntityFactory.CreateNext(template, world, rng, 1, bornAt: 0);
        (Entity second, _) = EntityFactory.CreateNext(template, world, rng, 2, bornAt: 0);

        foreach (string name in TraitSet.TraitNames)
        {
            Assert.Equal(first.Traits[name], second.Traits[name]);
        }

        Assert.Equal(1.75, first.Traits["bravery"]);
        Assert.Equal(0.8, first.Traits["curiosity"]);
    }

    [Fact]
    public void Compile_RejectsUnknownTraitRange()
    {
        var settings = new AgentSettings
        {
            TraitRanges =
            {
                ["leader"] = new TraitRangeSettings { Min = 1, Max = 1 },
            },
        };

        Assert.Throws<ArgumentException>(() => AgentTemplateCompiler.Compile(settings));
    }

    [Fact]
    public void MergeJson_PreservesUnspecifiedRangesAndOverridesSelectedRange()
    {
        SimulationOptions options = ConfigLoader.MergeJson(
            ConfigLoader.LoadDefaults(),
            """{"agents":{"traitRanges":{"bravery":{"min":1.2,"max":1.2}}}}""");

        EntityTemplate template = AgentTemplateCompiler.Compile(options.Agents);

        Assert.Equal((1.2, 1.2), template.TraitRanges["bravery"]);
        Assert.Equal((0.5, 1.5), template.TraitRanges["curiosity"]);
    }

    [Fact]
    public void Validator_RejectsInvalidAndUnknownTraitRanges()
    {
        var options = ConfigLoader.LoadDefaults();
        options.Agents.TraitRanges["bravery"] = new TraitRangeSettings { Min = 1.5, Max = 0.5 };
        options.Agents.TraitRanges["leader"] = new TraitRangeSettings { Min = 1, Max = 1 };

        IReadOnlyList<string> errors = SimulationOptionsValidator.Validate(options);

        Assert.Contains(errors, error => error.Contains("agents.traitRanges.bravery"));
        Assert.Contains(errors, error => error.Contains("agents.traitRanges.leader"));
    }
}
