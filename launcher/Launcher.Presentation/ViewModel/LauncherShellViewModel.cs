// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Coquille de la nouvelle interface (lot 6) : Bibliothèque, fiche Run, Panneau Système et barre de pile.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using Launcher.Application;
using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.Presentation.ViewModel;

/// <summary>Port de la coquille vers l'orchestration réelle (réalisé par l'application).</summary>
public interface IShellFacade
{
    SystemPaths Paths { get; }

    Task<SystemPanel> ReadSystemPanelAsync(CancellationToken cancellationToken = default);

    IReadOnlyList<ComponentRowViewModel> SnapshotComponents();

    Task<string?> ToggleComponentAsync(string componentId, bool start);

    Task<RunCheckpointListResult> ListPrismCheckpointsAsync();

    Task<string?> PrismRunControlAsync(string action);

    Task<string?> SavePrismCheckpointAsync(string checkpointId);

    Task<string?> SetPrismSpeedAsync(double ticksPerSecond);

    Task StopPrismSessionAsync();

    /// <summary>Lance un run borné headless depuis le plan ; renvoie le résultat réel (archive, annulation, cause).</summary>
    Task<ShellBoundedRunResult> RunBoundedAsync(
        string planJson,
        string overlayJson,
        Action<string>? progress,
        CancellationToken cancellationToken);

    /// <summary>Démarre un run continu visible depuis le plan (pile, hôte PRISM, viewer).</summary>
    Task<ShellContinuousStartResult> StartContinuousAsync(
        string planJson,
        string overlayJson,
        CancellationToken cancellationToken);

    IReadOnlyList<LogEntryViewModel> RecentLogs();

    string SessionLogDirectory { get; }

    Task ExportSessionLogsAsync(string destinationPath);

    IReadOnlyList<DocumentationItemViewModel> ListDocumentation();

    string ReadDocumentation(string relativePath);
}

/// <summary>Ligne de la Bibliothèque : un run et ce qui s'en lit réellement.</summary>
public sealed class ShellRunRowViewModel
{
    private readonly string? _resumeDisabledCause;

    public ShellRunRowViewModel(RunLibraryEntry entry, Func<RunLibraryEntry, string?>? resumeCauseResolver = null)
    {
        Entry = entry;
        _resumeDisabledCause = resumeCauseResolver?.Invoke(entry);
    }

    public RunLibraryEntry Entry { get; }

    /// <summary>Cause visible quand la reprise est indisponible pour ce run ; vide si elle est permise.</summary>
    public string ResumeDisabledCause => _resumeDisabledCause ?? string.Empty;

    public bool CanResume => string.IsNullOrEmpty(ResumeDisabledCause);

    public bool ShowResumeAction => Entry.IsRecoverable || Entry.HasCheckpoints;

    public bool ShowResumeCause => ShowResumeAction && !CanResume;

    public string Key => Entry.Key;

    public string RunId => Entry.RunId;

    public string Name => string.IsNullOrWhiteSpace(Entry.Name) ? Entry.RunId : Entry.Name;

    public string StateLabel => Entry.StateLabel;

    public string StateColor => Entry.State switch
    {
        RunLibraryState.EnCours => "#2d9bf0",
        RunLibraryState.Termine => "#2ecc71",
        RunLibraryState.Annule or RunLibraryState.Recuperable => "#e0a25a",
        RunLibraryState.Echoue or RunLibraryState.Illisible => "#e05252",
        _ => "#9aa0aa",
    };

    public string ExecutionLabel => Entry.ExecutionLabel;

    public string DateText
    {
        get
        {
            DateTimeOffset? date = Entry.EndedAt ?? Entry.StartedAt ?? Entry.CreatedAt;
            return date is null ? "date inconnue" : date.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }
    }

    public string SeedText => Entry.Seed?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string AgentsText => Entry.AgentCount?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string PackText => string.IsNullOrWhiteSpace(Entry.PackId)
        ? "—"
        : $"{Entry.PackId} {Entry.PackVersion}".Trim();

    public string HashShort
    {
        get
        {
            string? hash = Entry.ContentHash;
            if (string.IsNullOrWhiteSpace(hash))
            {
                return "—";
            }

            return hash.Length <= 12 ? hash : hash[..12] + "…";
        }
    }

    public string LastTickText => Entry.LastTick?.ToString(CultureInfo.InvariantCulture) ?? "tick inconnu";

    public string CheckpointText => Entry.HasCheckpoints
        ? $"{Entry.Checkpoints.Count} checkpoint(s), {Entry.Checkpoints.Count(checkpoint => checkpoint.Available)} disponible(s)"
        : "aucun checkpoint";

    public string PackageText => Entry.PackageReadable
        ? "paquet .livexp lisible"
        : Entry.PackagePath is null ? "paquet .livexp absent" : "paquet .livexp illisible";

    public string? Cause
    {
        get
        {
            var causes = new List<string>();
            if (!string.IsNullOrWhiteSpace(Entry.Cause))
            {
                causes.Add(Entry.Cause!);
            }

            if (Entry.PackChanged && !string.IsNullOrWhiteSpace(Entry.PackChangeCause))
            {
                causes.Add(Entry.PackChangeCause!);
            }

            return causes.Count == 0 ? null : string.Join(" ; ", causes);
        }
    }

    public bool HasCause => !string.IsNullOrWhiteSpace(Cause);

    public bool IsRecoverable => Entry.IsRecoverable;

    public bool IsRunning => Entry.IsRunning;

    public bool IsFinished => Entry.IsFinished;

    public bool IsIllisible => Entry.State == RunLibraryState.Illisible;

    public bool PackChanged => Entry.PackChanged;

    public string? FolderPath => Entry.SourceDirectory ?? (Entry.PackagePath is null ? null : Path.GetDirectoryName(Entry.PackagePath));
}

/// <summary>Un des quatre rôles de la pile, affiché dans le tiroir et la barre du bas.</summary>
public sealed class ShellStackItemViewModel
{
    public string RoleLabel { get; init; } = string.Empty;

    public string ComponentId { get; init; } = string.Empty;

    public string Version { get; init; } = string.Empty;

    public string StateLabel { get; init; } = string.Empty;

    public string StateColor { get; init; } = "#9aa0aa";

    public string Cause { get; init; } = string.Empty;

    public string ActionError { get; init; } = string.Empty;

    public string DisplayCause => string.IsNullOrWhiteSpace(ActionError) ? Cause : ActionError;

    public bool HasCause => !string.IsNullOrWhiteSpace(DisplayCause);

    public bool HasActionError => !string.IsNullOrWhiteSpace(ActionError);

    public int? ProcessId { get; init; }

    public string? InstanceId { get; init; }

    public bool IsRunning { get; init; }

    public bool CanStart => !IsRunning;

    public bool CanStop => IsRunning;

    public string ToggleLabel => IsRunning ? "Arrêter" : "Démarrer";

    public bool CanOpenConsole => !string.IsNullOrWhiteSpace(InstanceId);

    public string ProcessText => ProcessId is null ? "—" : ProcessId.Value.ToString(CultureInfo.InvariantCulture);

    public string ConsoleCause => CanOpenConsole ? string.Empty : "journal indisponible : composant arrêté";
}

/// <summary>Chemin affiché dans le Panneau Système.</summary>
public sealed record ShellPathRow(string Label, string Path);

/// <summary>Fichier de journal listé dans le Panneau Système.</summary>
public sealed class ShellLogItem
{
    public ShellLogItem(SystemLogFile file)
    {
        Name = file.Name;
        Path = file.Path;
        Kind = file.Kind == "instance" ? "instance" : "session";
        Detail = file.InstanceId is null ? file.Kind : $"{file.Kind} · {file.InstanceId}";
        SizeText = file.SizeBytes is null ? "taille inconnue" : $"{file.SizeBytes.Value} o";
    }

    public string Name { get; }

    public string Path { get; }

    public string Kind { get; }

    public string Detail { get; }

    public string SizeText { get; }
}

/// <summary>Fiche Run affichée par la coquille, construite depuis <see cref="RunSheet"/>.</summary>
public sealed class ShellRunDetailViewModel
{
    public ShellRunDetailViewModel(ShellRunRowViewModel row, RunSheet sheet, string liveCheckpointsCause = "")
    {
        Row = row;
        Sheet = sheet;
        LiveCheckpointsCause = liveCheckpointsCause;
    }

    public string LiveCheckpointsCause { get; }

    public bool HasLiveCheckpointsCause => !string.IsNullOrWhiteSpace(LiveCheckpointsCause);

    public ShellRunRowViewModel Row { get; }

    public RunSheet Sheet { get; }

    public string RunId => string.IsNullOrWhiteSpace(Sheet.RunId) ? Row.RunId : Sheet.RunId;

    public string Name => string.IsNullOrWhiteSpace(Sheet.Name) ? Row.Name : Sheet.Name;

    public string Title => $"{Name} · {RunId}";

    public string StateLabel => Row.StateLabel;

    public string StatusText => string.IsNullOrWhiteSpace(Sheet.Status) ? "statut inconnu" : Sheet.Status!;

    public string ExecutionLabel => Sheet.ExecutionKind != RunExecutionKind.Unknown ? Sheet.ExecutionLabel : Row.ExecutionLabel;

    public string DateText => Row.DateText;

    public string EndedAtText => Sheet.EndedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? DateText;

    public string SeedText => Sheet.Seed?.ToString(CultureInfo.InvariantCulture) ?? Row.SeedText;

    public string AgentsText => Sheet.AgentCount?.ToString(CultureInfo.InvariantCulture) ?? Row.AgentsText;

    public string PackText
    {
        get
        {
            string id = Sheet.PackId ?? Row.Entry.PackId ?? string.Empty;
            string version = Sheet.PackVersion ?? Row.Entry.PackVersion ?? string.Empty;
            return string.IsNullOrWhiteSpace(id) ? "—" : $"{id} {version}".Trim();
        }
    }

    public string HashText => Sheet.ContentHash ?? Row.Entry.ContentHash ?? "—";

    public string LastTickText => Sheet.LastTick?.ToString(CultureInfo.InvariantCulture) ?? Row.LastTickText;

    public string TicksRequestedText => Sheet.TicksRequested?.ToString(CultureInfo.InvariantCulture) ?? "—";

    public string PackageText => Sheet.PackageReadable
        ? $"paquet .livexp lisible ({Sheet.PackageState ?? "état inconnu"})"
        : $"paquet .livexp absent ou illisible : {Sheet.PackageError ?? "cause inconnue"}";

    public string? Cause
    {
        get
        {
            var causes = new List<string>();
            if (!string.IsNullOrWhiteSpace(Sheet.Cause))
            {
                causes.Add(Sheet.Cause!);
            }

            if (!string.IsNullOrWhiteSpace(Sheet.PackChangeCause))
            {
                causes.Add(Sheet.PackChangeCause!);
            }

            if (!string.IsNullOrWhiteSpace(Row.Cause) && !causes.Contains(Row.Cause!, StringComparer.Ordinal))
            {
                causes.Add(Row.Cause!);
            }

            return causes.Count == 0 ? null : string.Join(" ; ", causes);
        }
    }

    public bool HasCause => !string.IsNullOrWhiteSpace(Cause);

    public bool HasReport => Sheet.HasReport;

    public string ReportText => Sheet.ReportMarkdown ?? string.Empty;

    public string ReportCause => Sheet.ReportCause ?? "rapport d'émergence absent du run";

    public string ReportStatusText => Sheet.HasReport
        ? $"présent ({Sheet.ReportEntryPath ?? "analysis/emergence_report.md"})"
        : $"absent — {ReportCause}";

    public string StreamStatusText => Sheet.HasStream
        ? $"présent ({Sheet.StreamEntryPath ?? "data/stream.jsonl"}{(Sheet.StreamSizeBytes is { } size ? $", {size} o" : string.Empty)})"
        : $"absent — {Sheet.StreamCause ?? "flux non trouvé dans la source"}";

    public string ConfigText => Sheet.ResolvedConfigJson ?? Sheet.ConfigOverlayJson ?? string.Empty;

    public string ConfigCause => !string.IsNullOrWhiteSpace(ConfigText)
        ? string.Empty
        : Sheet.PackageReadable
            ? "configuration résolue absente du run (runs/<run>/config.resolved.json)"
            : $"lecture du paquet impossible : {Sheet.PackageError ?? "cause inconnue"}";

    public bool HasConfig => !string.IsNullOrWhiteSpace(ConfigText);

    public string ArchivedPlanText => Sheet.ArchivedRunPlan is null
        ? "plan de run archivé absent"
        : $"plan archivé : {Sheet.ArchivedRunPlan.Identity.Name} · {Sheet.ArchivedRunPlan.Execution.Kind} · graine {Sheet.ArchivedRunPlan.Population.Seed} · {Sheet.ArchivedRunPlan.Population.AgentCount} agents · pack {Sheet.ArchivedRunPlan.World.PackId} {Sheet.ArchivedRunPlan.World.PackVersion}";

    public string OverlayText => Sheet.ConfigOverlayJson ?? string.Empty;

    public IReadOnlyList<RunSheetCheckpoint> Checkpoints => Sheet.Checkpoints;

    public string CheckpointsEmptyCause => Sheet.CheckpointsCause
        ?? (Sheet.Checkpoints.Count == 0 ? "aucun checkpoint référencé dans le run" : string.Empty);

    public string LiveSaveStatusText => FormatSaveStatus(Sheet.LiveSaveStatus, "sauvegarde manuelle");

    public string LastAutomaticSaveText => FormatSaveStatus(Sheet.LiveLastAutomaticSave, "dernière sauvegarde automatique");

    public bool HasLiveSaveStatus => Sheet.LiveSaveStatus is not null || Sheet.LiveLastAutomaticSave is not null;

    public IReadOnlyList<RunLogFileInfo> Logs => Sheet.Logs;

    public bool HasLogs => Sheet.Logs.Count > 0;

    public bool HasCheckpoints => Sheet.Checkpoints.Count > 0;

    public bool HasNoCheckpoints => !HasCheckpoints;

    public string LogsEmptyCause => Sheet.Logs.Count == 0
        ? Sheet.PackageReadable
            ? "aucun journal de run présent dans le paquet (runs/<run>/logs)"
            : $"lecture du paquet impossible : {Sheet.PackageError ?? "cause inconnue"}"
        : string.Empty;

    public bool HasLogsEmptyCause => !string.IsNullOrWhiteSpace(LogsEmptyCause);

    public string? FolderPath => Row.FolderPath;

    private static string FormatSaveStatus(RunCheckpointSaveStatus? status, string label)
    {
        if (status is null)
        {
            return $"{label} : aucun statut remonté par le moteur";
        }

        string state = status.State switch
        {
            "queued" => "en file",
            "running" => "en cours",
            "succeeded" => "réussie",
            "failed" => "échouée",
            "idle" => "au repos",
            _ => status.State,
        };
        var parts = new List<string> { $"{label} : {state}" };
        if (!string.IsNullOrWhiteSpace(status.CheckpointId))
        {
            parts.Add($"checkpoint {status.CheckpointId}");
        }

        if (status.Tick is not null)
        {
            parts.Add($"tick {status.Tick.Value}");
        }

        if (!string.IsNullOrWhiteSpace(status.Error))
        {
            parts.Add($"cause : {status.Error}");
        }

        return string.Join(" · ", parts);
    }
}

/// <summary>Demande d'ouverture du plan de reprise d'un checkpoint.</summary>
public sealed record ShellResumeRequest(RunPlanCheckpointIdentity Origin, string CheckpointId, string RunName);

/// <summary>Demande d'ouverture de la fenêtre d'analyse intégrée d'un run archivé.</summary>
public sealed record ShellAnalysisRequest(string SourcePath, string? RunId, string RunName);

/// <summary>Résultat du lancement réel d'un run borné headless.</summary>
public sealed record ShellBoundedRunResult(
    bool Succeeded,
    bool Cancelled,
    string? Error,
    string? PackagePath,
    long? TicksReached);

/// <summary>Résultat du démarrage réel d'un run continu visible.</summary>
public sealed record ShellContinuousStartResult(
    bool Succeeded,
    string? Error,
    string? AnalyticalRunId,
    string? PackagePath);

/// <summary>
/// Vue modèle de la coquille : Bibliothèque (classements, filtres, recherche, états vides),
/// fiche Run (résumé, rapport, configuration, checkpoints, journaux), Panneau Système
/// (pile, packs, chemins, journaux) et barre de pile. Aucune logique dans le XAML.
/// </summary>
public sealed class LauncherShellViewModel : ObservableObject
{
    private const string FilterAll = "all";
    private const string FilterRunning = "running";
    private const string FilterFinished = "finished";
    private const string FilterRecoverable = "recoverable";
    private const string FilterCheckpoints = "checkpoints";

    private readonly IShellFacade _facade;
    private readonly bool _resumeProofClosed;
    private readonly RunSheetReader _sheetReader = new();
    private readonly Dictionary<string, string> _componentErrors = new(StringComparer.Ordinal);
    private RunLibrary _library;
    private SystemPanel? _systemPanelSnapshot;
    private ShellRunRowViewModel? _selectedRun;
    private ShellRunDetailViewModel? _detail;
    private string _selectedFilter = FilterAll;
    private string _searchText = string.Empty;
    private string _statusMessage = string.Empty;
    private string _systemActionMessage = string.Empty;
    private string _systemPanelCause = string.Empty;
    private string _liveCheckpointsCause = string.Empty;
    private string _selectedRunKey = string.Empty;
    private bool _isBusy;
    private bool _isSystemDrawerOpen;
    private bool _boundedActive;
    private bool _continuousActive;
    private bool _continuousPaused;
    private bool _continuousStarted;
    private CancellationTokenSource? _boundedCts;
    private string _activeRunName = string.Empty;
    private string _activePackagePath = string.Empty;
    private string _checkpointIdText = string.Empty;
    private string _speedText = string.Empty;
    private string _lastControlError = string.Empty;

    public LauncherShellViewModel(IShellFacade facade, bool resumeProofClosed = true)
    {
        _facade = facade ?? throw new ArgumentNullException(nameof(facade));
        _resumeProofClosed = resumeProofClosed;
        Paths = facade.Paths;
        DraftStore = new RunPlanDraftStore(Paths.WorkspaceRoot);
        LaunchContext = new RunPlanLaunchContext(
            ConfigPath: "launcher-config.json",
            PrismCheckpointDirectory: Path.Combine(Paths.CheckpointsRoot, "prism"));
        _library = new RunLibrary([], Paths.RunsRoot, Paths.PackagesRoot);

        NewRunCommand = new RelayCommand(() => NewRunRequested?.Invoke(this, EventArgs.Empty));
        OpenRunCommand = new RelayCommand<string>(key => _ = OpenRunAsync(key));
        BackToLibraryCommand = new RelayCommand(BackToLibrary);
        RefreshLibraryCommand = new RelayCommand(() => _ = RefreshAsync());
        SetFilterCommand = new RelayCommand<string>(SetFilter);
        OpenSystemDrawerCommand = new RelayCommand(() => _ = OpenSystemDrawerAsync());
        CloseSystemDrawerCommand = new RelayCommand(() => IsSystemDrawerOpen = false);
        ToggleSystemDrawerCommand = new RelayCommand(() =>
        {
            if (IsSystemDrawerOpen)
            {
                IsSystemDrawerOpen = false;
            }
            else
            {
                _ = OpenSystemDrawerAsync();
            }
        });
        RefreshSystemCommand = new RelayCommand(() => _ = RefreshSystemAsync());
        ToggleStackCommand = new RelayCommand<string>(mode => _ = ToggleStackAsync(mode));
        ToggleComponentCommand = new RelayCommand<string>(componentId => _ = ToggleComponentAsync(componentId));
        OpenComponentConsoleCommand = new RelayCommand<string>(OpenComponentConsole);
        OpenPathCommand = new RelayCommand<string>(path => OpenFolder(path));
        OpenRunFolderCommand = new RelayCommand(OpenRunFolder);
        OpenAnalysisCommand = new RelayCommand(OpenAnalysis, () => CanOpenAnalysis);
        ResumeCommand = new RelayCommand(Resume, () => CanResume);
        ResumeFromLibraryCommand = new RelayCommand<string>(key => _ = ResumeFromLibraryAsync(key));
        PlayRunCommand = new RelayCommand(() => _ = PlayActiveRunAsync(), () => CanPlayActive);
        PauseRunCommand = new RelayCommand(() => _ = PauseActiveRunAsync(), () => CanPauseActive);
        StopRunCommand = new RelayCommand(() => _ = StopActiveRunAsync(), () => CanStopRunActive);
        StopSessionCommand = new RelayCommand(() => _ = StopSessionAsync(), () => CanStopSession);
        StopBoundedCommand = new RelayCommand(() => _ = StopBoundedAsync(), () => CanStopBounded);
        SaveCheckpointCommand = new RelayCommand(() => _ = SaveCheckpointAsync(), () => CanSaveCheckpoint);
        ApplySpeedCommand = new RelayCommand(() => _ = ApplySpeedAsync(), () => CanApplySpeed);

        RefreshSnapshotCore();
    }

    public SystemPaths Paths { get; }

    public RunPlanDraftStore DraftStore { get; }

    public RunPlanLaunchContext LaunchContext { get; }

    /// <summary>Chemin de paquet demandé au démarrage (--package), traité après le premier chargement.</summary>
    public string? PendingPackagePath { get; set; }

    public RunLibrary Library => _library;

    public IReadOnlyList<ShellRunRowViewModel> Runs { get; private set; } = [];

    public ObservableCollection<ShellRunRowViewModel> FilteredRuns { get; } = [];

    public ObservableCollection<ShellStackItemViewModel> StackItems { get; } = [];

    public ObservableCollection<ShellPathRow> PathRows { get; } = [];

    public ObservableCollection<ShellLogItem> SystemLogs { get; } = [];

    public ObservableCollection<LogEntryViewModel> SessionLogs { get; } = [];

    public IReadOnlyList<PrismPackEntry> SystemPacks => _systemPanelSnapshot?.Packs ?? [];

    public string PacksCause => _systemPanelSnapshot?.PacksCause
        ?? (string.IsNullOrWhiteSpace(_systemPanelCause) ? "liste des packs non chargée" : _systemPanelCause);

    public string SystemPanelCause => _systemPanelCause;

    public bool HasSystemPanelCause => !string.IsNullOrWhiteSpace(_systemPanelCause);

    public string SessionLogDirectory => _facade.SessionLogDirectory;

    public string SelectedFilter => _selectedFilter;

    public bool FilterAllSelected => _selectedFilter == FilterAll;

    public bool FilterRunningSelected => _selectedFilter == FilterRunning;

    public bool FilterFinishedSelected => _selectedFilter == FilterFinished;

    public bool FilterRecoverableSelected => _selectedFilter == FilterRecoverable;

    public bool FilterCheckpointsSelected => _selectedFilter == FilterCheckpoints;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                RebuildRows();
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    public string SystemActionMessage
    {
        get => _systemActionMessage;
        private set
        {
            if (SetProperty(ref _systemActionMessage, value))
            {
                OnPropertyChanged(nameof(HasSystemActionMessage));
            }
        }
    }

    public bool HasSystemActionMessage => !string.IsNullOrWhiteSpace(SystemActionMessage);

    public bool IsSystemDrawerOpen
    {
        get => _isSystemDrawerOpen;
        set => SetProperty(ref _isSystemDrawerOpen, value);
    }

    public ShellRunRowViewModel? SelectedRun
    {
        get => _selectedRun;
        private set
        {
            if (SetProperty(ref _selectedRun, value))
            {
                OnPropertyChanged(nameof(HasSelectedRun));
            }
        }
    }

    public bool HasSelectedRun => SelectedRun is not null;

    public ShellRunDetailViewModel? Detail
    {
        get => _detail;
        private set
        {
            if (SetProperty(ref _detail, value))
            {
                OnPropertyChanged(nameof(HasDetail));
                OnPropertyChanged(nameof(IsLibraryVisible));
                OnPropertyChanged(nameof(IsRunSheetVisible));
                OnPropertyChanged(nameof(CanOpenAnalysis));
                OnPropertyChanged(nameof(AnalysisDisabledCause));
                OnPropertyChanged(nameof(ShowAnalysisCause));
                NotifyResumeState();
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool HasDetail => Detail is not null;

    public bool IsLibraryVisible => Detail is null;

    public bool IsRunSheetVisible => Detail is not null;

    public bool IsEmptyLibrary => _library.Runs.Count == 0;

    public bool IsFilteredEmpty => _library.Runs.Count > 0 && FilteredRuns.Count == 0;

    public bool HasFilteredRuns => FilteredRuns.Count > 0;

    public string EmptyTitle => "Aucun run pour le moment";

    public string EmptyMessage =>
        $"Créez un premier run avec « Nouveau run ». Les runs apparaissent ici depuis {Paths.RunsRoot} et {Paths.PackagesRoot}.";

    public string NoMatchTitle => "Aucun run ne correspond";

    public string NoMatchMessage => "Effacez la recherche ou choisissez le filtre « Tout » pour revoir tous les runs.";

    public int CountAll => _library.Runs.Count;

    public int CountRunning => _library.Running.Count;

    public int CountFinished => _library.Finished.Count;

    public int CountRecoverable => _library.Recoverable.Count;

    public int CountCheckpoints => _library.Checkpoints.Count;

    public string CountAllText => $"Tout ({CountAll})";

    public string CountRunningText => $"En cours ({CountRunning})";

    public string CountFinishedText => $"Terminés ({CountFinished})";

    public string CountRecoverableText => $"Récupérables ({CountRecoverable})";

    public string CountCheckpointsText => $"Checkpoints ({CountCheckpoints})";

    public string GlobalStateText
    {
        get
        {
            int running = StackItems.Count(item => item.IsRunning);
            return running == 0 ? "Pile inactive" : $"Pile active — {running}/4";
        }
    }

    public string GlobalStateCause
    {
        get
        {
            ShellStackItemViewModel? first = StackItems.FirstOrDefault(item => item.IsRunning && item.HasCause)
                ?? StackItems.FirstOrDefault(item => item.HasCause);
            return first?.DisplayCause ?? "aucun composant démarré";
        }
    }

    public string? ResumeDisabledCause => ComputeResumeDisabledCause();

    public bool CanResume => ResumeDisabledCause is null;

    public string ResumeAllowedText => CanResume ? "Reprise possible" : string.Empty;

    public string OpenRunFolderDisabledCause
    {
        get
        {
            if (Detail is null)
            {
                return "aucun run sélectionné";
            }

            string? path = Detail.FolderPath;
            if (string.IsNullOrWhiteSpace(path))
            {
                return "dossier du run inconnu";
            }

            return Directory.Exists(path) ? string.Empty : $"dossier du run introuvable : {path}";
        }
    }

    public bool CanOpenRunFolder => Detail is not null && string.IsNullOrEmpty(OpenRunFolderDisabledCause);

    /// <summary>Vrai si le run porte au moins une donnée lisible dans l'analyse (flux, rapport ou journal).</summary>
    public bool CanOpenAnalysis => Detail is not null
        && (Detail.Sheet.HasStream || Detail.Sheet.HasReport || Detail.HasLogs);

    public string AnalysisDisabledCause
    {
        get
        {
            if (Detail is null)
            {
                return "aucun run sélectionné";
            }

            if (CanOpenAnalysis)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(Detail.Sheet.PackageError))
            {
                return $"analyse indisponible : paquet .livexp illisible ({Detail.Sheet.PackageError})";
            }

            return "aucune donnée d'analyse dans ce run : ni flux, ni rapport, ni journal";
        }
    }

    /// <summary>Vrai si l'action « Ouvrir l'analyse » est désactivée pour le run affiché.</summary>
    public bool ShowAnalysisCause => Detail is not null && !CanOpenAnalysis;

    public RelayCommand NewRunCommand { get; }

    public RelayCommand<string> OpenRunCommand { get; }

    public RelayCommand BackToLibraryCommand { get; }

    public RelayCommand RefreshLibraryCommand { get; }

    public RelayCommand<string> SetFilterCommand { get; }

    public RelayCommand OpenSystemDrawerCommand { get; }

    public RelayCommand CloseSystemDrawerCommand { get; }

    public RelayCommand ToggleSystemDrawerCommand { get; }

    public RelayCommand RefreshSystemCommand { get; }

    public RelayCommand<string> ToggleStackCommand { get; }

    public RelayCommand<string> ToggleComponentCommand { get; }

    public RelayCommand<string> OpenComponentConsoleCommand { get; }

    public RelayCommand<string> OpenPathCommand { get; }

    public RelayCommand OpenRunFolderCommand { get; }

    public RelayCommand OpenAnalysisCommand { get; }

    public RelayCommand ResumeCommand { get; }

    public RelayCommand<string> ResumeFromLibraryCommand { get; }

    public RelayCommand PlayRunCommand { get; }

    public RelayCommand PauseRunCommand { get; }

    public RelayCommand StopRunCommand { get; }

    public RelayCommand StopSessionCommand { get; }

    public RelayCommand StopBoundedCommand { get; }

    public RelayCommand SaveCheckpointCommand { get; }

    public RelayCommand ApplySpeedCommand { get; }

    public bool IsBoundedActive => _boundedActive;

    public bool IsContinuousActive => _continuousActive;

    public bool HasActiveRun => IsBoundedActive || IsContinuousActive;

    public string ActiveRunText
    {
        get
        {
            if (IsBoundedActive)
            {
                return $"Run borné « {_activeRunName} » — en cours…";
            }

            if (IsContinuousActive)
            {
                if (!_continuousStarted)
                {
                    return $"Run continu « {_activeRunName} » — prêt (Play pour démarrer)";
                }

                return _continuousPaused
                    ? $"Run continu « {_activeRunName} » — en pause"
                    : $"Run continu « {_activeRunName} » — en cours";
            }

            return string.Empty;
        }
    }

    public string ActiveRunArchiveText => IsContinuousActive && !string.IsNullOrWhiteSpace(_activePackagePath)
        ? $"archive : {_activePackagePath} (scellée à l'arrêt)"
        : string.Empty;

    public bool HasActiveArchiveText => !string.IsNullOrWhiteSpace(ActiveRunArchiveText);

    public string CheckpointIdText
    {
        get => _checkpointIdText;
        set
        {
            if (SetProperty(ref _checkpointIdText, value ?? string.Empty))
            {
                NotifyActiveChanged();
            }
        }
    }

    public string SpeedText
    {
        get => _speedText;
        set
        {
            if (SetProperty(ref _speedText, value ?? string.Empty))
            {
                NotifyActiveChanged();
            }
        }
    }

    public bool CanPauseActive => IsContinuousActive && _continuousStarted && !_continuousPaused && !IsBusy;

    public string PauseDisabledCause => CanPauseActive
        ? string.Empty
        : !IsContinuousActive ? "aucun run continu actif" : !_continuousStarted ? "run non démarré (Play d'abord)" : _continuousPaused ? "run déjà en pause" : "opération en cours";

    public bool CanPlayActive => IsContinuousActive && (!_continuousStarted || _continuousPaused) && !IsBusy;

    public string PlayDisabledCause => CanPlayActive
        ? string.Empty
        : !IsContinuousActive ? "aucun run continu actif" : !_continuousPaused ? "run en cours (pas en pause)" : "opération en cours";

    public bool CanStopRunActive => IsContinuousActive && !IsBusy;

    public string StopRunDisabledCause => CanStopRunActive ? string.Empty : "aucun run continu actif";

    public bool CanStopSession => (IsSessionRunning || IsContinuousActive) && !IsBusy;

    public string StopSessionDisabledCause => CanStopSession ? string.Empty : IsBusy ? "opération en cours" : "aucun composant démarré";

    public bool CanStopBounded => IsBoundedActive && _boundedCts is not null && !_boundedCts.IsCancellationRequested;

    public string StopBoundedDisabledCause => CanStopBounded ? string.Empty : "aucun run borné en cours";

    public bool CanSaveCheckpoint => IsContinuousActive && !IsBusy && !string.IsNullOrWhiteSpace(CheckpointIdText);

    public string SaveCheckpointDisabledCause => CanSaveCheckpoint
        ? string.Empty
        : !IsContinuousActive ? "aucun run continu actif" : IsBusy ? "opération en cours" : "saisissez un identifiant de checkpoint";

    public bool CanApplySpeed => IsContinuousActive && !IsBusy && TryParseSpeed(SpeedText, out _);

    public string ApplySpeedDisabledCause => CanApplySpeed
        ? string.Empty
        : !IsContinuousActive ? "aucun run continu actif" : IsBusy ? "opération en cours" : "cadence invalide : nombre fini > 0 et ≤ 1000";

    public string ControlCausesText
    {
        get
        {
            if (!HasActiveRun)
            {
                return string.Empty;
            }

            var causes = new List<string>();
            if (IsBoundedActive)
            {
                if (!CanStopBounded) causes.Add(StopBoundedDisabledCause);
            }
            else
            {
                if (!CanPauseActive && _continuousStarted && _continuousPaused) causes.Add(PauseDisabledCause);
                if (!CanPlayActive && _continuousStarted && !_continuousPaused) causes.Add(PlayDisabledCause);
                if (!CanSaveCheckpoint) causes.Add(SaveCheckpointDisabledCause);
                if (!CanApplySpeed) causes.Add(ApplySpeedDisabledCause);
            }

            if (!string.IsNullOrWhiteSpace(_lastControlError))
            {
                causes.Add(_lastControlError);
            }

            return string.Join(" · ", causes.Where(item => !string.IsNullOrWhiteSpace(item)).Distinct(StringComparer.Ordinal));
        }
    }

    public bool HasControlCauses => !string.IsNullOrWhiteSpace(ControlCausesText);

    public event EventHandler? NewRunRequested;

    public event EventHandler<string>? OpenFolderRequested;

    public event EventHandler<string>? OpenConsoleRequested;

    public event EventHandler<ShellResumeRequest>? ResumeRequested;

    public event EventHandler<ShellAnalysisRequest>? AnalysisRequested;

    public bool IsSessionRunning => StackItems.Any(item => item.IsRunning);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        RefreshSnapshotCore();
        await RefreshSystemAsync(cancellationToken).ConfigureAwait(false);
        await RefreshLibraryAsync(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(PendingPackagePath))
        {
            string path = PendingPackagePath!;
            PendingPackagePath = null;
            OpenPackageFromPath(path);
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await RefreshSystemAsync(cancellationToken).ConfigureAwait(false);
        await RefreshLibraryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RefreshSystemAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            SystemPanel panel = await _facade.ReadSystemPanelAsync(cancellationToken).ConfigureAwait(false);
            ApplySystemPanel(panel);
            _systemPanelCause = string.Empty;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or InvalidOperationException
            or HttpRequestException)
        {
            _systemPanelCause = $"Panneau Système indisponible : {exception.Message}";
            RebuildStackFromSnapshot();
        }

        RebuildSystemRows();
        NotifySystemChanged();
    }

    public async Task RefreshLibraryAsync(CancellationToken cancellationToken = default)
    {
        IsBusy = true;
        try
        {
            IReadOnlyCollection<RunPlanPackRef> installedPacks = SystemPacks
                .Where(pack => pack.Valid && !string.IsNullOrWhiteSpace(pack.ContentHash))
                .Select(pack => new RunPlanPackRef(pack.Id, pack.Version, pack.ContentHash!))
                .ToList();
            _library = new RunLibraryReader(Paths.RunsRoot, Paths.PackagesRoot, installedPacks).Read();
            RebuildRows();
            if (!string.IsNullOrWhiteSpace(_selectedRunKey))
            {
                ShellRunRowViewModel? row = Runs.FirstOrDefault(item => string.Equals(item.Key, _selectedRunKey, StringComparison.Ordinal));
                if (row is null)
                {
                    SelectedRun = null;
                    Detail = null;
                    _selectedRunKey = string.Empty;
                }
                else
                {
                    await LoadDetailAsync(row, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or InvalidOperationException)
        {
            StatusMessage = $"Lecture de la bibliothèque impossible : {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> OpenRunAsync(string key, CancellationToken cancellationToken = default)
    {
        ShellRunRowViewModel? row = Runs.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal))
            ?? FilteredRuns.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));
        if (row is null)
        {
            StatusMessage = $"run introuvable dans la bibliothèque : {key}";
            return false;
        }

        _selectedRunKey = row.Key;
        SelectedRun = row;
        await LoadDetailAsync(row, cancellationToken).ConfigureAwait(false);
        return true;
    }

    public bool OpenPackageFromPath(string packagePath)
    {
        if (string.IsNullOrWhiteSpace(packagePath))
        {
            return false;
        }

        string full = Path.GetFullPath(packagePath);
        ShellRunRowViewModel? row = Runs.FirstOrDefault(item =>
            (!string.IsNullOrWhiteSpace(item.Entry.PackagePath)
             && string.Equals(Path.GetFullPath(item.Entry.PackagePath!), full, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrWhiteSpace(item.Entry.SourceDirectory)
                && string.Equals(Path.GetFullPath(item.Entry.SourceDirectory!), full, StringComparison.OrdinalIgnoreCase)));
        if (row is null)
        {
            StatusMessage = $"paquet absent de la bibliothèque : {packagePath}";
            return false;
        }

        _ = OpenRunAsync(row.Key);
        return true;
    }

    public void BackToLibrary()
    {
        Detail = null;
        SelectedRun = null;
        _selectedRunKey = string.Empty;
        RebuildRows();
    }

    public void SetFilter(string? filter)
    {
        string normalized = (filter ?? FilterAll).Trim().ToLowerInvariant();
        if (normalized is not (FilterAll or FilterRunning or FilterFinished or FilterRecoverable or FilterCheckpoints))
        {
            normalized = FilterAll;
        }

        if (string.Equals(_selectedFilter, normalized, StringComparison.Ordinal))
        {
            return;
        }

        _selectedFilter = normalized;
        OnPropertyChanged(nameof(SelectedFilter));
        OnPropertyChanged(nameof(FilterAllSelected));
        OnPropertyChanged(nameof(FilterRunningSelected));
        OnPropertyChanged(nameof(FilterFinishedSelected));
        OnPropertyChanged(nameof(FilterRecoverableSelected));
        OnPropertyChanged(nameof(FilterCheckpointsSelected));
        RebuildRows();
    }

    public async Task<bool> ToggleComponentAsync(string componentId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(componentId))
        {
            return false;
        }

        ShellStackItemViewModel? item = FindStackItem(componentId);
        bool start = item is null || !item.IsRunning;
        string? error;
        try
        {
            error = await _facade.ToggleComponentAsync(componentId, start).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            error = exception.Message;
        }

        if (string.IsNullOrWhiteSpace(error))
        {
            _componentErrors.Remove(componentId);
            SystemActionMessage = string.Empty;
        }
        else
        {
            _componentErrors[componentId] = error!;
            SystemActionMessage = $"{RoleLabelFor(componentId)} : {error}";
        }

        await RefreshSystemAsync(cancellationToken).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(error);
    }

    public async Task ToggleStackAsync(string? mode, CancellationToken cancellationToken = default)
    {
        bool start = !string.Equals(mode, "stop", StringComparison.OrdinalIgnoreCase);
        if (!start && IsContinuousActive)
        {
            await StopContinuousInternalAsync().ConfigureAwait(false);
            return;
        }

        if (!start && IsBoundedActive)
        {
            await StopBoundedAsync().ConfigureAwait(false);
            return;
        }
        string[] order = start ? ["syne", "echos", "prism-host"] : ["prism-host", "echos", "syne"];
        foreach (string componentId in order)
        {
            string? error;
            try
            {
                error = await _facade.ToggleComponentAsync(componentId, start).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                error = exception.Message;
            }

            if (string.IsNullOrWhiteSpace(error))
            {
                _componentErrors.Remove(componentId);
            }
            else
            {
                _componentErrors[componentId] = error!;
                SystemActionMessage = $"{RoleLabelFor(componentId)} : {error}";
            }
        }

        await RefreshSystemAsync(cancellationToken).ConfigureAwait(false);
    }

    public void OpenComponentConsole(string? instanceId)
    {
        if (!string.IsNullOrWhiteSpace(instanceId))
        {
            OpenConsoleRequested?.Invoke(this, instanceId!);
        }
    }

    public void OpenFolder(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
        {
            OpenFolderRequested?.Invoke(this, path!);
        }
    }

    public void OpenRunFolder()
    {
        if (!CanOpenRunFolder)
        {
            StatusMessage = OpenRunFolderDisabledCause;
            return;
        }

        OpenFolder(Detail!.FolderPath);
    }

    public void OpenAnalysis()
    {
        if (!CanOpenAnalysis)
        {
            StatusMessage = AnalysisDisabledCause;
            return;
        }

        ShellRunDetailViewModel detail = Detail!;
        string sourcePath = detail.Sheet.PackageReadable && !string.IsNullOrWhiteSpace(detail.Sheet.PackagePath)
            ? detail.Sheet.PackagePath!
            : detail.Sheet.SourcePath;
        AnalysisRequested?.Invoke(this, new ShellAnalysisRequest(sourcePath, detail.RunId, detail.Name));
    }

    public void Resume()
    {
        string? cause = ComputeResumeDisabledCause();
        if (cause is not null)
        {
            StatusMessage = cause;
            return;
        }

        RunSheetCheckpoint checkpoint = Detail!.Checkpoints.First(item => item.State == RunSheetCheckpointState.Written);
        if (!TryBuildResumeIdentity(out RunPlanCheckpointIdentity identity, out _))
        {
            StatusMessage = "identité de reprise incomplète";
            return;
        }

        ResumeRequested?.Invoke(this, new ShellResumeRequest(identity, checkpoint.CheckpointId, Detail.Title));
        StatusMessage = $"Plan de reprise préparé depuis le checkpoint « {checkpoint.CheckpointId} » — même run, même identité, même archive .livexp.";
    }

    /// <summary>Reprise depuis la Bibliothèque : ouvre le run puis sa demande de plan de reprise, ou affiche la cause.</summary>
    public async Task<bool> ResumeFromLibraryAsync(string key, CancellationToken cancellationToken = default)
    {
        RunLibraryEntry? entry = _library.Runs.FirstOrDefault(run => string.Equals(run.Key, key, StringComparison.Ordinal));
        if (entry is null)
        {
            StatusMessage = $"run introuvable dans la bibliothèque : {key}";
            return false;
        }

        string? cause = ComputeResumeCause(entry);
        if (cause is not null)
        {
            StatusMessage = cause;
            return false;
        }

        if (!await OpenRunAsync(key, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        Resume();
        return true;
    }

    public async Task<bool> AcceptLaunchRequestAsync(RunPlanLaunchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RunPlan plan;
        try
        {
            plan = ContractJson.DeserializeWithSchema<RunPlan>(request.PlanJson, PackageConstants.SchemaVersion, "runPlan");
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or IOException or InvalidOperationException or ArgumentException or SchemaNotSupportedException)
        {
            StatusMessage = $"Plan illisible : {exception.Message}";
            return false;
        }

        bool bounded = string.Equals(plan.Execution.Kind, RunPlanExecutionKinds.Bounded, StringComparison.Ordinal);
        if (IsBusy)
        {
            StatusMessage = "Lancement impossible : une opération est déjà en cours.";
            return false;
        }

        if (IsContinuousActive || IsBoundedActive)
        {
            StatusMessage = "Lancement impossible : un run est en cours — arrêtez-le avant d'en lancer un autre.";
            return false;
        }

        if (IsSessionRunning)
        {
            StatusMessage = "Lancement impossible : la pile est déjà en cours — arrêtez-la (Panneau Système) avant de lancer un run.";
            return false;
        }

        _activeRunName = string.IsNullOrWhiteSpace(plan.Identity.Name) ? "Sans nom" : plan.Identity.Name;
        _lastControlError = string.Empty;
        IsBusy = true;
        NotifyActiveChanged();
        try
        {
            if (bounded)
            {
                _boundedCts = new CancellationTokenSource();
                _boundedActive = true;
                StatusMessage = $"Démarrage du run borné « {_activeRunName} »…";
                NotifyActiveChanged();
                SynchronizationContext? context = SynchronizationContext.Current;
                ShellBoundedRunResult result = await _facade.RunBoundedAsync(
                    request.PlanJson,
                    request.OverlayJson,
                    text => PostToContext(context, () =>
                    {
                        if (_boundedActive)
                        {
                            StatusMessage = text;
                        }
                    }),
                    _boundedCts.Token).ConfigureAwait(true);
                _boundedActive = false;
                _boundedCts?.Dispose();
                _boundedCts = null;
                if (result.Succeeded)
                {
                    StatusMessage = $"Run borné « {_activeRunName} » terminé — archive .livexp présente dans la Bibliothèque ({Path.GetFileName(result.PackagePath ?? "archive")}).";
                    await RefreshSystemAsync(cancellationToken).ConfigureAwait(true);
                    await RefreshLibraryAsync(cancellationToken).ConfigureAwait(true);
                    await OpenRunByLocationAsync(result.PackagePath, null).ConfigureAwait(true);
                    return true;
                }

                if (result.Cancelled)
                {
                    StatusMessage = $"Run borné « {_activeRunName} » arrêté proprement — paquet récupérable dans la Bibliothèque.";
                    await RefreshSystemAsync(cancellationToken).ConfigureAwait(true);
                    await RefreshLibraryAsync(cancellationToken).ConfigureAwait(true);
                    await OpenRunByLocationAsync(result.PackagePath, null).ConfigureAwait(true);
                    return true;
                }

                StatusMessage = $"Lancement du run borné « {_activeRunName} » refusé : {result.Error ?? "cause inconnue"}";
                await RefreshSystemAsync(cancellationToken).ConfigureAwait(true);
                await RefreshLibraryAsync(cancellationToken).ConfigureAwait(true);
                return false;
            }

            _continuousPaused = false;
            _continuousStarted = false;
            _continuousActive = true;
            StatusMessage = $"Démarrage du run continu « {_activeRunName} » (hôte PRISM, SYNE, viewer)…";
            NotifyActiveChanged();
            ShellContinuousStartResult started;
            try
            {
                started = await _facade.StartContinuousAsync(request.PlanJson, request.OverlayJson, cancellationToken).ConfigureAwait(true);
            }
            catch (Exception exception) when (exception is IOException or InvalidOperationException or UnauthorizedAccessException or HttpRequestException)
            {
                started = new ShellContinuousStartResult(false, exception.Message, null, null);
            }

            if (!started.Succeeded)
            {
                _continuousActive = false;
                _activePackagePath = string.Empty;
                StatusMessage = $"Lancement du run continu « {_activeRunName} » refusé : {started.Error ?? "cause inconnue"}";
                await RefreshSystemAsync(cancellationToken).ConfigureAwait(true);
                await RefreshLibraryAsync(cancellationToken).ConfigureAwait(true);
                return false;
            }

            _activePackagePath = started.PackagePath ?? string.Empty;
            StatusMessage = $"Run continu « {_activeRunName} » démarré — viewer ouvert ; archive scellée à l'arrêt.";
            await RefreshSystemAsync(cancellationToken).ConfigureAwait(true);
            await RefreshLibraryAsync(cancellationToken).ConfigureAwait(true);
            string? runDirectory = string.IsNullOrWhiteSpace(started.AnalyticalRunId)
                ? null
                : Path.Combine(Paths.RunsRoot, started.AnalyticalRunId!);
            await OpenRunByLocationAsync(started.PackagePath, runDirectory).ConfigureAwait(true);
            return true;
        }
        finally
        {
            IsBusy = false;
            NotifyActiveChanged();
        }
    }

    public async Task PauseActiveRunAsync()
    {
        if (!CanPauseActive)
        {
            StatusMessage = PauseDisabledCause;
            return;
        }

        string? error = await _facade.PrismRunControlAsync("pause").ConfigureAwait(true);
        if (error is null)
        {
            _continuousPaused = true;
            _lastControlError = string.Empty;
            StatusMessage = "Run continu mis en pause.";
        }
        else
        {
            _lastControlError = $"pause refusée : {error}";
            StatusMessage = $"Pause refusée : {error}";
        }

        NotifyActiveChanged();
    }

    public async Task PlayActiveRunAsync()
    {
        if (!CanPlayActive)
        {
            StatusMessage = PlayDisabledCause;
            return;
        }

        string? error = await _facade.PrismRunControlAsync("play").ConfigureAwait(true);
        if (error is null)
        {
            _continuousPaused = false;
            _continuousStarted = true;
            _lastControlError = string.Empty;
            StatusMessage = "Run continu lancé (Play).";
        }
        else
        {
            _lastControlError = $"play refusé : {error}";
            StatusMessage = $"Play refusé : {error}";
        }

        NotifyActiveChanged();
    }

    public async Task StopActiveRunAsync()
    {
        if (!CanStopRunActive)
        {
            StatusMessage = StopRunDisabledCause;
            return;
        }

        _lastControlError = string.Empty;
        try
        {
            _ = await _facade.PrismRunControlAsync("stop").ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or HttpRequestException)
        {
            _lastControlError = $"arrêt du run : {exception.Message}";
        }

        await StopContinuousInternalAsync().ConfigureAwait(true);
    }

    public async Task StopSessionAsync()
    {
        if (!IsSessionRunning && !IsContinuousActive)
        {
            StatusMessage = "Aucun composant démarré : rien à arrêter.";
            return;
        }

        if (IsContinuousActive)
        {
            await StopContinuousInternalAsync().ConfigureAwait(true);
            return;
        }

        try
        {
            await _facade.StopPrismSessionAsync().ConfigureAwait(true);
            StatusMessage = "Session arrêtée proprement.";
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or HttpRequestException)
        {
            StatusMessage = $"Arrêt de la session en échec : {exception.Message}";
        }

        await RefreshSystemAsync().ConfigureAwait(true);
        await RefreshLibraryAsync().ConfigureAwait(true);
    }

    public Task StopBoundedAsync()
    {
        if (!CanStopBounded)
        {
            StatusMessage = StopBoundedDisabledCause;
            return Task.CompletedTask;
        }

        _boundedCts!.Cancel();
        StatusMessage = $"Arrêt du run borné « {_activeRunName} » demandé…";
        NotifyActiveChanged();
        return Task.CompletedTask;
    }

    public async Task SaveCheckpointAsync()
    {
        if (!CanSaveCheckpoint)
        {
            StatusMessage = SaveCheckpointDisabledCause;
            return;
        }

        string checkpointId = CheckpointIdText.Trim();
        string? error = await _facade.SavePrismCheckpointAsync(checkpointId).ConfigureAwait(true);
        if (error is null)
        {
            StatusMessage = $"Checkpoint « {checkpointId} » demandé ; le statut réel s'affiche dans l'onglet Checkpoints.";
            CheckpointIdText = string.Empty;
        }
        else
        {
            _lastControlError = $"checkpoint refusé : {error}";
            StatusMessage = $"Checkpoint refusé : {error}";
        }

        if (Detail is not null)
        {
            await RefreshLibraryAsync().ConfigureAwait(true);
        }

        NotifyActiveChanged();
    }

    public async Task ApplySpeedAsync()
    {
        if (!CanApplySpeed || !TryParseSpeed(SpeedText, out double ticksPerSecond))
        {
            StatusMessage = ApplySpeedDisabledCause;
            return;
        }

        string? error = await _facade.SetPrismSpeedAsync(ticksPerSecond).ConfigureAwait(true);
        if (error is null)
        {
            _lastControlError = string.Empty;
            StatusMessage = $"Cadence réglée à {ticksPerSecond.ToString("0.####", CultureInfo.InvariantCulture)} ticks/s (tick suivant).";
        }
        else
        {
            _lastControlError = $"cadence refusée : {error}";
            StatusMessage = $"Cadence refusée : {error}";
        }

        NotifyActiveChanged();
    }

    public async Task OpenSystemDrawerAsync(CancellationToken cancellationToken = default)
    {
        IsSystemDrawerOpen = true;
        await RefreshSystemAsync(cancellationToken).ConfigureAwait(false);
    }

    public void RefreshSnapshot()
    {
        RefreshSnapshotCore();
        NotifySystemChanged();
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        if (_boundedCts is not null && !_boundedCts.IsCancellationRequested)
        {
            _boundedCts.Cancel();
        }

        if (!IsSessionRunning && !IsContinuousActive)
        {
            return;
        }

        try
        {
            await _facade.StopPrismSessionAsync().ConfigureAwait(false);
            _continuousActive = false;
            _continuousPaused = false;
            _continuousStarted = false;
            SystemActionMessage = "Session arrêtée proprement avant la fermeture de la fenêtre.";
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or HttpRequestException)
        {
            SystemActionMessage = $"arrêt de la session en échec : {exception.Message}";
        }

        await RefreshSystemAsync(cancellationToken).ConfigureAwait(false);
    }

    public void SetStatusMessage(string message)
    {
        StatusMessage = message ?? string.Empty;
    }

    public ShellStackItemViewModel? FindStackItem(string componentId)
    {
        string normalized = NormalizeComponentId(componentId);
        return StackItems.FirstOrDefault(item => string.Equals(NormalizeComponentId(item.ComponentId), normalized, StringComparison.Ordinal));
    }

    private async Task LoadDetailAsync(ShellRunRowViewModel row, CancellationToken cancellationToken)
    {
        RunCheckpointList? live = null;
        string liveCause = string.Empty;
        try
        {
            RunCheckpointListResult result = await _facade.ListPrismCheckpointsAsync().ConfigureAwait(false);
            live = result.List;
            if (!string.IsNullOrWhiteSpace(result.Error))
            {
                liveCause = result.Error!;
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or HttpRequestException)
        {
            liveCause = exception.Message;
        }

        IReadOnlyCollection<RunPlanPackRef> installedPacks = SystemPacks
            .Where(pack => pack.Valid && !string.IsNullOrWhiteSpace(pack.ContentHash))
            .Select(pack => new RunPlanPackRef(pack.Id, pack.Version, pack.ContentHash!))
            .ToList();
        string sourcePath = row.Entry.PackagePath ?? row.Entry.SourceDirectory ?? row.Key;
        RunSheet sheet = _sheetReader.Read(sourcePath, row.RunId, new RunSheetReadOptions
        {
            LiveCheckpoints = live,
            InstalledPacks = installedPacks,
        });
        _liveCheckpointsCause = liveCause;
        Detail = new ShellRunDetailViewModel(row, sheet, _liveCheckpointsCause);
        NotifyResumeState();
    }

    private void ApplySystemPanel(SystemPanel panel)
    {
        _systemPanelSnapshot = panel;
        IReadOnlyList<ComponentRowViewModel> rows = SafeSnapshotRows();
        RebuildStackItems(panel, rows);
    }

    private void RefreshSnapshotCore()
    {
        IReadOnlyList<ComponentRowViewModel> rows = SafeSnapshotRows();
        if (rows.Count > 0 || _systemPanelSnapshot is null)
        {
            RebuildStackItems(_systemPanelSnapshot, rows);
        }

        SessionLogs.Clear();
        try
        {
            foreach (LogEntryViewModel line in _facade.RecentLogs())
            {
                SessionLogs.Add(line);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            SystemActionMessage = $"journal de session indisponible : {exception.Message}";
        }
    }

    private IReadOnlyList<ComponentRowViewModel> SafeSnapshotRows()
    {
        try
        {
            return _facade.SnapshotComponents();
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            _systemPanelCause = $"état des composants indisponible : {exception.Message}";
            return [];
        }
    }

    private void RebuildStackFromSnapshot()
    {
        RebuildStackItems(_systemPanelSnapshot, SafeSnapshotRows());
    }

    private void RebuildStackItems(SystemPanel? panel, IReadOnlyList<ComponentRowViewModel> rows)
    {
        var items = new List<ShellStackItemViewModel>();
        foreach ((string roleLabel, string componentId, SystemComponentRole? role) in new[]
        {
            ("SYNE", "syne", (SystemComponentRole?)SystemComponentRole.Syne),
            ("PRISM", "prism-host", SystemComponentRole.Prism),
            ("ECHOS", "echos", SystemComponentRole.Echos),
            ("Viewer", "prism-viewer", SystemComponentRole.Viewer),
        })
        {
            SystemComponentStatus? status = role is null ? null : panel?.Components.FirstOrDefault(component => component.Role == role.Value);
            ComponentRowViewModel? row = rows.FirstOrDefault(candidate => string.Equals(NormalizeComponentId(candidate.Id), NormalizeComponentId(componentId), StringComparison.Ordinal));
            string stateLabel;
            string cause;
            bool running;
            if (row is not null)
            {
                stateLabel = row.StateLabel;
                cause = row.Cause;
                running = row.IsRunning;
            }
            else if (status is not null)
            {
                stateLabel = status.StateLabel;
                cause = status.Cause;
                running = status.State is ComponentState.Actif or ComponentState.Pret or ComponentState.Demarrage or ComponentState.Suspendu;
            }
            else
            {
                stateLabel = "Absent";
                cause = "installation non trouvée";
                running = false;
            }

            _componentErrors.TryGetValue(componentId, out string? actionError);
            items.Add(new ShellStackItemViewModel
            {
                RoleLabel = roleLabel,
                ComponentId = componentId,
                Version = row?.Version is { Length: > 0 } version ? version : status?.Version ?? "—",
                StateLabel = string.IsNullOrWhiteSpace(stateLabel) ? "Inconnu" : stateLabel,
                StateColor = ColorForState(stateLabel),
                Cause = cause ?? string.Empty,
                ActionError = actionError ?? string.Empty,
                ProcessId = row?.ProcessId ?? status?.ProcessId,
                InstanceId = row?.InstanceId ?? status?.InstanceId,
                IsRunning = running,
            });
        }

        StackItems.Clear();
        foreach (ShellStackItemViewModel item in items)
        {
            StackItems.Add(item);
        }
    }

    private void RebuildSystemRows()
    {
        PathRows.Clear();
        foreach (ShellPathRow row in BuildPathRows(Paths))
        {
            PathRows.Add(row);
        }

        SystemLogs.Clear();
        if (_systemPanelSnapshot is not null)
        {
            foreach (SystemLogFile file in _systemPanelSnapshot.Logs)
            {
                SystemLogs.Add(new ShellLogItem(file));
            }
        }

        SessionLogs.Clear();
        try
        {
            foreach (LogEntryViewModel line in _facade.RecentLogs())
            {
                SessionLogs.Add(line);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            SystemActionMessage = $"journal de session indisponible : {exception.Message}";
        }
    }

    private static IEnumerable<ShellPathRow> BuildPathRows(SystemPaths paths)
    {
        yield return new ShellPathRow("Racine des données", paths.DataRoot);
        yield return new ShellPathRow("Espace de travail", paths.WorkspaceRoot);
        yield return new ShellPathRow("Paquets .livexp", paths.PackagesRoot);
        yield return new ShellPathRow("Runs", paths.RunsRoot);
        yield return new ShellPathRow("Checkpoints PRISM", paths.PrismCheckpointsRoot);
        yield return new ShellPathRow("Checkpoints SYNE", paths.SyneCheckpointsRoot);
        yield return new ShellPathRow("Journaux d'instances", paths.InstanceLogsRoot);
        yield return new ShellPathRow("Journal de session", paths.SessionJournalRoot);
    }

    private async Task StopContinuousInternalAsync()
    {
        string? packagePath = string.IsNullOrWhiteSpace(_activePackagePath) ? null : _activePackagePath;
        bool wasContinuous = _continuousActive;
        string name = _activeRunName;
        IsBusy = true;
        NotifyActiveChanged();
        try
        {
            await _facade.StopPrismSessionAsync().ConfigureAwait(true);
            _continuousActive = false;
            _continuousPaused = false;
            _continuousStarted = false;
            _activePackagePath = string.Empty;
            StatusMessage = wasContinuous
                ? $"Run continu « {name} » arrêté proprement — archive .livexp scellée dans la Bibliothèque."
                : "Session arrêtée proprement.";
            await RefreshSystemAsync().ConfigureAwait(true);
            await RefreshLibraryAsync().ConfigureAwait(true);
            if (wasContinuous)
            {
                await OpenRunByLocationAsync(packagePath, null).ConfigureAwait(true);
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or HttpRequestException)
        {
            StatusMessage = $"Arrêt de la session en échec : {exception.Message}";
        }
        finally
        {
            IsBusy = false;
            NotifyActiveChanged();
        }
    }

    private async Task OpenRunByLocationAsync(string? packagePath, string? runDirectory)
    {
        string? packageFull = string.IsNullOrWhiteSpace(packagePath) ? null : Path.GetFullPath(packagePath!);
        string? directoryFull = string.IsNullOrWhiteSpace(runDirectory) ? null : Path.GetFullPath(runDirectory!);
        ShellRunRowViewModel? row = Runs.FirstOrDefault(item => MatchesLocation(item, packageFull, directoryFull))
            ?? FilteredRuns.FirstOrDefault(item => MatchesLocation(item, packageFull, directoryFull));
        if (row is not null)
        {
            await OpenRunAsync(row.Key).ConfigureAwait(true);
        }
    }

    private static bool MatchesLocation(ShellRunRowViewModel row, string? packageFull, string? directoryFull)
    {
        if (packageFull is not null && !string.IsNullOrWhiteSpace(row.Entry.PackagePath))
        {
            try
            {
                if (string.Equals(Path.GetFullPath(row.Entry.PackagePath!), packageFull, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
            }
        }

        if (directoryFull is not null && !string.IsNullOrWhiteSpace(row.Entry.SourceDirectory))
        {
            try
            {
                if (string.Equals(Path.GetFullPath(row.Entry.SourceDirectory!), directoryFull, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
            }
        }

        return false;
    }

    private string? ComputeResumeCause(RunLibraryEntry entry)
    {
        if (!_resumeProofClosed)
        {
            return "preuve de reprise bit-à-bit REV-12 non close : reprise indisponible";
        }

        if (entry.State == RunLibraryState.EnCours)
        {
            return "reprise indisponible : run en cours";
        }

        if (!entry.IsRecoverable)
        {
            return $"reprise indisponible : run non récupérable (état {entry.StateLabel})";
        }

        if (!entry.Checkpoints.Any(checkpoint => checkpoint.Available))
        {
            return "reprise indisponible : aucun checkpoint écrit disponible";
        }

        if (entry.PackChanged)
        {
            return entry.PackChangeCause ?? "reprise refusée : pack modifié";
        }

        if (entry.Seed is null || entry.AgentCount is null)
        {
            return "reprise indisponible : graine ou population d'origine inconnue";
        }

        if (string.IsNullOrWhiteSpace(entry.PackId) || string.IsNullOrWhiteSpace(entry.PackVersion))
        {
            return "reprise indisponible : pack d'origine inconnu";
        }

        return null;
    }

    private static bool TryParseSpeed(string? text, out double ticksPerSecond)
    {
        ticksPerSecond = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
        {
            return false;
        }

        if (!double.IsFinite(value) || value <= 0 || value > 1000)
        {
            return false;
        }

        ticksPerSecond = value;
        return true;
    }

    private static void PostToContext(SynchronizationContext? context, Action action)
    {
        if (context is null)
        {
            action();
        }
        else
        {
            context.Post(_ => action(), null);
        }
    }

    private void NotifyActiveChanged()
    {
        OnPropertyChanged(nameof(IsBoundedActive));
        OnPropertyChanged(nameof(IsContinuousActive));
        OnPropertyChanged(nameof(HasActiveRun));
        OnPropertyChanged(nameof(ActiveRunText));
        OnPropertyChanged(nameof(ActiveRunArchiveText));
        OnPropertyChanged(nameof(HasActiveArchiveText));
        OnPropertyChanged(nameof(CanPauseActive));
        OnPropertyChanged(nameof(PauseDisabledCause));
        OnPropertyChanged(nameof(CanPlayActive));
        OnPropertyChanged(nameof(PlayDisabledCause));
        OnPropertyChanged(nameof(CanStopRunActive));
        OnPropertyChanged(nameof(StopRunDisabledCause));
        OnPropertyChanged(nameof(CanStopSession));
        OnPropertyChanged(nameof(StopSessionDisabledCause));
        OnPropertyChanged(nameof(CanStopBounded));
        OnPropertyChanged(nameof(StopBoundedDisabledCause));
        OnPropertyChanged(nameof(CanSaveCheckpoint));
        OnPropertyChanged(nameof(SaveCheckpointDisabledCause));
        OnPropertyChanged(nameof(CanApplySpeed));
        OnPropertyChanged(nameof(ApplySpeedDisabledCause));
        OnPropertyChanged(nameof(ControlCausesText));
        OnPropertyChanged(nameof(HasControlCauses));
        CommandManager.InvalidateRequerySuggested();
    }

    private void RebuildRows()
    {
        RunLibraryFilter filter = _selectedFilter switch
        {
            FilterRunning => RunLibraryFilter.Running,
            FilterFinished => RunLibraryFilter.Finished,
            FilterRecoverable => RunLibraryFilter.Recoverable,
            FilterCheckpoints => RunLibraryFilter.Checkpoints,
            _ => RunLibraryFilter.All,
        };

        string query = _searchText.Trim();
        IEnumerable<RunLibraryEntry> source = _library.Filter(filter);
        if (!string.IsNullOrEmpty(query))
        {
            source = source.Where(entry =>
                (entry.Name ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase)
                || entry.RunId.Contains(query, StringComparison.OrdinalIgnoreCase)
                || (entry.AnalyticalRunId ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase)
                || (entry.PackId ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase)
                || entry.StateLabel.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        Runs = _library.Runs.Select(entry => new ShellRunRowViewModel(entry, ComputeResumeCause)).ToList();
        FilteredRuns.Clear();
        foreach (RunLibraryEntry entry in source)
        {
            FilteredRuns.Add(new ShellRunRowViewModel(entry, ComputeResumeCause));
        }

        OnPropertyChanged(nameof(Runs));
        OnPropertyChanged(nameof(IsEmptyLibrary));
        OnPropertyChanged(nameof(IsFilteredEmpty));
        OnPropertyChanged(nameof(HasFilteredRuns));
        OnPropertyChanged(nameof(CountAll));
        OnPropertyChanged(nameof(CountRunning));
        OnPropertyChanged(nameof(CountFinished));
        OnPropertyChanged(nameof(CountRecoverable));
        OnPropertyChanged(nameof(CountCheckpoints));
        OnPropertyChanged(nameof(CountAllText));
        OnPropertyChanged(nameof(CountRunningText));
        OnPropertyChanged(nameof(CountFinishedText));
        OnPropertyChanged(nameof(CountRecoverableText));
        OnPropertyChanged(nameof(CountCheckpointsText));
    }

    private string? ComputeResumeDisabledCause()
    {
        if (Detail is null || SelectedRun is null)
        {
            return "aucun run sélectionné";
        }

        if (!_resumeProofClosed)
        {
            return "preuve de reprise bit-à-bit REV-12 non close : reprise indisponible";
        }

        if (!SelectedRun.IsRecoverable)
        {
            return $"reprise indisponible : run non récupérable (état {SelectedRun.StateLabel})";
        }

        if (!Detail.Checkpoints.Any(checkpoint => checkpoint.State == RunSheetCheckpointState.Written))
        {
            return "reprise indisponible : aucun checkpoint écrit disponible";
        }

        if (Detail.Sheet.PackChanged)
        {
            return Detail.Sheet.PackChangeCause ?? "reprise refusée : pack modifié";
        }

        if (!TryBuildResumeIdentity(out _, out string? identityCause))
        {
            return $"reprise indisponible : {identityCause}";
        }

        return null;
    }

    private bool TryBuildResumeIdentity(out RunPlanCheckpointIdentity identity, out string? cause)
    {
        identity = default!;
        cause = null;
        ShellRunDetailViewModel? detail = Detail;
        ShellRunRowViewModel? row = SelectedRun;
        if (detail is null || row is null)
        {
            cause = "aucun run sélectionné";
            return false;
        }

        if (row.Entry.Seed is null || row.Entry.AgentCount is null)
        {
            cause = "graine ou population d'origine inconnue";
            return false;
        }

        string packId = row.Entry.PackId ?? detail.Sheet.PackId ?? string.Empty;
        string packVersion = row.Entry.PackVersion ?? detail.Sheet.PackVersion ?? string.Empty;
        if (string.IsNullOrWhiteSpace(packId) || string.IsNullOrWhiteSpace(packVersion))
        {
            cause = "pack d'origine inconnu";
            return false;
        }

        long worldSeed = detail.Sheet.ArchivedRunPlan?.World.Seed ?? row.Entry.Seed.Value;
        bool coupled = detail.Sheet.ArchivedRunPlan?.World.Coupled ?? true;
        string runId = row.Entry.AnalyticalRunId ?? row.Entry.RunId;
        identity = new RunPlanCheckpointIdentity(
            RunId: runId,
            Name: row.Name,
            AgentCount: row.Entry.AgentCount.Value,
            Seed: row.Entry.Seed.Value,
            WorldSeed: worldSeed,
            Coupled: coupled,
            PackId: packId,
            PackVersion: packVersion,
            ContentHash: row.Entry.ContentHash ?? detail.Sheet.ContentHash);
        return true;
    }

    private void NotifySystemChanged()
    {
        OnPropertyChanged(nameof(SystemPacks));
        OnPropertyChanged(nameof(PacksCause));
        OnPropertyChanged(nameof(SystemPanelCause));
        OnPropertyChanged(nameof(HasSystemPanelCause));
        OnPropertyChanged(nameof(GlobalStateText));
        OnPropertyChanged(nameof(GlobalStateCause));
        OnPropertyChanged(nameof(IsSessionRunning));
        NotifyActiveChanged();
    }

    private void NotifyResumeState()
    {
        OnPropertyChanged(nameof(ResumeDisabledCause));
        OnPropertyChanged(nameof(CanResume));
        OnPropertyChanged(nameof(ResumeAllowedText));
        OnPropertyChanged(nameof(OpenRunFolderDisabledCause));
        OnPropertyChanged(nameof(CanOpenRunFolder));
        OnPropertyChanged(nameof(CanOpenAnalysis));
        OnPropertyChanged(nameof(AnalysisDisabledCause));
        CommandManager.InvalidateRequerySuggested();
    }

    private static string NormalizeComponentId(string componentId) => componentId switch
    {
        "prism" => "prism-host",
        "viewer" => "prism-viewer",
        _ => componentId,
    };

    private static string RoleLabelFor(string componentId) => NormalizeComponentId(componentId) switch
    {
        "syne" => "SYNE",
        "prism-host" => "PRISM",
        "echos" => "ECHOS",
        "prism-viewer" => "Viewer",
        _ => componentId,
    };

    private static string ColorForState(string? stateLabel) => stateLabel switch
    {
        "Actif" or "Prêt" => "#2ecc71",
        "Démarrage" => "#2d9bf0",
        "Défaillant" or "Échoué" => "#e05252",
        "Absent" or "Inactif" or "Non détecté" or "Indisponible" => "#9aa0aa",
        _ => "#e0a25a",
    };
}
