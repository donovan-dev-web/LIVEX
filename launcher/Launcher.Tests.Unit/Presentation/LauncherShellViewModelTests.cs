// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests unitaires de la coquille (lot 6) : Bibliothèque, fiche Run, Panneau Système, barre de pile, reprise.

using System.Text;
using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
using Launcher.Package;
using Launcher.Presentation.ViewModel;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.Presentation;

public sealed class LauncherShellViewModelTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"livex-shell-{Guid.NewGuid():N}");
    private readonly string _workspaceRoot;
    private readonly string _packagesRoot;
    private readonly string _runsRoot;
    private readonly string _checkpointsRoot;
    private readonly SystemPaths _paths;

    public LauncherShellViewModelTests()
    {
        _workspaceRoot = Path.Combine(_root, "workspace");
        _packagesRoot = Path.Combine(_root, "packages");
        _runsRoot = Path.Combine(_workspaceRoot, "runs");
        _checkpointsRoot = Path.Combine(_workspaceRoot, "checkpoints");
        Directory.CreateDirectory(_runsRoot);
        Directory.CreateDirectory(_packagesRoot);
        Directory.CreateDirectory(_checkpointsRoot);
        _paths = new SystemPaths(
            _root,
            _workspaceRoot,
            _packagesRoot,
            _runsRoot,
            _checkpointsRoot,
            Path.Combine(_workspaceRoot, "sessions"),
            Path.Combine(_root, "sessions"));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private const string PackHash = "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6";

    private static ExperimentDefinition Definition(string id) => new()
    {
        Id = id,
        Title = "Run continu — graine 42",
        Profile = WellKnownProfiles.ImmersionV2,
        Simulation = WellKnownSimulations.Reference,
        RunCount = 1,
        Ticks = 0,
        TicksPerSecond = 10,
        AgentCount = 3,
        SeedStrategy = SeedStrategy.Derived,
        BaseSeed = 42,
        FailurePolicy = FailurePolicy.Continue,
        World = new ExperimentWorld
        {
            ContentHash = PackHash,
            Seed = 42,
            SeedStrategy = PrismWorldSeedStrategy.Fixed,
            PackId = "livex_minimal",
            PackVersion = "0.1.0",
        },
    };

    private static string RunPlanJson() => """
        {
          "schema": 1,
          "identity": { "runId": "RUN-0001", "name": "Run continu — graine 42" },
          "population": { "agents": 3, "seed": 42 },
          "world": {
            "coupled": true,
            "packId": "livex_minimal",
            "packVersion": "0.1.0",
            "contentHash": "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6",
            "seed": 42,
            "seedStrategy": "fixed"
          },
          "execution": {
            "kind": "continuous",
            "ticksPerRun": 0,
            "maxTicksPerSecond": 10,
            "autoSave": { "enabled": true, "everyTicks": 500, "retain": 3, "checkpointOnStop": true }
          }
        }
        """;

    private string WriteViewerPackage(string directoryName, string runStatus = RunStatuses.Annule)
    {
        string runDirectory = Path.Combine(_runsRoot, directoryName);
        Directory.CreateDirectory(runDirectory);
        string packagePath = Path.Combine(runDirectory, directoryName + ".livexp");
        string checkpointDirectory = Path.Combine(_checkpointsRoot, directoryName);
        Directory.CreateDirectory(Path.Combine(checkpointDirectory, "syne"));
        File.WriteAllText(Path.Combine(checkpointDirectory, "syne", "manual-7.syne.json"), "{}");
        File.WriteAllText(Path.Combine(checkpointDirectory, "syne", "manual-7.pair.json"), "{}");

        string checkpointIndex = $$"""
            {
              "schema": 1,
              "runId": "RUN-0001",
              "analyticsRunId": "{{directoryName}}",
              "checkpointDirectory": "{{checkpointDirectory.Replace("\\", "\\\\")}}",
              "syne": [
                {
                  "checkpointId": "manual-7",
                  "tick": 7,
                  "contentHash": "4C73929B3CD15459F935F36ACEC4A89531C38B8CD4BA1B810291CF2A9299DDB6",
                  "fingerprint": "abc123",
                  "identity": { "runId": "{{directoryName}}", "seed": 42, "agents": 3, "packId": "livex_minimal", "packVersion": "0.1.0", "origin": "manual" },
                  "files": [ "syne/manual-7.syne.json", "syne/manual-7.pair.json" ],
                  "savedAtUtc": "2026-12-18T06:00:00.000Z"
                }
              ],
              "prism": { "store": "prism/world.sqlite", "present": true }
            }
            """;
        string configResolved = $$"""
            {
              "schema": 1,
              "runPlan": {{RunPlanJson()}},
              "campaign": {{ContractJson.Serialize(Definition(directoryName))}}
            }
            """;
        string runJson = $$"""
            {
              "schema": 1,
              "runId": "RUN-0001",
              "experimentId": "{{directoryName}}",
              "analyticsRunId": "{{directoryName}}-RUN-0001",
              "status": "{{runStatus}}",
              "attempt": 1,
              "seed": 42,
              "agentCount": 3,
              "ticksRequested": null,
              "mode": "continuous",
              "simulation": "reference",
              "cause": "arrêt propre de la session viewer",
              "startedAt": "2026-12-18T06:00:00.000Z",
              "endedAt": "2026-12-18T06:01:00.000Z"
            }
            """;
        var dataFiles = new Dictionary<string, RunDataFile>(StringComparer.Ordinal)
        {
            ["data/checkpoints.json"] = Encoding.UTF8.GetBytes(checkpointIndex),
            ["data/stream.jsonl"] = Encoding.UTF8.GetBytes("{\"kind\":\"snapshot\",\"tick\":0}\n{\"kind\":\"snapshot\",\"tick\":7}\n"),
        };
        ViewerRunArchive.WriteAndSeal(new ViewerRunArchiveRequest(
            packagePath,
            Definition(directoryName),
            "0.1.0",
            DateTimeOffset.Parse("2026-12-18T06:00:00Z"),
            DateTimeOffset.Parse("2026-12-18T06:01:00Z"),
            "RUN-0001",
            42,
            runJson,
            configResolved,
            dataFiles,
            [("syne-stdout.log", Encoding.UTF8.GetBytes("SYNE — arrêt propre\n"))],
            [new JsonComponentRef { Id = "syne", Version = "0.19.0" }],
            "arrêt propre de la session viewer"));
        return packagePath;
    }

    private static ComponentRowViewModel Row(string id, string stateLabel, string cause = "", string? instanceId = null)
    {
        var row = new ComponentRowViewModel
        {
            Id = id,
            Name = id,
            Version = "1.0.0",
            IsAvailable = true,
            InstanceId = instanceId,
        };
        row.Update(stateLabel, cause, stateLabel is "Actif" or "Prêt" or "Démarrage" or "Suspendu" ? 4242 : null);
        return row;
    }

    private static SystemPanel MakePanel(string prismCause = "", bool syneRunning = false, bool prismRunning = false)
    {
        ComponentState syneState = syneRunning ? ComponentState.Actif : ComponentState.Inactif;
        ComponentState prismState = prismRunning
            ? ComponentState.Pret
            : string.IsNullOrEmpty(prismCause) ? ComponentState.Inactif : ComponentState.Defaillant;
        return new SystemPanel
        {
            Components =
            [
                new SystemComponentStatus { Role = SystemComponentRole.Syne, ComponentId = "syne", DisplayName = "SYNE", Installed = true, Version = "0.19.0", State = syneState, Cause = syneRunning ? string.Empty : "processus arrêté" },
                new SystemComponentStatus { Role = SystemComponentRole.Prism, ComponentId = "prism-host", DisplayName = "PRISM", Installed = true, Version = "0.5.0", State = prismState, Cause = prismCause },
                new SystemComponentStatus { Role = SystemComponentRole.Echos, ComponentId = "echos", DisplayName = "ECHOS", Installed = true, Version = "0.3.0", State = ComponentState.Inactif, Cause = "processus arrêté" },
                new SystemComponentStatus { Role = SystemComponentRole.Viewer, ComponentId = "prism-viewer", DisplayName = "Viewer", Installed = true, Version = "0.4.0", State = ComponentState.Inactif, Cause = "processus arrêté" },
            ],
            Packs =
            [
                new PrismPackEntry { Id = "livex_minimal", Version = "0.1.0", ContentHash = PackHash, Valid = true },
            ],
            Logs =
            [
                new SystemLogFile("launcher.log", Path.Combine(Path.GetTempPath(), "livex-shell-test", "launcher.log"), "inst-1", "instance", 120),
            ],
        };
    }

    private sealed class FakeFacade : IShellFacade
    {
        public FakeFacade(SystemPaths paths)
        {
            Paths = paths;
            Rows = [Row("syne", "Inactif", "processus arrêté"), Row("prism", "Inactif", "processus arrêté"), Row("echos", "Inactif", "processus arrêté"), Row("prism-viewer", "Inactif", "processus arrêté")];
            Panel = MakePanel();
        }

        public SystemPaths Paths { get; }

        public List<ComponentRowViewModel> Rows { get; set; }

        public SystemPanel Panel { get; set; }

        public List<(string ComponentId, bool Start)> ToggleCalls { get; } = [];

        public Dictionary<string, string?> ToggleErrors { get; } = new(StringComparer.Ordinal);

        public RunCheckpointListResult Checkpoints { get; set; } = new(null, null);

        public List<LogEntryViewModel> Logs { get; } = [new LogEntryViewModel { Level = "Info", Message = "session prête", Timestamp = "06:00" }];

        public int StopSessionCalls { get; private set; }

        public string? PackHashOverride { get; set; }

        public Task<SystemPanel> ReadSystemPanelAsync(CancellationToken cancellationToken = default)
        {
            if (PackHashOverride is not null)
            {
                Panel = new SystemPanel
                {
                    Components = Panel.Components,
                    Packs = [new PrismPackEntry { Id = "livex_minimal", Version = "0.1.0", ContentHash = PackHashOverride, Valid = true }],
                    Logs = Panel.Logs,
                };
            }

            return Task.FromResult(Panel);
        }

        public IReadOnlyList<ComponentRowViewModel> SnapshotComponents() => Rows;

        public Task<string?> ToggleComponentAsync(string componentId, bool start)
        {
            ToggleCalls.Add((componentId, start));
            return Task.FromResult(ToggleErrors.TryGetValue(componentId, out string? error) ? error : null);
        }

        public Task<RunCheckpointListResult> ListPrismCheckpointsAsync() => Task.FromResult(Checkpoints);

        public Task StopPrismSessionAsync()
        {
            StopSessionCalls++;
            return Task.CompletedTask;
        }

        public Func<string, string, Action<string>?, CancellationToken, Task<ShellBoundedRunResult>>? BoundedHandler { get; set; }

        public Func<string, string, CancellationToken, Task<ShellContinuousStartResult>>? ContinuousHandler { get; set; }

        public int BoundedCalls { get; private set; }

        public int ContinuousCalls { get; private set; }

        public List<string> ControlActions { get; } = [];

        public List<double> Speeds { get; } = [];

        public List<string> CheckpointIds { get; } = [];

        public string? ControlError { get; set; }

        public Task<ShellBoundedRunResult> RunBoundedAsync(string planJson, string overlayJson, Action<string>? progress, CancellationToken cancellationToken)
        {
            BoundedCalls++;
            if (BoundedHandler is not null)
            {
                return BoundedHandler(planJson, overlayJson, progress, cancellationToken);
            }

            return Task.FromResult(new ShellBoundedRunResult(true, false, null, null, 100));
        }

        public Task<ShellContinuousStartResult> StartContinuousAsync(string planJson, string overlayJson, CancellationToken cancellationToken)
        {
            ContinuousCalls++;
            if (ContinuousHandler is not null)
            {
                return ContinuousHandler(planJson, overlayJson, cancellationToken);
            }

            return Task.FromResult(new ShellContinuousStartResult(true, null, "VIEWER-0001-RUN-0001", null));
        }

        public Task<string?> PrismRunControlAsync(string action)
        {
            ControlActions.Add(action);
            return Task.FromResult(ControlError);
        }

        public Task<string?> SavePrismCheckpointAsync(string checkpointId)
        {
            CheckpointIds.Add(checkpointId);
            return Task.FromResult(ControlError);
        }

        public Task<string?> SetPrismSpeedAsync(double ticksPerSecond)
        {
            Speeds.Add(ticksPerSecond);
            return Task.FromResult(ControlError);
        }

        public IReadOnlyList<LogEntryViewModel> RecentLogs() => Logs;

        public string SessionLogDirectory => Paths.SessionJournalRoot;

        public Task ExportSessionLogsAsync(string destinationPath) => Task.CompletedTask;

        public IReadOnlyList<DocumentationItemViewModel> ListDocumentation() => [];

        public string ReadDocumentation(string relativePath) => string.Empty;
    }

    [Fact]
    public async Task Bibliotheque_charge_classements_filtres_et_recherche()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        string corruptDir = Path.Combine(_runsRoot, "VIEWER-CORROMPU-RUN-0001");
        Directory.CreateDirectory(corruptDir);
        File.WriteAllText(Path.Combine(corruptDir, "VIEWER-CORROMPU-RUN-0001.livexp"), "pas un paquet");

        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();

        Assert.Equal(2, shell.CountAll);
        Assert.Equal(1, shell.CountRecoverable);
        Assert.Equal(1, shell.CountCheckpoints);
        Assert.Equal(0, shell.CountRunning);
        Assert.Equal(0, shell.CountFinished);
        Assert.Equal(2, shell.FilteredRuns.Count);
        Assert.False(shell.IsEmptyLibrary);

        shell.SetFilter("recoverable");
        Assert.Equal("recoverable", shell.SelectedFilter);
        Assert.True(shell.FilterRecoverableSelected);
        Assert.Single(shell.FilteredRuns);
        Assert.True(shell.FilteredRuns[0].IsRecoverable);

        shell.SetFilter("all");
        shell.SearchText = "corrompu";
        Assert.Single(shell.FilteredRuns);
        Assert.True(shell.FilteredRuns[0].IsIllisible);
        Assert.True(shell.FilteredRuns[0].HasCause);
        Assert.Contains("illisible", shell.FilteredRuns[0].Cause, StringComparison.OrdinalIgnoreCase);

        shell.SearchText = "introuvable-xyz";
        Assert.Empty(shell.FilteredRuns);
        Assert.True(shell.IsFilteredEmpty);
        Assert.Contains("Effacez la recherche", shell.NoMatchMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Bibliotheque_etat_vide_oriente_vers_nouveau_run()
    {
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();

        Assert.True(shell.IsEmptyLibrary);
        Assert.Empty(shell.FilteredRuns);
        Assert.Contains("Nouveau run", shell.EmptyTitle + " " + shell.EmptyMessage, StringComparison.Ordinal);
        Assert.Contains(_paths.RunsRoot, shell.EmptyMessage, StringComparison.Ordinal);

        bool requested = false;
        shell.NewRunRequested += (_, _) => requested = true;
        shell.NewRunCommand.Execute(null);
        Assert.True(requested);
    }

    [Fact]
    public async Task Fiche_run_remplit_resume_rapport_configuration_checkpoints_et_journaux()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        facade.Checkpoints = new RunCheckpointListResult(new RunCheckpointList
        {
            SaveStatus = new RunCheckpointSaveStatus { State = "failed", CheckpointId = "manual-9", Tick = 9, Error = "disque plein" },
            LastAutomaticSave = new RunCheckpointSaveStatus { State = "succeeded", CheckpointId = "auto-500", Tick = 500 },
        }, null);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();

        Assert.True(await shell.OpenRunAsync(shell.FilteredRuns[0].Key));
        Assert.True(shell.IsRunSheetVisible);
        Assert.False(shell.IsLibraryVisible);
        var detail = Assert.IsType<ShellRunDetailViewModel>(shell.Detail);
        Assert.Equal("RUN-0001", detail.RunId);
        Assert.Equal("42", detail.SeedText);
        Assert.Equal("3", detail.AgentsText);
        Assert.Contains("livex_minimal", detail.PackText, StringComparison.Ordinal);
        Assert.Contains("plan archivé", detail.ArchivedPlanText, StringComparison.Ordinal);
        Assert.True(detail.HasConfig);
        Assert.Contains("runPlan", detail.ConfigText, StringComparison.Ordinal);
        Assert.False(detail.HasReport);
        Assert.False(string.IsNullOrWhiteSpace(detail.ReportCause));
        Assert.Equal(2, detail.Checkpoints.Count);
        Assert.Equal("manual-7", detail.Checkpoints[0].CheckpointId);
        Assert.Equal(RunSheetCheckpointState.Written, detail.Checkpoints[0].State);
        Assert.Equal("manual-9", detail.Checkpoints[1].CheckpointId);
        Assert.Equal(RunSheetCheckpointState.Failed, detail.Checkpoints[1].State);
        Assert.Equal("disque plein", detail.Checkpoints[1].Cause);
        Assert.True(detail.HasLiveSaveStatus);
        Assert.Contains("échouée", detail.LiveSaveStatusText, StringComparison.Ordinal);
        Assert.Contains("disque plein", detail.LiveSaveStatusText, StringComparison.Ordinal);
        Assert.Contains("réussie", detail.LastAutomaticSaveText, StringComparison.Ordinal);
        Assert.NotEmpty(detail.Logs);
        Assert.True(detail.HasLogs);

        shell.BackToLibrary();
        Assert.False(shell.IsRunSheetVisible);
        Assert.True(shell.IsLibraryVisible);
        Assert.Null(shell.Detail);

        Assert.True(shell.OpenPackageFromPath(Path.Combine(_runsRoot, "VIEWER-0001-RUN-0001", "VIEWER-0001-RUN-0001.livexp")));
        Assert.NotNull(shell.Detail);
    }

    [Fact]
    public async Task Fiche_run_sans_donnees_affiche_ce_qui_manque_et_pourquoi()
    {
        string corruptDir = Path.Combine(_runsRoot, "VIEWER-CORROMPU-RUN-0001");
        Directory.CreateDirectory(corruptDir);
        File.WriteAllText(Path.Combine(corruptDir, "VIEWER-CORROMPU-RUN-0001.livexp"), "pas un paquet");
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();
        await shell.OpenRunAsync(shell.FilteredRuns[0].Key);

        var detail = Assert.IsType<ShellRunDetailViewModel>(shell.Detail);
        Assert.False(detail.Sheet.PackageReadable);
        Assert.False(detail.HasReport);
        Assert.False(string.IsNullOrWhiteSpace(detail.ReportCause));
        Assert.False(detail.HasConfig);
        Assert.False(string.IsNullOrWhiteSpace(detail.ConfigCause));
        Assert.Contains("paquet", detail.ConfigCause, StringComparison.OrdinalIgnoreCase);
        Assert.False(detail.HasCheckpoints);
        Assert.False(string.IsNullOrWhiteSpace(detail.CheckpointsEmptyCause));
        Assert.False(detail.HasLogs);
        Assert.False(string.IsNullOrWhiteSpace(detail.LogsEmptyCause));
        Assert.Contains("paquet", detail.LogsEmptyCause, StringComparison.OrdinalIgnoreCase);
        Assert.False(shell.CanResume);
        Assert.False(string.IsNullOrWhiteSpace(shell.ResumeDisabledCause));
    }

    [Fact]
    public async Task Reprise_autorisee_seulement_avec_REV12_close_pack_non_modifie_et_checkpoint_ecrit()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();
        await shell.OpenRunAsync(shell.FilteredRuns[0].Key);

        Assert.True(shell.CanResume);
        Assert.Null(shell.ResumeDisabledCause);
        ShellResumeRequest? request = null;
        shell.ResumeRequested += (_, value) => request = value;
        shell.Resume();
        Assert.NotNull(request);
        Assert.Equal("manual-7", request!.CheckpointId);
        Assert.Equal("livex_minimal", request.Origin.PackId);
        Assert.Equal("VIEWER-0001-RUN-0001-RUN-0001", request.Origin.RunId);

        var closedShell = new LauncherShellViewModel(facade, resumeProofClosed: false);
        await closedShell.RefreshSystemAsync();
        await closedShell.RefreshLibraryAsync();
        await closedShell.OpenRunAsync(closedShell.FilteredRuns[0].Key);
        Assert.False(closedShell.CanResume);
        Assert.Contains("REV-12", closedShell.ResumeDisabledCause, StringComparison.Ordinal);
        bool fired = false;
        closedShell.ResumeRequested += (_, _) => fired = true;
        closedShell.Resume();
        Assert.False(fired);

        var changedFacade = new FakeFacade(_paths) { PackHashOverride = "0000000000000000000000000000000000000000000000000000000000000000" };
        var changedShell = new LauncherShellViewModel(changedFacade);
        await changedShell.RefreshSystemAsync();
        await changedShell.RefreshLibraryAsync();
        Assert.True(changedShell.FilteredRuns[0].PackChanged);
        await changedShell.OpenRunAsync(changedShell.FilteredRuns[0].Key);
        Assert.False(changedShell.CanResume);
        Assert.Contains("pack", changedShell.ResumeDisabledCause, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Fiche_run_ouvre_le_dossier_ou_donne_la_cause()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();
        await shell.OpenRunAsync(shell.FilteredRuns[0].Key);

        Assert.True(shell.CanOpenRunFolder);
        string? opened = null;
        shell.OpenFolderRequested += (_, path) => opened = path;
        shell.OpenRunFolder();
        Assert.Equal(Path.Combine(_runsRoot, "VIEWER-0001-RUN-0001"), opened);
    }

    [Fact]
    public async Task Tiroir_systeme_et_barre_de_pile_affichent_quatre_roles_packs_chemins_journaux()
    {
        var facade = new FakeFacade(_paths)
        {
            Rows =
            [
                Row("syne", "Actif", "", "inst-syne"),
                Row("prism", "Prêt", "", "inst-prism"),
                Row("echos", "Inactif", "processus arrêté"),
                Row("prism-viewer", "Inactif", "processus arrêté"),
            ],
            Panel = MakePanel(syneRunning: true, prismRunning: true),
        };
        var shell = new LauncherShellViewModel(facade);
        await shell.InitializeAsync();
        await shell.OpenSystemDrawerAsync();

        Assert.True(shell.IsSystemDrawerOpen);
        Assert.Equal(4, shell.StackItems.Count);
        Assert.Equal(["SYNE", "PRISM", "ECHOS", "Viewer"], shell.StackItems.Select(item => item.RoleLabel));
        Assert.Equal(["Actif", "Prêt", "Inactif", "Inactif"], shell.StackItems.Select(item => item.StateLabel));
        Assert.Equal("Pile active — 2/4", shell.GlobalStateText);
        Assert.True(shell.StackItems[0].CanOpenConsole);
        Assert.False(shell.StackItems[2].CanOpenConsole);
        Assert.Contains("journal indisponible", shell.StackItems[2].ConsoleCause, StringComparison.Ordinal);
        Assert.Single(shell.SystemPacks);
        Assert.Equal(PackHash, shell.SystemPacks[0].ContentHash);
        Assert.False(string.IsNullOrWhiteSpace(shell.PacksCause));
        Assert.NotEmpty(shell.PathRows);
        Assert.Contains(shell.PathRows, row => row.Label == "Runs" && row.Path == _runsRoot);
        Assert.Single(shell.SystemLogs);
        Assert.Equal("launcher.log", shell.SystemLogs[0].Name);
        Assert.NotEmpty(shell.SessionLogs);
        Assert.Equal(_paths.SessionJournalRoot, shell.SessionLogDirectory);

        shell.OpenComponentConsole("inst-syne");
        // L'événement est capturé sans interface : le ViewModel ne dépend pas d'Avalonia.
        string? console = null;
        shell.OpenConsoleRequested += (_, id) => console = id;
        shell.OpenComponentConsole("inst-prism");
        Assert.Equal("inst-prism", console);
        Assert.True(shell.ToggleSystemDrawerCommand.CanExecute(null));
        shell.ToggleSystemDrawerCommand.Execute(null);
        Assert.False(shell.IsSystemDrawerOpen);
    }

    [Fact]
    public async Task Erreur_composant_affichee_sur_sa_carte_et_seconde_erreur_visible()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths)
        {
            Rows = [Row("syne", "Inactif", "processus arrêté"), Row("prism", "Défaillant", "healthcheck rouge"), Row("echos", "Inactif", "processus arrêté"), Row("prism-viewer", "Inactif", "processus arrêté")],
            Panel = MakePanel(prismCause: "healthcheck rouge"),
        };
        facade.ToggleErrors["prism-host"] = "port 8741 occupé";
        var shell = new LauncherShellViewModel(facade);

        ShellStackItemViewModel prism = shell.FindStackItem("prism-host")!;
        Assert.Contains("healthcheck rouge", prism.DisplayCause, StringComparison.Ordinal);
        Assert.False(prism.HasActionError);
        Assert.DoesNotContain("healthcheck rouge", shell.FindStackItem("syne")!.DisplayCause, StringComparison.Ordinal);

        bool ok = await shell.ToggleComponentAsync("prism-host");
        Assert.False(ok);
        prism = shell.FindStackItem("prism-host")!;
        Assert.True(prism.HasActionError);
        Assert.Contains("port 8741 occupé", prism.DisplayCause, StringComparison.Ordinal);
        Assert.Contains("PRISM", shell.SystemActionMessage, StringComparison.Ordinal);
        Assert.False(shell.FindStackItem("echos")!.HasActionError);
    }

    [Fact]
    public async Task Pile_demarre_dans_un_ordre_et_arrete_dans_l_ordre_inverse()
    {
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);

        await shell.ToggleStackAsync("start");
        Assert.Equal(["syne", "echos", "prism-host"], facade.ToggleCalls.Select(call => call.ComponentId));
        Assert.All(facade.ToggleCalls, call => Assert.True(call.Start));

        facade.ToggleCalls.Clear();
        await shell.ToggleStackAsync("stop");
        Assert.Equal(["prism-host", "echos", "syne"], facade.ToggleCalls.Select(call => call.ComponentId));
        Assert.All(facade.ToggleCalls, call => Assert.False(call.Start));
    }

    [Fact]
    public async Task Fermer_pendant_une_session_est_un_arret_propre()
    {
        var runningFacade = new FakeFacade(_paths)
        {
            Rows = [Row("syne", "Actif", "", "inst-syne"), Row("prism", "Prêt", "", "inst-prism"), Row("echos", "Inactif"), Row("prism-viewer", "Inactif")],
            Panel = MakePanel(syneRunning: true, prismRunning: true),
        };
        var runningShell = new LauncherShellViewModel(runningFacade);
        Assert.True(runningShell.IsSessionRunning);
        await runningShell.ShutdownAsync();
        Assert.Equal(1, runningFacade.StopSessionCalls);
        Assert.Contains("arrêtée proprement", runningShell.SystemActionMessage, StringComparison.Ordinal);

        var idleFacade = new FakeFacade(_paths);
        var idleShell = new LauncherShellViewModel(idleFacade);
        Assert.False(idleShell.IsSessionRunning);
        await idleShell.ShutdownAsync();
        Assert.Equal(0, idleFacade.StopSessionCalls);
    }

    [Fact]
    public async Task Fiche_run_ouvre_l_analyse_ou_donne_la_cause()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();
        await shell.OpenRunAsync(shell.FilteredRuns[0].Key);

        Assert.True(shell.CanOpenAnalysis);
        Assert.Equal(string.Empty, shell.AnalysisDisabledCause);
        Assert.False(shell.ShowAnalysisCause);
        ShellAnalysisRequest? request = null;
        shell.AnalysisRequested += (_, value) => request = value;
        shell.OpenAnalysisCommand.Execute(null);
        Assert.NotNull(request);
        Assert.Equal("RUN-0001", request!.RunId);
        Assert.EndsWith("VIEWER-0001-RUN-0001.livexp", request.SourcePath, StringComparison.Ordinal);
        Assert.Contains("Run continu", request.RunName, StringComparison.Ordinal);

        string corruptDir = Path.Combine(_runsRoot, "VIEWER-CORROMPU-RUN-0001");
        Directory.CreateDirectory(corruptDir);
        File.WriteAllText(Path.Combine(corruptDir, "VIEWER-CORROMPU-RUN-0001.livexp"), "pas un paquet");
        var corruptShell = new LauncherShellViewModel(facade);
        await corruptShell.RefreshSystemAsync();
        await corruptShell.RefreshLibraryAsync();
        ShellRunRowViewModel corruptRow = Assert.Single(corruptShell.FilteredRuns, row => row.IsIllisible);
        await corruptShell.OpenRunAsync(corruptRow.Key);

        Assert.False(corruptShell.CanOpenAnalysis);
        Assert.True(corruptShell.ShowAnalysisCause);
        Assert.Contains("paquet", corruptShell.AnalysisDisabledCause, StringComparison.OrdinalIgnoreCase);
        request = null;
        corruptShell.AnalysisRequested += (_, value) => request = value;
        corruptShell.OpenAnalysis();
        Assert.Null(request);
        Assert.Contains("paquet", corruptShell.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    private static RunPlanLaunchRequest Request(bool continuous = false, string name = "Run de test", Action<RunPlan>? customize = null)
    {
        var plan = new RunPlan
        {
            Identity = new RunPlanIdentity { Name = name },
            Population = new RunPlanPopulation { AgentCount = 20, Seed = 42 },
            World = new RunPlanWorld { Coupled = true, PackId = "livex_minimal", PackVersion = "0.1.0", Seed = 42, SeedStrategy = "fixed", ContentHash = PackHash },
            Execution = new RunPlanExecution
            {
                Kind = continuous ? RunPlanExecutionKinds.Continuous : RunPlanExecutionKinds.Bounded,
                RunCount = 1,
                TicksPerRun = 50,
                TicksPerSecond = 5,
                MaxTicksPerSecond = 5,
                FailurePolicy = "continue",
                SeedStrategy = "derived",
                AutoSave = new RunPlanAutoSave { Enabled = true, EveryTicks = 25, Retain = 3 },
            },
        };
        customize?.Invoke(plan);
        string json = ContractJson.Serialize(plan);
        return new RunPlanLaunchRequest(
            PlanJson: json,
            OverlayJson: ContractJson.Serialize(plan.EngineConfigOverlay()),
            CurrentSyneArguments: continuous ? [] : ["--headless"],
            BoundedSyneArguments: ["--headless"],
            ContinuousSyneArguments: [],
            HostArguments: [],
            Draft: RunPlanDraft.FromPlan(plan),
            DraftPath: null);
    }

    [Fact]
    public async Task Lancement_borne_reel_emet_progression_rafraichit_et_ouvre_l_archive()
    {
        var facade = new FakeFacade(_paths);
        string packagePath = string.Empty;
        facade.BoundedHandler = (planJson, overlayJson, progress, cancellationToken) =>
        {
            progress?.Invoke("Run borné « Run de test » — run 1 · tick 10/50");
            packagePath = WriteViewerPackage("RUN-0001-RUN-0001", RunStatuses.Termine);
            progress?.Invoke("Run borné « Run de test » — run 1 · tick 50/50");
            return Task.FromResult(new ShellBoundedRunResult(true, false, null, packagePath, 50));
        };
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();

        bool accepted = await shell.AcceptLaunchRequestAsync(Request(continuous: false, name: "Run borné de test"));

        Assert.True(accepted);
        Assert.Equal(1, facade.BoundedCalls);
        Assert.False(shell.IsBoundedActive);
        Assert.False(shell.HasActiveRun);
        Assert.False(shell.IsBusy);
        Assert.Contains("terminé", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("archive .livexp", shell.StatusMessage, StringComparison.Ordinal);
        Assert.True(shell.IsRunSheetVisible);
        Assert.NotNull(shell.Detail);
        Assert.Equal(1, shell.CountAll);
    }

    [Fact]
    public async Task Lancement_borne_refuse_affiche_la_cause_sans_laisser_de_run_actif()
    {
        var facade = new FakeFacade(_paths);
        facade.BoundedHandler = (_, _, _, _) => Task.FromResult(
            new ShellBoundedRunResult(false, false, "pack invalide — pack livex_minimal 0.1.0 : manifeste manquant", null, null));
        var shell = new LauncherShellViewModel(facade);

        bool accepted = await shell.AcceptLaunchRequestAsync(Request(continuous: false, name: "Run refusé"));

        Assert.False(accepted);
        Assert.False(shell.IsBoundedActive);
        Assert.False(shell.HasActiveRun);
        Assert.False(shell.IsBusy);
        Assert.Contains("pack invalide", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("Run refusé", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Empty(shell.FilteredRuns);
    }

    [Fact]
    public async Task Lancement_borne_en_cours_s_affiche_et_s_arrete_proprement()
    {
        var facade = new FakeFacade(_paths);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        facade.BoundedHandler = async (_, _, _, cancellationToken) =>
        {
            started.TrySetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return new ShellBoundedRunResult(true, false, null, null, 50);
            }
            catch (OperationCanceledException)
            {
                return new ShellBoundedRunResult(false, true, "arrêt demandé en cours de run", null, null);
            }
        };
        var shell = new LauncherShellViewModel(facade);

        Task<bool> launch = shell.AcceptLaunchRequestAsync(Request(continuous: false, name: "Run long"));
        await started.Task;
        Assert.True(shell.IsBoundedActive);
        Assert.True(shell.HasActiveRun);
        Assert.Contains("Run long", shell.ActiveRunText, StringComparison.Ordinal);
        Assert.True(shell.CanStopBounded);
        Assert.Equal(string.Empty, shell.StopBoundedDisabledCause);

        facade.BoundedHandler = (_, _, _, _) => Task.FromResult(new ShellBoundedRunResult(false, true, null, null, null));
        await shell.StopBoundedAsync();
        bool accepted = await launch;

        Assert.True(accepted);
        Assert.False(shell.IsBoundedActive);
        Assert.Contains("arrêté proprement", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Equal("aucun run borné en cours", shell.StopBoundedDisabledCause);
    }

    [Fact]
    public async Task Lancement_continu_controles_play_pause_checkpoint_cadence_et_arret()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        facade.ContinuousHandler = (_, _, _) => Task.FromResult(
            new ShellContinuousStartResult(true, null, "VIEWER-0001-RUN-0001", Path.Combine(_runsRoot, "VIEWER-0001-RUN-0001", "VIEWER-0001-RUN-0001.livexp")));
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();

        Assert.Equal("aucun run continu actif", shell.PauseDisabledCause);
        Assert.Equal("aucun run continu actif", shell.PlayDisabledCause);
        Assert.Equal("aucun run continu actif", shell.SaveCheckpointDisabledCause);
        Assert.Equal("aucun run continu actif", shell.ApplySpeedDisabledCause);

        bool accepted = await shell.AcceptLaunchRequestAsync(Request(continuous: true, name: "Run continu de test"));

        Assert.True(accepted);
        Assert.Equal(1, facade.ContinuousCalls);
        Assert.True(shell.IsContinuousActive);
        Assert.True(shell.HasActiveRun);
        Assert.Contains("Run continu de test", shell.ActiveRunText, StringComparison.Ordinal);
        Assert.True(shell.HasActiveArchiveText);
        Assert.False(shell.CanPauseActive);
        Assert.Contains("non démarré", shell.PauseDisabledCause, StringComparison.Ordinal);
        Assert.True(shell.CanPlayActive);
        Assert.Contains("prêt (Play pour démarrer)", shell.ActiveRunText, StringComparison.Ordinal);
        Assert.True(shell.CanStopRunActive);
        Assert.True(shell.CanStopSession);
        Assert.False(shell.CanSaveCheckpoint);
        Assert.Contains("identifiant", shell.SaveCheckpointDisabledCause, StringComparison.Ordinal);

        await shell.PlayActiveRunAsync();
        Assert.Equal(["play"], facade.ControlActions);
        Assert.Contains("en cours", shell.ActiveRunText, StringComparison.Ordinal);
        Assert.True(shell.CanPauseActive);
        Assert.False(shell.CanPlayActive);
        Assert.Contains("pas en pause", shell.PlayDisabledCause, StringComparison.Ordinal);

        await shell.PauseActiveRunAsync();
        Assert.Equal(["play", "pause"], facade.ControlActions);
        Assert.Contains("en pause", shell.ActiveRunText, StringComparison.Ordinal);
        Assert.True(shell.CanPlayActive);
        Assert.False(shell.CanPauseActive);
        Assert.Contains("déjà en pause", shell.PauseDisabledCause, StringComparison.Ordinal);

        await shell.PlayActiveRunAsync();
        Assert.Equal(["play", "pause", "play"], facade.ControlActions);
        Assert.Contains("en cours", shell.ActiveRunText, StringComparison.Ordinal);

        shell.CheckpointIdText = "manual-1";
        Assert.True(shell.CanSaveCheckpoint);
        await shell.SaveCheckpointAsync();
        Assert.Equal(["manual-1"], facade.CheckpointIds);
        Assert.Equal(string.Empty, shell.CheckpointIdText);
        Assert.Contains("Checkpoint « manual-1 »", shell.StatusMessage, StringComparison.Ordinal);

        shell.SpeedText = "abc";
        Assert.False(shell.CanApplySpeed);
        Assert.Contains("cadence invalide", shell.ApplySpeedDisabledCause, StringComparison.Ordinal);
        await shell.ApplySpeedAsync();
        Assert.Empty(facade.Speeds);
        shell.SpeedText = "2.5";
        Assert.True(shell.CanApplySpeed);
        await shell.ApplySpeedAsync();
        Assert.Equal([2.5], facade.Speeds);
        Assert.Contains("2.5", shell.StatusMessage, StringComparison.Ordinal);

        await shell.StopActiveRunAsync();
        Assert.Contains("stop", facade.ControlActions);
        Assert.Equal(1, facade.StopSessionCalls);
        Assert.False(shell.IsContinuousActive);
        Assert.False(shell.HasActiveRun);
        Assert.Contains("arrêté proprement", shell.StatusMessage, StringComparison.Ordinal);
        Assert.True(shell.IsRunSheetVisible);
    }

    [Fact]
    public async Task Lancement_continu_refuse_si_pile_deja_active_ou_run_en_cours()
    {
        var facade = new FakeFacade(_paths)
        {
            Rows = [Row("syne", "Actif", "", "inst-syne"), Row("prism", "Prêt", "", "inst-prism"), Row("echos", "Inactif"), Row("prism-viewer", "Inactif")],
            Panel = MakePanel(syneRunning: true, prismRunning: true),
        };
        facade.ContinuousHandler = (_, _, _) => Task.FromResult(new ShellContinuousStartResult(true, null, null, null));
        var shell = new LauncherShellViewModel(facade);

        bool accepted = await shell.AcceptLaunchRequestAsync(Request(continuous: true, name: "Run bloqué"));
        Assert.False(accepted);
        Assert.Equal(0, facade.ContinuousCalls);
        Assert.Contains("pile est déjà en cours", shell.StatusMessage, StringComparison.Ordinal);

        // Plan illisible : cause explicite, aucun appel.
        var bad = Request(continuous: false, name: "Plan cassé") with { PlanJson = "{}" };
        Assert.False(await shell.AcceptLaunchRequestAsync(bad));
        Assert.Contains("Plan illisible", shell.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lancement_continu_refuse_par_la_facade_efface_l_etat_actif()
    {
        var facade = new FakeFacade(_paths);
        facade.ContinuousHandler = (_, _, _) => Task.FromResult(
            new ShellContinuousStartResult(false, "config refusée par SYNE : hungerRate invalide", null, null));
        var shell = new LauncherShellViewModel(facade);

        bool accepted = await shell.AcceptLaunchRequestAsync(Request(continuous: true, name: "Run refusé continu"));

        Assert.False(accepted);
        Assert.False(shell.IsContinuousActive);
        Assert.False(shell.HasActiveRun);
        Assert.False(shell.IsBusy);
        Assert.Contains("config refusée par SYNE", shell.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reprise_depuis_la_bibliotheque_identite_et_causes_par_ligne()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshSystemAsync();
        await shell.RefreshLibraryAsync();

        ShellRunRowViewModel row = Assert.Single(shell.FilteredRuns);
        Assert.True(row.ShowResumeAction);
        Assert.True(row.CanResume);
        Assert.Equal(string.Empty, row.ResumeDisabledCause);
        Assert.False(row.ShowResumeCause);

        ShellResumeRequest? request = null;
        shell.ResumeRequested += (_, value) => request = value;
        Assert.True(await shell.ResumeFromLibraryAsync(row.Key));
        Assert.NotNull(request);
        Assert.Equal("manual-7", request!.CheckpointId);
        Assert.Contains("même identité", shell.StatusMessage, StringComparison.Ordinal);

        request = null;
        var changedFacade = new FakeFacade(_paths) { PackHashOverride = "0000000000000000000000000000000000000000000000000000000000000000" };
        var changedShell = new LauncherShellViewModel(changedFacade);
        changedShell.ResumeRequested += (_, value) => request = value;
        await changedShell.RefreshSystemAsync();
        await changedShell.RefreshLibraryAsync();

        ShellRunRowViewModel changedRow = Assert.Single(changedShell.FilteredRuns);
        Assert.False(changedRow.CanResume);
        Assert.True(changedRow.ShowResumeCause);
        Assert.Contains("pack", changedRow.ResumeDisabledCause, StringComparison.OrdinalIgnoreCase);
        Assert.False(await changedShell.ResumeFromLibraryAsync(changedRow.Key));
        Assert.Null(request);
        Assert.Contains("pack", changedShell.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }
}
