// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Modèles de la Bibliothèque (lot 4) : ce qui se lit réellement sur disque pour chaque run.

using System.Globalization;
using System.Text.Json;

namespace Launcher.Application.RunLibrary;

/// <summary>Filtre de la Bibliothèque : propriétés calculées, jamais des dossiers.</summary>
public enum RunLibraryFilter
{
    All,
    Running,
    Finished,
    Recoverable,
    Checkpoints,
}

/// <summary>État d'un run tel qu'il se lit dans ses fichiers.</summary>
public enum RunLibraryState
{
    EnCours,
    Termine,
    Annule,
    Recuperable,
    Echoue,
    Illisible,
}

/// <summary>Déroulement d'un run : borné headless ou continu visible.</summary>
public enum RunExecutionKind
{
    Unknown,
    Bounded,
    Continuous,
}

/// <summary>Checkpoint référencé par un run et disponibilité réelle de ses fichiers.</summary>
public sealed record RunLibraryCheckpointInfo(
    string CheckpointId,
    long? Tick,
    string? Origin,
    string? SavedAtUtc,
    string? ContentHash,
    string? Fingerprint,
    bool Available,
    string? Cause);

/// <summary>Une ligne de la Bibliothèque : un run, ou un paquet sans run déclaré.</summary>
public sealed class RunLibraryEntry
{
    /// <summary>Clé interne stable (chemin du paquet ou du dossier + run).</summary>
    public string Key { get; init; } = string.Empty;

    public string RunId { get; init; } = string.Empty;

    public string? AnalyticalRunId { get; init; }

    public string? ExperimentId { get; init; }

    public string Name { get; init; } = string.Empty;

    public RunLibraryState State { get; init; }

    /// <summary>Libellé lisible de l'état (jamais la couleur seule).</summary>
    public string StateLabel => State switch
    {
        RunLibraryState.EnCours => "En cours",
        RunLibraryState.Termine => "Terminé",
        RunLibraryState.Annule => "Interrompu",
        RunLibraryState.Recuperable => "Récupérable",
        RunLibraryState.Echoue => "Échoué",
        RunLibraryState.Illisible => "Illisible",
        _ => State.ToString(),
    };

    /// <summary>Cause de l'état ou du paquet illisible ; nulle si rien à signaler.</summary>
    public string? Cause { get; init; }

    public RunExecutionKind ExecutionKind { get; init; }

    public string ExecutionLabel => ExecutionKind switch
    {
        RunExecutionKind.Bounded => "Borné · headless",
        RunExecutionKind.Continuous => "Continu · visible",
        _ => "Déroulement inconnu",
    };

    public DateTimeOffset? CreatedAt { get; init; }

    public DateTimeOffset? StartedAt { get; init; }

    public DateTimeOffset? EndedAt { get; init; }

    public long? Seed { get; init; }

    public int? AgentCount { get; init; }

    public string? PackId { get; init; }

    public string? PackVersion { get; init; }

    public string? ContentHash { get; init; }

    /// <summary>Vrai si l'empreinte ou le pack ne correspond plus au pack installé (décision 10).</summary>
    public bool PackChanged { get; init; }

    /// <summary>Cause écrite du changement de pack (attendu, trouvé).</summary>
    public string? PackChangeCause { get; init; }

    /// <summary>Dernier tick prouvé par un checkpoint, un horizon terminé ou la fin du flux.</summary>
    public long? LastTick { get; init; }

    /// <summary>Taille réelle sur disque : paquet .livexp s'il existe, sinon dossier de run.</summary>
    public long? SizeBytes { get; init; }

    /// <summary>Chemin du paquet .livexp lu (nul si le run n'a pas de paquet).</summary>
    public string? PackagePath { get; init; }

    /// <summary>Vrai seulement si le .livexp s'ouvre et se lit.</summary>
    public bool PackageReadable { get; init; }

    /// <summary>Cause si le paquet est absent ou illisible.</summary>
    public string? PackageError { get; init; }

    /// <summary>Dossier de run quand le run vient de l'espace de travail.</summary>
    public string? SourceDirectory { get; init; }

    /// <summary>Rapport d'émergence présent dans le paquet.</summary>
    public bool HasReport { get; init; }

    public IReadOnlyList<RunLibraryCheckpointInfo> Checkpoints { get; init; } = [];

    public bool HasCheckpoints => Checkpoints.Count > 0;

    public bool HasAvailableCheckpoint => Checkpoints.Any(checkpoint => checkpoint.Available);

    public bool IsRunning => State == RunLibraryState.EnCours;

    public bool IsFinished => State == RunLibraryState.Termine;

    /// <summary>Paquet interrompu ou checkpoint disponible d'un run interrompu.</summary>
    public bool IsRecoverable =>
        State == RunLibraryState.Recuperable ||
        (State == RunLibraryState.Annule && HasAvailableCheckpoint);
}

/// <summary>Bibliothèque lue : listes et classements calculés à partir des lignes.</summary>
public sealed class RunLibrary
{
    public RunLibrary(IReadOnlyList<RunLibraryEntry> runs, string runsRoot, string? packagesRoot)
    {
        Runs = runs;
        RunsRoot = runsRoot;
        PackagesRoot = packagesRoot;
    }

    public IReadOnlyList<RunLibraryEntry> Runs { get; }

    public string RunsRoot { get; }

    public string? PackagesRoot { get; }

    public IReadOnlyList<RunLibraryEntry> Running =>
        Runs.Where(run => run.IsRunning).ToList();

    public IReadOnlyList<RunLibraryEntry> Finished =>
        Runs.Where(run => run.IsFinished).ToList();

    public IReadOnlyList<RunLibraryEntry> Recoverable =>
        Runs.Where(run => run.IsRecoverable).ToList();

    /// <summary>Runs ayant au moins un checkpoint connu (écrit ou absent, jamais masqué).</summary>
    public IReadOnlyList<RunLibraryEntry> Checkpoints =>
        Runs.Where(run => run.HasCheckpoints).ToList();

    public IReadOnlyList<RunLibraryEntry> Filter(RunLibraryFilter filter) => filter switch
    {
        RunLibraryFilter.Running => Running,
        RunLibraryFilter.Finished => Finished,
        RunLibraryFilter.Recoverable => Recoverable,
        RunLibraryFilter.Checkpoints => Checkpoints,
        _ => Runs,
    };

    public RunLibraryEntry? Find(string key) =>
        Runs.FirstOrDefault(run => string.Equals(run.Key, key, StringComparison.Ordinal));
}

/// <summary>Lecture tolérante des fichiers JSON du run (camelCase, valeurs absentes = inconnues).</summary>
internal static class RunFileRead
{
    internal static DateTimeOffset? ReadUtc(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return DateTimeOffset.TryParse(
            text,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed)
            ? parsed
            : null;
    }

    internal static long? ReadLong(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var element))
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out long value)
            ? value
            : null;
    }

    internal static int? ReadInt(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var element))
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int value)
            ? value
            : null;
    }

    internal static bool? ReadBool(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var element))
        {
            return null;
        }

        return element.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    internal static double? ReadDouble(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var element))
        {
            return null;
        }

        return element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out double value)
            ? value
            : null;
    }

    internal static string? ReadString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return element.GetString();
    }

    internal static JsonElement? ReadObject(JsonElement root, string name)
    {
        if (root.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.Object)
        {
            return element;
        }

        return null;
    }
}
