// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Modèles de l'analyse intégrée d'un run archivé (lot 8) : flux, événements, agents, causes, journaux.

using System.Globalization;

namespace Launcher.Application.RunLibrary;

/// <summary>Un instantané publié dans le flux archivé (valeurs lues telles quelles).</summary>
public sealed record RunAnalysisPoint(
    long Tick,
    int? AliveCount,
    int? AgentCount,
    int? ActionCount,
    double? SimulatedTimeSeconds)
{
    public string AliveText => AliveCount?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string AgentCountText => AgentCount?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string ActionCountText => ActionCount?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string TimeText => SimulatedTimeSeconds is { } seconds
        ? seconds.ToString("0.##", CultureInfo.InvariantCulture) + " s"
        : "—";
}

/// <summary>Un événement marquant publié dans le flux (jamais interprété, seulement mis en forme).</summary>
public sealed record RunAnalysisEvent(
    long Tick,
    string Type,
    string? AgentId,
    string? TargetId,
    string? Action,
    string? Cause,
    string? Outcome,
    string? Value)
{
    public string TickText => Tick.ToString(CultureInfo.InvariantCulture);

    public string AgentText => string.IsNullOrWhiteSpace(AgentId) ? "—" : AgentId!;

    public string TargetText => string.IsNullOrWhiteSpace(TargetId) ? "—" : TargetId!;

    public string ActionText => string.IsNullOrWhiteSpace(Action) ? "—" : Action!;

    public string CauseText => string.IsNullOrWhiteSpace(Cause) ? "—" : Cause!;

    public string OutcomeText => string.IsNullOrWhiteSpace(Outcome) ? "—" : Outcome!;
}

/// <summary>Dernier état publié d'un agent, avec la plage de ticks où il a été observé.</summary>
public sealed record RunAnalysisAgent(
    string Id,
    long FirstTick,
    long LastTick,
    string? Species,
    double? Energy,
    double? Hunger,
    double? Thirst,
    double? Fatigue,
    string? CurrentAction,
    string? CurrentIntention)
{
    public string FirstTickText => FirstTick.ToString(CultureInfo.InvariantCulture);

    public string LastTickText => LastTick.ToString(CultureInfo.InvariantCulture);

    public string EnergyText => Format(Energy);

    public string HungerText => Format(Hunger);

    public string ThirstText => Format(Thirst);

    public string FatigueText => Format(Fatigue);

    public string ActionText => string.IsNullOrWhiteSpace(CurrentAction) ? "—" : CurrentAction!;

    public string IntentionText => string.IsNullOrWhiteSpace(CurrentIntention) ? "—" : CurrentIntention!;

    private static string Format(double? value) =>
        value is { } number ? number.ToString("0.###", CultureInfo.InvariantCulture) : "—";
}

/// <summary>Cause publiée dans le flux (action ou événement), comptée telle quelle.</summary>
public sealed record RunAnalysisCause(
    string Origin,
    string Label,
    string? Outcome,
    string? Cause,
    int Occurrences,
    long FirstTick,
    long LastTick)
{
    public string OutcomeText => string.IsNullOrWhiteSpace(Outcome) ? "—" : Outcome!;

    public string CauseText => string.IsNullOrWhiteSpace(Cause) ? "—" : Cause!;

    public string OccurrencesText => Occurrences.ToString(CultureInfo.InvariantCulture);

    public string TickRangeText => FirstTick == LastTick
        ? $"tick {FirstTick.ToString(CultureInfo.InvariantCulture)}"
        : $"ticks {FirstTick.ToString(CultureInfo.InvariantCulture)}–{LastTick.ToString(CultureInfo.InvariantCulture)}";
}

/// <summary>Extrait d'un journal du run (fin du fichier lue, nombre de lignes comptées).</summary>
public sealed record RunAnalysisLog(
    string Name,
    string Location,
    long? SizeBytes,
    int LineCount,
    IReadOnlyList<string> TailLines,
    string? Cause)
{
    public string LineCountText => LineCount.ToString(CultureInfo.InvariantCulture);

    public string SizeText => SizeBytes is { } size
        ? size.ToString(CultureInfo.InvariantCulture) + " o"
        : "taille inconnue";

    public string TailText => TailLines.Count == 0
        ? string.Empty
        : string.Join("\n", TailLines);
}

/// <summary>Analyse d'un run lue depuis son archive (.livexp) ou son dossier local, sans ECHOS.</summary>
public sealed class RunAnalysis
{
    public string SourcePath { get; init; } = string.Empty;

    public string SourceKind { get; init; } = string.Empty;

    public string RunId { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    // --- Flux ---
    public string? StreamLocation { get; init; }

    public bool StreamPresent { get; init; }

    public long? StreamSizeBytes { get; init; }

    /// <summary>Cause d'absence, de vacuité ou d'anomalie du flux ; nulle si le flux est complet.</summary>
    public string? StreamCause { get; init; }

    public long FrameCount { get; init; }

    public int SnapshotCount { get; init; }

    public int TickSummaryCount { get; init; }

    public int EventCount { get; init; }

    public int WorldEventsCount { get; init; }

    public int MalformedLineCount { get; init; }

    public int IncompleteLineCount { get; init; }

    public long? FirstTick { get; init; }

    public long? LastTick { get; init; }

    public string? StreamRunId { get; init; }

    public long? StreamSeed { get; init; }

    public string? EngineVersion { get; init; }

    public IReadOnlyList<RunAnalysisPoint> Points { get; init; } = [];

    public bool PointsSampled { get; init; }

    public long PointsStride { get; init; } = 1;

    public int TotalSnapshotCount { get; init; }

    public IReadOnlyList<RunAnalysisEvent> Events { get; init; } = [];

    public bool EventsLimited { get; init; }

    public int TotalNotableEvents { get; init; }

    public IReadOnlyList<RunAnalysisAgent> Agents { get; init; } = [];

    public long? AgentsTick { get; init; }

    public IReadOnlyList<RunAnalysisCause> Causes { get; init; } = [];

    // --- Journaux ---
    public IReadOnlyList<RunAnalysisLog> Logs { get; init; } = [];

    public string? LogsCause { get; init; }

    // --- Rapport d'émergence (lu dans l'archive, jamais recalculé) ---
    public bool ReportPresent { get; init; }

    public string? ReportEntryPath { get; init; }

    public string? ReportText { get; init; }

    public string? ReportCause { get; init; }
}

/// <summary>Options de lecture de l'analyse : bornes d'affichage et fiche déjà lue.</summary>
public sealed class RunAnalysisReadOptions
{
    /// <summary>Fiche Run déjà lue (évite une double lecture du paquet).</summary>
    public RunSheet? Sheet { get; init; }

    /// <summary>Nombre maximal de points de courbe conservés (échantillonnage déterministe au-delà).</summary>
    public int MaxPoints { get; init; } = 2000;

    /// <summary>Nombre maximal d'événements marquants conservés.</summary>
    public int MaxEvents { get; init; } = 500;

    /// <summary>Nombre maximal d'agents listés (dernier instantané).</summary>
    public int MaxAgents { get; init; } = 5000;

    /// <summary>Nombre maximal de lignes de fin conservées par journal.</summary>
    public int MaxLogLines { get; init; } = 40;

    /// <summary>Plafond d'octets lus par journal (au-delà : cause de troncature).</summary>
    public int MaxLogBytes { get; init; } = 2 * 1024 * 1024;
}
