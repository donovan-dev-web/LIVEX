// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Archive .livexp d'un run continu visible (lot 3) : scellement, lisibilité hors dossier de travail.

using System.Text;
using System.Text.Json;
using Launcher.Domain.Model;
using Launcher.Package;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.Unit.Package;

public sealed class ViewerRunArchiveTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"livexp-viewer-{Guid.NewGuid():N}");

    public ViewerRunArchiveTests()
    {
        Directory.CreateDirectory(_directory);
    }

    private static ViewerRunArchiveRequest Request(string packagePath, string? streamSourcePath = null)
    {
        var definition = new ExperimentDefinition
        {
            Id = "VIEWER-TEST-001",
            Title = "Run continu visible — graine 42",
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

        var dataFiles = new Dictionary<string, RunDataFile>(StringComparer.Ordinal)
        {
            ["data/checkpoints.json"] = Encoding.UTF8.GetBytes("{\"schema\":1,\"syne\":[]}\n"),
            ["data/pack.json"] = Encoding.UTF8.GetBytes("{\"id\":\"livex_minimal\",\"version\":\"0.1.0\"}\n"),
        };
        if (streamSourcePath is not null)
        {
            dataFiles["data/stream.jsonl"] = RunDataFile.FromFile(streamSourcePath);
        }

        return new ViewerRunArchiveRequest(
            packagePath,
            definition,
            "0.1.0",
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch.AddSeconds(30),
            "RUN-0001",
            42,
            "{\"runId\":\"RUN-0001\",\"status\":\"Annule\"}",
            "{\"schema\":1,\"runPlan\":{\"execution\":{\"kind\":\"continuous\"}}}",
            dataFiles,
            [("syne-stdout.log", Encoding.UTF8.GetBytes("SYNE — boucle couplée\n"))],
            [new JsonComponentRef { Id = "syne", Version = "0.17.0" }, new JsonComponentRef { Id = "prism-host", Version = "2.0.0" }],
            "arrêt propre de la session viewer");
    }

    [Fact]
    public void Archive_scellee_est_relisible_sans_le_dossier_de_travail()
    {
        string streamPath = Path.Combine(_directory, "working-stream.jsonl");
        File.WriteAllText(streamPath, "{\"kind\":\"snapshot\",\"tick\":0}\n{\"kind\":\"snapshot\",\"tick\":1}\n");
        string packagePath = Path.Combine(_directory, "viewer.livexp");

        string sealedPath = ViewerRunArchive.WriteAndSeal(Request(packagePath, streamPath));

        // Le dossier de travail disparaît avant la relecture : le paquet doit se suffire.
        File.Delete(streamPath);

        using var reader = new LivexPackageReader(sealedPath);
        Assert.Equal(PackageStates.Sealed, reader.Manifest.State);
        Assert.Equal(RunStatuses.Annule, reader.RunIndex.Runs.Single().Status);
        Assert.Equal("RUN-0001", reader.RunIndex.Runs.Single().RunId);
        Assert.Equal(WellKnownProfiles.ImmersionV2, reader.Experiment.Profile);
        Assert.Equal("viewer.livexp", Path.GetFileName(sealedPath));
        Assert.NotNull(reader.ReadWorld());
        Assert.Equal("livex_minimal", reader.ReadWorld()!.Pack!.Id);
        Assert.Equal(2, reader.Manifest.Components.Count);

        string stream = Encoding.UTF8.GetString(reader.ReadEntry("runs/RUN-0001/data/stream.jsonl")!);
        Assert.Contains("\"tick\":1", stream);
        string checkpoints = Encoding.UTF8.GetString(reader.ReadEntry("runs/RUN-0001/data/checkpoints.json")!);
        Assert.Contains("\"schema\":1", checkpoints);
        string config = Encoding.UTF8.GetString(reader.ReadEntry("runs/RUN-0001/config.resolved.json")!);
        Assert.Contains("continuous", config);
        Assert.True(reader.VerifyRunIntegrity("RUN-0001", out var problems), string.Join("; ", problems));
        Assert.Contains(reader.Journal(), line => line.Event == "run_cancelled");
        Assert.Contains(reader.Journal(), line => line.Event == "package_sealed");
    }

    [Fact]
    public void Le_paquet_archive_le_flux_et_les_journaux_du_run_continu()
    {
        string packagePath = Path.Combine(_directory, "viewer-stream.livexp");
        string streamPath = Path.Combine(_directory, "stream.jsonl");
        File.WriteAllText(streamPath, "{\"kind\":\"snapshot\",\"tick\":4}\n");

        ViewerRunArchive.WriteAndSeal(Request(packagePath, streamPath));

        using var reader = new LivexPackageReader(packagePath);
        string[] entries = reader.ListRunLogEntries().ToArray();
        Assert.Contains("runs/RUN-0001/logs/syne-stdout.log", entries);
        Assert.NotNull(reader.ReadEntry("runs/RUN-0001/data/stream.jsonl"));
        using var manifest = JsonDocument.Parse(Encoding.UTF8.GetString(reader.ReadEntry("manifest.json")!));
        Assert.Equal("sealed", manifest.RootElement.GetProperty("state").GetString());
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
