// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Coquille de la nouvelle interface (lot 6) : Bibliothèque, fiche Run, Panneau Système et barre de pile.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Launcher.Application;
using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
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

    IReadOnlyList<LogEntryViewModel> RecentLogs();

    string SessionLogDirectory { get; }

    Task ExportSessionLogsAsync(string destinationPath);

    IReadOnlyList<DocumentationItemViewModel> ListDocumentation();

    string ReadDocumentation(string relativePath);
}

/// <summary>Ligne de la Bibliothèque : un run et ce qui s'en lit réellement.</summary>
public sealed class ShellRunRowViewModel
{
    public ShellRunRowViewModel(RunLibraryEntry entry)
    {
        Entry = entry;
    }

    public RunLibraryEntry Entry { get; }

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

    public string ExecutionLabel => Row.ExecutionLabel;

    public string DateText => Row.DateText;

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
        ResumeCommand = new RelayCommand(Resume, () => CanResume);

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

    public RelayCommand ResumeCommand { get; }

    public event EventHandler? NewRunRequested;

    public event EventHandler<string>? OpenFolderRequested;

    public event EventHandler<string>? OpenConsoleRequested;

    public event EventHandler<ShellResumeRequest>? ResumeRequested;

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
        StatusMessage = $"Plan de reprise préparé depuis le checkpoint « {checkpoint.CheckpointId} » (exécution branchée au lot 7).";
    }

    public async Task AcceptLaunchRequestAsync(RunPlanLaunchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        string kind = request.CurrentSyneArguments.Contains("--headless", StringComparer.Ordinal)
            ? "borné · headless"
            : "continu · visible";
        StatusMessage = $"Demande de lancement préparée ({kind}) — exécution branchée au lot 7 ; aucun processus démarré.";
        await RefreshAsync(cancellationToken).ConfigureAwait(false);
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
        if (!IsSessionRunning)
        {
            return;
        }

        try
        {
            await _facade.StopPrismSessionAsync().ConfigureAwait(false);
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

        Runs = _library.Runs.Select(entry => new ShellRunRowViewModel(entry)).ToList();
        FilteredRuns.Clear();
        foreach (RunLibraryEntry entry in source)
        {
            FilteredRuns.Add(new ShellRunRowViewModel(entry));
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
    }

    private void NotifyResumeState()
    {
        OnPropertyChanged(nameof(ResumeDisabledCause));
        OnPropertyChanged(nameof(CanResume));
        OnPropertyChanged(nameof(ResumeAllowedText));
        OnPropertyChanged(nameof(OpenRunFolderDisabledCause));
        OnPropertyChanged(nameof(CanOpenRunFolder));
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
