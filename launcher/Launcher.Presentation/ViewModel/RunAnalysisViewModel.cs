// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Vue modèle de la fenêtre d'analyse intégrée (lot 8) : flux archivé, journaux, rapport.

using System.Globalization;
using Launcher.Application.RunLibrary;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace Launcher.Presentation.ViewModel;

/// <summary>
/// Vue modèle de l'analyse intégrée d'un run archivé. Elle lit uniquement
/// l'archive .livexp ou le dossier local du run (stream.jsonl, journaux, rapport)
/// et présente les valeurs publiées sans les recalculer ni appeler ECHOS.
/// </summary>
public sealed class RunAnalysisViewModel : ObservableObject
{
    private static readonly SKColor Gold = new(0xE0, 0xA2, 0x5A);
    private static readonly SKColor Muted = new(0x9A, 0xA0, 0xAA);
    private static readonly SKColor Grid = new(0x2A, 0x2E, 0x37);

    private readonly RunAnalysisReader _reader;
    private readonly string _sourcePath;
    private readonly string? _runId;
    private bool _isLoading;
    private string _title;
    private string _statusText = "Analyse non chargée";
    private string _loadCause = string.Empty;
    private string _sourceText = string.Empty;
    private string _streamCause = string.Empty;
    private bool _hasStreamCause;
    private string _streamSummaryText = string.Empty;
    private string _samplingNote = string.Empty;
    private string _reportStatusText = string.Empty;
    private string _reportCause = string.Empty;
    private bool _hasReport;
    private string _reportText = string.Empty;
    private string _logsCause = string.Empty;
    private bool _hasLogsCause;
    private string _pointsEmptyCause = string.Empty;
    private string _eventsEmptyCause = string.Empty;
    private string _agentsEmptyCause = string.Empty;
    private string _causesEmptyCause = string.Empty;
    private string _eventsNote = string.Empty;
    private string _noDataCause = string.Empty;
    private bool _hasAnyData;
    private bool _hasPopulationCurve;
    private IReadOnlyList<RunAnalysisPoint> _populationPoints = [];
    private IReadOnlyList<RunAnalysisEvent> _events = [];
    private IReadOnlyList<RunAnalysisAgent> _agents = [];
    private IReadOnlyList<RunAnalysisCause> _causes = [];
    private IReadOnlyList<RunAnalysisLog> _logs = [];
    private ISeries[] _populationSeries = [];
    private Axis[] _populationXAxes = [];
    private Axis[] _populationYAxes = [];

    /// <summary>Initialise la vue modèle sur un run à lire (archive ou dossier).</summary>
    public RunAnalysisViewModel(RunAnalysisReader reader, string sourcePath, string? runId = null, string? displayName = null)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _sourcePath = sourcePath ?? throw new ArgumentNullException(nameof(sourcePath));
        _runId = runId;
        _title = string.IsNullOrWhiteSpace(displayName) ? runId ?? "Analyse du run" : displayName!;
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string LoadCause
    {
        get => _loadCause;
        private set
        {
            if (SetProperty(ref _loadCause, value))
            {
                OnPropertyChanged(nameof(HasLoadCause));
            }
        }
    }

    public bool HasLoadCause => !string.IsNullOrWhiteSpace(LoadCause);

    public string SourceText
    {
        get => _sourceText;
        private set => SetProperty(ref _sourceText, value);
    }

    public string StreamCause
    {
        get => _streamCause;
        private set
        {
            if (SetProperty(ref _streamCause, value))
            {
                OnPropertyChanged(nameof(HasStreamCause));
            }
        }
    }

    public bool HasStreamCause => _hasStreamCause || !string.IsNullOrWhiteSpace(StreamCause);

    public string StreamSummaryText
    {
        get => _streamSummaryText;
        private set => SetProperty(ref _streamSummaryText, value);
    }

    public string SamplingNote
    {
        get => _samplingNote;
        private set => SetProperty(ref _samplingNote, value);
    }

    public string ReportStatusText
    {
        get => _reportStatusText;
        private set => SetProperty(ref _reportStatusText, value);
    }

    public string ReportCause
    {
        get => _reportCause;
        private set => SetProperty(ref _reportCause, value);
    }

    public bool HasReport
    {
        get => _hasReport;
        private set
        {
            if (SetProperty(ref _hasReport, value))
            {
                OnPropertyChanged(nameof(HasNoReport));
            }
        }
    }

    public bool HasNoReport => !HasReport;

    public string ReportText
    {
        get => _reportText;
        private set => SetProperty(ref _reportText, value);
    }

    public string LogsCause
    {
        get => _logsCause;
        private set
        {
            if (SetProperty(ref _logsCause, value))
            {
                OnPropertyChanged(nameof(HasLogsCause));
            }
        }
    }

    public bool HasLogsCause => _hasLogsCause || !string.IsNullOrWhiteSpace(LogsCause);

    public string PointsEmptyCause
    {
        get => _pointsEmptyCause;
        private set => SetProperty(ref _pointsEmptyCause, value);
    }

    public string EventsEmptyCause
    {
        get => _eventsEmptyCause;
        private set => SetProperty(ref _eventsEmptyCause, value);
    }

    public string AgentsEmptyCause
    {
        get => _agentsEmptyCause;
        private set => SetProperty(ref _agentsEmptyCause, value);
    }

    public string CausesEmptyCause
    {
        get => _causesEmptyCause;
        private set => SetProperty(ref _causesEmptyCause, value);
    }

    public string EventsNote
    {
        get => _eventsNote;
        private set => SetProperty(ref _eventsNote, value);
    }

    public string NoDataCause
    {
        get => _noDataCause;
        private set => SetProperty(ref _noDataCause, value);
    }

    public bool HasAnyData
    {
        get => _hasAnyData;
        private set
        {
            if (SetProperty(ref _hasAnyData, value))
            {
                OnPropertyChanged(nameof(HasNoData));
            }
        }
    }

    public bool HasNoData => !HasAnyData;

    public bool HasPopulationCurve
    {
        get => _hasPopulationCurve;
        private set
        {
            if (SetProperty(ref _hasPopulationCurve, value))
            {
                OnPropertyChanged(nameof(HasNoPopulationCurve));
            }
        }
    }

    public bool HasNoPopulationCurve => !HasPopulationCurve;

    public IReadOnlyList<RunAnalysisPoint> PopulationPoints
    {
        get => _populationPoints;
        private set
        {
            if (SetProperty(ref _populationPoints, value))
            {
                OnPropertyChanged(nameof(HasPopulationPoints));
            }
        }
    }

    public bool HasPopulationPoints => PopulationPoints.Count > 0;

    public IReadOnlyList<RunAnalysisEvent> Events
    {
        get => _events;
        private set
        {
            if (SetProperty(ref _events, value))
            {
                OnPropertyChanged(nameof(HasEvents));
            }
        }
    }

    public bool HasEvents => Events.Count > 0;

    public IReadOnlyList<RunAnalysisAgent> Agents
    {
        get => _agents;
        private set
        {
            if (SetProperty(ref _agents, value))
            {
                OnPropertyChanged(nameof(HasAgents));
            }
        }
    }

    public bool HasAgents => Agents.Count > 0;

    public IReadOnlyList<RunAnalysisCause> Causes
    {
        get => _causes;
        private set
        {
            if (SetProperty(ref _causes, value))
            {
                OnPropertyChanged(nameof(HasCauses));
            }
        }
    }

    public bool HasCauses => Causes.Count > 0;

    public IReadOnlyList<RunAnalysisLog> Logs
    {
        get => _logs;
        private set
        {
            if (SetProperty(ref _logs, value))
            {
                OnPropertyChanged(nameof(HasLogs));
            }
        }
    }

    public bool HasLogs => Logs.Count > 0;

    public ISeries[] PopulationSeries
    {
        get => _populationSeries;
        private set => SetProperty(ref _populationSeries, value);
    }

    public Axis[] PopulationXAxes
    {
        get => _populationXAxes;
        private set => SetProperty(ref _populationXAxes, value);
    }

    public Axis[] PopulationYAxes
    {
        get => _populationYAxes;
        private set => SetProperty(ref _populationYAxes, value);
    }

    /// <summary>Lit le flux, les journaux et le rapport du run, puis construit la vue.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsLoading)
        {
            return;
        }

        IsLoading = true;
        LoadCause = string.Empty;
        StatusText = "Lecture de l'archive…";
        try
        {
            string sourcePath = _sourcePath;
            string? runId = _runId;
            RunAnalysis analysis = await Task.Run(() => _reader.Read(sourcePath, runId), cancellationToken).ConfigureAwait(true);
            Apply(analysis);
        }
        catch (Exception exception)
        {
            ApplyFailure($"analyse impossible : {exception.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void Apply(RunAnalysis analysis)
    {
        Title = $"{analysis.Name} · {analysis.RunId}";
        SourceText = $"{analysis.SourceKind} : {analysis.SourcePath}"
            + (string.IsNullOrWhiteSpace(analysis.StreamLocation) ? string.Empty : $" · flux : {analysis.StreamLocation}");
        StreamCause = analysis.StreamCause ?? string.Empty;
        _hasStreamCause = !string.IsNullOrWhiteSpace(StreamCause);
        StreamSummaryText = BuildStreamSummary(analysis);
        SamplingNote = BuildSamplingNote(analysis);
        HasReport = analysis.ReportPresent;
        ReportText = analysis.ReportText ?? string.Empty;
        ReportStatusText = analysis.ReportPresent
            ? $"présent dans l'archive ({analysis.ReportEntryPath ?? "analysis/emergence_report.md"}), lu tel quel"
            : "absent de l'archive";
        ReportCause = analysis.ReportCause ?? "rapport d'émergence absent du run";
        LogsCause = analysis.LogsCause ?? string.Empty;
        _hasLogsCause = !string.IsNullOrWhiteSpace(LogsCause);
        PopulationPoints = analysis.Points;
        Events = analysis.Events;
        Agents = analysis.Agents;
        Causes = analysis.Causes;
        Logs = analysis.Logs;
        PopulationSeries = BuildPopulationSeries(analysis.Points);
        PopulationXAxes = BuildAxes("tick");
        PopulationYAxes = BuildAxes("population");
        HasPopulationCurve = PopulationSeries.Length > 0;

        string emptyStreamCause = string.IsNullOrWhiteSpace(analysis.StreamCause)
            ? string.Empty
            : analysis.StreamCause!;
        PointsEmptyCause = analysis.Points.Count > 0
            ? string.Empty
            : string.IsNullOrWhiteSpace(emptyStreamCause) ? "aucun instantané publié dans le flux" : emptyStreamCause;
        EventsEmptyCause = analysis.Events.Count > 0
            ? string.Empty
            : string.IsNullOrWhiteSpace(emptyStreamCause) ? "aucun événement marquant retenu dans le flux" : emptyStreamCause;
        AgentsEmptyCause = analysis.Agents.Count > 0
            ? string.Empty
            : string.IsNullOrWhiteSpace(emptyStreamCause) ? "aucun agent publié dans le dernier instantané" : emptyStreamCause;
        CausesEmptyCause = analysis.Causes.Count > 0
            ? string.Empty
            : "aucune cause publiée dans le flux (actions ou événements)";
        EventsNote = analysis.EventsLimited
            ? $"affichage limité aux {analysis.Events.Count} premiers événements sur {analysis.TotalNotableEvents} événements marquants publiés"
            : analysis.TotalNotableEvents > 0
                ? $"{analysis.TotalNotableEvents} événement(s) marquant(s) publié(s)"
                : "aucun événement marquant retenu";

        HasAnyData = analysis.Points.Count > 0
            || analysis.Events.Count > 0
            || analysis.Agents.Count > 0
            || analysis.Causes.Count > 0
            || analysis.Logs.Count > 0
            || analysis.ReportPresent;
        NoDataCause = HasAnyData
            ? string.Empty
            : string.IsNullOrWhiteSpace(analysis.StreamCause) ? "aucune donnée dans cette source" : analysis.StreamCause!;
        StatusText = $"{analysis.Name} · {analysis.RunId} · lu depuis l'archive, sans ECHOS";
        OnPropertyChanged(nameof(HasStreamCause));
        OnPropertyChanged(nameof(HasLogsCause));
        OnPropertyChanged(nameof(HasPopulationPoints));
        OnPropertyChanged(nameof(HasEvents));
        OnPropertyChanged(nameof(HasAgents));
        OnPropertyChanged(nameof(HasCauses));
        OnPropertyChanged(nameof(HasLogs));
        OnPropertyChanged(nameof(HasReport));
        OnPropertyChanged(nameof(HasNoReport));
        OnPropertyChanged(nameof(HasNoData));
        OnPropertyChanged(nameof(HasNoPopulationCurve));
    }

    private void ApplyFailure(string cause)
    {
        LoadCause = cause;
        StatusText = "Analyse indisponible";
        StreamCause = cause;
        _hasStreamCause = true;
        StreamSummaryText = "flux non lu";
        SamplingNote = string.Empty;
        HasReport = false;
        ReportText = string.Empty;
        ReportStatusText = "rapport non lu";
        ReportCause = cause;
        LogsCause = cause;
        _hasLogsCause = true;
        PopulationPoints = [];
        Events = [];
        Agents = [];
        Causes = [];
        Logs = [];
        PopulationSeries = [];
        PopulationXAxes = BuildAxes("tick");
        PopulationYAxes = BuildAxes("population");
        HasPopulationCurve = false;
        PointsEmptyCause = cause;
        EventsEmptyCause = cause;
        AgentsEmptyCause = cause;
        CausesEmptyCause = cause;
        EventsNote = string.Empty;
        HasAnyData = false;
        NoDataCause = cause;
        OnPropertyChanged(nameof(HasStreamCause));
        OnPropertyChanged(nameof(HasLogsCause));
        OnPropertyChanged(nameof(HasPopulationPoints));
        OnPropertyChanged(nameof(HasEvents));
        OnPropertyChanged(nameof(HasAgents));
        OnPropertyChanged(nameof(HasCauses));
        OnPropertyChanged(nameof(HasLogs));
        OnPropertyChanged(nameof(HasReport));
        OnPropertyChanged(nameof(HasNoReport));
        OnPropertyChanged(nameof(HasNoData));
        OnPropertyChanged(nameof(HasNoPopulationCurve));
    }

    private static string BuildStreamSummary(RunAnalysis analysis)
    {
        if (!analysis.StreamPresent)
        {
            return "flux absent";
        }

        string ticks = analysis.FirstTick is null
            ? "aucun tick"
            : analysis.LastTick == analysis.FirstTick
                ? $"tick {analysis.FirstTick.Value.ToString(CultureInfo.InvariantCulture)}"
                : $"ticks {analysis.FirstTick.Value.ToString(CultureInfo.InvariantCulture)} → {analysis.LastTick!.Value.ToString(CultureInfo.InvariantCulture)}";
        var parts = new List<string>
        {
            $"{analysis.FrameCount.ToString(CultureInfo.InvariantCulture)} trame(s)",
            $"{analysis.SnapshotCount.ToString(CultureInfo.InvariantCulture)} instantané(s)",
            $"{analysis.TickSummaryCount.ToString(CultureInfo.InvariantCulture)} tick_summary",
            $"{analysis.EventCount.ToString(CultureInfo.InvariantCulture)} événement(s)",
            ticks,
        };
        if (analysis.MalformedLineCount > 0)
        {
            parts.Add($"{analysis.MalformedLineCount.ToString(CultureInfo.InvariantCulture)} ligne(s) illisible(s)");
        }

        if (analysis.IncompleteLineCount > 0)
        {
            parts.Add($"{analysis.IncompleteLineCount.ToString(CultureInfo.InvariantCulture)} ligne finale incomplète");
        }

        if (!string.IsNullOrWhiteSpace(analysis.EngineVersion))
        {
            parts.Add($"moteur {analysis.EngineVersion}");
        }

        if (analysis.StreamSeed is { } seed)
        {
            parts.Add($"graine du flux {seed.ToString(CultureInfo.InvariantCulture)}");
        }

        return string.Join(" · ", parts);
    }

    private static string BuildSamplingNote(RunAnalysis analysis)
    {
        if (analysis.Points.Count == 0)
        {
            return "aucun point de courbe";
        }

        if (analysis.PointsSampled)
        {
            return $"courbe échantillonnée : {analysis.Points.Count.ToString(CultureInfo.InvariantCulture)} points sur "
                + $"{analysis.TotalSnapshotCount.ToString(CultureInfo.InvariantCulture)} instantanés "
                + $"(pas {analysis.PointsStride.ToString(CultureInfo.InvariantCulture)}), premier et dernier conservés";
        }

        return $"{analysis.Points.Count.ToString(CultureInfo.InvariantCulture)} point(s) : un par instantané publié, aucune interpolation";
    }

    private static ISeries[] BuildPopulationSeries(IReadOnlyList<RunAnalysisPoint> points)
    {
        if (points.Count == 0)
        {
            return [];
        }

        var values = new ObservablePoint?[points.Count];
        bool hasValue = false;
        for (int index = 0; index < points.Count; index++)
        {
            if (points[index].AliveCount is { } alive)
            {
                values[index] = new ObservablePoint(points[index].Tick, alive);
                hasValue = true;
            }
            else
            {
                values[index] = null;
            }
        }

        if (!hasValue)
        {
            return [];
        }

        return
        [
            new LineSeries<ObservablePoint?>
            {
                Name = "Population (aliveCount publié)",
                Values = values,
                Stroke = new SolidColorPaint(Gold, 2f),
                Fill = null,
                GeometryStroke = new SolidColorPaint(Gold, 2f),
                GeometryFill = new SolidColorPaint(SKColors.White),
                GeometrySize = points.Count > 200 ? 0 : 3,
                LineSmoothness = 0,
            },
        ];
    }

    private static Axis[] BuildAxes(string name) =>
    [
        new Axis
        {
            Name = name,
            NamePaint = new SolidColorPaint(Muted),
            LabelsPaint = new SolidColorPaint(Muted),
            TextSize = 12,
            SeparatorsPaint = new SolidColorPaint(Grid),
            MinLimit = name == "population" ? 0 : null,
        },
    ];
}
