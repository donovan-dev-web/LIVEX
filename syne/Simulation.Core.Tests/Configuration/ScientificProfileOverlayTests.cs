// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Core.Tests.Configuration;

public sealed class ScientificProfileOverlayTests
{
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
        Assert.NotEqual(withGroups.Groups.Enabled, withoutGroups.Groups.Enabled);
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
