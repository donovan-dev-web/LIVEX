// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Lecture de la Bibliothèque : dossiers de runs de l'espace de travail et paquets .livexp.

using System.Globalization;
using System.Text.Json;
using Launcher.Package;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>
/// Énumère les runs réellement présents sur disque : dossiers de
/// <c>&lt;workspace&gt;/runs</c> et paquets <c>.livexp</c> du dossier des paquets.
/// Un paquet illisible ou un pack changé reste dans la liste avec sa cause ; rien
/// n'est masqué et rien n'est inventé.
/// </summary>
public sealed class RunLibraryReader
{
    private const int MaxEmbeddedStreamTailBytes = 8 * 1024 * 1024;

    private readonly string _runsRoot;
    private readonly string? _packagesRoot;
    private readonly IReadOnlyCollection<RunPlanPackRef>? _installedPacks;

    public RunLibraryReader(
        string runsRoot,
        string? packagesRoot = null,
        IReadOnlyCollection<RunPlanPackRef>? installedPacks = null)
    {
        _runsRoot = runsRoot ?? throw new ArgumentNullException(nameof(runsRoot));
        _packagesRoot = packagesRoot;
        _installedPacks = installedPacks;
    }

    /// <summary>Lit toute la Bibliothèque.</summary>
    public RunLibrary Read()
    {
        var entries = new List<RunLibraryEntry>();
        var scannedPackages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(_runsRoot))
        {
            foreach (string directory in Directory.EnumerateDirectories(_runsRoot).OrderBy(path => path, StringComparer.Ordinal))
            {
                string? package = FindPackageInDirectory(directory);
                if (package is not null)
                {
                    scannedPackages.Add(Path.GetFullPath(package));
                }

                entries.AddRange(ReadRunDirectory(directory, package));
            }
        }

        if (!string.IsNullOrWhiteSpace(_packagesRoot) && Directory.Exists(_packagesRoot))
        {
            foreach (string package in Directory.EnumerateFiles(_packagesRoot, "*.livexp").OrderBy(path => path, StringComparer.Ordinal))
            {
                string fullPath = Path.GetFullPath(package);
                if (!scannedPackages.Add(fullPath))
                {
                    continue;
                }

                entries.AddRange(ReadPackage(package, null, null));
            }
        }

        entries = entries
            .OrderBy(entry => entry.State == RunLibraryState.EnCours ? 0 : 1)
            .ThenByDescending(entry => entry.StartedAt ?? entry.CreatedAt ?? DateTimeOffset.MinValue)
            .ThenBy(entry => entry.Name, StringComparer.Ordinal)
            .ThenBy(entry => entry.RunId, StringComparer.Ordinal)
            .ToList();

        return new RunLibrary(entries, _runsRoot, _packagesRoot);
    }

    private static string? FindPackageInDirectory(string directory)
    {
        try
        {
            var packages = Directory.EnumerateFiles(directory, "*.livexp").ToList();
            if (packages.Count == 0)
            {
                return null;
            }

            string preferred = Path.Combine(directory, Path.GetFileName(directory) + ".livexp");
            return packages.FirstOrDefault(path => string.Equals(path, preferred, StringComparison.OrdinalIgnoreCase))
                ?? packages.OrderBy(path => path, StringComparer.Ordinal).First();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private IEnumerable<RunLibraryEntry> ReadRunDirectory(string directory, string? packagePath)
    {
        if (packagePath is not null)
        {
            return ReadPackage(packagePath, directory, null).ToList();
        }

        return [ReadActiveRunDirectory(directory)];
    }

    private RunLibraryEntry ReadActiveRunDirectory(string directory)
    {
        string name = Path.GetFileName(directory);
        var checkpoints = new List<RunLibraryCheckpointInfo>();
        string? checkpointIndexPath = Path.Combine(directory, "data", "checkpoints.json");
        if (File.Exists(checkpointIndexPath))
        {
            TryReadDirectoryCheckpointIndex(checkpointIndexPath, checkpoints);
        }

        bool hasStream = File.Exists(Path.Combine(directory, "data", "stream.jsonl"));
        bool hasConfig = File.Exists(Path.Combine(directory, "launcher-config.json"));
        long? lastTick = LastTickFromStreamFile(Path.Combine(directory, "data", "stream.jsonl"));

        RunLibraryState state;
        string? cause;
        if (checkpoints.Count > 0)
        {
            state = RunLibraryState.Recuperable;
            cause = "paquet .livexp absent — archive non scellée, checkpoints présents";
        }
        else if (hasStream || hasConfig)
        {
            state = RunLibraryState.EnCours;
            cause = "paquet .livexp absent — run non scellé";
        }
        else
        {
            state = RunLibraryState.Illisible;
            cause = "aucun paquet .livexp ni fichier de run lisible dans le dossier";
        }

        return new RunLibraryEntry
        {
            Key = Path.GetFullPath(directory),
            RunId = name,
            AnalyticalRunId = name,
            Name = name,
            State = state,
            Cause = cause,
            ExecutionKind = RunExecutionKind.Unknown,
            StartedAt = Directory.GetCreationTimeUtc(directory),
            LastTick = lastTick,
            SizeBytes = DirectoryBytes(directory),
            PackagePath = null,
            PackageReadable = false,
            PackageError = "paquet .livexp absent",
            SourceDirectory = directory,
            Checkpoints = checkpoints,
        };
    }

    private IEnumerable<RunLibraryEntry> ReadPackage(string packagePath, string? sourceDirectory, string? onlyRunId)
    {
        PackageManifest manifest;
        RunIndex index;
        PackageWorld? world;
        bool hasReport;
        RunLibraryEntry? unreadable = null;
        try
        {
            using var reader = new LivexPackageReader(packagePath);
            manifest = reader.Manifest;
            index = reader.RunIndex;
            world = reader.ReadWorld();
            hasReport = reader.ReadEntry(PackageConstants.EmergenceReportEntry) is not null;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or CorruptedPackageException
            or SchemaNotSupportedException
            or UnsafeEntryPathException
            or InvalidDataException)
        {
            string name = sourceDirectory is not null ? Path.GetFileName(sourceDirectory) : Path.GetFileNameWithoutExtension(packagePath);
            unreadable = new RunLibraryEntry
            {
                Key = Path.GetFullPath(packagePath),
                RunId = name,
                AnalyticalRunId = name,
                Name = name,
                State = RunLibraryState.Illisible,
                Cause = $"paquet .livexp illisible : {exception.Message}",
                ExecutionKind = RunExecutionKind.Unknown,
                SizeBytes = FileLengthOrNull(packagePath),
                PackagePath = packagePath,
                PackageReadable = false,
                PackageError = exception.Message,
                SourceDirectory = sourceDirectory,
            };
            manifest = new PackageManifest();
            index = new RunIndex();
            world = null;
            hasReport = false;
        }

        if (unreadable is not null)
        {
            yield return unreadable;
            yield break;
        }
        var runs = index.Runs.Where(run => onlyRunId is null || string.Equals(run.RunId, onlyRunId, StringComparison.Ordinal)).ToList();
        if (runs.Count == 0)
        {
            yield return new RunLibraryEntry
            {
                Key = $"{Path.GetFullPath(packagePath)}|",
                RunId = string.Empty,
                ExperimentId = manifest.Experiment.Id,
                Name = string.IsNullOrWhiteSpace(manifest.Experiment.Title) ? manifest.Experiment.Id : manifest.Experiment.Title,
                State = StateFromPackage(manifest.State, null),
                Cause = manifest.State == PackageStates.Sealed ? null : "paquet sans run déclaré dans runs/index.json",
                ExecutionKind = RunExecutionKind.Unknown,
                CreatedAt = RunFileRead.ReadUtc(manifest.CreatedAt),
                SizeBytes = FileLengthOrNull(packagePath),
                PackagePath = packagePath,
                PackageReadable = true,
                SourceDirectory = sourceDirectory,
                HasReport = hasReport,
            };
            yield break;
        }

        foreach (RunIndexEntry run in runs)
        {
            yield return ReadPackageRun(packagePath, sourceDirectory, manifest, run, world, hasReport);
        }
    }

    private RunLibraryEntry ReadPackageRun(
        string packagePath,
        string? sourceDirectory,
        PackageManifest manifest,
        RunIndexEntry run,
        PackageWorld? world,
        bool hasReport)
    {
        string? name = null;
        string? executionMode = null;
        string? runCause = run.Cause;
        string? analyticalRunId = null;
        string? experimentId = manifest.Experiment.Id;
        long? seed = run.Seed;
        int? agentCount = null;
        long? ticksRequested = null;
        DateTimeOffset? startedAt = RunFileRead.ReadUtc(run.StartedAt) ?? RunFileRead.ReadUtc(manifest.CreatedAt);
        DateTimeOffset? endedAt = RunFileRead.ReadUtc(run.EndedAt);
        string? packId = world?.Pack?.Id;
        string? packVersion = world?.Pack?.Version;
        string? contentHash = world?.ContentHash;
        long? lastTick = null;
        var checkpoints = new List<RunLibraryCheckpointInfo>();

        try
        {
            using var reader = new LivexPackageReader(packagePath);
            byte[]? runJsonBytes = reader.ReadEntry($"runs/{run.RunId}/run.json");
            if (runJsonBytes is not null)
            {
                using var document = JsonDocument.Parse(runJsonBytes);
                JsonElement root = document.RootElement;
                experimentId = RunFileRead.ReadString(root, "experimentId") ?? experimentId;
                analyticalRunId = RunFileRead.ReadString(root, "analyticsRunId") ?? analyticalRunId;
                executionMode = RunFileRead.ReadString(root, "mode");
                runCause = RunFileRead.ReadString(root, "cause") ?? runCause;
                seed = RunFileRead.ReadLong(root, "seed") ?? seed;
                agentCount = RunFileRead.ReadInt(root, "agentCount");
                ticksRequested = RunFileRead.ReadLong(root, "ticksRequested");
                startedAt = RunFileRead.ReadUtc(RunFileRead.ReadString(root, "startedAt")) ?? startedAt;
                endedAt = RunFileRead.ReadUtc(RunFileRead.ReadString(root, "endedAt")) ?? endedAt;
            }

            byte[]? configBytes = reader.ReadEntry($"runs/{run.RunId}/config.resolved.json");
            if (configBytes is not null)
            {
                using var document = JsonDocument.Parse(configBytes);
                JsonElement root = document.RootElement;
                JsonElement? plan = RunFileRead.ReadObject(root, "runPlan");
                if (plan is { } planElement)
                {
                    name = RunFileRead.ReadString(RunFileRead.ReadObject(planElement, "identity")!.Value, "name") ?? name;
                    JsonElement? population = RunFileRead.ReadObject(planElement, "population");
                    if (population is { } pop)
                    {
                        seed = RunFileRead.ReadLong(pop, "seed") ?? seed;
                        agentCount = RunFileRead.ReadInt(pop, "agents") ?? agentCount;
                    }

                    JsonElement? planWorld = RunFileRead.ReadObject(planElement, "world");
                    if (planWorld is { } planWorldValue)
                    {
                        packId = RunFileRead.ReadString(planWorldValue, "packId") ?? packId;
                        packVersion = RunFileRead.ReadString(planWorldValue, "packVersion") ?? packVersion;
                        contentHash = RunFileRead.ReadString(planWorldValue, "contentHash") ?? contentHash;
                    }

                    JsonElement? execution = RunFileRead.ReadObject(planElement, "execution");
                    if (execution is { } executionValue)
                    {
                        executionMode ??= RunFileRead.ReadString(executionValue, "kind");
                        if (ticksRequested is null && string.Equals(executionMode, RunPlanExecutionKinds.Bounded, StringComparison.Ordinal))
                        {
                            ticksRequested = RunFileRead.ReadLong(executionValue, "ticksPerRun");
                        }
                    }
                }
                else
                {
                    JsonElement? campaign = RunFileRead.ReadObject(root, "campaign");
                    if (campaign is { } campaignValue)
                    {
                        name = RunFileRead.ReadString(campaignValue, "title") ?? name;
                        experimentId = RunFileRead.ReadString(campaignValue, "id") ?? experimentId;
                    }
                }
            }

            byte[]? checkpointBytes = reader.ReadEntry($"runs/{run.RunId}/data/checkpoints.json");
            if (checkpointBytes is not null)
            {
                ReadCheckpointIndex(checkpointBytes, checkpoints, null);
            }

            lastTick = checkpoints
                .Where(checkpoint => checkpoint.Tick is not null)
                .Select(checkpoint => checkpoint.Tick!.Value)
                .DefaultIfEmpty(long.MinValue)
                .Max();
            if (lastTick == long.MinValue)
            {
                lastTick = null;
            }

            if (lastTick is null && ticksRequested is > 0 && string.Equals(run.Status, RunStatuses.Termine, StringComparison.Ordinal))
            {
                lastTick = ticksRequested.Value - 1;
            }

            if (lastTick is null)
            {
                lastTick = LastTickFromPackageStream(reader, run.RunId);
            }
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or CorruptedPackageException
            or SchemaNotSupportedException
            or UnsafeEntryPathException
            or InvalidDataException
            or JsonException)
        {
            return new RunLibraryEntry
            {
                Key = $"{Path.GetFullPath(packagePath)}|{run.RunId}",
                RunId = run.RunId,
                AnalyticalRunId = analyticalRunId,
                ExperimentId = experimentId,
                Name = name ?? manifest.Experiment.Title,
                State = RunLibraryState.Illisible,
                Cause = $"paquet .livexp illisible : {exception.Message}",
                ExecutionKind = ParseExecutionKind(executionMode),
                CreatedAt = RunFileRead.ReadUtc(manifest.CreatedAt),
                StartedAt = startedAt,
                EndedAt = endedAt,
                Seed = seed,
                AgentCount = agentCount,
                PackId = packId,
                PackVersion = packVersion,
                ContentHash = contentHash,
                SizeBytes = FileLengthOrNull(packagePath),
                PackagePath = packagePath,
                PackageReadable = false,
                PackageError = exception.Message,
                SourceDirectory = sourceDirectory,
                HasReport = hasReport,
                Checkpoints = checkpoints,
            };
        }

        RunExecutionKind kind = ParseExecutionKind(executionMode);
        if (kind == RunExecutionKind.Unknown && ticksRequested is > 0 && world is null)
        {
            kind = RunExecutionKind.Bounded;
        }

        (bool packChanged, string? packCause) = CheckPack(packId, packVersion, contentHash);
        RunLibraryState state = StateFromPackage(manifest.State, run.Status);
        string? cause = run.Status switch
        {
            RunStatuses.Echoue => runCause ?? "run échoué",
            RunStatuses.Annule => runCause ?? "run interrompu",
            _ => null,
        };
        if (packChanged)
        {
            cause = string.IsNullOrWhiteSpace(cause) ? packCause : $"{cause} ; {packCause}";
        }

        return new RunLibraryEntry
        {
            Key = $"{Path.GetFullPath(packagePath)}|{run.RunId}",
            RunId = run.RunId,
            AnalyticalRunId = analyticalRunId,
            ExperimentId = experimentId,
            Name = string.IsNullOrWhiteSpace(name) ? manifest.Experiment.Title : name!,
            State = state,
            Cause = cause,
            ExecutionKind = kind,
            CreatedAt = RunFileRead.ReadUtc(manifest.CreatedAt),
            StartedAt = startedAt,
            EndedAt = endedAt,
            Seed = seed,
            AgentCount = agentCount,
            PackId = packId,
            PackVersion = packVersion,
            ContentHash = contentHash,
            PackChanged = packChanged,
            PackChangeCause = packCause,
            LastTick = lastTick,
            SizeBytes = FileLengthOrNull(packagePath),
            PackagePath = packagePath,
            PackageReadable = true,
            SourceDirectory = sourceDirectory,
            HasReport = hasReport,
            Checkpoints = checkpoints,
        };
    }

    private static RunLibraryState StateFromPackage(string packageState, string? runStatus) => packageState switch
    {
        PackageStates.Recoverable => RunLibraryState.Recuperable,
        PackageStates.Live => RunLibraryState.EnCours,
        PackageStates.Sealed => runStatus switch
        {
            RunStatuses.Echoue => RunLibraryState.Echoue,
            RunStatuses.Annule => RunLibraryState.Annule,
            _ => RunLibraryState.Termine,
        },
        _ => RunLibraryState.Illisible,
    };

    private static RunExecutionKind ParseExecutionKind(string? mode) => mode?.ToLowerInvariant() switch
    {
        "continuous" or "viewer" or "visible" => RunExecutionKind.Continuous,
        "bounded" or "headless" or "batch" => RunExecutionKind.Bounded,
        _ => RunExecutionKind.Unknown,
    };

    private (bool Changed, string? Cause) CheckPack(string? packId, string? packVersion, string? contentHash)
    {
        if (_installedPacks is null || string.IsNullOrWhiteSpace(packId))
        {
            return (false, null);
        }

        RunPlanPackRef? match = _installedPacks.FirstOrDefault(pack =>
            string.Equals(pack.Id, packId, StringComparison.Ordinal) &&
            (string.IsNullOrWhiteSpace(packVersion) || string.Equals(pack.Version, packVersion, StringComparison.Ordinal)));
        if (match is null)
        {
            return (true,
                $"pack absent — pack attendu {packId} {packVersion ?? "?"}, empreinte attendue {contentHash ?? "?"}, " +
                "aucun pack installé correspondant.");
        }

        if (!string.IsNullOrWhiteSpace(contentHash) &&
            !string.Equals(contentHash, match.ContentHash, StringComparison.OrdinalIgnoreCase))
        {
            return (true,
                $"pack modifié — pack attendu {packId} {packVersion ?? "?"}, empreinte attendue {contentHash}, " +
                $"empreinte trouvée {match.ContentHash}.");
        }

        return (false, null);
    }

    private void TryReadDirectoryCheckpointIndex(string path, List<RunLibraryCheckpointInfo> checkpoints)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            ReadCheckpointIndex(bytes, checkpoints, Path.GetDirectoryName(Path.GetDirectoryName(path)));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Un index illisible ne masque pas le run : il reste listé sans checkpoints lisibles.
        }
    }

    internal static void ReadCheckpointIndex(
        byte[] bytes,
        List<RunLibraryCheckpointInfo> checkpoints,
        string? checkpointRootOverride)
    {
        using var document = JsonDocument.Parse(bytes);
        JsonElement root = document.RootElement;
        string? directory = checkpointRootOverride ?? RunFileRead.ReadString(root, "checkpointDirectory");
        if (root.TryGetProperty("syne", out var syne) && syne.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in syne.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string? id = RunFileRead.ReadString(item, "checkpointId");
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                long? tick = RunFileRead.ReadLong(item, "tick");
                string? savedAt = RunFileRead.ReadString(item, "savedAtUtc");
                string? origin = null;
                if (RunFileRead.ReadObject(item, "identity") is { } identity)
                {
                    origin = RunFileRead.ReadString(identity, "origin");
                }

                var files = new List<string>();
                if (item.TryGetProperty("files", out var filesElement) && filesElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement file in filesElement.EnumerateArray())
                    {
                        if (file.ValueKind == JsonValueKind.String && file.GetString() is { Length: > 0 } relative)
                        {
                            files.Add(relative);
                        }
                    }
                }

                bool available;
                string? cause;
                if (files.Count == 0)
                {
                    available = false;
                    cause = "aucun fichier de checkpoint référencé";
                }
                else if (string.IsNullOrWhiteSpace(directory))
                {
                    available = false;
                    cause = "répertoire de checkpoints inconnu — disponibilité non prouvée";
                }
                else
                {
                    string? missing = files
                        .Select(relative => Path.Combine(directory!, relative.Replace('/', Path.DirectorySeparatorChar)))
                        .FirstOrDefault(path => !File.Exists(path));
                    available = missing is null;
                    cause = missing is null ? null : $"fichier référencé introuvable : {missing}";
                }

                checkpoints.Add(new RunLibraryCheckpointInfo(
                    id,
                    tick,
                    origin,
                    savedAt,
                    RunFileRead.ReadString(item, "contentHash"),
                    RunFileRead.ReadString(item, "fingerprint"),
                    available,
                    cause));
            }
        }
    }

    private static long? LastTickFromPackageStream(LivexPackageReader reader, string runId)
    {
        string entryName = $"runs/{runId}/data/stream.jsonl";
        long? length = reader.TryGetEntryLength(entryName);
        if (length is null || length > MaxEmbeddedStreamTailBytes)
        {
            return null;
        }

        try
        {
            byte[]? bytes = reader.ReadEntry(entryName);
            if (bytes is null)
            {
                return null;
            }

            string text = System.Text.Encoding.UTF8.GetString(bytes);
            return LastTickFromLines(text);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException)
        {
            return null;
        }
    }

    internal static long? LastTickFromStreamFile(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            long start = Math.Max(0, stream.Length - 64 * 1024);
            stream.Seek(start, SeekOrigin.Begin);
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            string tail = reader.ReadToEnd();
            return LastTickFromLines(tail);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static long? LastTickFromLines(string text)
    {
        string[] lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        for (int index = lines.Length - 1; index >= 0; index--)
        {
            string line = lines[index].Trim();
            if (line.Length == 0)
            {
                continue;
            }

            try
            {
                using var document = JsonDocument.Parse(line);
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    return RunFileRead.ReadLong(document.RootElement, "tick");
                }
            }
            catch (JsonException)
            {
                // Ligne tronquée en tête de lecture : on essaie la précédente.
            }
        }

        return null;
    }

    private static long? FileLengthOrNull(string path)
    {
        try
        {
            return File.Exists(path) ? new FileInfo(path).Length : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static long? DirectoryBytes(string directory)
    {
        try
        {
            return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .Sum(path => new FileInfo(path).Length);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
