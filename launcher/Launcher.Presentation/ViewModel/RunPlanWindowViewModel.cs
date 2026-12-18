// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Vue modèle de la fenêtre « Plan de run » (lot 5) : catalogue, niveaux, recherche, validation,
//        configuration résolue en lecture, brouillons et champs verrouillés de reprise.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Launcher.Application.RunLibrary;
using Launcher.Protocol.Model;

namespace Launcher.Presentation.ViewModel;

/// <summary>Demande de lancement produite par la fenêtre ; le démarrage réel est branché au lot 7.</summary>
public sealed record RunPlanLaunchRequest(
    string PlanJson,
    string OverlayJson,
    IReadOnlyList<string> CurrentSyneArguments,
    IReadOnlyList<string> BoundedSyneArguments,
    IReadOnlyList<string> ContinuousSyneArguments,
    IReadOnlyList<string> HostArguments,
    RunPlanDraft Draft,
    string? DraftPath);

/// <summary>Un champ du catalogue affiché dans la fenêtre, avec son erreur, son verrou et sa visibilité.</summary>
public sealed class RunPlanFieldViewModel : ObservableObject
{
    private readonly RunPlanWindowViewModel _owner;
    private readonly RunPlanFieldDescriptor _descriptor;
    private string _text = string.Empty;
    private string? _selectedOption;
    private string? _error;
    private bool _isLocked;
    private string? _lockCause;
    private bool _isReadOnly;
    private bool _isActive;
    private bool _isVisible = true;

    internal RunPlanFieldViewModel(RunPlanWindowViewModel owner, RunPlanFieldDescriptor descriptor)
    {
        _owner = owner;
        _descriptor = descriptor;
        _isReadOnly = descriptor.ReadOnly;
        Options = BuildOptions(descriptor.Type);
    }

    public string Key => _descriptor.Key;

    public string Section => _descriptor.Section;

    public string Label => _descriptor.Label;

    public string Type => _descriptor.Type;

    public bool Essential => _descriptor.Essential;

    public string? Unit => _descriptor.Unit;

    public string? Minimum => _descriptor.Minimum;

    public string? Maximum => _descriptor.Maximum;

    public bool IsReadOnly
    {
        get => _isReadOnly;
        private set
        {
            if (SetProperty(ref _isReadOnly, value))
            {
                NotifyRestrictionChanged();
            }
        }
    }

    public bool IsLocked
    {
        get => _isLocked;
        private set
        {
            if (SetProperty(ref _isLocked, value))
            {
                NotifyRestrictionChanged();
            }
        }
    }

    public string? LockCause
    {
        get => _lockCause;
        private set
        {
            if (SetProperty(ref _lockCause, value))
            {
                NotifyRestrictionChanged();
            }
        }
    }

    public bool CanEdit => !IsReadOnly && !IsLocked;

    public bool IsRestricted => IsReadOnly || IsLocked;

    public string? RestrictionText => IsLocked
        ? LockCause ?? "Champ verrouillé"
        : IsReadOnly ? "Lecture seule" : null;

    public bool HasRestriction => !string.IsNullOrEmpty(RestrictionText);

    public bool IsActive
    {
        get => _isActive;
        private set => SetProperty(ref _isActive, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        internal set => SetProperty(ref _isVisible, value);
    }

    public string? Error
    {
        get => _error;
        private set
        {
            if (SetProperty(ref _error, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrEmpty(Error);

    public string Hint
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Minimum) || !string.IsNullOrWhiteSpace(Maximum))
            {
                string min = string.IsNullOrWhiteSpace(Minimum) ? "…" : Minimum!;
                string max = string.IsNullOrWhiteSpace(Maximum) ? "…" : Maximum!;
                parts.Add($"bornes {min} .. {max}");
            }

            if (!string.IsNullOrWhiteSpace(Unit))
            {
                parts.Add(Unit!);
            }

            if (Type.StartsWith("enum:", StringComparison.Ordinal))
            {
                parts.Add(" valeurs : " + string.Join(", ", Options));
            }

            return string.Join(" · ", parts);
        }
    }

    public bool IsChoice => Options.Count > 0;

    public bool IsTextControl => !IsChoice;

    public IReadOnlyList<string> Options { get; }

    public string Text
    {
        get => _text;
        set
        {
            if (!CanEdit)
            {
                _owner.RefreshFieldDisplay(Key);
                return;
            }

            if (SetProperty(ref _text, value ?? string.Empty))
            {
                _owner.SetFieldText(Key, value);
            }
        }
    }

    public string? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (!CanEdit)
            {
                _owner.RefreshFieldDisplay(Key);
                return;
            }

            if (!SetProperty(ref _selectedOption, value))
            {
                return;
            }

            if (value is not null)
            {
                _owner.SetFieldOption(Key, value);
            }
        }
    }

    internal void Sync()
    {
        RunPlanFieldState state = _owner.Draft.Field(Key);
        IsLocked = state.IsLocked;
        LockCause = state.LockCause;
        IsReadOnly = state.ReadOnly;
        IsActive = state.IsActive;

        string? raw = state.Error;
        if (string.IsNullOrWhiteSpace(raw))
        {
            Error = null;
        }
        else
        {
            string message = raw;
            string prefix = Key + " : ";
            if (message.StartsWith(prefix, StringComparison.Ordinal))
            {
                message = message[prefix.Length..];
            }

            Error = $"{Label} : {message}";
        }

        string text = _owner.DisplayTextForKey(Key);
        if (!string.Equals(_text, text, StringComparison.Ordinal))
        {
            _text = text;
            OnPropertyChanged(nameof(Text));
        }

        string? option = FormatChoice(state.Value);
        if (!string.Equals(_selectedOption, option, StringComparison.Ordinal))
        {
            _selectedOption = option;
            OnPropertyChanged(nameof(SelectedOption));
        }
    }

    private void NotifyRestrictionChanged()
    {
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(IsRestricted));
        OnPropertyChanged(nameof(RestrictionText));
        OnPropertyChanged(nameof(HasRestriction));
    }

    private string? FormatChoice(object? value) => value switch
    {
        null => null,
        bool boolean => boolean ? "true" : "false",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };

    private static IReadOnlyList<string> BuildOptions(string type)
    {
        if (string.Equals(type, "boolean", StringComparison.Ordinal))
        {
            return ["true", "false"];
        }

        if (type.StartsWith("enum:", StringComparison.Ordinal))
        {
            return type[5..]
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        return [];
    }
}

/// <summary>Section repliable du catalogue ; ses champs visibles suivent le niveau et la recherche.</summary>
public sealed class RunPlanSectionViewModel : ObservableObject
{
    private bool _isExpanded;
    private bool _isVisible = true;

    internal RunPlanSectionViewModel(string name, IReadOnlyList<RunPlanFieldViewModel> fields, bool expanded)
    {
        Name = name;
        Fields = fields;
        _isExpanded = expanded;
    }

    public string Name { get; }

    public IReadOnlyList<RunPlanFieldViewModel> Fields { get; }

    public ObservableCollection<RunPlanFieldViewModel> VisibleFields { get; } = [];

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetProperty(ref _isExpanded, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        private set => SetProperty(ref _isVisible, value);
    }

    public int VisibleCount => VisibleFields.Count;

    internal void RefreshVisible()
    {
        VisibleFields.Clear();
        foreach (RunPlanFieldViewModel field in Fields)
        {
            if (field.IsVisible)
            {
                VisibleFields.Add(field);
            }
        }

        IsVisible = VisibleFields.Count > 0;
        OnPropertyChanged(nameof(VisibleCount));
    }
}

/// <summary>
/// Vue modèle de la fenêtre « Plan de run » : toute la logique de présentation et
/// de validation est ici, sans dépendance à Avalonia. Elle s'appuie sur
/// <see cref="RunPlanDraft"/> (lot 4) et sur le catalogue <see cref="RunPlanFields"/>.
/// </summary>
public sealed class RunPlanWindowViewModel : ObservableObject
{
    private readonly RunPlanDraftStore _store;
    private readonly RunPlanLaunchContext _launchContext;
    private readonly Dictionary<string, string> _pendingText = new(StringComparer.Ordinal);
    private RunPlanDraft _draft;
    private string _searchText = string.Empty;
    private bool _showAllFields;
    private bool _showResolvedConfiguration;
    private string? _currentPath;
    private string _statusMessage = string.Empty;
    private RunPlanDraftInfo? _selectedDraft;
    private string _resolvedOverlayJson = string.Empty;
    private string _currentSyneArgumentsText = string.Empty;
    private string _boundedSyneArgumentsText = string.Empty;
    private string _continuousSyneArgumentsText = string.Empty;
    private string _hostArgumentsText = string.Empty;

    /// <summary>Initialise la fenêtre sur un plan neuf, un brouillon ou un fichier enregistré.</summary>
    public RunPlanWindowViewModel(
        RunPlanDraftStore store,
        RunPlanDraft? initialDraft = null,
        string? initialPath = null,
        RunPlanLaunchContext? launchContext = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _launchContext = launchContext ?? new RunPlanLaunchContext("launcher-config.json");
        _draft = initialDraft ?? RunPlanDraft.CreateDefault();
        if (initialDraft is null && !string.IsNullOrWhiteSpace(initialPath))
        {
            try
            {
                _draft = _store.Load(initialPath);
                _currentPath = initialPath;
                _statusMessage = $"Brouillon chargé : {initialPath}";
            }
            catch (Exception exception) when (exception is IOException
                or UnauthorizedAccessException
                or JsonException
                or InvalidDataException)
            {
                _statusMessage = $"Chargement du brouillon impossible : {exception.Message}";
            }
        }

        Fields = RunPlanFields.All
            .Select(descriptor => new RunPlanFieldViewModel(this, descriptor))
            .ToList();

        var sections = new List<RunPlanSectionViewModel>();
        bool first = true;
        foreach (IGrouping<string, RunPlanFieldViewModel> group in Fields.GroupBy(field => field.Section))
        {
            sections.Add(new RunPlanSectionViewModel(group.Key, group.ToList(), expanded: first));
            first = false;
        }

        Sections = sections;
        SaveCommand = new RelayCommand(Save, () => IsValid);
        LaunchCommand = new RelayCommand(Launch, () => IsValid);
        CancelCommand = new RelayCommand(() => RequestClose?.Invoke(this, EventArgs.Empty));
        ToggleResolvedCommand = new RelayCommand(() => ShowResolvedConfiguration = !ShowResolvedConfiguration);
        ShowEssentialCommand = new RelayCommand(() => ShowAllFields = false);
        ShowAllCommand = new RelayCommand(() => ShowAllFields = true);
        LoadSelectedDraftCommand = new RelayCommand(LoadSelectedDraft, () => SelectedDraft is { Readable: true });
        NewPlanCommand = new RelayCommand(NewPlan);
        RefreshDrafts();
        RefreshFromDraft();
    }

    /// <summary>Ouvre directement un plan de reprise avec ses champs verrouillés.</summary>
    public static RunPlanWindowViewModel ForResume(
        RunPlanDraftStore store,
        RunPlanCheckpointIdentity origin,
        string checkpointId,
        RunPlanLaunchContext? launchContext = null)
    {
        if (!TryForResume(store, origin, checkpointId, out RunPlanWindowViewModel? viewModel, out string? cause, launchContext))
        {
            throw new InvalidOperationException(cause);
        }

        return viewModel!;
    }

    /// <summary>
    /// Prépare la reprise sans exception : un plan de reprise illisible ou corrompu est refusé
    /// avec sa cause, la fenêtre n'est pas ouverte.
    /// </summary>
    public static bool TryForResume(
        RunPlanDraftStore store,
        RunPlanCheckpointIdentity origin,
        string checkpointId,
        out RunPlanWindowViewModel? viewModel,
        out string? cause,
        RunPlanLaunchContext? launchContext = null)
    {
        viewModel = null;
        cause = null;
        if (string.IsNullOrWhiteSpace(origin.RunId)
            || string.IsNullOrWhiteSpace(origin.Name)
            || origin.AgentCount <= 0
            || string.IsNullOrWhiteSpace(origin.PackId)
            || string.IsNullOrWhiteSpace(origin.PackVersion)
            || string.IsNullOrWhiteSpace(origin.ContentHash)
            || !origin.Coupled)
        {
            cause = "reprise refusée : plan de reprise incomplet (run-id, nom, population, pack, empreinte et couplage PRISM requis)";
            return false;
        }

        try
        {
            RunPlanDraft draft = RunPlanDraft.CreateForResume(origin, checkpointId);
            if (!draft.IsValid)
            {
                cause = "reprise refusée : plan de reprise illisible ou incomplet (" +
                    string.Join(" ; ", draft.Errors.Select(error => error.Message)) + ")";
                return false;
            }

            viewModel = new RunPlanWindowViewModel(store, draft, initialPath: null, launchContext: launchContext);
            viewModel.StatusMessage = $"Reprise du checkpoint « {checkpointId} » : champs d'origine verrouillés.";
            viewModel.NotifyStatus();
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException
            or ArgumentException
            or IOException
            or InvalidDataException
            or JsonException)
        {
            cause = $"reprise refusée : plan de reprise illisible ou incomplet ({exception.Message})";
            return false;
        }
    }

    /// <summary>Brouillon sous-jacent (lot 4).</summary>
    public RunPlanDraft Draft => _draft;

    /// <summary>Champs du catalogue, dans l'ordre d'affichage.</summary>
    public IReadOnlyList<RunPlanFieldViewModel> Fields { get; }

    /// <summary>Sections repliables construites depuis le catalogue.</summary>
    public IReadOnlyList<RunPlanSectionViewModel> Sections { get; }

    public RunPlanFieldViewModel NameField => Field("identity.name");

    public RunPlanFieldViewModel ExecutionKindField => Field("execution.kind");

    public ObservableCollection<RunPlanDraftInfo> Drafts { get; } = [];

    public RelayCommand SaveCommand { get; }

    public RelayCommand LaunchCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand ToggleResolvedCommand { get; }

    public RelayCommand ShowEssentialCommand { get; }

    public RelayCommand ShowAllCommand { get; }

    public RelayCommand LoadSelectedDraftCommand { get; }

    public RelayCommand NewPlanCommand { get; }

    /// <summary>Levé quand la fenêtre demande sa fermeture (Annuler).</summary>
    public event EventHandler? RequestClose;

    /// <summary>Levé quand le plan est valide et que « Lancer » a été actionné.</summary>
    public event EventHandler<RunPlanLaunchRequest>? LaunchRequested;

    /// <summary>Dernière demande de lancement produite (lecture pour les tests et le lot 7).</summary>
    public RunPlanLaunchRequest? LastLaunchRequest { get; private set; }

    public RunPlanDraftStore Store => _store;

    public string PlansRoot => _store.PlansRoot;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!SetProperty(ref _searchText, value ?? string.Empty))
            {
                return;
            }

            ApplyFilter();
            if (!string.IsNullOrWhiteSpace(_searchText))
            {
                foreach (RunPlanSectionViewModel section in Sections)
                {
                    if (section.IsVisible)
                    {
                        section.IsExpanded = true;
                    }
                }
            }
        }
    }

    /// <summary>Faux = présentation Essentiel ; vrai = présentation Tout.</summary>
    public bool ShowAllFields
    {
        get => _showAllFields;
        set
        {
            if (!SetProperty(ref _showAllFields, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsEssentialOnly));
            ApplyFilter();
            if (value)
            {
                foreach (RunPlanSectionViewModel section in Sections)
                {
                    section.IsExpanded = true;
                }
            }
            else
            {
                for (int index = 0; index < Sections.Count; index++)
                {
                    Sections[index].IsExpanded = index == 0;
                }
            }
        }
    }

    public bool IsEssentialOnly => !ShowAllFields;

    public bool ShowResolvedConfiguration
    {
        get => _showResolvedConfiguration;
        set => SetProperty(ref _showResolvedConfiguration, value);
    }

    public string? CurrentPath
    {
        get => _currentPath;
        private set
        {
            if (SetProperty(ref _currentPath, value))
            {
                OnPropertyChanged(nameof(HasCurrentPath));
            }
        }
    }

    public bool HasCurrentPath => !string.IsNullOrEmpty(CurrentPath);

    public RunPlanDraftInfo? SelectedDraft
    {
        get => _selectedDraft;
        set
        {
            if (SetProperty(ref _selectedDraft, value))
            {
                OnPropertyChanged(nameof(SelectedDraftWarning));
                OnPropertyChanged(nameof(HasSelectedDraftWarning));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    /// <summary>Cause visible du brouillon sélectionné quand il est illisible ; vide sinon.</summary>
    public string SelectedDraftWarning => SelectedDraft is { Readable: false }
        ? SelectedDraft.Cause ?? "brouillon illisible"
        : string.Empty;

    public bool HasSelectedDraftWarning => !string.IsNullOrWhiteSpace(SelectedDraftWarning);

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

    public bool IsValid => _draft.IsValid;

    public bool IsInvalid => !_draft.IsValid;

    /// <summary>Résumé du plan : « Valide · … » ou compte des erreurs.</summary>
    public string SummaryText
    {
        get
        {
            if (!_draft.IsValid)
            {
                return $"Non valide — {_draft.Errors.Count} erreur(s)";
            }

            RunPlan plan = _draft.Plan;
            string pack = $"{plan.World.PackId} {plan.World.PackVersion}".Trim();
            if (string.Equals(plan.Execution.Kind, RunPlanExecutionKinds.Continuous, StringComparison.Ordinal))
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"Valide · {plan.Population.AgentCount} agents · continu · cadence max {plan.Execution.MaxTicksPerSecond.ToString("R", CultureInfo.InvariantCulture)} t/s · pack {pack} · graine {plan.Population.Seed}");
            }

            return string.Create(
                CultureInfo.InvariantCulture,
                $"Valide · {plan.Population.AgentCount} agents · {plan.Execution.RunCount} run(s) × {plan.Execution.TicksPerRun} ticks · {plan.Execution.TicksPerSecond} t/s · pack {pack} · graine {plan.Population.Seed}");
        }
    }

    /// <summary>Cause écrite des actions désactivées, vide si le plan est valide.</summary>
    public string DisabledCause
    {
        get
        {
            if (_draft.IsValid)
            {
                return string.Empty;
            }

            var details = _draft.Errors
                .Select(error =>
                {
                    string label = Fields.FirstOrDefault(item => string.Equals(item.Key, error.FieldKey, StringComparison.Ordinal))?.Label ?? error.FieldKey;
                    string message = error.Message;
                    string prefix = error.FieldKey + " : ";
                    if (message.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        message = message[prefix.Length..];
                    }

                    return $"{label} : {message}";
                })
                .Distinct(StringComparer.Ordinal);
            return "Enregistrement et lancement indisponibles : " + string.Join(" ; ", details);
        }
    }

    public string ResolvedOverlayJson
    {
        get => _resolvedOverlayJson;
        private set => SetProperty(ref _resolvedOverlayJson, value);
    }

    public string CurrentSyneArgumentsText
    {
        get => _currentSyneArgumentsText;
        private set => SetProperty(ref _currentSyneArgumentsText, value);
    }

    public string BoundedSyneArgumentsText
    {
        get => _boundedSyneArgumentsText;
        private set => SetProperty(ref _boundedSyneArgumentsText, value);
    }

    public string ContinuousSyneArgumentsText
    {
        get => _continuousSyneArgumentsText;
        private set => SetProperty(ref _continuousSyneArgumentsText, value);
    }

    public string HostArgumentsText
    {
        get => _hostArgumentsText;
        private set => SetProperty(ref _hostArgumentsText, value);
    }

    public RunPlanFieldViewModel Field(string key) =>
        Fields.FirstOrDefault(field => string.Equals(field.Key, key, StringComparison.Ordinal))
        ?? throw new KeyNotFoundException($"champ de plan inconnu : {key}");

    /// <summary>Change un champ depuis son texte ; une saisie non convertible reste affichée avec son erreur.</summary>
    internal void RefreshFieldDisplay(string key)
    {
        RunPlanFieldViewModel? field = Fields.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));
        field?.Sync();
    }

    internal void SetFieldText(string key, string? text)
    {
        RunPlanFieldState state = _draft.Field(key);
        if (state.IsLocked || state.ReadOnly)
        {
            return;
        }

        bool applied = _draft.TrySetText(key, text, out _);
        if (applied)
        {
            _pendingText.Remove(key);
        }
        else
        {
            _pendingText[key] = text ?? string.Empty;
        }

        RefreshFromDraft();
    }

    internal void SetFieldOption(string key, string value)
    {
        RunPlanFieldState state = _draft.Field(key);
        if (state.IsLocked || state.ReadOnly)
        {
            return;
        }

        _pendingText.Remove(key);
        _draft.TrySetText(key, value, out _);
        RefreshFromDraft();
    }

    internal string DisplayTextForKey(string key)
    {
        if (_pendingText.TryGetValue(key, out string? pending))
        {
            return pending;
        }

        object? value = _draft.Field(key).Value;
        return value switch
        {
            null => string.Empty,
            bool boolean => boolean ? "true" : "false",
            IEnumerable<long> seeds => string.Join(", ", seeds.Select(seed => seed.ToString(CultureInfo.InvariantCulture))),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty,
        };
    }

    /// <summary>Enregistre le brouillon dans le dossier des plans (jamais dans un dossier de run).</summary>
    public void Save()
    {
        if (!_draft.IsValid)
        {
            StatusMessage = DisabledCause;
            return;
        }

        try
        {
            RunPlanDraftInfo info = _store.Save(_draft);
            CurrentPath = info.FilePath;
            StatusMessage = $"Plan enregistré : {info.FilePath}";
            RefreshDrafts();
            SelectedDraft = Drafts.FirstOrDefault(draft => string.Equals(draft.FilePath, info.FilePath, StringComparison.Ordinal));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            StatusMessage = $"Enregistrement impossible : {exception.Message}";
        }
    }

    /// <summary>Recharge un brouillon enregistré ; remplace le plan courant sans toucher au run.</summary>
    public bool LoadDraft(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            RunPlanDraft loaded = _store.Load(path);
            _draft = loaded;
            _pendingText.Clear();
            CurrentPath = path;
            StatusMessage = $"Brouillon chargé : {path}";
            RefreshFromDraft();
            return true;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or JsonException
            or InvalidDataException)
        {
            StatusMessage = $"Chargement du brouillon impossible : {exception.Message}";
            return false;
        }
    }

    public void LoadSelectedDraft()
    {
        if (SelectedDraft is { Readable: true } info)
        {
            LoadDraft(info.FilePath);
        }
    }

    /// <summary>Revient à un plan neuf chargé avec les défauts du catalogue.</summary>
    public void NewPlan()
    {
        _draft = RunPlanDraft.CreateDefault();
        _pendingText.Clear();
        CurrentPath = null;
        LastLaunchRequest = null;
        StatusMessage = "Nouveau plan chargé avec les défauts du catalogue.";
        RefreshFromDraft();
    }

    /// <summary>Prépare la demande de lancement et la publie (le démarrage réel est au lot 7).</summary>
    public void Launch()
    {
        if (!_draft.IsValid)
        {
            StatusMessage = DisabledCause;
            return;
        }

        var request = new RunPlanLaunchRequest(
            _draft.ToJson(),
            _draft.EngineConfigOverlayJson(),
            _draft.BuildSyneArguments(_launchContext),
            BuildArgumentsForKind(RunPlanExecutionKinds.Bounded),
            BuildArgumentsForKind(RunPlanExecutionKinds.Continuous),
            _draft.BuildPrismHostArguments(new RunPlanHostContext(_launchContext.PrismContentDirectory)),
            _draft,
            CurrentPath);
        LastLaunchRequest = request;
        LaunchRequested?.Invoke(this, request);
        StatusMessage = "Demande de lancement préparée — démarrage en cours…";
        NotifyStatus();
    }

    /// <summary>Rapporte dans la fenêtre le résultat du démarrage réel décidé par la coquille.</summary>
    public void SetLaunchOutcome(string message)
    {
        StatusMessage = message ?? string.Empty;
        NotifyStatus();
    }

    public void RefreshDrafts()
    {
        RunPlanDraftInfo? previous = SelectedDraft;
        Drafts.Clear();
        foreach (RunPlanDraftInfo draft in _store.ListDrafts())
        {
            Drafts.Add(draft);
        }

        SelectedDraft = previous is null
            ? null
            : Drafts.FirstOrDefault(draft => string.Equals(draft.FilePath, previous.FilePath, StringComparison.Ordinal));
        CommandManager.InvalidateRequerySuggested();
    }

    private void RefreshFromDraft()
    {
        foreach (RunPlanFieldViewModel field in Fields)
        {
            field.Sync();
        }

        ApplyFilter();
        RefreshPreview();
        OnPropertyChanged(nameof(IsValid));
        OnPropertyChanged(nameof(IsInvalid));
        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(DisabledCause));
        CommandManager.InvalidateRequerySuggested();
    }

    private void ApplyFilter()
    {
        string query = _searchText.Trim();
        foreach (RunPlanFieldViewModel field in Fields)
        {
            bool matchesSearch = string.IsNullOrEmpty(query)
                || field.Label.Contains(query, StringComparison.OrdinalIgnoreCase)
                || field.Key.Contains(query, StringComparison.OrdinalIgnoreCase);
            field.IsVisible = field.IsActive && matchesSearch && (_showAllFields || field.Essential);
        }

        foreach (RunPlanSectionViewModel section in Sections)
        {
            section.RefreshVisible();
        }
    }

    private void RefreshPreview()
    {
        ResolvedOverlayJson = FormatJson(_draft.EngineConfigOverlayJson());
        IReadOnlyList<string> current = _draft.BuildSyneArguments(_launchContext);
        CurrentSyneArgumentsText = FormatArguments(current);
        BoundedSyneArgumentsText = FormatArguments(BuildArgumentsForKind(RunPlanExecutionKinds.Bounded));
        ContinuousSyneArgumentsText = FormatArguments(BuildArgumentsForKind(RunPlanExecutionKinds.Continuous));
        HostArgumentsText = FormatArguments(_draft.BuildPrismHostArguments(new RunPlanHostContext(_launchContext.PrismContentDirectory)));
    }

    private IReadOnlyList<string> BuildArgumentsForKind(string kind)
    {
        try
        {
            RunPlanDraft clone = RunPlanDraft.FromJson(_draft.ToJson());
            if (!string.Equals(clone.Plan.Execution.Kind, kind, StringComparison.Ordinal))
            {
                clone.TrySetText("execution.kind", kind, out _);
            }

            return clone.BuildSyneArguments(_launchContext);
        }
        catch (Exception exception) when (exception is IOException
            or JsonException
            or InvalidDataException
            or InvalidOperationException
            or ArgumentException)
        {
            return [$"(indisponible : {exception.Message})"];
        }
    }

    private static string FormatArguments(IReadOnlyList<string> arguments) =>
        string.Join(" ", arguments.Select(argument =>
            argument.Any(char.IsWhiteSpace) ? $"\"{argument.Replace("\"", "\\\"")}\"" : argument));

    private static string FormatJson(string json)
    {
        try
        {
            JsonNode? node = JsonNode.Parse(json);
            return node?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? json;
        }
        catch (JsonException)
        {
            return json;
        }
    }

    private void NotifyStatus()
    {
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(HasStatus));
    }
}
