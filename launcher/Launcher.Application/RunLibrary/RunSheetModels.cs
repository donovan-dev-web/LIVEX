// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Modèles de la fiche Run (lot 4) : résumé, rapport, configuration, checkpoints et journaux.

using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>État d'un checkpoint tel qu'il est prouvé — jamais deviné.</summary>
public enum RunSheetCheckpointState
{
    Queued,
    Written,
    Failed,
    Absent,
}

/// <summary>Ligne de checkpoint de la fiche Run.</summary>
public sealed class RunSheetCheckpoint
{
    public string CheckpointId { get; init; } = string.Empty;

    public long? Tick { get; init; }

    public string? SavedAtUtc { get; init; }

    public string? Origin { get; init; }

    public string? ContentHash { get; init; }

    public string? Fingerprint { get; init; }

    public RunSheetCheckpointState State { get; init; }

    public string StateLabel => State switch
    {
        RunSheetCheckpointState.Queued => "En file",
        RunSheetCheckpointState.Written => "Écrit",
        RunSheetCheckpointState.Failed => "Échoué",
        RunSheetCheckpointState.Absent => "Absent",
        _ => State.ToString(),
    };

    public string? Cause { get; init; }

    public IReadOnlyList<string> Files { get; init; } = [];
}

/// <summary>Fichier de journal présent pour un run (dans le paquet ou son dossier).</summary>
public sealed record RunLogFileInfo(string Name, string Location, long? SizeBytes);

/// <summary>Fiche d'un run lue depuis ses fichiers réels.</summary>
public sealed class RunSheet
{
    /// <summary>Source lue : paquet .livexp ou dossier de run.</summary>
    public string SourcePath { get; init; } = string.Empty;

    public bool PackageReadable { get; init; }

    public string? PackageError { get; init; }

    public string? PackagePath { get; init; }

    public string? PackageState { get; init; }

    // --- Résumé ---
    public string RunId { get; init; } = string.Empty;

    public string? AnalyticalRunId { get; init; }

    public string? ExperimentId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Status { get; init; }

    public string? Cause { get; init; }

    public RunExecutionKind ExecutionKind { get; init; }

    public string? ExecutionKindValue { get; init; }

    public string ExecutionLabel => ExecutionKind switch
    {
        RunExecutionKind.Bounded => "Borné · headless",
        RunExecutionKind.Continuous => "Continu · visible",
        _ => "Déroulement inconnu",
    };

    public DateTimeOffset? StartedAt { get; init; }

    public DateTimeOffset? EndedAt { get; init; }

    public long? Seed { get; init; }

    public int? AgentCount { get; init; }

    public long? TicksRequested { get; init; }

    public long? LastTick { get; init; }

    public string? Simulation { get; init; }

    public string? PackId { get; init; }

    public string? PackVersion { get; init; }

    public string? ContentHash { get; init; }

    public bool PackChanged { get; init; }

    public string? PackChangeCause { get; init; }

    // --- Flux d'observabilité ---
    public string? StreamEntryPath { get; init; }

    public bool HasStream { get; init; }

    public long? StreamSizeBytes { get; init; }

    public string? StreamCause { get; init; }

    // --- Rapport ---
    public string? ReportEntryPath { get; init; }

    public bool HasReport { get; init; }

    public string? ReportMarkdown { get; init; }

    public string? ReportCause { get; init; }

    // --- Configuration ---
    public string? ResolvedConfigEntry { get; init; }

    public string? ResolvedConfigJson { get; init; }

    public RunPlan? ArchivedRunPlan { get; init; }

    public string? ConfigOverlayPath { get; init; }

    public string? ConfigOverlayJson { get; init; }

    // --- Checkpoints ---
    public IReadOnlyList<RunSheetCheckpoint> Checkpoints { get; init; } = [];

    public string? CheckpointsCause { get; init; }

    public RunCheckpointSaveStatus? LiveSaveStatus { get; init; }

    public RunCheckpointSaveStatus? LiveLastAutomaticSave { get; init; }

    // --- Journaux ---
    public IReadOnlyList<RunLogFileInfo> Logs { get; init; } = [];
}

/// <summary>Options de lecture de la fiche : racine de checkpoints, statut moteur lot 2, packs installés.</summary>
public sealed class RunSheetReadOptions
{
    /// <summary>Racine où vérifier les fichiers de checkpoint référencés (remplace le chemin du paquet).</summary>
    public string? CheckpointsRoot { get; init; }

    /// <summary>Liste et statut fiables lus auprès du moteur (lot 2).</summary>
    public RunCheckpointList? LiveCheckpoints { get; init; }

    /// <summary>Packs installés pour signaler un pack modifié ou absent.</summary>
    public IReadOnlyCollection<RunPlanPackRef>? InstalledPacks { get; init; }
}
