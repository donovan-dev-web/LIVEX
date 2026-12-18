// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Xunit;
using Xunit.Abstractions;

namespace Simulation.Core.Tests.Configuration;

public sealed class ScientificProfileOverlayTests
{
    private static readonly string[] ExperimentOverlays =
    [
        "e1-colonies-no-group-system.json",
        "e1-colonies-generic-group-system.json",
        "e2-trade-no-communication.json",
        "e2-trade-specialized.json",
        "e3-identical-initial-traits.json",
        "e5-resilience.json",
        "e6-economy-scarce.json",
        "e7-cooperation-conflict.json",
    ];

    private readonly ITestOutputHelper _output;

    public ScientificProfileOverlayTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData("e1-colonies-no-group-system.json", false)]
    [InlineData("e1-colonies-generic-group-system.json", true)]
    public void E1Overlays_DisableCommunicationAndSelectTheGroupArm(string fileName, bool groupsEnabled)
    {
        SimulationOptions options = LoadOverlay(fileName);

        Assert.False(options.Communication.RelayEnabled);
        Assert.Equal(0, options.Communication.MaxSendsPerTick);
        Assert.Equal(0, options.Communication.MaxReceivesPerTick);
        Assert.Equal(groupsEnabled, options.Groups.Enabled);
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Fact]
    public void E1Arms_DifferOnlyByGroupSystemSetting()
    {
        SimulationOptions withoutGroups = LoadOverlay("e1-colonies-no-group-system.json");
        SimulationOptions withGroups = LoadOverlay("e1-colonies-generic-group-system.json");

        Assert.Equal(withGroups.Communication.MaxSendsPerTick, withoutGroups.Communication.MaxSendsPerTick);
        Assert.Equal(withGroups.Communication.MaxReceivesPerTick, withoutGroups.Communication.MaxReceivesPerTick);
        Assert.Equal(withGroups.Communication.RelayEnabled, withoutGroups.Communication.RelayEnabled);
        Assert.Equal(
            withGroups.Groups.CoPresenceTrust.Radius,
            withoutGroups.Groups.CoPresenceTrust.Radius);
        Assert.Equal(
            withGroups.Groups.CoPresenceTrust.BonusPerTick,
            withoutGroups.Groups.CoPresenceTrust.BonusPerTick);
        Assert.Equal(
            withGroups.Groups.CoPresenceTrust.Ceiling,
            withoutGroups.Groups.CoPresenceTrust.Ceiling);
        Assert.NotEqual(withGroups.Groups.Enabled, withoutGroups.Groups.Enabled);
    }

    [Theory]
    [InlineData("e1-colonies-no-group-system.json")]
    [InlineData("e1-colonies-generic-group-system.json")]
    public void E1Overlays_DeclareAndApplyTheValidatedCoPresenceTrustValues(string fileName)
    {
        SimulationOptions options = LoadOverlay(fileName);

        using JsonDocument raw = JsonDocument.Parse(File.ReadAllText(LocateProfile(fileName)));
        JsonElement block = raw.RootElement.GetProperty("groups").GetProperty("coPresenceTrust");
        Assert.True(block.GetProperty("enabled").GetBoolean());
        Assert.Equal(6.0, block.GetProperty("radius").GetDouble());
        Assert.Equal(0.08, block.GetProperty("bonusPerTick").GetDouble());
        Assert.Equal(0.5, block.GetProperty("ceiling").GetDouble());

        // Valeurs effectives : le bloc n'est ni ignoré ni remplacé par le défaut.
        Assert.True(options.Groups.CoPresenceTrust.Enabled);
        Assert.Equal(6.0, options.Groups.CoPresenceTrust.Radius);
        Assert.Equal(0.08, options.Groups.CoPresenceTrust.BonusPerTick);
        Assert.Equal(0.5, options.Groups.CoPresenceTrust.Ceiling);
        Assert.Equal(0.3, options.Groups.TrustThreshold);
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Fact]
    public void E3Overlay_DeclaresTheCoPresenceTrustBlockWithValidatedValues()
    {
        SimulationOptions options = LoadOverlay("e3-identical-initial-traits.json");

        using JsonDocument raw = JsonDocument.Parse(
            File.ReadAllText(LocateProfile("e3-identical-initial-traits.json")));
        JsonElement block = raw.RootElement.GetProperty("groups").GetProperty("coPresenceTrust");
        Assert.True(block.GetProperty("enabled").GetBoolean());
        Assert.Equal(6.0, block.GetProperty("radius").GetDouble());
        Assert.Equal(0.08, block.GetProperty("bonusPerTick").GetDouble());
        Assert.Equal(0.5, block.GetProperty("ceiling").GetDouble());

        Assert.True(options.Groups.Enabled);
        Assert.True(options.Groups.CoPresenceTrust.Enabled);
        Assert.Equal(6.0, options.Groups.CoPresenceTrust.Radius);
        Assert.Equal(0.08, options.Groups.CoPresenceTrust.BonusPerTick);
        Assert.Equal(0.5, options.Groups.CoPresenceTrust.Ceiling);
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Theory]
    [InlineData("e2-trade-no-communication.json")]
    [InlineData("e2-trade-specialized.json")]
    public void E2Overlays_ExplicitlyEnablePlansAndInventory(string fileName)
    {
        SimulationOptions options = LoadOverlay(fileName);

        using JsonDocument raw = JsonDocument.Parse(File.ReadAllText(LocateProfile(fileName)));
        JsonElement actions = raw.RootElement.GetProperty("agents").GetProperty("actions");
        Assert.True(actions.GetProperty("plans").GetProperty("enabled").GetBoolean());
        Assert.True(actions.GetProperty("inventory").GetProperty("enabled").GetBoolean());

        Assert.True(options.Agents.Actions.Plans.Enabled);
        Assert.True(options.Agents.Actions.Inventory.Enabled);
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Fact]
    public void MergedOverlayValuesOverrideDefaultsInsteadOfBeingIgnored()
    {
        SimulationOptions options = ConfigLoader.MergeJson(
            SimulationProfiles.Reference(),
            """
            {
              "groups": {
                "coPresenceTrust": {
                  "enabled": true,
                  "radius": 7.5,
                  "bonusPerTick": 0.12,
                  "ceiling": 0.6
                }
              },
              "world": { "shuffleSpawnAssignment": true }
            }
            """);

        Assert.Equal(7.5, options.Groups.CoPresenceTrust.Radius);
        Assert.Equal(0.12, options.Groups.CoPresenceTrust.BonusPerTick);
        Assert.Equal(0.6, options.Groups.CoPresenceTrust.Ceiling);
        Assert.True(options.World.ShuffleSpawnAssignment);
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Fact]
    public void E3Overlay_ConfiguresEveryInitialTraitToTheNeutralValue()
    {
        SimulationOptions options = LoadOverlay("e3-identical-initial-traits.json");

        Assert.Equal(8, options.Agents.TraitRanges.Count);
        Assert.All(options.Agents.TraitRanges.Values, range =>
        {
            Assert.Equal(1.0, range.Min);
            Assert.Equal(1.0, range.Max);
        });
        Assert.Empty(SimulationOptionsValidator.Validate(options));
    }

    [Fact]
    public void ExperimentOverlays_KeepTheFullStackAndOnlyDeclaredAblations()
    {
        var capabilities = new (string Name, Func<SimulationOptions, bool> IsEnabled)[]
        {
            ("groups", static options => options.Groups.Enabled),
            ("communication.relayEnabled", static options => options.Communication.RelayEnabled),
            ("coPresenceTrust", static options => options.Groups.CoPresenceTrust.Enabled),
            ("knowledge", static options => options.Agents.Knowledge.Enabled),
            ("planner", static options => options.Agents.Planner.Enabled),
            ("plans", static options => options.Agents.Actions.Plans.Enabled),
            ("inventory", static options => options.Agents.Actions.Inventory.Enabled),
            ("salience", static options => options.Agents.Actions.Salience.Enabled),
            ("commitments", static options => options.Agents.Actions.Commitments.Enabled),
            ("instrumental", static options => options.Agents.Desires.Instrumental.Enabled),
            ("production", static options => options.Agents.Desires.Production.Enabled),
            ("seasons", static options => options.World.Seasons.Enabled),
            ("territories", static options => options.World.Territories.Enabled),
            ("pathfinding", static options => options.Agents.Pathfinding.Enabled),
            ("interruption", static options => options.Agents.Actions.Interruption.Enabled),
            ("reproduction", static options => options.Reproduction.Enabled),
            ("death", static options => options.Agents.Life.DeathEnabled),
            ("localizedResources", static options => options.Resources.Localized),
        };
        SimulationOptions reference = SimulationProfiles.Reference();
        Assert.All(capabilities, capability => Assert.True(
            capability.IsEnabled(reference),
            $"capacité de référence éteinte : {capability.Name}"));

        foreach (string fileName in ExperimentOverlays)
        {
            SimulationOptions options = LoadOverlay(fileName);
            Assert.True(options.World.ShuffleSpawnAssignment, $"{fileName} : option de permutation inactive");
            Assert.True(options.Groups.CoPresenceTrust.Enabled, $"{fileName} : co-présence éteinte");
            Assert.Equal(6.0, options.Groups.CoPresenceTrust.Radius);
            Assert.Equal(0.08, options.Groups.CoPresenceTrust.BonusPerTick);
            Assert.Equal(0.5, options.Groups.CoPresenceTrust.Ceiling);
            Assert.Equal(0.3, options.Groups.TrustThreshold);
            Assert.Empty(SimulationOptionsValidator.Validate(options));

            bool groupsAblated = fileName == "e1-colonies-no-group-system.json";
            bool communicationAblated =
                fileName is "e1-colonies-no-group-system.json" or "e1-colonies-generic-group-system.json"
                    or "e2-trade-no-communication.json";

            foreach (var (name, isEnabled) in capabilities)
            {
                bool mayBeOff = (groupsAblated && name == "groups") ||
                                (communicationAblated && name == "communication.relayEnabled");
                if (!mayBeOff)
                {
                    Assert.True(
                        isEnabled(options),
                        $"{fileName} : capacité éteinte sans ablation déclarée ({name})");
                }
            }

            if (communicationAblated)
            {
                Assert.False(options.Communication.RelayEnabled, $"{fileName} : relais attendu coupé");
                Assert.Equal(0, options.Communication.MaxSendsPerTick);
                Assert.Equal(0, options.Communication.MaxReceivesPerTick);
            }
            else
            {
                Assert.True(options.Communication.RelayEnabled, $"{fileName} : relais attendu actif");
                Assert.True(options.Communication.MaxSendsPerTick > 0, $"{fileName} : envoi attendu actif");
                Assert.True(options.Communication.MaxReceivesPerTick > 0, $"{fileName} : réception attendue active");
            }

            Assert.Equal(!groupsAblated, options.Groups.Enabled);
            if (fileName != "e1-colonies-no-group-system.json")
            {
                Assert.True(options.Groups.Enabled, $"{fileName} : groupes attendus actifs");
            }
        }
    }

    [Fact]
    public void DefaultWorldSettings_DoNotEnableSpawnShuffle()
    {
        Assert.False(new WorldSettings().ShuffleSpawnAssignment);
        Assert.False(SimulationProfiles.Reference().World.ShuffleSpawnAssignment);
        Assert.False(ConfigLoader.LoadDefaults().World.ShuffleSpawnAssignment);
    }

    [Fact]
    public void E1Overlay_CoPresenceTrustRisesBetweenNearbyAgentsAndCrossesTrustThreshold()
    {
        SimulationOptions options = LoadOverlay("e1-colonies-generic-group-system.json");
        double threshold = options.Groups.TrustThreshold;
        var world = new PrismWorldAdapter(new WorldSize(256, 256));
        Entity[] entities =
        [
            new(new EntityId(1), "Entité A", name: null, new Position(50, 50), TraitSet.NeutralAll, bornAt: 0),
            new(new EntityId(2), "Entité B", name: null, new Position(54, 50), TraitSet.NeutralAll, bornAt: 0),
            // À 7 blocs de l'agent 1 : hors du rayon 6.0 déclaré par la surcouche E1.
            new(new EntityId(3), "Entité C", name: null, new Position(43, 50), TraitSet.NeutralAll, bornAt: 0),
        ];
        foreach (Entity entity in entities)
        {
            world.AddEntity(entity);
        }

        var loop = new SimulationLoop(world, Xoshiro256StarStar.Create(7), options);
        int firstCrossing = -1;
        double crossingValue = 0.0;
        var samples = new List<string>();
        for (ulong tick = 1; tick <= 40; tick++)
        {
            loop.Cognition.StepCoupled(tick);
            double trust = loop.Cognition.MindOf(1).Trust.TrustWith(2);
            if (tick <= 8 || tick == 40)
            {
                samples.Add($"{tick}={trust:F4}");
            }

            if (firstCrossing < 0 && trust >= threshold)
            {
                firstCrossing = (int)tick;
                crossingValue = trust;
            }
        }

        double final = loop.Cognition.MindOf(1).Trust.TrustWith(2);
        double reciprocal = loop.Cognition.MindOf(2).Trust.TrustWith(1);
        double outsideRadius = loop.Cognition.MindOf(1).Trust.TrustWith(3);
        _output.WriteLine(
            $"E1 co-présence : seuil={threshold:F2}, premier franchissement tick={firstCrossing} " +
            $"({crossingValue:F4}), plafond tick=40 ({final:F4}), réciproque={reciprocal:F4}, " +
            $"hors rayon={outsideRadius:F4} ; {string.Join(" ", samples)}");

        Assert.Equal(5, firstCrossing);
        Assert.True(crossingValue >= threshold);
        Assert.Equal(0.5, final);
        Assert.Equal(final, reciprocal, 12);
        Assert.Equal(0.0, outsideRadius);
    }

    private static SimulationOptions LoadOverlay(string fileName)
    {
        string path = LocateProfile(fileName);
        return ConfigLoader.MergeJson(SimulationProfiles.Reference(), File.ReadAllText(path));
    }

    private static string LocateProfile(string fileName)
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
