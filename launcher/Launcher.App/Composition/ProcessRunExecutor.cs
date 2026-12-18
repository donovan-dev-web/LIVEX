// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Exécuteur de runs : alloue les ports, prépare le dossier du run, lance le moteur avec la graine et
//        l'horizon, attend la fin, collecte les sorties.

using System.Diagnostics;
using System.Text.Json;
using Launcher.Application;
using Launcher.Domain;
using Launcher.Domain.Model;
using Launcher.Protocol;
using Launcher.Protocol.Model;

namespace Launcher.App.Composition;

/// <summary>
/// Exécuteur de runs : alloue les ports, prépare le dossier du run,
/// lance le moteur avec la graine et l'horizon, attend la fin, collecte les sorties.
/// Un run n'écrit que dans son dossier.
/// </summary>
public sealed class ProcessRunExecutor : IRunExecutor
{
    /// <summary>
    /// Cadence d'interrogation de l'avancement. Assez serrée pour que la barre avance
    /// à l'œil (5 échantillons/s), assez lâche pour ne pas solliciter inutilement le
    /// moteur pendant un run. Un moteur qui ne publie aucun état reste sans avancement :
    /// la sonde est best-effort et ne fait jamais échouer l'exécution.
    /// </summary>
    private static readonly TimeSpan TickProgressInterval = TimeSpan.FromMilliseconds(200);

    private readonly IProcessManager _processes;
    private readonly OrchestrationService _orchestration;
    private readonly PortAllocator _ports;
    private readonly ISessionJournal _journal;
    private readonly IHealthProbe _probe;
    private readonly EchosAnalysisService? _echos;

    /// <inheritdoc />
    public event EventHandler<RunTickProgress>? TickProgress;

    /// <summary>Initialise l'exécuteur. <paramref name="echos"/> est facultatif :
    /// sans lui, aucun flux live n'est proposé (les campagnes sans API ECHOS).</summary>
    public ProcessRunExecutor(
        IProcessManager processes,
        OrchestrationService orchestration,
        PortAllocator ports,
        ISessionJournal journal,
        IHealthProbe probe,
        EchosAnalysisService? echos = null)
    {
        _processes = processes;
        _orchestration = orchestration;
        _ports = ports;
        _journal = journal;
        _probe = probe;
        _echos = echos;
    }

    /// <inheritdoc />
    public async Task<RunResult> ExecuteAsync(RunSpec spec, CancellationToken cancellationToken)
    {
        var installation = _orchestration.Registry.GetActiveInstallation("syne")
            ?? throw new InvalidOperationException("moteur « syne » non détecté : campagne non exécutable (porte P2)");
        var manifest = installation.Manifest
            ?? throw new InvalidOperationException("manifeste SYNE absent : campagne non exécutable");
        var executablePath = ResolveExecutablePath(installation);

        // Un run n'écrit que dans son dossier : data/, logs/.
        var runDirectory = spec.WorkDirectory;
        var dataDirectory = Path.Combine(runDirectory, "data");
        var logsDirectory = Path.Combine(runDirectory, "logs");
        Directory.CreateDirectory(dataDirectory);
        Directory.CreateDirectory(logsDirectory);
        var configurationPath = Path.Combine(runDirectory, "launcher-config.json");
        await File.WriteAllTextAsync(configurationPath, System.Text.Json.JsonSerializer.Serialize(
            // Surcouche partielle : le moteur la fusionne sur ses défauts intégrés,
            // seul ticksPerSecond est remplacé. La même valeur est archivée dans
            // config.resolved.json — les deux viennent de RunEngineProfile, pour que
            // le paquet ne puisse pas attester une configuration différente de celle
            // qui a été appliquée.
            RunEngineProfile.ConfigOverlay(spec)), cancellationToken).ConfigureAwait(false);

        var declaredControlPort = manifest.Endpoints is { } endpoints && endpoints.TryGetValue("control", out var controlEndpoint)
            ? controlEndpoint.Port
            : null;
        var control = _ports.Resolve("syne", $"run-{spec.RunId}", "control", declaredControlPort);
        // Port d'observation (SYNE diffuse les snapshots en direct quand il est
        // fourni) : c'est la voie de l'analyse temps réel — sans lui, ECHOS ne
        // voit le run qu'à la fin de la campagne, via l'ingestion d'archive.
        var observe = _ports.Resolve("syne", $"run-{spec.RunId}", "observe", null);
        var correlationId = OrchestrationService.NewCorrelationId();

        var instanceId = $"syne-{spec.RunId}";
        var completion = new TaskCompletionSource<ProcessExitedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnExited(object? sender, ProcessExitedEventArgs args)
        {
            if (args.InstanceId == instanceId)
            {
                completion.TrySetResult(args);
            }
        }

        // Abonnement avant StartAsync : un run court peut se terminer avant le retour
        // de StartAsync, auquel cas un abonnement tardif perdrait l'unique notification.
        _processes.Exited += OnExited;
        var startedAt = DateTimeOffset.UtcNow;
        int? processId = null;
        PrismRunHost? prismHost = null;
        bool prismIngestStarted = false;
        var analyticalRunId = RunIdentity.For(spec.ExperimentId, spec.RunId);
        using var progressCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task? progressTask = null;
        try
        {
            if (spec.World is { } world)
            {
                prismHost = await StartPrismHostAsync(
                    spec,
                    world,
                    runDirectory,
                    logsDirectory,
                    correlationId,
                    cancellationToken).ConfigureAwait(false);
                await WaitForPrismHostAsync(prismHost, cancellationToken).ConfigureAwait(false);
                prismIngestStarted = await RequestPrismIngestAsync(
                    analyticalRunId,
                    world,
                    spec.PrismWorldSeed ?? world.Seed,
                    prismHost,
                    cancellationToken).ConfigureAwait(false);
            }

            // Analyse temps réel : ECHOS est prévenu AVANT le lancement — son
            // consommateur se reconnecte en boucle et capte la description du
            // monde dès l'ouverture du port d'observation. Best effort : ni bloquant
            // ni fatal (le repli reste l'ingestion d'archive en fin de campagne).
            await RequestLiveIngestAsync(spec, observe.Port, cancellationToken).ConfigureAwait(false);

            var arguments = new List<string>
            {
                "--headless",
                "--instance-id", instanceId,
                "--control-port", control.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--observe-port", observe.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--work-dir", runDirectory,
                "--log-dir", logsDirectory,
                "--simulation", spec.Simulation,
                "--seed", spec.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--max-ticks", spec.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--config", configurationPath,
                "--autostart",
                // Identité analytique du run : SYNE l'écrit dans le flux exporté,
                // ECHOS l'enregistre sous cette clé.
                "--run-id", analyticalRunId,
                "--export-stream",
                "--export-dir", dataDirectory,
                CorrelationHeaders.CorrelationIdArgument, correlationId,
            };
            if (spec.World is { } campaignWorld && prismHost is not null)
            {
                AddCoupledWorldArguments(arguments, spec, campaignWorld, prismHost);
            }

            processId = await _processes.StartAsync(new ProcessLaunchSpec
            {
                InstanceId = instanceId,
                ExecutablePath = executablePath,
                WorkingDirectory = runDirectory,
                Arguments = arguments,
                Environment = new Dictionary<string, string>
                {
                    [CorrelationHeaders.SessionTokenEnvVar] = spec.SessionToken,
                    [CorrelationHeaders.CorrelationIdEnvVar] = correlationId,
                    [CorrelationHeaders.InstallRootEnvVar] = installation.Location,
                },
                StdOutLogPath = Path.Combine(logsDirectory, "stdout.log"),
                StdErrLogPath = Path.Combine(logsDirectory, "stderr.log"),
            }, cancellationToken).ConfigureAwait(false);

            var syneInstance = new ComponentInstance
            {
                InstanceId = instanceId,
                ComponentId = "syne",
                Installation = installation,
                ProcessId = processId,
                StartedAt = startedAt,
            };
            syneInstance.Endpoints.Add("control", control);
            syneInstance.Endpoints.Add("observe", observe);
            _orchestration.Registry.Add(syneInstance);

            // Sonde d'avancement : elle court en parallèle de l'attente de sortie, sans
            // jamais la retarder ni faire échouer le run.
            progressTask = PollTickProgressAsync(new Uri(control.Url), progressCts.Token);

            var exited = await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            var endedAt = DateTimeOffset.UtcNow;
            if (exited.ExitCode != ExitCodes.Normal)
            {
                throw new InvalidOperationException($"le moteur s'est terminé avec le code {exited.ExitCode} ({exited.Outcome})");
            }

            if (prismHost is not null)
            {
                await StopPrismHostAsync(prismHost, spec.SessionToken).ConfigureAwait(false);
            }

            if (prismIngestStarted && _echos is not null)
            {
                var ingestion = await _echos.WaitForPrismIngestAsync(
                    analyticalRunId,
                    CancellationToken.None).ConfigureAwait(false);
                if (ingestion.Completed)
                {
                    _journal.Info("PrismIngest",
                        $"flux PRISM du run « {analyticalRunId} » intégralement ingéré et analysé par ECHOS");
                }
                else
                {
                    _journal.Warn("PrismIngest",
                        $"ingestion PRISM incomplète pour « {analyticalRunId} » : {ingestion.Error}; le run reste conservé");
                }
            }

            // Collecte : le Launcher reçoit, vérifie la présence, ne lit pas le contenu
            // scientifique — chaque fichier est référencé par son chemin (RunDataFile).
            var dataFiles = CollectFiles(dataDirectory, runDirectory);
            var logFiles = CollectLogFiles(logsDirectory);
            var componentVersions = new List<JsonComponentRef>
            {
                new() { Id = manifest.Id, Version = manifest.Version },
            };
            if (prismHost is not null)
            {
                componentVersions.Add(new JsonComponentRef
                {
                    Id = prismHost.Installation.Manifest!.Id,
                    Version = prismHost.Installation.Manifest.Version,
                });
            }

            return new RunResult(
                spec.RunId,
                spec.Seed,
                RunStatuses.Termine,
                spec.Attempt,
                null,
                dataFiles,
                logFiles,
                spec.Ticks,
                endedAt - startedAt,
                exited.ExitCode,
                startedAt,
                endedAt,
                componentVersions);
        }
        finally
        {
            // Libération toujours : un run échoué ne doit jamais fuiter ni son port, ni son entrée de registre.
            progressCts.Cancel();
            if (progressTask is not null)
            {
                await progressTask.ConfigureAwait(false);
            }

            try
            {
                if (processId is { } synePid && _processes.IsAlive(synePid))
                {
                    await _processes.StopAsync(
                        instanceId,
                        synePid,
                        new Uri(control.Url),
                        spec.SessionToken,
                        installation.ShutdownGrace,
                        CancellationToken.None).ConfigureAwait(false);
                }
            }
            finally
            {
                try
                {
                    if (prismHost is not null)
                    {
                        await StopPrismHostAsync(prismHost, spec.SessionToken).ConfigureAwait(false);
                    }
                }
                finally
                {
                    _processes.Exited -= OnExited;
                    _orchestration.Registry.Remove(instanceId);
                    _ports.Release($"run-{spec.RunId}");
                }
            }
        }
    }

    private async Task<PrismRunHost> StartPrismHostAsync(
        RunSpec spec,
        ExperimentWorld world,
        string runDirectory,
        string logsDirectory,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var installation = _orchestration.Registry.GetActiveInstallation("prism-host")
            ?? throw new InvalidOperationException(
                "La campagne engage un monde PRISM, mais l'hôte « prism-host » n'est pas installé.");
        if (installation.Manifest is not { } manifest)
        {
            throw new InvalidOperationException("manifeste de l'hôte PRISM absent : campagne couplée non exécutable");
        }

        string contentDirectory = ResolvePrismContentDirectory(installation, world);
        string instanceId = $"prism-host-{spec.RunId}";
        string portOwner = $"prism-run-{spec.RunId}";
        int? declaredControlPort = manifest.Endpoints is { } endpoints &&
                                   endpoints.TryGetValue("control", out var controlEndpoint)
            ? controlEndpoint.Port
            : null;
        ResolvedEndpoint control = _ports.Resolve("prism-host", portOwner, "control", declaredControlPort);
        string worldDirectory = Path.Combine(runDirectory, "data", "prism");
        string checkpointDirectory = Path.Combine(worldDirectory, "checkpoints");
        var arguments = new List<string>
        {
            "--headless",
            "--instance-id", instanceId,
            "--control-port", control.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "--work-dir", worldDirectory,
            "--checkpoint-dir", checkpointDirectory,
            "--log-dir", logsDirectory,
            "--correlation-id", correlationId,
        };
        int? processId = null;
        bool registered = false;
        try
        {
            processId = await _processes.StartAsync(new ProcessLaunchSpec
            {
                InstanceId = instanceId,
                ExecutablePath = ResolveExecutablePath(installation),
                WorkingDirectory = runDirectory,
                Arguments = arguments,
                Environment = new Dictionary<string, string>
                {
                    [CorrelationHeaders.SessionTokenEnvVar] = spec.SessionToken,
                    [CorrelationHeaders.CorrelationIdEnvVar] = correlationId,
                    [CorrelationHeaders.InstallRootEnvVar] = installation.Location,
                },
                StdOutLogPath = Path.Combine(logsDirectory, "prism-host.stdout.log"),
                StdErrLogPath = Path.Combine(logsDirectory, "prism-host.stderr.log"),
            }, cancellationToken).ConfigureAwait(false);

            var instance = new ComponentInstance
            {
                InstanceId = instanceId,
                ComponentId = "prism-host",
                Installation = installation,
                ProcessId = processId,
                StartedAt = DateTimeOffset.UtcNow,
            };
            instance.Endpoints.Add("control", control);
            _orchestration.Registry.Add(instance);
            registered = true;
            return new PrismRunHost(
                installation,
                processId.Value,
                instanceId,
                portOwner,
                control,
                contentDirectory);
        }
        finally
        {
            if (!registered)
            {
                try
                {
                    if (processId is { } pid && _processes.IsAlive(pid))
                    {
                        await _processes.StopAsync(
                            instanceId,
                            pid,
                            new Uri(control.Url),
                            spec.SessionToken,
                            installation.ShutdownGrace,
                            CancellationToken.None).ConfigureAwait(false);
                    }
                }
                finally
                {
                    _orchestration.Registry.Remove(instanceId);
                    _ports.Release(portOwner);
                }
            }
        }
    }

    private async Task WaitForPrismHostAsync(PrismRunHost host, CancellationToken cancellationToken)
    {
        using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false })
        {
            Timeout = TimeSpan.FromSeconds(2),
        };
        var timeout = TimeSpan.FromMilliseconds(
            host.Installation.Manifest?.Timeouts?.StartupMs ?? 30_000);
        var stopwatch = Stopwatch.StartNew();
        var liveEndpoint = new Uri(new Uri(host.Control.Url), "/health/live");
        while (stopwatch.Elapsed < timeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_processes.IsAlive(host.ProcessId))
            {
                throw new InvalidOperationException("l'hôte PRISM s'est arrêté avant d'être prêt");
            }

            try
            {
                using var response = await client.GetAsync(liveEndpoint, cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }

                if (response.StatusCode is not System.Net.HttpStatusCode.ServiceUnavailable)
                {
                    throw new InvalidOperationException(
                        $"l'hôte PRISM répond HTTP {(int)response.StatusCode} sur /health/live");
                }
            }
            catch (HttpRequestException)
            {
                // Le socket n'est pas encore ouvert; le délai et la sortie du processus bornent l'attente.
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Un démarrage lent peut dépasser le délai HTTP sans dépasser celui du manifeste.
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken).ConfigureAwait(false);
        }

        throw new TimeoutException($"l'hôte PRISM n'a pas ouvert son endpoint de contrôle après {timeout.TotalSeconds:F0} s");
    }

    private async Task StopPrismHostAsync(PrismRunHost host, string sessionToken)
    {
        try
        {
            if (_processes.IsAlive(host.ProcessId))
            {
                await _processes.StopAsync(
                    host.InstanceId,
                    host.ProcessId,
                    new Uri(host.Control.Url),
                    sessionToken,
                    host.Installation.ShutdownGrace,
                    CancellationToken.None).ConfigureAwait(false);
            }
        }
        finally
        {
            _orchestration.Registry.Remove(host.InstanceId);
            _ports.Release(host.PortOwner);
        }
    }

    private static void AddCoupledWorldArguments(
        ICollection<string> arguments,
        RunSpec spec,
        ExperimentWorld world,
        PrismRunHost host)
    {
        arguments.Add("--prism-url");
        arguments.Add(host.Control.Url.TrimEnd('/'));
        arguments.Add("--prism-ticks");
        arguments.Add(spec.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
        arguments.Add("--prism-seed");
        arguments.Add((spec.PrismWorldSeed ?? world.Seed).ToString(System.Globalization.CultureInfo.InvariantCulture));
        arguments.Add("--prism-content-hash");
        arguments.Add(world.ContentHash);
        arguments.Add("--prism-content-dir");
        arguments.Add(host.ContentDirectory);
        arguments.Add("--prism-agents");
        arguments.Add(spec.AgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        arguments.Add("--prism-ticks-per-second");
        arguments.Add(RunEngineProfile.TicksPerSecondFor(spec)
            .ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static string ResolveExecutablePath(ComponentInstallation installation)
    {
        var manifest = installation.Manifest
            ?? throw new InvalidOperationException($"manifeste absent pour « {installation.ComponentId} »");
        var executable = OperatingSystem.IsWindows()
            ? manifest.executable.Windows ?? manifest.executable.Path
            : manifest.executable.Linux ?? manifest.executable.Path;
        if (string.IsNullOrWhiteSpace(executable))
        {
            throw new InvalidOperationException(
                $"aucun exécutable déclaré pour « {installation.ComponentId} » sur cette plateforme");
        }

        var executablePath = Path.GetFullPath(Path.Combine(installation.Location, executable));
        if (!File.Exists(executablePath))
        {
            throw new InvalidOperationException($"binaire du composant absent : {executablePath}");
        }

        return executablePath;
    }

    private static string ResolvePrismContentDirectory(ComponentInstallation installation, ExperimentWorld world)
    {
        var contentRoot = Path.Combine(installation.Location, "content");
        if (!Directory.Exists(contentRoot))
        {
            throw new DirectoryNotFoundException(
                $"aucun répertoire de packs PRISM trouvé sous {contentRoot}");
        }

        var candidates = new List<(string Directory, string Id, string Version)>();
        if (File.Exists(Path.Combine(contentRoot, "pack.json")))
        {
            candidates.Add(ReadPackMetadata(contentRoot));
        }

        foreach (var directory in Directory.EnumerateDirectories(contentRoot, "*", SearchOption.TopDirectoryOnly))
        {
            if (File.Exists(Path.Combine(directory, "pack.json")))
            {
                candidates.Add(ReadPackMetadata(directory));
            }
        }

        IEnumerable<(string Directory, string Id, string Version)> matching = candidates;
        if (!string.IsNullOrWhiteSpace(world.PackId))
        {
            matching = matching.Where(pack => StringComparer.Ordinal.Equals(pack.Id, world.PackId));
        }

        if (!string.IsNullOrWhiteSpace(world.PackVersion))
        {
            matching = matching.Where(pack => StringComparer.Ordinal.Equals(pack.Version, world.PackVersion));
        }

        var matches = matching.ToArray();
        if (matches.Length == 0)
        {
            string requested = string.IsNullOrWhiteSpace(world.PackId)
                ? "aucun pack compatible"
                : $"pack '{world.PackId}' version '{world.PackVersion ?? "*"}'";
            throw new InvalidOperationException(
                $"{requested} n'est pas installé sous {contentRoot}");
        }

        if (matches.Length > 1)
        {
            throw new InvalidOperationException(
                $"plusieurs packs PRISM correspondent à la campagne sous {contentRoot}; préciser packId et packVersion");
        }

        return matches[0].Directory;
    }

    private static (string Directory, string Id, string Version) ReadPackMetadata(string directory)
    {
        var path = Path.Combine(directory, "pack.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        string id = root.TryGetProperty("id", out var idElement) ? idElement.GetString() ?? string.Empty : string.Empty;
        string version = root.TryGetProperty("version", out var versionElement)
            ? versionElement.GetString() ?? string.Empty
            : string.Empty;
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidDataException($"pack.json doit déclarer id et version : {path}");
        }

        return (directory, id, version);
    }

    private sealed record PrismRunHost(
        ComponentInstallation Installation,
        int ProcessId,
        string InstanceId,
        string PortOwner,
        ResolvedEndpoint Control,
        string ContentDirectory);

    /// <summary>
    /// Cadence au-delà de laquelle aucun flux live n'est proposé : au rythme batch
    /// (1000 ticks/s) le consommateur livrerait un run partiel, là où l'ingestion
    /// d'archive de fin de campagne enregistre le flux complet. Sous cette borne,
    /// l'analyse temps réel prime.
    /// </summary>
    private const int LiveIngestMaxTicksPerSecond = 100;

    /// <summary>
    /// Publie l'adresse du flux live à ECHOS. Best effort : une API absente ne fait
    /// ni échouer ni retarder le run — l'ingestion d'archive de fin de campagne
    /// reste la voie de repli.
    /// </summary>
    private async Task RequestLiveIngestAsync(RunSpec spec, int observePort, CancellationToken cancellationToken)
    {
        if (_echos is null)
        {
            return;
        }

        var cadence = RunEngineProfile.TicksPerSecondFor(spec);
        if (cadence > LiveIngestMaxTicksPerSecond)
        {
            _journal.Info("LiveIngest",
                $"run à {cadence} ticks/s : flux live non demandé, ingestion d'archive en fin de campagne");
            return;
        }

        var started = await _echos.TryStartLiveIngestAsync(observePort, cancellationToken).ConfigureAwait(false);
        if (started)
        {
            _journal.Info("LiveIngest",
                $"flux live du run proposé à ECHOS (ws://127.0.0.1:{observePort}/) — analyse temps réel");
        }
        else
        {
            _journal.Warn("LiveIngest",
                "ECHOS n'a pas pris le flux live : analyse temps réel indisponible, ingestion en fin de campagne conservée");
        }
    }

    private async Task<bool> RequestPrismIngestAsync(
        string runId,
        ExperimentWorld world,
        long runSeed,
        PrismRunHost host,
        CancellationToken cancellationToken)
    {
        if (_echos is null)
        {
            return false;
        }

        var result = await _echos.TryStartPrismIngestAsync(
            runId,
            runSeed,
            world.ContentHash,
            host.Control.Port,
            cancellationToken).ConfigureAwait(false);
        if (result.Started)
        {
            _journal.Info("PrismIngest",
                $"flux PRISM proposé à ECHOS (ws://127.0.0.1:{host.Control.Port}/data/read)");
            return true;
        }

        _journal.Warn("PrismIngest",
            $"ECHOS n'a pas pris le flux PRISM : {result.Error}; les artefacts PRISM du run restent conservés");
        return false;
    }

    /// <summary>
    /// Interroge l'avancement du run tant qu'il tourne et le publie. Ne lève jamais :
    /// la sonde est un confort d'affichage, la sortie du processus reste l'unique fait
    /// qui décide du résultat.
    /// </summary>
    private async Task PollTickProgressAsync(Uri controlEndpoint, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (await _probe.FetchRunProgressAsync(controlEndpoint, cancellationToken).ConfigureAwait(false)
                    is { } progress)
                {
                    TickProgress?.Invoke(this, progress);
                }

                await Task.Delay(TickProgressInterval, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Arrêt attendu : fin du run, ou annulation.
        }
#pragma warning disable CA1031 // La sonde ne doit jamais faire échouer un run.
        catch (Exception)
        {
            // Un moteur qui ne publie aucun état laisse simplement la barre vide.
        }
#pragma warning restore CA1031
    }

    private static IReadOnlyDictionary<string, RunDataFile> CollectFiles(string dataDirectory, string runDirectory)
    {
        var files = new Dictionary<string, RunDataFile>(StringComparer.Ordinal);
        if (!Directory.Exists(dataDirectory))
        {
            return files;
        }

        foreach (var file in Directory.EnumerateFiles(dataDirectory, "*", SearchOption.AllDirectories))
        {
            var entryName = Path.GetRelativePath(runDirectory, file).Replace('\\', '/');
            // Source fichier, jamais lue ici : un stream.jsonl de campagne dépasse
            // les 2 Gio d'un byte[] et plombait l'archivage (« The file is too long »).
            files[entryName] = RunDataFile.FromFile(file);
        }

        return files;
    }

    /// <summary>
    /// Les journaux du run sont archivés en lecture partagée : la pompe détachée qui les écrit
    /// peut encore tenir le fichier au moment de la collecte, et un journal doit archiver un run
    /// réussi sans devenir sa cause d'échec (RunLogArchive).
    /// </summary>
    private static IReadOnlyList<(string Name, byte[] Content)> CollectLogFiles(string logsDirectory)
        => RunLogArchive.Collect(logsDirectory);
}
