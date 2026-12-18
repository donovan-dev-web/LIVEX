// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Lecture de la fiche Run depuis les fichiers réels du run (paquet .livexp ou dossier).

using System.Globalization;
using System.Text;
using System.Text.Json;
using Launcher.Package;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>
/// Construit la fiche d'un run à partir de ses seuls fichiers observables : aucun
/// état n'est fabriqué. Ce qui n'est pas prouvé par un fichier ou la liste fiable
/// des checkpoints du lot 2 reste nul ou marqué en cause.
/// </summary>
public sealed class RunSheetReader
{
    private const int MaxEmbeddedStreamTailBytes = 8 * 1024 * 1024;

    /// <summary>Lit la fiche d'un paquet .livexp ou d'un dossier de run.</summary>
    public RunSheet Read(string sourcePath, string? runId = null, RunSheetReadOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        options ??= new RunSheetReadOptions();
        if (Directory.Exists(sourcePath))
        {
            return ReadFromDirectory(sourcePath, runId, options);
        }

        if (File.Exists(sourcePath))
        {
            return ReadFromPackage(sourcePath, runId, options, null);
        }

        return new RunSheet
        {
            SourcePath = sourcePath,
            PackageReadable = false,
            PackageError = "source introuvable",
            Name = Path.GetFileNameWithoutExtension(sourcePath),
            CheckpointsCause = "source introuvable",
            ReportCause = "source introuvable",
            StreamCause = "source introuvable",
        };
    }

    private RunSheet ReadFromDirectory(string directory, string? runId, RunSheetReadOptions options)
    {
        string? package = FindPackage(directory);
        if (package is not null)
        {
            return ReadFromPackage(package, runId, options, directory);
        }

        string name = Path.GetFileName(directory);
        string configPath = Path.Combine(directory, "launcher-config.json");
        string? configOverlay = File.Exists(configPath) ? File.ReadAllText(configPath) : null;
        var checkpoints = new List<RunSheetCheckpoint>();
        string? checkpointsCause = null;
        string checkpointIndexPath = Path.Combine(directory, "data", "checkpoints.json");
        if (File.Exists(checkpointIndexPath))
        {
            ReadPackageCheckpoints(File.ReadAllBytes(checkpointIndexPath), options, checkpoints, out checkpointsCause);
        }
        else
        {
            checkpointsCause = "index de checkpoints absent (data/checkpoints.json)";
        }

        string streamPath = Path.Combine(directory, "data", "stream.jsonl");
        bool hasStream = File.Exists(streamPath);
        long? streamSize = hasStream ? new FileInfo(streamPath).Length : null;
        long? lastTick = RunLibraryReader.LastTickFromStreamFile(streamPath);
        var logs = new List<RunLogFileInfo>();
        CollectDirectoryLogs(Path.Combine(directory, "logs"), logs);

        return new RunSheet
        {
            SourcePath = directory,
            PackageReadable = false,
            PackageError = "paquet .livexp absent",
            PackagePath = null,
            RunId = name,
            AnalyticalRunId = name,
            ExperimentId = null,
            Name = name,
            Status = null,
            Cause = "paquet .livexp absent — archive non scellée",
            ExecutionKind = RunExecutionKind.Unknown,
            StartedAt = Directory.GetCreationTimeUtc(directory),
            LastTick = lastTick,
            ConfigOverlayPath = File.Exists(configPath) ? configPath : null,
            ConfigOverlayJson = configOverlay,
            Checkpoints = checkpoints,
            CheckpointsCause = checkpointsCause,
            Logs = logs,
            StreamEntryPath = hasStream ? streamPath : null,
            HasStream = hasStream,
            StreamSizeBytes = streamSize,
            StreamCause = hasStream ? null : "flux absent du dossier (data/stream.jsonl)",
            ReportCause = "paquet .livexp absent — rapport non consultable",
            PackChangeCause = null,
        };
    }

    private static string? FindPackage(string directory)
    {
        try
        {
            var packages = Directory.EnumerateFiles(directory, "*.livexp").ToList();
            string preferred = Path.Combine(directory, Path.GetFileName(directory) + ".livexp");
            return packages.FirstOrDefault(path => string.Equals(path, preferred, StringComparison.OrdinalIgnoreCase))
                ?? packages.OrderBy(path => path, StringComparer.Ordinal).FirstOrDefault();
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

    private RunSheet ReadFromPackage(
        string packagePath,
        string? requestedRunId,
        RunSheetReadOptions options,
        string? sourceDirectory)
    {
        PackageManifest manifest;
        RunIndex index;
        PackageWorld? world;
        try
        {
            using var reader = new LivexPackageReader(packagePath);
            manifest = reader.Manifest;
            index = reader.RunIndex;
            world = reader.ReadWorld();
            RunIndexEntry? run = requestedRunId is null
                ? index.Runs.FirstOrDefault()
                : index.Runs.FirstOrDefault(entry => string.Equals(entry.RunId, requestedRunId, StringComparison.Ordinal));
            if (run is null)
            {
                return UnreadableSheet(packagePath, sourceDirectory, manifest, $"run « {requestedRunId ?? "(premier)"} » absent de runs/index.json");
            }

            return ReadPackageRun(reader, packagePath, sourceDirectory, manifest, run, world, options);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or CorruptedPackageException
            or SchemaNotSupportedException
            or UnsafeEntryPathException
            or InvalidDataException)
        {
            return new RunSheet
            {
                SourcePath = packagePath,
                PackageReadable = false,
                PackageError = exception.Message,
                PackagePath = packagePath,
                RunId = requestedRunId ?? string.Empty,
                Name = sourceDirectory is not null ? Path.GetFileName(sourceDirectory) : Path.GetFileNameWithoutExtension(packagePath),
                Cause = $"paquet .livexp illisible : {exception.Message}",
                ReportCause = $"lecture du paquet impossible : {exception.Message}",
                CheckpointsCause = $"lecture du paquet impossible : {exception.Message}",
                StreamCause = $"lecture du paquet impossible : {exception.Message}",
                ConfigOverlayPath = sourceDirectory is not null && File.Exists(Path.Combine(sourceDirectory, "launcher-config.json"))
                    ? Path.Combine(sourceDirectory, "launcher-config.json")
                    : null,
                ConfigOverlayJson = sourceDirectory is not null && File.Exists(Path.Combine(sourceDirectory, "launcher-config.json"))
                    ? File.ReadAllText(Path.Combine(sourceDirectory, "launcher-config.json"))
                    : null,
            };
        }
    }

    private RunSheet UnreadableSheet(string packagePath, string? sourceDirectory, PackageManifest manifest, string cause) => new()
    {
        SourcePath = packagePath,
        PackageReadable = true,
        PackagePath = packagePath,
        PackageState = manifest.State,
        Name = string.IsNullOrWhiteSpace(manifest.Experiment.Title) ? manifest.Experiment.Id : manifest.Experiment.Title,
        Cause = cause,
        ReportCause = cause,
        CheckpointsCause = cause,
        StreamCause = cause,
    };

    private RunSheet ReadPackageRun(
        LivexPackageReader reader,
        string packagePath,
        string? sourceDirectory,
        PackageManifest manifest,
        RunIndexEntry run,
        PackageWorld? world,
        RunSheetReadOptions options)
    {
        string? analyticalRunId = null;
        string? experimentId = manifest.Experiment.Id;
        string? name = null;
        string? status = run.Status;
        string? cause = run.Cause;
        string? mode = null;
        string? simulation = null;
        long? seed = run.Seed;
        int? agentCount = null;
        long? ticksRequested = null;
        DateTimeOffset? startedAt = RunFileRead.ReadUtc(run.StartedAt) ?? RunFileRead.ReadUtc(manifest.CreatedAt);
        DateTimeOffset? endedAt = RunFileRead.ReadUtc(run.EndedAt);
        string? packId = world?.Pack?.Id;
        string? packVersion = world?.Pack?.Version;
        string? contentHash = world?.ContentHash;
        string? resolvedConfigJson = null;
        RunPlan? archivedPlan = null;
        string? overlayJson = null;

        byte[]? runJsonBytes = reader.ReadEntry($"runs/{run.RunId}/run.json");
        if (runJsonBytes is not null)
        {
            using var document = JsonDocument.Parse(runJsonBytes);
            JsonElement root = document.RootElement;
            experimentId = RunFileRead.ReadString(root, "experimentId") ?? experimentId;
            analyticalRunId = RunFileRead.ReadString(root, "analyticsRunId") ?? analyticalRunId;
            status = RunFileRead.ReadString(root, "status") ?? status;
            cause = RunFileRead.ReadString(root, "cause") ?? cause;
            mode = RunFileRead.ReadString(root, "mode");
            simulation = RunFileRead.ReadString(root, "simulation");
            seed = RunFileRead.ReadLong(root, "seed") ?? seed;
            agentCount = RunFileRead.ReadInt(root, "agentCount");
            ticksRequested = RunFileRead.ReadLong(root, "ticksRequested");
            startedAt = RunFileRead.ReadUtc(RunFileRead.ReadString(root, "startedAt")) ?? startedAt;
            endedAt = RunFileRead.ReadUtc(RunFileRead.ReadString(root, "endedAt")) ?? endedAt;
        }

        string? resolvedEntry = $"runs/{run.RunId}/config.resolved.json";
        byte[]? configBytes = reader.ReadEntry(resolvedEntry);
        if (configBytes is not null)
        {
            resolvedConfigJson = Encoding.UTF8.GetString(configBytes);
            try
            {
                using var document = JsonDocument.Parse(resolvedConfigJson);
                JsonElement root = document.RootElement;
                if (RunFileRead.ReadObject(root, "runPlan") is { } planElement)
                {
                    archivedPlan = JsonSerializer.Deserialize<RunPlan>(planElement.GetRawText(), ContractJson.Options);
                    name = archivedPlan?.Identity.Name;
                    simulation ??= null;
                }
            }
            catch (JsonException)
            {
                // Configuration illisible : la fiche garde le texte brut, sans fabriquer de plan.
            }
        }

        if (archivedPlan is not null)
        {
            seed ??= archivedPlan.Population.Seed;
            agentCount ??= archivedPlan.Population.AgentCount;
            packId ??= archivedPlan.World.PackId;
            packVersion ??= archivedPlan.World.PackVersion;
            contentHash ??= archivedPlan.World.ContentHash;
            mode ??= archivedPlan.Execution.Kind;
            if (ticksRequested is null && archivedPlan.Execution.Kind == RunPlanExecutionKinds.Bounded)
            {
                ticksRequested = archivedPlan.Execution.TicksPerRun;
            }

            overlayJson = archivedPlan.ConfigOverlay?.GetRawText();
        }

        var checkpoints = new List<RunSheetCheckpoint>();
        string? checkpointsCause = null;
        byte[]? checkpointBytes = reader.ReadEntry($"runs/{run.RunId}/data/checkpoints.json");
        if (checkpointBytes is not null)
        {
            ReadPackageCheckpoints(checkpointBytes, options, checkpoints, out checkpointsCause);
        }
        else
        {
            checkpointsCause = "index de checkpoints absent (runs/" + run.RunId + "/data/checkpoints.json)";
        }

        ApplyLiveCheckpoints(options.LiveCheckpoints, run.RunId, analyticalRunId, checkpoints, ref checkpointsCause);

        long? lastTick = checkpoints
            .Where(checkpoint => checkpoint.Tick is not null)
            .Select(checkpoint => checkpoint.Tick!.Value)
            .DefaultIfEmpty(long.MinValue)
            .Max();
        if (lastTick == long.MinValue)
        {
            lastTick = null;
        }

        if (lastTick is null && ticksRequested is > 0 && string.Equals(status, RunStatuses.Termine, StringComparison.Ordinal))
        {
            lastTick = ticksRequested.Value - 1;
        }

        string streamEntry = $"runs/{run.RunId}/data/stream.jsonl";
        long? streamLength = reader.TryGetEntryLength(streamEntry);
        bool hasStream = streamLength is not null;
        string? streamCause = hasStream ? null : $"flux absent du paquet ({streamEntry})";
        if (hasStream && streamLength <= MaxEmbeddedStreamTailBytes)
        {
            try
            {
                byte[]? streamBytes = reader.ReadEntry(streamEntry);
                if (streamBytes is not null)
                {
                    long? streamLastTick = RunLibraryReader.LastTickFromLines(Encoding.UTF8.GetString(streamBytes));
                    if (streamLastTick is not null)
                    {
                        lastTick = lastTick is null ? streamLastTick : Math.Max(lastTick.Value, streamLastTick.Value);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException)
            {
                streamCause = $"flux illisible dans le paquet : {exception.Message}";
            }
        }

        string? reportMarkdown = null;
        string? reportEntry = null;
        bool hasReport = false;
        string? reportCause;
        byte[]? reportBytes = reader.ReadEntry(PackageConstants.EmergenceReportEntry);
        if (reportBytes is null)
        {
            reportCause = status switch
            {
                RunStatuses.Annule => "rapport d'émergence absent — run arrêté (statut Annule), aucun rapport produit ; entrée analysis/emergence_report.md absente du paquet",
                RunStatuses.Echoue => "rapport d'émergence absent — run échoué, aucun rapport produit ; entrée analysis/emergence_report.md absente du paquet",
                _ => "rapport d'émergence absent du paquet (analysis/emergence_report.md) — ECHOS n'a pas produit de rapport pour ce run",
            };
        }
        else
        {
            hasReport = true;
            reportEntry = PackageConstants.EmergenceReportEntry;
            reportMarkdown = Encoding.UTF8.GetString(reportBytes);
            reportCause = null;
        }

        var logs = new List<RunLogFileInfo>();
        foreach (string entryName in reader.ListRunLogEntries())
        {
            string prefix = $"runs/{run.RunId}/logs/";
            if (entryName.StartsWith(prefix, StringComparison.Ordinal))
            {
                logs.Add(new RunLogFileInfo(
                    entryName[prefix.Length..],
                    entryName,
                    reader.TryGetEntryLength(entryName)));
            }
        }

        string? configOverlayPath = null;
        if (sourceDirectory is not null)
        {
            string path = Path.Combine(sourceDirectory, "launcher-config.json");
            if (File.Exists(path))
            {
                configOverlayPath = path;
                overlayJson ??= File.ReadAllText(path);
            }
        }

        (bool packChanged, string? packCause) = CheckPack(options.InstalledPacks, packId, packVersion, contentHash);
        RunExecutionKind kind = ParseExecutionKind(mode, archivedPlan);
        if (packChanged)
        {
            cause = string.IsNullOrWhiteSpace(cause) ? packCause : $"{cause} ; {packCause}";
        }

        return new RunSheet
        {
            SourcePath = sourceDirectory ?? packagePath,
            PackageReadable = true,
            PackagePath = packagePath,
            PackageState = manifest.State,
            RunId = run.RunId,
            AnalyticalRunId = analyticalRunId,
            ExperimentId = experimentId,
            Name = string.IsNullOrWhiteSpace(name) ? manifest.Experiment.Title : name!,
            Status = status,
            Cause = cause,
            ExecutionKind = kind,
            ExecutionKindValue = mode,
            StartedAt = startedAt,
            EndedAt = endedAt,
            Seed = seed,
            AgentCount = agentCount,
            TicksRequested = ticksRequested,
            LastTick = lastTick,
            Simulation = simulation,
            PackId = packId,
            PackVersion = packVersion,
            ContentHash = contentHash,
            PackChanged = packChanged,
            PackChangeCause = packCause,
            StreamEntryPath = hasStream ? streamEntry : null,
            HasStream = hasStream,
            StreamSizeBytes = streamLength,
            StreamCause = streamCause,
            ReportEntryPath = reportEntry,
            HasReport = hasReport,
            ReportMarkdown = reportMarkdown,
            ReportCause = reportCause,
            ResolvedConfigEntry = resolvedConfigJson is null ? null : resolvedEntry,
            ResolvedConfigJson = resolvedConfigJson,
            ArchivedRunPlan = archivedPlan,
            ConfigOverlayPath = configOverlayPath,
            ConfigOverlayJson = overlayJson,
            Checkpoints = checkpoints,
            CheckpointsCause = checkpointsCause,
            LiveSaveStatus = options.LiveCheckpoints?.SaveStatus,
            LiveLastAutomaticSave = options.LiveCheckpoints?.LastAutomaticSave,
            Logs = logs,
        };
    }

    private static RunExecutionKind ParseExecutionKind(string? mode, RunPlan? plan) => mode?.ToLowerInvariant() switch
    {
        "continuous" or "viewer" or "visible" => RunExecutionKind.Continuous,
        "bounded" or "headless" or "batch" => RunExecutionKind.Bounded,
        _ => plan?.Execution.Kind switch
        {
            RunPlanExecutionKinds.Continuous => RunExecutionKind.Continuous,
            RunPlanExecutionKinds.Bounded => RunExecutionKind.Bounded,
            _ => RunExecutionKind.Unknown,
        },
    };

    private static void ReadPackageCheckpoints(
        byte[] bytes,
        RunSheetReadOptions options,
        List<RunSheetCheckpoint> checkpoints,
        out string? cause)
    {
        cause = null;
        string? directory = options.CheckpointsRoot;
        try
        {
            using var document = JsonDocument.Parse(bytes);
            JsonElement root = document.RootElement;
            directory ??= RunFileRead.ReadString(root, "checkpointDirectory");
            if (!root.TryGetProperty("syne", out var syne) || syne.ValueKind != JsonValueKind.Array)
            {
                cause = "index de checkpoints sans entrée syne";
                return;
            }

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
                string? failure;
                if (files.Count == 0)
                {
                    available = false;
                    failure = "aucun fichier de checkpoint référencé";
                }
                else if (string.IsNullOrWhiteSpace(directory))
                {
                    available = false;
                    failure = "répertoire de checkpoints inconnu — disponibilité non prouvée";
                }
                else
                {
                    string? missing = files
                        .Select(relative => Path.Combine(directory!, relative.Replace('/', Path.DirectorySeparatorChar)))
                        .FirstOrDefault(path => !File.Exists(path));
                    available = missing is null;
                    failure = missing is null ? null : $"fichier référencé introuvable : {missing}";
                }

                checkpoints.Add(new RunSheetCheckpoint
                {
                    CheckpointId = id,
                    Tick = RunFileRead.ReadLong(item, "tick"),
                    SavedAtUtc = RunFileRead.ReadString(item, "savedAtUtc"),
                    Origin = RunFileRead.ReadObject(item, "identity") is { } identity ? RunFileRead.ReadString(identity, "origin") : null,
                    ContentHash = RunFileRead.ReadString(item, "contentHash"),
                    Fingerprint = RunFileRead.ReadString(item, "fingerprint"),
                    State = available ? RunSheetCheckpointState.Written : RunSheetCheckpointState.Absent,
                    Cause = failure,
                    Files = files,
                });
            }

            if (checkpoints.Count == 0)
            {
                cause = "aucun checkpoint dans l'index";
            }
        }
        catch (JsonException exception)
        {
            cause = $"index de checkpoints illisible : {exception.Message}";
        }
    }

    private static void ApplyLiveCheckpoints(
        RunCheckpointList? live,
        string runId,
        string? analyticalRunId,
        List<RunSheetCheckpoint> checkpoints,
        ref string? cause)
    {
        if (live is null)
        {
            return;
        }

        bool Matches(string? candidate) =>
            string.IsNullOrWhiteSpace(candidate) ||
            string.Equals(candidate, runId, StringComparison.Ordinal) ||
            (!string.IsNullOrWhiteSpace(analyticalRunId) && string.Equals(candidate, analyticalRunId, StringComparison.Ordinal));

        foreach (RunCheckpointSummary listed in live.Checkpoints)
        {
            if (!Matches(listed.RunId))
            {
                continue;
            }

            int index = checkpoints.FindIndex(existing => string.Equals(existing.CheckpointId, listed.CheckpointId, StringComparison.Ordinal));
            RunSheetCheckpoint mapped = new()
            {
                CheckpointId = listed.CheckpointId,
                Tick = listed.Tick,
                SavedAtUtc = listed.SavedAtUtc,
                Origin = listed.Origin,
                ContentHash = listed.ContentHash,
                Fingerprint = listed.Fingerprint,
                State = listed.Complete ? RunSheetCheckpointState.Written : RunSheetCheckpointState.Failed,
                Cause = listed.Complete ? null : listed.Error ?? "snapshot incomplet",
                Files = index >= 0 ? checkpoints[index].Files : [],
            };
            if (index >= 0)
            {
                checkpoints[index] = mapped;
            }
            else
            {
                checkpoints.Add(mapped);
            }

            cause = null;
        }

        ApplyLiveCheckpointStatus(live, runId, analyticalRunId, checkpoints, ref cause);
    }

    private static void ApplyLiveCheckpointStatus(
        RunCheckpointList live,
        string runId,
        string? analyticalRunId,
        List<RunSheetCheckpoint> checkpoints,
        ref string? cause)
    {
        RunCheckpointSaveStatus? status = live.SaveStatus;
        if (status is null || string.IsNullOrWhiteSpace(status.CheckpointId))
        {
            return;
        }

        int index = checkpoints.FindIndex(existing => string.Equals(existing.CheckpointId, status.CheckpointId, StringComparison.Ordinal));
        RunSheetCheckpointState mapped = status.State.ToLowerInvariant() switch
        {
            "queued" or "running" => RunSheetCheckpointState.Queued,
            "succeeded" => RunSheetCheckpointState.Written,
            "failed" => RunSheetCheckpointState.Failed,
            _ => RunSheetCheckpointState.Queued,
        };
        if (index >= 0)
        {
            RunSheetCheckpoint existing = checkpoints[index];
            checkpoints[index] = new RunSheetCheckpoint
            {
                CheckpointId = existing.CheckpointId,
                Tick = existing.Tick ?? status.Tick,
                SavedAtUtc = existing.SavedAtUtc ?? status.UpdatedAtUtc,
                Origin = existing.Origin,
                ContentHash = existing.ContentHash,
                Fingerprint = existing.Fingerprint,
                State = mapped,
                Cause = mapped == RunSheetCheckpointState.Failed ? status.Error ?? "sauvegarde échouée" : null,
                Files = existing.Files,
            };
        }
        else
        {
            checkpoints.Add(new RunSheetCheckpoint
            {
                CheckpointId = status.CheckpointId,
                Tick = status.Tick,
                SavedAtUtc = status.UpdatedAtUtc,
                Origin = "manual",
                State = mapped,
                Cause = mapped == RunSheetCheckpointState.Failed ? status.Error ?? "sauvegarde échouée" : null,
            });
        }

        cause = null;
    }

    private static void CollectDirectoryLogs(string logsDirectory, List<RunLogFileInfo> logs)
    {
        if (!Directory.Exists(logsDirectory))
        {
            return;
        }

        try
        {
            foreach (string file in Directory.EnumerateFiles(logsDirectory).OrderBy(path => path, StringComparer.Ordinal))
            {
                logs.Add(new RunLogFileInfo(Path.GetFileName(file), file, new FileInfo(file).Length));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Un dossier de journaux illisible laisse simplement la liste vide, sans masquer le run.
        }
    }

    private static (bool Changed, string? Cause) CheckPack(
        IReadOnlyCollection<RunPlanPackRef>? installedPacks,
        string? packId,
        string? packVersion,
        string? contentHash)
    {
        if (installedPacks is null || string.IsNullOrWhiteSpace(packId))
        {
            return (false, null);
        }

        RunPlanPackRef? match = installedPacks.FirstOrDefault(pack =>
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
}
