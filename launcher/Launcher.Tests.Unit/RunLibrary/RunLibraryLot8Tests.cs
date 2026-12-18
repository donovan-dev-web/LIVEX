// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Tests unitaires du lot 8 : résultats dans la fiche Run et analyse intégrée du flux archivé.

using System.Text;
using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
using Launcher.Package;
using Launcher.Presentation.ViewModel;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.RunLibraryTests;

public sealed class RunLibraryLot8Tests : IDisposable
{
    private const string PackHash = "4c73929b3cd15459f935f36acec4a89531c38b8cd4ba1b810291cf2a9299ddb6";
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"livex-lot8-{Guid.NewGuid():N}");

    public RunLibraryLot8Tests() => Directory.CreateDirectory(_root);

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

    private static string StreamText(bool includeDecision = true) => string.Join("\n", new[]
    {
        "{\"type\":\"world_initialized\",\"version\":\"0.10.0\",\"engineVersion\":\"0.20.0\",\"runId\":\"RUN-0001\",\"seed\":42}",
        "{\"type\":\"snapshot\",\"version\":5,\"engineVersion\":\"0.20.0\",\"runId\":\"RUN-0001\",\"seed\":42,\"tick\":1,\"simulatedTimeSeconds\":1.5,\"aliveCount\":2,\"agents\":[{\"id\":\"1\",\"species\":\"human\",\"energy\":80.5,\"hunger\":20,\"thirst\":30,\"fatigue\":10,\"currentAction\":\"Drink\",\"currentIntention\":\"Drink\"},{\"id\":\"2\",\"species\":\"human\",\"energy\":70,\"hunger\":25,\"thirst\":35,\"fatigue\":15,\"currentAction\":\"Eat\",\"currentIntention\":\"Eat\"}],\"actions\":[{\"agentId\":\"1\",\"action\":\"Eat\",\"outcome\":\"executed\",\"cause\":null},{\"agentId\":\"2\",\"action\":\"Drink\",\"outcome\":\"blocked\",\"cause\":\"not_perceived\"}]}",
        "{\"type\":\"tick_summary\",\"tick\":1,\"value\":{\"aliveCount\":2}}",
        "{\"type\":\"agent_spawned\",\"tick\":1,\"agentId\":\"2\",\"value\":{\"parent\":\"1\"}}",
        "{\"type\":\"snapshot\",\"version\":5,\"engineVersion\":\"0.20.0\",\"runId\":\"RUN-0001\",\"seed\":42,\"tick\":2,\"simulatedTimeSeconds\":3.0,\"aliveCount\":2,\"agents\":[{\"id\":\"1\",\"species\":\"human\",\"energy\":78,\"hunger\":22,\"thirst\":28,\"fatigue\":12,\"currentAction\":\"Drink\",\"currentIntention\":\"Drink\"},{\"id\":\"2\",\"species\":\"human\",\"energy\":68,\"hunger\":27,\"thirst\":33,\"fatigue\":17,\"currentAction\":\"Eat\",\"currentIntention\":\"Eat\"}],\"actions\":[{\"agentId\":\"1\",\"action\":\"Drink\",\"outcome\":\"blocked\",\"cause\":\"source_not_found\"},{\"agentId\":\"2\",\"action\":\"Eat\",\"outcome\":\"executed\",\"cause\":null}]}",
        "{\"type\":\"tick_summary\",\"tick\":2,\"value\":{\"aliveCount\":2}}",
        "{\"type\":\"action_completed\",\"tick\":2,\"agentId\":\"1\",\"action\":\"Drink\",\"cause\":\"source_not_found\",\"value\":{\"outcome\":\"blocked\",\"reason\":\"source_not_found\"}}",
        "{\"type\":\"group_formed\",\"tick\":2,\"agentId\":\"1\",\"targetId\":\"2\",\"cause\":\"cohesion\",\"value\":{\"groupId\":\"g-1\"}}",
        includeDecision ? "{\"type\":\"decision_made\",\"tick\":2,\"agentId\":\"1\",\"action\":\"Drink\",\"cause\":\"hunger=22,thirst=28,fatigue=12\"}" : string.Empty,
    }.Where(line => line.Length > 0)) + "\n";

    private static ExperimentDefinition Definition(string id, string title = "Run de test — graine 42") => new()
    {
        Id = id,
        Title = title,
        Profile = WellKnownProfiles.ImmersionV2,
        Simulation = WellKnownSimulations.Reference,
        RunCount = 1,
        Ticks = 0,
        TicksPerSecond = 10,
        AgentCount = 2,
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

    private static string RunPlanJson(string kind, string name) => $$"""
        {
          "schema": 1,
          "identity": { "runId": "RUN-0001", "name": "{{name}}" },
          "population": { "agents": 2, "seed": 42 },
          "world": {
            "coupled": true,
            "packId": "livex_minimal",
            "packVersion": "0.1.0",
            "contentHash": "{{PackHash}}",
            "seed": 42,
            "seedStrategy": "fixed"
          },
          "execution": {
            "kind": "{{kind}}",
            "ticksPerRun": {{(kind == "bounded" ? 2 : 0)}},
            "maxTicksPerSecond": 10,
            "autoSave": { "enabled": true, "everyTicks": 500, "retain": 3, "checkpointOnStop": true }
          }
        }
        """;

    private string WritePackage(
        string fileName,
        string streamText = "",
        bool includeStream = true,
        string? reportText = null,
        string status = RunStatuses.Annule,
        string kind = "continuous",
        string? name = "Run de test — graine 42",
        IReadOnlyList<(string Name, string Content)>? logs = null)
    {
        string directory = Path.Combine(_root, "runs", fileName);
        Directory.CreateDirectory(directory);
        string packagePath = Path.Combine(directory, fileName + ".livexp");
        string title = name ?? "Run de test — graine 42";
        string runJson = $$"""
            {
              "schema": 1,
              "runId": "RUN-0001",
              "experimentId": "{{fileName}}",
              "analyticsRunId": "{{fileName}}-RUN-0001",
              "status": "{{status}}",
              "attempt": 1,
              "seed": 42,
              "agentCount": 2,
              "ticksRequested": {{(kind == "bounded" ? "2" : "null")}},
              "mode": "{{kind}}",
              "simulation": "reference",
              "cause": "{{(status == RunStatuses.Annule ? "arrêt propre de la session viewer" : "")}}",
              "startedAt": "2026-12-18T06:00:00.000Z",
              "endedAt": "2026-12-18T06:01:00.000Z"
            }
            """;
        string configResolved = $$"""
            {
              "schema": 1,
              "runPlan": {{RunPlanJson(kind, title)}},
              "campaign": {{ContractJson.Serialize(Definition(fileName, title))}}
            }
            """;
        var dataFiles = new Dictionary<string, RunDataFile>(StringComparer.Ordinal);
        if (includeStream)
        {
            dataFiles["data/stream.jsonl"] = Encoding.UTF8.GetBytes(streamText);
        }

        IReadOnlyList<(string Name, string Content)> logFiles = logs ?? [("syne-stdout.log", "ligne 1\nSYNE — arrêt propre\n")];
        var logEntries = logFiles.Select(log => (log.Name, Encoding.UTF8.GetBytes(log.Content))).ToList();
        using (var writer = LivexPackageWriter.CreateNew(
            packagePath,
            Definition(fileName, title),
            "0.1.0",
            DateTimeOffset.Parse("2026-12-18T06:00:00Z")))
        {
            writer.CompleteRun(
                "RUN-0001",
                new RunIndexEntry
                {
                    RunId = "RUN-0001",
                    Status = status,
                    Seed = 42,
                    Attempt = 1,
                    StartedAt = "2026-12-18T06:00:00.000Z",
                    EndedAt = "2026-12-18T06:01:00.000Z",
                    Cause = status == RunStatuses.Annule ? "arrêt propre de la session viewer" : null,
                },
                runJson,
                configResolved,
                dataFiles,
                logEntries,
                JournalLine.Pack(DateTimeOffset.Parse("2026-12-18T06:01:00Z"), "run_completed", "run terminé", "RUN-0001"));
            if (reportText is not null)
            {
                writer.WriteEntry(PackageConstants.EmergenceReportEntry, reportText);
            }

            writer.Seal(DateTimeOffset.Parse("2026-12-18T06:01:00Z"));
        }

        return packagePath;
    }

    private static ShellRunDetailViewModel DetailFor(RunSheet sheet, string name = "Run de test — graine 42")
    {
        var entry = new RunLibraryEntry
        {
            Key = sheet.SourcePath,
            RunId = sheet.RunId,
            AnalyticalRunId = sheet.AnalyticalRunId,
            ExperimentId = sheet.ExperimentId,
            Name = name,
            State = RunLibraryState.Annule,
            ExecutionKind = sheet.ExecutionKind,
            Seed = sheet.Seed,
            AgentCount = sheet.AgentCount,
            PackId = sheet.PackId,
            PackVersion = sheet.PackVersion,
            ContentHash = sheet.ContentHash,
            LastTick = sheet.LastTick,
        };
        return new ShellRunDetailViewModel(new ShellRunRowViewModel(entry), sheet);
    }

    [Fact]
    public void Analyse_lit_le_flux_reel_le_rapport_et_les_journaux_du_paquet()
    {
        const string reportText = "# Rapport d'émergence\n\nGroupes formés.\n";
        string packagePath = WritePackage("RUN-LOT8-1", StreamText(), reportText: reportText);

        RunSheet sheet = new RunSheetReader().Read(packagePath, "RUN-0001");
        Assert.Equal(reportText, sheet.ReportMarkdown);
        Assert.True(sheet.HasStream);
        Assert.Equal("runs/RUN-0001/data/stream.jsonl", sheet.StreamEntryPath);
        Assert.Null(sheet.StreamCause);
        Assert.Equal(2, sheet.LastTick);
        Assert.True(sheet.HasReport);

        RunAnalysis analysis = new RunAnalysisReader().Read(packagePath, "RUN-0001", new RunAnalysisReadOptions { Sheet = sheet });
        Assert.Equal("paquet .livexp", analysis.SourceKind);
        Assert.True(analysis.StreamPresent);
        Assert.Null(analysis.StreamCause);
        Assert.Equal("RUN-0001", analysis.RunId);
        Assert.Equal("0.20.0", analysis.EngineVersion);
        Assert.Equal(42, analysis.StreamSeed);
        Assert.Equal(9, analysis.FrameCount);
        Assert.Equal(2, analysis.SnapshotCount);
        Assert.Equal(2, analysis.TickSummaryCount);
        Assert.Equal(4, analysis.EventCount);
        Assert.Equal(1, analysis.FirstTick);
        Assert.Equal(2, analysis.LastTick);
        Assert.Equal(0, analysis.MalformedLineCount);
        Assert.Equal(0, analysis.IncompleteLineCount);

        Assert.Equal(2, analysis.Points.Count);
        Assert.Equal(1, analysis.Points[0].Tick);
        Assert.Equal(2, analysis.Points[0].AliveCount);
        Assert.Equal(2, analysis.Points[0].AgentCount);
        Assert.Equal(2, analysis.Points[0].ActionCount);
        Assert.Equal(1.5, analysis.Points[0].SimulatedTimeSeconds);
        Assert.Equal(2, analysis.Points[1].Tick);
        Assert.Equal("2", analysis.Points[1].AliveText);
        Assert.Equal("3 s", analysis.Points[1].TimeText);

        Assert.Equal(3, analysis.TotalNotableEvents);
        Assert.False(analysis.EventsLimited);
        Assert.Equal(3, analysis.Events.Count);
        Assert.DoesNotContain(analysis.Events, item => item.Type == "decision_made");
        RunAnalysisEvent failedAction = Assert.Single(analysis.Events, item => item.Type == "action_completed");
        Assert.Equal("blocked", failedAction.OutcomeText);
        Assert.Equal("source_not_found", failedAction.CauseText);
        Assert.Contains(analysis.Events, item => item.Type == "agent_spawned");
        Assert.Contains(analysis.Events, item => item.Type == "group_formed" && item.TargetText == "2");

        Assert.Equal(2, analysis.Agents.Count);
        Assert.Equal(2, analysis.AgentsTick);
        RunAnalysisAgent first = analysis.Agents[0];
        Assert.Equal("1", first.Id);
        Assert.Equal(1, first.FirstTick);
        Assert.Equal(2, first.LastTick);
        Assert.Equal(78, first.Energy);
        Assert.Equal("Drink", first.ActionText);
        Assert.Equal("Drink", first.IntentionText);

        Assert.Contains(analysis.Causes, cause =>
            cause.Origin == "Action (snapshot)" && cause.Label == "Drink" && cause.Outcome == "blocked" && cause.Cause == "not_perceived" && cause.Occurrences == 1 && cause.FirstTick == 1 && cause.LastTick == 1);
        Assert.Contains(analysis.Causes, cause =>
            cause.Origin == "Action (snapshot)" && cause.Label == "Eat" && cause.Outcome == "executed" && cause.Occurrences == 2 && cause.FirstTick == 1 && cause.LastTick == 2);
        Assert.Contains(analysis.Causes, cause =>
            cause.Origin == "Événement (flux)" && cause.Label == "action_completed" && cause.Outcome == "blocked" && cause.Cause == "source_not_found" && cause.Occurrences == 1);
        Assert.Contains(analysis.Causes, cause =>
            cause.Origin == "Événement (flux)" && cause.Label == "group_formed" && cause.Cause == "cohesion");
        Assert.DoesNotContain(analysis.Causes, cause => cause.Label == "decision_made");

        RunAnalysisLog log = Assert.Single(analysis.Logs);
        Assert.Equal("syne-stdout.log", log.Name);
        Assert.Equal("runs/RUN-0001/logs/syne-stdout.log", log.Location);
        Assert.Equal(2, log.LineCount);
        Assert.Null(log.Cause);
        Assert.Contains("SYNE — arrêt propre", log.TailText, StringComparison.Ordinal);

        Assert.True(analysis.ReportPresent);
        Assert.Equal(PackageConstants.EmergenceReportEntry, analysis.ReportEntryPath);
        Assert.Equal(reportText, analysis.ReportText);
        Assert.Null(analysis.ReportCause);
    }

    [Fact]
    public void Fiche_run_affiche_les_resultats_et_le_rapport_present_ou_absent_avec_cause()
    {
        string withReport = WritePackage("RUN-LOT8-FICHE", StreamText(), reportText: "# Rapport d'émergence\n");
        RunSheet sheetWithReport = new RunSheetReader().Read(withReport, "RUN-0001");
        ShellRunDetailViewModel detailWithReport = DetailFor(sheetWithReport);
        Assert.Equal("Run de test — graine 42", detailWithReport.Name);
        Assert.Equal("RUN-0001", detailWithReport.RunId);
        Assert.Equal("Annule", detailWithReport.StatusText);
        Assert.Equal("Continu · visible", detailWithReport.ExecutionLabel);
        Assert.Equal("42", detailWithReport.SeedText);
        Assert.Equal("2", detailWithReport.AgentsText);
        Assert.Contains("livex_minimal", detailWithReport.PackText, StringComparison.Ordinal);
        Assert.Equal("2", detailWithReport.LastTickText);
        Assert.Contains("présent", detailWithReport.StreamStatusText, StringComparison.Ordinal);
        Assert.True(detailWithReport.HasReport);
        Assert.Contains("présent", detailWithReport.ReportStatusText, StringComparison.Ordinal);
        Assert.Contains("# Rapport d'émergence", detailWithReport.ReportText, StringComparison.Ordinal);

        string withoutReport = WritePackage("RUN-LOT8-SANS-RAPPORT", StreamText(), status: RunStatuses.Termine, kind: "bounded");
        RunSheet sheetWithoutReport = new RunSheetReader().Read(withoutReport, "RUN-0001");
        ShellRunDetailViewModel detailWithoutReport = DetailFor(sheetWithoutReport);
        Assert.False(detailWithoutReport.HasReport);
        Assert.Contains("absent", detailWithoutReport.ReportCause, StringComparison.Ordinal);
        Assert.Contains("ECHOS", detailWithoutReport.ReportCause, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(detailWithoutReport.ReportStatusText));
        Assert.Contains("absent", detailWithoutReport.ReportStatusText, StringComparison.Ordinal);
        Assert.Equal("Borné · headless", detailWithoutReport.ExecutionLabel);
        Assert.Equal(RunStatuses.Termine, detailWithoutReport.StatusText);
        Assert.Equal("2", detailWithoutReport.LastTickText);
    }

    [Fact]
    public void Archive_Annule_scellee_reste_lisible_et_analysable()
    {
        string packagePath = WritePackage("RUN-LOT8-ANNULE", StreamText(), status: RunStatuses.Annule);
        RunSheet sheet = new RunSheetReader().Read(packagePath, "RUN-0001");

        Assert.True(sheet.PackageReadable);
        Assert.Equal(PackageStates.Sealed, sheet.PackageState);
        Assert.Equal(RunStatuses.Annule, sheet.Status);
        Assert.True(sheet.HasStream);
        Assert.Equal(2, sheet.LastTick);
        Assert.False(sheet.HasReport);
        Assert.Contains("Annule", sheet.ReportCause, StringComparison.Ordinal);

        RunAnalysis analysis = new RunAnalysisReader().Read(packagePath, "RUN-0001");
        Assert.Equal(2, analysis.Points.Count);
        Assert.Equal(3, analysis.Events.Count);
        Assert.Equal(2, analysis.Agents.Count);
        Assert.False(analysis.ReportPresent);
        Assert.Contains("absent", analysis.ReportCause, StringComparison.Ordinal);
        Assert.Null(analysis.StreamCause);
    }

    [Fact]
    public void Flux_vide_ou_absent_est_signale_par_sa_cause_sans_planter()
    {
        string emptyPath = WritePackage("RUN-LOT8-VIDE", streamText: string.Empty, logs: []);
        RunSheet emptySheet = new RunSheetReader().Read(emptyPath, "RUN-0001");
        Assert.True(emptySheet.HasStream);
        Assert.Equal(0, emptySheet.StreamSizeBytes);

        RunAnalysis empty = new RunAnalysisReader().Read(emptyPath, "RUN-0001");
        Assert.True(empty.StreamPresent);
        Assert.Equal(0, empty.FrameCount);
        Assert.Empty(empty.Points);
        Assert.Empty(empty.Events);
        Assert.Empty(empty.Agents);
        Assert.Empty(empty.Causes);
        Assert.Contains("vide", empty.StreamCause, StringComparison.Ordinal);
        Assert.True(empty.ReportCause is not null);
        Assert.NotNull(empty.LogsCause);
        Assert.Empty(empty.Logs);

        string absentPath = WritePackage("RUN-LOT8-SANS-FLUX", includeStream: false);
        RunSheet absentSheet = new RunSheetReader().Read(absentPath, "RUN-0001");
        Assert.False(absentSheet.HasStream);
        Assert.Contains("absent", absentSheet.StreamCause, StringComparison.Ordinal);
        RunAnalysis absent = new RunAnalysisReader().Read(absentPath, "RUN-0001");
        Assert.False(absent.StreamPresent);
        Assert.Empty(absent.Points);
        Assert.Contains("absent", absent.StreamCause, StringComparison.Ordinal);
        Assert.Single(absent.Logs);
    }

    [Fact]
    public void Flux_incomplet_et_ligne_illisible_sont_signales_et_les_trames_valides_reste_lues()
    {
        string stream = string.Join("\n", new[]
        {
            "{\"type\":\"snapshot\",\"tick\":1,\"aliveCount\":2}",
            "ceci-n-est-pas-du-json",
            "{\"type\":\"snapshot\",\"tick\":2,\"aliveCount\":1}",
            "{\"type\":\"snapshot\",\"tick\":3,\"alive",
        }) + "\n";
        string packagePath = WritePackage("RUN-LOT8-INCOMPLET", stream, logs: []);

        RunAnalysis analysis = new RunAnalysisReader().Read(packagePath, "RUN-0001");

        Assert.Equal(2, analysis.Points.Count);
        Assert.Equal(1, analysis.Points[0].Tick);
        Assert.Equal(2, analysis.Points[1].Tick);
        Assert.Equal(1, analysis.MalformedLineCount);
        Assert.Equal(1, analysis.IncompleteLineCount);
        Assert.Contains("incomplet", analysis.StreamCause, StringComparison.Ordinal);
        Assert.Contains("illisible", analysis.StreamCause, StringComparison.Ordinal);
        Assert.Equal(1, analysis.FirstTick);
        Assert.Equal(2, analysis.LastTick);
    }

    [Fact]
    public void Analyse_lit_un_dossier_de_run_local_sans_paquet()
    {
        string directory = Path.Combine(_root, "runs", "DOSSIER-LOT8");
        Directory.CreateDirectory(Path.Combine(directory, "data"));
        Directory.CreateDirectory(Path.Combine(directory, "logs"));
        File.WriteAllText(Path.Combine(directory, "data", "stream.jsonl"), StreamText());
        File.WriteAllText(Path.Combine(directory, "logs", "syne-stdout.log"), "ligne locale\nArrêt propre\n");

        RunSheet sheet = new RunSheetReader().Read(directory, "DOSSIER-LOT8");
        Assert.True(sheet.HasStream);
        Assert.Null(sheet.StreamCause);

        RunAnalysis analysis = new RunAnalysisReader().Read(directory, "DOSSIER-LOT8", new RunAnalysisReadOptions { Sheet = sheet });

        Assert.Equal("dossier de run", analysis.SourceKind);
        Assert.True(analysis.StreamPresent);
        Assert.Null(analysis.StreamCause);
        Assert.Equal(2, analysis.Points.Count);
        RunAnalysisLog log = Assert.Single(analysis.Logs);
        Assert.Equal("syne-stdout.log", log.Name);
        Assert.Contains("Arrêt propre", log.TailText, StringComparison.Ordinal);
        Assert.False(analysis.ReportPresent);
        Assert.Contains("paquet .livexp absent", analysis.ReportCause, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Vue_modele_analyse_charge_courbe_tableaux_causes_et_rapport()
    {
        string packagePath = WritePackage("RUN-LOT8-VM", StreamText(), reportText: "# Rapport d'émergence\n\nTexte.\n");
        var viewModel = new RunAnalysisViewModel(new RunAnalysisReader(), packagePath, "RUN-0001", "Run de test");

        await viewModel.LoadAsync();

        Assert.False(viewModel.IsLoading);
        Assert.False(viewModel.HasLoadCause);
        Assert.Contains("Run de test", viewModel.Title, StringComparison.Ordinal);
        Assert.Contains("RUN-0001", viewModel.Title, StringComparison.Ordinal);
        Assert.Contains("paquet .livexp", viewModel.SourceText, StringComparison.Ordinal);
        Assert.False(viewModel.HasStreamCause);
        Assert.Contains("2 instantané(s)", viewModel.StreamSummaryText, StringComparison.Ordinal);
        Assert.Contains("un par instantané publié", viewModel.SamplingNote, StringComparison.Ordinal);
        Assert.Equal(2, viewModel.PopulationPoints.Count);
        Assert.True(viewModel.HasPopulationCurve);
        Assert.NotEmpty(viewModel.PopulationSeries);
        Assert.NotEmpty(viewModel.PopulationXAxes);
        Assert.NotEmpty(viewModel.PopulationYAxes);
        Assert.True(viewModel.HasEvents);
        Assert.Contains("3 événement(s) marquant(s)", viewModel.EventsNote, StringComparison.Ordinal);
        Assert.True(viewModel.HasAgents);
        Assert.True(viewModel.HasCauses);
        Assert.Contains(viewModel.Causes, cause => cause.CauseText == "source_not_found");
        Assert.True(viewModel.HasLogs);
        Assert.Contains("SYNE — arrêt propre", Assert.Single(viewModel.Logs).TailText, StringComparison.Ordinal);
        Assert.True(viewModel.HasReport);
        Assert.False(viewModel.HasNoReport);
        Assert.Contains("présent", viewModel.ReportStatusText, StringComparison.Ordinal);
        Assert.Contains("# Rapport d'émergence", viewModel.ReportText, StringComparison.Ordinal);
        Assert.True(viewModel.HasAnyData);
        Assert.False(viewModel.HasNoData);
    }

    [Fact]
    public async Task Vue_modele_analyse_flux_vide_ou_source_illisible_explique_sans_courbe_ni_erreur_brute()
    {
        string emptyPath = WritePackage("RUN-LOT8-VM-VIDE", streamText: string.Empty, logs: []);
        var emptyViewModel = new RunAnalysisViewModel(new RunAnalysisReader(), emptyPath, "RUN-0001");
        await emptyViewModel.LoadAsync();

        Assert.False(emptyViewModel.HasLoadCause);
        Assert.True(emptyViewModel.HasStreamCause);
        Assert.Contains("vide", emptyViewModel.StreamCause, StringComparison.Ordinal);
        Assert.True(emptyViewModel.HasNoPopulationCurve);
        Assert.Empty(emptyViewModel.PopulationSeries);
        Assert.Empty(emptyViewModel.PopulationPoints);
        Assert.Contains("vide", emptyViewModel.PointsEmptyCause, StringComparison.Ordinal);
        Assert.True(emptyViewModel.HasNoReport);
        Assert.Contains("absent", emptyViewModel.ReportCause, StringComparison.Ordinal);
        Assert.True(emptyViewModel.HasLogsCause);
        Assert.True(emptyViewModel.HasNoData);

        string corruptDirectory = Path.Combine(_root, "runs", "RUN-LOT8-VM-CORROMPU");
        Directory.CreateDirectory(corruptDirectory);
        string corruptPath = Path.Combine(corruptDirectory, "RUN-LOT8-VM-CORROMPU.livexp");
        File.WriteAllText(corruptPath, "pas un paquet");
        var corruptViewModel = new RunAnalysisViewModel(new RunAnalysisReader(), corruptPath);
        await corruptViewModel.LoadAsync();

        Assert.False(corruptViewModel.HasLoadCause);
        Assert.True(corruptViewModel.HasStreamCause);
        Assert.Contains("illisible", corruptViewModel.StreamCause, StringComparison.OrdinalIgnoreCase);
        Assert.False(corruptViewModel.HasPopulationCurve);
        Assert.True(corruptViewModel.HasNoData);
        Assert.Contains("illisible", corruptViewModel.NoDataCause, StringComparison.OrdinalIgnoreCase);
    }
}
