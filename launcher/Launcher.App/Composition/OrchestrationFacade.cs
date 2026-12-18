// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (LAUNCHER)
// Auteur : CHARTRAIN Donovan
// Rôle : Façade d'orchestration réalisée par l'application (la composition appartient à App).

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Launcher.Domain;
using Launcher.Domain.Model;
using Launcher.Application;
using Launcher.Application.RunLibrary;
using Launcher.Infrastructure;
using Launcher.Package;
using Launcher.Protocol;
using Launcher.Protocol.Model;
using Launcher.Presentation.ViewModel;

namespace Launcher.App.Composition;

/// <summary>
/// Façade d'orchestration réalisée par l'application (la composition
/// appartient à App). Adapte domaine + infrastructure au contrat de la présentation :
/// cycle de vie réel des composants de la pile, ressources
/// locales, journaux récents, liste des expériences.
/// </summary>
public sealed class OrchestrationFacade : IShellFacade, IDisposable
{
    private const string SessionTokenPrefix = "lxt-";
    private const int RecentLogCount = 30;
    private static readonly string[] KnownComponents =
        ["syne", "echos", "prism-host", "prism-viewer"];

    private readonly OrchestrationService _orchestration;
    private readonly IProcessManager _processes;
    private readonly PortAllocator _ports;
    private readonly ISessionJournal _journal;
    private readonly string _packagesRoot;
    private readonly string _workspaceRoot;
    private readonly string _journalDirectory;
    private readonly string _documentationRoot;
    private readonly CampaignRunner _campaigns;
    private readonly string _sessionToken = $"{SessionTokenPrefix}{Guid.NewGuid().ToString("N")[..16]}";
    private readonly object _gate = new();
    private readonly Dictionary<string, ManagedInstance> _managed = new(StringComparer.Ordinal);
    private readonly HashSet<string> _stopping = new(StringComparer.Ordinal);
    private readonly HashSet<string> _starting = new(StringComparer.Ordinal);
    private readonly object _recentLogsGate = new();
    private ViewerSessionContext? _viewerSession;
    private string? _recentLogsSignature;
    private IReadOnlyList<LogEntryViewModel> _recentLogs = Array.Empty<LogEntryViewModel>();

    /// <summary>Journalise l'opération de cycle de vie la plus récente, pour la vue et le journal.</summary>
    public event EventHandler<string>? LifecycleReported;

    /// <summary>
    /// Levé quand une instance de composant vient de démarrer : c'est le signal d'ouverture
    /// automatique de sa console de logs.
    /// </summary>
    public event EventHandler<ComponentStartedEventArgs>? ComponentStarted;

    /// <summary>Initialise la façade avec les dépendances concrètes de la composition.</summary>
    public OrchestrationFacade(
        OrchestrationService orchestration,
        IProcessManager processes,
        PortAllocator ports,
        ISessionJournal journal,
        string packagesRoot,
        string workspaceRoot,
        string journalDirectory,
        string documentationRoot,
        CampaignRunner campaigns)
    {
        _orchestration = orchestration;
        _processes = processes;
        _ports = ports;
        _journal = journal;
        _packagesRoot = packagesRoot;
        _workspaceRoot = workspaceRoot;
        _journalDirectory = journalDirectory;
        _documentationRoot = documentationRoot;
        _campaigns = campaigns;
    }

    /// <summary>Liste les documents Markdown embarqués, par chemin relatif stable.</summary>
    public IReadOnlyList<DocumentationItemViewModel> ListDocumentation()
    {
        if (!Directory.Exists(_documentationRoot))
        {
            return [];
        }

        return Directory.EnumerateFiles(_documentationRoot, "*.md", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(_documentationRoot, path).Replace('\\', '/'))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(path => new DocumentationItemViewModel(path, Path.GetFileNameWithoutExtension(path)))
            .ToList();
    }

    /// <summary>Lit un document de la liste embarquée, sans accepter de chemin absolu.</summary>
    public string ReadDocumentation(string relativePath)
    {
        var root = Path.GetFullPath(_documentationRoot);
        var path = Path.GetFullPath(Path.Combine(root, relativePath));
        var relative = Path.GetRelativePath(root, path);
        if (Path.IsPathRooted(relative) || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || relative == ".." || !string.Equals(Path.GetExtension(path), ".md", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("chemin de documentation invalide", nameof(relativePath));
        }

        return File.ReadAllText(path);
    }

    /// <inheritdoc />
    public IReadOnlyList<ComponentRowViewModel> SnapshotComponents()
    {
        var rows = new List<ComponentRowViewModel>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var componentId in KnownComponents)
        {
            rows.Add(BuildRow(componentId, _orchestration.Registry.FindByComponent(componentId)));
            seen.Add(componentId);
        }

        foreach (var instance in _orchestration.Registry.All())
        {
            if (!seen.Contains(instance.ComponentId))
            {
                rows.Add(BuildRow(instance.ComponentId, instance));
                seen.Add(instance.ComponentId);
            }
        }

        return rows;
    }

    /// <inheritdoc />
    public async Task<string?> ToggleComponentAsync(string componentId, bool start) =>
        start ? await StartComponentAsync(componentId).ConfigureAwait(false) : await StopComponentAsync(componentId).ConfigureAwait(false);

    /// <summary>Lance un run borné headless depuis un plan : préflight, conversion, exécution réelle, archive.</summary>
    public async Task<ShellBoundedRunResult> RunBoundedAsync(
        string planJson,
        string overlayJson,
        Action<string>? progress,
        CancellationToken cancellationToken)
    {
        (RunPlan? plan, PrismPackEntry? pack, string? error) = await PreparePlanLaunchAsync(planJson, overlayJson, continuous: false, cancellationToken).ConfigureAwait(false);
        if (error is not null || plan is null)
        {
            return new ShellBoundedRunResult(false, false, error, null, null);
        }

        try
        {
            string experimentId = RunPlanExecutionMapper.NewExperimentId();
            ExperimentDefinition definition = RunPlanExecutionMapper.ToExperimentDefinition(plan, experimentId, pack?.ContentHash);
            IReadOnlyList<string> definitionErrors = definition.Validate();
            if (definitionErrors.Count > 0)
            {
                return new ShellBoundedRunResult(false, false, "définition bornée refusée : " + string.Join(" ; ", definitionErrors), null, null);
            }

            string packagePath = _campaigns.CreateCampaign(definition);
            string runName = string.IsNullOrWhiteSpace(plan.Identity.Name) ? "Sans nom" : plan.Identity.Name;
            void OnProgress(object? sender, CampaignProgress update)
            {
                RunTickProgress? tick = update.CurrentRunProgress;
                if (tick is null || tick.Tick <= 0)
                {
                    return;
                }

                string text = tick.MaxTicks > 0
                    ? $"Run borné « {runName} » — run {update.CurrentRunId} · tick {tick.Tick}/{tick.MaxTicks}"
                    : $"Run borné « {runName} » — run {update.CurrentRunId} · tick {tick.Tick}";
                progress?.Invoke(text);
            }

            _campaigns.Progress += OnProgress;
            try
            {
                await _campaigns.ExecuteAsync(packagePath, definition, cancellationToken).ConfigureAwait(false);
                long? ticksReached = plan.Execution.RunCount * plan.Execution.TicksPerRun;
                return new ShellBoundedRunResult(true, false, null, packagePath, ticksReached);
            }
            catch (OperationCanceledException)
            {
                return new ShellBoundedRunResult(false, true, "arrêt demandé en cours de run", packagePath, null);
            }
            catch (CampaignStoppedException exception)
            {
                return new ShellBoundedRunResult(false, false, exception.Message, exception.PackagePath, null);
            }
            finally
            {
                _campaigns.Progress -= OnProgress;
            }
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or UnauthorizedAccessException or ArgumentException or InvalidDataException or CorruptedPackageException)
        {
            return new ShellBoundedRunResult(false, false, exception.Message, null, null);
        }
    }

    /// <summary>Démarre un run continu visible depuis un plan (hôte PRISM, SYNE, viewer), avec reprise sur même identité.</summary>
    public async Task<ShellContinuousStartResult> StartContinuousAsync(
        string planJson,
        string overlayJson,
        CancellationToken cancellationToken)
    {
        (RunPlan? plan, PrismPackEntry? pack, string? error) = await PreparePlanLaunchAsync(planJson, overlayJson, continuous: true, cancellationToken).ConfigureAwait(false);
        if (error is not null || plan is null)
        {
            return new ShellContinuousStartResult(false, error, null, null);
        }

        if (!plan.World.Coupled)
        {
            return new ShellContinuousStartResult(false, "run continu refusé : le déroulement visible exige le couplage PRISM (monde couplé)", null, null);
        }

        string overlay = string.IsNullOrWhiteSpace(overlayJson) ? ContractJson.Serialize(plan.EngineConfigOverlay()) : overlayJson;
        string? existingAnalyticalRunId = null;
        string? experimentId = null;
        DateTimeOffset? originalStartedAt = null;
        if (plan.Resume is { Active: true } resume)
        {
            existingAnalyticalRunId = !string.IsNullOrWhiteSpace(resume.OriginRunId) ? resume.OriginRunId : plan.Identity.RunId;
            if (string.IsNullOrWhiteSpace(existingAnalyticalRunId))
            {
                return new ShellContinuousStartResult(false, "reprise refusée : identité d'origine absente du plan", null, null);
            }

            string existingPackage = Path.Combine(_workspaceRoot, "runs", existingAnalyticalRunId!, $"{existingAnalyticalRunId}.livexp");
            experimentId = ParseExperimentId(existingAnalyticalRunId!) ?? ReadExistingString(existingPackage, "runs/RUN-0001/run.json", "experimentId");
            if (string.IsNullOrWhiteSpace(experimentId))
            {
                return new ShellContinuousStartResult(false, $"reprise refusée : identité d'origine illisible ({existingAnalyticalRunId})", null, null);
            }

            originalStartedAt = ReadExistingStartedAt(existingPackage);
        }

        string? restoreCheckpointId = !string.IsNullOrWhiteSpace(plan.Execution.RestoreCheckpointId)
            ? plan.Execution.RestoreCheckpointId
            : plan.Resume is { Active: true, OriginCheckpointId: { Length: > 0 } originCheckpoint } ? originCheckpoint : null;
        var started = await StartViewerSessionCoreAsync(new ViewerSessionLaunch(
            Plan: plan,
            TicksPerSecond: plan.Execution.MaxTicksPerSecond,
            AgentCount: plan.Population.AgentCount,
            Seed: plan.Population.Seed,
            WorldSeed: plan.World.Seed,
            RestoreCheckpointId: restoreCheckpointId,
            ConfigOverlayJson: overlay,
            AutoSave: plan.Execution.AutoSave,
            Name: plan.Identity.Name,
            Notes: plan.Identity.Notes,
            RunPlanJson: planJson,
            ContentDirectory: pack?.Directory,
            Pack: pack,
            ExperimentId: experimentId,
            AnalyticalRunId: existingAnalyticalRunId,
            RunId: "RUN-0001",
            StartedAt: originalStartedAt)).ConfigureAwait(false);
        if (started.Error is not null)
        {
            return new ShellContinuousStartResult(false, started.Error, null, null);
        }

        string? analyticalRunId;
        string? packagePath;
        lock (_gate)
        {
            analyticalRunId = _viewerSession?.AnalyticalRunId;
            packagePath = _viewerSession?.PackagePath;
        }

        return new ShellContinuousStartResult(true, null, analyticalRunId, packagePath);
    }

    /// <summary>Préflight commun : plan valide, composants présents, pack valide et non modifié, surcouche acceptée par SYNE.</summary>
    private async Task<(RunPlan? Plan, PrismPackEntry? Pack, string? Error)> PreparePlanLaunchAsync(
        string planJson,
        string overlayJson,
        bool continuous,
        CancellationToken cancellationToken)
    {
        RunPlan plan;
        try
        {
            plan = ContractJson.DeserializeWithSchema<RunPlan>(planJson, PackageConstants.SchemaVersion, "runPlan");
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or IOException or InvalidOperationException or ArgumentException or SchemaNotSupportedException)
        {
            return (null, null, $"plan invalide : {exception.Message}");
        }

        IReadOnlyList<string> planErrors = plan.Validate();
        if (planErrors.Count > 0)
        {
            return (null, null, "plan refusé : " + string.Join(" ; ", planErrors));
        }

        if (_orchestration.Registry.GetActiveInstallation("syne") is not { ManifestValid: true } syneInstallation)
        {
            return (null, null, "composant « syne » non détecté ou inutilisable : rien à lancer (Panneau Système → Installation, ou livex-launcher --check)");
        }

        if (continuous && _orchestration.Registry.GetActiveInstallation("prism-viewer") is not { ManifestValid: true })
        {
            return (null, null, "composant « prism-viewer » non détecté ou inutilisable : un run continu exige le viewer");
        }

        PrismPackEntry? pack = null;
        if (plan.World.Coupled)
        {
            if (_orchestration.Registry.GetActiveInstallation("prism-host") is not { ManifestValid: true })
            {
                return (null, null, "composant « prism-host » non détecté ou inutilisable : le run couplé exige l'hôte PRISM");
            }

            string? packsJson = await ReadListPacksJsonAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(packsJson))
            {
                return (null, null, "packs PRISM indisponibles : prism-host --list-packs n'a rien renvoyé");
            }

            PrismPackCatalog catalog;
            try
            {
                catalog = PrismPackCatalogReader.Parse(packsJson!);
            }
            catch (Exception exception) when (exception is JsonException or InvalidDataException)
            {
                return (null, null, $"packs PRISM illisibles : {exception.Message}");
            }

            pack = catalog.Packs.FirstOrDefault(item => string.Equals(item.Id, plan.World.PackId, StringComparison.Ordinal)
                && (string.IsNullOrWhiteSpace(plan.World.PackVersion) || string.Equals(item.Version, plan.World.PackVersion, StringComparison.Ordinal)));
            if (pack is null)
            {
                return (null, null, $"pack absent — pack « {plan.World.PackId} » version « {(string.IsNullOrWhiteSpace(plan.World.PackVersion) ? "?" : plan.World.PackVersion)} » n'est pas installé.");
            }

            if (!pack.Valid)
            {
                string detail = pack.Errors.Count == 0
                    ? "pack invalide"
                    : string.Join(" ; ", pack.Errors.Select(item => $"{item.Code}{(string.IsNullOrWhiteSpace(item.Path) ? string.Empty : " " + item.Path)} : {item.Message}"));
                return (null, null, $"pack invalide — pack {pack.Id} {pack.Version} : {detail}");
            }

            if (string.IsNullOrWhiteSpace(pack.ContentHash) || pack.ContentHash.Length < 16)
            {
                return (null, null, $"pack invalide — pack {pack.Id} {pack.Version} : empreinte absente");
            }

            if (!string.IsNullOrWhiteSpace(plan.World.ContentHash) && !string.Equals(plan.World.ContentHash, pack.ContentHash, StringComparison.OrdinalIgnoreCase))
            {
                return (null, null, $"pack modifié — pack {pack.Id} {pack.Version}, empreinte attendue {plan.World.ContentHash}, empreinte trouvée {pack.ContentHash}.");
            }

            if (string.IsNullOrWhiteSpace(pack.Directory) || !Directory.Exists(pack.Directory))
            {
                return (null, null, $"pack invalide — répertoire du pack introuvable : {(string.IsNullOrWhiteSpace(pack.Directory) ? "(absent)" : pack.Directory)}");
            }
        }

        string overlay = string.IsNullOrWhiteSpace(overlayJson) ? ContractJson.Serialize(plan.EngineConfigOverlay()) : overlayJson;
        string? configError = await ValidateSyneConfigAsync(overlay, syneInstallation!, cancellationToken).ConfigureAwait(false);
        if (configError is not null)
        {
            return (null, null, configError);
        }

        return (plan, pack, null);
    }

    /// <summary>Valide la surcouche de configuration par le vrai binaire SYNE avant tout démarrage.</summary>
    private async Task<string?> ValidateSyneConfigAsync(string overlayJson, ComponentInstallation installation, CancellationToken cancellationToken)
    {
        string configPath = Path.Combine(Path.GetTempPath(), $"livex-validate-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(configPath, overlayJson, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            string executable = ResolveExecutable(installation);
            var start = new ProcessStartInfo
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = installation.Location,
            };
            if (string.Equals(Path.GetExtension(executable), ".dll", StringComparison.OrdinalIgnoreCase))
            {
                start.FileName = "dotnet";
                start.ArgumentList.Add(executable);
            }
            else
            {
                start.FileName = executable;
            }

            start.ArgumentList.Add("--validate-config");
            start.ArgumentList.Add(configPath);
            start.ArgumentList.Add("--simulation");
            start.ArgumentList.Add(WellKnownSimulations.Reference);
            start.Environment["LIVEX_INSTALL_ROOT"] = installation.Location;
            using var process = new Process { StartInfo = start };
            if (!process.Start())
            {
                return "validation de la configuration SYNE impossible : processus non démarré";
            }

            Task<string> outTask = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            Task<string> errTask = process.StandardError.ReadToEndAsync(CancellationToken.None);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }

                return "validation de la configuration SYNE : délai dépassé (30 s)";
            }

            string stderr = (await errTask.ConfigureAwait(false)).Trim();
            string stdout = (await outTask.ConfigureAwait(false)).Trim();
            if (process.ExitCode == 0)
            {
                return null;
            }

            string raw = stderr.Length > 0 ? stderr : stdout;
            string detail = string.Join(" ; ", raw.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            return $"config refusée par SYNE : {(detail.Length > 0 ? detail : $"code {process.ExitCode}")}";
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        {
            return $"validation de la configuration SYNE impossible : {exception.Message}";
        }
        finally
        {
            try
            {
                if (File.Exists(configPath))
                {
                    File.Delete(configPath);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private static string? ParseExperimentId(string analyticalRunId)
    {
        const string suffix = "-RUN-0001";
        return analyticalRunId.EndsWith(suffix, StringComparison.Ordinal) && analyticalRunId.Length > suffix.Length
            ? analyticalRunId[..^suffix.Length]
            : null;
    }

    private static string? ReadExistingString(string packagePath, string entryPath, string propertyName)
    {
        if (!File.Exists(packagePath))
        {
            return null;
        }

        try
        {
            using var reader = new LivexPackageReader(packagePath);
            byte[]? bytes = reader.ReadEntry(entryPath);
            if (bytes is null)
            {
                return null;
            }

            using var document = JsonDocument.Parse(bytes);
            return document.RootElement.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException)
        {
            return null;
        }
    }

    private static DateTimeOffset? ReadExistingStartedAt(string packagePath)
    {
        string? raw = ReadExistingString(packagePath, "runs/RUN-0001/run.json", "startedAt");
        return !string.IsNullOrWhiteSpace(raw) && DateTimeOffset.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset startedAt)
            ? startedAt
            : null;
    }

    private async Task<PrismEngineStart> StartViewerSessionCoreAsync(ViewerSessionLaunch launch)
    {
        var startedAt = launch.StartedAt ?? DateTimeOffset.UtcNow;
        string? restoreCheckpointId = launch.RestoreCheckpointId;
        double ticksPerSecond = launch.TicksPerSecond;
        int agentCount = launch.AgentCount;
        long seed = launch.Seed;
        long worldSeed = launch.WorldSeed;
        string? configOverlayJson = launch.ConfigOverlayJson;
        RunPlanAutoSave? autoSave = launch.AutoSave;
        if (!double.IsFinite(ticksPerSecond) || ticksPerSecond <= 0)
        {
            return new PrismEngineStart("la cadence PRISM doit être un nombre fini strictement positif", null, null, null);
        }

        if (agentCount <= 0)
        {
            return new PrismEngineStart("le nombre d'agents PRISM doit être strictement positif", null, null, null);
        }

        if (seed < 0)
        {
            return new PrismEngineStart("la graine PRISM doit être un entier positif ou nul", null, null, null);
        }

        if (worldSeed < 0)
        {
            return new PrismEngineStart("la graine du monde PRISM doit être un entier positif ou nul", null, null, null);
        }

        string checkpointRoot = Path.Combine(_workspaceRoot, "checkpoints");
        string prismCheckpointDirectory = Path.Combine(checkpointRoot, "prism");
        string syneCheckpointDirectory = Path.Combine(checkpointRoot, "syne");
        Directory.CreateDirectory(prismCheckpointDirectory);

        // Mode continu : la surcouche du plan de run part par --config et la graine
        // par --prism-seed, comme pour un run couplé borné (RunEngineProfile). Sans
        // ces deux arguments, SYNE ignorait besoins, modules et ressources du plan et
        // retombait sur la graine 1.
        string overlay = string.IsNullOrWhiteSpace(configOverlayJson) ? "{}" : configOverlayJson;
        string experimentId = string.IsNullOrWhiteSpace(launch.ExperimentId) ? $"VIEWER-{Guid.NewGuid().ToString("N")}" : launch.ExperimentId!;
        string viewerRunId = string.IsNullOrWhiteSpace(launch.RunId) ? "RUN-0001" : launch.RunId!;
        string analyticalRunId = string.IsNullOrWhiteSpace(launch.AnalyticalRunId) ? RunIdentity.For(experimentId, viewerRunId) : launch.AnalyticalRunId!;
        string runDirectory = Path.Combine(_workspaceRoot, "runs", analyticalRunId);
        string dataDirectory = Path.Combine(runDirectory, "data");
        Directory.CreateDirectory(dataDirectory);
        string sessionConfigDirectory = runDirectory;
        string configurationPath = Path.Combine(sessionConfigDirectory, "launcher-config.json");
        await File.WriteAllTextAsync(configurationPath, overlay, new UTF8Encoding(false)).ConfigureAwait(false);

        List<string> hostArguments;
        List<string> syneArguments;
        if (launch.Plan is not null)
        {
            hostArguments = RunPlanExecutionMapper.BuildContinuousHostArguments(launch.Plan, prismCheckpointDirectory, launch.ContentDirectory).ToList();
            syneArguments = RunPlanExecutionMapper.BuildContinuousSyneArguments(
                launch.Plan,
                configurationPath,
                analyticalRunId,
                prismUrl: string.Empty,
                prismContentDirectory: null,
                syneCheckpointDirectory,
                dataDirectory).ToList();
            if (string.IsNullOrWhiteSpace(restoreCheckpointId) && !string.IsNullOrWhiteSpace(launch.RestoreCheckpointId))
            {
                syneArguments.Add("--prism-restore-checkpoint");
                syneArguments.Add(launch.RestoreCheckpointId!);
            }
        }
        else
        {
            hostArguments = new List<string>
            {
                "--prepare",
                "--seed", seed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--checkpoint-dir", prismCheckpointDirectory,
            };
            if (autoSave is not null)
            {
                hostArguments.AddRange(autoSave.ToHostArguments());
            }

            syneArguments = new List<string>
            {
                "--prism-agents", agentCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--prism-seed", seed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--config", configurationPath,
                "--prism-standby",
                "--prism-checkpoint-dir", syneCheckpointDirectory,
                "--prism-ticks-per-second",
                ticksPerSecond.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                "--run-id", analyticalRunId,
                "--export-stream",
                "--export-dir", dataDirectory,
            };
            if (autoSave is { Enabled: true })
            {
                syneArguments.Add("--prism-checkpoint-every");
                syneArguments.Add(autoSave.EveryTicks.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (!string.IsNullOrWhiteSpace(restoreCheckpointId))
            {
                syneArguments.Add("--prism-restore-checkpoint");
                syneArguments.Add(restoreCheckpointId);
            }
        }

        var started = new List<string>();

        async Task<string?> StartOneAsync(string componentId, IReadOnlyList<string>? extra)
        {
            var failure = await StartComponentAsync(componentId, extraArguments: extra).ConfigureAwait(false);
            if (failure is null)
            {
                started.Add(componentId);
            }

            return failure;
        }

        async Task<PrismEngineStart> FailAsync(string cause)
        {
            foreach (var componentId in Enumerable.Reverse(started))
            {
                await StopComponentAsync(componentId).ConfigureAwait(false);
            }

            return new PrismEngineStart(cause, null, null, null);
        }

        var error = await StartOneAsync("prism-host", hostArguments).ConfigureAwait(false);
        if (error is not null)
        {
            return await FailAsync(error).ConfigureAwait(false);
        }

        if (!TryGetManaged("prism-host", out var host))
        {
            return await FailAsync("hôte PRISM non enregistré").ConfigureAwait(false);
        }

        var ready = await WaitReadyAsync(host.Control, TimeSpan.FromSeconds(60)).ConfigureAwait(false);
        if (ready is not null)
        {
            return await FailAsync(ready).ConfigureAwait(false);
        }

        string? contentHash = await ReadPrismContentHashAsync(host.Control).ConfigureAwait(false);
        string prismContentDirectory = !string.IsNullOrWhiteSpace(launch.ContentDirectory)
            ? launch.ContentDirectory!
            : Path.Combine(host.Installation.Location, "content", "minimal");
        string? packId = launch.Pack?.Id;
        string? packVersion = launch.Pack?.Version;
        byte[]? packManifestBytes = null;
        string packManifestPath = Path.Combine(prismContentDirectory, "pack.json");
        if (File.Exists(packManifestPath))
        {
            packManifestBytes = await File.ReadAllBytesAsync(packManifestPath).ConfigureAwait(false);
            try
            {
                using var packDocument = JsonDocument.Parse(packManifestBytes);
                packId = packDocument.RootElement.TryGetProperty("id", out var idElement) ? idElement.GetString() : null;
                packVersion = packDocument.RootElement.TryGetProperty("version", out var versionElement) ? versionElement.GetString() : null;
            }
            catch (JsonException)
            {
                // Manifeste de pack illisible : l'archive signale son absence, le run continue.
            }
        }

        if (string.IsNullOrWhiteSpace(contentHash))
        {
            contentHash = launch.Pack?.ContentHash;
        }

        var session = new ViewerSessionContext(
            experimentId,
            viewerRunId,
            analyticalRunId,
            runDirectory,
            dataDirectory,
            Path.Combine(runDirectory, $"{analyticalRunId}.livexp"),
            seed,
            agentCount,
            ticksPerSecond,
            restoreCheckpointId,
            overlay,
            autoSave,
            startedAt,
            contentHash,
            packId,
            packVersion,
            packManifestBytes,
            host.Installation.Manifest?.Version,
            host.InstanceId,
            host.Installation.Location,
            worldSeed,
            launch.Name,
            launch.Notes,
            launch.RunPlanJson,
            launch.Plan is not null);

        var coupledArguments = new List<string>
        {
            "--prism-url", host.Control.ToString().TrimEnd('/'),
            "--prism-content-dir", prismContentDirectory,
        };
        coupledArguments.AddRange(syneArguments);
        error = await StartOneAsync("syne", coupledArguments).ConfigureAwait(false);
        if (error is not null)
        {
            return await FailAsync(error).ConfigureAwait(false);
        }

        if (!TryGetManaged("syne", out var syne))
        {
            return await FailAsync("SYNE non enregistré").ConfigureAwait(false);
        }

        ready = await WaitReadyAsync(syne.Control, TimeSpan.FromMinutes(3)).ConfigureAwait(false);
        if (ready is not null)
        {
            return await FailAsync(ready).ConfigureAwait(false);
        }

        error = await StartOneAsync("prism-viewer", null).ConfigureAwait(false);
        if (error is not null)
        {
            return await FailAsync(error).ConfigureAwait(false);
        }

        if (!TryGetManaged("prism-viewer", out var viewer))
        {
            return await FailAsync("viewer non enregistré").ConfigureAwait(false);
        }

        session.SyneInstanceId = syne.InstanceId;
        session.SyneVersion = syne.Installation.Manifest?.Version;
        session.ViewerInstanceId = viewer.InstanceId;
        session.ViewerVersion = viewer.Installation.Manifest?.Version;
        lock (_gate)
        {
            _viewerSession = session;
        }
        _journal.Info("ViewerRunArchive",
            $"run continu {analyticalRunId} : archive préparée dans {session.PackagePath}");

        string? readStream = _orchestration.Registry.FindByComponent("prism-host") is { } hostInstance
            && hostInstance.Endpoints.TryGetValue("readStream", out var stream)
                ? stream.Url
                : null;
        return new PrismEngineStart(
            null,
            "prism-viewer",
            viewer.Control.ToString().TrimEnd('/'),
            readStream);
    }

    /// <summary>Play/Pause/Stop/Quit : le viewer relaie la commande à l'hôte PRISM.</summary>
    public async Task<string?> PrismRunControlAsync(string action)
    {
        if (action is not ("play" or "pause" or "stop" or "quit"))
        {
            return $"action de pilotage inconnue : {action}";
        }

        if (!TryGetManaged("prism-viewer", out var viewer))
        {
            return "le viewer n'est pas démarré";
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            new Uri(viewer.Control, $"/control/{action}"))
        {
            // HttpListener exige un corps borné sur POST : sans lui, la requête
            // est refusée en 411 avant même d'atteindre le viewer.
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _sessionToken);
        try
        {
            using var response = await client.SendAsync(request).ConfigureAwait(false);
            return response.IsSuccessStatusCode
                ? null
                : $"le viewer refuse la commande (HTTP {(int)response.StatusCode})";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return exception.Message;
        }
    }

    /// <summary>
    /// Règle la cadence du run couplé (REV-13). Le changement est appliqué par
    /// SYNE à la frontière de tick suivante ; il ne modifie ni l'ordre des
    /// décisions ni les empreintes.
    /// </summary>
    public async Task<string?> SetPrismSpeedAsync(double ticksPerSecond)
    {
        if (!double.IsFinite(ticksPerSecond) || ticksPerSecond <= 0d || ticksPerSecond > 1_000d)
        {
            return "la cadence doit être un nombre fini entre 0 exclu et 1000 ticks/s";
        }

        if (!TryGetManaged("syne", out var syne))
        {
            return "SYNE couplé n'est pas démarré";
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(syne.Control, "/api/control/speed"))
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { ticksPerSecond }),
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _sessionToken);
        try
        {
            using var response = await client.SendAsync(request).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            var detail = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return $"cadence refusée (HTTP {(int)response.StatusCode}) : {detail}";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return exception.Message;
        }
    }

    public async Task<string?> SavePrismCheckpointAsync(string checkpointId)
    {
        if (string.IsNullOrWhiteSpace(checkpointId))
        {
            return "saisissez un identifiant de checkpoint";
        }

        if (!TryGetManaged("syne", out var syne))
        {
            return "SYNE couplé n'est pas démarré";
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(syne.Control, "/api/control/checkpoint"))
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { checkpointId }),
                Encoding.UTF8,
                "application/json"),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _sessionToken);
        try
        {
            using var response = await client.SendAsync(request).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return null;
            }

            var detail = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return $"échec de la demande de checkpoint (HTTP {(int)response.StatusCode}) : {detail}";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return exception.Message;
        }
    }

    /// <summary>
    /// Lit la liste fiable des checkpoints couplés et le statut réel de sauvegarde
    /// auprès de SYNE (lot 2). Lecture seule.
    /// </summary>
    public async Task<RunCheckpointListResult> ListPrismCheckpointsAsync()
    {
        if (!TryGetManaged("syne", out var syne))
        {
            return new RunCheckpointListResult(null, "SYNE couplé n'est pas démarré");
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(syne.Control, "/api/control/checkpoints"));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _sessionToken);
        try
        {
            using var response = await client.SendAsync(request).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                return new RunCheckpointListResult(
                    null,
                    $"lecture des checkpoints refusée (HTTP {(int)response.StatusCode}) : {detail}");
            }

            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            RunCheckpointList? list = JsonSerializer.Deserialize<RunCheckpointList>(json, ContractJson.Options);
            if (list is null)
            {
                return new RunCheckpointListResult(null, "réponse de checkpoints illisible");
            }

            return new RunCheckpointListResult(list, null);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new RunCheckpointListResult(null, exception.Message);
        }
    }

    /// <summary>
    /// Arrête la session PRISM dans l'ordre inverse du démarrage. Un composant qui refuse
    /// de s'arrêter ne laisse pas les autres allumés : chaque arrêt est isolé, l'échec est
    /// journalisé et la boucle continue (règle G6-06).
    /// </summary>
    public async Task StopPrismSessionAsync()
    {
        ViewerSessionContext? session;
        lock (_gate)
        {
            session = _viewerSession;
        }

        foreach (var componentId in new[] { "prism-viewer", "syne", "prism-host" })
        {
            try
            {
                var error = await StopComponentAsync(componentId).ConfigureAwait(false);
                if (error is not null)
                {
                    _journal.Info("PrismSessionStop", $"{componentId} : {error}");
                }
            }
            catch (Exception exception)
            {
                // L'arrêt d'un composant ne doit jamais faire tomber les autres ni le Launcher.
                _journal.Fail("PrismSessionStop", $"{componentId} : arrêt en échec — {exception.Message}");
            }
        }

        // L'archive est écrite après l'arrêt : le flux est fermé et les journaux
        // sont complets. Un arrêt par bouton ou par fermeture de fenêtre passe
        // exactement par cette méthode et produit le même paquet scellé.
        if (session is not null)
        {
            try
            {
                ArchiveViewerSession(session);
            }
            catch (Exception exception)
            {
                _journal.Fail("ViewerRunArchive", $"archivage du run continu en échec — {exception.Message}");
            }
            finally
            {
                lock (_gate)
                {
                    if (ReferenceEquals(_viewerSession, session))
                    {
                        _viewerSession = null;
                    }
                }
            }
        }
    }

    private static async Task<string?> ReadPrismContentHashAsync(Uri controlEndpoint)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var uri = new Uri(controlEndpoint, "/control/status");
            using var response = await client.GetAsync(uri).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty("contentHash", out var hash) &&
                   hash.ValueKind == JsonValueKind.String
                ? hash.GetString()
                : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    private void ArchiveViewerSession(ViewerSessionContext session)
    {
        var endedAt = DateTimeOffset.UtcNow;
        JsonElement? configElement = null;
        try
        {
            using var configDocument = JsonDocument.Parse(session.ConfigOverlayJson);
            if (configDocument.RootElement.ValueKind == JsonValueKind.Object)
            {
                configElement = configDocument.RootElement.Clone();
            }
        }
        catch (JsonException)
        {
            // Surcouche déjà validée au démarrage ; une surcouche illisible ne bloque pas l'archive.
        }

        ExperimentWorld? world = null;
        if (!string.IsNullOrWhiteSpace(session.ContentHash) && session.ContentHash.Length >= 16)
        {
            world = new ExperimentWorld
            {
                ContentHash = session.ContentHash.ToLowerInvariant(),
                Seed = session.WorldSeed,
                SeedStrategy = PrismWorldSeedStrategy.Fixed,
                PackId = session.PackId,
                PackVersion = session.PackVersion,
            };
        }

        int ticksPerSecond = (int)Math.Max(1, Math.Round(session.TicksPerSecond));
        string title = string.IsNullOrWhiteSpace(session.Name) ? $"Run continu visible — graine {session.Seed}" : session.Name!;
        string notes = string.IsNullOrWhiteSpace(session.Notes) ? "Run continu visible (session viewer) archivé à l'arrêt propre." : session.Notes!;
        var definition = new ExperimentDefinition
        {
            Id = session.ExperimentId,
            Title = title,
            Profile = WellKnownProfiles.ImmersionV2,
            Simulation = WellKnownSimulations.Reference,
            RunCount = 1,
            Ticks = 0,
            TicksPerSecond = ticksPerSecond,
            AgentCount = session.AgentCount,
            SeedStrategy = SeedStrategy.Derived,
            BaseSeed = session.Seed,
            FailurePolicy = FailurePolicy.Continue,
            Notes = notes,
            Config = configElement,
            World = world,
        };

        var runSpec = new RunSpec
        {
            ExperimentId = session.ExperimentId,
            RunId = session.RunId,
            Seed = session.Seed,
            Ticks = 0,
            TicksPerSecond = ticksPerSecond,
            AgentCount = session.AgentCount,
            Simulation = WellKnownSimulations.Reference,
            Config = configElement,
            World = world,
            PrismWorldSeed = session.WorldSeed,
            Attempt = 1,
        };

        var autoSave = session.AutoSave ?? new RunPlanAutoSave();
        RunPlan? plan = null;
        if (!string.IsNullOrWhiteSpace(session.RunPlanJson))
        {
            try
            {
                plan = ContractJson.DeserializeWithSchema<RunPlan>(session.RunPlanJson!, PackageConstants.SchemaVersion, "runPlan");
            }
            catch (Exception exception) when (exception is JsonException or InvalidDataException or IOException or InvalidOperationException or ArgumentException or SchemaNotSupportedException)
            {
                plan = null;
            }
        }

        if (plan is not null)
        {
            if (string.IsNullOrWhiteSpace(plan.Identity.Name))
            {
                plan.Identity.Name = title;
            }

            if (string.IsNullOrWhiteSpace(plan.Identity.RunId))
            {
                plan.Identity.RunId = session.RunId;
            }

            if (plan.Execution.AutoSave is null)
            {
                plan.Execution.AutoSave = autoSave;
            }

            if (string.IsNullOrWhiteSpace(plan.Execution.RestoreCheckpointId) && !string.IsNullOrWhiteSpace(session.RestoreCheckpointId))
            {
                plan.Execution.RestoreCheckpointId = session.RestoreCheckpointId;
            }
        }
        else
        {
            plan = new RunPlan
            {
                Identity = new RunPlanIdentity
                {
                    RunId = session.RunId,
                    Name = title,
                    Notes = notes,
                },
                Population = new RunPlanPopulation
                {
                    AgentCount = session.AgentCount,
                    Seed = session.Seed,
                },
                Execution = new RunPlanExecution
                {
                    Kind = RunPlanExecutionKinds.Continuous,
                    RunCount = 1,
                    TicksPerRun = 0,
                    TicksPerSecond = ticksPerSecond,
                    MaxTicksPerSecond = session.TicksPerSecond,
                    RestoreCheckpointId = session.RestoreCheckpointId,
                    AutoSave = autoSave,
                },
                ConfigOverlay = configElement,
            };
            if (world is not null)
            {
                plan.World = new RunPlanWorld
                {
                    Coupled = true,
                    PackId = world.PackId ?? string.Empty,
                    PackVersion = world.PackVersion ?? string.Empty,
                    ContentHash = world.ContentHash,
                    Seed = session.WorldSeed,
                    SeedStrategy = "fixed",
                };
            }
            else
            {
                plan.World.Coupled = false;
            }
        }

        string configResolved = ContractJson.Serialize(new
        {
            schema = 1,
            campaign = definition,
            run = new
            {
                session.ExperimentId,
                session.RunId,
                Attempt = 1,
                Simulation = WellKnownSimulations.Reference,
                session.Seed,
                Ticks = 0,
                session.AgentCount,
            },
            engine = new
            {
                component = "syne",
                profile = WellKnownSimulations.Reference,
                headless = true,
                autoStart = false,
                exportStream = true,
                prism = world is null
                    ? null
                    : new
                    {
                        component = "prism-host",
                        coupled = true,
                        seed = session.WorldSeed,
                        baseSeed = session.WorldSeed,
                        seedStrategy = "fixed",
                        world.ContentHash,
                        world.PackId,
                        world.PackVersion,
                    },
                analyticsRunId = session.AnalyticalRunId,
                configOverlay = RunEngineProfile.ConfigOverlay(runSpec),
            },
            runPlan = plan,
        });

        const string cause = "arrêt propre de la session viewer";
        string runJson = ContractJson.Serialize(new Dictionary<string, object?>
        {
            ["schema"] = PackageConstants.SchemaVersion,
            ["runId"] = session.RunId,
            ["experimentId"] = session.ExperimentId,
            ["analyticsRunId"] = session.AnalyticalRunId,
            ["status"] = RunStatuses.Annule,
            ["attempt"] = 1,
            ["seed"] = session.Seed,
            ["agentCount"] = session.AgentCount,
            ["ticksRequested"] = null,
            ["mode"] = RunPlanExecutionKinds.Continuous,
            ["simulation"] = WellKnownSimulations.Reference,
            ["cause"] = cause,
            ["exitCode"] = 0,
            ["startedAt"] = FormatUtc(session.StartedAt),
            ["endedAt"] = FormatUtc(endedAt),
            ["restoreCheckpointId"] = session.RestoreCheckpointId,
            ["platform"] = new Dictionary<string, object?>
            {
                ["os"] = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux",
                ["arch"] = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant(),
                ["dotnet"] = System.Environment.Version.ToString(),
            },
        });

        var dataFiles = new Dictionary<string, RunDataFile>(StringComparer.Ordinal);
        if (Directory.Exists(session.DataDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(session.DataDirectory, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(session.RunDirectory, file).Replace('\\', '/');
                dataFiles[relative] = RunDataFile.FromFile(file);
            }
        }

        if (session.PackManifestBytes is { Length: > 0 })
        {
            dataFiles["data/pack.json"] = RunDataFile.FromBytes(session.PackManifestBytes);
        }

        byte[] checkpointIndex = BuildViewerCheckpointIndex(session, endedAt);
        dataFiles["data/checkpoints.json"] = RunDataFile.FromBytes(checkpointIndex);

        var logFiles = new List<(string Name, byte[] Content)>();
        CollectViewerLogs(session, logFiles);

        var components = new List<JsonComponentRef>();
        if (!string.IsNullOrWhiteSpace(session.SyneVersion))
        {
            components.Add(new JsonComponentRef { Id = "syne", Version = session.SyneVersion! });
        }
        if (!string.IsNullOrWhiteSpace(session.PrismVersion))
        {
            components.Add(new JsonComponentRef { Id = "prism-host", Version = session.PrismVersion! });
        }
        if (!string.IsNullOrWhiteSpace(session.ViewerVersion))
        {
            components.Add(new JsonComponentRef { Id = "prism-viewer", Version = session.ViewerVersion! });
        }

        ViewerRunArchiveRequest ArchiveRequest(string targetPath) => new(
            targetPath,
            definition,
            "0.1.0",
            session.StartedAt,
            endedAt,
            session.RunId,
            session.Seed,
            runJson,
            configResolved,
            dataFiles,
            logFiles,
            components,
            cause);

        string sealedPath;
        if (File.Exists(session.PackagePath))
        {
            // Reprise : même archive .livexp — on scelle une copie temporaire puis on remplace atomiquement.
            string temporaryPath = session.PackagePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                ViewerRunArchive.WriteAndSeal(ArchiveRequest(temporaryPath));
                File.Move(temporaryPath, session.PackagePath, overwrite: true);
                sealedPath = session.PackagePath;
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    try
                    {
                        File.Delete(temporaryPath);
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                    {
                    }
                }
            }
        }
        else
        {
            sealedPath = ViewerRunArchive.WriteAndSeal(ArchiveRequest(session.PackagePath));
        }

        _journal.Info("ViewerRunSealed",
            $"run continu {session.AnalyticalRunId} scellé : {Path.GetFileName(sealedPath)}");
    }

    private void CollectViewerLogs(ViewerSessionContext session, List<(string Name, byte[] Content)> logFiles)
    {
        (string ComponentId, string? InstanceId)[] components =
        [
            ("syne", session.SyneInstanceId),
            ("prism-host", session.PrismInstanceId),
            ("prism-viewer", session.ViewerInstanceId),
        ];
        foreach (var (componentId, instanceId) in components)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                continue;
            }

            string logsDirectory = Path.Combine(_workspaceRoot, "sessions", instanceId, "logs");
            foreach (var (name, content) in RunLogArchive.Collect(logsDirectory))
            {
                logFiles.Add(($"{componentId}-{name}", content));
            }
        }
    }

    private byte[] BuildViewerCheckpointIndex(ViewerSessionContext session, DateTimeOffset endedAt)
    {
        string checkpointRoot = Path.Combine(_workspaceRoot, "checkpoints");
        string syneDirectory = Path.Combine(checkpointRoot, "syne");
        var syneCheckpoints = new List<object>();
        if (Directory.Exists(syneDirectory))
        {
            foreach (var pairPath in Directory.EnumerateFiles(syneDirectory, "*.pair.json"))
            {
                try
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(pairPath));
                    JsonElement root = document.RootElement;
                    JsonElement identity = root;
                    string? ownerRunId = TryGetJsonPropertyIgnoreCase(root, "identity", out var identityElement) &&
                                         identityElement.ValueKind == JsonValueKind.Object &&
                                         TryGetJsonPropertyIgnoreCase(identityElement, "runId", out var runIdElement) &&
                                         runIdElement.ValueKind == JsonValueKind.String
                        ? runIdElement.GetString()
                        : null;
                    if (!string.Equals(ownerRunId, session.AnalyticalRunId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string checkpointId = TryGetJsonPropertyIgnoreCase(root, "checkpointId", out var idElement) &&
                                          idElement.ValueKind == JsonValueKind.String
                        ? idElement.GetString() ?? Path.GetFileName(pairPath).Replace(".pair.json", string.Empty, StringComparison.Ordinal)
                        : Path.GetFileName(pairPath).Replace(".pair.json", string.Empty, StringComparison.Ordinal);
                    var identityInfo = TryGetJsonPropertyIgnoreCase(root, "identity", out var identityValue) &&
                                       identityValue.ValueKind == JsonValueKind.Object
                        ? JsonSerializer.Deserialize<Dictionary<string, object?>>(identityValue.GetRawText())
                        : null;
                    syneCheckpoints.Add(new Dictionary<string, object?>
                    {
                        ["checkpointId"] = checkpointId,
                        ["tick"] = TryGetJsonPropertyIgnoreCase(root, "tick", out var tickElement) && tickElement.TryGetInt64(out long tick) ? (long?)tick : null,
                        ["contentHash"] = TryGetJsonPropertyIgnoreCase(root, "contentHash", out var hashElement) ? hashElement.GetString() : null,
                        ["fingerprint"] = TryGetJsonPropertyIgnoreCase(root, "fingerprint", out var fingerprintElement) ? fingerprintElement.GetString() : null,
                        ["identity"] = identityInfo,
                        ["files"] = new[]
                        {
                            $"syne/{checkpointId}.syne.json",
                            $"syne/{checkpointId}.pair.json",
                        },
                        ["savedAtUtc"] = File.GetLastWriteTimeUtc(pairPath).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture),
                    });
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
                {
                    _journal.Warn("ViewerRunArchive", $"checkpoint illisible ignoré : {Path.GetFileName(pairPath)} — {exception.Message}");
                }
            }
        }

        string prismStore = Path.Combine(checkpointRoot, "prism", "world.sqlite");
        var index = new Dictionary<string, object?>
        {
            ["schema"] = 1,
            ["runId"] = session.RunId,
            ["analyticsRunId"] = session.AnalyticalRunId,
            ["generatedAt"] = FormatUtc(endedAt),
            ["checkpointDirectory"] = checkpointRoot,
            ["syne"] = syneCheckpoints,
            ["prism"] = new Dictionary<string, object?>
            {
                ["store"] = "prism/world.sqlite",
                ["present"] = File.Exists(prismStore),
            },
            ["note"] = "Les checkpoints restent hors du paquet ; ce fichier les référence par identifiant, tick et fichiers.",
        };
        return System.Text.Encoding.UTF8.GetBytes(ContractJson.Serialize(index) + "\n");
    }

    private static string FormatUtc(DateTimeOffset moment) =>
        moment.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);

    private static bool TryGetJsonPropertyIgnoreCase(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static async Task<string?> WaitReadyAsync(Uri control, TimeSpan timeout)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                using var response = await client.GetAsync(new Uri(control, "/health/ready")).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return null;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
            }

            await Task.Delay(500).ConfigureAwait(false);
        }

        return $"{control} : composant non prêt après {timeout.TotalSeconds:F0} s";
    }

    /// <summary>
    /// Dossier des journaux stdout/stderr d'une instance (sessions/&lt;instance&gt;/logs), celui
    /// que la fenêtre console propose d'ouvrir. Chemin construit, non lu : il n'est pas
    /// exigé que le dossier existe déjà.
    /// </summary>
    /// <summary>Chemins fixes affichés dans le Panneau Système de la nouvelle coquille.</summary>
    public SystemPaths Paths
    {
        get
        {
            string dataRoot = Path.GetDirectoryName(_packagesRoot) ?? _packagesRoot;
            return new SystemPaths(
                dataRoot,
                _workspaceRoot,
                _packagesRoot,
                Path.Combine(_workspaceRoot, "runs"),
                Path.Combine(_workspaceRoot, "checkpoints"),
                Path.Combine(_workspaceRoot, "sessions"),
                _journalDirectory);
        }
    }

    /// <summary>Lit le Panneau Système : pile, packs (--list-packs), chemins et journaux.</summary>
    public async Task<SystemPanel> ReadSystemPanelAsync(CancellationToken cancellationToken = default)
    {
        string? packsJson = await ReadListPacksJsonAsync(cancellationToken).ConfigureAwait(false);
        return new SystemPanelReader().Read(_orchestration.Registry, Paths, packsJson);
    }

    private async Task<string?> ReadListPacksJsonAsync(CancellationToken cancellationToken)
    {
        ComponentInstallation? installation = _orchestration.Registry.GetActiveInstallation("prism-host");
        if (installation is null)
        {
            return null;
        }

        string contentRoot = Path.Combine(installation.Location, "content");
        if (!Directory.Exists(contentRoot))
        {
            return null;
        }

        try
        {
            string executable = ResolveExecutable(installation);
            var start = new ProcessStartInfo
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            if (string.Equals(Path.GetExtension(executable), ".dll", StringComparison.OrdinalIgnoreCase))
            {
                start.FileName = "dotnet";
                start.ArgumentList.Add(executable);
            }
            else
            {
                start.FileName = executable;
            }

            start.ArgumentList.Add("--list-packs");
            start.ArgumentList.Add(contentRoot);
            using var process = new Process { StartInfo = start };
            if (!process.Start())
            {
                return null;
            }

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            _ = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }

                return null;
            }

            return process.ExitCode == 0 ? await outputTask.ConfigureAwait(false) : null;
        }
        catch (Exception exception) when (exception is IOException
            or InvalidOperationException
            or System.ComponentModel.Win32Exception
            or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public string LogsDirectoryFor(string instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId) || instanceId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || instanceId.Contains("..", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        return Path.Combine(_workspaceRoot, "sessions", instanceId, "logs");
    }

    /// <inheritdoc />
    public IReadOnlyList<LogEntryViewModel> RecentLogs()
    {
        // Le sampler de l'interface relit ce journal toutes les 800 ms : sans mémoire de la
        // dernière lecture, chaque cycle relirait en entier les fichiers d'une journée entière
        // et désérialiserait des milliers d'événements inchangés. La signature (chemin + taille)
        // suffit : le journal de session ne fait qu'ajouter des lignes.
        lock (_recentLogsGate)
        {
            try
            {
                var root = _journalDirectory;
                if (!Directory.Exists(root))
                {
                    return _recentLogs;
                }

                var files = Directory.EnumerateFiles(root, "launcher-session-*.ndjson")
                    .OrderDescending(StringComparer.Ordinal)
                    .Take(3)
                    .Select(path => (Path: path, Length: new FileInfo(path).Length))
                    .ToList();
                var signature = string.Join('|', files.Select(file => $"{file.Path}:{file.Length}"));
                if (string.Equals(signature, _recentLogsSignature, StringComparison.Ordinal))
                {
                    return _recentLogs;
                }

                var entries = new List<(DateTimeOffset Ts, SessionEvent Event)>();
                foreach (var (path, _) in files)
                {
                    // Lecture partagée : le journal est encore ouvert en écriture par le Launcher
                    // — sous Windows, File.ReadLines échouerait en violation de partage et le
                    // panneau resterait sans jamais s'actualiser.
                    foreach (var line in SessionFileJournal.ReadSharedLines(path))
                    {
                        try
                        {
                            var @event = System.Text.Json.JsonSerializer.Deserialize<SessionEvent>(line, ContractJson.Compact);
                            if (@event is not null && DateTimeOffset.TryParse(@event.Ts, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var ts))
                            {
                                entries.Add((ts, @event));
                            }
                        }
                        catch (System.Text.Json.JsonException)
                        {
                        }
                    }
                }

                _recentLogs = entries
                    .OrderByDescending(entry => entry.Ts)
                    .Take(RecentLogCount)
                    .Select(entry => new LogEntryViewModel
                    {
                        Level = entry.Event.Level,
                        Message = entry.Event.Message,
                        Timestamp = entry.Ts.ToLocalTime().ToString("dd MMM yyyy HH:mm:ss", System.Globalization.CultureInfo.CurrentCulture),
                    })
                    .ToList();
                _recentLogsSignature = signature;
                return _recentLogs;
            }
            catch (IOException)
            {
                // Un fichier momentanément illisible ne vide pas le panneau : la dernière vue reste.
                return _recentLogs;
            }
        }
    }

    /// <inheritdoc />
    public string SessionLogDirectory => _journalDirectory;

    /// <inheritdoc />
    public async Task ExportSessionLogsAsync(string destinationPath)
    {
        var files = Directory.Exists(_journalDirectory)
            ? Directory.EnumerateFiles(_journalDirectory, "launcher-session-*.ndjson")
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray()
            : [];
        if (files.Length == 0)
        {
            throw new FileNotFoundException("aucun journal de session n'est disponible", _journalDirectory);
        }

        var fullDestination = Path.GetFullPath(destinationPath);
        if (files.Any(path => string.Equals(Path.GetFullPath(path), fullDestination, StringComparison.Ordinal)))
        {
            throw new ArgumentException("la destination ne peut pas remplacer un journal de session", nameof(destinationPath));
        }

        var contents = new StringBuilder();
        foreach (var file in files)
        {
            var text = await SessionFileJournal.ReadSharedTextAsync(file).ConfigureAwait(false);
            contents.Append(text);
            if (text.Length > 0 && text[^1] is not '\n' and not '\r')
            {
                contents.AppendLine();
            }
        }

        await File.WriteAllTextAsync(fullDestination, contents.ToString(), new UTF8Encoding(false)).ConfigureAwait(false);
    }

    /// <summary>Arrête proprement les composants lancés par le Launcher.</summary>
    public void Dispose()
    {
        // Filet de sécurité : si la fenêtre se ferme sans passer par le ViewModel,
        // la session viewer est arrêtée et archivée avant de tuer les processus.
        if (Volatile.Read(ref _viewerSession) is not null)
        {
            try
            {
                StopPrismSessionAsync().GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                _journal.Warn("Shutdown", $"archivage de la session viewer en échec — {exception.Message}");
            }
        }

        List<ManagedInstance> managed;
        lock (_gate)
        {
            managed = _managed.Values.ToList();
        }

        if (managed.Count == 0)
        {
            return;
        }

        try
        {
            // Arrêt simultané : chaque composant reçoit son propre délai de grâce déclaré au
            // manifeste, et la fermeture attend le plus long des délais — jamais leur somme.
            var stops = managed.Select(instance => Task.Run(async () =>
            {
                try
                {
                    await _processes.StopAsync(instance.InstanceId, instance.ProcessId, instance.Control, _sessionToken,
                        instance.Installation.ShutdownGrace, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // Fermeture en cours : l'échec d'un arrêt gracieux ne doit pas empêcher les autres.
                }
            })).ToArray();
            var bound = TimeSpan.FromMilliseconds(
                managed.Max(instance => instance.Installation.ShutdownGrace.TotalMilliseconds) + 2000);
            Task.WhenAll(stops).Wait(bound);
        }
        catch (AggregateException)
        {
        }
    }

    private async Task<string?> StartComponentAsync(
        string componentId,
        IReadOnlyList<string>? extraArguments = null)
    {
        lock (_gate)
        {
            if (_managed.ContainsKey(componentId) || !_starting.Add(componentId))
            {
                return $"{DisplayName(componentId)} est déjà démarré";
            }

        }

        try
        {
            return await StartComponentCoreAsync(componentId, extraArguments).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                _starting.Remove(componentId);
            }
        }
    }

    private async Task<string?> StartComponentCoreAsync(
        string componentId,
        IReadOnlyList<string>? extraArguments = null)
    {
        var installation = _orchestration.Registry.GetActiveInstallation(componentId);
        if (installation is null)
        {
            return $"composant « {componentId} » non détecté : rien à démarrer";
        }

        if (!installation.ManifestValid)
        {
            return $"composant « {componentId} » : {installation.DetectionCause}";
        }

        var manifest = installation.Manifest!;
        var endpointDefinitions = manifest.Endpoints ?? new Dictionary<string, JsonEndpoint>();
        var declaredPort = endpointDefinitions.TryGetValue("control", out var controlEndpoint)
            ? controlEndpoint.Port
            : null;

        var instanceId = _orchestration.Registry.NextInstanceId(componentId);
        ResolvedEndpoint control;
        var resolvedEndpoints = new Dictionary<string, ResolvedEndpoint>(StringComparer.Ordinal);
        try
        {
            control = _ports.Resolve(componentId, instanceId, "control", declaredPort);
            resolvedEndpoints.Add("control", control);
            foreach (var (kind, endpoint) in endpointDefinitions)
            {
                if (kind == "control" || endpoint.Enabled == false)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(endpoint.LaunchArgument)
                    && (endpoint.LaunchArgument[0] != '-'
                        || endpoint.LaunchArgument.Any(char.IsWhiteSpace)))
                {
                    throw new InvalidOperationException($"argument de lancement invalide pour le point d'accès « {kind} »");
                }

                var resolved = _ports.Resolve(componentId, instanceId, kind, endpoint.Port);
                if (string.Equals(endpoint.Transport, "websocket", StringComparison.OrdinalIgnoreCase))
                {
                    var path = string.IsNullOrEmpty(endpoint.Path) ? "/" : endpoint.Path;
                    resolved = resolved with { Url = $"ws://127.0.0.1:{resolved.Port}{path}" };
                }

                resolvedEndpoints.Add(kind, resolved);
            }
        }
        catch (PortUnavailableException exception)
        {
            _ports.Release(instanceId);
            return exception.Message;
        }
        catch (InvalidOperationException exception)
        {
            _ports.Release(instanceId);
            return exception.Message;
        }
        var workDirectory = Path.Combine(_workspaceRoot, "sessions", instanceId);
        var logsDirectory = Path.Combine(workDirectory, "logs");
        Directory.CreateDirectory(logsDirectory);

        var correlationId = OrchestrationService.NewCorrelationId();

        // Arguments communs pour tout composant, puis les
        // arguments déclarés au manifeste. Aucun argument propre à SYNE n'est passé à ECHOS
        // ni à PRISM : les arguments de lot ne vont qu'au moteur.
        var arguments = new List<string>
        {
            "--headless",
            "--instance-id", instanceId,
            "--control-port", control.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "--work-dir", workDirectory,
            "--log-dir", logsDirectory,
            CorrelationHeaders.CorrelationIdArgument, correlationId,
        };

        if (manifest.Arguments is { Count: > 0 } declaredArguments)
        {
            // Une option de session prime sur la valeur par défaut du manifeste :
            // PRISM refuse un drapeau répété (« Unknown, duplicate, or incomplete
            // argument »), et --seed doit être celui du plan, pas 12345.
            var sessionFlags = extraArguments is { Count: > 0 }
                ? extraArguments.Where(static argument => argument.StartsWith("--", StringComparison.Ordinal))
                    .ToHashSet(StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < declaredArguments.Count; index++)
            {
                string declared = declaredArguments[index];
                if (sessionFlags.Contains(declared))
                {
                    if (index + 1 < declaredArguments.Count
                        && !declaredArguments[index + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        index++;
                    }

                    continue;
                }

                arguments.Add(declared);
            }
        }

        // Arguments de session (PRISM gaté, pilotage) : ils complètent le manifeste
        // sans le modifier, et ne sont jamais passés à un autre composant.
        if (extraArguments is { Count: > 0 })
        {
            arguments.AddRange(extraArguments);
        }

        foreach (var (kind, endpoint) in endpointDefinitions)
        {
            if (kind != "control"
                && !string.IsNullOrWhiteSpace(endpoint.LaunchArgument)
                && resolvedEndpoints.TryGetValue(kind, out var resolved))
            {
                arguments.Add(endpoint.LaunchArgument);
                arguments.Add(resolved.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        // Points d'accès consommés (LAUNCHER-202) : le consommateur reçoit l'**URL
        // résolue** du producteur, pas un port à recalculer — la session ne connaît
        // qu'une adresse, celle que l'allocateur a attribuée. Le lien est déclaré au
        // manifeste (`consumes`), donc le Launcher n'attache aucune signification à
        // « echos » ni à « prism ».
        if (manifest.Consumes is { Count: > 0 } consumptions)
        {
            foreach (var (kind, consume) in consumptions)
            {
                if (string.IsNullOrWhiteSpace(consume.From)
                    || string.IsNullOrWhiteSpace(consume.LaunchArgument)
                    || consume.LaunchArgument[0] != '-'
                    || consume.LaunchArgument.Any(char.IsWhiteSpace))
                {
                    _ports.Release(instanceId);
                    return $"manifeste de « {componentId} » : consommation « {kind} » mal déclarée";
                }

                var producer = _orchestration.Registry.FindByComponent(consume.From);
                if (producer is null || !producer.Endpoints.TryGetValue(kind, out var stream))
                {
                    // Consommation facultative (ECHOS sans PRISM) : le consommateur
                    // démarre sans l'option. Aucune adresse n'est inventée pour autant,
                    // c'est le manifeste qui déclare ce flux comme un bonus.
                    if (consume.Optional)
                    {
                        _journal.Warn(
                            "Consume",
                            $"« {kind} » de {DisplayName(consume.From)} absent : {componentId} démarre sans cette source");
                        continue;
                    }

                    // Aucune adresse n'est inventée : lancer un consommateur sans
                    // producteur ne produirait qu'un composant sain qui ne reçoit rien.
                    _ports.Release(instanceId);
                    return $"« {kind} » de {DisplayName(consume.From)} indisponible : {DisplayName(consume.From)} n'est pas démarré";
                }

                arguments.Add(consume.LaunchArgument);
                arguments.Add(stream.Url);
            }
        }

        // Moteur : type « engine » ou capacités de lot déclarées (seed + tickLimit).
        var isEngine = string.Equals(manifest.Type, "engine", StringComparison.Ordinal)
            || (manifest.Capabilities.Contains("seed", StringComparer.Ordinal)
                && manifest.Capabilities.Contains("tickLimit", StringComparer.Ordinal));
        if (isEngine)
        {
            var seed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() & 0x7FFFFFFF;
            arguments.AddRange([
                "--simulation", WellKnownSimulations.Reference,
                "--seed", seed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "--ticks", "1000000",
                "--autostart",
            ]);
        }

        // État de sortie partagé entre le thread de démarrage et la publication de fin de
        // processus : la notification est asynchrone et peut arriver avant que l'instance
        // existe pour le registre.
        ProcessExitedEventArgs? observedExit = null;
        var exitRegistered = false;
        var exitProcessed = false;

        void OnExited(object? sender, ProcessExitedEventArgs args)
        {
            if (args.InstanceId != instanceId)
            {
                return;
            }

            lock (_gate)
            {
                observedExit = args;
            }

            FinishExit();
        }

        // Nettoyage d'une fin de processus, exactement une fois : publié par l'événement
        // quand l'instance est enregistrée, sinon pris en charge par le thread de démarrage.
        // Il s'exécute sur un fil de pool : une exception ici ne doit jamais remonter, car
        // elle terminerait le Launcher entier — un composant qui meurt ne tue pas les
        // autres (G6-06).
        void FinishExit()
        {
            ProcessExitedEventArgs exit;
            lock (_gate)
            {
                if (exitProcessed || observedExit is null || !exitRegistered)
                {
                    return;
                }

                exitProcessed = true;
                exit = observedExit;
            }

            try
            {
                _processes.Exited -= OnExited;
                _orchestration.Registry.Remove(instanceId);
                _ports.Release(instanceId);
                lock (_gate)
                {
                    if (_managed.TryGetValue(componentId, out var current) && current.InstanceId == instanceId)
                    {
                        _managed.Remove(componentId);
                    }
                }

                var stoppingNow = false;
                lock (_gate)
                {
                    stoppingNow = _stopping.Contains(instanceId);
                }

                if (!stoppingNow)
                {
                    // Fin non demandée : le composant passe Défaillant avec la cause normalisée.
                    var at = DateTimeOffset.UtcNow;
                    _orchestration.ApplyHealth(instanceId, StateRules.ProcessLost(at, exit.ExitCode, exit.Outcome));
                    LifecycleReported?.Invoke(this, $"{DisplayName(componentId)} terminé de façon inattendue (code {exit.ExitCode})");
                }
            }
            catch (Exception exception)
            {
                _journal.Warn("ProcessExit", $"{instanceId} : nettoyage de sortie en échec — {exception.Message}", null, instanceId);
            }
        }

        // Abonnement avant StartAsync : un composant qui s'arrête dans la foulée (port repris
        // entre le pré-vol et le bind, exécutable défaillant) publie sa fin de façon
        // asynchrone — un abonnement postérieur perd cette unique notification et laisse
        // l'instance bloquée en « Démarrage » jusqu'au délai de démarrage du manifeste.
        _processes.Exited += OnExited;

        var startedAt = DateTimeOffset.UtcNow;
        int processId;
        try
        {
            processId = await _processes.StartAsync(new ProcessLaunchSpec
            {
                InstanceId = instanceId,
                ExecutablePath = ResolveExecutable(installation),
                WorkingDirectory = workDirectory,
                Arguments = arguments,
                Environment = new Dictionary<string, string>
                {
                    [CorrelationHeaders.SessionTokenEnvVar] = _sessionToken,
                    [CorrelationHeaders.CorrelationIdEnvVar] = correlationId,
                    [CorrelationHeaders.InstallRootEnvVar] = installation.Location,
                },
                StdOutLogPath = Path.Combine(logsDirectory, "stdout.log"),
                StdErrLogPath = Path.Combine(logsDirectory, "stderr.log"),
            }, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _processes.Exited -= OnExited;
            _ports.Release(instanceId);
            return $"démarrage impossible : {exception.Message}";
        }

        var instance = new ComponentInstance
        {
            InstanceId = instanceId,
            ComponentId = componentId,
            Installation = installation,
            ProcessId = processId,
            StartedAt = startedAt,
            Health = StateRules.Ready(startedAt, ComponentState.Demarrage, "démarrage en cours"),
        };

        // Point de contrôle résolu publié au registre : c'est lui qui fait foi pour
        // les appels suivants.
        foreach (var (kind, endpoint) in resolvedEndpoints)
        {
            instance.Endpoints[kind] = endpoint;
        }
        _orchestration.Registry.Add(instance);

        var managed = new ManagedInstance(instanceId, processId, new Uri(control.Url), installation, startedAt);
        lock (_gate)
        {
            _managed[componentId] = managed;
        }

        ProcessExitedEventArgs? earlyExit;
        lock (_gate)
        {
            exitRegistered = true;
            earlyExit = observedExit;
        }

        // Sortie survenue pendant le lancement : le nettoyage est mené ici (le thread de
        // démarrage est le seul à pouvoir le faire à ce stade) et le démarrage est refusé
        // explicitement — sans cela l'interface afficherait une carte « Démarrage » qui ne
        // finirait jamais, et le port resterait réservé.
        FinishExit();
        if (earlyExit is not null)
        {
            return $"{DisplayName(componentId)} s'est arrêté immédiatement après le lancement (code {earlyExit.ExitCode}, {earlyExit.Outcome})";
        }

        _journal.Info("ComponentStart", $"{instanceId} démarré (PID {processId})", correlationId, instanceId);
        LifecycleReported?.Invoke(this, $"{DisplayName(componentId)} démarré (PID {processId})");
        try
        {
            ComponentStarted?.Invoke(this, new ComponentStartedEventArgs
            {
                InstanceId = instanceId,
                ComponentId = componentId,
                DisplayName = DisplayName(componentId),
            });
        }
        catch (Exception exception)
        {
            // Un observateur (ouverture de console) en échec ne condamne pas le démarrage.
            _journal.Warn("ComponentStart", $"{instanceId} : observateur de démarrage en échec — {exception.Message}", correlationId, instanceId);
        }

        return null;
    }

    private async Task<string?> StopComponentAsync(string componentId)
    {
        ManagedInstance? managed;
        lock (_gate)
        {
            _managed.TryGetValue(componentId, out managed);
        }

        if (managed is null)
        {
            return $"{DisplayName(componentId)} n'est pas démarré";
        }

        lock (_gate)
        {
            _stopping.Add(managed.InstanceId);
        }

        try
        {
            var exit = await _processes.StopAsync(managed.InstanceId, managed.ProcessId, managed.Control, _sessionToken, managed.Installation.ShutdownGrace, CancellationToken.None)
                .ConfigureAwait(false);

            // Nettoyage assuré même si l'événement de sortie a déjà consommé l'instance.
            _orchestration.Registry.Remove(managed.InstanceId);

            _ports.Release(managed.InstanceId);
            lock (_gate)
            {
                if (_managed.TryGetValue(componentId, out var current) && current.InstanceId == managed.InstanceId)
                {
                    _managed.Remove(componentId);
                }
            }

            _journal.Info("ComponentStop", $"{managed.InstanceId} arrêté ({exit.Outcome})", null, managed.InstanceId);
            LifecycleReported?.Invoke(this, $"{DisplayName(componentId)} arrêté");
            return null;
        }
        finally
        {
            lock (_gate)
            {
                _stopping.Remove(managed.InstanceId);
            }
        }
    }

    private ComponentRowViewModel BuildRow(string componentId, ComponentInstance? instance)
    {
        var installation = _orchestration.Registry.GetActiveInstallation(componentId);
        var isLaunchable = IsLaunchable(installation);
        var row = new ComponentRowViewModel
        {
            Id = componentId,
            InstanceId = instance?.InstanceId,
            Name = DisplayName(componentId),
            Version = instance?.Installation.Manifest?.Version ?? installation?.Manifest?.Version ?? "—",
            Subtitle = SubtitleOf(componentId),
            Technology = TechnologyOf(componentId),
            Description = DescriptionOf(componentId),
            Accent = AccentOf(componentId),
            IsAvailable = isLaunchable,
        };
        row.Update(
            instance is not null ? StateRules.Name(instance.Health.State)
                : installation is null ? "Absent"
                : isLaunchable ? "Arrêté"
                : "Indisponible",
            instance?.Health.Cause ?? installation?.DetectionCause ?? string.Empty,
            instance?.ProcessId);
        return row;
    }

    private static string ResolveExecutable(ComponentInstallation installation)
    {
        var manifest = installation.Manifest!;
        var executable = OperatingSystem.IsWindows()
            ? manifest.executable.Windows ?? manifest.executable.Path
            : manifest.executable.Linux ?? manifest.executable.Path;
        var path = Path.GetFullPath(Path.Combine(installation.Location, executable!));
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"binaire du composant absent : {path}");
        }

        return path;
    }

    private static bool IsLaunchable(ComponentInstallation? installation)
    {
        if (installation?.ManifestValid != true)
        {
            return false;
        }

        try
        {
            _ = ResolveExecutable(installation);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private bool TryGetManaged(string componentId, out ManagedInstance instance)
    {
        lock (_gate)
        {
            return _managed.TryGetValue(componentId, out instance!);
        }
    }

    private static string DisplayName(string componentId) => componentId switch
    {
        "syne" => "SYNE",
        "echos" => "ECHOS",
        "prism-host" => "PRISM — hôte",
        "prism-viewer" => "PRISM — viewer",
        _ => componentId,
    };

    private static string SubtitleOf(string componentId) => componentId switch
    {
        "syne" => "Moteur de simulation multi-agents",
        "echos" => "Analyse et observation des mondes simulés",
        "prism-host" => "Hôte headless du monde simulé",
        "prism-viewer" => "Rendu et observation du run",
        _ => string.Empty,
    };

    private static string TechnologyOf(string componentId) => componentId switch
    {
        "syne" => ".NET 10 — Simulation.Console",
        "echos" => "Python — API REST",
        "prism-host" => ".NET 10 — Prism.Host",
        "prism-viewer" => ".NET 10 — Prism.Viewer (Silk.NET)",
        _ => string.Empty,
    };

    private static string DescriptionOf(string componentId) => componentId switch
    {
        "syne" => "Fait vivre des entités autonomes dans un monde déterministe, tick après tick.",
        "echos" => "Collecte les flux de simulation et produit analyses et rapports d'émergence.",
        "prism-host" => "Prépare le monde, avance les ticks et publie le flux de lecture.",
        "prism-viewer" => "Affiche le monde et les agents du run, en lecture seule.",
        _ => string.Empty,
    };

    private static string AccentOf(string componentId) => componentId switch
    {
        "syne" => "#1fa8e8",
        "echos" => "#a04cf0",
        "prism-host" => "#f0902d",
        "prism-viewer" => "#e8b46a",
        _ => "#9aa0aa",
    };

    private sealed record ViewerSessionLaunch(
        RunPlan? Plan,
        double TicksPerSecond,
        int AgentCount,
        long Seed,
        long WorldSeed,
        string? RestoreCheckpointId,
        string ConfigOverlayJson,
        RunPlanAutoSave? AutoSave,
        string? Name,
        string? Notes,
        string? RunPlanJson,
        string? ContentDirectory,
        PrismPackEntry? Pack,
        string? ExperimentId,
        string? AnalyticalRunId,
        string? RunId,
        DateTimeOffset? StartedAt);

    private sealed class ViewerSessionContext
    {
        public ViewerSessionContext(
            string experimentId,
            string runId,
            string analyticalRunId,
            string runDirectory,
            string dataDirectory,
            string packagePath,
            long seed,
            int agentCount,
            double ticksPerSecond,
            string? restoreCheckpointId,
            string configOverlayJson,
            RunPlanAutoSave? autoSave,
            DateTimeOffset startedAt,
            string? contentHash,
            string? packId,
            string? packVersion,
            byte[]? packManifestBytes,
            string? prismVersion,
            string? prismInstanceId,
            string prismInstallLocation,
            long worldSeed,
            string? name,
            string? notes,
            string? runPlanJson,
            bool planDriven)
        {
            ExperimentId = experimentId;
            RunId = runId;
            AnalyticalRunId = analyticalRunId;
            RunDirectory = runDirectory;
            DataDirectory = dataDirectory;
            PackagePath = packagePath;
            Seed = seed;
            AgentCount = agentCount;
            TicksPerSecond = ticksPerSecond;
            RestoreCheckpointId = restoreCheckpointId;
            ConfigOverlayJson = configOverlayJson;
            AutoSave = autoSave;
            StartedAt = startedAt;
            ContentHash = contentHash;
            PackId = packId;
            PackVersion = packVersion;
            PackManifestBytes = packManifestBytes;
            PrismVersion = prismVersion;
            PrismInstanceId = prismInstanceId;
            PrismInstallLocation = prismInstallLocation;
            WorldSeed = worldSeed;
            Name = name;
            Notes = notes;
            RunPlanJson = runPlanJson;
            PlanDriven = planDriven;
        }

        public string ExperimentId { get; }
        public string RunId { get; }
        public string AnalyticalRunId { get; }
        public string RunDirectory { get; }
        public string DataDirectory { get; }
        public string PackagePath { get; }
        public long Seed { get; }
        public int AgentCount { get; }
        public double TicksPerSecond { get; }
        public string? RestoreCheckpointId { get; }
        public string ConfigOverlayJson { get; }
        public RunPlanAutoSave? AutoSave { get; }
        public DateTimeOffset StartedAt { get; }
        public string? ContentHash { get; }
        public string? PackId { get; }
        public string? PackVersion { get; }
        public byte[]? PackManifestBytes { get; }
        public string? PrismVersion { get; }
        public string? PrismInstanceId { get; }
        public string PrismInstallLocation { get; }
        public long WorldSeed { get; }
        public string? Name { get; }
        public string? Notes { get; }
        public string? RunPlanJson { get; }
        public bool PlanDriven { get; }
        public string? SyneInstanceId { get; set; }
        public string? SyneVersion { get; set; }
        public string? ViewerInstanceId { get; set; }
        public string? ViewerVersion { get; set; }
    }

    private sealed record ManagedInstance(string InstanceId, int ProcessId, Uri Control, ComponentInstallation Installation, DateTimeOffset StartedAt);
}

/// <summary>Démarrage observé d'une instance de composant (ouverture de console).</summary>
public sealed class ComponentStartedEventArgs : EventArgs
{
    /// <summary>Identifiant d'instance démarrée.</summary>
    public string InstanceId { get; init; } = string.Empty;

    /// <summary>Identifiant de type de composant.</summary>
    public string ComponentId { get; init; } = string.Empty;

    /// <summary>Nom affichable du composant.</summary>
    public string DisplayName { get; init; } = string.Empty;
}
