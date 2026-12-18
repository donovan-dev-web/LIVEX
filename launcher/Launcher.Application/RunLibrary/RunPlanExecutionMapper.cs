// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Conversion d'un plan de run vers les objets d'exécution du moteur (lot 7) :
//        définition bornée, arguments du run continu et de l'hôte PRISM.

using System.Globalization;
using System.Text.Json;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>
/// Passage du plan de run (lot 1) à l'exécution réelle (lot 7). Les conversions sont
/// pures et testables : elles préparent ce que le moteur reçoit, sans démarrer de processus.
/// </summary>
public static class RunPlanExecutionMapper
{
    /// <summary>Identifiant de campagne unique et valide pour un nouveau run issu d'un plan.</summary>
    public static string NewExperimentId(string prefix = "RUN", DateTimeOffset? now = null, string? suffix = null)
    {
        DateTimeOffset moment = now ?? DateTimeOffset.UtcNow;
        string tail = suffix ?? Guid.NewGuid().ToString("N")[..6];
        return $"{prefix}-{moment.UtcDateTime.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{tail}";
    }

    /// <summary>
    /// Définition de campagne d'un run borné : tous les champs du plan sont transmis
    /// (population, monde, runs, ticks, cadence, stratégie de graines, politique d'échec,
    /// surcouche SYNE résolue).
    /// </summary>
    public static ExperimentDefinition ToExperimentDefinition(
        RunPlan plan,
        string experimentId,
        string? resolvedContentHash = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(experimentId);
        JsonElement overlay = JsonSerializer.SerializeToElement(plan.EngineConfigOverlay(), ContractJson.Options);
        var definition = new ExperimentDefinition
        {
            Id = experimentId,
            Title = plan.Identity.Name,
            Profile = WellKnownProfiles.Analyse,
            Simulation = WellKnownSimulations.Reference,
            RunCount = plan.Execution.RunCount,
            Ticks = plan.Execution.TicksPerRun,
            TicksPerSecond = plan.Execution.TicksPerSecond,
            AgentCount = plan.Population.AgentCount,
            SeedStrategy = ParseSeedStrategy(plan.Execution.SeedStrategy),
            BaseSeed = plan.Population.Seed,
            ExplicitSeeds = plan.Execution.ExplicitSeeds is null ? null : [.. plan.Execution.ExplicitSeeds],
            FailurePolicy = ParseFailurePolicy(plan.Execution.FailurePolicy),
            MaxRetries = plan.Execution.MaxRetries,
            Notes = plan.Identity.Notes,
            Config = overlay,
        };

        if (plan.World.Coupled)
        {
            definition.World = new ExperimentWorld
            {
                ContentHash = plan.World.ContentHash ?? resolvedContentHash ?? string.Empty,
                Seed = plan.World.Seed,
                SeedStrategy = string.Equals(plan.World.SeedStrategy, "derived", StringComparison.OrdinalIgnoreCase)
                    ? PrismWorldSeedStrategy.Derived
                    : PrismWorldSeedStrategy.Fixed,
                PackId = plan.World.PackId,
                PackVersion = plan.World.PackVersion,
            };
        }

        return definition;
    }

    /// <summary>Arguments SYNE du run continu plan-driven (hôte préparé par --prepare, lecture viewer).</summary>
    public static IReadOnlyList<string> BuildContinuousSyneArguments(
        RunPlan plan,
        string configPath,
        string analyticalRunId,
        string prismUrl,
        string? prismContentDirectory,
        string prismCheckpointDirectory,
        string exportDirectory)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(configPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(analyticalRunId);
        ArgumentException.ThrowIfNullOrWhiteSpace(exportDirectory);
        string invariant(long value) => value.ToString(CultureInfo.InvariantCulture);
        string invariantDouble(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        var arguments = new List<string>
        {
            "--seed",
            invariant(plan.Population.Seed),
            "--prism-seed",
            invariant(plan.World.Seed),
            "--config",
            configPath,
            "--run-id",
            analyticalRunId,
            "--export-stream",
            "--export-dir",
            exportDirectory,
            "--prism-standby",
            "--prism-checkpoint-dir",
            prismCheckpointDirectory,
            "--prism-ticks-per-second",
            invariantDouble(plan.Execution.MaxTicksPerSecond),
        };

        if (!string.IsNullOrWhiteSpace(plan.Execution.RestoreCheckpointId))
        {
            arguments.Add("--prism-restore-checkpoint");
            arguments.Add(plan.Execution.RestoreCheckpointId);
        }

        if (plan.Execution.AutoSave.Enabled)
        {
            arguments.Add("--prism-checkpoint-every");
            arguments.Add(plan.Execution.AutoSave.EveryTicks.ToString(CultureInfo.InvariantCulture));
        }

        if (plan.World.Coupled)
        {
            if (!string.IsNullOrWhiteSpace(prismUrl))
            {
                arguments.Add("--prism-url");
                arguments.Add(prismUrl);
            }

            if (!string.IsNullOrWhiteSpace(prismContentDirectory))
            {
                arguments.Add("--prism-content-dir");
                arguments.Add(prismContentDirectory);
            }

            arguments.Add("--prism-agents");
            arguments.Add(invariant(plan.Population.AgentCount));
        }

        return arguments;
    }

    /// <summary>Arguments de l'hôte PRISM du run continu : monde préparé, graine, pack, sauvegarde.</summary>
    public static IReadOnlyList<string> BuildContinuousHostArguments(
        RunPlan plan,
        string prismCheckpointDirectory,
        string? prismContentDirectory)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(prismCheckpointDirectory);
        var arguments = new List<string>
        {
            "--prepare",
            "--seed",
            plan.World.Seed.ToString(CultureInfo.InvariantCulture),
            "--checkpoint-dir",
            prismCheckpointDirectory,
        };
        if (!string.IsNullOrWhiteSpace(prismContentDirectory))
        {
            arguments.Add("--content");
            arguments.Add(prismContentDirectory);
        }

        arguments.AddRange(plan.Execution.AutoSave.ToHostArguments());
        return arguments;
    }

    /// <summary>Stratégie de graines du plan vers celle du domaine ; valeur inconnue refusée.</summary>
    public static SeedStrategy ParseSeedStrategy(string? value) => (value ?? string.Empty).ToLowerInvariant() switch
    {
        "derived" => SeedStrategy.Derived,
        "explicit" => SeedStrategy.Explicit,
        "derivedhashed" => SeedStrategy.DerivedHashed,
        "random" => SeedStrategy.Random,
        _ => throw new InvalidOperationException($"stratégie de graines inconnue : « {value ?? "(vide)"} »"),
    };

    /// <summary>Politique d'échec du plan vers celle du domaine ; valeur inconnue refusée.</summary>
    public static FailurePolicy ParseFailurePolicy(string? value) => (value ?? string.Empty).ToLowerInvariant() switch
    {
        "stop" => FailurePolicy.Stop,
        "continue" => FailurePolicy.Continue,
        "retry" => FailurePolicy.Retry,
        "tolerate" => FailurePolicy.Tolerate,
        _ => throw new InvalidOperationException($"politique d'échec inconnue : « {value ?? "(vide)"} »"),
    };
}
