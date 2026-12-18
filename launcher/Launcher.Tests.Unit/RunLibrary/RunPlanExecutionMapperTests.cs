// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests du passage plan de run → exécution réelle (lot 7) : définition bornée,
//        arguments du run continu et de l'hôte PRISM, lectures de stratégies.

using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.RunLibraryTests;

public sealed class RunPlanExecutionMapperTests
{
    private static RunPlan Plan(bool coupled = true) => new()
    {
        Identity = new RunPlanIdentity { Name = "Plan lot 7", Notes = "note de plan" },
        Population = new RunPlanPopulation { AgentCount = 20, Seed = 42 },
        World = new RunPlanWorld
        {
            Coupled = coupled,
            PackId = "livex_minimal",
            PackVersion = "0.1.0",
            ContentHash = null,
            Seed = 77,
            SeedStrategy = "fixed",
        },
        Execution = new RunPlanExecution
        {
            Kind = RunPlanExecutionKinds.Bounded,
            RunCount = 2,
            TicksPerRun = 250,
            TicksPerSecond = 10,
            MaxTicksPerSecond = 0.5,
            FailurePolicy = "retry",
            MaxRetries = 2,
            SeedStrategy = "derived",
            ExplicitSeeds = [11, 12],
            RestoreCheckpointId = "manual-9",
            AutoSave = new RunPlanAutoSave { Enabled = true, EveryTicks = 50, Retain = 3 },
        },
    };

    private static void AssertPair(IReadOnlyList<string> arguments, string flag, string? value)
    {
        int index = arguments.ToList().IndexOf(flag);
        Assert.True(index >= 0, $"argument absent : {flag} ({string.Join(' ', arguments)})");
        if (value is not null)
        {
            Assert.True(index + 1 < arguments.Count, $"valeur absente pour {flag}");
            Assert.Equal(value, arguments[index + 1]);
        }
    }

    [Fact]
    public void Nouvel_identifiant_de_campagne_est_unique_et_valide()
    {
        string first = RunPlanExecutionMapper.NewExperimentId("RUN", DateTimeOffset.Parse("2026-12-18T10:11:12Z"), "abc123");
        string second = RunPlanExecutionMapper.NewExperimentId("RUN", DateTimeOffset.Parse("2026-12-18T10:11:12Z"), "def456");
        Assert.Equal("RUN-20261218-101112-abc123", first);
        Assert.NotEqual(first, second);
        Assert.Matches("^[A-Za-z0-9][A-Za-z0-9-]*$", RunPlanExecutionMapper.NewExperimentId());
        var definition = new ExperimentDefinition { Id = first, Title = "t", Profile = WellKnownProfiles.Analyse, Simulation = WellKnownSimulations.Reference };
        Assert.DoesNotContain(definition.Validate(), error => error.Contains("Id", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Definition_bornee_transmet_tous_les_champs_du_plan()
    {
        RunPlan plan = Plan();
        ExperimentDefinition definition = RunPlanExecutionMapper.ToExperimentDefinition(plan, "RUN-1", "0123456789abcdef0123456789abcdef");

        Assert.Equal("RUN-1", definition.Id);
        Assert.Equal("Plan lot 7", definition.Title);
        Assert.Equal(WellKnownProfiles.Analyse, definition.Profile);
        Assert.Equal(WellKnownSimulations.Reference, definition.Simulation);
        Assert.Equal(2, definition.RunCount);
        Assert.Equal(250, definition.Ticks);
        Assert.Equal(10, definition.TicksPerSecond);
        Assert.Equal(20, definition.AgentCount);
        Assert.Equal(SeedStrategy.Derived, definition.SeedStrategy);
        Assert.Equal(42, definition.BaseSeed);
        Assert.Equal([11L, 12L], definition.ExplicitSeeds);
        Assert.Equal(FailurePolicy.Retry, definition.FailurePolicy);
        Assert.Equal(2, definition.MaxRetries);
        Assert.Equal("note de plan", definition.Notes);

        Assert.NotNull(definition.World);
        Assert.Equal("0123456789abcdef0123456789abcdef", definition.World!.ContentHash);
        Assert.Equal(77, definition.World.Seed);
        Assert.Equal(PrismWorldSeedStrategy.Fixed, definition.World.SeedStrategy);
        Assert.Equal("livex_minimal", definition.World.PackId);
        Assert.Equal("0.1.0", definition.World.PackVersion);

        Assert.NotNull(definition.Config);
        Assert.Equal(20, definition.Config!.Value.GetProperty("agents").GetProperty("initialCount").GetInt32());
        Assert.Equal(250, definition.Config.Value.GetProperty("simulation").GetProperty("maxTicks").GetInt32());
        Assert.Equal(42UL, definition.Config.Value.GetProperty("random").GetProperty("seed").GetUInt64());
    }

    [Fact]
    public void Definition_bornee_non_couplee_n_a_pas_de_monde_et_refuse_les_strategies_inconnues()
    {
        ExperimentDefinition decoupled = RunPlanExecutionMapper.ToExperimentDefinition(Plan(coupled: false), "RUN-2");
        Assert.Null(decoupled.World);

        RunPlan broken = Plan();
        broken.Execution.SeedStrategy = "inconnue";
        Assert.Throws<InvalidOperationException>(() => RunPlanExecutionMapper.ToExperimentDefinition(broken, "RUN-3"));

        broken = Plan();
        broken.Execution.FailurePolicy = "inconnue";
        Assert.Throws<InvalidOperationException>(() => RunPlanExecutionMapper.ToExperimentDefinition(broken, "RUN-3"));
    }

    [Fact]
    public void Arguments_du_run_continu_et_de_l_hote_prism_suivent_le_plan()
    {
        RunPlan plan = Plan();
        IReadOnlyList<string> syne = RunPlanExecutionMapper.BuildContinuousSyneArguments(
            plan,
            "config.json",
            "RUN-20261218-101112-abc123-RUN-0001",
            "http://127.0.0.1:5201",
            "content/minimal",
            "checkpoints/syne",
            "data");

        Assert.DoesNotContain("--headless", syne);
        Assert.DoesNotContain("--max-ticks", syne);
        Assert.DoesNotContain("--prism-content-hash", syne);
        AssertPair(syne, "--seed", "42");
        AssertPair(syne, "--prism-seed", "77");
        AssertPair(syne, "--config", "config.json");
        AssertPair(syne, "--prism-url", "http://127.0.0.1:5201");
        AssertPair(syne, "--prism-content-dir", "content/minimal");
        AssertPair(syne, "--prism-agents", "20");
        AssertPair(syne, "--prism-standby", null);
        AssertPair(syne, "--prism-checkpoint-dir", "checkpoints/syne");
        AssertPair(syne, "--prism-ticks-per-second", "0.5");
        AssertPair(syne, "--prism-restore-checkpoint", "manual-9");
        AssertPair(syne, "--prism-checkpoint-every", "50");
        AssertPair(syne, "--export-stream", null);
        AssertPair(syne, "--export-dir", "data");

        IReadOnlyList<string> host = RunPlanExecutionMapper.BuildContinuousHostArguments(plan, "checkpoints/prism", "content/minimal");
        AssertPair(host, "--prepare", null);
        AssertPair(host, "--seed", "77");
        AssertPair(host, "--checkpoint-dir", "checkpoints/prism");
        AssertPair(host, "--content", "content/minimal");
        Assert.DoesNotContain("--autostart", host);

        RunPlan decoupled = Plan(coupled: false);
        IReadOnlyList<string> decoupledArgs = RunPlanExecutionMapper.BuildContinuousSyneArguments(
            decoupled, "c.json", "run-id", "http://127.0.0.1:1", "content", "cp", "out");
        Assert.DoesNotContain("--prism-url", decoupledArgs);
        Assert.DoesNotContain("--prism-agents", decoupledArgs);
    }

    [Fact]
    public void Strategies_de_graine_et_politique_d_echec_relisent_toutes_les_valeurs_du_contrat()
    {
        Assert.Equal(SeedStrategy.Derived, RunPlanExecutionMapper.ParseSeedStrategy("derived"));
        Assert.Equal(SeedStrategy.Explicit, RunPlanExecutionMapper.ParseSeedStrategy("explicit"));
        Assert.Equal(SeedStrategy.DerivedHashed, RunPlanExecutionMapper.ParseSeedStrategy("derivedHashed"));
        Assert.Equal(SeedStrategy.Random, RunPlanExecutionMapper.ParseSeedStrategy("random"));
        Assert.Equal(FailurePolicy.Stop, RunPlanExecutionMapper.ParseFailurePolicy("stop"));
        Assert.Equal(FailurePolicy.Continue, RunPlanExecutionMapper.ParseFailurePolicy("continue"));
        Assert.Equal(FailurePolicy.Retry, RunPlanExecutionMapper.ParseFailurePolicy("retry"));
        Assert.Equal(FailurePolicy.Tolerate, RunPlanExecutionMapper.ParseFailurePolicy("tolerate"));
        Assert.Throws<InvalidOperationException>(() => RunPlanExecutionMapper.ParseSeedStrategy(null));
        Assert.Throws<InvalidOperationException>(() => RunPlanExecutionMapper.ParseFailurePolicy(""));
    }
}
