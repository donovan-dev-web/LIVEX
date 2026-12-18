// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Lecture de l'analyse d'un run depuis son archive .livexp ou son dossier : flux stream.jsonl, journaux et rapport.

using System.Text;
using System.Text.Json;
using Launcher.Package;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Application.RunLibrary;

/// <summary>
/// Construit l'analyse d'un run à partir de ce que l'archive contient réellement :
/// <c>runs/&lt;run&gt;/data/stream.jsonl</c>, ses journaux et le rapport d'émergence
/// s'il existe. Aucune ingestion, aucun appel à ECHOS, aucun calcul scientifique :
/// les valeurs publiées sont lues et comptées telles quelles.
/// </summary>
public sealed class RunAnalysisReader
{
    private const int MaxValueTextLength = 160;

    /// <summary>Lit l'analyse d'un paquet .livexp ou d'un dossier de run.</summary>
    public RunAnalysis Read(string sourcePath, string? runId = null, RunAnalysisReadOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        options ??= new RunAnalysisReadOptions();
        RunSheet sheet = options.Sheet ?? new RunSheetReader().Read(sourcePath, runId);
        string analysisRunId = string.IsNullOrWhiteSpace(sheet.RunId) ? runId ?? string.Empty : sheet.RunId;
        string name = string.IsNullOrWhiteSpace(sheet.Name) ? analysisRunId : sheet.Name;
        bool packageMode = sheet.PackageReadable
            && !string.IsNullOrWhiteSpace(sheet.PackagePath)
            && !string.IsNullOrWhiteSpace(sheet.RunId);
        string sourceKind = packageMode
            ? "paquet .livexp"
            : Directory.Exists(sourcePath) || Directory.Exists(sheet.SourcePath) ? "dossier de run" : "source illisible";
        RunAnalysisSource source = ReadSource(sheet, sourcePath, analysisRunId, packageMode, options);
        var accumulator = new AnalysisAccumulator(options);
        string? streamCause = source.StreamCause;
        if (source.Stream is not null)
        {
            try
            {
                using (source.Stream)
                {
                    accumulator.ReadStream(source.Stream);
                }

                streamCause = accumulator.DescribeStreamIssue();
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                streamCause = $"lecture du flux impossible : {exception.Message}";
            }
        }

        return new RunAnalysis
        {
            SourcePath = packageMode ? sheet.PackagePath! : sheet.SourcePath,
            SourceKind = sourceKind,
            RunId = analysisRunId,
            Name = name,
            StreamLocation = source.StreamLocation,
            StreamPresent = source.StreamPresent,
            StreamSizeBytes = source.StreamSizeBytes,
            StreamCause = streamCause,
            FrameCount = accumulator.FrameCount,
            SnapshotCount = accumulator.SnapshotCount,
            TickSummaryCount = accumulator.TickSummaryCount,
            EventCount = accumulator.EventCount,
            WorldEventsCount = accumulator.WorldEventsCount,
            MalformedLineCount = accumulator.MalformedLineCount,
            IncompleteLineCount = accumulator.IncompleteLineCount,
            FirstTick = accumulator.FirstTick,
            LastTick = accumulator.LastTick,
            StreamRunId = accumulator.StreamRunId,
            StreamSeed = accumulator.StreamSeed,
            EngineVersion = accumulator.EngineVersion,
            Points = accumulator.BuildPoints(),
            PointsSampled = accumulator.PointsSampled,
            PointsStride = accumulator.PointsStride,
            TotalSnapshotCount = accumulator.SnapshotCount,
            Events = accumulator.BuildEvents(),
            EventsLimited = accumulator.EventsLimited,
            TotalNotableEvents = accumulator.TotalNotableEvents,
            Agents = accumulator.BuildAgents(options.MaxAgents),
            AgentsTick = accumulator.AgentsTick,
            Causes = accumulator.BuildCauses(),
            Logs = source.Logs,
            LogsCause = source.LogsCause,
            ReportPresent = sheet.HasReport,
            ReportEntryPath = sheet.ReportEntryPath,
            ReportText = sheet.ReportMarkdown,
            ReportCause = sheet.ReportCause,
        };
    }

    private static RunAnalysisSource ReadSource(
        RunSheet sheet,
        string sourcePath,
        string runId,
        bool packageMode,
        RunAnalysisReadOptions options)
    {
        var logs = new List<RunAnalysisLog>();
        Stream? stream = null;
        string? streamLocation = null;
        bool streamPresent = false;
        long? streamSize = null;
        string? streamCause = null;
        string? logsCause = null;

        if (packageMode)
        {
            string streamEntry = $"runs/{runId}/data/stream.jsonl";
            LivexPackageReader? package = null;
            bool transferred = false;
            try
            {
                package = new LivexPackageReader(sheet.PackagePath!);
                long? length = package.TryGetEntryLength(streamEntry);
                streamLocation = streamEntry;
                streamSize = length;
                streamPresent = length is not null;
                if (streamPresent)
                {
                    stream = package.OpenEntryStream(streamEntry);
                    if (stream is null)
                    {
                        streamPresent = false;
                        streamCause = $"flux absent du paquet ({streamEntry})";
                    }
                }
                else
                {
                    streamCause = sheet.StreamCause ?? $"flux absent du paquet ({streamEntry})";
                }

                foreach (RunLogFileInfo log in sheet.Logs)
                {
                    logs.Add(ReadPackageLog(package, log, options));
                }

                if (stream is not null)
                {
                    // Le flux emporte le paquet : il reste lisible jusqu'à sa fermeture par l'appelant.
                    stream = new PackageOwnedStream(stream, package);
                    package = null;
                    transferred = true;
                }
            }
            catch (Exception exception) when (exception is IOException
                or UnauthorizedAccessException
                or CorruptedPackageException
                or SchemaNotSupportedException
                or UnsafeEntryPathException
                or InvalidDataException)
            {
                streamCause = $"lecture du paquet impossible : {exception.Message}";
            }
            finally
            {
                if (!transferred)
                {
                    stream?.Dispose();
                    stream = null;
                    package?.Dispose();
                }
            }

            logsCause = logs.Count == 0
                ? $"aucun journal de run présent dans le paquet (runs/{runId}/logs)"
                : null;
        }
        else
        {
            string directory = Directory.Exists(sourcePath) ? sourcePath : sheet.SourcePath;
            if (Directory.Exists(directory))
            {
                string streamPath = Path.Combine(directory, "data", "stream.jsonl");
                streamLocation = streamPath;
                try
                {
                    if (File.Exists(streamPath))
                    {
                        streamPresent = true;
                        streamSize = new FileInfo(streamPath).Length;
                        stream = new FileStream(streamPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 81920, FileOptions.SequentialScan);
                    }
                    else
                    {
                        streamCause = sheet.StreamCause ?? "flux absent du dossier (data/stream.jsonl)";
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    streamCause = $"lecture du flux impossible : {exception.Message}";
                }

                foreach (RunLogFileInfo log in sheet.Logs)
                {
                    logs.Add(ReadFileLog(log, options));
                }

                logsCause = logs.Count == 0
                    ? "aucun journal de run présent dans le dossier (logs)"
                    : null;
            }
            else
            {
                streamCause = !string.IsNullOrWhiteSpace(sheet.Cause)
                    ? sheet.Cause
                    : !string.IsNullOrWhiteSpace(sheet.PackageError)
                        ? $"paquet .livexp illisible : {sheet.PackageError}"
                        : sheet.StreamCause ?? "source illisible";
                logsCause = sheet.Cause ?? "source illisible";
            }
        }

        return new RunAnalysisSource(stream, streamLocation, streamPresent, streamSize, streamCause, logs, logsCause);
    }

    private static RunAnalysisLog ReadPackageLog(LivexPackageReader package, RunLogFileInfo log, RunAnalysisReadOptions options)
    {
        try
        {
            using Stream? stream = package.OpenEntryStream(log.Location);
            if (stream is null)
            {
                return new RunAnalysisLog(log.Name, log.Location, log.SizeBytes, 0, [], "journal absent du paquet");
            }

            return ReadLog(log, stream, options);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or CorruptedPackageException
            or InvalidDataException
            or NotSupportedException)
        {
            return new RunAnalysisLog(log.Name, log.Location, log.SizeBytes, 0, [], $"journal illisible : {exception.Message}");
        }
    }

    private static RunAnalysisLog ReadFileLog(RunLogFileInfo log, RunAnalysisReadOptions options)
    {
        try
        {
            if (!File.Exists(log.Location))
            {
                return new RunAnalysisLog(log.Name, log.Location, log.SizeBytes, 0, [], "journal introuvable sur disque");
            }

            using var stream = new FileStream(log.Location, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 81920, FileOptions.SequentialScan);
            return ReadLog(log, stream, options);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new RunAnalysisLog(log.Name, log.Location, log.SizeBytes, 0, [], $"journal illisible : {exception.Message}");
        }
    }

    private static RunAnalysisLog ReadLog(RunLogFileInfo log, Stream stream, RunAnalysisReadOptions options)
    {
        int maxLines = Math.Max(0, options.MaxLogLines);
        int maxBytes = Math.Max(1, options.MaxLogBytes);
        var tail = new Queue<string>(Math.Max(1, maxLines));
        int lineCount = 0;
        long bytes = 0;
        string? cause = null;
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 4096, leaveOpen: true);
        while (reader.ReadLine() is { } line)
        {
            lineCount++;
            bytes += Encoding.UTF8.GetByteCount(line) + 1;
            if (maxLines > 0)
            {
                tail.Enqueue(line);
                while (tail.Count > maxLines)
                {
                    tail.Dequeue();
                }
            }

            if (bytes >= maxBytes)
            {
                cause = $"journal tronqué : lecture arrêtée à {maxBytes} octets";
                break;
            }
        }

        return new RunAnalysisLog(log.Name, log.Location, log.SizeBytes, lineCount, tail.ToList(), cause);
    }

    private sealed record RunAnalysisSource(
        Stream? Stream,
        string? StreamLocation,
        bool StreamPresent,
        long? StreamSizeBytes,
        string? StreamCause,
        IReadOnlyList<RunAnalysisLog> Logs,
        string? LogsCause);

    /// <summary>Flux d'une entrée du paquet qui libère le paquet avec lui-même.</summary>
    private sealed class PackageOwnedStream(Stream inner, IDisposable owner) : Stream
    {
        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => inner.CanSeek;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override void Flush() => inner.Flush();

        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
                owner.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    private sealed class CauseState
    {
        public int Occurrences { get; set; }

        public long FirstTick { get; set; }

        public long LastTick { get; set; }
    }

    private sealed class AgentState
    {
        public string Id { get; init; } = string.Empty;

        public long FirstTick { get; init; }

        public long LastTick { get; set; }

        public string? Species { get; set; }

        public double? Energy { get; set; }

        public double? Hunger { get; set; }

        public double? Thirst { get; set; }

        public double? Fatigue { get; set; }

        public string? CurrentAction { get; set; }

        public string? CurrentIntention { get; set; }
    }

    private sealed class AnalysisAccumulator
    {
        private readonly RunAnalysisReadOptions _options;
        private readonly List<(long Ordinal, RunAnalysisPoint Point)> _sampledPoints = [];
        private readonly List<RunAnalysisEvent> _events = [];
        private readonly Dictionary<string, AgentState> _agents = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Origin, string Label, string? Outcome, string? Cause), CauseState> _causes = new();
        private long _snapshotOrdinal;
        private long _stride = 1;
        private RunAnalysisPoint? _firstPoint;
        private RunAnalysisPoint? _lastPoint;

        public AnalysisAccumulator(RunAnalysisReadOptions options)
        {
            _options = options;
        }

        public long FrameCount { get; private set; }

        public int SnapshotCount { get; private set; }

        public int TickSummaryCount { get; private set; }

        public int EventCount { get; private set; }

        public int WorldEventsCount { get; private set; }

        public int MalformedLineCount { get; private set; }

        public int IncompleteLineCount { get; private set; }

        public long? FirstTick { get; private set; }

        public long? LastTick { get; private set; }

        public string? StreamRunId { get; private set; }

        public long? StreamSeed { get; private set; }

        public string? EngineVersion { get; private set; }

        public long? AgentsTick { get; private set; }

        public bool PointsSampled => _stride > 1;

        public long PointsStride => _stride;

        public int TotalNotableEvents { get; private set; }

        public bool EventsLimited { get; private set; }

        public void ReadStream(Stream stream)
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 65536);
            int pendingFailed = 0;
            while (reader.ReadLine() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (!TryProcessLine(line))
                {
                    pendingFailed++;
                    continue;
                }

                if (pendingFailed > 0)
                {
                    MalformedLineCount += pendingFailed;
                    pendingFailed = 0;
                }
            }

            if (pendingFailed > 0)
            {
                // La dernière ligne non vide illisible est une ligne tronquée : flux incomplet.
                IncompleteLineCount = 1;
                MalformedLineCount += pendingFailed - 1;
            }
        }

        public string? DescribeStreamIssue()
        {
            if (FrameCount == 0)
            {
                return IncompleteLineCount > 0 || MalformedLineCount > 0
                    ? "flux vide ou illisible : aucune trame exploitable"
                    : "flux vide : aucune trame publiée";
            }

            var issues = new List<string>();
            if (IncompleteLineCount > 0)
            {
                issues.Add("flux incomplet : la dernière ligne est illisible ou tronquée");
            }

            if (MalformedLineCount > 0)
            {
                issues.Add($"{MalformedLineCount} ligne(s) illisible(s) ignorée(s) dans le flux");
            }

            if (SnapshotCount == 0)
            {
                issues.Add("aucun instantané (snapshot) dans le flux");
            }

            return issues.Count == 0 ? null : string.Join(" ; ", issues);
        }

        public IReadOnlyList<RunAnalysisPoint> BuildPoints()
        {
            var points = _sampledPoints.OrderBy(item => item.Ordinal).Select(item => item.Point).ToList();
            if (_firstPoint is not null && (points.Count == 0 || !ReferenceEquals(points[0], _firstPoint)))
            {
                points.Insert(0, _firstPoint);
            }

            if (_lastPoint is not null && (points.Count == 0 || !ReferenceEquals(points[^1], _lastPoint)))
            {
                if (points.Count > 0 && points[^1].Tick == _lastPoint.Tick)
                {
                    points[^1] = _lastPoint;
                }
                else
                {
                    points.Add(_lastPoint);
                }
            }

            return points;
        }

        public IReadOnlyList<RunAnalysisEvent> BuildEvents() => _events.ToList();

        public IReadOnlyList<RunAnalysisAgent> BuildAgents(int maxAgents)
        {
            IEnumerable<AgentState> ordered = _agents.Values
                .OrderBy(agent => long.TryParse(agent.Id, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long numeric) ? numeric : long.MaxValue)
                .ThenBy(agent => agent.Id, StringComparer.Ordinal);
            if (maxAgents > 0)
            {
                ordered = ordered.Take(maxAgents);
            }

            return ordered
                .Select(agent => new RunAnalysisAgent(
                    agent.Id,
                    agent.FirstTick,
                    agent.LastTick,
                    agent.Species,
                    agent.Energy,
                    agent.Hunger,
                    agent.Thirst,
                    agent.Fatigue,
                    agent.CurrentAction,
                    agent.CurrentIntention))
                .ToList();
        }

        public IReadOnlyList<RunAnalysisCause> BuildCauses() =>
            _causes
                .OrderByDescending(pair => pair.Value.Occurrences)
                .ThenBy(pair => pair.Key.Origin, StringComparer.Ordinal)
                .ThenBy(pair => pair.Key.Label, StringComparer.Ordinal)
                .ThenBy(pair => pair.Key.Outcome, StringComparer.Ordinal)
                .ThenBy(pair => pair.Key.Cause, StringComparer.Ordinal)
                .Select(pair => new RunAnalysisCause(
                    pair.Key.Origin,
                    pair.Key.Label,
                    pair.Key.Outcome,
                    pair.Key.Cause,
                    pair.Value.Occurrences,
                    pair.Value.FirstTick,
                    pair.Value.LastTick))
                .ToList();

        private bool TryProcessLine(string line)
        {
            try
            {
                using var document = JsonDocument.Parse(line);
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                FrameCount++;
                string? type = RunFileRead.ReadString(root, "type") ?? RunFileRead.ReadString(root, "kind");
                if (type is null)
                {
                    return true;
                }

                switch (type)
                {
                    case "snapshot":
                        ProcessSnapshot(root);
                        return true;
                    case "tick_summary":
                        TickSummaryCount++;
                        TrackTick(RunFileRead.ReadLong(root, "tick"));
                        return true;
                    case "world_initialized":
                        StreamRunId ??= RunFileRead.ReadString(root, "runId");
                        EngineVersion ??= RunFileRead.ReadString(root, "engineVersion");
                        StreamSeed ??= RunFileRead.ReadLong(root, "seed");
                        TrackTick(RunFileRead.ReadLong(root, "tick"));
                        return true;
                    case "world.events":
                        WorldEventsCount++;
                        TrackTick(RunFileRead.ReadLong(root, "tick"));
                        return true;
                    default:
                        ProcessEvent(root, type);
                        return true;
                }
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private void ProcessSnapshot(JsonElement root)
        {
            long? tick = RunFileRead.ReadLong(root, "tick");
            if (tick is null)
            {
                return;
            }

            SnapshotCount++;
            TrackTick(tick.Value);
            StreamRunId ??= RunFileRead.ReadString(root, "runId");
            EngineVersion ??= RunFileRead.ReadString(root, "engineVersion");
            StreamSeed ??= RunFileRead.ReadLong(root, "seed");
            int? aliveCount = RunFileRead.ReadInt(root, "aliveCount");
            int? agentCount = null;
            int? actionCount = null;

            if (root.TryGetProperty("agents", out JsonElement agents) && agents.ValueKind == JsonValueKind.Array)
            {
                agentCount = agents.GetArrayLength();
                foreach (JsonElement agent in agents.EnumerateArray())
                {
                    if (agent.ValueKind == JsonValueKind.Object)
                    {
                        UpdateAgent(agent, tick.Value);
                    }
                }

                AgentsTick = tick.Value;
            }

            if (root.TryGetProperty("actions", out JsonElement actions) && actions.ValueKind == JsonValueKind.Array)
            {
                actionCount = actions.GetArrayLength();
                foreach (JsonElement action in actions.EnumerateArray())
                {
                    if (action.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    string? label = RunFileRead.ReadString(action, "action");
                    if (string.IsNullOrWhiteSpace(label))
                    {
                        continue;
                    }

                    RegisterCause(
                        "Action (snapshot)",
                        label!,
                        RunFileRead.ReadString(action, "outcome"),
                        RunFileRead.ReadString(action, "cause"),
                        tick.Value);
                }
            }

            var point = new RunAnalysisPoint(
                tick.Value,
                aliveCount,
                agentCount,
                actionCount,
                RunFileRead.ReadDouble(root, "simulatedTimeSeconds"));
            AddPoint(point);
        }

        private void UpdateAgent(JsonElement agent, long tick)
        {
            string? id = ReadId(agent, "id");
            if (string.IsNullOrWhiteSpace(id))
            {
                return;
            }

            if (!_agents.TryGetValue(id!, out AgentState? state))
            {
                state = new AgentState { Id = id!, FirstTick = tick };
                _agents[id!] = state;
            }

            state.LastTick = tick;
            state.Species = RunFileRead.ReadString(agent, "species") ?? state.Species;
            state.Energy = RunFileRead.ReadDouble(agent, "energy") ?? state.Energy;
            state.Hunger = RunFileRead.ReadDouble(agent, "hunger") ?? state.Hunger;
            state.Thirst = RunFileRead.ReadDouble(agent, "thirst") ?? state.Thirst;
            state.Fatigue = RunFileRead.ReadDouble(agent, "fatigue") ?? state.Fatigue;
            state.CurrentAction = RunFileRead.ReadString(agent, "currentAction") ?? state.CurrentAction;
            state.CurrentIntention = RunFileRead.ReadString(agent, "currentIntention") ?? state.CurrentIntention;
        }

        private void AddPoint(RunAnalysisPoint point)
        {
            _snapshotOrdinal++;
            _firstPoint ??= point;
            _lastPoint = point;
            int maxPoints = Math.Max(1, _options.MaxPoints);
            if (_stride == 1 || _snapshotOrdinal % _stride == 0)
            {
                _sampledPoints.Add((_snapshotOrdinal, point));
            }

            if (_sampledPoints.Count > maxPoints)
            {
                long next = (long)Math.Ceiling((double)_snapshotOrdinal / maxPoints);
                _stride = Math.Max(_stride + 1, next);
                _sampledPoints.RemoveAll(item => item.Ordinal % _stride != 0);
                if (_sampledPoints.Count == 0)
                {
                    _sampledPoints.Add((_snapshotOrdinal, point));
                }
            }
        }

        private void ProcessEvent(JsonElement root, string type)
        {
            EventCount++;
            long? tick = RunFileRead.ReadLong(root, "tick");
            if (tick is not null)
            {
                TrackTick(tick.Value);
            }

            string? agentId = ReadId(root, "agentId");
            string? targetId = ReadId(root, "targetId");
            string? action = RunFileRead.ReadString(root, "action");
            string? cause = RunFileRead.ReadString(root, "cause");
            string? outcome = null;
            string? valueText = null;
            if (root.TryGetProperty("value", out JsonElement value) && value.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null))
            {
                if (value.ValueKind == JsonValueKind.Object)
                {
                    outcome = RunFileRead.ReadString(value, "outcome")
                        ?? RunFileRead.ReadString(value, "result")
                        ?? RunFileRead.ReadString(value, "kind");
                }

                string raw = value.GetRawText();
                valueText = raw.Length <= MaxValueTextLength ? raw : raw[..MaxValueTextLength] + "…";
            }

            if (tick is null)
            {
                return;
            }

            if (IsNotable(type, outcome, cause))
            {
                TotalNotableEvents++;
                if (_events.Count < Math.Max(0, _options.MaxEvents))
                {
                    _events.Add(new RunAnalysisEvent(tick.Value, type, agentId, targetId, action, cause, outcome, valueText));
                }
                else
                {
                    EventsLimited = true;
                }
            }

            if (!string.Equals(type, "decision_made", StringComparison.Ordinal)
                && (!string.IsNullOrWhiteSpace(cause) || string.Equals(outcome, "blocked", StringComparison.OrdinalIgnoreCase)))
            {
                RegisterCause("Événement (flux)", type, outcome, cause, tick.Value);
            }
        }

        private static bool IsNotable(string type, string? outcome, string? cause)
        {
            if (type is "decision_made" or "production_engagement" or "message_sent" or "message_received")
            {
                return false;
            }

            if (string.Equals(type, "action_completed", StringComparison.Ordinal))
            {
                return string.Equals(outcome, "blocked", StringComparison.OrdinalIgnoreCase)
                    || (!string.Equals(outcome, "executed", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(cause));
            }

            if (string.Equals(type, "plan_changed", StringComparison.Ordinal))
            {
                return !string.IsNullOrWhiteSpace(cause);
            }

            return true;
        }

        private void RegisterCause(string origin, string label, string? outcome, string? cause, long tick)
        {
            var key = (origin, label, outcome, cause);
            if (_causes.TryGetValue(key, out CauseState? state))
            {
                state.Occurrences++;
                state.FirstTick = Math.Min(state.FirstTick, tick);
                state.LastTick = Math.Max(state.LastTick, tick);
            }
            else
            {
                _causes[key] = new CauseState { Occurrences = 1, FirstTick = tick, LastTick = tick };
            }
        }

        private void TrackTick(long? tick)
        {
            if (tick is null)
            {
                return;
            }

            FirstTick = FirstTick is null ? tick : Math.Min(FirstTick.Value, tick.Value);
            LastTick = LastTick is null ? tick : Math.Max(LastTick.Value, tick.Value);
        }

        private static string? ReadId(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement element))
            {
                return null;
            }

            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number => element.GetRawText(),
                _ => null,
            };
        }
    }
}
