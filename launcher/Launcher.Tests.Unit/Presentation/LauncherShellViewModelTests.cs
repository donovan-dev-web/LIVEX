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

        public Task<string?> PrismRunControlAsync(string action) => Task.FromResult<string?>(null);

        public Task<string?> SavePrismCheckpointAsync(string checkpointId) => Task.FromResult<string?>(null);

        public Task<string?> SetPrismSpeedAsync(double ticksPerSecond) => Task.FromResult<string?>(null);

        public Task StopPrismSessionAsync()
        {
            StopSessionCalls++;
            return Task.CompletedTask;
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
    public async Task Demande_de_lancement_reste_en_attente_du_lot_7_et_rafraichit()
    {
        WriteViewerPackage("VIEWER-0001-RUN-0001");
        var facade = new FakeFacade(_paths);
        var shell = new LauncherShellViewModel(facade);
        await shell.RefreshLibraryAsync();

        var request = new RunPlanLaunchRequest(
            PlanJson: "{}",
            OverlayJson: "{}",
            CurrentSyneArguments: ["--headless"],
            BoundedSyneArguments: ["--headless"],
            ContinuousSyneArguments: [],
            HostArguments: [],
            Draft: RunPlanDraft.CreateDefault(),
            DraftPath: null);
        await shell.AcceptLaunchRequestAsync(request);

        Assert.Contains("lot 7", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("borné", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("aucun processus", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Equal(1, shell.CountAll);
        Assert.False(facade.ToggleCalls.Any());
    }
}
