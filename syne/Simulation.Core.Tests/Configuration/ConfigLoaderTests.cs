// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests du chargement et de la priorité de configuration.

using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Core.Tests.Configuration;

public class ConfigLoaderTests
{
    [Fact]
    public void Defaults_RespectAnnexeH()
    {
        var options = ConfigLoader.LoadDefaults();

        Assert.Equal(500, options.Simulation.WorldWidth);
        Assert.Equal(500, options.Simulation.WorldHeight);
        Assert.Equal(1_000_000, options.Simulation.MaxTicks);
        Assert.Equal(100, options.Agents.InitialCount);
        Assert.Equal(8, options.Agents.Traits.Count);
        Assert.All(options.Agents.Traits.Values, value => Assert.Equal(1.0, value));
        Assert.Equal(50, options.Agents.Perception.Radius);
        Assert.Equal(4, options.Agents.Perception.RotationInterval);
        Assert.True(options.Agents.Perception.LineOfSight);
        Assert.Equal(1000, options.Agents.Memory.MaxCapacity);
        Assert.Equal(0.01, options.Agents.Memory.ObservationDecayRate);
        Assert.Equal(0.005, options.Agents.Memory.EventDecayRate);
        Assert.Equal(0.002, options.Agents.Memory.InteractionDecayRate);
        Assert.Equal(0.3, options.Agents.Beliefs.UpdateStrength);
        Assert.Equal(12_345UL, options.Random.Seed);
        Assert.Equal("xoshiro256**", options.Random.Engine);
        Assert.Equal(20_000, options.Resources.Food.Initial);
        Assert.Null(options.Resources.Food.DegradationTick);
        Assert.Equal(20.0, options.Resources.Food.RegenerationRate);
        Assert.Equal(20_000, options.Resources.Water.Initial);
        Assert.Equal(10.0, options.Resources.Water.RegenerationRate);
        Assert.Equal(0, options.Resources.Mineral.Initial);
        Assert.Equal(0.0, options.Resources.Mineral.RegenerationRate);
        Assert.True(options.World.Seasons.Enabled);
        Assert.True(options.World.Territories.Enabled);
    }

    [Fact]
    public void PartialFile_KeepsDefaultsForMissingSections()
    {
        string path = WriteTempConfig("""
            {
              "simulation": { "worldWidth": 800, "maxTicks": 250 }
            }
            """);

        var options = ConfigLoader.LoadFile(path);

        Assert.Equal(800, options.Simulation.WorldWidth);
        Assert.Equal(500, options.Simulation.WorldHeight);
        Assert.Equal(250, options.Simulation.MaxTicks);
        Assert.Equal(12_345UL, options.Random.Seed);
        Assert.Equal(50, options.Agents.Perception.Radius);
    }

    [Fact]
    public void PartialResourceSection_PreservesSiblingDefaults()
    {
        string path = WriteTempConfig("""
            {
              "resources": { "water": { "initial": 2000 } }
            }
            """);

        var options = ConfigLoader.LoadFile(path);

        Assert.Equal(2000, options.Resources.Water.Initial);
        Assert.Equal(10.0, options.Resources.Water.RegenerationRate);
        Assert.Equal(20_000, options.Resources.Food.Initial);
        Assert.Null(options.Resources.Food.DegradationTick);
        Assert.Equal(0, options.Resources.Mineral.Initial);
    }

    [Fact]
    public void PartialWorldSection_ParsesTerritoriesAndKeepsSeasons()
    {
        string path = WriteTempConfig("""
            {
              "world": {
                "territories": {
                  "enabled": true,
                  "zones": [
                    { "id": "maison-1", "centerX": 100, "centerY": 100, "radius": 10 },
                    { "id": "rocher", "centerX": 480, "centerY": 490, "radius": 20 }
                  ]
                }
              }
            }
            """);

        var options = ConfigLoader.LoadFile(path);

        Assert.True(options.World.Territories.Enabled);
        Assert.Equal(2, options.World.Territories.Zones.Count);
        Assert.Equal("maison-1", options.World.Territories.Zones[0].Id);
        Assert.Equal(100.0, options.World.Territories.Zones[0].CenterX);
        Assert.Equal(10.0, options.World.Territories.Zones[0].Radius);
        Assert.Equal(20.0, options.World.Territories.Zones[1].Radius);
        // Le cycle des saisons est actif par défaut (pile complète, REV-73) ;
        // le fichier partiel ne le mentionne pas et n'a donc rien à en dire.
        Assert.True(options.World.Seasons.Enabled);
        Assert.Equal("spring", options.World.Seasons.InitialSeason);
        Assert.Equal(360, options.World.Seasons.SeasonLengthTicks);
        Assert.Equal(4, options.World.Seasons.Cycle.Count);
    }

    [Fact]
    public void InvalidJson_ThrowsWithExplicitMessage()
    {
        string path = WriteTempConfig("{ \"simulation\": { worldWidth: } }");

        var ex = Assert.Throws<InvalidDataException>(() => ConfigLoader.LoadFile(path));
        Assert.Contains("JSON mal formé", ex.Message);
        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void MissingFile_ThrowsFileNotFoundException()
    {
        string path = Path.Combine(Path.GetTempPath(), "absente-" + Guid.NewGuid().ToString("N") + ".json");
        Assert.Throws<FileNotFoundException>(() => ConfigLoader.LoadFile(path));
    }

    private static string WriteTempConfig(string json)
    {
        string path = Path.Combine(Path.GetTempPath(), "syne-config-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, json);
        return path;
    }
}
