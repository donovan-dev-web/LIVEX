// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Vue modèle principale.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using Launcher.Domain;
using Launcher.Domain.Model;
using Launcher.Protocol.Model;
using Launcher.Application;

namespace Launcher.Presentation.ViewModel;

/// <summary>
/// Vue modèle principale. Réconciliation des deux découpages :
/// la navigation latérale porte les **neuf écrans V1**, dont sept hérités de la maquette,
/// et le sélecteur de la topbar porte les quatre modes de lancement.
/// L'entrée Immersion n'existe pas : PRISM apparaît comme composant de la pile, pas comme écran.
/// La présentation ne connaît que des abstractions exposées par l'application.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IOrchestrationFacade _orchestration;
    private string _selectedNavId = NavAccueilId;
    private string _selectedMode = "Standard";
    private string _selectedProfile = WellKnownProfiles.SimulationSeule;
    private string _profileStatus = string.Empty;
    private ProfileResolution? _profileResolution;
    private string _globalState = "Inactif";
    private string _globalCause = "aucun composant démarré";
    private string _emergenceReport = string.Empty;
    private string _reportStatus = "aucun paquet ouvert";
    private string _ramPercent = "—";
    private string _cpuPercent = "—";
    private string _storagePercent = "—";
    private double _ramValue;
    private double _cpuValue;
    private double _storageValue;
    private string _campaignTitle = "Nouvelle expérience";
    private string _simulationId = WellKnownSimulations.Reference;
    private string _runCountInput = "1";
    private int _selectedTicksPerSecond = DirectTicksPerSecond;
    private string _campaignConfigJson = "{}";
    private bool _usePrismWorld;
    private bool _derivePrismWorldSeedPerRun;
    private string _prismWorldSeedInput = "42";
    private string _prismWorldContentHashInput = string.Empty;
    private string _prismWorldPackIdInput = "livex_minimal";
    private string _prismWorldPackVersionInput = "0.1.0";
    private string _tickCountInput = "1000";
    private string _agentCountInput = "50";
    private string _baseSeedInput = "42";
    private string _campaignStatus = "Configurez les paramètres puis démarrez la campagne.";
    private string _campaignProgressText = "Aucune campagne en cours.";
    private double _runTickPercent;
    private bool _hasRunTickProgress;
    private string _runTickText = string.Empty;
    private string _documentationContent = string.Empty;
    private string _documentationStatus = "Aucune documentation embarquée.";
    private string _logStatus = string.Empty;
    private string _runLogContent = string.Empty;
    private string? _runLogPackagePath;
    private DocumentationItemViewModel? _selectedDocumentation;
    private PackageLogFileViewModel? _selectedRunLog;
    private CancellationTokenSource? _campaignCancellation;
    private bool _isCampaignRunning;
    private string _prismStatus = "Aucune session PRISM en cours. Choisissez un mode, puis démarrez.";
    private string _prismControlUrl = string.Empty;
    private string _prismObserveUrl = string.Empty;
    private bool _isPrismRunning;
    private string? _prismComponentId;
    private string _selectedPrismMode = "Viewer";
    private string _prismRunState = string.Empty;
    private string _prismTicksPerSecondInput = "0.1333333333";
    private string _prismSpeedInput = "0.1333333333";
    private string _prismRestoreCheckpointId = string.Empty;
    private string _prismCheckpointId = string.Empty;

    /// <summary>Initialise la vue modèle avec la façade d'orchestration.</summary>
    public MainWindowViewModel(IOrchestrationFacade orchestration)
    {
        _orchestration = orchestration;

        NavigateCommand = new RelayCommand<string>(Navigate);
        ToggleComponentCommand = new RelayCommand<string>(ToggleComponent);
        OpenConsoleCommand = new RelayCommand<string>(OpenConsole);
        OpenAnalysisCommand = new RelayCommand<string>(_ => _analysis?.Invoke());
        StartProfileCommand = new RelayCommand<string>(
            _ => StartSelectedProfile(),
            _ => CanStartProfile);
        StopProfileCommand = new RelayCommand<string>(
            _ => StopSelectedProfile(),
            _ => _profileResolution?.StartupOrder.Count > 0);

        SessionKinds = new ObservableCollection<string> { "Console", "Standard", "Développement", "Personnaliser" };
        CustomComponents =
        [
            new("syne", "SYNE", true, () => OnCustomComponentChanged("syne")),
            new("echos", "ECHOS", false, ResolveSelectedProfile),
        ];
        OpenExperienceCommand = new RelayCommand<string>(OpenExperience);
        CreateCampaignCommand = new RelayCommand<string>(
            async _ => await RunCampaignAsync().ConfigureAwait(true),
            _ => CanCreateCampaign);
        ResumeCampaignCommand = new RelayCommand<string>(
            async packagePath => await RunCampaignAsync(packagePath).ConfigureAwait(true),
            packagePath => !IsCampaignRunning && !string.IsNullOrWhiteSpace(packagePath));
        CancelCampaignCommand = new RelayCommand<string>(
            _ => _campaignCancellation?.Cancel(),
            _ => IsCampaignRunning);
        StartPrismCommand = new RelayCommand<string>(
            async _ => await StartPrismAsync().ConfigureAwait(true),
            _ => CanStartPrism);
        StopPrismCommand = new RelayCommand<string>(
            async _ => await StopPrismAsync().ConfigureAwait(true),
            _ => IsPrismRunning);
        PrismModes = ["Hôte", "Viewer"];
        PrismPlayCommand = new RelayCommand<string>(
            async _ => await PrismControlAsync("play").ConfigureAwait(true),
            _ => CanControlPrism);
        PrismPauseCommand = new RelayCommand<string>(
            async _ => await PrismControlAsync("pause").ConfigureAwait(true),
            _ => CanControlPrism);
        PrismStopRunCommand = new RelayCommand<string>(
            async _ => await PrismControlAsync("stop").ConfigureAwait(true),
            _ => CanControlPrism);
        PrismQuitCommand = new RelayCommand<string>(
            async _ => await PrismControlAsync("quit").ConfigureAwait(true),
            _ => CanControlPrism);
        PrismSaveCheckpointCommand = new RelayCommand<string>(
            async _ => await SavePrismCheckpointAsync().ConfigureAwait(true),
            _ => CanSavePrismCheckpoint);
        PrismApplySpeedCommand = new RelayCommand<string>(
            async _ => await ApplyPrismSpeedAsync().ConfigureAwait(true),
            _ => CanControlPrism);
        DocumentationItems = new ObservableCollection<DocumentationItemViewModel>(_orchestration.ListDocumentation());
        if (DocumentationItems.Count > 0)
        {
            SelectedDocumentation = DocumentationItems[0];
        }

        ComponentInstallations = new ObservableCollection<ComponentInstallationSelectionViewModel>(
            _orchestration.ListComponentInstallations()
                .GroupBy(option => option.ComponentId, StringComparer.Ordinal)
                .Select(group => new ComponentInstallationSelectionViewModel(
                    group.Key,
                    group.Key switch
                    {
                        "syne" => "SYNE — moteur réel",
                        _ => group.First().Name,
                    },
                    group.ToArray(),
                    group.FirstOrDefault(option => option.IsActive),
                    SelectComponentInstallation)));
        ResolveSelectedProfile();
    }

    private Action<string, bool>? _lifecycle;
    private Action<string>? _console;
    private Action? _analysis;

    /// <summary>Identifiants stables des entrées de navigation.</summary>
    public const string NavAccueilId = "accueil";
    public const string NavExperiencesId = "experiences";
    public const string NavPrismId = "prism";
    public const string NavCampagnesId = "campagnes";
    public const string NavAnalyseId = "analyse";
    public const string NavRapportsId = "rapports";
    public const string NavConfigurationId = "configuration";
    public const string NavLogsId = "logs";
    public const string NavMonitoringId = "monitoring";
    public const string NavDocumentationId = "documentation";

    /// <summary>Identifiant de l'écran actif.</summary>
    public string SelectedNavId
    {
        get => _selectedNavId;
        private set
        {
            if (SetProperty(ref _selectedNavId, value))
            {
                OnPropertyChanged(nameof(SelectedNavTitle));
                OnPropertyChanged(nameof(SelectedNavIndex));
            }
        }
    }

    /// <summary>Titre de l'écran actif, affiché dans le bandeau de la vue.</summary>
    public string SelectedNavTitle => SelectedNavId switch
    {
        NavExperiencesId => "Expériences",
        NavPrismId => "PRISM",
        NavCampagnesId => "Campagnes",
        NavAnalyseId => "Analyse",
        NavRapportsId => "Rapports",
        NavConfigurationId => "Configuration",
        NavLogsId => "Logs",
        NavMonitoringId => "Monitoring",
        NavDocumentationId => "Documentation",
        _ => "Accueil",
    };

    /// <summary>Index de l'entrée active, pour la liaison de la ListBox.</summary>
    public int SelectedNavIndex
    {
        get
        {
            for (var index = 0; index < NavItems.Count; index++)
            {
                if (NavItems[index].Id == SelectedNavId)
                {
                    return index;
                }
            }

            return 0;
        }
        set
        {
            if (value >= 0 && value < NavItems.Count)
            {
                Navigate(NavItems[value].Id);
            }
        }
    }

    /// <summary>Commande de navigation latérale.</summary>
    public RelayCommand<string> NavigateCommand { get; }

    /// <summary>Entrées de la sidebar dans l'ordre V1 ; Monitoring et Documentation complètent la maquette.</summary>
    public IReadOnlyList<NavItemViewModel> NavItems { get; } =
    [
        new(NavAccueilId, "Accueil", true),
        new(NavExperiencesId, "Expériences", false),
        new(NavPrismId, "PRISM", false),
        new(NavAnalyseId, "Analyse", false),
        new(NavRapportsId, "Rapports", false),
        new(NavConfigurationId, "Configuration", false),
        new(NavLogsId, "Logs", false),
        new(NavMonitoringId, "Monitoring", false),
        new(NavDocumentationId, "Documentation", false),
    ];

    /// <summary>Commande de cycle de vie d'une carte : démarre si arrêté, arrête si démarré.</summary>
    public RelayCommand<string> ToggleComponentCommand { get; }

    /// <summary>
    /// Commande d'ouverture de la console d'un composant : le paramètre est
    /// l'identifiant d'instance, absent si le composant n'est pas démarré.
    /// </summary>
    public RelayCommand<string> OpenConsoleCommand { get; }

    /// <summary>
    /// Commande d'ouverture de la fenêtre d'analyse native :
    /// le Launcher présente l'analyse produite par ECHOS, sans interface web.
    /// </summary>
    public RelayCommand<string> OpenAnalysisCommand { get; }

    private void OpenConsole(string? instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
        {
            return;
        }

        _console?.Invoke(instanceId);
    }

    private void ToggleComponent(string? componentId)
    {
        if (componentId is null)
        {
            return;
        }

        var row = Components.FirstOrDefault(component => component.Id == componentId);
        if (string.Equals(componentId, "prism", StringComparison.Ordinal))
        {
            // La carte PRISM n'est pas un composant unique : elle pilote le mode choisi,
            // comme les boutons de l'écran PRISM (G6-04).
            _ = row is { IsRunning: true } ? StopPrismAsync() : StartPrismAsync();
            return;
        }

        var runtimeComponentId = row?.RuntimeComponentId;
        if (string.IsNullOrWhiteSpace(runtimeComponentId))
        {
            runtimeComponentId = componentId;
        }

        _lifecycle?.Invoke(runtimeComponentId, row is null || !row.IsRunning);
    }

    /// <summary>Types de session du sélecteur de la topbar.</summary>
    public ObservableCollection<string> SessionKinds { get; }

    /// <summary>Type de session actif. « Standard » est le libellé d'usage de Production.</summary>
    public string SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (SetProperty(ref _selectedMode, value))
            {
                OnPropertyChanged(nameof(ModeLabel));

                SelectedProfile = value switch
                {
                    "Console" => WellKnownProfiles.Experience,
                    "Développement" => WellKnownProfiles.Developpement,
                    "Personnaliser" => WellKnownProfiles.Personnalise,
                    _ => WellKnownProfiles.SimulationSeule,
                };
                ResolveSelectedProfile();
                RefreshFromRegistry();
            }
        }
    }

    /// <summary>Profils connus, dans l'ordre documenté.</summary>
    public IReadOnlyList<string> Profiles { get; } =
    [
        WellKnownProfiles.SimulationSeule,
        WellKnownProfiles.Analyse,
        WellKnownProfiles.AnalyseAvecTelemetrie,
        WellKnownProfiles.Experience,
        WellKnownProfiles.Developpement,
        WellKnownProfiles.Personnalise,
    ];

    /// <summary>Composants configurables du mode Personnaliser.</summary>
    public IReadOnlyList<CustomComponentSelectionViewModel> CustomComponents { get; }
    /// <summary>Installations disponibles et sélection active par composant.</summary>
    public ObservableCollection<ComponentInstallationSelectionViewModel> ComponentInstallations { get; }

    /// <summary>Nom de l'expérience à créer.</summary>
    public string CampaignTitle { get => _campaignTitle; set => UpdateCampaignField(ref _campaignTitle, value); }
    /// <summary>Identifiant de simulation communiqué au moteur.</summary>
    public string SimulationId { get => _simulationId; set => UpdateCampaignField(ref _simulationId, value); }
    /// <summary>Nombre de runs demandé : 1 = run unique, plus = série batch (graines dérivées).</summary>
    public string RunCountInput { get => _runCountInput; set => UpdateCampaignField(ref _runCountInput, value); }
    /// <summary>Horizon en ticks par run.</summary>
    public string TickCountInput { get => _tickCountInput; set => UpdateCampaignField(ref _tickCountInput, value); }
    /// <summary>Surcouche JSON partielle incluse dans la définition de campagne.</summary>
    public string CampaignConfigJson
    {
        get => _campaignConfigJson;
        set
        {
            if (SetProperty(ref _campaignConfigJson, value))
            {
                OnPropertyChanged(nameof(CampaignConfigStatus));
                OnPropertyChanged(nameof(CanCreateCampaign));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    /// <summary>Retour de validation immédiat pour la surcouche de configuration SYNE.</summary>
    public string CampaignConfigStatus =>
        TryParseCampaignConfig(CampaignConfigJson, out _, out string? error)
            ? "Surcouche JSON valide; agents initiaux et cadence sont contrôlés par les champs ci-dessus."
            : $"Surcouche JSON invalide : {error}";

    /// <summary>Active le lancement d'un PRISM Host dédié à chaque run de campagne.</summary>
    public bool UsePrismWorld
    {
        get => _usePrismWorld;
        set
        {
            if (SetProperty(ref _usePrismWorld, value))
            {
                OnPropertyChanged(nameof(CampaignWorldStatus));
                OnPropertyChanged(nameof(CanCreateCampaign));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    /// <summary>Dérive la graine PRISM de chaque run à partir de la graine de base.</summary>
    public bool DerivePrismWorldSeedPerRun
    {
        get => _derivePrismWorldSeedPerRun;
        set
        {
            if (SetProperty(ref _derivePrismWorldSeedPerRun, value))
            {
                OnPropertyChanged(nameof(CampaignWorldStatus));
                OnPropertyChanged(nameof(CanCreateCampaign));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    /// <summary>Graine fixe du monde PRISM, indépendante de la graine SYNE de chaque run.</summary>
    public string PrismWorldSeedInput
    {
        get => _prismWorldSeedInput;
        set => UpdateCampaignField(ref _prismWorldSeedInput, value);
    }

    /// <summary>Empreinte contentHash du pack PRISM à utiliser.</summary>
    public string PrismWorldContentHashInput
    {
        get => _prismWorldContentHashInput;
        set => UpdateCampaignField(ref _prismWorldContentHashInput, value);
    }

    /// <summary>Identifiant du pack installé, facultatif si un seul pack est disponible.</summary>
    public string PrismWorldPackIdInput
    {
        get => _prismWorldPackIdInput;
        set => UpdateCampaignField(ref _prismWorldPackIdInput, value);
    }

    /// <summary>Version du pack PRISM, facultative mais liée à son identifiant.</summary>
    public string PrismWorldPackVersionInput
    {
        get => _prismWorldPackVersionInput;
        set => UpdateCampaignField(ref _prismWorldPackVersionInput, value);
    }

    /// <summary>Validation des paramètres du monde PRISM avant création du paquet.</summary>
    public string CampaignWorldStatus
    {
        get
        {
            if (!UsePrismWorld)
            {
                return "Campagne SYNE seule; aucun monde PRISM ne sera lancé.";
            }

            return TryParseCampaignWorld(out _, out string? error)
                ? DerivePrismWorldSeedPerRun
                    ? "Monde PRISM valide; graine distincte et déterministe par run."
                    : "Monde PRISM valide; le même monde sera rejoué à chaque run."
                : $"Monde PRISM invalide : {error}";
        }
    }

    /// <summary>Nombre maximal de runs du format (RUN-nnnn sur quatre chiffres).</summary>
    private const int MaxRunCount = 65_535;

    /// <summary>Cadence « direct » par défaut : un run se regarde en fenêtre analytique.</summary>
    public const int DirectTicksPerSecond = 10;

    /// <summary>Vitesses proposées (ticks par seconde) : direct regardable → batch.</summary>
    public IReadOnlyList<int> TicksPerSecondOptions { get; } =
        [DirectTicksPerSecond, 100, RunEngineProfile.BatchTicksPerSecond];

    /// <summary>Vitesse d'exécution choisie, transmise au moteur et archivée dans le paquet.</summary>
    public int SelectedTicksPerSecond
    {
        get => _selectedTicksPerSecond;
        set => SetProperty(ref _selectedTicksPerSecond, value);
    }

    /// <summary>Nombre initial d'agents simulés.</summary>
    public string AgentCountInput { get => _agentCountInput; set => UpdateCampaignField(ref _agentCountInput, value); }
    /// <summary>Graine de base utilisée pour la dérivation reproductible.</summary>
    public string BaseSeedInput { get => _baseSeedInput; set => UpdateCampaignField(ref _baseSeedInput, value); }
    /// <summary>Résultat ou cause du dernier démarrage de campagne.</summary>
    public string CampaignStatus { get => _campaignStatus; private set => SetProperty(ref _campaignStatus, value); }
    /// <summary>Progression détaillée de la campagne courante.</summary>
    public string CampaignProgressText { get => _campaignProgressText; private set => SetProperty(ref _campaignProgressText, value); }
    /// <summary>Avancement du run en cours, en pourcentage des ticks (0 à 100).</summary>
    public double RunTickPercent { get => _runTickPercent; private set => SetProperty(ref _runTickPercent, value); }
    /// <summary>Vrai quand le moteur a rapporté un horizon : sans lui, aucun pourcentage n'est affiché.</summary>
    public bool HasRunTickProgress { get => _hasRunTickProgress; private set => SetProperty(ref _hasRunTickProgress, value); }
    /// <summary>Avancement du run en cours en ticks, tel que rapporté par le moteur.</summary>
    public string RunTickText { get => _runTickText; private set => SetProperty(ref _runTickText, value); }

    /// <summary>
    /// Masque l'avancement du run. Appelé à chaque changement d'état de campagne :
    /// une barre restée du run précédent afficherait un pourcentage trompeur.
    /// </summary>
    private void ResetRunTickProgress()
    {
        HasRunTickProgress = false;
        RunTickPercent = 0;
        RunTickText = string.Empty;
    }
    /// <summary>Commande de création puis d'exécution d'une campagne.</summary>
    public RelayCommand<string> CreateCampaignCommand { get; }
    /// <summary>Commande de reprise d'un paquet récupérable.</summary>
    public RelayCommand<string> ResumeCampaignCommand { get; }
    /// <summary>Commande d'annulation coopérative de la campagne active.</summary>
    public RelayCommand<string> CancelCampaignCommand { get; }
    /// <summary>Indique qu'une campagne est en cours dans cette fenêtre.</summary>
    public bool IsCampaignRunning
    {
        get => _isCampaignRunning;
        private set
        {
            if (SetProperty(ref _isCampaignRunning, value))
            {
                OnPropertyChanged(nameof(CanCreateCampaign));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
    /// <summary>Commande d'ouverture du paquet d'une expérience.</summary>
    public RelayCommand<string> OpenExperienceCommand { get; }
    /// <summary>Documents Markdown embarqués dans le Launcher.</summary>
    public ObservableCollection<DocumentationItemViewModel> DocumentationItems { get; }
    /// <summary>Document affiché dans le lecteur Markdown.</summary>
    public DocumentationItemViewModel? SelectedDocumentation
    {
        get => _selectedDocumentation;
        set
        {
            if (!SetProperty(ref _selectedDocumentation, value) || value is null)
            {
                return;
            }

            try
            {
                DocumentationContent = _orchestration.ReadDocumentation(value.RelativePath);
                DocumentationStatus = value.RelativePath;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                DocumentationContent = string.Empty;
                DocumentationStatus = $"Documentation indisponible : {exception.Message}";
            }
        }
    }
    /// <summary>Contenu du document choisi.</summary>
    public string DocumentationContent { get => _documentationContent; private set => SetProperty(ref _documentationContent, value); }
    /// <summary>État de chargement du document.</summary>
    public string DocumentationStatus { get => _documentationStatus; private set => SetProperty(ref _documentationStatus, value); }
    /// <summary>True quand les paramètres du formulaire passent les validations locales.</summary>
    public bool CanCreateCampaign =>
        !IsCampaignRunning
        && !IsExperienceLocked
        && !string.IsNullOrWhiteSpace(CampaignTitle)
        && IsSupportedSimulation
        && int.TryParse(RunCountInput, NumberStyles.None, CultureInfo.InvariantCulture, out var runs) && runs is > 0 and <= MaxRunCount
        && long.TryParse(TickCountInput, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) && ticks > 0
        && int.TryParse(AgentCountInput, NumberStyles.None, CultureInfo.InvariantCulture, out var agents) && agents >= 0
        && long.TryParse(BaseSeedInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
        && SelectedTicksPerSecond is > 0 and <= 100_000
        && TryParseCampaignConfig(CampaignConfigJson, out _, out _)
        && TryParseCampaignWorld(out _, out _);

    // Scénarios SYNE acceptés (WellKnownSimulations) : un seul, `reference`. Le
    // profil `prism` a été retiré — PRISM fournit la géométrie et les obstacles
    // de son monde, un scénario dédié n'avait plus de contenu propre.
    private bool IsSupportedSimulation => WellKnownSimulations.IsKnown(SimulationId.Trim());

    /// <summary>Commande de démarrage du moteur en mode PRISM (posture pilotée).</summary>
    public RelayCommand<string> StartPrismCommand { get; }

    /// <summary>Commande d'arrêt du moteur en mode PRISM.</summary>
    public RelayCommand<string> StopPrismCommand { get; }

    /// <summary>Modes PRISM proposés : hôte seul, ou pile complète avec viewer.</summary>
    public IReadOnlyList<string> PrismModes { get; }

    /// <summary>Mode choisi ; figé tant qu'une session tourne.</summary>
    public string SelectedPrismMode
    {
        get => _selectedPrismMode;
        set
        {
            if (IsPrismRunning || !SetProperty(ref _selectedPrismMode, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsPrismModeViewer));
            OnPropertyChanged(nameof(CanControlPrism));
            OnPropertyChanged(nameof(CanSavePrismCheckpoint));
            OnPropertyChanged(nameof(CanStartPrism));
            PrismStatus = IsPrismModeViewer
                ? "Mode viewer : la pile (hôte, SYNE, viewer) sera chargée, puis le viewer pilotera le run."
                : "Mode hôte : PRISM seul, monde préparé et horloge locale.";
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Vrai en mode viewer : c'est lui qui déclenche le run.</summary>
    public bool IsPrismModeViewer => SelectedPrismMode == "Viewer";

    /// <summary>Les commandes de run n'existent que dans le mode viewer.</summary>
    public bool CanControlPrism => IsPrismRunning && IsPrismModeViewer;

    /// <summary>Cadence maximale en ticks/s; 0,133333 donne un jour simulé par heure à 480 ticks/jour.</summary>
    public string PrismTicksPerSecondInput
    {
        get => _prismTicksPerSecondInput;
        set
        {
            if (SetProperty(ref _prismTicksPerSecondInput, value))
            {
                OnPropertyChanged(nameof(CanStartPrism));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    /// <summary>Identifiant facultatif d'un checkpoint couplé à restaurer au démarrage.</summary>
    public string PrismRestoreCheckpointId
    {
        get => _prismRestoreCheckpointId;
        set => SetProperty(ref _prismRestoreCheckpointId, value);
    }

    /// <summary>
    /// Cadence appliquée à chaud pendant le run (REV-13). Distincte de la
    /// cadence de démarrage : elle ne prend effet qu'à la frontière de tick suivante.
    /// </summary>
    public string PrismSpeedInput
    {
        get => _prismSpeedInput;
        set => SetProperty(ref _prismSpeedInput, value);
    }

    /// <summary>Identifiant du checkpoint à enregistrer lors de la prochaine frontière de tick.</summary>
    public string PrismCheckpointId
    {
        get => _prismCheckpointId;
        set
        {
            if (SetProperty(ref _prismCheckpointId, value))
            {
                OnPropertyChanged(nameof(CanSavePrismCheckpoint));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool CanStartPrism =>
        !IsPrismRunning &&
        double.TryParse(
            PrismTicksPerSecondInput,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var ticksPerSecond) &&
        double.IsFinite(ticksPerSecond) &&
        ticksPerSecond > 0;

    public bool CanSavePrismCheckpoint =>
        CanControlPrism && !string.IsNullOrWhiteSpace(PrismCheckpointId);

    /// <summary>Dernier retour de Play/Pause/Stop/Quit.</summary>
    public string PrismRunState { get => _prismRunState; private set => SetProperty(ref _prismRunState, value); }

    /// <summary>Play : le viewer demande le démarrage (ou la reprise) à l'hôte.</summary>
    public RelayCommand<string> PrismPlayCommand { get; }

    /// <summary>Pause : le viewer met le run en pause via l'hôte.</summary>
    public RelayCommand<string> PrismPauseCommand { get; }

    /// <summary>Stop : termine le run sans fermer le viewer.</summary>
    public RelayCommand<string> PrismStopRunCommand { get; }

    /// <summary>Quit : ferme la fenêtre du viewer.</summary>
    public RelayCommand<string> PrismQuitCommand { get; }

    /// <summary>Enregistre un checkpoint synchronisé au tick couplé suivant.</summary>
    public RelayCommand<string> PrismSaveCheckpointCommand { get; }

    /// <summary>Applique la cadence saisie au run couplé, au tick suivant.</summary>
    public RelayCommand<string> PrismApplySpeedCommand { get; }

    /// <summary>État du mode PRISM, affiché dans l'écran dédié.</summary>
    public string PrismStatus { get => _prismStatus; private set => SetProperty(ref _prismStatus, value); }

    /// <summary>URL de l'API de contrôle HTTP de l'hôte PRISM (prepare/ready/start).</summary>
    public string PrismControlUrl { get => _prismControlUrl; private set => SetProperty(ref _prismControlUrl, value); }

    /// <summary>URL du flux WebSocket d'observabilité (world_initialized + snapshots).</summary>
    public string PrismObserveUrl { get => _prismObserveUrl; private set => SetProperty(ref _prismObserveUrl, value); }

    /// <summary>Vrai quand une session PRISM tourne (le mode PRISM est actif).</summary>
    public bool IsPrismRunning
    {
        get => _isPrismRunning;
        private set
        {
            if (SetProperty(ref _isPrismRunning, value))
            {
                OnPropertyChanged(nameof(IsExperienceLocked));
                OnPropertyChanged(nameof(CanControlPrism));
                OnPropertyChanged(nameof(CanSavePrismCheckpoint));
                OnPropertyChanged(nameof(CanStartPrism));
                OnPropertyChanged(nameof(CanCreateCampaign));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    /// <summary>Vrai quand le mode PRISM verrouille l'écran Expériences (modes mutuellement exclusifs).</summary>
    public bool IsExperienceLocked => IsPrismRunning;

    /// <summary>
    /// Population du mode viewer : celle de l'expérience, lue sur le même champ que la
    /// campagne (« Agents initiaux »). Aucune valeur propre au viewer n'est introduite (G6-03).
    /// </summary>
    private int PrismAgentCount =>
        int.TryParse(AgentCountInput, NumberStyles.None, CultureInfo.InvariantCulture, out var agents) &&
        agents > 0
            ? agents
            : new ExperimentDefinition().AgentCount;

    /// <summary>Graine du mode viewer : celle de l'expérience (« Graine de base ») (G6-03).</summary>
    private long PrismSeed =>
        long.TryParse(BaseSeedInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed)
            ? seed
            : new ExperimentDefinition().BaseSeed;

    private async Task StartPrismAsync()
    {
        _ = double.TryParse(
            PrismTicksPerSecondInput,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var ticksPerSecond);
        PrismStatus = IsPrismModeViewer
            ? $"Chargement de la pile : hôte PRISM, SYNE ({PrismAgentCount} agents, graine {PrismSeed}), puis viewer…"
            : "Démarrage de l'hôte PRISM…";
        PrismRunState = string.Empty;
        PrismEngineStart result;
        try
        {
            result = IsPrismModeViewer
                ? await _orchestration.StartPrismViewerSessionAsync(
                    string.IsNullOrWhiteSpace(PrismRestoreCheckpointId)
                        ? null
                        : PrismRestoreCheckpointId.Trim(),
                    ticksPerSecond,
                    PrismAgentCount,
                    PrismSeed,
                    TryParseCampaignConfig(CampaignConfigJson, out _, out _)
                        ? CampaignConfigJson
                        : "{}").ConfigureAwait(true)
                : await _orchestration.StartPrismHostAsync(ticksPerSecond).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            // Un démarrage en échec est rapporté, jamais fatal (G6-06).
            result = new PrismEngineStart($"démarrage en échec : {exception.Message}", null, null, null);
        }

        if (result.Error is not null)
        {
            _prismComponentId = null;
            IsPrismRunning = false;
            PrismControlUrl = string.Empty;
            PrismObserveUrl = string.Empty;
            PrismStatus = $"PRISM indisponible : {result.Error}";
            return;
        }

        _prismComponentId = result.ComponentId;
        PrismControlUrl = result.ControlUrl ?? "—";
        PrismObserveUrl = result.ObserveUrl ?? "—";
        IsPrismRunning = true;
        PrismStatus = IsPrismModeViewer
            ? $"Pile prête, viewer ouvert. Play démarre le run sans horizon fixe à {ticksPerSecond.ToString("0.####", CultureInfo.InvariantCulture)} ticks/s maximum."
            : $"Hôte PRISM seul en cours d'exécution ({ticksPerSecond.ToString("0.####", CultureInfo.InvariantCulture)} ticks/s).";
        PrismRunState = IsPrismModeViewer ? "En attente de Play." : "Hôte seul.";
        RefreshFromRegistry();
    }

    private async Task SavePrismCheckpointAsync()
    {
        string checkpointId = PrismCheckpointId.Trim();
        string? error = await _orchestration.SavePrismCheckpointAsync(checkpointId).ConfigureAwait(true);
        PrismRunState = error is null
            ? $"Checkpoint « {checkpointId} » demandé; il sera écrit à la prochaine frontière de tick couplé."
            : $"Checkpoint refusé : {error}";
    }

    private async Task ApplyPrismSpeedAsync()
    {
        if (!double.TryParse(
                PrismSpeedInput,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var ticksPerSecond))
        {
            PrismRunState = "Cadence invalide : saisissez un nombre de ticks par seconde.";
            return;
        }

        string? error = await _orchestration.SetPrismSpeedAsync(ticksPerSecond).ConfigureAwait(true);
        PrismRunState = error is null
            ? $"Cadence réglée à {ticksPerSecond.ToString("0.####", CultureInfo.InvariantCulture)} ticks/s (tick suivant)."
            : $"Cadence refusée : {error}";
    }

    private async Task PrismControlAsync(string action)
    {
        var error = await _orchestration.PrismRunControlAsync(action).ConfigureAwait(true);
        if (error is not null)
        {
            PrismRunState = $"Commande « {action} » refusée : {error}";
            return;
        }

        PrismRunState = action switch
        {
            "play" => "Simulation en cours (ou reprise).",
            "pause" => "Simulation en pause.",
            "stop" => "Run arrêté.",
            "quit" => "Viewer fermé.",
            _ => "Commande envoyée.",
        };
    }

    /// <summary>
    /// Arrêt propre demandé par la fermeture de la fenêtre : même chemin que le
    /// bouton Arrêter, pour que le run continu laisse le même .livexp scellé.
    /// </summary>
    public Task ShutdownAsync() => IsPrismRunning ? StopPrismAsync() : Task.CompletedTask;

    private async Task StopPrismAsync()
    {
        if (_prismComponentId is null)
        {
            return;
        }

        // L'arrêt aboutit toujours à un état cohérent : un composant récalcitrant est
        // journalisé, la session repasse à l'état arrêté et le Launcher reste ouvert (G6-06).
        try
        {
            await _orchestration.StopPrismSessionAsync().ConfigureAwait(true);
            PrismStatus = "Session PRISM arrêtée. Le mode Expérience est de nouveau disponible.";
        }
        catch (Exception exception)
        {
            PrismStatus = $"Session PRISM arrêtée avec incidents : {exception.Message}";
        }
        finally
        {
            _prismComponentId = null;
            IsPrismRunning = false;
            PrismControlUrl = string.Empty;
            PrismObserveUrl = string.Empty;
            PrismRunState = string.Empty;
            RefreshFromRegistry();
        }
    }

    /// <summary>Profil sélectionné dans la vue Configuration.</summary>
    public string SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (SetProperty(ref _selectedProfile, value))
            {
                ResolveSelectedProfile();
            }
        }
    }

    /// <summary>
    /// Statut du profil sélectionné, affiché tel quel : « satisfaisable — démarrage : syne → echos »,
    /// ou les causes exactes de non-satisfaction, évaluées à chaque rafraîchissement.
    /// </summary>
    public string ProfileStatus
    {
        get => _profileStatus;
        private set => SetProperty(ref _profileStatus, value);
    }

    /// <summary>Démarre le profil sélectionné, dans son ordre de démarrage (SYNE en premier).</summary>
    public RelayCommand<string> StartProfileCommand { get; }

    /// <summary>Arrête le profil sélectionné, en ordre inverse strict.</summary>
    public RelayCommand<string> StopProfileCommand { get; }

    /// <summary>Vrai si le profil sélectionné est satisfaisable (bouton Démarrer actif).</summary>
    public bool CanStartProfile => _profileResolution is { Satisfiable: true, StartupOrder.Count: > 0 };

    /// <summary>Vrai si le profil sélectionné a des composants à arrêter (bouton Arrêter actif).</summary>
    public bool CanStopProfile => _profileResolution?.StartupOrder.Count > 0;

    private Func<IReadOnlyList<string>, bool, Task>? _profileLifecycle;

    private void OnCustomComponentChanged(string componentId)
    {
        ResolveSelectedProfile();
    }

    /// <summary>Branche l'orchestration réelle du profil (l'application réalise l'action).</summary>
    public void SetProfileLifecycleHandler(Func<IReadOnlyList<string>, bool, Task>? handler) => _profileLifecycle = handler;

    /// <summary>Résout le profil courant contre le registre et met à jour le statut affiché.</summary>
    private void ResolveSelectedProfile()
    {
        var session = SelectedMode switch
        {
            "Console" => SessionKind.Experience,
            "Développement" => SessionKind.Developpement,
            _ => SessionKind.Production,
        };

        var selectedComponents = SelectedMode == "Personnaliser"
            ? CustomComponents.Where(component => component.IsSelected)
                .Select(component => component.Id)
                .ToArray()
            : Array.Empty<string>();
        _profileResolution = _orchestration.ResolveProfile(SelectedProfile, session, selectedComponents);
        ProfileStatus = BuildProfileStatus(_profileResolution);
        OnPropertyChanged(nameof(CanStartProfile));
        OnPropertyChanged(nameof(CanStopProfile));
        CommandManager.InvalidateRequerySuggested();
    }

    private static string BuildProfileStatus(ProfileResolution resolution) =>
        resolution.Satisfiable
            ? $"Profil satisfaisable — démarrage : {string.Join(" → ", resolution.StartupOrder.Select(DisplayProfileComponent))}"
            : resolution.Problems.Count > 0
                ? string.Join(" ; ", resolution.Problems)
                : "aucun composant sélectionné (mode Personnalisé)";

    private static string DisplayProfileComponent(string componentId) => componentId switch
    {
                "syne" => "SYNE (réel)",
        "echos" => "ECHOS",
        _ => componentId,
    };

    private void StartSelectedProfile()
    {
        if (_profileResolution is not { StartupOrder.Count: > 0 } || _profileLifecycle is null)
        {
            return;
        }

        _ = _profileLifecycle.Invoke(_profileResolution.StartupOrder, true);
    }

    private void StopSelectedProfile()
    {
        if (_profileResolution is not { StartupOrder.Count: > 0 } || _profileLifecycle is null)
        {
            return;
        }

        _ = _profileLifecycle.Invoke(OrchestrationService.ShutdownOrder(_profileResolution.StartupOrder), false);
    }

    /// <summary>Libellé « Mode:… » du footer.</summary>
    public string ModeLabel => $"Mode:{SelectedMode}";

    /// <summary>État global agrégé, toujours affiché avec sa cause.</summary>
    public string GlobalState
    {
        get => _globalState;
        private set => SetProperty(ref _globalState, value);
    }

    /// <summary>Cause principale de l'état global, jamais vide sur un état dégradé.</summary>
    public string GlobalCause
    {
        get => _globalCause;
        private set => SetProperty(ref _globalCause, value);
    }

    /// <summary>Pastille du footer : verte sur un système sain, rouge sinon.</summary>
    public string SystemDotColor => GlobalState is "Sain" ? "#2ecc71" : GlobalState is "Inactif" ? "#9da6b0" : "#e05252";

    /// <summary>Texte du footer : « Système prêt » ou la cause.</summary>
    public string SystemStatusText => GlobalState is "Sain" or "Inactif" ? "Système prêt" : GlobalState;

    /// <summary>Couleur du texte du footer : vert sur un système sain, ambre sinon.</summary>
    public string SystemTextColor => GlobalState is "Sain" ? "#2ecc71" : "#e8b46a";

    /// <summary>Lignes de l'« État du système » et cartes de COMPOSANTS.</summary>
    public ObservableCollection<ComponentRowViewModel> Components { get; } = new();

    /// <summary>Ressources échantillonnées, valeurs textuelles affichées à droite des jauges.</summary>
    public string RamPercent { get => _ramPercent; private set => SetProperty(ref _ramPercent, value); }
    public string CpuPercent { get => _cpuPercent; private set => SetProperty(ref _cpuPercent, value); }
    public string StoragePercent { get => _storagePercent; private set => SetProperty(ref _storagePercent, value); }

    /// <summary>Valeurs numériques des jauges, 0–100 ; NaN rendu comme jauge vide.</summary>
    public double RamValue { get => _ramValue; private set => SetProperty(ref _ramValue, value); }
    public double CpuValue { get => _cpuValue; private set => SetProperty(ref _cpuValue, value); }
    public double StorageValue { get => _storageValue; private set => SetProperty(ref _storageValue, value); }

    /// <summary>Dernières expériences, issues des paquets de la racine.</summary>
    public ObservableCollection<ExperienceRowViewModel> Experiences { get; } = new();

    /// <summary>Journal récent, lignes brutes de session.</summary>
    public ObservableCollection<LogEntryViewModel> Logs { get; } = new();
    /// <summary>Journaux des runs du paquet sélectionné dans la vue Logs.</summary>
    public ObservableCollection<PackageLogFileViewModel> RunLogFiles { get; } = new();
    /// <summary>Journal de run affiché.</summary>
    public PackageLogFileViewModel? SelectedRunLog
    {
        get => _selectedRunLog;
        set
        {
            if (!SetProperty(ref _selectedRunLog, value))
            {
                return;
            }

            OnPropertyChanged(nameof(CanExportRunLog));
            if (value is null || _runLogPackagePath is null)
            {
                RunLogContent = string.Empty;
                return;
            }

            try
            {
                RunLogContent = _orchestration.ReadPackageRunLog(_runLogPackagePath, value.EntryPath);
                LogStatus = $"{value.RunId} — {value.Name}";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            {
                RunLogContent = string.Empty;
                LogStatus = $"Lecture du journal du run impossible : {exception.Message}";
            }
        }
    }
    /// <summary>Contenu du journal sélectionné, affiché en lecture seule.</summary>
    public string RunLogContent { get => _runLogContent; private set => SetProperty(ref _runLogContent, value); }
    public bool CanExportRunLog => SelectedRunLog is not null;
    /// <summary>Emplacement des journaux persistants de session.</summary>
    public string SessionLogDirectory => _orchestration.SessionLogDirectory;
    /// <summary>Statut de consultation ou d'export du journal complet.</summary>
    public string LogStatus { get => _logStatus; private set => SetProperty(ref _logStatus, value); }

    /// <summary>
    /// Rapport d'émergence affiché, tel que produit par ECHOS. Aucune présentation ajoutée
    /// ne porte d'information (fidélité au fichier produit).
    /// </summary>
    public string EmergenceReport
    {
        get => _emergenceReport;
        private set => SetProperty(ref _emergenceReport, value);
    }

    /// <summary>Statut de provenance du rapport affiché : fichier d'origine ou absence explicite.</summary>
    public string ReportStatus
    {
        get => _reportStatus;
        private set => SetProperty(ref _reportStatus, value);
    }

    /// <summary>Dernier paquet ouvert, pour les écrans d'analyse.</summary>
    public string? OpenedPackagePath { get; private set; }

    /// <summary>Réactualise l'état, la pile, les ressources et le journal depuis la façade.</summary>
    public void RefreshFromRegistry()
    {
        var rows = new List<ComponentRowViewModel>();
        var snapshot = _orchestration.SnapshotComponents();
        var syneRows = snapshot.Where(row => row.Id == "syne").ToArray();
        if (syneRows.Length > 0)
        {
            var engine = syneRows.FirstOrDefault(row => row.IsRunning)
                ?? syneRows.FirstOrDefault()
                ?? syneRows[0];
            var engineRow = new ComponentRowViewModel
            {
                Id = "syne",
                RuntimeComponentId = engine.Id,
                InstanceId = engine.InstanceId,
                Name = "SYNE",
                Version = engine.Version,
                Subtitle = "Moteur — réel",
                Technology = engine.Technology,
                Description = "Moteur de simulation multi-agents.",
                Accent = engine.Accent,
                IsAvailable = engine.IsAvailable,
            };
            engineRow.Update(engine.StateLabel, engine.Cause, engine.ProcessId);
            rows.Add(engineRow);
        }

        // Une seule carte PRISM (G6-04) : l'hôte et le viewer sont deux composants d'un même
        // module, pas deux cartes. La carte montre l'état de la pile ; la bascule démarre ou
        // arrête le mode choisi sur l'écran PRISM (« Hôte » ou « Hôte + viewer »).
        var prismRows = snapshot.Where(row => row.Id is "prism-host" or "prism-viewer").ToArray();
        if (prismRows.Length > 0)
        {
            var host = prismRows.FirstOrDefault(row => row.Id == "prism-host");
            var viewer = prismRows.FirstOrDefault(row => row.Id == "prism-viewer");
            var reference = prismRows.FirstOrDefault(row => row.IsRunning) ?? host ?? prismRows[0];
            var prismRow = new ComponentRowViewModel
            {
                Id = "prism",
                RuntimeComponentId = "prism",
                InstanceId = reference.InstanceId,
                Name = "PRISM",
                Version = host?.Version ?? reference.Version,
                Subtitle = IsPrismModeViewer
                    ? "Monde 2,5D — hôte + viewer"
                    : "Monde 2,5D — hôte seul",
                Technology = host?.Technology ?? reference.Technology,
                Description = IsPrismModeViewer
                    ? "Hôte autoritaire, SYNE couplé et viewer de rendu : le mode viewer ajoute le rendu au même monde."
                    : "Hôte autoritaire du monde : instantanés, flux de lecture et API de contrôle. Le mode viewer s'ajoute depuis l'écran PRISM.",
                Accent = host?.Accent ?? reference.Accent,
                IsAvailable = host is { IsAvailable: true } || viewer is { IsAvailable: true },
            };
            prismRow.Update(reference.StateLabel, reference.Cause, reference.ProcessId);
            rows.Add(prismRow);
        }

        foreach (var row in snapshot.Where(row => row.Id is not ("syne" or "prism-host" or "prism-viewer")))
        {
            rows.Add(row);
        }

        SyncComponents(rows);

        var (state, cause) = _orchestration.AggregateHealth(_profileResolution?.StartupOrder ?? ["syne"]);
        GlobalState = state;
        GlobalCause = cause;
        OnPropertyChanged(nameof(SystemDotColor));
        OnPropertyChanged(nameof(SystemStatusText));
        OnPropertyChanged(nameof(SystemTextColor));

        var resources = _orchestration.SampleResources();
        RamValue = double.IsNaN(resources.RamPercent) ? 0 : resources.RamPercent;
        CpuValue = double.IsNaN(resources.CpuPercent) ? 0 : resources.CpuPercent;
        StorageValue = double.IsNaN(resources.StoragePercent) ? 0 : resources.StoragePercent;
        RamPercent = FormatPercent(resources.RamPercent);
        CpuPercent = FormatPercent(resources.CpuPercent);
        StoragePercent = FormatPercent(resources.StoragePercent);

        SyncLogs(_orchestration.RecentLogs());

        // État des composants changé : la satisfiabilité du profil affiché aussi (verrou évalué).
        ResolveSelectedProfile();
    }

    /// <summary>
    /// Met à jour les cartes sans vider la collection. Une liste reconstruite à chaque
    /// échantillonnage retire l'ancre de défilement pendant un arrange : Avalonia lève
    /// alors « An anchor control must be a visual descendent of the ScrollContentPresenter »
    /// et ferme l'application. Seul un changement structurel remplace une ligne.
    /// </summary>
    private void SyncComponents(IReadOnlyList<ComponentRowViewModel> rows)
    {
        for (var index = Components.Count - 1; index >= 0; index--)
        {
            if (!rows.Any(row => row.Id == Components[index].Id))
            {
                Components.RemoveAt(index);
            }
        }

        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            if (index < Components.Count
                && Components[index].Id == row.Id
                && Components[index].RuntimeComponentId == row.RuntimeComponentId
                && Components[index].InstanceId == row.InstanceId)
            {
                Components[index].Update(row.StateLabel, row.Cause, row.ProcessId);
                continue;
            }

            if (index < Components.Count && Components[index].Id == row.Id)
            {
                Components[index] = row;
            }
            else
            {
                Components.Insert(index, row);
            }
        }
    }

    /// <summary>
    /// Aligne le journal sur les dernières lignes sans vider la liste : les éléments
    /// existants sont réécrits sur place, seuls les ajouts et les retraits de queue
    /// modifient la collection. L'ancre de défilement reste ainsi dans l'arbre visuel.
    /// </summary>
    private void SyncLogs(IReadOnlyList<LogEntryViewModel> entries)
    {
        while (Logs.Count > entries.Count)
        {
            Logs.RemoveAt(Logs.Count - 1);
        }

        for (var index = 0; index < entries.Count; index++)
        {
            if (index < Logs.Count)
            {
                Logs[index].Update(entries[index]);
            }
            else
            {
                Logs.Add(entries[index]);
            }
        }
    }

    /// <summary>Recharge les expériences depuis la racine des paquets.</summary>
    public void RefreshExperiences()
    {
        Experiences.Clear();
        foreach (var row in _orchestration.ListExperiences())
        {
            Experiences.Add(row);
        }
    }

    /// <summary>Affiche la progression reportée par le moteur de campagnes.</summary>
    public void UpdateCampaignProgress(CampaignProgress progress)
    {
        CampaignProgressText = $"{progress.CurrentRunId} — graine {progress.CurrentSeed} — {progress.RunsDone}/{progress.RunsTotal} terminé(s), {progress.RunsFailed} échec(s)";

        // Avancement du run, rapporté par le moteur. Sans horizon rapporté, on ne
        // montre aucun pourcentage : une barre à 0 % pour un moteur muet serait un mensonge.
        if (progress.CurrentRunProgress is not { } tick)
        {
            ResetRunTickProgress();
            return;
        }

        RunTickText = tick.MaxTicks is { } reportedMax && reportedMax > 0
            ? $"tick {tick.Tick} / {reportedMax} — {tick.AliveCount} agent(s) vivant(s) — {tick.State}"
            : $"tick {tick.Tick} — {tick.AliveCount} agent(s) vivant(s) — {tick.State}";
        if (tick.MaxTicks is { } total && total > 0)
        {
            RunTickPercent = Math.Clamp(tick.Tick * 100d / total, 0d, 100d);
            HasRunTickProgress = true;
        }
        else
        {
            RunTickPercent = 0;
            HasRunTickProgress = false;
        }
    }

    /// <summary>Navigue vers une entrée de la sidebar.</summary>
    private void Navigate(string? id)
    {
        if (id is null)
        {
            return;
        }

        SelectedNavId = id;
        if (id is NavAccueilId or NavExperiencesId or NavCampagnesId)
        {
            RefreshExperiences();
        }
    }

    private void OpenExperience(string? packagePath)
    {
        if (!string.IsNullOrWhiteSpace(packagePath))
        {
            OpenPackage(packagePath);
        }
    }

    private void UpdateCampaignField(ref string field, string value)
    {
        if (SetProperty(ref field, value))
        {
            OnPropertyChanged(nameof(CampaignWorldStatus));
            OnPropertyChanged(nameof(CanCreateCampaign));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private static bool TryParseCampaignConfig(
        string json,
        out JsonElement? config,
        out string? error)
    {
        config = null;
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "la racine doit être un objet JSON";
                return false;
            }

            foreach (string section in new[] { "agents", "simulation" })
            {
                if (root.TryGetProperty(section, out JsonElement value) &&
                    value.ValueKind != JsonValueKind.Object)
                {
                    error = $"la section « {section} » doit être un objet JSON";
                    return false;
                }
            }

            config = root.Clone();
            return true;
        }
        catch (JsonException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private bool TryParseCampaignWorld(out ExperimentWorld? world, out string? error)
    {
        world = null;
        error = null;
        if (!UsePrismWorld)
        {
            return true;
        }

        if (!long.TryParse(PrismWorldSeedInput, NumberStyles.None, CultureInfo.InvariantCulture, out long seed))
        {
            error = "la graine doit être un entier positif ou nul";
            return false;
        }

        if (DerivePrismWorldSeedPerRun
            && int.TryParse(RunCountInput, NumberStyles.None, CultureInfo.InvariantCulture, out int runCount)
            && runCount > 0
            && seed > long.MaxValue - (runCount - 1L))
        {
            error = "la dérivation des graines PRISM dépasse la limite des entiers 64 bits";
            return false;
        }

        string contentHash = PrismWorldContentHashInput.Trim();
        if (contentHash.Length is < 16 or > 128 || !contentHash.All(Uri.IsHexDigit))
        {
            error = "contentHash doit contenir de 16 à 128 caractères hexadécimaux";
            return false;
        }

        string packId = PrismWorldPackIdInput.Trim();
        string packVersion = PrismWorldPackVersionInput.Trim();
        if (packVersion.Length > 0 && packId.Length == 0)
        {
            error = "packVersion exige un packId";
            return false;
        }

        world = new ExperimentWorld
        {
            ContentHash = contentHash.ToLowerInvariant(),
            Seed = seed,
            SeedStrategy = DerivePrismWorldSeedPerRun
                ? PrismWorldSeedStrategy.Derived
                : PrismWorldSeedStrategy.Fixed,
            PackId = packId.Length == 0 ? null : packId,
            PackVersion = packVersion.Length == 0 ? null : packVersion,
        };
        return true;
    }

    private void SelectComponentInstallation(string componentId, ComponentInstallationOption option)
    {
        try
        {
            _orchestration.SetActiveInstallation(componentId, option.Location);
            foreach (var choice in ComponentInstallations.Where(choice => choice.ComponentId == componentId))
            {
                choice.UpdateActive(option.Location);
            }

            RefreshFromRegistry();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            var activeLocation = _orchestration.ListComponentInstallations()
                .FirstOrDefault(option => option.ComponentId == componentId && option.IsActive)?.Location;
            if (activeLocation is not null)
            {
                ComponentInstallations.FirstOrDefault(choice => choice.ComponentId == componentId)?.UpdateActive(activeLocation);
            }

            LogStatus = $"Sélection d'installation impossible : {exception.Message}";
        }
    }

    /// <summary>Détecte, enregistre et recharge une installation sélectionnée dans le système de fichiers.</summary>
    public void AddComponentInstallation(string location)
    {
        try
        {
            _ = _orchestration.RegisterComponentInstallation(location);
            ReloadComponentInstallations();
            RefreshFromRegistry();
            LogStatus = $"Installation enregistrée : {location}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            LogStatus = $"Installation non enregistrée : {exception.Message}";
        }
    }

    private void ReloadComponentInstallations()
    {
        var refreshed = _orchestration.ListComponentInstallations()
            .GroupBy(option => option.ComponentId, StringComparer.Ordinal)
            .Select(group => new ComponentInstallationSelectionViewModel(
                group.Key,
                group.First().Name,
                group.ToArray(),
                group.FirstOrDefault(option => option.IsActive),
                SelectComponentInstallation))
            .ToArray();
        ComponentInstallations.Clear();
        foreach (var component in refreshed)
        {
            ComponentInstallations.Add(component);
        }
    }

    private async Task RunCampaignAsync(string? resumePackagePath = null)
    {
        JsonElement? campaignConfig = null;
        ExperimentWorld? campaignWorld = null;
        if (resumePackagePath is null &&
            !TryParseCampaignConfig(CampaignConfigJson, out campaignConfig, out string? configError))
        {
            CampaignStatus = $"Surcouche de configuration invalide : {configError}";
            return;
        }

        if (resumePackagePath is null &&
            !TryParseCampaignWorld(out campaignWorld, out string? worldError))
        {
            CampaignStatus = $"Configuration du monde PRISM invalide : {worldError}";
            return;
        }

        if (resumePackagePath is null && !IsSupportedSimulation)
        {
            CampaignStatus = $"Scénario non pris en charge : SYNE accepte « {WellKnownSimulations.Reference} ».";
            return;
        }

        if (resumePackagePath is null && !CanCreateCampaign)
        {
            CampaignStatus = "Paramètres invalides : vérifiez le nom, la simulation, le nombre de runs, les ticks, les agents et la graine.";
            return;
        }

        ExperimentDefinition? definition = null;
        if (resumePackagePath is null)
        {
            definition = new ExperimentDefinition
            {
                Id = $"EXP-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}",
                Title = CampaignTitle.Trim(),
                Profile = WellKnownProfiles.Experience,
                Simulation = SimulationId.Trim(),
                // Nombre de runs explicite : 1 = run unique, > 1 = série batch à graines dérivées.
                RunCount = int.Parse(RunCountInput, NumberStyles.None, CultureInfo.InvariantCulture),
                Ticks = long.Parse(TickCountInput, NumberStyles.None, CultureInfo.InvariantCulture),
                // Cadence d'exécution demandée au moteur (10 = direct regardable,
                // 1000 = batch) — archivée dans config.resolved.json du paquet.
                TicksPerSecond = SelectedTicksPerSecond,
                AgentCount = int.Parse(AgentCountInput, NumberStyles.None, CultureInfo.InvariantCulture),
                Config = campaignConfig,
                World = campaignWorld,
                BaseSeed = long.Parse(BaseSeedInput, NumberStyles.Integer, CultureInfo.InvariantCulture),
                SeedStrategy = SeedStrategy.Derived,
                FailurePolicy = FailurePolicy.Continue,
            };
        }

        using var cancellation = new CancellationTokenSource();
        _campaignCancellation = cancellation;
        IsCampaignRunning = true;
        CampaignStatus = resumePackagePath is null ? "Création et exécution de la campagne…" : "Reprise de la campagne…";
        CampaignProgressText = "Préparation du premier run…";
        ResetRunTickProgress();
        try
        {
            var packagePath = resumePackagePath is null
                ? await _orchestration.RunCampaignAsync(
                    definition ?? throw new InvalidOperationException("la définition de campagne n'a pas été créée"),
                    cancellation.Token).ConfigureAwait(true)
                : await _orchestration.ResumeCampaignAsync(resumePackagePath, cancellation.Token).ConfigureAwait(true);
            CampaignStatus = $"Campagne terminée et scellée : {Path.GetFileName(packagePath)}";
            CampaignProgressText = "Tous les runs sont terminés.";
            ResetRunTickProgress();
            RefreshExperiences();
        }
        catch (OperationCanceledException)
        {
            CampaignStatus = "Campagne annulée ; le paquet reste récupérable et peut être repris.";
            CampaignProgressText = "La reprise relancera uniquement les runs non terminés.";
            ResetRunTickProgress();
            RefreshExperiences();
        }
        catch (CampaignStoppedException stopped)
        {
            // Politique « stop » : le runner a déjà marqué le paquet récupérable et nommé le
            // run fautif. Sans cette branche, l'exception traverserait la commande et laisserait
            // l'écran afficher « Reprise de la campagne… » indéfiniment.
            CampaignStatus = $"Campagne interrompue : {stopped.Message}";
            CampaignProgressText = $"Paquet récupérable {Path.GetFileName(stopped.PackagePath)} — la reprise relancera le run fautif.";
            ResetRunTickProgress();
            RefreshExperiences();
        }
        catch (Exception exception)
        {
            // Filet : aucun type d'incident ne doit rester silencieux, y compris ceux que le
            // filtre de cas prévus ne couvrait pas — une fin de campagne muette se lit comme un gel.
            CampaignStatus = $"Campagne interrompue : {exception.Message}";
            CampaignProgressText = "Consultez le paquet récupérable et les journaux pour reprendre ou diagnostiquer.";
            ResetRunTickProgress();
            RefreshExperiences();
        }
        finally
        {
            _campaignCancellation = null;
            IsCampaignRunning = false;
        }
    }

    /// <summary>Ouvre un paquet .livexp en lecture et affiche son rapport, tel qu'ECHOS l'a écrit.</summary>
    public void OpenPackage(string packagePath)
    {
        OpenedPackagePath = packagePath;
        SelectedNavId = NavAnalyseId;
        var result = _orchestration.ReadEmergenceReport(packagePath);
        if (result.ErrorMessage is not null)
        {
            EmergenceReport = string.Empty;
            ReportStatus = $"{Path.GetFileName(packagePath)} — lecture du paquet impossible : {result.ErrorMessage}";
            return;
        }

        if (result.Content is null)
        {
            // Sans ECHOS, aucun rapport n'est produit : l'absence est affichée, jamais remplacée.
            EmergenceReport = string.Empty;
            ReportStatus = $"{Path.GetFileName(packagePath)} — rapport d'émergence non encore produit (ECHOS indisponible ou campagne en cours)";
            return;
        }

        EmergenceReport = result.Content;
        ReportStatus = $"{Path.GetFileName(packagePath)} — rapport produit par ECHOS, affiché tel quel";
    }

    /// <summary>Expose un résultat de dialogue de fichier dans l'écran de rapport.</summary>
    public void SetReportStatus(string status) => ReportStatus = status;

    /// <summary>Expose un résultat d'action sur les journaux dans l'écran Logs.</summary>
    public void SetLogStatus(string status) => LogStatus = status;

    /// <summary>Charge les entrées stdout/stderr archivées d'un paquet.</summary>
    public void LoadPackageRunLogs(string packagePath)
    {
        _runLogPackagePath = packagePath;
        RunLogFiles.Clear();
        RunLogContent = string.Empty;
        SelectedRunLog = null;
        try
        {
            foreach (var file in _orchestration.ListPackageRunLogs(packagePath))
            {
                RunLogFiles.Add(file);
            }

            if (RunLogFiles.Count > 0)
            {
                SelectedRunLog = RunLogFiles[0];
                LogStatus = $"{RunLogFiles.Count} journal(aux) trouvé(s) dans {Path.GetFileName(packagePath)}";
            }
            else
            {
                LogStatus = $"Aucun journal de processus dans {Path.GetFileName(packagePath)}.";
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            RunLogFiles.Clear();
            LogStatus = $"Lecture des journaux du paquet impossible : {exception.Message}";
        }
    }

    /// <summary>Exporte tous les journaux de session persistés dans un fichier NDJSON.</summary>
    public async Task ExportSessionLogsAsync(string destinationPath)
    {
        try
        {
            await _orchestration.ExportSessionLogsAsync(destinationPath).ConfigureAwait(true);
            LogStatus = $"Journaux de session exportés : {destinationPath}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            LogStatus = $"Export des journaux impossible : {exception.Message}";
        }
    }

    /// <summary>Exporte le journal de run sélectionné sans extraire le paquet.</summary>
    public async Task ExportSelectedRunLogAsync(string destinationPath)
    {
        if (_runLogPackagePath is null || SelectedRunLog is null)
        {
            LogStatus = "Sélectionnez un journal de run avant l'export.";
            return;
        }

        try
        {
            await _orchestration.ExportPackageRunLogAsync(
                _runLogPackagePath,
                SelectedRunLog.EntryPath,
                destinationPath).ConfigureAwait(true);
            LogStatus = $"Journal du run exporté : {destinationPath}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            LogStatus = $"Export du journal du run impossible : {exception.Message}";
        }
    }

    /// <summary>Branche les actions de cycle de vie réalisées par l'application (G5 : session complète).</summary>
    public void SetLifecycleHandler(Action<string, bool>? handler) => _lifecycle = handler;

    /// <summary>Branche l'ouverture de console réalisée par l'application.</summary>
    public void SetConsoleHandler(Action<string>? handler) => _console = handler;

    /// <summary>Branche l'ouverture de la fenêtre d'analyse réalisée par l'application.</summary>
    public void SetAnalysisHandler(Action? handler) => _analysis = handler;

    private static string FormatPercent(double value) => double.IsNaN(value) ? "—" : $"{value:0} %";
}

/// <summary>Une entrée de la sidebar.</summary>
public sealed class NavItemViewModel(string Id, string Title, bool Selected)
{
    /// <summary>Identifiant stable de l'entrée.</summary>
    public string Id { get; } = Id;

    /// <summary>Libellé affiché.</summary>
    public string Title { get; } = Title;

    /// <summary>Vrai uniquement pour « Accueil » à l'ouverture ; la sélection réelle est portée par le VM.</summary>
    public bool InitiallySelected { get; } = Selected;
}

/// <summary>Entrée du lecteur de documentation.</summary>
public sealed record DocumentationItemViewModel(string RelativePath, string Title);

/// <summary>
/// Résultat du démarrage d'une session PRISM : les points d'accès exposés par l'hôte
/// (API de contrôle HTTP + diffusion WebSocket). `Error` non nul si le démarrage a échoué ;
/// les URLs sont alors absentes.
/// </summary>
public sealed record PrismEngineStart(string? Error, string? ComponentId, string? ControlUrl, string? ObserveUrl);

/// <summary>Un composant sélectionnable en mode Personnaliser.</summary>
public sealed class CustomComponentSelectionViewModel : ObservableObject
{
    private readonly Action _onChanged;
    private bool _isSelected;

    public CustomComponentSelectionViewModel(string id, string name, bool isSelected, Action onChanged)
    {
        Id = id;
        Name = name;
        _isSelected = isSelected;
        _onChanged = onChanged;
    }

    public string Id { get; }
    public string Name { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
            {
                _onChanged();
            }
        }
    }
}

/// <summary>Une ligne de composant : colonne d'état et carte de COMPOSANTS.</summary>
public sealed class ComponentRowViewModel : ObservableObject
{
    private string _stateLabel = string.Empty;
    private string _cause = string.Empty;
    private int? _processId;

    /// <summary>Identifiant de type (« syne », « echos », « prism »).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Identifiant réel du processus contrôlé ; peut être SYNE ou son émulateur.</summary>
    public string RuntimeComponentId { get; init; } = string.Empty;

    /// <summary>Identifiant d'instance en cours, null si le composant n'est pas démarré ; ouvre la console.</summary>
    public string? InstanceId { get; init; }

    /// <summary>Vrai si une console peut être ouverte : il faut une instance vivante.</summary>
    public bool CanOpenConsole => !string.IsNullOrEmpty(InstanceId);

    /// <summary>Nom affichable du composant.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Version déclarée.</summary>
    public string Version { get; init; } = string.Empty;

    /// <summary>Sous-titre de la carte, selon le composant.</summary>
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>Technologie affichée sur la carte.</summary>
    public string Technology { get; init; } = string.Empty;

    /// <summary>Description de la carte, deux lignes.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Couleur d'accent du composant.</summary>
    public string Accent { get; init; } = "#9aa0aa";

    /// <summary>Vrai si une installation détectée et son manifeste permettent un démarrage.</summary>
    public bool IsAvailable { get; init; }

    /// <summary>Actions permises selon la disponibilité et l'état courant.</summary>
    public bool CanStart => IsAvailable && !IsRunning;
    public bool CanStop => IsRunning;

    /// <summary>Le bouton bascule démarrer/arrêter est actif si l'une des deux actions est permise.</summary>
    public bool CanToggle => CanStart || CanStop;

    /// <summary>Libellé français de l'état, jamais la couleur seule.</summary>
    public string StateLabel { get => _stateLabel; private set => SetProperty(ref _stateLabel, value); }

    /// <summary>Cause principale, obligatoire sur un état autre qu'Inactif.</summary>
    public string Cause { get => _cause; private set => SetProperty(ref _cause, value); }

    /// <summary>PID du processus, masqué si arrêté.</summary>
    public int? ProcessId { get => _processId; private set => SetProperty(ref _processId, value); }

    /// <summary>Vrai si le composant est considéré démarré (Actif, Prêt, Démarrage, Suspendu).</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Couleur d'état : vert actif, bleu démarrage, rouge défaillant, gris arrêté.</summary>
    public string StateColor { get; private set; } = "#9da6b0";

    /// <summary>Libellé du bouton principal : « Arrêter » si démarré, « Démarrer » sinon.</summary>
    public string ToggleLabel => IsRunning ? "Arrêter" : "Démarrer";

    /// <summary>Met à jour l'état affiché et recalcule les dérivés.</summary>
    public void Update(string stateLabel, string cause, int? processId)
    {
        StateLabel = stateLabel;
        Cause = cause;
        ProcessId = processId;
        IsRunning = stateLabel is "Actif" or "Prêt" or "Démarrage" or "Suspendu";
        StateColor = stateLabel switch
        {
            "Actif" or "Prêt" => "#2ecc71",
            "Démarrage" => "#2d9bf0",
            "Défaillant" => "#e05252",
            _ => "#9da6b0",
        };
        OnPropertyChanged(nameof(ToggleLabel));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(CanStop));
        OnPropertyChanged(nameof(CanToggle));
        OnPropertyChanged(nameof(StateColor));
    }
}

/// <summary>Une ligne du tableau « Dernières expériences ».</summary>
public sealed class ExperienceRowViewModel
{
    /// <summary>Chemin du paquet source à ouvrir.</summary>
    public string PackagePath { get; init; } = string.Empty;

    /// <summary>Identifiant d'expérience.</summary>
    public string ExperimentId { get; init; } = string.Empty;

    /// <summary>Nom affiché.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Date de création, localisée.</summary>
    public string Date { get; init; } = string.Empty;

    /// <summary>Durée ou progression (« 5 runs », « 10 000 ticks »…).</summary>
    public string Duration { get; init; } = string.Empty;

    /// <summary>Statut affiché : Terminée, En cours, Récupérable.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Vrai si le statut est vert (terminée).</summary>
    public bool IsDone => Status == "Terminée";

    /// <summary>Vrai si le statut est bleu (en cours).</summary>
    public bool IsRunning => Status == "En cours";

    /// <summary>Vrai si le statut est ambre (récupérable).</summary>
    public bool IsRecoverable => Status == "Récupérable";
}

/// <summary>Une entrée du panneau « Logs récents ».</summary>
public sealed class LogEntryViewModel : ObservableObject
{
    private string _level = "Info";
    private string _message = string.Empty;
    private string _timestamp = string.Empty;

    /// <summary>Niveau : Info, Warn, Error.</summary>
    public string Level { get => _level; init => _level = value; }

    /// <summary>Message lisible.</summary>
    public string Message { get => _message; init => _message = value; }

    /// <summary>Horodatage affiché, localisé.</summary>
    public string Timestamp { get => _timestamp; init => _timestamp = value; }

    /// <summary>Réécrit la ligne sur place, pour ne pas remplacer l'élément dans la liste.</summary>
    public void Update(LogEntryViewModel source)
    {
        if (_level != source.Level)
        {
            _level = source.Level;
            OnPropertyChanged(nameof(Level));
            OnPropertyChanged(nameof(LevelColor));
        }

        if (_message != source.Message)
        {
            _message = source.Message;
            OnPropertyChanged(nameof(Message));
        }

        if (_timestamp != source.Timestamp)
        {
            _timestamp = source.Timestamp;
            OnPropertyChanged(nameof(Timestamp));
        }
    }

    /// <summary>Couleur du niveau : bleu INFO, ambre WARN, rouge ERROR.</summary>
    public string LevelColor => Level switch
    {
        "Warn" => "#f0a05a",
        "Error" => "#e05252",
        _ => "#2d9bf0",
    };
}

/// <summary>
/// Façade d'orchestration exposée à la présentation (l'application réalise cette interface
/// en adaptant le domaine). Garde la frontière : la présentation ne dépend jamais de
/// l'infrastructure ni des services concrets.
/// </summary>
public interface IOrchestrationFacade
{
    /// <summary>Progression reçue de l'exécuteur de campagnes.</summary>
    event EventHandler<CampaignProgress>? CampaignProgressChanged;
    /// <summary>Lignes de composants pour la colonne d'état et les cartes.</summary>
    IReadOnlyList<ComponentRowViewModel> SnapshotComponents();

    /// <summary>Agrégation de santé globale : état et cause principale.</summary>
    (string GlobalState, string MainCause) AggregateHealth(IReadOnlyList<string> requiredComponents);

    /// <summary>Résolution d'un profil.</summary>
    ProfileResolution ResolveProfile(string profileId, SessionKind session, IReadOnlyCollection<string>? extraComponents = null);

    /// <summary>
    /// Lit le rapport d'émergence produit par ECHOS dans un paquet.livexp
    /// le Launcher présente le fichier, sans le recalculer). Nul s'il n'est pas encore produit.
    /// </summary>
    ReportReadResult ReadEmergenceReport(string packagePath);

    /// <summary>Démarre ou arrête un composant de la pile (cycle de vie réel).</summary>
    Task<string?> ToggleComponentAsync(string componentId, bool start);

    /// <summary>Démarre l'hôte PRISM seul, monde préparé et horloge locale.</summary>
    Task<PrismEngineStart> StartPrismHostAsync(double ticksPerSecond);

    /// <summary>
    /// Charge hôte PRISM + SYNE en attente, attend la disponibilité de la pile,
    /// puis ouvre le viewer. Rend l'URL de contrôle du viewer.
    /// </summary>
    Task<PrismEngineStart> StartPrismViewerSessionAsync(
        string? restoreCheckpointId,
        double ticksPerSecond,
        int agentCount,
        long seed,
        string? configOverlayJson = null,
        RunPlanAutoSave? autoSave = null);

    /// <summary>Lit la liste fiable des checkpoints couplés et le statut réel de sauvegarde.</summary>
    Task<RunCheckpointListResult> ListPrismCheckpointsAsync();

    /// <summary>Relaye Play/Pause/Stop/Quit au viewer (qui pilote l'hôte).</summary>
    Task<string?> PrismRunControlAsync(string action);

    /// <summary>Règle la cadence du run couplé ; effet à la frontière de tick suivante.</summary>
    Task<string?> SetPrismSpeedAsync(double ticksPerSecond);

    /// <summary>Demande une sauvegarde cohérente PRISM+SYNE au prochain tick couplé achevé.</summary>
    Task<string?> SavePrismCheckpointAsync(string checkpointId);

    /// <summary>Arrête la session PRISM (viewer, SYNE, hôte).</summary>
    Task StopPrismSessionAsync();

    /// <summary>Échantillonne les ressources locales, sans métrique scientifique.</summary>
    ResourceSnapshot SampleResources();

    /// <summary>Lit les dernières lignes du journal de session.</summary>
    IReadOnlyList<LogEntryViewModel> RecentLogs();

    /// <summary>Répertoire contenant les journaux persistants de session.</summary>
    string SessionLogDirectory { get; }

    /// <summary>Exporte l'historique complet des journaux de session en NDJSON.</summary>
    Task ExportSessionLogsAsync(string destinationPath);

    /// <summary>Liste les fichiers de journal de run d'un paquet sans les extraire.</summary>
    IReadOnlyList<PackageLogFileViewModel> ListPackageRunLogs(string packagePath);

    /// <summary>Lit un fichier de journal de run autorisé du paquet.</summary>
    string ReadPackageRunLog(string packagePath, string entryPath);

    /// <summary>Exporte un fichier de journal de run autorisé du paquet.</summary>
    Task ExportPackageRunLogAsync(string packagePath, string entryPath, string destinationPath);

    /// <summary>Liste les installations valides et l'installation active par composant.</summary>
    IReadOnlyList<ComponentInstallationOption> ListComponentInstallations();

    /// <summary>Sélectionne une installation préalablement détectée du composant.</summary>
    void SetActiveInstallation(string componentId, string location);

    /// <summary>Valide, enregistre et rend persistante une installation locale.</summary>
    ComponentInstallationOption RegisterComponentInstallation(string location);

    /// <summary>Liste les expériences connues, depuis la racine des paquets.</summary>
    IReadOnlyList<ExperienceRowViewModel> ListExperiences();

    /// <summary>Exécute une campagne et renvoie le paquet scellé.</summary>
    Task<string> RunCampaignAsync(ExperimentDefinition definition, CancellationToken cancellationToken);

    /// <summary>Reprend un paquet vivant ou récupérable depuis sa définition enregistrée.</summary>
    Task<string> ResumeCampaignAsync(string packagePath, CancellationToken cancellationToken);

    /// <summary>Liste les documents Markdown distribués avec le Launcher.</summary>
    IReadOnlyList<DocumentationItemViewModel> ListDocumentation();

    /// <summary>Lit un document identifié par son chemin relatif dans la liste.</summary>
    string ReadDocumentation(string relativePath);
}

/// <summary>Échantillon de ressources locales affiché dans la colonne d'état.</summary>
public sealed record ResourceSnapshot(double RamPercent, double CpuPercent, double StoragePercent);

/// <summary>Résultat de lecture distinct de l'absence attendue du rapport.</summary>
public sealed record ReportReadResult(string? Content, string? ErrorMessage);

/// <summary>Fichier de journal d'un run stocké dans un paquet LIVEX.</summary>
public sealed record PackageLogFileViewModel(string RunId, string Name, string EntryPath);

/// <summary>Installation détectée destinée au sélecteur de configuration.</summary>
public sealed record ComponentInstallationOption(
    string ComponentId,
    string Name,
    string Version,
    string Location,
    bool IsActive);

/// <summary>Sélecteur des installations valides d'un composant.</summary>
public sealed class ComponentInstallationSelectionViewModel : ObservableObject
{
    private readonly Action<string, ComponentInstallationOption> _select;
    private ComponentInstallationOption? _selected;

    public ComponentInstallationSelectionViewModel(
        string componentId,
        string name,
        IReadOnlyList<ComponentInstallationOption> options,
        ComponentInstallationOption? selected,
        Action<string, ComponentInstallationOption> select)
    {
        ComponentId = componentId;
        Name = name;
        Options = options;
        _selected = selected;
        _select = select;
    }

    public string ComponentId { get; }
    public string Name { get; }
    public IReadOnlyList<ComponentInstallationOption> Options { get; }
    public ComponentInstallationOption? Selected
    {
        get => _selected;
        set
        {
            if (value is not null && SetProperty(ref _selected, value))
            {
                _select(ComponentId, value);
            }
        }
    }

    public void UpdateActive(string location)
    {
        var selected = Options.FirstOrDefault(option =>
            string.Equals(option.Location, location, StringComparison.OrdinalIgnoreCase));
        if (selected is not null && !Equals(_selected, selected))
        {
            SetProperty(ref _selected, selected, nameof(Selected));
        }
    }
}
