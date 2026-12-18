// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Lot 7 — lancement réel depuis un plan de run, par le chemin exact du Launcher
//        (LauncherShellViewModel + OrchestrationFacade + CampaignRunner) contre les vrais
//        composants publiés : run borné headless, run continu visible, reprise, archives.

using System.Diagnostics;
using System.Text.Json;
using Launcher.App.Composition;
using Launcher.Application.RunLibrary;
using Launcher.Domain.Model;
using Launcher.Package;
using Launcher.Presentation.ViewModel;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Xunit;

namespace Launcher.Tests.EndToEnd;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class RequiresStagingComponentsFactAttribute : FactAttribute
{
    public RequiresStagingComponentsFactAttribute()
    {
        string? staging = Environment.GetEnvironmentVariable("LIVEX_STAGING_COMPONENTS_DIR");
        if (string.IsNullOrWhiteSpace(staging) || !Directory.Exists(staging))
        {
            Skip = "Requires LIVEX_STAGING_COMPONENTS_DIR pointing to dist/staging/win-x64.";
        }
        else if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
        {
            Skip = "Composants réels pris en charge sous Windows et Linux uniquement.";
        }
    }
}

[Collection("Composition")]
public sealed class PlanLaunchRealEndToEndTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"livex-lot7-e2e-{Guid.NewGuid():N}");
    private readonly string _staging;
    private readonly string _componentsRoot;
    private readonly string _packagesRoot;
    private readonly string _dataRoot;
    private readonly string _workspaceRoot;

    public PlanLaunchRealEndToEndTests()
    {
        _staging = Environment.GetEnvironmentVariable("LIVEX_STAGING_COMPONENTS_DIR") ?? string.Empty;
        _componentsRoot = Path.Combine(_root, "components");
        _packagesRoot = Path.Combine(_root, "packages");
        _dataRoot = Path.Combine(_root, "data");
        _workspaceRoot = Path.Combine(_dataRoot, "workspace");
    }

    [RequiresStagingComponentsFact]
    public async Task Run_borne_headless_lance_depuis_le_plan_atteint_son_tick_et_scelle_son_archive()
    {
        InstallComponents();
        using var composition = new LauncherComposition(_packagesRoot, _componentsRoot, _dataRoot);
        var shell = new LauncherShellViewModel(composition.Facade);
        await shell.InitializeAsync();
        var statuses = new List<string>();
        shell.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(LauncherShellViewModel.StatusMessage))
            {
                lock (statuses)
                {
                    statuses.Add(shell.StatusMessage);
                }
            }
        };

        const long ticksPerRun = 50;
        var request = BuildRequest(continuous: false, name: "E2E borné réel", ticksPerRun: ticksPerRun, ticksPerSecond: 1000, maxTicksPerSecond: 1000);
        bool accepted = await shell.AcceptLaunchRequestAsync(request);

        Assert.True(accepted, shell.StatusMessage);
        Assert.Contains("terminé", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("archive .livexp", shell.StatusMessage, StringComparison.Ordinal);
        Assert.False(shell.HasActiveRun);
        lock (statuses)
        {
            Assert.Contains(statuses, text => text.Contains("Démarrage du run borné", StringComparison.Ordinal));
            Assert.Contains(statuses, text => text.Contains("terminé", StringComparison.Ordinal));
        }

        Assert.Equal(0, shell.CountRunning);
        RunLibraryEntry entry = Assert.Single(shell.Runs, row => row.Entry.ExecutionLabel.Contains("borné", StringComparison.OrdinalIgnoreCase)).Entry;
        string packagePath = entry.PackagePath!;
        Assert.True(File.Exists(packagePath), packagePath);
        using var reader = new LivexPackageReader(packagePath);
        Assert.Equal(PackageStates.Sealed, reader.Manifest.State);
        string syneLog = ReadLog(reader, "logs");
        string hostLog = ReadLog(reader, "prism-host");
        Assert.True(reader.Manifest.Counts.RunsDone == 1, $"runsDone={reader.Manifest.Counts.RunsDone} ; runs={JsonSerializer.Serialize(reader.RunIndex.Runs)} ; journal={reader.Journal().Count} ; syne={syneLog} ; host={hostLog}");
        RunIndexEntry? run = reader.RunIndex.Runs.SingleOrDefault(item => item.RunId == "RUN-0001");
        Assert.NotNull(run);
        Assert.Equal(RunStatuses.Termine, run!.Status);
        string[] dataEntries = System.IO.Compression.ZipFile.OpenRead(packagePath).Entries
            .Select(entry => entry.FullName)
            .Where(name => name.StartsWith("runs/RUN-0001/data/", StringComparison.Ordinal))
            .ToArray();
        byte[]? streamBytes = reader.ReadEntry("runs/RUN-0001/data/stream.jsonl");
        Assert.True(streamBytes is { Length: > 0 }, $"flux absent ; données : {string.Join(", ", dataEntries)}");
        string[] frames = System.Text.Encoding.UTF8.GetString(streamBytes!).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        long maxTick = 0;
        foreach (string frame in frames)
        {
            using var frameDoc = JsonDocument.Parse(frame);
            if (frameDoc.RootElement.TryGetProperty("tick", out var tickElement) && tickElement.TryGetInt64(out long frameTick))
            {
                maxTick = Math.Max(maxTick, frameTick);
            }
        }

        Assert.True(maxTick >= ticksPerRun - 1, $"tick maximal du flux : {maxTick} (attendu {ticksPerRun})");
        Assert.Contains(reader.Manifest.Components, component => component.Id == "syne" && component.Version == "0.19.0");
        Assert.Contains(reader.Manifest.Components, component => component.Id == "prism-host" && component.Version == "2.0.0-preview.1");
        Assert.Empty(composition.Orchestration.Registry.All());
    }

    [RequiresStagingComponentsFact]
    public async Task Run_continu_visible_lance_depuis_le_plan_controle_arret_et_archive_lisible()
    {
        InstallComponents();
        using var composition = new LauncherComposition(_packagesRoot, _componentsRoot, _dataRoot);
        var shell = new LauncherShellViewModel(composition.Facade);
        await shell.InitializeAsync();

        var request = BuildRequest(continuous: true, name: "E2E continu réel", ticksPerRun: 0, ticksPerSecond: 0, maxTicksPerSecond: 10);
        bool accepted = await shell.AcceptLaunchRequestAsync(request);

        Assert.True(accepted, shell.StatusMessage);
        Assert.True(shell.IsContinuousActive);
        Assert.Contains("E2E continu réel", shell.ActiveRunText, StringComparison.Ordinal);
        Assert.True(shell.CanPlayActive);
        Assert.Contains("prêt", shell.ActiveRunText, StringComparison.Ordinal);

        var live = composition.Orchestration.Registry.All().Where(item => item.ComponentId is "syne" or "prism-host" or "prism-viewer").ToList();
        Assert.Equal(3, live.Count);
        int?[] pids = live.Select(item => item.ProcessId).ToArray();
        Assert.All(pids, pid => Assert.True(pid.HasValue && pid.Value > 0));
        Assert.All(pids, pid => AssertAlive(pid!.Value));

        // Play par le chemin réel du Launcher (relais viewer → hôte PRISM).
        await shell.PlayActiveRunAsync();
        Assert.True(shell.ActiveRunText.Contains("en cours", StringComparison.Ordinal),
            $"après Play : {shell.StatusMessage} | {shell.ControlCausesText}");
        Assert.True(shell.CanPauseActive);

        // L'hôte avance réellement : son tick courant dépasse 0 après Play.
        string hostControl = live.Single(item => item.ComponentId == "prism-host").Endpoints["control"].Url;
        long tick = await WaitForTickAsync(hostControl, TimeSpan.FromSeconds(30));
        Assert.True(tick > 0, $"tick hôte resté à {tick}");

        // Pause puis reprise : le relais viewer → hôte PRISM répond.
        await shell.PauseActiveRunAsync();
        Assert.True(shell.ActiveRunText.Contains("en pause", StringComparison.Ordinal),
            $"après Pause : {shell.StatusMessage} | {shell.ControlCausesText}");
        Assert.True(shell.CanPlayActive);
        await shell.PlayActiveRunAsync();
        Assert.True(shell.ActiveRunText.Contains("en cours", StringComparison.Ordinal),
            $"après reprise : {shell.StatusMessage} | {shell.ControlCausesText}");

        // Arrêt propre par le bouton du run : l'archive .livexp est scellée et lisible.
        await shell.StopActiveRunAsync();
        Assert.False(shell.IsContinuousActive);
        Assert.False(shell.HasActiveRun);
        Assert.Contains("arrêté proprement", shell.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("archive .livexp", shell.StatusMessage, StringComparison.Ordinal);

        await WaitForProcessesGoneAsync(pids.Select(pid => pid!.Value), TimeSpan.FromSeconds(15));
        Assert.Empty(composition.Orchestration.Registry.All());

        RunLibraryEntry entry = Assert.Single(shell.Runs, row => row.Entry.Name.Contains("E2E continu réel", StringComparison.Ordinal)).Entry;
        string packagePath = entry.PackagePath!;
        Assert.True(File.Exists(packagePath), packagePath);
        using var reader = new LivexPackageReader(packagePath);
        Assert.Equal(PackageStates.Sealed, reader.Manifest.State);
        RunIndexEntry? run = reader.RunIndex.Runs.SingleOrDefault(item => item.RunId == "RUN-0001");
        Assert.NotNull(run);
        Assert.Equal(RunStatuses.Annule, run!.Status);
        Assert.NotNull(reader.ReadEntry("runs/RUN-0001/config.resolved.json"));
        Assert.Contains(reader.Manifest.Components, component => component.Id == "syne" && component.Version == "0.19.0");
        Assert.Contains(reader.Manifest.Components, component => component.Id == "prism-viewer" && component.Version == "2.0.0-preview.1");
        string? planJson = System.Text.Encoding.UTF8.GetString(reader.ReadEntry("runs/RUN-0001/config.resolved.json")!);
        Assert.Contains("E2E continu réel", planJson, StringComparison.Ordinal);
    }

    private RunPlanLaunchRequest BuildRequest(bool continuous, string name, long ticksPerRun, int ticksPerSecond, double maxTicksPerSecond)
    {
        var plan = new RunPlan
        {
            Identity = new RunPlanIdentity { Name = name },
            Population = new RunPlanPopulation { AgentCount = 20, Seed = 42 },
            World = new RunPlanWorld { Coupled = true, PackId = "livex_minimal", PackVersion = "0.1.0", Seed = 42, SeedStrategy = "fixed" },
            Execution = new RunPlanExecution
            {
                Kind = continuous ? RunPlanExecutionKinds.Continuous : RunPlanExecutionKinds.Bounded,
                RunCount = 1,
                TicksPerRun = ticksPerRun,
                TicksPerSecond = ticksPerSecond,
                MaxTicksPerSecond = maxTicksPerSecond,
                FailurePolicy = "continue",
                SeedStrategy = "derived",
                AutoSave = new RunPlanAutoSave { Enabled = continuous, EveryTicks = 50, Retain = 3 },
            },
        };
        return new RunPlanLaunchRequest(
            PlanJson: ContractJson.Serialize(plan),
            OverlayJson: ContractJson.Serialize(plan.EngineConfigOverlay()),
            CurrentSyneArguments: continuous ? [] : ["--headless"],
            BoundedSyneArguments: ["--headless"],
            ContinuousSyneArguments: [],
            HostArguments: [],
            Draft: RunPlanDraft.FromPlan(plan),
            DraftPath: null);
    }

    private void InstallComponents()
    {
        Directory.CreateDirectory(_componentsRoot);
        // Les composants publiés dans staging peuvent précéder les options du lot 7
        // (--list-packs, --validate-config) : on préfère les builds Release du dépôt
        // quand ils existent, sinon staging. Manifestes et contenu viennent de staging.
        string syneBuild = ResolveBuild("LIVEX_SYNE_DIR", Path.Combine("syne", "Simulation.Console", "bin", "Release", "net10.0"), "Simulation.Console.exe")
            ?? Path.Combine(_staging, "syne");
        InstallSyne(syneBuild);

        string hostBuild = ResolveBuild("LIVEX_PRISM_HOST_DIR", Path.Combine("prism", "Prism.Host", "bin", "Release", "net10.0"), "prism-host.exe")
            ?? throw new InvalidOperationException(
                "prism-host avec --list-packs introuvable : définir LIVEX_PRISM_HOST_DIR (prism/Prism.Host/bin/Release/net10.0).");
        string hostRoot = Path.Combine(_componentsRoot, "prism-host");
        Directory.CreateDirectory(hostRoot);
        string stagingHost = Path.Combine(_staging, "prism-host");
        File.Copy(Path.Combine(stagingHost, "component.json"), Path.Combine(hostRoot, "component.json"), overwrite: true);
        LinkDirectory(Path.Combine(hostRoot, "bin"), hostBuild);
        LinkDirectory(Path.Combine(hostRoot, "content"), Path.Combine(stagingHost, "content"));

        string viewerBuild = ResolveBuild("LIVEX_PRISM_VIEWER_DIR", Path.Combine("prism", "Prism.Viewer", "bin", "Release", "net10.0"), "Prism.Viewer.exe")
            ?? Path.Combine(_staging, "prism-viewer");
        InstallWithBin(Path.Combine(_staging, "prism-viewer", "component.json"), Path.Combine(_componentsRoot, "prism-viewer"), viewerBuild);
    }

    private void InstallSyne(string sourceRoot)
    {
        string destination = Path.Combine(_componentsRoot, "syne");
        Directory.CreateDirectory(destination);
        File.Copy(Path.Combine(_staging, "syne", "component.json"), Path.Combine(destination, "component.json"), overwrite: true);
        foreach (string file in Directory.EnumerateFiles(sourceRoot))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        }

        foreach (string directory in Directory.EnumerateDirectories(sourceRoot))
        {
            LinkDirectory(Path.Combine(destination, Path.GetFileName(directory)), directory);
        }
    }

    private static void InstallWithBin(string manifestPath, string componentRoot, string buildRoot)
    {
        Directory.CreateDirectory(componentRoot);
        File.Copy(manifestPath, Path.Combine(componentRoot, "component.json"), overwrite: true);
        LinkDirectory(Path.Combine(componentRoot, "bin"), buildRoot);
    }

    private string? FindRepoPath(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, relativePath);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private string? ResolveBuild(string envName, string repoRelative, string executable)
    {
        string executableName = OperatingSystem.IsWindows() && !executable.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? executable + ".exe"
            : executable;
        string? configured = Environment.GetEnvironmentVariable(envName);
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(Path.Combine(configured, executableName)))
        {
            return Path.GetFullPath(configured);
        }

        string? found = FindRepoPath(repoRelative);
        return found is not null && File.Exists(Path.Combine(found, executableName)) ? found : null;
    }

    private static async Task<long> WaitForTickAsync(string controlUrl, TimeSpan timeout)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow + timeout;
        long last = 0;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                string json = await client.GetStringAsync(new Uri(new Uri(controlUrl), "/control/status"));
                using var document = JsonDocument.Parse(json);
                foreach (string property in new[] { "lastCompletedTick", "tick", "currentTick", "ticks" })
                {
                    if (document.RootElement.TryGetProperty(property, out var value) && value.TryGetInt64(out long parsed))
                    {
                        last = parsed;
                        break;
                    }
                }

                if (last > 0)
                {
                    return last;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
            {
            }

            await Task.Delay(200);
        }

        return last;
    }

    private static string ReadLog(LivexPackageReader reader, string component)
    {
        foreach (string name in component == "logs"
            ? new[] { "runs/RUN-0001/logs/stderr.log", "runs/RUN-0001/logs/stdout.log" }
            : new[] { $"runs/RUN-0001/logs/{component}.stderr.log", $"runs/RUN-0001/logs/{component}.stdout.log" })
        {
            byte[]? bytes = reader.ReadEntry(name);
            if (bytes is { Length: > 0 })
            {
                return System.Text.Encoding.UTF8.GetString(bytes);
            }
        }

        return "(vide)";
    }

    private static void AssertAlive(int pid)
    {
        using var process = Process.GetProcessById(pid);
        Assert.False(process.HasExited, $"processus {pid} arrêté");
    }

    private static async Task WaitForProcessesGoneAsync(IEnumerable<int> pids, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            bool any = false;
            foreach (int pid in pids)
            {
                try
                {
                    using var process = Process.GetProcessById(pid);
                    if (!process.HasExited)
                    {
                        any = true;
                    }
                }
                catch (ArgumentException)
                {
                }
            }

            if (!any)
            {
                return;
            }

            await Task.Delay(200);
        }
    }

    private static void LinkDirectory(string linkPath, string targetPath)
    {
        linkPath = Path.GetFullPath(linkPath);
        targetPath = Path.GetFullPath(targetPath);
        if (!Directory.Exists(targetPath))
        {
            throw new InvalidOperationException($"composant réel absent : {targetPath}");
        }

        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(linkPath, targetPath);
            return;
        }

        var start = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            ArgumentList = { "/c", "mklink", "/J", linkPath, targetPath },
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var process = Process.Start(start) ?? throw new InvalidOperationException("mklink /J n'a pas pu être lancé.");
        process.WaitForExit();
        Assert.True(Directory.Exists(linkPath), $"junction refusée : {linkPath} → {targetPath}");
    }

    public void Dispose()
    {
        var links = new List<string>
        {
            Path.Combine(_componentsRoot, "prism-viewer", "bin"),
            Path.Combine(_componentsRoot, "prism-host", "bin"),
            Path.Combine(_componentsRoot, "prism-host", "content"),
        };
        string syneRoot = Path.Combine(_componentsRoot, "syne");
        if (Directory.Exists(syneRoot))
        {
            links.AddRange(Directory.EnumerateDirectories(syneRoot));
        }

        foreach (string path in links)
        {
            try
            {
                if (Directory.Exists(path) && new DirectoryInfo(path).LinkTarget is not null)
                {
                    Directory.Delete(path);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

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
