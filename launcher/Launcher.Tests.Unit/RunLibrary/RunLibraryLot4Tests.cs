// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests unitaires du lot 4 : Bibliothèque, fiche Run, brouillon de plan et Panneau Système.

using System.Text;
using System.Text.Json;
using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
using Launcher.Package;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.RunLibraryTests;

public sealed class RunLibraryLot4Tests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"livex-lot4-{Guid.NewGuid():N}");
    private readonly string _runsRoot;
    private readonly string _packagesRoot;
    private readonly string _checkpointsRoot;

    public RunLibraryLot4Tests()
    {
        _runsRoot = Path.Combine(_root, "workspace", "runs");
        _packagesRoot = Path.Combine(_root, "packages");
        _checkpointsRoot = Path.Combine(_root, "workspace", "checkpoints");
        Directory.CreateDirectory(_runsRoot);
        Directory.CreateDirectory(_packagesRoot);
        Directory.CreateDirectory(_checkpointsRoot);
    }

    private static ExperimentDefinition Definition(string id = "VIEWER-0001", string title = "Run continu — graine 42") => new()
    {
        Id = id,
        Title = title,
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
            ContentHash = "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6",
            Seed = 42,
            SeedStrategy = PrismWorldSeedStrategy.Fixed,
            PackId = "livex_minimal",
            PackVersion = "0.1.0",
        },
    };

    private static string RunPlanJson(string kind = "continuous", string name = "Run continu — graine 42", long seed = 42, int agents = 3) => $$"""
        {
          "schema": 1,
          "identity": { "runId": "RUN-0001", "name": "{{name}}" },
          "population": { "agents": {{agents}}, "seed": {{seed}} },
          "world": {
            "coupled": true,
            "packId": "livex_minimal",
            "packVersion": "0.1.0",
            "contentHash": "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6",
            "seed": {{seed}},
            "seedStrategy": "fixed"
          },
          "execution": {
            "kind": "{{kind}}",
            "ticksPerRun": {{(kind == "bounded" ? 100 : 0)}},
            "maxTicksPerSecond": 10,
            "autoSave": { "enabled": true, "everyTicks": 500, "retain": 3, "checkpointOnStop": true }
          }
        }
        """;

    private string WriteViewerPackage(
        string directoryName,
        string packageFileName,
        string runId = "RUN-0001",
        bool createCheckpointFiles = true,
        string? checkpointDirectoryOverride = null,
        string? contentHash = null,
        string runStatus = RunStatuses.Annule)
    {
        string runDirectory = Path.Combine(_runsRoot, directoryName);
        Directory.CreateDirectory(runDirectory);
        string packagePath = Path.Combine(runDirectory, packageFileName);
        string checkpointDirectory = checkpointDirectoryOverride ?? Path.Combine(_checkpointsRoot, directoryName);
        if (createCheckpointFiles)
        {
            Directory.CreateDirectory(Path.Combine(checkpointDirectory, "syne"));
            File.WriteAllText(Path.Combine(checkpointDirectory, "syne", "manual-7.syne.json"), "{}");
            File.WriteAllText(Path.Combine(checkpointDirectory, "syne", "manual-7.pair.json"), "{}");
        }

        string checkpointIndex = $$"""
            {
              "schema": 1,
              "runId": "{{runId}}",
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
              "runId": "{{runId}}",
              "experimentId": "{{directoryName}}",
              "analyticsRunId": "{{directoryName}}-{{runId}}",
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

        var definition = Definition(directoryName);
        if (contentHash is not null)
        {
            definition.World = new ExperimentWorld
            {
                ContentHash = contentHash,
                Seed = 42,
                SeedStrategy = PrismWorldSeedStrategy.Fixed,
                PackId = "livex_minimal",
                PackVersion = "0.1.0",
            };
        }

        var dataFiles = new Dictionary<string, RunDataFile>(StringComparer.Ordinal)
        {
            ["data/checkpoints.json"] = Encoding.UTF8.GetBytes(checkpointIndex),
            ["data/stream.jsonl"] = Encoding.UTF8.GetBytes("{\"kind\":\"snapshot\",\"tick\":0}\n{\"kind\":\"snapshot\",\"tick\":7}\n"),
        };
        ViewerRunArchive.WriteAndSeal(new ViewerRunArchiveRequest(
            packagePath,
            definition,
            "0.1.0",
            DateTimeOffset.Parse("2026-12-18T06:00:00Z"),
            DateTimeOffset.Parse("2026-12-18T06:01:00Z"),
            runId,
            42,
            runJson,
            configResolved,
            dataFiles,
            [("syne-stdout.log", Encoding.UTF8.GetBytes("SYNE — arrêt propre\n"))],
            [new JsonComponentRef { Id = "syne", Version = "0.19.0" }],
            "arrêt propre de la session viewer"));
        return packagePath;
    }

    private static RunPlanPackRef MinimalPack(string hash = "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6") =>
        new("livex_minimal", "0.1.0", hash);

    [Fact]
    public void Bibliotheque_lit_un_paquet_scelle_et_calcule_les_classements()
    {
        string directoryName = "VIEWER-0001-RUN-0001";
        WriteViewerPackage(directoryName, directoryName + ".livexp");

        var library = new RunLibraryReader(_runsRoot, _packagesRoot, [MinimalPack()]).Read();

        RunLibraryEntry entry = Assert.Single(library.Runs);
        Assert.Equal("RUN-0001", entry.RunId);
        Assert.Equal(directoryName + "-RUN-0001", entry.AnalyticalRunId);
        Assert.Equal("Run continu — graine 42", entry.Name);
        Assert.Equal(RunLibraryState.Annule, entry.State);
        Assert.Equal("Interrompu", entry.StateLabel);
        Assert.Equal(RunExecutionKind.Continuous, entry.ExecutionKind);
        Assert.Equal("Continu · visible", entry.ExecutionLabel);
        Assert.Equal(42, entry.Seed);
        Assert.Equal(3, entry.AgentCount);
        Assert.Equal("livex_minimal", entry.PackId);
        Assert.Equal("0.1.0", entry.PackVersion);
        Assert.Equal("4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6", entry.ContentHash);
        Assert.Equal(7, entry.LastTick);
        Assert.True(entry.SizeBytes > 0);
        Assert.True(entry.PackageReadable);
        Assert.Null(entry.PackageError);
        Assert.False(entry.PackChanged);
        Assert.True(entry.HasCheckpoints);
        Assert.True(entry.HasAvailableCheckpoint);
        Assert.Equal("manual-7", Assert.Single(entry.Checkpoints).CheckpointId);
        Assert.True(entry.IsRecoverable);
        Assert.False(entry.IsFinished);
        Assert.False(entry.IsRunning);

        Assert.Single(library.Recoverable);
        Assert.Single(library.Checkpoints);
        Assert.Empty(library.Running);
        Assert.Empty(library.Finished);
        Assert.Single(library.Filter(RunLibraryFilter.Recoverable));
        Assert.Empty(library.Filter(RunLibraryFilter.Finished));
    }

    [Fact]
    public void Bibliotheque_montre_un_paquet_illisible_avec_sa_cause()
    {
        string directoryName = "VIEWER-CORROMPU-RUN-0001";
        string directory = Path.Combine(_runsRoot, directoryName);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, directoryName + ".livexp"), "ceci n'est pas un zip");

        string packageOnly = Path.Combine(_packagesRoot, "campagne-corrompue.livexp");
        File.WriteAllText(packageOnly, "pas un paquet");

        var library = new RunLibraryReader(_runsRoot, _packagesRoot).Read();

        Assert.Equal(2, library.Runs.Count);
        RunLibraryEntry fromDirectory = Assert.Single(library.Runs, run => run.Key.Contains(directoryName, StringComparison.Ordinal));
        Assert.Equal(RunLibraryState.Illisible, fromDirectory.State);
        Assert.False(fromDirectory.PackageReadable);
        Assert.False(string.IsNullOrWhiteSpace(fromDirectory.Cause));
        Assert.Contains("illisible", fromDirectory.Cause, StringComparison.OrdinalIgnoreCase);

        RunLibraryEntry fromPackage = Assert.Single(library.Runs, run => run.PackagePath == packageOnly);
        Assert.Equal(RunLibraryState.Illisible, fromPackage.State);
        Assert.False(fromPackage.PackageReadable);
        Assert.Contains("illisible", fromPackage.Cause, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Bibliotheque_signale_un_pack_modifie_ou_absent_sans_masquer_le_run()
    {
        string directoryName = "VIEWER-PACK-RUN-0001";
        WriteViewerPackage(directoryName, directoryName + ".livexp");

        RunLibrary modified = new RunLibraryReader(
            _runsRoot,
            _packagesRoot,
            [MinimalPack("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]).Read();
        RunLibraryEntry changed = Assert.Single(modified.Runs);
        Assert.True(changed.PackChanged);
        Assert.Contains("pack modifié", changed.PackChangeCause, StringComparison.Ordinal);
        Assert.Contains("empreinte attendue", changed.PackChangeCause, StringComparison.Ordinal);
        Assert.Contains("empreinte trouvée", changed.PackChangeCause, StringComparison.Ordinal);
        Assert.Equal(RunLibraryState.Annule, changed.State);

        RunLibrary absent = new RunLibraryReader(_runsRoot, _packagesRoot, []).Read();
        RunLibraryEntry missing = Assert.Single(absent.Runs);
        Assert.True(missing.PackChanged);
        Assert.Contains("pack absent", missing.PackChangeCause, StringComparison.Ordinal);
        Assert.Contains("aucun pack installé", missing.PackChangeCause, StringComparison.Ordinal);
    }

    [Fact]
    public void Bibliotheque_lit_un_dossier_non_scelle_et_classe_recuperable_si_checkpoints()
    {
        string directory = Path.Combine(_runsRoot, "VIEWER-ACTIF-RUN-0001");
        Directory.CreateDirectory(Path.Combine(directory, "data"));
        File.WriteAllText(Path.Combine(directory, "launcher-config.json"), "{}");
        File.WriteAllText(Path.Combine(directory, "data", "stream.jsonl"), "{\"kind\":\"snapshot\",\"tick\":11}\n");
        string checkpointDirectory = Path.Combine(_checkpointsRoot, "actif");
        Directory.CreateDirectory(Path.Combine(checkpointDirectory, "syne"));
        File.WriteAllText(Path.Combine(checkpointDirectory, "syne", "manual-11.syne.json"), "{}");
        string checkpointIndex = $$"""
            { "schema": 1, "checkpointDirectory": "{{checkpointDirectory.Replace("\\", "\\\\")}}", "syne": [
              { "checkpointId": "manual-11", "tick": 11, "files": [ "syne/manual-11.syne.json" ], "identity": { "origin": "manual" } }
            ] }
            """;
        File.WriteAllText(Path.Combine(directory, "data", "checkpoints.json"), checkpointIndex);

        var library = new RunLibraryReader(_runsRoot, _packagesRoot).Read();

        RunLibraryEntry entry = Assert.Single(library.Runs);
        Assert.Equal(RunLibraryState.Recuperable, entry.State);
        Assert.False(entry.PackageReadable);
        Assert.Contains("paquet .livexp absent", entry.Cause, StringComparison.Ordinal);
        Assert.Equal(11, entry.LastTick);
        Assert.True(entry.HasCheckpoints);
        Assert.True(entry.IsRecoverable);
        Assert.Equal(RunExecutionKind.Unknown, entry.ExecutionKind);
    }

    [Fact]
    public void FicheRun_lit_resume_configuration_checkpoints_et_journaux()
    {
        string directoryName = "VIEWER-FICHE-RUN-0001";
        WriteViewerPackage(directoryName, directoryName + ".livexp");
        string packagePath = Path.Combine(_runsRoot, directoryName, directoryName + ".livexp");

        var sheet = new RunSheetReader().Read(packagePath, options: new RunSheetReadOptions
        {
            InstalledPacks = [MinimalPack()],
        });

        Assert.True(sheet.PackageReadable);
        Assert.Equal(PackageStates.Sealed, sheet.PackageState);
        Assert.Equal("RUN-0001", sheet.RunId);
        Assert.Equal(directoryName + "-RUN-0001", sheet.AnalyticalRunId);
        Assert.Equal("Run continu — graine 42", sheet.Name);
        Assert.Equal(RunStatuses.Annule, sheet.Status);
        Assert.Equal(RunExecutionKind.Continuous, sheet.ExecutionKind);
        Assert.Equal(42, sheet.Seed);
        Assert.Equal(3, sheet.AgentCount);
        Assert.Equal(7, sheet.LastTick);
        Assert.Equal("livex_minimal", sheet.PackId);
        Assert.False(sheet.PackChanged);

        Assert.False(sheet.HasReport);
        Assert.Null(sheet.ReportEntryPath);
        Assert.Contains("absent", sheet.ReportCause, StringComparison.Ordinal);

        Assert.NotNull(sheet.ArchivedRunPlan);
        Assert.Equal(RunPlanExecutionKinds.Continuous, sheet.ArchivedRunPlan!.Execution.Kind);
        Assert.Equal("Run continu — graine 42", sheet.ArchivedRunPlan.Identity.Name);
        Assert.Contains("\"runPlan\"", sheet.ResolvedConfigJson, StringComparison.Ordinal);
        Assert.Equal("runs/RUN-0001/config.resolved.json", sheet.ResolvedConfigEntry);

        RunSheetCheckpoint checkpoint = Assert.Single(sheet.Checkpoints);
        Assert.Equal("manual-7", checkpoint.CheckpointId);
        Assert.Equal(RunSheetCheckpointState.Written, checkpoint.State);
        Assert.Equal("Écrit", checkpoint.StateLabel);
        Assert.Null(checkpoint.Cause);

        RunLogFileInfo log = Assert.Single(sheet.Logs);
        Assert.Equal("syne-stdout.log", log.Name);
        Assert.Equal("runs/RUN-0001/logs/syne-stdout.log", log.Location);
        Assert.True(log.SizeBytes > 0);
    }

    [Fact]
    public void FicheRun_marque_checkpoints_en_file_echoue_absent_et_paquet_illisible()
    {
        string directoryName = "VIEWER-ABSENT-RUN-0001";
        string packagePath = WriteViewerPackage(directoryName, directoryName + ".livexp", createCheckpointFiles: false,
            checkpointDirectoryOverride: Path.Combine(_root, "checkpoints-supprimes"));
        var live = new RunCheckpointList
        {
            SaveStatus = new RunCheckpointSaveStatus
            {
                State = "queued", CheckpointId = "manuel-9", Tick = 9, UpdatedAtUtc = "2026-12-18T06:02:00.000Z",
            },
            Checkpoints =
            [
                new RunCheckpointSummary
                {
                    CheckpointId = "manuel-8", Tick = 8, Origin = "manual", Complete = true,
                    SavedAtUtc = "2026-12-18T06:01:30.000Z", RunId = directoryName + "-RUN-0001",
                },
                new RunCheckpointSummary
                {
                    CheckpointId = "auto-6", Tick = 6, Origin = "automatic", Complete = false,
                    Error = "snapshot incomplet", RunId = directoryName + "-RUN-0001",
                },
            ],
        };

        var sheet = new RunSheetReader().Read(packagePath, options: new RunSheetReadOptions { LiveCheckpoints = live });

        RunSheetCheckpoint absent = Assert.Single(sheet.Checkpoints, checkpoint => checkpoint.CheckpointId == "manual-7");
        Assert.Equal(RunSheetCheckpointState.Absent, absent.State);
        Assert.Contains("introuvable", absent.Cause, StringComparison.Ordinal);
        RunSheetCheckpoint queued = Assert.Single(sheet.Checkpoints, checkpoint => checkpoint.CheckpointId == "manuel-9");
        Assert.Equal(RunSheetCheckpointState.Queued, queued.State);
        Assert.Equal("En file", queued.StateLabel);
        RunSheetCheckpoint written = Assert.Single(sheet.Checkpoints, checkpoint => checkpoint.CheckpointId == "manuel-8");
        Assert.Equal(RunSheetCheckpointState.Written, written.State);
        RunSheetCheckpoint failed = Assert.Single(sheet.Checkpoints, checkpoint => checkpoint.CheckpointId == "auto-6");
        Assert.Equal(RunSheetCheckpointState.Failed, failed.State);
        Assert.Equal("Échoué", failed.StateLabel);
        Assert.Contains("snapshot incomplet", failed.Cause, StringComparison.Ordinal);

        string corruptPath = Path.Combine(_packagesRoot, "corrompu.livexp");
        File.WriteAllText(corruptPath, "pas un paquet");
        var corrupt = new RunSheetReader().Read(corruptPath);
        Assert.False(corrupt.PackageReadable);
        Assert.Contains("illisible", corrupt.Cause, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lecture du paquet impossible", corrupt.ReportCause, StringComparison.Ordinal);
    }

    [Fact]
    public void FicheRun_expose_le_rapport_quand_il_existe()
    {
        string path = Path.Combine(_packagesRoot, "avec-rapport.livexp");
        using (var writer = LivexPackageWriter.CreateNew(path, Definition("EXP-1", "Campagne avec rapport"), "0.1.0", DateTimeOffset.UnixEpoch))
        {
            var runJson = "{\"schema\":1,\"runId\":\"RUN-0001\",\"status\":\"Termine\",\"seed\":42,\"agentCount\":3,\"mode\":\"bounded\",\"startedAt\":\"2026-12-18T06:00:00.000Z\",\"endedAt\":\"2026-12-18T06:01:00.000Z\"}";
            string configResolved = "{\"schema\":1,\"runPlan\":" + RunPlanJson("bounded", "Campagne avec rapport") + "}";
            var data = new Dictionary<string, RunDataFile>(StringComparer.Ordinal)
            {
                ["data/stream.jsonl"] = Encoding.UTF8.GetBytes("{\"kind\":\"snapshot\",\"tick\":99}\n"),
            };
            writer.CompleteRun(
                "RUN-0001",
                new RunIndexEntry
                {
                    RunId = "RUN-0001",
                    Status = RunStatuses.Termine,
                    Seed = 42,
                    StartedAt = "2026-12-18T06:00:00.000Z",
                    EndedAt = "2026-12-18T06:01:00.000Z",
                },
                runJson,
                configResolved,
                data,
                [("syne-stdout.log", Encoding.UTF8.GetBytes("ok\n"))],
                JournalLine.Pack(DateTimeOffset.UnixEpoch, "run_completed", "run terminé", "RUN-0001"));
            writer.WriteEntry(PackageConstants.EmergenceReportEntry, "# Rapport d'émergence\n");
            writer.Seal(DateTimeOffset.UnixEpoch.AddMinutes(1));
        }

        var sheet = new RunSheetReader().Read(path);

        Assert.True(sheet.HasReport);
        Assert.Equal(PackageConstants.EmergenceReportEntry, sheet.ReportEntryPath);
        Assert.Contains("# Rapport d'émergence", sheet.ReportMarkdown, StringComparison.Ordinal);
        Assert.Null(sheet.ReportCause);
        Assert.Equal(RunExecutionKind.Bounded, sheet.ExecutionKind);
        Assert.Equal(99, sheet.LastTick);
        Assert.Null(sheet.PackChangeCause);
    }

    [Fact]
    public void PanneauSysteme_lit_pile_chemins_journaux_et_packs()
    {
        string dataRoot = Path.Combine(_root, "data");
        string workspaceRoot = Path.Combine(_root, "workspace");
        SystemPaths paths = SystemPanelReader.PathsFor(dataRoot, workspaceRoot, _packagesRoot);
        Directory.CreateDirectory(Path.Combine(workspaceRoot, "sessions", "syne-0001", "logs"));
        File.WriteAllText(Path.Combine(workspaceRoot, "sessions", "syne-0001", "logs", "stdout.log"), "ligne\n");
        Directory.CreateDirectory(Path.Combine(dataRoot, "sessions"));
        File.WriteAllText(Path.Combine(dataRoot, "sessions", "launcher-session.ndjson"), "{}\n");

        var registry = new ServiceRegistry();
        var syneInstallation = new ComponentInstallation
        {
            ComponentId = "syne",
            Location = Path.Combine(_root, "components", "syne"),
            Manifest = new ComponentManifest { Id = "syne", Name = "SYNE", Version = "0.19.0" },
        };
        var prismInstallation = new ComponentInstallation
        {
            ComponentId = "prism-host",
            Location = Path.Combine(_root, "components", "prism-host"),
            Manifest = new ComponentManifest { Id = "prism-host", Name = "PRISM World Host", Version = "2.0.0-preview.1" },
        };
        var viewerInstallation = new ComponentInstallation
        {
            ComponentId = "prism-viewer",
            Location = Path.Combine(_root, "components", "prism-viewer"),
            Manifest = new ComponentManifest { Id = "prism-viewer", Name = "PRISM Viewer", Version = "2.0.0-preview.1" },
        };
        registry.RegisterInstallation(syneInstallation);
        registry.RegisterInstallation(prismInstallation);
        registry.RegisterInstallation(viewerInstallation);
        registry.Add(new ComponentInstance
        {
            InstanceId = "syne-0001",
            ComponentId = "syne",
            Installation = syneInstallation,
            ProcessId = 1234,
            StartedAt = DateTimeOffset.Parse("2026-12-18T06:00:00Z"),
            Health = new HealthReport { State = ComponentState.Actif, Cause = "run en cours" },
        });
        registry.Add(new ComponentInstance
        {
            InstanceId = "prism-host-0001",
            ComponentId = "prism-host",
            Installation = prismInstallation,
            ProcessId = 1235,
            Health = new HealthReport { State = ComponentState.Pret, Cause = "monde préparé" },
        });

        string packsJson = """
            {
              "schema": "livex.prism.packs.v1",
              "packs": [
                { "id": "livex_minimal", "version": "0.1.0", "directory": "prism/content/minimal", "contentHash": "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6", "valid": true, "errors": [] },
                { "id": "pack_casse", "version": "0.1.0", "directory": "prism/content/casse", "contentHash": null, "valid": false, "errors": [ { "code": "missing_file", "path": "pack.json", "message": "pack.json absent" } ] }
              ]
            }
            """;

        SystemPanel panel = new SystemPanelReader().Read(registry, paths, packsJson);

        Assert.Equal(4, panel.Components.Count);
        Assert.Equal([SystemComponentRole.Syne, SystemComponentRole.Prism, SystemComponentRole.Echos, SystemComponentRole.Viewer],
            panel.Components.Select(component => component.Role).ToArray());
        SystemComponentStatus syne = panel.Components[0];
        Assert.True(syne.Installed);
        Assert.Equal("0.19.0", syne.Version);
        Assert.Equal(ComponentState.Actif, syne.State);
        Assert.Equal("Actif", syne.StateLabel);
        Assert.Equal("run en cours", syne.Cause);
        Assert.Equal(1234, syne.ProcessId);
        Assert.Equal("syne-0001", syne.InstanceId);
        Assert.Contains("syne-0001", syne.LogsDirectory, StringComparison.Ordinal);

        SystemComponentStatus prism = panel.Components[1];
        Assert.Equal(ComponentState.Pret, prism.State);
        Assert.Equal("monde préparé", prism.Cause);
        Assert.Equal(1235, prism.ProcessId);

        SystemComponentStatus echos = panel.Components[2];
        Assert.False(echos.Installed);
        Assert.Equal(ComponentState.Absent, echos.State);
        Assert.Contains("installation non trouvée", echos.Cause, StringComparison.Ordinal);

        SystemComponentStatus viewer = panel.Components[3];
        Assert.True(viewer.Installed);
        Assert.Equal(ComponentState.Inactif, viewer.State);
        Assert.Contains("aucun processus", viewer.Cause, StringComparison.Ordinal);

        Assert.Equal(2, panel.Packs.Count);
        Assert.Equal("4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6", panel.Packs[0].ContentHash);
        Assert.True(panel.Packs[0].Valid);
        Assert.False(panel.Packs[1].Valid);
        Assert.Null(panel.Packs[1].ContentHash);
        Assert.Equal("missing_file", Assert.Single(panel.Packs[1].Errors).Code);
        Assert.Null(panel.PacksCause);

        Assert.Equal(Path.Combine(workspaceRoot, "runs"), panel.Paths.RunsRoot);
        Assert.Equal(Path.Combine(workspaceRoot, "checkpoints", "prism"), panel.Paths.PrismCheckpointsRoot);
        Assert.Equal(Path.Combine(dataRoot, "packages"), SystemPanelReader.PathsFor(dataRoot, workspaceRoot, Path.Combine(dataRoot, "packages")).PackagesRoot);
        Assert.Contains(panel.Logs, log => log.Kind == "instance" && log.InstanceId == "syne-0001" && log.Name == "stdout.log");
        Assert.Contains(panel.Logs, log => log.Kind == "session" && log.Name == "launcher-session.ndjson");
        Assert.Equal(["--list-packs", "content"], PrismPackCatalogReader.BuildArguments("content"));
    }

    [Fact]
    public void PanneauSysteme_signale_une_liste_de_packs_illisible_ou_non_chargee()
    {
        var registry = new ServiceRegistry();
        SystemPaths paths = SystemPanelReader.PathsFor(_root, Path.Combine(_root, "workspace"), _packagesRoot);
        SystemPanel notLoaded = new SystemPanelReader().Read(registry, paths);
        Assert.Empty(notLoaded.Packs);
        Assert.Contains("non chargée", notLoaded.PacksCause, StringComparison.Ordinal);
        SystemPanel invalid = new SystemPanelReader().Read(registry, paths, "{\"schema\":\"autre\"}");
        Assert.Empty(invalid.Packs);
        Assert.Contains("illisible", invalid.PacksCause, StringComparison.Ordinal);
    }

    [Fact]
    public void PlanDraft_defauts_bornes_validation_et_aller_retour()
    {
        RunPlanDraft draft = RunPlanDraft.CreateDefault();

        Assert.Equal(RunPlanFields.All.Count, draft.Fields.Count);
        Assert.Equal(50, draft.Field("population.agents").Value);
        Assert.Equal(1000L, draft.Field("execution.ticksPerRun").Value);
        Assert.Equal(RunPlanExecutionKinds.Bounded, draft.Field("execution.kind").Value);
        Assert.False(draft.IsValid);
        Assert.NotNull(draft.ErrorFor("identity.name"));

        Assert.True(draft.TrySetText("identity.name", "Récolte de pierre — graine 42", out _));
        Assert.True(draft.TrySetText("population.seed", "42", out _));
        Assert.True(draft.TrySetText("world.seed", "42", out _));
        Assert.True(draft.TrySetText("execution.ticksPerRun", "2500", out _));
        Assert.True(draft.TrySetText("execution.ticksPerSecond", "10", out _));
        Assert.True(draft.TrySetText("configOverlay", "{\"agents\":{\"needs\":{\"hungerRate\":0.02}},\"communication\":{\"relayEnabled\":true}}", out _));
        Assert.True(draft.IsValid);

        Assert.False(draft.TrySetText("population.agents", "abc", out string? parseError));
        Assert.Contains("entier attendu", parseError, StringComparison.Ordinal);
        Assert.NotNull(draft.ErrorFor("population.agents"));
        Assert.True(draft.TrySetText("population.agents", "0", out _));
        Assert.Contains("population.agents", draft.ErrorFor("population.agents"), StringComparison.Ordinal);
        Assert.False(draft.IsValid);
        Assert.True(draft.TrySetText("population.agents", "20", out _));
        Assert.True(draft.IsValid);

        using var overlay = JsonDocument.Parse(draft.EngineConfigOverlayJson());
        Assert.Equal(20, overlay.RootElement.GetProperty("agents").GetProperty("initialCount").GetInt32());
        Assert.Equal(0.02, overlay.RootElement.GetProperty("agents").GetProperty("needs").GetProperty("hungerRate").GetDouble());
        Assert.Equal(42UL, overlay.RootElement.GetProperty("random").GetProperty("seed").GetUInt64());
        Assert.Equal(2500, overlay.RootElement.GetProperty("simulation").GetProperty("maxTicks").GetInt32());
        Assert.Equal(10, overlay.RootElement.GetProperty("simulation").GetProperty("ticksPerSecond").GetInt32());
        Assert.True(overlay.RootElement.GetProperty("communication").GetProperty("relayEnabled").GetBoolean());

        IReadOnlyList<string> bounded = draft.BuildSyneArguments(new RunPlanLaunchContext(
            "launcher-config.json",
            RunId: "RUN-0001",
            PrismUrl: "http://127.0.0.1:5201",
            PrismContentDirectory: "content/minimal",
            PrismCheckpointDirectory: "checkpoints",
            ExportDirectory: "out"));
        AssertContainsPair(bounded, "--headless", null);
        AssertContainsPair(bounded, "--max-ticks", "2500");
        AssertContainsPair(bounded, "--config", "launcher-config.json");
        AssertContainsPair(bounded, "--seed", "42");
        AssertContainsPair(bounded, "--run-id", "RUN-0001");
        AssertContainsPair(bounded, "--prism-seed", "42");
        AssertContainsPair(bounded, "--prism-agents", "20");
        AssertContainsPair(bounded, "--prism-content-dir", "content/minimal");
        AssertContainsPair(bounded, "--prism-ticks", "2500");
        AssertContainsPair(bounded, "--prism-ticks-per-second", "10");
        AssertContainsPair(bounded, "--export-stream", null);
        AssertContainsPair(bounded, "--export-dir", "out");

        Assert.True(draft.TrySetText("execution.kind", "continuous", out _));
        Assert.True(draft.IsValid);
        Assert.True(draft.TrySetText("execution.maxTicksPerSecond", "0.5", out _));
        Assert.True(draft.TrySetText("execution.restoreCheckpointId", "manual-9", out _));
        Assert.True(draft.TrySetText("execution.autoSave.everyTicks", "250", out _));
        Assert.True(draft.IsValid);
        IReadOnlyList<string> continuous = draft.BuildSyneArguments(new RunPlanLaunchContext(
            "launcher-config.json",
            RunId: "RUN-0001",
            PrismContentDirectory: "content/minimal",
            PrismCheckpointDirectory: "checkpoints",
            ExportDirectory: "out"));
        Assert.DoesNotContain("--headless", continuous);
        Assert.DoesNotContain("--max-ticks", continuous);
        AssertContainsPair(continuous, "--prism-standby", null);
        AssertContainsPair(continuous, "--prism-restore-checkpoint", "manual-9");
        AssertContainsPair(continuous, "--prism-ticks-per-second", "0.5");
        AssertContainsPair(continuous, "--prism-checkpoint-every", "250");
        AssertContainsPair(continuous, "--config", "launcher-config.json");
        AssertContainsPair(continuous, "--prism-seed", "42");
        AssertContainsPair(continuous, "--export-dir", "out");

        IReadOnlyList<string> host = draft.BuildPrismHostArguments(new RunPlanHostContext("content/minimal"));
        AssertContainsPair(host, "--prepare", null);
        AssertContainsPair(host, "--seed", "42");
        AssertContainsPair(host, "--content", "content/minimal");
        AssertContainsPair(host, "--checkpoint-enabled", "true");
        AssertContainsPair(host, "--checkpoint-interval", "250");
        AssertContainsPair(host, "--checkpoint-retain", "3");
        AssertContainsPair(host, "--checkpoint-on-stop", "true");

        string json = draft.ToJson();
        RunPlanDraft reloaded = RunPlanDraft.FromJson(json);
        Assert.True(reloaded.IsValid);
        Assert.Equal("Récolte de pierre — graine 42", reloaded.Field("identity.name").Value);
        Assert.Equal(20, reloaded.Field("population.agents").Value);
        Assert.Equal("continuous", reloaded.Field("execution.kind").Value);
        Assert.Equal(0.5, reloaded.Field("execution.maxTicksPerSecond").Value);
        Assert.Equal(json, reloaded.ToJson());

        string draftPath = Path.Combine(_root, "plans", "brouillon.json");
        draft.SaveToFile(draftPath);
        RunPlanDraft loaded = RunPlanDraft.LoadFromFile(draftPath);
        Assert.Equal(draft.ToJson(), loaded.ToJson());
        Assert.NotNull(draft.ResolvedConfigurationJson());
        draft.ResetToDefaults();
        Assert.Equal(50, draft.Field("population.agents").Value);
        Assert.False(draft.IsValid);
    }

    [Fact]
    public void PlanDraft_reprise_verrouille_graine_pack_monde_population_et_identite()
    {
        var origin = new RunPlanCheckpointIdentity(
            RunId: "RUN-0001",
            Name: "Run repris",
            AgentCount: 12,
            Seed: 77,
            WorldSeed: 77,
            Coupled: true,
            PackId: "livex_minimal",
            PackVersion: "0.1.0",
            ContentHash: "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6");

        RunPlanDraft draft = RunPlanDraft.CreateForResume(origin, "manual-9");

        Assert.True(draft.Plan.Resume?.Active);
        Assert.Equal("manual-9", draft.Plan.Resume!.OriginCheckpointId);
        Assert.Equal("RUN-0001", draft.Plan.Identity.RunId);
        Assert.Equal(RunPlanExecutionKinds.Continuous, draft.Plan.Execution.Kind);
        Assert.True(draft.IsValid);
        foreach (string key in new[]
        {
            "population.seed", "population.agents", "world.coupled", "world.seed",
            "world.packId", "world.packVersion", "world.contentHash",
            "identity.runId", "identity.name",
        })
        {
            RunPlanFieldState field = draft.Field(key);
            Assert.True(field.IsLocked, $"champ non verrouillé : {key}");
            Assert.False(string.IsNullOrWhiteSpace(field.LockCause));
        }

        Assert.False(draft.TrySetText("population.seed", "78", out string? error));
        Assert.Contains("verrouillé", error, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => draft.SetValue("world.seed", 78));
        Assert.Equal(77L, draft.Field("population.seed").Value);
        Assert.True(draft.TrySetText("execution.maxTicksPerSecond", "2", out _));
        Assert.Equal(2.0, draft.Field("execution.maxTicksPerSecond").Value);

        RunPlanDraft modified = RunPlanDraft.CreateDefault();
        modified.TrySetText("identity.name", "Autre", out _);
        modified.TrySetText("population.seed", "1", out _);
        modified.TrySetText("population.agents", "2", out _);
        modified.TrySetText("world.seed", "1", out _);
        IReadOnlyList<string> errors = modified.EnterResume(origin, "manual-9");
        Assert.NotEmpty(errors);
        Assert.Contains(errors, message => message.Contains("champ verrouillé « graine »", StringComparison.Ordinal));
        Assert.False(modified.Field("population.seed").IsLocked);
        Assert.Null(modified.Plan.Resume);
    }

    private static void AssertContainsPair(IReadOnlyList<string> arguments, string flag, string? value)
    {
        int index = arguments.ToList().IndexOf(flag);
        Assert.True(index >= 0, $"argument absent : {flag} ({string.Join(' ', arguments)})");
        if (value is not null)
        {
            Assert.True(index + 1 < arguments.Count, $"valeur absente pour {flag}");
            Assert.Equal(value, arguments[index + 1]);
        }
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
