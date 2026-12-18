// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Contrat « plan de run » (lot 1) : défauts, bornes, validation, surcouche moteur et archive.

using System.Text.Json;
using Launcher.Application;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.Campaign;

public sealed class RunPlanTests
{
    private static RunPlan ValidPlan() => new()
    {
        Identity = new RunPlanIdentity { Name = "Récolte de pierre — graine 42" },
        Population = new RunPlanPopulation { AgentCount = 50, Seed = 42 },
        World = new RunPlanWorld
        {
            Coupled = true,
            PackId = "livex_minimal",
            PackVersion = "0.1.0",
            ContentHash = "4C73929B3CD15459F935F36ACEC4A89531C38B8CD4BA1B810291CF2A9299DDB6",
            Seed = 42,
        },
        Execution = new RunPlanExecution
        {
            Kind = RunPlanExecutionKinds.Bounded,
            RunCount = 1,
            TicksPerRun = 2500,
            TicksPerSecond = 10,
        },
    };

    [Fact]
    public void Defaults_match_the_documented_contract()
    {
        var plan = new RunPlan();

        Assert.Equal(PackageConstants.SchemaVersion, plan.Schema);
        Assert.Equal(50, plan.Population.AgentCount);
        Assert.True(plan.World.Coupled);
        Assert.Equal("livex_minimal", plan.World.PackId);
        Assert.Equal("0.1.0", plan.World.PackVersion);
        Assert.Equal(RunPlanExecutionKinds.Bounded, plan.Execution.Kind);
        Assert.Equal(1, plan.Execution.RunCount);
        Assert.Equal(1000, plan.Execution.TicksPerRun);
        Assert.Equal(1000, plan.Execution.TicksPerSecond);
        Assert.Equal(500, plan.Execution.AutoSave.EveryTicks);
        Assert.Equal(3, plan.Execution.AutoSave.Retain);
        Assert.True(plan.Execution.AutoSave.CheckpointOnStop);
        Assert.Equal("livexp", plan.Outputs.ArchiveFormat);
    }

    [Fact]
    public void The_field_catalog_has_labels_defaults_and_bounds_for_every_plan_key()
    {
        var keys = RunPlanFields.All.Select(field => field.Key).ToHashSet(StringComparer.Ordinal);

        Assert.Contains("identity.name", keys);
        Assert.Contains("population.agents", keys);
        Assert.Contains("population.seed", keys);
        Assert.Contains("world.packId", keys);
        Assert.Contains("world.seed", keys);
        Assert.Contains("execution.kind", keys);
        Assert.Contains("execution.maxTicksPerSecond", keys);
        Assert.Contains("execution.autoSave.everyTicks", keys);
        Assert.Contains("outputs.archiveFormat", keys);
        Assert.All(RunPlanFields.All, field =>
        {
            Assert.False(string.IsNullOrWhiteSpace(field.Label));
            Assert.False(string.IsNullOrWhiteSpace(field.Section));
            Assert.False(string.IsNullOrWhiteSpace(field.Type));
        });
        RunPlanFieldDescriptor agents = RunPlanFields.All.Single(field => field.Key == "population.agents");
        Assert.Equal(50, agents.DefaultValue);
        Assert.Equal("1", agents.Minimum);
        Assert.Equal("100000", agents.Maximum);
    }

    [Fact]
    public void Validate_names_out_of_bounds_and_pack_errors()
    {
        RunPlan plan = ValidPlan();
        plan.Identity.Name = "";
        plan.Population.AgentCount = 0;
        plan.Execution.Kind = RunPlanExecutionKinds.Continuous;
        plan.Execution.MaxTicksPerSecond = 0;
        plan.Execution.AutoSave.EveryTicks = 0;

        IReadOnlyList<string> errors = plan.Validate();

        Assert.Contains(errors, error => error.StartsWith("identity.name", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.StartsWith("population.agents", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.StartsWith("execution.maxTicksPerSecond", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.StartsWith("execution.autoSave.everyTicks", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_reports_an_absent_pack_and_a_changed_pack()
    {
        RunPlan plan = ValidPlan();

        IReadOnlyList<RunPlanPackRef> installed =
        [
            new("livex_minimal", "0.1.0", "0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF"),
        ];

        IReadOnlyList<string> mismatch = plan.Validate(installed);
        Assert.Contains(mismatch, error =>
            error.StartsWith("world.contentHash", StringComparison.Ordinal)
            && error.Contains("empreinte attendue", StringComparison.Ordinal)
            && error.Contains("empreinte trouvée", StringComparison.Ordinal));

        plan.World.PackId = "pack_inconnu";
        IReadOnlyList<string> absent = plan.Validate(installed);
        Assert.Contains(absent, error =>
            error.StartsWith("world.packId", StringComparison.Ordinal)
            && error.Contains("pack absent", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_accepts_the_documented_example()
    {
        string path = Path.Combine(
            FindRepositoryRoot(),
            "docs", "launcher", "examples", "run-plan.example.json");
        RunPlan plan = JsonSerializer.Deserialize<RunPlan>(
            File.ReadAllText(path),
            ContractJson.Options)!;

        Assert.Empty(plan.Validate([
            new RunPlanPackRef(plan.World.PackId, plan.World.PackVersion, plan.World.ContentHash!),
        ]));
    }

    [Fact]
    public void Auto_save_bounds_match_host_limits_and_keep_defaults()
    {
        var defaults = new RunPlanAutoSave();
        Assert.True(defaults.Enabled);
        Assert.Equal(500, defaults.EveryTicks);
        Assert.Equal(3, defaults.Retain);
        Assert.True(defaults.CheckpointOnStop);

        RunPlan plan = ValidPlan();
        plan.Execution.Kind = RunPlanExecutionKinds.Continuous;
        plan.Execution.AutoSave.EveryTicks = 0;
        plan.Execution.AutoSave.Retain = 0;
        IReadOnlyList<string> errors = plan.Validate();
        Assert.Contains(errors, error => error.Contains("autoSave.everyTicks", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("autoSave.retain", StringComparison.Ordinal));

        plan.Execution.AutoSave.EveryTicks = 10_000_001;
        plan.Execution.AutoSave.Retain = 1_001;
        errors = plan.Validate();
        Assert.Contains(errors, error => error.Contains("autoSave.everyTicks", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("autoSave.retain", StringComparison.Ordinal));

        plan.Execution.AutoSave.EveryTicks = 250;
        plan.Execution.AutoSave.Retain = 5;
        plan.Execution.AutoSave.Enabled = false;
        plan.Execution.AutoSave.CheckpointOnStop = false;
        Assert.Empty(plan.Validate());
        Assert.Equal(
            ["--checkpoint-enabled", "false", "--checkpoint-interval", "250", "--checkpoint-retain", "5", "--checkpoint-on-stop", "false"],
            plan.Execution.AutoSave.ToHostArguments());
    }

    [Fact]
    public void Resume_keeps_identity_and_refuses_locked_fields_with_causes()
    {
        RunPlan plan = ValidPlan();
        var origin = new RunPlanCheckpointIdentity(
            "RUN-0001",
            "Récolte de pierre — graine 42",
            AgentCount: 50,
            Seed: 42,
            WorldSeed: 42,
            Coupled: true,
            PackId: "livex_minimal",
            PackVersion: "0.1.0",
            ContentHash: plan.World.ContentHash);

        Assert.Empty(plan.TryEnterResume(origin, "manual-17"));
        Assert.Equal("RUN-0001", plan.Identity.RunId);
        Assert.Equal("Récolte de pierre — graine 42", plan.Identity.Name);
        Assert.True(plan.Resume!.Active);
        Assert.Equal("manual-17", plan.Resume.OriginCheckpointId);
        Assert.Equal("RUN-0001", plan.Resume.OriginRunId);
        Assert.NotNull(plan.Resume.OriginName);
        Assert.Empty(plan.Validate());

        RunPlan seedChanged = ValidPlan();
        seedChanged.Identity.RunId = "RUN-0001";
        seedChanged.Population.Seed = 43;
        IReadOnlyList<string> seedErrors = seedChanged.TryEnterResume(origin, "manual-17");
        Assert.Contains(seedErrors, error => error.Contains("champ verrouillé « graine »", StringComparison.Ordinal));
        Assert.Null(seedChanged.Resume);

        RunPlan worldChanged = ValidPlan();
        worldChanged.World.Seed = 43;
        Assert.Contains(
            worldChanged.ValidateLockedFields(origin),
            error => error.Contains("champ verrouillé « monde »", StringComparison.Ordinal));

        RunPlan packChanged = ValidPlan();
        packChanged.World.PackVersion = "0.2.0";
        Assert.Contains(
            packChanged.ValidateLockedFields(origin),
            error => error.Contains("champ verrouillé « pack »", StringComparison.Ordinal));

        RunPlan hashChanged = ValidPlan();
        hashChanged.World.ContentHash = "DIFFERENT";
        Assert.Contains(
            hashChanged.ValidateLockedFields(origin),
            error => error.Contains("pack modifié", StringComparison.Ordinal));

        RunPlan populationChanged = ValidPlan();
        populationChanged.Population.AgentCount = 12;
        Assert.Contains(
            populationChanged.ValidateLockedFields(origin),
            error => error.Contains("champ verrouillé « population »", StringComparison.Ordinal));

        RunPlan identityChanged = ValidPlan();
        identityChanged.Identity.RunId = "RUN-0002";
        identityChanged.Identity.Name = "Autre nom";
        IReadOnlyList<string> identityErrors = identityChanged.ValidateLockedFields(origin);
        Assert.Contains(identityErrors, error => error.Contains("identity.runId", StringComparison.Ordinal));
        Assert.Contains(identityErrors, error => error.Contains("identity.name", StringComparison.Ordinal));
    }

    [Fact]
    public void Engine_overlay_carries_plan_fields_and_keeps_advanced_keys()
    {
        RunPlan plan = ValidPlan();
        using var advanced = JsonDocument.Parse(
            """{"agents":{"initialCount":1,"needs":{"hungerRate":0.02}},"communication":{"relayEnabled":true},"random":{"seed":99},"simulation":{"ticksPerSecond":50,"maxTicks":10}}""");
        plan.ConfigOverlay = advanced.RootElement.Clone();

        using var overlay = JsonDocument.Parse(plan.EngineConfigOverlay().ToJsonString());
        var root = overlay.RootElement;

        Assert.Equal(50, root.GetProperty("agents").GetProperty("initialCount").GetInt32());
        Assert.Equal(0.02, root.GetProperty("agents").GetProperty("needs").GetProperty("hungerRate").GetDouble());
        Assert.Equal(42ul, root.GetProperty("random").GetProperty("seed").GetUInt64());
        Assert.True(root.GetProperty("world").GetProperty("externalWorld").GetBoolean());
        Assert.Equal(2500, root.GetProperty("simulation").GetProperty("maxTicks").GetInt32());
        Assert.Equal(10, root.GetProperty("simulation").GetProperty("ticksPerSecond").GetInt32());
        Assert.True(root.GetProperty("communication").GetProperty("relayEnabled").GetBoolean());
    }

    [Fact]
    public void A_plan_round_trips_through_canonical_json()
    {
        RunPlan plan = ValidPlan();
        plan.ConfigOverlay = JsonSerializer.SerializeToElement(new { communication = new { relayEnabled = true } });

        string json = ContractJson.Serialize(plan);
        RunPlan round = ContractJson.DeserializeWithSchema<RunPlan>(json, PackageConstants.SchemaVersion, "run-plan");

        Assert.Equal(json, ContractJson.Serialize(round));
        Assert.Equal(50, round.Population.AgentCount);
        Assert.Equal(42, round.World.Seed);
    }

    [Fact]
    public void The_resolved_document_archives_the_run_plan_in_the_package()
    {
        var definition = new ExperimentDefinition
        {
            Id = "EXP-2026-001",
            Title = "Récolte de pierre — graine 42",
            Notes = "note",
            Profile = WellKnownProfiles.Analyse,
            Simulation = "reference",
            RunCount = 1,
            Ticks = 2500,
            AgentCount = 50,
            TicksPerSecond = 10,
            SeedStrategy = SeedStrategy.Derived,
            BaseSeed = 42,
            FailurePolicy = FailurePolicy.Continue,
            World = new ExperimentWorld
            {
                ContentHash = "0123456789abcdef",
                Seed = 42,
                PackId = "livex_minimal",
                PackVersion = "0.1.0",
            },
        };
        var spec = new RunSpec
        {
            ExperimentId = definition.Id,
            RunId = "RUN-0001",
            Seed = 42,
            Ticks = 2500,
            TicksPerSecond = 10,
            AgentCount = 50,
            Simulation = "reference",
            World = definition.World,
            PrismWorldSeed = 42,
        };

        using var resolved = JsonDocument.Parse(RunEngineProfile.SerializeResolved(spec, definition));

        var plan = resolved.RootElement.GetProperty("runPlan");
        Assert.Equal("Récolte de pierre — graine 42", plan.GetProperty("identity").GetProperty("name").GetString());
        Assert.Equal(50, plan.GetProperty("population").GetProperty("agents").GetInt32());
        Assert.Equal(42, plan.GetProperty("population").GetProperty("seed").GetInt64());
        Assert.Equal("livex_minimal", plan.GetProperty("world").GetProperty("packId").GetString());
        Assert.Equal("0123456789abcdef", plan.GetProperty("world").GetProperty("contentHash").GetString());
        Assert.Equal("bounded", plan.GetProperty("execution").GetProperty("kind").GetString());
        Assert.Equal(2500, plan.GetProperty("execution").GetProperty("ticksPerRun").GetInt64());
        Assert.Equal(10, plan.GetProperty("execution").GetProperty("ticksPerSecond").GetInt32());
        Assert.Equal("livexp", plan.GetProperty("outputs").GetProperty("archiveFormat").GetString());
    }

    private static string FindRepositoryRoot()
    {
        string? directory = AppContext.BaseDirectory;
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory, "docs", "launcher", "RUN_PLAN.md")))
            {
                return directory;
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        throw new DirectoryNotFoundException("racine du dépôt introuvable depuis le répertoire de test");
    }
}
