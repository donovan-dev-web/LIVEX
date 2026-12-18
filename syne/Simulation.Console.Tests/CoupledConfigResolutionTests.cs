// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Résolution de la configuration en mode couplé : --config arrive à SYNE, priorité population et graine.

using Simulation.Core.Configuration;
using Xunit;

namespace Simulation.Console.Tests;

public sealed class CoupledConfigResolutionTests
{
    private static string WriteConfig(string json)
    {
        string path = Path.Combine(Path.GetTempPath(), $"syne-coupled-config-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void The_config_overlay_reaches_the_coupled_mode_with_needs_modules_and_resources()
    {
        string path = WriteConfig(
            """
            {
              "agents": {
                "initialCount": 3,
                "needs": { "hungerRate": 0.05 },
                "knowledge": { "enabled": true },
                "planner": { "enabled": true }
              },
              "communication": { "maxSendsPerTick": 2 },
              "resources": { "food": { "initial": 1234 } },
              "random": { "seed": 123 }
            }
            """);
        try
        {
            CliOptions cli = CliOptions.Parse(["--config", path]);

            (SimulationOptions options, int agents, ulong seed) = global::Simulation.Console.Program.ResolveCoupledOptions(cli);

            // Sans --prism-agents ni --prism-seed : les valeurs du plan arrivent au moteur.
            Assert.Equal(3, agents);
            Assert.Equal(3, options.Agents.InitialCount);
            Assert.Equal(0.05, options.Agents.Needs.HungerRate);
            Assert.True(options.Agents.Knowledge.Enabled);
            Assert.True(options.Agents.Planner.Enabled);
            Assert.Equal(2, options.Communication.MaxSendsPerTick);
            Assert.Equal(1234, options.Resources.Food.Initial);
            Assert.Equal(123UL, seed);
            Assert.Equal(123UL, options.Random.Seed);
            Assert.True(options.World.ExternalWorld);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Explicit_prism_flags_keep_priority_over_the_config_overlay()
    {
        string path = WriteConfig(
            """{"agents":{"initialCount":3},"random":{"seed":123}}""");
        try
        {
            CliOptions cli = CliOptions.Parse(
                ["--config", path, "--prism-agents", "9", "--prism-seed", "77"]);

            (SimulationOptions options, int agents, ulong seed) =
                global::Simulation.Console.Program.ResolveCoupledOptions(cli);

            Assert.Equal(9, agents);
            Assert.Equal(9, options.Agents.InitialCount);
            Assert.Equal(77UL, seed);
            Assert.Equal(77UL, options.Random.Seed);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void A_restored_checkpoint_seed_wins_over_the_config_and_the_explicit_flag_wins_over_both()
    {
        string path = WriteConfig("""{"random":{"seed":123}}""");
        try
        {
            CliOptions withoutFlag = CliOptions.Parse(["--config", path]);
            (_, _, ulong restored) =
                global::Simulation.Console.Program.ResolveCoupledOptions(withoutFlag, restoredSeed: 55);
            Assert.Equal(55UL, restored);

            CliOptions withFlag = CliOptions.Parse(["--config", path, "--prism-seed", "77"]);
            (_, _, ulong explicitSeed) =
                global::Simulation.Console.Program.ResolveCoupledOptions(withFlag, restoredSeed: 55);
            Assert.Equal(77UL, explicitSeed);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Without_config_or_prism_seed_the_seed_does_not_fall_back_to_one()
    {
        CliOptions cli = CliOptions.Parse([]);

        (_, int agents, ulong seed) = global::Simulation.Console.Program.ResolveCoupledOptions(cli);

        Assert.Equal(100, agents);
        Assert.NotEqual(1UL, seed);
        Assert.Equal(ConfigLoader.LoadDefaults().Random.Seed, seed);
    }
}
