// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Point d'entrée SYNE — mode CLI/batch.

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Simulation.Console.Batch;
using Simulation.Console.Control;
using Simulation.Console.Integration;
using Simulation.Core.Cognition;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Observability;
using Simulation.Core.Performance;
using Simulation.Core.Prng;
using Simulation.Core.World;
using Prism.Contracts;

namespace Simulation.Console;

/// <summary>
/// Point d'entrée SYNE — mode CLI/batch.
/// Priorité de configuration : défauts → --config → flags CLI.
/// Boucle minimale : monde + entités + grille spatiale + tick (SYNE-002/003/004).
/// Mode --observe : diffusion WebSocket des snapshots/événements par tick (SYNE-080).
/// Mode --benchmark : mesure débit/budgets/checksum aux échelles 50/500/1000 (SYNE-090…093).
/// </summary>
public static class Program
{
    /// <summary>
    /// Intervalle de ré-émission d'une commande couplée identique (write-back P9) :
    /// une intention stable n'est pas renvoyée à chaque tick, mais elle n'est pas
    /// perdue non plus si PRISM a abandonné l'ordre (obstacle, reprise).
    /// </summary>
    private const int PrismCommandRefreshTicks = 30;

    /// <summary>
    /// Délai de sécurité d'une marche en vol (REV-82), en ticks. Une commande `Aller`
    /// reste en vol jusqu'à son issue ; si l'hôte n'en publie aucune (commande perdue),
    /// l'agent serait immobilisé pour toujours. Ce délai est une soupape de cycle de vie,
    /// pas une règle de comportement : passé 600 ticks sans issue, la marche est réputée
    /// perdue et l'agent peut en émettre une autre. Aucune marche normale ne dure autant
    /// (le budget de pas par tick est de trois cases).
    /// </summary>
    private const long MoveOrderTimeoutTicks = 600;

    public static async Task<int> Main(string[] args)
    {
        try
        {
            CliOptions cli = CliOptions.Parse(args);

            if (cli.Help)
            {
                System.Console.Out.WriteLine(CliOptions.Usage);
                return 0;
            }

            if (cli.ValidateConfigPath is not null)
            {
                return ValidateConfigCommand(cli);
            }

            SimulationOptions options = ResolveOptions(cli);

            IReadOnlyList<string> errors = SimulationOptionsValidator.Validate(options);
            if (errors.Count > 0)
            {
                System.Console.Error.WriteLine("Configuration invalide :");
                foreach (string error in errors)
                {
                    System.Console.Error.WriteLine($"  - {error}");
                }

                return 2;
            }

            // Le mode couplé prime sur la supervision : le Launcher fournit
            // toujours --control-port, mais c'est PRISM qui pilote les ticks. La
            // surface de contrôle reste exposée en santé seule par le run couplé.
            if (cli.PrismUrl is not null)
            {
                return await RunPrismCoupledAsync(cli);
            }

            if (cli.ControlPort is not null)
            {
                return await RunSupervisedAsync(options, cli);
            }

            if (cli.Observe == true)
            {
                await RunObservedAsync(options, cli);
            }
            else if (cli.Benchmark == true)
            {
                RunBenchmark(options, cli);
            }
            else if (cli.Serve == true)
            {
                await RunServeAsync(options, cli);
            }
            else
            {
                await RunBatchAsync(options, cli);
            }

            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or FileNotFoundException
            or DirectoryNotFoundException or InvalidDataException or FormatException or OverflowException
            or IOException or UnauthorizedAccessException or InvalidOperationException or HttpListenerException
            or JsonException)
        {
            // FormatException et OverflowException proviennent de l'analyse des
            // arguments : sans ce filtre, « --seed -1 » ou « --max-ticks abc »
            // sortaient en trace d'appels au lieu d'un message exploitable.
            System.Console.Error.WriteLine($"Erreur : {ex.Message}");
            System.Console.Error.WriteLine("Lancez --help pour la liste des options.");
            return 2;
        }
    }

    /// <summary>
    /// Commande <c>--validate-config &lt;chemin&gt;</c> : prend la surcouche JSON du plan
    /// de run, la fusionne sur le profil de base (défauts ou <c>--simulation</c>),
    /// applique les surcharges CLI éventuelles et valide le tout SANS démarrer de run.
    /// Code de sortie 0 si valide, 2 si invalide ou illisible, erreurs nommées par champ.
    /// </summary>
    private static int ValidateConfigCommand(CliOptions cli)
    {
        string? path = cli.ValidateConfigPath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            System.Console.Error.WriteLine("Configuration invalide :");
            System.Console.Error.WriteLine($"  - config : fichier introuvable : {path}");
            return 2;
        }

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            System.Console.Error.WriteLine("Configuration invalide :");
            System.Console.Error.WriteLine($"  - config : lecture impossible : {exception.Message}");
            return 2;
        }

        SimulationOptions baseOptions = cli.Simulation == SimulationProfiles.ReferenceId
            ? SimulationProfiles.Reference()
            : ConfigLoader.LoadDefaults();
        ConfigValidationResult validation = ConfigValidation.ValidateOverlay(baseOptions, json);
        var errors = new List<string>(validation.Errors);
        if (validation.Options is { } merged)
        {
            merged = ApplyCliOverrides(merged, cli);
            errors.Clear();
            errors.AddRange(SimulationOptionsValidator.Validate(merged));
        }

        if (errors.Count == 0)
        {
            System.Console.Out.WriteLine("Configuration valide.");
            return 0;
        }

        System.Console.Error.WriteLine("Configuration invalide :");
        foreach (string error in errors)
        {
            System.Console.Error.WriteLine($"  - {error}");
        }

        return 2;
    }

    /// <summary>
    /// Résolution effective des options : profil de scénario (<c>--simulation</c>)
    /// → surcouche <c>--config</c> → flags CLI.
    ///
    /// <para>
    /// <c>--simulation reference</c> <b>applique le profil de référence</b>
    /// (<see cref="SimulationProfiles.Reference"/>) comme base explicite au lieu
    /// de dépendre du seul défaut intégré : le drapeau fait donc ce qu'il annonce,
    /// et un run qui le demande tourne sur le profil calibré même si un défaut
    /// venait à bouger. Ce profil est aujourd'hui <b>égal</b> aux défauts
    /// (ADR-016), donc aucune trajectoire ne change.
    /// </para>
    /// <para>
    /// La surcouche <c>--config</c> garde la priorité sur le profil
    /// (paradigme du Launcher : surcouche <c>launcher-config.json</c>).
    /// </para>
    /// </summary>
    public static SimulationOptions ResolveOptions(CliOptions cli)
    {
        ArgumentNullException.ThrowIfNull(cli);
        SimulationOptions options = cli.Simulation == SimulationProfiles.ReferenceId
            ? SimulationProfiles.Reference()
            : ConfigLoader.LoadDefaults();

        if (cli.ConfigPath is not null)
        {
            options = ConfigLoader.MergeJson(options, File.ReadAllText(cli.ConfigPath));
        }

        return ApplyCliOverrides(options, cli);
    }

    /// <summary>
    /// Résolution des options du mode couplé (PRISM), règles de priorité écrites
    /// dans <c>docs/launcher/RUN_PLAN.md</c> §5 :
    /// <list type="bullet">
    /// <item>population : <c>--prism-agents</c> explicite, sinon <c>agents.initialCount</c>
    /// de la configuration résolue (surcouche <c>--config</c> ou défaut du profil) ;</item>
    /// <item>graine SYNE : <c>--prism-seed</c> explicite, sinon graine restaurée du
    /// checkpoint, sinon <c>random.seed</c> de la configuration résolue — jamais une
    /// retombée silencieuse sur 1 ;</item>
    /// <item>graine de campagne (permutation des places d'apparition, REV-146) :
    /// graine restaurée du checkpoint, sinon <c>--seed</c>/<c>random.seed</c> de la
    /// configuration résolue — distincte de <c>--prism-seed</c>, qui est la graine fixe
    /// du monde PRISM ;</item>
    /// <item>monde : <c>world.externalWorld</c> toujours vrai en mode couplé.</item>
    /// </list>
    /// </summary>
    public static (SimulationOptions Options, int Agents, ulong Seed, ulong CampaignSeed) ResolveCoupledOptions(
        CliOptions cli,
        ulong? restoredSeed = null)
    {
        ArgumentNullException.ThrowIfNull(cli);
        SimulationOptions options = ResolveOptions(cli);
        int agents = cli.PrismAgents ?? options.Agents.InitialCount;
        ulong campaignSeed = restoredSeed ?? options.Random.Seed;
        ulong seed = cli.PrismSeed ?? campaignSeed;
        options.World.ExternalWorld = true;
        options.Agents.InitialCount = agents;
        options.Random.Seed = seed;
        return (options, agents, seed, campaignSeed);
    }

    /// <summary>Lit l'identité du pack PRISM (id, version) dans son <c>pack.json</c>, si lisible.</summary>
    private static (string? Id, string? Version) ReadPackIdentity(string? contentDirectory)
    {
        if (string.IsNullOrWhiteSpace(contentDirectory))
        {
            return (null, null);
        }

        string path = Path.Combine(contentDirectory, "pack.json");
        if (!File.Exists(path))
        {
            return (null, null);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            string? id = document.RootElement.TryGetProperty("id", out JsonElement idElement) &&
                         idElement.ValueKind == JsonValueKind.String
                ? idElement.GetString()
                : null;
            string? version = document.RootElement.TryGetProperty("version", out JsonElement versionElement) &&
                              versionElement.ValueKind == JsonValueKind.String
                ? versionElement.GetString()
                : null;
            return (id, version);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private static SimulationOptions ApplyCliOverrides(SimulationOptions options, CliOptions cli)
    {
        if (cli.WorldSize is { } size)
        {
            options.Simulation.WorldWidth = size.Width;
            options.Simulation.WorldHeight = size.Height;
        }

        if (cli.MaxTicks is { } maxTicks)
        {
            options.Simulation.MaxTicks = maxTicks;
        }

        if (cli.Ticks is { } ticks)
        {
            options.Simulation.MaxTicks = ticks;
        }

        if (cli.ExternalWorld == true)
        {
            options.World.ExternalWorld = true;
        }

        if (cli.Seed is { } seed)
        {
            options.Random.Seed = seed;
        }

        // Production : active par défaut (pile complète). Les drapeaux retirent la
        // capacité ou choisissent ses objectifs — jamais l'inverse.
        if (cli.Production is not null || cli.NoProduction)
        {
            if (cli.NoProduction)
            {
                options.Agents.Desires.Production.Enabled = false;
                options.Agents.Desires.Production.Goals.Clear();
            }
            else if (!string.IsNullOrWhiteSpace(cli.Production))
            {
                options.Agents.Desires.Production.Enabled = true;
                options.Agents.Desires.Production.Goals = cli.Production
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();
            }
        }

        return ApplyDisableSections(options, cli.Disable);
    }

    /// <summary>
    /// Retire les capacités nommées par <c>--disable</c> (ablation par rapport à la
    /// pile complète). Une section inconnue est déjà refusée à l'analyse des
    /// arguments ; ici, chaque nom éteint exactement le drapeau de sa section.
    /// </summary>
    public static SimulationOptions ApplyDisableSections(
        SimulationOptions options,
        IReadOnlyList<string>? sections)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (sections is null || sections.Count == 0)
        {
            return options;
        }

        foreach (string section in sections)
        {
            switch (section)
            {
                case "knowledge":
                    options.Agents.Knowledge.Enabled = false;
                    break;
                case "planner":
                    options.Agents.Planner.Enabled = false;
                    break;
                case "plans":
                    options.Agents.Actions.Plans.Enabled = false;
                    break;
                case "inventory":
                    // Un stock ne va pas sans contenant : les désirs instrumentaux
                    // dépendent de l'inventaire (le validateur le refuse).
                    options.Agents.Actions.Inventory.Enabled = false;
                    options.Agents.Desires.Instrumental.Enabled = false;
                    break;
                case "salience":
                    options.Agents.Actions.Salience.Enabled = false;
                    break;
                case "commitments":
                    options.Agents.Actions.Commitments.Enabled = false;
                    break;
                case "instrumental":
                    options.Agents.Desires.Instrumental.Enabled = false;
                    break;
                case "production":
                    options.Agents.Desires.Production.Enabled = false;
                    options.Agents.Desires.Production.Goals.Clear();
                    break;
                case "seasons":
                    options.World.Seasons.Enabled = false;
                    break;
                case "territories":
                    options.World.Territories.Enabled = false;
                    break;
                case "co-presence":
                    options.Groups.CoPresenceTrust.Enabled = false;
                    break;
                case "relay":
                    options.Communication.RelayEnabled = false;
                    break;
                default:
                    throw new ArgumentException($"Section inconnue pour --disable : \"{section}\".");
            }
        }

        return options;
    }

    /// <summary>
    /// Lit la grille du monde PRISM (dimensions en blocs, cases d'incarnation)
    /// dans la première enveloppe du flux de lecture <c>/data/read</c>. PRISM est
    /// autoritaire sur la géométrie (ADR-013) : SYNE adopte ses dimensions au lieu
    /// de les déclarer.
    /// </summary>
    private static async Task<PrismWorldGrid> ReadPrismWorldGridAsync(Uri baseUri)
    {
        var endpoint = new UriBuilder(baseUri)
        {
            Scheme = baseUri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws",
            Path = "/data/read",
        };
        await using var stream = new PrismReadStreamClient(endpoint.Uri);
        await stream.ConnectAsync().ConfigureAwait(false);
        await foreach (PrismReadStreamEnvelope envelope in stream.ReadAllAsync().ConfigureAwait(false))
        {
            if (!PrismWorldGrid.TryParse(envelope.Payload, out PrismWorldGrid? grid, out string? error))
            {
                throw new InvalidOperationException(error);
            }

            return grid!;
        }

        throw new InvalidOperationException(
            "Le flux de lecture PRISM s'est fermé sans instantané de monde.");
    }

    /// <summary>
    /// Run gaté : la cognition est prête mais le monde n'avance pas tant que
    /// l'utilisateur n'a pas lancé la simulation depuis le viewer.
    /// </summary>
    private static async Task WaitForHostRunningAsync(
        PrismClient client,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            PrismClientStatus status = await client.GetStatusAsync(cancellationToken).ConfigureAwait(false);
            if (string.Equals(status.State, "running", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.Equals(status.State, "stopped", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status.State, "failed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"PRISM est {status.State} : le run ne peut pas démarrer ({status.Error}).");
            }

            await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Un pas pendant une pause est refusé par l'hôte : au lieu d'abandonner le
    /// run, attendre la reprise. Un arrêt ou une panne remonte tel quel et termine
    /// le run.
    /// </summary>
    private static async Task<TickResult> StepWhenRunningAsync(
        PrismClient client,
        TickRequest request,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                return await client.StepAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (PrismClientException exception)
                when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                PrismClientStatus status = await client.GetStatusAsync(cancellationToken).ConfigureAwait(false);
                if (string.Equals(status.State, "paused", StringComparison.OrdinalIgnoreCase))
                {
                    await Task.Delay(200, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                throw;
            }
        }
    }

    /// <summary>
    /// Gisements connus de SYNE : blocs ressource de l'instantané de monde PRISM,
    /// typés par le pack de contenu (seule table qui dise ce qu'un matériau est).
    /// </summary>
    private static PrismResourceSites BuildResourceSites(
        PrismWorldGrid grid,
        string? contentDirectory,
        out string summary)
    {
        IReadOnlyDictionary<ushort, ResourceKind> materials = PrismContentMaterials.Load(contentDirectory);
        // REV-43 : les produits par matériau, pour viser un bloc qui produit l'objet demandé.
        PrismResourceSites sites = PrismResourceSites.Build(
            grid,
            materials,
            PrismContentMaterials.LoadDropItems(contentDirectory));
        summary = string.IsNullOrWhiteSpace(contentDirectory)
            ? $"SYNE — contenu PRISM : aucun répertoire de contenu, {sites.Count} gisement(s) exposé(s)."
            : $"SYNE — contenu PRISM : {materials.Count} matériau(x) ressource, {sites.Count} gisement(s) " +
              $"exposé(s) dont {sites.DrinkableCount} buvable(s), {sites.CountOf(ResourceKind.Mineral)} minéral(aux), " +
              $"{sites.CountOf(ResourceKind.Wood)} bois.";
        return sites;
    }

    private static async Task<int> RunPrismCoupledAsync(CliOptions cli)
    {
        if (string.IsNullOrWhiteSpace(cli.PrismUrl))
        {
            throw new ArgumentException("--prism-url est obligatoire.");
        }

        if (!Uri.TryCreate(cli.PrismUrl, UriKind.Absolute, out Uri? baseUri))
        {
            throw new ArgumentException($"URL PRISM invalide : {cli.PrismUrl}");
        }

        long ticks = cli.PrismTicks ?? long.MaxValue;
        if (ticks <= 0)
        {
            throw new ArgumentException("--prism-ticks doit être strictement positif.");
        }

        using var httpClient = new HttpClient { BaseAddress = baseUri };
        string sessionToken = Environment.GetEnvironmentVariable("LIVEX_SESSION_TOKEN") ?? "dev-token";
        var client = new PrismClient(httpClient, sessionToken);
        var manualCheckpointRequests = Channel.CreateBounded<string>(
            new BoundedChannelOptions(16)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
            });
        // Cadence partagée avec la surface de contrôle (REV-13) : la boucle la
        // relit à chaque tick, un réglage à chaud s'applique à la frontière suivante.
        var pace = new CoupledPace(cli.PrismTicksPerSecond ?? 0);
        // Point de reprise couplé (SYNE-225) : répertoire des snapshots SYNE.
        string checkpointDirectory = cli.PrismCheckpointDir ?? CoupledCheckpointStore.DefaultDirectory;
        var checkpointStatus = new CoupledCheckpointStatusTracker();
        using var shutdown = new CancellationTokenSource();
        if (cli.ExportStream && string.IsNullOrWhiteSpace(cli.ExportDirectory))
        {
            throw new ArgumentException("--export-stream exige --export-dir.");
        }

        await using BatchStreamFile? coupledStream = cli.ExportStream
            ? new BatchStreamFile(Path.Combine(cli.ExportDirectory!, BatchStreamFile.DefaultFileName))
            : null;

        // Lancé par le Launcher, SYNE reçoit --control-port : on expose la santé et
        // l'arrêt sur ce port, sans exposer les commandes de contrôle locales (le
        // pilotage appartient au run couplé). Sans ce serveur, le Launcher verrait
        // le composant défaillant alors que le run tourne.
        Control.ControlServer? controlServer = null;
        if (cli.ControlPort is { } controlPort)
        {
            try
            {
                controlServer = new Control.ControlServer(
                    controlPort,
                    sessionToken: Environment.GetEnvironmentVariable("LIVEX_SESSION_TOKEN"),
                    instanceId: cli.InstanceId ?? "syne",
                    // En attente du viewer, la pile n'est « ready » qu'une fois la
                    // cognition construite : le Launcher attend ce signal avant
                    // d'ouvrir le viewer, donc avant tout démarrage possible.
                    initiallyReady: !cli.PrismStandby,
                    healthOnly: true,
                    coupledCheckpointRequests: manualCheckpointRequests.Writer,
                    coupledPace: pace,
                    coupledCheckpointDirectory: checkpointDirectory,
                    coupledCheckpointStatus: checkpointStatus);
                controlServer.Start();
                _ = Task.Run(async () =>
                {
                    await controlServer.ShutdownRequested;
                    System.Console.WriteLine("SYNE couplé : arrêt demandé par le Launcher.");
                    shutdown.Cancel();
                });
            }
            catch (Exception exception) when (exception is System.Net.HttpListenerException or InvalidOperationException)
            {
                System.Console.Error.WriteLine($"SYNE couplé : surface de contrôle indisponible : {exception.Message}");
            }
        }

        string? prismContentHash = cli.PrismContentHash;
        if (cli.PrismSeed is { } seed && prismContentHash is { } contentHash)
        {
            var prepared = await client.PrepareAsync(seed, contentHash, cli.PrismContentDir);
            System.Console.WriteLine($"PRISM prepare : {prepared.State} (tick {prepared.LastCompletedTick})");
        }

        long startTick = 0;
        // Tick du snapshot SYNE restauré : le checkpoint contient le dernier tick
        // ACHEVÉ (2499), alors que le premier tick à demander est le suivant (2500,
        // sinon PRISM répond « unexpected_tick »). Les deux valeurs sont distinctes
        // et l'alignement du snapshot SYNE se vérifie sur celle du checkpoint.
        long restoredCheckpointTick = 0;
        ulong? restoredSeed = null;
        bool restoredFromCheckpoint = false;
        if (!string.IsNullOrWhiteSpace(cli.PrismRestoreCheckpoint))
        {
            // Contrôle des champs verrouillés AVANT toute restauration (décision 10).
            CoupledManifestLoad manifestLoad =
                CoupledCheckpointStore.InspectManifest(checkpointDirectory, cli.PrismRestoreCheckpoint!);
            if (!manifestLoad.Succeeded)
            {
                System.Console.Error.WriteLine($"SYNE — reprise couplée refusée : {manifestLoad.Error}");
                return 2;
            }

            CoupledCheckpointManifest manifest = manifestLoad.Manifest!;
            string restoreContentHash = prismContentHash ??
                (await client.GetStatusAsync().ConfigureAwait(false)).ContentHash ??
                throw new InvalidOperationException("PRISM n'a fourni aucun contentHash pour valider la reprise.");
            if (!string.Equals(manifest.ContentHash, restoreContentHash, StringComparison.Ordinal))
            {
                System.Console.Error.WriteLine(
                    "SYNE — reprise couplée refusée — pack modifié : " +
                    $"pack attendu {manifest.Identity?.PackId ?? "inconnu"} {manifest.Identity?.PackVersion ?? "?"}, " +
                    $"empreinte attendue {manifest.ContentHash}, empreinte trouvée {restoreContentHash}.");
                return 2;
            }

            if (manifest.Identity is { } lockedIdentity)
            {
                if (cli.PrismSeed is { } requestedSeed && requestedSeed != lockedIdentity.Seed)
                {
                    System.Console.Error.WriteLine(
                        "SYNE — reprise couplée refusée — champ verrouillé « graine » : " +
                        $"attendu {lockedIdentity.Seed}, reçu {requestedSeed}.");
                    return 2;
                }

                SimulationOptions preOptions = ResolveOptions(cli);
                int requestedAgents = cli.PrismAgents ?? preOptions.Agents.InitialCount;
                if (requestedAgents != lockedIdentity.Agents)
                {
                    System.Console.Error.WriteLine(
                        "SYNE — reprise couplée refusée — champ verrouillé « population » : " +
                        $"attendu {lockedIdentity.Agents} agent(s), reçu {requestedAgents}.");
                    return 2;
                }
            }

            prismContentHash = restoreContentHash;
            var restored = await client.RestoreCheckpointAsync(
                cli.PrismRestoreCheckpoint!,
                restoreContentHash);
            if (!string.Equals(restored.ContentHash, restoreContentHash, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "PRISM a restauré un checkpoint dont le contentHash ne correspond pas au contenu demandé.");
            }

            restoredCheckpointTick = restored.LastCompletedTick;
            // Reprise sans `--prism-seed` (le host est déjà préparé par le
            // checkpoint) : la graine vient du host restauré, sinon SYNE se
            // reconstruirait avec une autre graine et la reprise divergerait de
            // la trajectoire d'origine pour une raison étrangère au checkpoint.
            restoredSeed = restored.Seed;
            restoredFromCheckpoint = true;
            startTick = CoupledCheckpointStore.NextTickAfterRestore(restoredCheckpointTick);
            ticks = cli.PrismTicks is null
                ? long.MaxValue - startTick
                : Math.Max(0, ticks - startTick);
            System.Console.WriteLine(
                $"PRISM restauration : {restored.State} (dernier tick achevé {restoredCheckpointTick}, reprise à {startTick})");
        }

        if (!cli.PrismStandby && cli.PrismTicks is not null && ticks > 0)
        {
            try
            {
                var started = await client.StartAsync(maxTicks: checked(ticks + startTick));
                System.Console.WriteLine($"PRISM start : {started.State}");
            }
            catch (PrismClientException exception)
                when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                // Hôte déjà préparé et démarré (--autostart) : le run couplé le
                // pilote sans le redémarrer, sinon chaque lancement Launcher
                // échouerait sur un monde pourtant prêt.
                System.Console.WriteLine("PRISM déjà démarré : pilotage couplé repris.");
            }
        }

        SimulationLoop? loop = null;
        CoupledCheckpointLoad? restoredCheckpointLoad = null;
        IReadOnlyList<ObservationEnvelope> restoredPreviousObservations = [];
        Dictionary<ulong, Entity>? entitiesById = null;
        PrismWorldSynchronizer? synchronizer = null;
        IReadOnlyList<(ulong AgentId, PrismSpawnCell Cell, double Speed)>? incarnation = null;
        PrismResourceSites resourceSites = PrismResourceSites.Empty;
        // Étape 3b : ce que l'hôte sait obtenir. Sans pack de contenu lisible, le
        // pont retombe sur le vocabulaire minimal (Aller / Consommer à la source).
        PrismItemCatalog itemCatalog = PrismItemCatalog.Empty;
        // Famille de gisement de chaque objet récoltable (prospection SYNE-223).
        IReadOnlyDictionary<string, ResourceKind> gatherKinds =
            new Dictionary<string, ResourceKind>(StringComparer.Ordinal);
        IReadOnlyList<ProductionRecipe> productionRecipes = [];
        PrismProductionExecutive? production = null;
        var carriedByKey = new Dictionary<ulong, IReadOnlyDictionary<string, int>>();
        var selfFeet = new Dictionary<ulong, PrismBlockPosition>();
        var recentCells = new Dictionary<ulong, List<PrismBlockPosition>>();
        var stationCells = new Dictionary<ulong, PrismBlockPosition>();
        var placementBlacklist = new Dictionary<ulong, HashSet<PrismBlockPosition>>();
        var pendingProduction = new Dictionary<string, (ulong AgentId, ProductionCommand Command, PrismBlockPosition Cell)>();
        var exchangeCommandsInFlight = new HashSet<string>(StringComparer.Ordinal);
        // Trace du plan de production : sans elle, un abandon ne dit pas quelle
        // étape a dérivé (les compteurs d'issues ne portent pas l'étape).
        bool productionTrace =
            Environment.GetEnvironmentVariable("PRISM_DEBUG_PRODUCTION") == "1";
        var emptyCarried = new Dictionary<string, int>(StringComparer.Ordinal);
        // Surcouche --config appliquée une seule fois pour tout le run couplé.
        // Priorité de population et de graine : voir ResolveCoupledOptions.
        (SimulationOptions options, int agents, ulong coupledSeed, ulong campaignSeed) = ResolveCoupledOptions(cli, restoredSeed);
        // Grille de monde PRISM conservée hors du bloc d'incarnation : le pont a
        // besoin du niveau des pieds d'une case pour l'indice d'acquisition (REV-76).
        PrismWorldGrid? prismGrid = null;
        if (agents > 0)
        {
            // ADR-013 : le monde SYNE *est* la grille PRISM. Dimensions et cases
            // d'incarnation se lisent dans l'instantané de monde publié par PRISM
            // — aucune constante de monde, aucune échelle. Sans cet instantané,
            // le run couplé serait aveugle (constat R2 du 6 novembre 2026).
            PrismWorldGrid worldGrid;
            try
            {
                worldGrid = await ReadPrismWorldGridAsync(baseUri);
            }
            catch (Exception exception)
            {
                System.Console.Error.WriteLine(
                    $"SYNE — instantané de monde PRISM illisible : {exception.Message}");
                return 3;
            }

            // SYNE-220 étape 2 (bascule par profil) : en mode couplé, SYNE ne
            // génère plus de monde local — il lit celui de PRISM par
            // PrismWorldAdapter. Le profil est celui de référence : un mode
            // couplé n'a plus de calibration propre (l'ancien profil `prism` ne
            // portait qu'une géométrie figée, désormais lue dans l'instantané
            // de PRISM, et une cadence qui ralentissait les désirs sans
            // contrepartie côté PRISM).
            prismGrid = worldGrid;
            options.Simulation.WorldWidth = worldGrid.Width;
            options.Simulation.WorldHeight = worldGrid.Height;
            System.Console.WriteLine(
                $"SYNE — configuration couplée : {agents} agent(s), graine {coupledSeed}" +
                (cli.ConfigPath is null ? "." : $", surcouche {cli.ConfigPath}."));

            // Contrat de région du pack (REV-79) : le bit du tag buvable, la taille de
            // région qui ramène un indice de chunk à une position, et la capacité de
            // portage qu'une acquisition cherche à remplir. Lus dans le même pack que
            // les matériaux ; une absence laisse le comportement d'avant (recherche
            // aveugle, acquisition d'un objet).
            options.Agents.Beliefs.SpatialMemory.WaterTagMask =
                PrismContentMaterials.LoadDrinkableTagMask(cli.PrismContentDir);
            options.Agents.Beliefs.SpatialMemory.RegionSizeCells =
                PrismContentMaterials.LoadWorldRegionSize(cli.PrismContentDir);
            if (options.Agents.Beliefs.SpatialMemory.WaterTagMask != 0)
            {
                System.Console.WriteLine(
                    $"SYNE — région : tag buvable = masque 0x{options.Agents.Beliefs.SpatialMemory.WaterTagMask:x}, " +
                    $"région de {options.Agents.Beliefs.SpatialMemory.RegionSizeCells} blocs, " +
                    $"acquisition de {PrismContentMaterials.LoadCarrySlots(cli.PrismContentDir)} objet(s).");
            }

            // Production (SYNE-223) : le graphe de recettes est une propriété du
            // pack de contenu. Sans recette lisible, le désir serait un vœu pieux :
            // on le désactive avant de construire la cognition plutôt que de
            // laisser les agents demander des objets que rien ne produit.
            if (options.Agents.Desires.Production.Enabled)
            {
                productionRecipes = PrismContentRecipes.Load(cli.PrismContentDir);
                if (productionRecipes.Count == 0)
                {
                    System.Console.Error.WriteLine(
                        string.IsNullOrWhiteSpace(cli.PrismContentDir)
                            ? "SYNE — production désactivée : aucun pack de contenu fourni (--prism-content-dir)."
                            : "SYNE — production désactivée : aucune recette lisible dans le pack.");
                    options.Agents.Desires.Production.Enabled = false;
                }
                else
                {
                    production = new PrismProductionExecutive(
                        productionRecipes,
                        options.Agents.Desires.Production.MaxPlanNodes,
                        options.Agents.Desires.Production.RetryTicks);
                    System.Console.WriteLine(
                        $"SYNE — production : {productionRecipes.Count} recette(s), " +
                        $"{options.Agents.Desires.Production.Goals.Count} objectif(s) " +
                        $"[{string.Join(", ", options.Agents.Desires.Production.Goals)}].");
                }
            }

            (_, Simulation.Core.World.IWorld world, loop, _) =
                BuildSimulation(options, (ulong)agents, coupledSeed);
            if (world is not Simulation.Core.World.PrismWorldAdapter externalWorld)
            {
                throw new InvalidOperationException(
                    "Le run couplé exige le monde externe PRISM (world.externalWorld).");
            }

            synchronizer = new PrismWorldSynchronizer(externalWorld);
            entitiesById = loop!.World.Entities.ToDictionary(e => e.Id.Value);

            // REV-131 : connaissance d'atteignabilité. SYNE a déjà la grille praticable
            // (PrismWorldGrid) ; il en calcule les composantes de marche une fois, avec la
            // règle de pas du monde. Aucun changement de contrat SYNE↔PRISM : la donnée
            // est déjà publiée dans l'instantané de monde.
            long reachabilityStarted = Environment.TickCount64;
            PrismWalkableMap walkableMap = PrismWalkableMap.Build(worldGrid);
            loop.Cognition.Reachability = walkableMap;
            System.Console.WriteLine(
                $"SYNE — atteignabilité : {walkableMap.ComponentCount} composante(s) de marche, " +
                $"{walkableMap.StandableColumns} colonne(s) praticable(s) sur {worldGrid.Width}×{worldGrid.Height} " +
                $"({Environment.TickCount64 - reachabilityStarted} ms, {worldGrid.Width * worldGrid.Height * 4} octets par table).");

            // Points d'eau (P9) : PRISM est la seule autorité sur ses sources, et
            // le pack de contenu est la seule table qui dise qu'un matériau se
            // boit. Sans contenu, le monde n'expose aucun gisement — dégradation
            // visible au diagnostic, jamais une source inventée.
            resourceSites = BuildResourceSites(worldGrid, cli.PrismContentDir, out string contentSummary);
            // SYNE-220 étape 3c : plus de gisement local (PRISM publie les ressources).
            System.Console.WriteLine(contentSummary);
            itemCatalog = PrismItemCatalog.Load(cli.PrismContentDir);
            gatherKinds = PrismContentMaterials.LoadDropItemKinds(cli.PrismContentDir);
            System.Console.WriteLine(
                itemCatalog.HasFood
                    ? $"SYNE — objets PRISM : {itemCatalog.FoodItemIds.Count} comestible(s), " +
                      $"{itemCatalog.DrinkItemIds.Count} buvable(s) — acquisition par tag « {PrismItemCatalog.FoodTag} »."
                    : $"SYNE — objets PRISM : aucun comestible déclaré, la faim reste un simple déplacement.");

            // Affectation déterministe agent ↔ case, puis alignement du monde SYNE
            // sur les positions que PRISM attribuera : la cognition du tick 0 lit
            // déjà le bon endroit. Aucune ré-incarnation lors d'une reprise, les
            // agents existent dans le checkpoint.
            if (!restoredFromCheckpoint)
            {
                IReadOnlyList<PrismSpawnCell> cells = worldGrid.PlanSpawns(
                    agents, options.World.ShuffleSpawnAssignment, campaignSeed);
                if (options.World.ShuffleSpawnAssignment)
                {
                    System.Console.WriteLine(
                        $"SYNE — places d'apparition permutées (graine de campagne {campaignSeed}).");
                }
                var assignments = new List<(ulong AgentId, PrismSpawnCell Cell, double Speed)>(agents);
                int index = 0;
                foreach (Entity entity in loop.World.Entities.OrderBy(e => e.Id.Value))
                {
                    if (index >= cells.Count)
                    {
                        break;
                    }

                    // REV-39 : le trait `speed` part dans le profil d'incarnation, sinon PRISM
                    // incarne tout le monde à la vitesse nominale.
                    assignments.Add((entity.Id.Value, cells[index++], entity.Traits["speed"]));
                }

                incarnation = assignments;
                externalWorld.ApplyAgentStates(assignments.Select(static assignment =>
                    (assignment.AgentId,
                     WorldSpace.CellCenter(assignment.Cell.X, assignment.Cell.Y))));
                System.Console.WriteLine(
                    $"SYNE cognition : {assignments.Count} agent(s) — monde PRISM {worldGrid.Width}×{worldGrid.Height} blocs (ADR-013).");
            }
        }

        if (!string.IsNullOrWhiteSpace(cli.PrismRestoreCheckpoint) && loop is not null)
        {
            long expectedTick = restoredFromCheckpoint ? restoredCheckpointTick : startTick;
            string expectedContentHash = prismContentHash ??
                throw new InvalidOperationException("Aucun contentHash PRISM n'est disponible pour valider le snapshot SYNE.");
            CoupledCheckpointLoad load = CoupledCheckpointStore.Load(
                checkpointDirectory,
                cli.PrismRestoreCheckpoint!,
                expectedTick,
                expectedContentHash);
            if (!load.Succeeded)
            {
                System.Console.Error.WriteLine($"SYNE — reprise couplée refusée : {load.Error}");
                return 2;
            }

            if (load.Checkpoint!.BridgeState is null)
            {
                System.Console.Error.WriteLine(
                    "SYNE — reprise couplée refusée : checkpoint sans état de pont (format ancien non reprisable bit-à-bit).");
                return 2;
            }

            Simulation.Core.Persistence.SimulationSnapshot restored =
                Simulation.Core.Persistence.SimulationSnapshotCodec.FromJson(load.Checkpoint.SnapshotJson);
            try
            {
                Simulation.Core.Persistence.SimulationSnapshotRestorer.RestoreCognition(
                    loop,
                    restored,
                    expectedContentHash);
            }
            catch (InvalidOperationException exception)
            {
                System.Console.Error.WriteLine(
                    $"SYNE — reprise couplée refusée — champ verrouillé ou configuration différente du checkpoint : {exception.Message}");
                return 2;
            }

            restoredCheckpointLoad = load;
            restoredPreviousObservations = load.Checkpoint.PreviousObservations!;
            entitiesById = loop.World.Entities.ToDictionary(e => e.Id.Value);
            System.Console.WriteLine(
                $"SYNE — cognition restaurée : {restored.Minds.Count} esprit(s) depuis {load.Path} (tick {load.Checkpoint.Tick}, empreinte {load.Checkpoint.Fingerprint}).");
        }

        // Le checkpoint PRISM et le snapshot SYNE sont écrits au même identifiant
        // et au même tick ; le snapshot SYNE est validé avant toute reprise — un
        // désalignement est refusé plutôt que corrigé en silence.
        async Task SaveCheckpointAsync(
            string id,
            long tick,
            IReadOnlyList<ObservationEnvelope> observations,
            string origin,
            CancellationToken ct)
        {
            checkpointStatus.MarkRunning(origin, id, tick);
            try
            {
                if (loop is null)
                {
                    throw new InvalidOperationException(
                        "Impossible de créer un checkpoint couplé avant l'initialisation de la cognition SYNE.");
                }

                CoupledCheckpointStore.EnsureCheckpointIdAvailable(checkpointDirectory, id);
                PrismClientStatus status = await client.GetStatusAsync(ct).ConfigureAwait(false);
                if (status.LastCompletedTick != tick)
                {
                    throw new InvalidOperationException(
                        $"Le checkpoint SYNE demande le tick {tick}, mais PRISM est au tick {status.LastCompletedTick}.");
                }

                string contentHash = status.ContentHash ??
                    throw new InvalidOperationException("PRISM n'a fourni aucun contentHash pour le checkpoint.");
                if (prismContentHash is not null &&
                    !string.Equals(prismContentHash, contentHash, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "Le contentHash PRISM a changé depuis l'initialisation de la simulation.");
                }

                prismContentHash = contentHash;
                PrismClientStatus prismCheckpoint = await client.SaveCheckpointAsync(id, ct).ConfigureAwait(false);
                if (prismCheckpoint.LastCompletedTick != tick ||
                    !string.Equals(prismCheckpoint.ContentHash, contentHash, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "PRISM a confirmé un checkpoint dont le tick ou le contentHash ne correspond pas à SYNE.");
                }

                (string? packId, string? packVersion) = ReadPackIdentity(cli.PrismContentDir);
                var identity = new CoupledCheckpointIdentity(
                    cli.RunId,
                    coupledSeed,
                    agents,
                    packId,
                    packVersion,
                    origin);
                CoupledBridgeSnapshot bridgeState = CaptureBridgeState();
                string path = CoupledCheckpointStore.Save(
                    checkpointDirectory,
                    id,
                    tick,
                    loop,
                    contentHash,
                    observations,
                    bridgeState,
                    identity);
                CoupledCheckpointStore.Commit(checkpointDirectory, id, tick, contentHash, identity);
                checkpointStatus.MarkSucceeded(origin, id, tick);
                System.Console.WriteLine($"SYNE — snapshot couplé : {path} (tick {tick})");
            }
            catch (Exception exception)
            {
                checkpointStatus.MarkFailed(origin, id, tick, exception.Message);
                throw;
            }
        }

        // Position SYNE → case PRISM d'approche. Le cheminement PRISM est un A* en 2D
        // (`StartMoveOrder` ne contrôle que x/y), mais l'indice d'acquisition
        // (`ObtenirObjet`, champ `hint`) est comparé en Manhattan **3D** par l'hôte
        // (`MacroActionSystem.IsWithinHint`). Une altitude nulle faisait donc refuser
        // toute acquisition de nourriture en `source_not_found` : mesuré 35 refus sur
        // 38 tentatives, `hint=127,136,0` pour un agent à z=37 (REV-76, 12 décembre 2026).
        // L'altitude est le niveau des pieds de la colonne visée, celui où un objet au
        // sol repose ; une consommation, elle, garde le z exact du bloc source.
        PrismBlockPosition MapApproachCell(Position position)
        {
            int x = WorldSpace.BlockOf(position.X);
            int y = WorldSpace.BlockOf(position.Y);
            // Une position continue peut valoir exactement la taille du monde :
            // `Position.Clamp` borne à [0, Width], pas à la dernière case. La case,
            // elle, s'arrête à Width - 1. Sans cette borne, une cible de recherche au
            // bord sortait du monde et PRISM la refusait `target_out_of_bounds` à
            // chaque décision (REV-84, graine 23, agent 12 : ticks 957, 987, 1017,
            // 1047 — la cible restait devant, donc elle était redemandée sans fin).
            if (prismGrid is not null)
            {
                x = Math.Clamp(x, 0, prismGrid.Width - 1);
                y = Math.Clamp(y, 0, prismGrid.Height - 1);
            }

            return new PrismBlockPosition(
                x,
                y,
                prismGrid is not null && prismGrid.TryFeetZ(x, y, out int feetZ) ? feetZ : 0);
        }

        // Cible d'une commande `Aller` : `payload.target.{x,y}` (contrat PRISM). Sert
        // à reconnaître une marche vers la case où l'agent se tient déjà (REV-83).
        static bool TryReadMoveTarget(JsonElement payload, out int x, out int y)
        {
            x = 0;
            y = 0;
            return payload.ValueKind == JsonValueKind.Object &&
                   payload.TryGetProperty("target", out JsonElement target) &&
                   target.ValueKind == JsonValueKind.Object &&
                   target.TryGetProperty("x", out JsonElement xElement) &&
                   xElement.TryGetInt32(out x) &&
                   target.TryGetProperty("y", out JsonElement yElement) &&
                   yElement.TryGetInt32(out y);
        }

        // Boire : la cible cognitive est la case de contact, le bloc à viser est le
        // bloc d'eau lui-même (adjacence à distance 1 côté PRISM).
        PrismBlockPosition? MapDrinkSource(GoalTarget target) =>
            resourceSites.TrySource(target.Label, out PrismBlockPosition source) ? source : null;

        // Inventaire porté, en identifiants de contenu (SYNE-223) : la cognition
        // raisonne sur « log », « plank », « stone_pickaxe », pas sur des indices
        // d'un registre qu'elle ne connaît pas.
        IReadOnlyDictionary<string, int> CarriedKeys(ulong agentId) =>
            carriedByKey.TryGetValue(agentId, out IReadOnlyDictionary<string, int>? known) ? known : emptyCarried;

        static string DescribeCarried(IReadOnlyDictionary<string, int> carried) =>
            carried.Count == 0
                ? "-"
                : string.Join(
                    ";",
                    carried
                        .Where(pair => pair.Value > 0)
                        .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                        .Select(pair => string.Concat(
                            pair.Key,
                            ":",
                            pair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))));

        // Case libre pour poser une station. L'agent ne connaît pas la géométrie
        // du monde : on lui rend ce qu'il sait vraiment — les cases qu'il vient
        // d'occuper (donc libres à sa hauteur) et, à défaut, les quatre voisines
        // dans un ordre fixe. Un refus `block_occupied` blackliste la case et le
        // réessai suivant en propose une autre.
        PrismBlockPosition? ChoosePlacementCell(ulong agentId)
        {
            if (!selfFeet.TryGetValue(agentId, out PrismBlockPosition feet))
            {
                return null;
            }

            placementBlacklist.TryGetValue(agentId, out HashSet<PrismBlockPosition>? blacklist);
            if (recentCells.TryGetValue(agentId, out List<PrismBlockPosition>? cells))
            {
                for (int index = cells.Count - 1; index >= 0; index--)
                {
                    PrismBlockPosition candidate = cells[index];
                    if (candidate.Z != feet.Z || candidate == feet)
                    {
                        continue;
                    }

                    int distance = Math.Abs(candidate.X - feet.X) + Math.Abs(candidate.Y - feet.Y);
                    if (distance == 1 && blacklist?.Contains(candidate) != true)
                    {
                        return candidate;
                    }
                }
            }

            (int Dx, int Dy)[] neighbours = [(1, 0), (0, 1), (-1, 0), (0, -1)];
            foreach ((int dx, int dy) in neighbours)
            {
                var candidate = new PrismBlockPosition(feet.X + dx, feet.Y + dy, feet.Z);
                if (blacklist?.Contains(candidate) != true)
                {
                    return candidate;
                }
            }

            return null;
        }


        // Prospection (SYNE-223) : une récolte refusée `source_not_found` dit « je
        // ne perçois aucune source ». L'agent se rend alors au gisement connu le
        // plus proche de cette matière — une direction qu'il sait atteindre, pas
        // une matière devinée. Arrivé à portée, il laisse la récolte reprendre.
        // REV-121 : la destination d'une prospection ne change pas tant que le
        // trajet est en cours. Recalculer « le plus proche » à chaque tour faisait
        // changer de gisement en marchant (mesure : agent 8, étape 3/10, cibles
        // 15,103,35 puis 5,140,57 puis 5,145,57), donc l'agent n'arrivait jamais.
        // Même loi que l'attente (REV-117) : une destination en vol est honorée.
        var pinnedSearch = new Dictionary<(ulong AgentId, string Item), PrismBlockPosition>();

        // REV-133 : connaissance d'atteignabilité (REV-131) appliquée au choix de source.
        // Sans connaissance fournie, aucune case n'est exclue (comportement d'avant).
        bool CellReachable(ulong agentId, PrismBlockPosition cell)
        {
            if (loop?.Cognition.Reachability is not { } reachability ||
                !selfFeet.TryGetValue(agentId, out PrismBlockPosition from))
            {
                return true;
            }

            return reachability.CanReach(from.X, from.Y, cell.X, cell.Y);
        }

        bool TryMapSearchCommand(long tick, ulong agentId, string item, out CommandEnvelope? command)
        {
            command = null;
            if (!gatherKinds.TryGetValue(item, out ResourceKind kind) ||
                !selfFeet.TryGetValue(agentId, out PrismBlockPosition feet))
            {
                return false;
            }

            if (!pinnedSearch.TryGetValue((agentId, item), out PrismBlockPosition approach))
            {
                if (!resourceSites.TryNearestForItem(
                        item, kind, feet.X, feet.Y, out approach,
                        reject: cell => !CellReachable(agentId, cell)))
                {
                    return false;
                }

                pinnedSearch[(agentId, item)] = approach;
            }

            if (Math.Abs(approach.X - feet.X) + Math.Abs(approach.Y - feet.Y) <= 1)
            {
                return false;
            }

            command = new CommandEnvelope(
                ProtocolVersion.Current.ToString(),
                tick,
                string.Concat(
                    "syne:",
                    tick.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ":",
                    agentId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ":prospect-",
                    item),
                agentId,
                "Aller",
                JsonSerializer.SerializeToElement(
                    // REV-43 : l'altitude de la case d'approche est connue et doit partir
                    // avec la commande. La forcer à 0 envoyait l'agent au-dessus d'un
                    // gisement enterré, où il ne perçoit rien.
                    new { target = new { x = approach.X, y = approach.Y, z = approach.Z } },
                    ProtocolJson.Options));
            return true;
        }

        // Indice de prélèvement (REV-43) : le gisement connu le plus proche de la
        // matière demandée. Le plan le transporte jusqu'à `ObtenirObjet`, sinon
        // l'hôte ne peut viser qu'une source déjà perçue.
        //
        // REV-43 (11 décembre 2026) : la case d'approche qui vient d'échouer pour CET agent est
        // écartée pendant `ApproachCooldownTicks`, puis revient. C'est une mémoire par agent et
        // par case, jamais une exclusion globale : écarter la case occupée pour tout le monde a
        // déjà coûté la moitié du bois (85 → 45) au commit 72bde68.
        // REV-61 : croyances d'occupation d'une cible, par agent, reconstruites au plus une fois
        // par tick. Aucun état caché : on relit le magasin de croyances et l'âge du fait.
        var claimCache = new Dictionary<(ulong AgentId, long Tick), Dictionary<(int X, int Y, int Z), long>>();

        Dictionary<(int X, int Y, int Z), long> ClaimsFor(ulong agentId, long tick)
        {
            if (claimCache.TryGetValue((agentId, tick), out var cached))
            {
                return cached;
            }

            var claims = new Dictionary<(int X, int Y, int Z), long>();
            if (loop is not null && loop.Cognition.HasMind(agentId))
            {
                MindState mind = loop.Cognition.MindOf(agentId);
                foreach (Belief belief in mind.Beliefs.AllInPlace)
                {
                    if (!string.Equals(
                            belief.Fact.Predicate,
                            KnowledgeBuilder.AgentActivityPredicate,
                            StringComparison.Ordinal) ||
                        belief.IsExpired((ulong)tick) ||
                        !ContentionCost.TryParseTarget(belief.Fact.Value, out int x, out int y, out int z))
                    {
                        continue;
                    }

                    long age = tick >= (long)belief.UpdatedTick ? tick - (long)belief.UpdatedTick : 0L;
                    if (!claims.TryGetValue((x, y, z), out long known) || age < known)
                    {
                        claims[(x, y, z)] = age;
                    }
                }
            }

            if (claimCache.Count > 4096)
            {
                claimCache.Clear();
            }

            claimCache[(agentId, tick)] = claims;
            return claims;
        }

        PrismBlockPosition? HintFor(ulong agentId, string item, long tick)
        {
            if (!gatherKinds.TryGetValue(item, out ResourceKind kind) ||
                !selfFeet.TryGetValue(agentId, out PrismBlockPosition feet))
            {
                return null;
            }

            // REV-61 : coût attendu de la contention, en distance équivalente. C'est une entrée
            // du score de chaque cible, jamais une condition écrite : si la cible occupée reste
            // la meilleure, elle gagne et l'agent attend — c'est une décision, pas un bug.
            var claims = ClaimsFor(agentId, tick);
            // Deux cases portent la contention d'un gisement : le bloc lui-même (un mineur le
            // vise) et sa case d'approche (un agent y va ou s'y tient pour travailler). L'âge
            // retenu est celui de la croyance la plus fraîche des deux.
            long? SiteOccupationAge(PrismResourceSites.Site site)
            {
                long? block = claims.TryGetValue((site.Block.X, site.Block.Y, site.Block.Z), out long blockAge)
                    ? blockAge
                    : null;
                long? approach = claims.TryGetValue((site.Approach.X, site.Approach.Y, site.Approach.Z), out long approachAge)
                    ? approachAge
                    : null;
                if (block is null)
                {
                    return approach;
                }

                return approach is null ? block : Math.Min(block.Value, approach.Value);
            }

            long Penalty(PrismResourceSites.Site site) =>
                SiteOccupationAge(site) is { } age
                    ? ContentionCost.Score(0, ContentionCost.WeightPermille(age))
                    : 0L;

            if (!resourceSites.TryNearestForItem(
                    item,
                    kind,
                    feet.X,
                    feet.Y,
                    out PrismBlockPosition approach,
                    cell => !IsOnCooldown(agentId, cell, tick),
                    Penalty,
                    cell => !CellReachable(agentId, cell)))
            {
                return null;
            }

            return approach;
        }

        // Write-back BDI → PRISM (P9) : chaque décision traduisible devient une
        // commande du tick. Une commande n'est re-émise que si sa cible change, ou
        // toutes les `PrismCommandRefreshTicks` — sinon PRISM repaie un A* par agent
        // et par tick pour réordonner un trajet identique.
        // Une entrée par (agent, kind) : trois émetteurs (BDI, recherche et étapes de
        // production) partagent le write-back. Une seule entrée par agent laissait un
        // `prospect-*` écraser l'`Aller` mémorisé, qui repartait alors chaque tick
        // (constat REV-77 : deux `action_started` pour la même commande à 520 et 521).
        var lastCommands = new Dictionary<(ulong AgentId, string Kind), (string Payload, long Tick)>();

        // Une macro est finie sur `action_failed` ou sur `action_completed` dont le résultat
        // porte `completed: true` — pas sur l'accusé de réception (`started: true`).
        static bool IsMacroFinished(Prism.Contracts.EventEnvelope envelope)
        {
            if (string.Equals(envelope.Kind, "action_failed", StringComparison.Ordinal))
            {
                return true;
            }

            if (!string.Equals(envelope.Kind, "action_completed", StringComparison.Ordinal) ||
                envelope.Payload.ValueKind != JsonValueKind.Object ||
                !envelope.Payload.TryGetProperty("result", out JsonElement result) ||
                result.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (result.TryGetProperty("completed", out JsonElement completed) &&
                completed.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            // Action instantanée (Consommer) : l'hôte publie un seul action_completed
            // sans `started` ni `completed`. Un accusé de macro porte `started: true`
            // et n'est donc pas une fin.
            return !result.TryGetProperty("started", out JsonElement started) ||
                   started.ValueKind != JsonValueKind.True;
        }
        // Macro-action en vol par agent (REV-77) : une acquisition dure des dizaines de
        // ticks ; la réémettre pendant ce temps ne fait que la faire refuser
        // (`action_already_active`). On la réémet quand PRISM a publié son issue.
        // La cible crue est portée avec la commande : un refus `source_not_found`
        // retire cette croyance (révision négative, AGENT_INTERFACE §5).
        var pendingMacro = new Dictionary<ulong, (string CommandId, string? Label, PrismBlockPosition? Hint)>();
        // Une seule marche en vol par agent (REV-82). La réémission d'un `Aller` toutes
        // les 30 ticks (fenêtre de dédoublonnage) créait une nouvelle commande qui
        // remplaçait l'ordre de déplacement avant son avance : sur la graine 7, agent 2
        // est resté à la case (51, 33) du tick 900 à la fin, avec 60 `Aller` acceptés
        // et jamais clos, 940 `Aller` émis pour 398 arrivées. L'agent ne bouge plus, donc
        // il ne boit plus et ne mange plus — paralysie du moteur, pas choix de l'agent.
        var pendingMove = new Dictionary<ulong, (string CommandId, long IssuedTick, string Payload)>();
        // Consommations en vol (REV-76) : la satisfaction d'un `Consommer` exécuté par
        // PRISM s'applique quand l'hôte publie `action_completed` pour cette commande.
        var pendingConsumption = new Dictionary<string, (ulong AgentId, DesireKind Kind)>(StringComparer.Ordinal);
        // Sonde de consommation (REV-93 § 16, lecture seule) : contexte de la commande
        // émettrice, rempli seulement si `LIVEX_CONSUMPTION_PROBE` est présent.
        var probeConsumptionContexts = ConsumptionProbe.IsEnabled
            ? new Dictionary<string, (string Kind, string Chosen, string State, string? Label, string? TargetType)>(
                StringComparer.Ordinal)
            : null;
        // Inventaire observé par agent (étape 3b) : la seule source honnête de « ce
        // que je porte » en mode couplé, puisque l'inventaire local n'est pas autoritaire.
        var carriedItems = new Dictionary<ulong, IReadOnlyList<ushort>>();
        var decisionsByKind = new Dictionary<DesireKind, int>();
        int decisionsSeen = 0;
        int decisionsWithTarget = 0;
        int commandsSent = 0;
        int commandsSuppressed = 0;
        // Où le silence apparaît (REV-116), compté par porte de sortie : une
        // décision gagnante qui n'émet rien doit être attribuée à une cause.
        int dropNoCommand = 0;
        int dropPendingMacro = 0;
        int dropPendingMove = 0;
        int honoredInFlight = 0;
        int moveInterrupted = 0;
        // Causes groupées du silence « aucune commande » (REV-118).
        var noCommandCauses = new Dictionary<string, int>(StringComparer.Ordinal);
        int dropStanding = 0;
        int dropDedup = 0;
        // Capacité de portage du pack : la quantité qu'une acquisition cherche à ramener
        // (REV-79). Sans pack lisible, un objet, comme avant.
        int carrySlots = PrismContentMaterials.LoadCarrySlots(cli.PrismContentDir);
        var commandOutcomes = new Dictionary<string, int>(StringComparer.Ordinal);

        // Mémoire des refus durables : une cible que PRISM vient de déclarer
        // inatteignable n'est pas redemandée à chaque fenêtre de rafraîchissement.
        var failureMemory = new PrismCommandFailureMemory();

        // REV-94 : empreintes des commandes refusees en `invalid_payload` deja
        // journalisees. Une fois par forme suffit : c'est un defaut de SYNE, il se
        // repete a l'identique et noierait le journal.
        var loggedInvalidPayloads = new HashSet<string>(StringComparer.Ordinal);

        // REV-95 : commandes d'acquisition de graine en vol, indexees par leur
        // `commandId` : agent et inventaire cru au dispatch. La trace stderr
        // correspondante est opt-in (PRISM_DEBUG_SEED=1).
        bool seedTrace = Environment.GetEnvironmentVariable("PRISM_DEBUG_SEED") == "1";
        var seedProbes = new Dictionary<string, (ulong Agent, string Carried)>(StringComparer.Ordinal);

        // REV-96 : agents dont l'incohérence d'inventaire a déjà été dite.
        var inventoryViewsReported = new HashSet<ulong>();
        bool seedCatalogReported = false;

        // Mémoire d'échec PAR AGENT et PAR CASE d'approche (REV-43, 11 décembre 2026) : la case
        // qui vient de refuser une récolte pour cet agent est écartée de son indice le temps
        // qu'il tente ailleurs, puis elle redevient disponible.
        //
        // Durée : 120 ticks. Justification mesurée le 11 décembre 2026 — la macro productive la
        // plus longue du profil minimal dure 81 ticks, donc 120 laisse à l'agent le temps d'un
        // aller-retour et d'une prise sur une autre case. Ce n'est ni une exclusion définitive
        // ni une exclusion globale.
        const long ApproachCooldownTicks = 120;
        var approachCooldown = new Dictionary<ulong, Dictionary<(int X, int Y, int Z), long>>();

        bool IsOnCooldown(ulong agentId, PrismBlockPosition cell, long tick) =>
            approachCooldown.TryGetValue(agentId, out var cells) &&
            cells.TryGetValue((cell.X, cell.Y, cell.Z), out long until) &&
            tick < until;

        void NoteApproachFailure(ulong agentId, PrismBlockPosition cell, long tick)
        {
            if (!approachCooldown.TryGetValue(agentId, out var cells))
            {
                cells = [];
                approachCooldown[agentId] = cells;
            }

            cells[(cell.X, cell.Y, cell.Z)] = tick + ApproachCooldownTicks;
        }

        // État du pont couplé sauvegardé avec le checkpoint (REV-12) : sans lui,
        // une reprise redemande les commandes en vol et diverge du run continu.
        CoupledBridgeSnapshot CaptureBridgeState()
        {
            var snapshot = new CoupledBridgeSnapshot { Schema = 1 };
            snapshot.CarriedByKey = carriedByKey
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgeCarriedKeys
                {
                    AgentId = pair.Key,
                    Entries = pair.Value
                        .OrderBy(static entry => entry.Key, StringComparer.Ordinal)
                        .Select(static entry => new BridgeCarriedKeyEntry
                        {
                            Item = entry.Key,
                            Quantity = entry.Value,
                        })
                        .ToList(),
                })
                .ToList();
            snapshot.CarriedItems = carriedItems
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgeCarriedItems
                {
                    AgentId = pair.Key,
                    ItemTypeIds = pair.Value.ToList(),
                })
                .ToList();
            snapshot.SelfFeet = selfFeet
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgeAgentCell
                {
                    AgentId = pair.Key,
                    Cell = CoupledBridgeMapping.ToCell(pair.Value),
                })
                .ToList();
            snapshot.RecentCells = recentCells
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgeAgentCells
                {
                    AgentId = pair.Key,
                    Cells = pair.Value.Select(CoupledBridgeMapping.ToCell).ToList(),
                })
                .ToList();
            snapshot.StationCells = stationCells
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgeAgentCell
                {
                    AgentId = pair.Key,
                    Cell = CoupledBridgeMapping.ToCell(pair.Value),
                })
                .ToList();
            snapshot.PlacementBlacklist = placementBlacklist
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgePlacementBlacklist
                {
                    AgentId = pair.Key,
                    Cells = pair.Value.OrderBy(static cell => cell.X)
                        .ThenBy(static cell => cell.Y)
                        .ThenBy(static cell => cell.Z)
                        .Select(CoupledBridgeMapping.ToCell)
                        .ToList(),
                })
                .ToList();
            snapshot.PendingProduction = pendingProduction
                .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
                .Select(static pair => new BridgePendingProduction
                {
                    CommandId = pair.Key,
                    AgentId = pair.Value.AgentId,
                    Command = CoupledBridgeMapping.ToCommand(pair.Value.Command),
                    Cell = CoupledBridgeMapping.ToCell(pair.Value.Cell),
                })
                .ToList();
            snapshot.ExchangeCommandsInFlight = exchangeCommandsInFlight
                .OrderBy(static id => id, StringComparer.Ordinal)
                .ToList();
            snapshot.PinnedSearch = pinnedSearch
                .OrderBy(static pair => pair.Key.AgentId)
                .ThenBy(static pair => pair.Key.Item, StringComparer.Ordinal)
                .Select(static pair => new BridgePinnedSearch
                {
                    AgentId = pair.Key.AgentId,
                    Item = pair.Key.Item,
                    Cell = CoupledBridgeMapping.ToCell(pair.Value),
                })
                .ToList();
            snapshot.LastCommands = lastCommands
                .OrderBy(static pair => pair.Key.AgentId)
                .ThenBy(static pair => pair.Key.Kind, StringComparer.Ordinal)
                .Select(static pair => new BridgeLastCommand
                {
                    AgentId = pair.Key.AgentId,
                    Kind = pair.Key.Kind,
                    Payload = pair.Value.Payload,
                    Tick = pair.Value.Tick,
                })
                .ToList();
            snapshot.PendingMacro = pendingMacro
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgePendingMacro
                {
                    AgentId = pair.Key,
                    CommandId = pair.Value.CommandId,
                    Label = pair.Value.Label,
                    Hint = pair.Value.Hint is { } hint ? CoupledBridgeMapping.ToCell(hint) : null,
                })
                .ToList();
            snapshot.PendingMove = pendingMove
                .OrderBy(static pair => pair.Key)
                .Select(static pair => new BridgePendingMove
                {
                    AgentId = pair.Key,
                    CommandId = pair.Value.CommandId,
                    IssuedTick = pair.Value.IssuedTick,
                    Payload = pair.Value.Payload,
                })
                .ToList();
            snapshot.PendingConsumption = pendingConsumption
                .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
                .Select(static pair => new BridgePendingConsumption
                {
                    CommandId = pair.Key,
                    AgentId = pair.Value.AgentId,
                    Kind = (int)pair.Value.Kind,
                })
                .ToList();
            snapshot.FailureMemory = failureMemory.CaptureState();
            snapshot.ApproachCooldown = approachCooldown
                .OrderBy(static pair => pair.Key)
                .SelectMany(static pair => pair.Value
                    .OrderBy(static cell => cell.Key.X)
                    .ThenBy(static cell => cell.Key.Y)
                    .ThenBy(static cell => cell.Key.Z)
                    .Select(cell => new BridgeApproachCooldown
                    {
                        AgentId = pair.Key,
                        Cell = new BridgeCell { X = cell.Key.X, Y = cell.Key.Y, Z = cell.Key.Z },
                        UntilTick = cell.Value,
                    }))
                .ToList();
            snapshot.SeedProbes = seedProbes
                .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
                .Select(static pair => new BridgeSeedProbe
                {
                    CommandId = pair.Key,
                    AgentId = pair.Value.Agent,
                    Carried = pair.Value.Carried,
                })
                .ToList();
            snapshot.Production = production?.CaptureState();
            return snapshot;
        }

        void RestoreBridgeState(CoupledBridgeSnapshot snapshot)
        {
            if (snapshot.Schema != 1)
            {
                throw new InvalidDataException(
                    $"État de pont restauré de schéma {snapshot.Schema} inconnu (attendu : 1).");
            }

            carriedByKey.Clear();
            foreach (BridgeCarriedKeys entry in snapshot.CarriedByKey)
            {
                carriedByKey[entry.AgentId] = entry.Entries.ToDictionary(
                    static item => item.Item,
                    static item => item.Quantity,
                    StringComparer.Ordinal);
            }

            carriedItems.Clear();
            foreach (BridgeCarriedItems entry in snapshot.CarriedItems)
            {
                carriedItems[entry.AgentId] = entry.ItemTypeIds.ToList();
            }

            selfFeet.Clear();
            foreach (BridgeAgentCell entry in snapshot.SelfFeet)
            {
                selfFeet[entry.AgentId] = CoupledBridgeMapping.FromCell(entry.Cell);
            }

            recentCells.Clear();
            foreach (BridgeAgentCells entry in snapshot.RecentCells)
            {
                recentCells[entry.AgentId] = entry.Cells.Select(CoupledBridgeMapping.FromCell).ToList();
            }

            stationCells.Clear();
            foreach (BridgeAgentCell entry in snapshot.StationCells)
            {
                stationCells[entry.AgentId] = CoupledBridgeMapping.FromCell(entry.Cell);
            }

            placementBlacklist.Clear();
            foreach (BridgePlacementBlacklist entry in snapshot.PlacementBlacklist)
            {
                placementBlacklist[entry.AgentId] = entry.Cells
                    .Select(CoupledBridgeMapping.FromCell)
                    .ToHashSet();
            }

            pendingProduction.Clear();
            foreach (BridgePendingProduction entry in snapshot.PendingProduction)
            {
                pendingProduction[entry.CommandId] = (
                    entry.AgentId,
                    CoupledBridgeMapping.FromCommand(entry.Command),
                    CoupledBridgeMapping.FromCell(entry.Cell));
            }

            exchangeCommandsInFlight.Clear();
            foreach (string id in snapshot.ExchangeCommandsInFlight)
            {
                exchangeCommandsInFlight.Add(id);
            }

            pinnedSearch.Clear();
            foreach (BridgePinnedSearch entry in snapshot.PinnedSearch)
            {
                pinnedSearch[(entry.AgentId, entry.Item)] = CoupledBridgeMapping.FromCell(entry.Cell);
            }

            lastCommands.Clear();
            foreach (BridgeLastCommand entry in snapshot.LastCommands)
            {
                lastCommands[(entry.AgentId, entry.Kind)] = (entry.Payload, entry.Tick);
            }

            pendingMacro.Clear();
            foreach (BridgePendingMacro entry in snapshot.PendingMacro)
            {
                pendingMacro[entry.AgentId] = (
                    entry.CommandId,
                    entry.Label,
                    entry.Hint is { } hint ? CoupledBridgeMapping.FromCell(hint) : null);
            }

            pendingMove.Clear();
            foreach (BridgePendingMove entry in snapshot.PendingMove)
            {
                pendingMove[entry.AgentId] = (entry.CommandId, entry.IssuedTick, entry.Payload);
            }

            pendingConsumption.Clear();
            probeConsumptionContexts?.Clear();
            foreach (BridgePendingConsumption entry in snapshot.PendingConsumption)
            {
                pendingConsumption[entry.CommandId] = (entry.AgentId, (DesireKind)entry.Kind);
            }

            failureMemory.RestoreState(snapshot.FailureMemory ?? new FailureMemoryState());

            approachCooldown.Clear();
            foreach (BridgeApproachCooldown entry in snapshot.ApproachCooldown)
            {
                if (!approachCooldown.TryGetValue(entry.AgentId, out var cells))
                {
                    cells = [];
                    approachCooldown[entry.AgentId] = cells;
                }

                cells[(entry.Cell.X, entry.Cell.Y, entry.Cell.Z)] = entry.UntilTick;
            }

            seedProbes.Clear();
            foreach (BridgeSeedProbe entry in snapshot.SeedProbes)
            {
                seedProbes[entry.CommandId] = (entry.AgentId, entry.Carried);
            }

            if (production is not null)
            {
                production.RestoreState(snapshot.Production ?? new ProductionExecutiveState());
            }
        }

        if (cli.PrismStandby)
        {
            controlServer?.MarkReady();
            System.Console.WriteLine("SYNE — pile chargée, en attente du démarrage demandé par le viewer...");
            try
            {
                await WaitForHostRunningAsync(client, shutdown.Token);
            }
            catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
            {
                System.Console.WriteLine("SYNE couplé : arrêt propre avant démarrage du run.");
                return 0;
            }
            System.Console.WriteLine("SYNE — démarrage demandé : pilotage du run.");
        }

        if (restoredCheckpointLoad is { Checkpoint.BridgeState: { } restoredBridgeState })
        {
            RestoreBridgeState(restoredBridgeState);
            // Aligne le monde SYNE sur les positions du dernier tick achevé avant
            // la première décision reprise (le snapshot cognitif ne porte pas le monde).
            synchronizer?.Apply(restoredPreviousObservations);
        }

        // Observabilité (REV-02, décision P4) : un run couplé publie son flux SYNE —
        // instantanés, décisions, messages et groupes — pour qu'ECHOS puisse le lire.
        // L'émetteur ne touche pas l'état simulé (lecture et sérialisation ; seuls les
        // tampons de changement, réservés à l'observabilité, sont vidés). Il est appelé
        // par `EmitCurrentTickAsync` et jamais par `RunAsync`, qui avancerait la
        // simulation d'un tick et changerait la trajectoire.
        Observability.ObservabilityServer? coupledObservability = null;
        Observability.ObservabilityTickEmitter? coupledEmitter = null;
        if (loop is not null)
        {
            try
            {
                coupledObservability = new Observability.ObservabilityServer(
                    cli.ObservePort ?? Observability.ObservabilityServer.DefaultPort);
                coupledObservability.Start();
                System.Console.WriteLine(
                    $"SYNE — observabilité couplée : ws://127.0.0.1:{coupledObservability.Port}/");
            }
            catch (Exception exception) when (exception is System.Net.HttpListenerException or InvalidOperationException)
            {
                // L'observabilité est un service rendu, jamais une condition du run :
                // un port occupé est signalé et le couplage continue sans elle.
                coupledObservability = null;
                System.Console.Error.WriteLine(
                    $"SYNE couplé : observabilité indisponible : {exception.Message}");
            }

            Observability.IObservabilitySink? coupledSink = coupledObservability;
            if (coupledObservability is not null && coupledStream is not null)
            {
                coupledSink = new Observability.CompositeObservabilitySink(coupledObservability, coupledStream);
            }
            else if (coupledSink is null && coupledStream is not null)
            {
                coupledSink = coupledStream;
            }

            if (coupledSink is not null)
            {
                coupledEmitter = new Observability.ObservabilityTickEmitter(
                    loop,
                    loop.Options.Random.Seed,
                    coupledSink,
                    cli.RunId);
                // REV-46 : la trace des engagements de production est branchée sur
                // l'émetteur — lecture seule, l'exécutif n'est pas modifié.
                if (production is { } engagementSource)
                {
                    coupledEmitter.AttachProductionEngagements(engagementSource);
                }
                if (coupledStream is not null)
                {
                    System.Console.WriteLine(
                        $"SYNE — flux couplé exporté : {coupledStream.Path}");
                }
            }
        }

        async Task EmitCoupledTickAsync(long tick, CancellationToken cancellationToken)
        {
            // Le tick du run est celui de PRISM, pas une horloge locale : le mode
            // couplé n'appelle pas `AdvanceOneTick`. Sans alignement, snapshots,
            // décisions, saisons et territoires restaient horodatés au tick 0.
            loop?.SetCoupledTick((ulong)tick);

            // REV-44 : les appartenances de territoire se calculent en fin de tick
            // couplé, comme en boucle locale (`AdvanceOneTick`). Le mode couplé ne
            // passe pas par `AdvanceOneTick`, donc sans cet appel le suivi restait
            // mort. L'appel ne dépend pas du flux d'observabilité.
            loop?.TrackCoupledObservations();
            if (ConsumptionProbe.IsEnabled)
            {
                ConsumptionProbe.FlushTick(
                    tick,
                    agentId => carriedByKey.TryGetValue(agentId, out IReadOnlyDictionary<string, int>? inventory) &&
                               inventory.TryGetValue("flatbread", out int quantity)
                        ? quantity
                        : 0);
            }

            if (coupledEmitter is not null)
            {
                await coupledEmitter.EmitCurrentTickAsync().ConfigureAwait(false);
            }
        }

        var runner = new PrismCoupledRunner(
            (request, ct) => StepWhenRunningAsync(client, request, ct),
            decide: (tick, observed) =>
            {
                var commands = new List<CommandEnvelope>();
                if (incarnation is not null && tick == startTick)
                {
                    commands.AddRange(PrismIncarnation.Build(tick, incarnation));
                    return commands;
                }

                // Aucune observation reçue : l'agent n'a rien perçu, il n'y a rien à
                // décider (le premier tick d'un run sert à incarner).
                if (loop is null || observed.Count == 0)
                {
                    return commands;
                }

                // Copie locale non nulle : la sonde REV-61 relit les croyances via des
                // fonctions locales, ce qui efface l'affinage nullable sur `loop`.
                SimulationLoop liveLoop = loop;
                IReadOnlyList<DecisionRecord> decisions = liveLoop.Cognition.StepCoupled(
                    (ulong)tick,
                    itemCatalog.ExchangeProfiles);
                decisionsSeen += decisions.Count;
                // REV-121 : un plan dont la commande ne revient pas meurt sans le dire.
                production?.TraceStalls(tick);
                // REV-124 : qui, du desir ou de la fenetre, coupe la relance d'un plan
                // qui attend une matiere. Lecture seule.
                var produceSeen = new HashSet<ulong>();
                var chosenByAgent = new Dictionary<ulong, DesireKind>();
                foreach (ExchangeSettlement settlement in loop.Cognition.PendingExchangeSettlements)
                {
                    if (exchangeCommandsInFlight.Contains(settlement.Offer.OfferId))
                    {
                        continue;
                    }

                    CommandEnvelope? exchangeCommand = PrismExchangeCommandMapper.Map(tick, settlement, itemCatalog);
                    if (exchangeCommand is null)
                    {
                        System.Console.Error.WriteLine(
                            $"SYNE — règlement d'échange {settlement.Offer.OfferId} impossible : objet absent du catalogue PRISM.");
                        continue;
                    }

                    exchangeCommandsInFlight.Add(settlement.Offer.OfferId);
                    commands.Add(exchangeCommand);
                    commandsSent++;
                }

                foreach (DecisionRecord decision in decisions)
                {
                    if (decision.Chosen == DesireKind.Trade && decision.Target is { TargetType: "entity" } tradeTarget)
                    {
                        liveLoop.Cognition.TryCreateTradeOffer(decision, tradeTarget.TargetId);
                    }

                    chosenByAgent[decision.EntityId] = decision.Chosen;
                    decisionsByKind[decision.Chosen] = decisionsByKind.GetValueOrDefault(decision.Chosen) + 1;
                    if (decision.Target is not null)
                    {
                        decisionsWithTarget++;
                    }

                    // REV-96 : une fois, au premier tour, on dit si le catalogue
                    // du pack sait nommer la graine. Sans elle, aucune demande ne
                    // part et l'on ne saurait pas si c'est le pont ou le monde.
                    if (seedTrace && !seedCatalogReported)
                    {
                        seedCatalogReported = true;
                        System.Console.Error.WriteLine(
                            "SYNE - graine : catalogue " +
                            (itemCatalog.TryGetId(
                                Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey,
                                out ushort seedCatalogId)
                                ? $"id={seedCatalogId}"
                                : "objet inconnu") +
                            $" hasFood={itemCatalog.HasFood}");
                    }

                    PrismCommandVocabulary? decisionVocabulary = itemCatalog.HasFood
                        ? new PrismCommandVocabulary(itemCatalog, carriedItems.GetValueOrDefault(decision.EntityId))
                        : null;

                    // Production (SYNE-223) : le désir porte un OBJET ; l'exécutif
                    // choisit l'étape suivante du plan de recettes (prélever,
                    // fabriquer, poser) et le pont la traduit. Ce chemin n'est pas
                    // soumis au rafraîchissement : une macro-action dure des
                    // dizaines de ticks et l'exécutif n'émet rien tant qu'elle est
                    // en vol.
                    if (decision.Chosen == DesireKind.Produce)
                    {
                        if (production is null || string.IsNullOrWhiteSpace(decision.Target?.Label))
                        {
                            continue;
                        }

                        string goal = decision.Target!.Value.Label;

                        // Matière manquante : aller la chercher prime sur un
                        // réessai qui ne peut pas aboutir depuis la même case.
                        produceSeen.Add(decision.EntityId);
                        bool searchArmed = production.TrySearch(decision.EntityId, tick, out string missingItem);
                        if (searchArmed &&
                            TryMapSearchCommand(tick, decision.EntityId, missingItem, out CommandEnvelope? searchCommand))
                        {
                            string searchPayload = searchCommand!.Payload.GetRawText();
                            if (lastCommands.TryGetValue(
                                    (searchCommand.AgentId, searchCommand.Kind),
                                    out var lastSearch) &&
                                string.Equals(lastSearch.Payload, searchPayload, StringComparison.Ordinal) &&
                                tick - lastSearch.Tick < PrismCommandRefreshTicks)
                            {
                                continue;
                            }

                            lastCommands[(searchCommand.AgentId, searchCommand.Kind)] = (
                                searchPayload,
                                tick);
                            if (productionTrace)
                            {
                                // REV-121 : où le plan envoie l'agent chercher sa matière.
                                System.Console.Error.WriteLine(
                                    $"[prod-search] tick {tick} agent {decision.EntityId} item {missingItem} " +
                                    $"aller={searchPayload} etape={production.CurrentStepIndex(decision.EntityId)}/{production.CurrentStepCount(decision.EntityId)}");
                            }

                            commands.Add(searchCommand);
                            commandsSent++;
                            continue;
                        }

                        if (productionTrace && production.CurrentStepIndex(decision.EntityId) >= 3 &&
                            !searchArmed)
                        {
                            System.Console.Error.WriteLine(
                                $"[relance] tick {tick} agent {decision.EntityId} goal {goal} " +
                                $"step {production.CurrentStepIndex(decision.EntityId)}/{production.CurrentStepCount(decision.EntityId)} " +
                                "produce=oui armed=non");
                        }

                        if (!production.TryNext(
                                decision.EntityId,
                                goal,
                                CarriedKeys(decision.EntityId),
                                tick,
                                out ProductionCommand productionCommand,
                                item => HintFor(decision.EntityId, item, tick),
                                selfFeet.TryGetValue(decision.EntityId, out PrismBlockPosition feetCell)
                                    ? feetCell
                                    : null))
                        {
                            continue;
                        }

                        PrismBlockPosition? cell = productionCommand switch
                        {
                            PlaceProductionCommand => ChoosePlacementCell(decision.EntityId),
                            CraftProductionCommand { StationItem: not null } =>
                                stationCells.TryGetValue(decision.EntityId, out PrismBlockPosition station) ? station : null,
                            _ => null,
                        };
                        bool needsCell = productionCommand is PlaceProductionCommand ||
                                         productionCommand is CraftProductionCommand { StationItem: not null };
                        if (needsCell && cell is null)
                        {
                            // REV-43 : la recette exige une station et l'agent n'en a pas
                            // posé. Refus explicite et tracé, jamais une suppression muette.
                            string expectedStation = productionCommand is PlaceProductionCommand place
                                ? place.StationItem
                                : ((CraftProductionCommand)productionCommand).StationItem!;
                            System.Console.Error.WriteLine(
                                $"[prod] tick {tick} agent {decision.EntityId} refused station_missing " +
                                $"station={expectedStation} step={production.CurrentStepIndex(decision.EntityId)}");
                            production.NoteStationMissing(decision.EntityId, tick);
                            continue;
                        }

                        int stepIndex = production.CurrentStepIndex(decision.EntityId);

                        // Trace de décomposition (REV-120) : ce que le pont déplie
                        // réellement, objectif et longueur du plan de production.
                        DecisionProbe.Record(
                            tick,
                            decision.EntityId,
                            "Produce",
                            goal,
                            string.Concat("steps=", production.CurrentStepCount(decision.EntityId)),
                            "production",
                            null);
                        string productionCommandId = PrismProductionCommandMapper.CommandId(
                            tick, decision.EntityId, stepIndex, productionCommand);
                        CommandEnvelope? productionEnvelope = PrismProductionCommandMapper.Map(
                            tick,
                            decision.EntityId,
                            productionCommandId,
                            productionCommand,
                            cell,
                            itemCatalog);
                        if (productionEnvelope is null)
                        {
                            continue;
                        }

                        // REV-46 : le tick d'émission entre dans la trace de l'engagement.
                        production.MarkIssued(decision.EntityId, productionCommandId, tick);
                        pendingProduction[productionCommandId] = (
                            decision.EntityId,
                            productionCommand,
                            cell ?? default);
                        if (productionTrace)
                        {
                            System.Console.Error.WriteLine(
                                $"[prod] tick {tick} agent {decision.EntityId} goal {goal} " +
                                $"step {stepIndex}/{production.CurrentStepCount(decision.EntityId)} " +
                                $"{productionCommand.GetType().Name} " +
                                $"carried={DescribeCarried(CarriedKeys(decision.EntityId))}");
                        }

                        commands.Add(productionEnvelope);
                        commandsSent++;
                        continue;
                    }

                    CommandEnvelope? command = PrismDecisionCommandMapper.MapOne(
                        tick,
                        decision,
                        MapApproachCell,
                        MapDrinkSource,
                        decisionVocabulary,
                        carrySlots);
                    if (command is null)
                    {
                        // Loi de l'émission (REV-116) : un désir qui gagne doit se
                        // traduire par quelque chose. Une décision sans commande ne
                        // reste pas immobile sur la même cible : la recherche est
                        // abandonnée, la délibération suivante choisit ailleurs.
                        // Uniforme : aucun nom de désir ici.
                        dropNoCommand++;

                        // Trace par décision (REV-118) : un total de silence ne dit pas
                        // sa cause. Causes groupées, aucune décision prise ici.
                        string cause = decision.Target is null
                            ? "sans_cible"
                            : decision.Missing || decision.State == DecisionState.None
                                ? "sans_decision"
                                : decision.Chosen == DesireKind.Eat
                                    ? "rien_a_manger"
                                    : "non_traduisible";
                        noCommandCauses[cause] = noCommandCauses.GetValueOrDefault(cause) + 1;
                        DecisionProbe.Record(
                            tick,
                            decision.EntityId,
                            decision.Chosen.ToString(),
                            decision.Target?.Label,
                            decision.Target?.TargetType,
                            "sans_commande",
                            cause);
                        loop?.Cognition.AbandonSearch(decision.EntityId, "no_command");
                        continue;
                    }

                    // REV-95 : sonde de l'acquisition de graine. On enregistre
                    // l'indice transmis ET l'inventaire cru au dispatch ; l'issue
                    // de l'hote sera jointe par `commandId`. Sans cette jointure,
                    // on ne sait pas ou la prise se perd.
                    if (seedTrace &&
                        command.Kind == "ObtenirObjet" &&
                        itemCatalog.TryGetId(
                            Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey,
                            out ushort seedProbeItem) &&
                        command.Payload.TryGetProperty("item", out JsonElement probeItemElement) &&
                        probeItemElement.TryGetInt32(out int probeItemId) &&
                        probeItemId == seedProbeItem)
                    {
                        string carriedNow = string.Join(",", carriedItems.GetValueOrDefault(command.AgentId) ?? []);
                        seedProbes[command.CommandId] = (command.AgentId, carriedNow);
                        System.Console.Error.WriteLine(
                            $"SYNE - graine demandee t={tick} agent={command.AgentId} " +
                            $"commandId={command.CommandId} payload={command.Payload.GetRawText()} " +
                            $"inventaire_cru=[{carriedNow}]");
                    }

                    DecisionProbe.Record(
                        tick,
                        command.AgentId,
                        decision.Chosen.ToString(),
                        decision.Target?.Label,
                        decision.Target?.TargetType,
                        "emuise",
                        null);

                    if (command.Kind == "ObtenirObjet" && pendingMacro.ContainsKey(command.AgentId))
                    {
                        dropPendingMacro++;
                        continue;
                    }

                    // Loi de l'attente (REV-117) : attendre un ordre en vol ne jette pas
                    // la décision. Si la décision vise **la même** destination, la marche
                    // en vol l'honore déjà : ce n'est pas un silence. Si elle vise une
                    // autre destination, la décision contraire **interrompt** la marche :
                    // le monde remplace l'ordre (une autorité de déplacement par agent).
                    if (command.Kind == "Aller" &&
                        pendingMove.TryGetValue(command.AgentId, out var inFlight) &&
                        tick - inFlight.IssuedTick < MoveOrderTimeoutTicks)
                    {
                        if (string.Equals(
                                inFlight.Payload,
                                command.Payload.GetRawText(),
                                StringComparison.Ordinal))
                        {
                            honoredInFlight++;
                            DecisionProbe.Record(
                                tick,
                                command.AgentId,
                                decision.Chosen.ToString(),
                                decision.Target?.Label,
                                decision.Target?.TargetType,
                                "honoree_en_vol",
                                null);
                            continue;
                        }

                        moveInterrupted++;
                    }

                    // Marche vers la case où l'agent se tient déjà (REV-83) : l'ordre
                    // ne déplace rien, se clôt au tick suivant et revient toutes les
                    // 30 ticks (graine 23 : 107 marches à `stepCount = 0` sur 289, dont
                    // 8 par tranche pour les agents 7 et 8). L'agent est **déjà**
                    // arrivé : la marche est un fait accompli, pas une commande à
                    // émettre. La case courante vient de l'observation (`selfFeet`),
                    // elle n'est ni devinée ni mémorisée par le pont.
                    if (command.Kind == "Aller" &&
                        selfFeet.TryGetValue(command.AgentId, out PrismBlockPosition standing) &&
                        TryReadMoveTarget(command.Payload, out int moveX, out int moveY) &&
                        moveX == standing.X && moveY == standing.Y)
                    {
                        dropStanding++;
                        DecisionProbe.Record(
                            tick,
                            command.AgentId,
                            decision.Chosen.ToString(),
                            decision.Target?.Label,
                            decision.Target?.TargetType,
                            "deja_sur_place",
                            null);
                        continue;
                    }

                    string payload = command.Payload.GetRawText();
                    if (command.Kind != "Consommer" &&
                        lastCommands.TryGetValue((command.AgentId, command.Kind), out var previous) &&
                        string.Equals(previous.Payload, payload, StringComparison.Ordinal) &&
                        tick - previous.Tick < PrismCommandRefreshTicks)
                    {
                        dropDedup++;
                        DecisionProbe.Record(
                            tick,
                            command.AgentId,
                            decision.Chosen.ToString(),
                            decision.Target?.Label,
                            decision.Target?.TargetType,
                            "dedoublonnee",
                            null);
                        continue;
                    }

                    if (failureMemory.IsSuppressed(command.AgentId, command.Kind, payload, tick))
                    {
                        commandsSuppressed++;
                        continue;
                    }

                    if (command.Kind != "Consommer")
                    {
                        lastCommands[(command.AgentId, command.Kind)] = (payload, tick);
                    }
                    if (command.Kind == "Aller")
                    {
                        pendingMove[command.AgentId] = (command.CommandId, tick, payload);
                    }

                    if (command.Kind == "ObtenirObjet")
                    {
                        pendingMacro[command.AgentId] = (
                            command.CommandId,
                            decision.Target?.Label,
                            decision.Target is { } aimedTarget ? MapApproachCell(aimedTarget.Position) : null);
                    }

                    if (PrismConsumptionGate.ShouldAwaitConsumption(command.Kind, decision.Chosen))
                    {
                        pendingConsumption[command.CommandId] = (command.AgentId, decision.Chosen);
                        if (probeConsumptionContexts is not null)
                        {
                            probeConsumptionContexts[command.CommandId] = (
                                command.Kind,
                                decision.Chosen.ToString(),
                                decision.State.ToString(),
                                decision.Target?.Label,
                                decision.Target?.TargetType);
                        }
                    }

                    commands.Add(command);
                    commandsSent++;
                }

                if (productionTrace)
                {
                    foreach (ProductionEngagementObservation engagement in production!.ObserveEngagements())
                    {
                        if (engagement.StepIndex < 3 || engagement.StepIndex >= engagement.StepCount ||
                            produceSeen.Contains(engagement.AgentId))
                        {
                            continue;
                        }

                        string chosen = chosenByAgent.TryGetValue(engagement.AgentId, out DesireKind desire)
                            ? desire.ToString()
                            : "aucun";
                        System.Console.Error.WriteLine(
                            $"[relance] tick {tick} agent {engagement.AgentId} goal {engagement.Goal} " +
                            $"step {engagement.StepIndex}/{engagement.StepCount} produce=non choisi={chosen}");
                    }
                }

                return commands;
            },
            onObservations: (agentId, obs, tick) =>
            {
                if (loop is not null && entitiesById is not null &&
                    entitiesById.TryGetValue(agentId, out Entity? entity))
                {
                    loop.Cognition.ApplyExternalObservations(entity, obs, (ulong)tick);
                }
            },
            saveCheckpointAsync: SaveCheckpointAsync,
            onEnvelope: (envelope, tick) =>
            {
                // Monde externe puis mémoire spatiale (SYNE-220 étape 2, SYNE-221) :
                // les deux lisent l'état du tick qui vient d'être reçu.
                synchronizer?.Apply(envelope);

                // Inventaire observé, en deux vues : les identifiants PRISM pour
                // le pont (manger), les noms de contenu pour la cognition
                // (planifier une recette). Une pile inconnue du catalogue est
                // ignorée : mieux vaut ne rien savoir que deviner un nom.
                IReadOnlyDictionary<ushort, int> prismCarried =
                    PrismObservationMapper.ToCarriedQuantities(envelope);
                carriedItems[envelope.AgentId] = prismCarried.Keys.Order().ToList();
                var keys = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach ((ushort itemTypeId, int quantity) in prismCarried)
                {
                    if (itemCatalog.TryGetKey(itemTypeId, out string key))
                    {
                        keys[key] = keys.GetValueOrDefault(key) + quantity;
                    }
                }

                carriedByKey[envelope.AgentId] = keys;

                // REV-96 : cohérence des deux vues du même inventaire. Elles
                // sortent du même `prismCarried` ; si elles divergent, c'est que
                // quelqu'un lit ailleurs. On le dit une fois par agent.
                if (itemCatalog.TryGetId(
                        Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey,
                        out ushort seedCoherenceId))
                {
                    bool byName = keys.ContainsKey(Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey);
                    bool byId = carriedItems[envelope.AgentId].Contains(seedCoherenceId);
                    if (byName != byId && inventoryViewsReported.Add(envelope.AgentId))
                    {
                        System.Console.Error.WriteLine(
                            $"SYNE - inventaire incoherent t={envelope.Tick} agent={envelope.AgentId} " +
                            $"par_nom={byName} par_id={byId} ids=[{string.Join(",", carriedItems[envelope.AgentId])}] " +
                            $"noms=[{string.Join(",", keys.Keys)}]");
                    }
                }

                // Une chaîne est accomplie quand l'objet final est <b>observé</b>
                // dans l'inventaire, pas seulement au prochain désir de
                // production : l'objet satisfait le désir, donc plus aucune
                // décision `Produce` ne suivrait et l'accomplissement passerait
                // inaperçu.
                production?.ObserveInventory(envelope.AgentId, keys);

                if (PrismWorldSynchronizer.TryReadSelfFeet(envelope.Self, out PrismBlockPosition feet))
                {
                    selfFeet[envelope.AgentId] = feet;
                    if (!recentCells.TryGetValue(envelope.AgentId, out List<PrismBlockPosition>? trail))
                    {
                        trail = [];
                        recentCells[envelope.AgentId] = trail;
                    }

                    if (trail.Count == 0 || trail[^1] != feet)
                    {
                        trail.Add(feet);
                        if (trail.Count > 12)
                        {
                            trail.RemoveAt(0);
                        }
                    }
                }

                if (loop is not null &&
                    entitiesById is not null &&
                    entitiesById.TryGetValue(envelope.AgentId, out Entity? observed))
                {
                    // Nourriture portée (REV-78) : la seule mesure honnête pour la
                    // règle « stock porté ». Le catalogue dit ce qui se mange ; une
                    // pile inconnue ne compte pas.
                    double carriedFood = 0.0;
                    foreach ((ushort itemTypeId, int quantity) in prismCarried)
                    {
                        if (itemCatalog.IsFood(itemTypeId))
                        {
                            carriedFood += quantity;
                        }
                    }

                    loop.Cognition.ApplyExternalInventory(observed, keys, carriedFood);
                    IReadOnlyList<Simulation.Core.Perception.SpatialChunkObservation> chunks =
                        PrismObservationMapper.ToSpatialChunks(envelope);
                    if (chunks.Count > 0)
                    {
                        loop.Cognition.ApplyExternalSpatialObservations(observed, chunks, (ulong)tick);
                    }
                }
            },
            resourceSites: resourceSites,
            itemCatalog: itemCatalog,
            // Agriculture (REV-92) : les matériaux labourables du pack, pour que le
            // sol perçu devienne une parcelle croyable. Vide sans contenu : aucun
            // fait de parcelle, aucune capacité agricole — dégradation explicite.
            tillableMaterials: PrismContentMaterials.LoadTillable(cli.PrismContentDir),
            // Graine (REV-93) : les matériaux qui rendent une graine selon le pack.
            // Vide sans contenu : l'agriculture reste sans entrée, sans erreur.
            seedMaterials: PrismContentMaterials.LoadSeedSources(
                cli.PrismContentDir,
                Simulation.Core.Cognition.AgriculturalDesires.SeedItemKey),
            onTickResult: result =>
            {
                // Issues de commandes publiées par PRISM : une commande refusée
                // (`invalid_payload`, `path_not_found`, `not_adjacent`…) doit se
                // voir. Sans ce compteur, le write-back paraît fonctionner alors
                // que PRISM n'exécute rien.
                foreach (EventEnvelope envelope in result.Events)
                {
                    if (envelope.Payload.ValueKind == JsonValueKind.Object &&
                        envelope.Payload.TryGetProperty("commandId", out JsonElement exchangeIdElement) &&
                        exchangeIdElement.ValueKind == JsonValueKind.String &&
                        exchangeIdElement.GetString() is { } exchangeCommandId &&
                        exchangeCommandId.StartsWith("syne:exchange:", StringComparison.Ordinal) &&
                        envelope.Kind is "action_completed" or "action_failed")
                    {
                        string offerId = exchangeCommandId["syne:exchange:".Length..];
                        loop?.Cognition.CompleteExchangeSettlement(offerId);
                        exchangeCommandsInFlight.Remove(offerId);
                    }

                    string reason = envelope.Payload.ValueKind == JsonValueKind.Object &&
                                    envelope.Payload.TryGetProperty("reason", out JsonElement reasonElement) &&
                                    reasonElement.ValueKind == JsonValueKind.String
                        ? reasonElement.GetString()!
                        : string.Empty;

                    // Marche close (REV-82) : toute issue portant ce `commandId` libère la
                    // marche en vol de l'agent, quelle que soit la raison. Sans cela une
                    // commande perdue en route immobilisait l'agent pour toujours.
                    // Seule une **issue** libère la marche : `action_completed` avec
                    // `result.completed` vrai, ou `action_failed` — pas l'accusé de réception
                    // (`started`), qui arrivait au tick suivant et laissait repartir la
                    // réémission toutes les 30 ticks (mesuré : 58 marches ouvertes par agent).
                    if (pendingMove.Count > 0 &&
                        IsMacroFinished(envelope) &&
                        envelope.Payload.ValueKind == JsonValueKind.Object &&
                        envelope.Payload.TryGetProperty("commandId", out JsonElement moveIdElement) &&
                        moveIdElement.ValueKind == JsonValueKind.String &&
                        moveIdElement.GetString() is { } finishedMoveId)
                    {
                        foreach (ulong movingAgent in pendingMove
                                     .Where(pair => string.Equals(pair.Value.CommandId, finishedMoveId, StringComparison.Ordinal))
                                     .Select(pair => pair.Key)
                                     .ToList())
                        {
                            pendingMove.Remove(movingAgent);
                        }
                    }

                    // Destination d'une recherche refusée par le monde (REV-78) : le point
                    // n'est pas atteignable. La recherche est abandonnée ; sinon l'agent
                    // retente le même point à chaque fenêtre de réessai.
                    // Loi de connaissance (REV-114) : un refus **nommé** retire la croyance
                    // d'atteignabilité de la cible, quel que soit le motif. Les motifs de
                    // cycle de vie ne parlent pas de la cible (`superseded`, `cancelled`,
                    // `action_already_active`, `macro_in_flight`) : ils ne retirent rien.
                    if (loop is not null &&
                        envelope.Kind == "action_failed" &&
                        envelope.AgentId is { } failedAgent &&
                        !string.IsNullOrWhiteSpace(reason) &&
                        !string.Equals(reason, "superseded", StringComparison.Ordinal) &&
                        !string.Equals(reason, "cancelled", StringComparison.Ordinal) &&
                        !string.Equals(reason, "action_already_active", StringComparison.Ordinal) &&
                        !string.Equals(reason, "macro_in_flight", StringComparison.Ordinal))
                    {
                        loop.Cognition.RetireRefusedTarget(failedAgent, reason, (ulong)envelope.Tick);
                        loop.Cognition.AbandonSearch(failedAgent, reason);
                    }

                    // Issue d'une acquisition en vol (REV-77) : la macro est terminée ou
                    // refusée, la prochaine décision peut en émettre une autre. Un refus
                    // `source_not_found` dit « je ne perçois rien à cet endroit » : la
                    // croyance sur ce gisement est retirée, sinon l'agent le redemande
                    // toutes les 300 ticks (mesuré : 5 refus sur le même nœud).
                    //
                    // `action_completed` seul ne dit pas que la macro est finie : une macro
                    // acceptée est publiée `action_completed` avec `result.started` et elle
                    // marche encore. Prendre cet accusé de réception pour une fin relançait
                    // l'acquisition dans la même foulée (REV-79 : 465 `action_already_active`).
                    if (pendingMacro.Count > 0 &&
                        IsMacroFinished(envelope) &&
                        envelope.Payload.ValueKind == JsonValueKind.Object &&
                        envelope.Payload.TryGetProperty("commandId", out JsonElement macroIdElement) &&
                        macroIdElement.ValueKind == JsonValueKind.String &&
                        macroIdElement.GetString() is { } macroCommandId)
                    {
                        foreach ((ulong done, (string commandId, string? label, PrismBlockPosition? hintCell)) in pendingMacro
                                     .Where(pair => string.Equals(pair.Value.CommandId, macroCommandId, StringComparison.Ordinal))
                                     .ToList())
                        {
                            // `source_not_found` veut dire « l'hôte ne perçoit aucune source
                            // autour de l'indice » : le gisement cru n'est pas là. REV-43
                            // ne retirait la croyance que si l'agent était sur la case
                            // d'approche ; REV-80 retire la distinction — un refus avant le
                            // déplacement dit la même chose que le refus sur place, et le
                            // garder faisait revenir l'agent sur une pile vidée en boucle
                            // (mesuré REV-79 : 76 `source_not_found`, débit coupé à t≈1 000).
                            // Réversible : la condition de position est retirée, pas la règle.
                            if (string.Equals(reason, "source_not_found", StringComparison.Ordinal) &&
                                label is not null)
                            {
                                loop?.Cognition.DiscardNodeBelief(done, label, (ulong)envelope.Tick);
                            }

                            _ = hintCell;

                            // Cycle de vie d'une acquisition (REV-79) : la commande est
                            // **dépensée** quand l'hôte publie son issue. Garder son
                            // empreinte dans `lastCommands` bloquait la reprise sur la
                            // même pile pendant 30 ticks — un seuil qui tenait lieu de
                            // cycle de vie. La répétition est désormais bornée par la
                            // fin de la macro et par la mémoire de refus, pas par le temps.
                            lastCommands.Remove((done, "ObtenirObjet"));
                            pendingMacro.Remove(done);
                            if (hintCell is { } doneCell)
                            {
                                resourceSites.RemoveByApproach(doneCell);
                            }
                        }
                    }

                    // Consommation exécutée par PRISM (REV-76) : la faim ou la soif
                    // baisse quand l'hôte confirme la fin du `Consommer`, pas à
                    // l'émission de la commande. Une commande refusée sort de
                    // l'attente sans effet.
                    if (envelope.Payload.ValueKind == JsonValueKind.Object &&
                        envelope.Payload.TryGetProperty("commandId", out JsonElement consumedIdElement) &&
                        consumedIdElement.ValueKind == JsonValueKind.String &&
                        consumedIdElement.GetString() is { } consumedCommandId &&
                        pendingConsumption.TryGetValue(consumedCommandId, out var consumption))
                    {
                        if (envelope.Kind == "action_completed" && IsMacroFinished(envelope))
                        {
                            bool itemConsumed = result.Events.Any(e => e.Kind == "item_consumed" &&
                                (string.Equals(e.EventId, consumedCommandId + ":item_consumed", StringComparison.Ordinal) ||
                                 e.EventId.StartsWith(consumedCommandId + ":", StringComparison.Ordinal)));
                            ConsumptionProbeContext? probeContext = null;
                            if (probeConsumptionContexts is not null &&
                                probeConsumptionContexts.TryGetValue(consumedCommandId, out var probeMeta))
                            {
                                probeContext = new ConsumptionProbeContext(
                                    consumedCommandId,
                                    probeMeta.Kind,
                                    envelope.Kind,
                                    probeMeta.Chosen,
                                    probeMeta.State,
                                    probeMeta.Label,
                                    probeMeta.TargetType,
                                    itemConsumed,
                                    "Simulation.Core/Cognition/CognitionPipeline.Coupled.cs:ApplyExternalConsumption");
                            }

                            if (PrismConsumptionGate.ShouldApplyExternalConsumption(consumption.Kind, itemConsumed))
                            {
                                loop?.Cognition.ApplyExternalConsumption(
                                    consumption.AgentId, consumption.Kind, probeContext);
                            }

                            pendingConsumption.Remove(consumedCommandId);
                            probeConsumptionContexts?.Remove(consumedCommandId);
                            lastCommands.Remove((consumption.AgentId, "Consommer"));
                        }
                        else if (envelope.Kind == "action_failed")
                        {
                            // Refus : sortir de l'attente sans appliquer la consommation.
                            pendingConsumption.Remove(consumedCommandId);
                            probeConsumptionContexts?.Remove(consumedCommandId);
                            lastCommands.Remove((consumption.AgentId, "Consommer"));
                        }
                    }

                    // Une commande de production n'avance que sur un fait publié :
                    // la **fin** d'une macro-action franchit l'étape, `action_failed`
                    // la réarme (ou l'abandonne après trop de refus). Attention : une
                    // macro-commande acceptée est publiée `action_completed` avec
                    // `result.started`. La prendre pour une fin faisait avancer le
                    // plan pendant que la macro marchait encore (`input_missing`,
                    // `action_already_active`) — voir `IsProductionStepCompleted`.
                    if (envelope.Payload.ValueKind == JsonValueKind.Object &&
                        envelope.Payload.TryGetProperty("commandId", out JsonElement productionIdElement) &&
                        productionIdElement.ValueKind == JsonValueKind.String &&
                        pendingProduction.TryGetValue(
                            productionIdElement.GetString()!,
                            out (ulong AgentId, ProductionCommand Command, PrismBlockPosition Cell) pending))
                    {
                        string productionId = productionIdElement.GetString()!;
                        if (PrismProductionCommandMapper.IsCompletion(
                                envelope.Kind,
                                envelope.Payload,
                                pending.Command))
                        {
                            pendingProduction.Remove(productionId);
                            if (pending.Command is PlaceProductionCommand)
                            {
                                stationCells[pending.AgentId] = pending.Cell;
                            }

                            if (productionTrace)
                            {
                                int acquired = envelope.Payload.ValueKind == JsonValueKind.Object &&
                                               envelope.Payload.TryGetProperty("quantityAcquired", out JsonElement acquiredElement) &&
                                               acquiredElement.TryGetInt32(out int quantity)
                                    ? quantity
                                    : -1;
                                System.Console.Error.WriteLine(
                                    $"[prod] tick {result.Tick} agent {pending.AgentId} " +
                                    $"OK {pending.Command.GetType().Name} acquired={acquired}");
                            }

                            // Sonde temporaire REV-43 : la même commande de récolte, côté
                            // croyance, quand elle aboutit (comparaison avec la pierre).
                            if (pending.Command is GatherProductionCommand doneGather)
                            {
                                StoneProbeLog.RecordGather(
                                    result.Tick,
                                    pending.AgentId,
                                    doneGather,
                                    selfFeet.TryGetValue(pending.AgentId, out PrismBlockPosition doneFeet)
                                        ? doneFeet
                                        : null,
                                    "ok");
                                if (doneGather.Hint is { } doneHint)
                                {
                                    resourceSites.RemoveByApproach(doneHint);
                                }
                            }

                            production?.MarkCompleted(pending.AgentId, productionId, result.Tick);
                        }
                        else if (envelope.Kind == "action_failed")
                        {
                            pendingProduction.Remove(productionId);
                            if (pending.Command is PlaceProductionCommand)
                            {
                                if (!placementBlacklist.TryGetValue(
                                        pending.AgentId,
                                        out HashSet<PrismBlockPosition>? blacklist))
                                {
                                    blacklist = [];
                                    placementBlacklist[pending.AgentId] = blacklist;
                                }

                                blacklist.Add(pending.Cell);
                            }

                            if (productionTrace)
                            {
                                System.Console.Error.WriteLine(
                                    $"[prod] tick {result.Tick} agent {pending.AgentId} " +
                                    $"KO {pending.Command.GetType().Name} reason={reason}");
                            }

                            // Une macro abandonnée écarte aussi sa case pour cet agent : sinon
                            // il repart vers le même point qui vient d'échouer (REV-43).
                            // Le cooldown vaut pour tous les refus d'une récolte
                            // (source_not_found, macro_stalled, not_perceived,
                            // not_adjacent, support_required, etc.).
                            if (pending.Command is GatherProductionCommand stalledGather &&
                                stalledGather.Hint is { } stalledCell)
                            {
                                NoteApproachFailure(pending.AgentId, stalledCell, result.Tick);
                            }

                            // REV-43 : séparer les deux causes d'un refus `source_not_found`.
                            // (a) l'agent n'est pas sur la case d'approche ; (b) il y est et le
                            // bloc n'est pas dans son volume de perception.
                            if (string.Equals(reason, "source_not_found", StringComparison.Ordinal) &&
                                pending.Command is GatherProductionCommand gatherCommand)
                            {
                                bool onApproach = gatherCommand.Hint is { } hintCell &&
                                                  selfFeet.TryGetValue(pending.AgentId, out PrismBlockPosition feetNow) &&
                                                  Math.Abs((long)hintCell.X - feetNow.X) +
                                                  Math.Abs((long)hintCell.Y - feetNow.Y) +
                                                  Math.Abs((long)hintCell.Z - feetNow.Z) <= 1;
                                production?.NoteGatherMiss(onApproach);

                                // La case qui vient d'échouer sort de l'indice de CET agent,
                                // pour un temps borné (REV-43).
                                if (gatherCommand.Hint is { } failedCell)
                                {
                                    NoteApproachFailure(pending.AgentId, failedCell, result.Tick);
                                }

                                // REV-121 : l'échec libère la destination épinglée, sinon
                                // l'agent repart vers un gisement qui ne donne rien.
                                pinnedSearch.Remove((pending.AgentId, gatherCommand.Item));

                                // Sonde temporaire REV-43 : la case crue et la distance,
                                // à comparer à ce que PRISM voit au même tick.
                                StoneProbeLog.RecordGather(
                                    result.Tick,
                                    pending.AgentId,
                                    gatherCommand,
                                    selfFeet.TryGetValue(pending.AgentId, out PrismBlockPosition probed) ? probed : null,
                                    onApproach ? "miss_b" : "miss_a");
                            }

                            production?.MarkFailed(pending.AgentId, productionId, reason, result.Tick);
                        }
                    }

                    // REV-95 : issue de la sonde de graine. `quantityAcquired`
                    // dit si l'hote a reellement preleve, et l'inventaire cru
                    // dit si SYNE l'a vu.
                    if (envelope.Payload.ValueKind == JsonValueKind.Object &&
                        envelope.Payload.TryGetProperty("commandId", out JsonElement seedProbeIdElement) &&
                        seedProbeIdElement.ValueKind == JsonValueKind.String &&
                        seedProbeIdElement.GetString() is { } seedProbeCommandId &&
                        seedProbes.TryGetValue(seedProbeCommandId, out (ulong Agent, string Carried) seedProbe))
                    {
                        if (envelope.Kind is "action_completed" or "action_failed")
                        {
                            if (seedTrace)
                            {
                                string quantityAcquired = envelope.Payload.TryGetProperty(
                                    "quantityAcquired", out JsonElement quantityElement) &&
                                    quantityElement.ValueKind == JsonValueKind.Number
                                    ? quantityElement.GetRawText()
                                    : "-";
                                string stepName = envelope.Payload.TryGetProperty("step", out JsonElement stepElement) &&
                                                  stepElement.ValueKind == JsonValueKind.String
                                    ? stepElement.GetString()!
                                    : "-";
                                System.Console.Error.WriteLine(
                                    $"SYNE - graine issue t={result.Tick} agent={seedProbe.Agent} " +
                                    $"commandId={seedProbeCommandId} kind={envelope.Kind} " +
                                    $"reason={(reason.Length == 0 ? "-" : reason)} step={stepName} " +
                                    $"quantityAcquired={quantityAcquired} " +
                                    $"inventaire_avant=[{seedProbe.Carried}] " +
                                    $"inventaire_apres=[{string.Join(",", carriedItems.GetValueOrDefault(seedProbe.Agent) ?? [])}]");
                            }

                            if (IsMacroFinished(envelope))
                            {
                                seedProbes.Remove(seedProbeCommandId);
                            }
                        }
                    }

                    string key = reason.Length == 0
                        ? envelope.Kind
                        : string.Concat(envelope.Kind, ":", reason);
                    commandOutcomes[key] = commandOutcomes.GetValueOrDefault(key) + 1;
                }
            },
            onCommandFailed: (agentId, kind, payload, reason, failureTick) =>
            {
                if (kind == "Echanger")
                {
                    using JsonDocument failedPayload = JsonDocument.Parse(payload);
                    if (failedPayload.RootElement.ValueKind == JsonValueKind.Object &&
                        failedPayload.RootElement.TryGetProperty("offerId", out JsonElement offerElement) &&
                        offerElement.ValueKind == JsonValueKind.String &&
                        offerElement.GetString() is { } offerId)
                    {
                        loop?.Cognition.CompleteExchangeSettlement(offerId);
                        exchangeCommandsInFlight.Remove(offerId);
                        System.Console.Error.WriteLine(
                            $"SYNE — échange {offerId} refusé par PRISM à t={failureTick}: {reason}");
                    }
                }

                // REV-94 : un refus `invalid_payload` est un défaut de SYNE, pas une
                // condition du monde. On journalise la commande **exacte** qui a été
                // refusée, une fois par empreinte : sans elle, la cause ne se lit que
                // dans des hypothèses.
                if (string.Equals(reason, "invalid_payload", StringComparison.Ordinal) &&
                    loggedInvalidPayloads.Add(kind + "|" + payload))
                {
                    // L'inventaire observé au moment du refus : c'est lui qui dit si
                    // SYNE croyait porter la graine que l'hôte ne voit pas.
                    System.Console.Error.WriteLine(
                        $"SYNE - refus invalid_payload t={failureTick} agent={agentId} kind={kind} " +
                        $"payload={payload} inventaire_cru=[{string.Join(",", carriedItems.GetValueOrDefault(agentId) ?? [])}]");
                }

                // Révision de croyance (REV-94) : la graine crue n'est pas là où
                // l'agent la croit. Même loi que pour un gisement (`source_not_found`,
                // REV-80) : le refus retire la croyance, et le désir ne la represente pas.
                // `invalid_payload` compte aussi : la demande n'est pas exécutable, donc
                // insister sur la même croyance ne rendra jamais de graine.
                if (kind == "ObtenirObjet" &&
                    (string.Equals(reason, "source_not_found", StringComparison.Ordinal) ||
                     string.Equals(reason, "invalid_payload", StringComparison.Ordinal)))
                {
                    using JsonDocument failedSeed = JsonDocument.Parse(payload);
                    if (failedSeed.RootElement.ValueKind == JsonValueKind.Object &&
                        failedSeed.RootElement.TryGetProperty("hint", out JsonElement hint) &&
                        hint.ValueKind == JsonValueKind.Object &&
                        hint.TryGetProperty("x", out JsonElement hx) &&
                        hint.TryGetProperty("y", out JsonElement hy) &&
                        hint.TryGetProperty("z", out JsonElement hz) &&
                        hx.TryGetInt32(out int sx) && hy.TryGetInt32(out int sy) && hz.TryGetInt32(out int sz))
                    {
                        loop?.Cognition.DiscardNodeBelief(
                            agentId,
                            Simulation.Core.Cognition.KnowledgeBuilder.SeedLabel(sx, sy, sz));
                    }
                }

                // Refus durable (`path_not_found`, `source_not_found`) : la cible
                // sort du write-back pour la fenêtre de réessai.
                failureMemory.Record(agentId, kind, payload, reason, failureTick);
            },
            manualCheckpointRequests: manualCheckpointRequests.Reader,
            // REV-44 : le suivi de territoire tourne même sans observabilité.
            onTickApplied: EmitCoupledTickAsync,
            pace: pace);

        System.Console.WriteLine($"SYNE — boucle couplée PRISM : {ticks} ticks (départ {startTick})...");
        var run = await runner.RunAsync(
            ticks,
            startTick: startTick,
            checkpointId: cli.PrismCheckpointId,
            checkpointEvery: cli.PrismCheckpointEvery ?? 0,
            ticksPerSecond: pace.TicksPerSecond,
            initialObservations: restoredPreviousObservations,
            cancellationToken: shutdown.Token);
        ConsumptionProbe.WriteSummary();
        if (run.Stopped)
        {
            System.Console.WriteLine($"SYNE couplé : arrêt propre demandé, {run.TicksCompleted} tick(s) achevé(s).");
        }
        if (run.StopCheckpointError is not null)
        {
            System.Console.Error.WriteLine($"SYNE — checkpoint d'arrêt non écrit : {run.StopCheckpointError}");
        }
        run.Profile?.Report(System.Console.Out);
        if (run.Profile is not null)
        {
            PrismHttpProfile.Report(System.Console.Out);
            // Relevé machine du run (PRISM-106) : le harnais agrège ce fichier
            // avec le JSONL de l'hôte au lieu de relire la console.
            string? profileJson = Environment.GetEnvironmentVariable(
                PrismCoupledProfile.JsonEnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(profileJson))
            {
                try
                {
                    run.Profile.WriteJson(profileJson);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    System.Console.Error.WriteLine(
                        $"SYNE — relevé JSON du profil couplé non écrit : {exception.Message}");
                }
            }
        }

        if (coupledObservability is not null)
        {
            System.Console.WriteLine(
                $"SYNE — observabilité couplée arrêtée : {coupledEmitter?.TicksEmitted ?? 0} tick(s) diffusé(s).");
            await coupledObservability.DisposeAsync().ConfigureAwait(false);
        }
        if (coupledStream is not null)
        {
            await coupledStream.DisposeAsync().ConfigureAwait(false);
            System.Console.WriteLine(
                $"SYNE — flux couplé exporté : {coupledStream.Path} ({coupledStream.FramesWritten} trame(s)).");
        }

        if (run.LastCheckpointId is not null)
        {
            System.Console.WriteLine($"SYNE — dernier checkpoint couplé : {run.LastCheckpointId} (tick {run.LastCheckpointTick})");
        }
        if (run.RestoredCheckpointId is not null)
        {
            System.Console.WriteLine($"SYNE — checkpoint restauré : {run.RestoredCheckpointId} (tick {run.RestoredCheckpointTick})");
        }

        try
        {
            await client.StopAsync();
        }
        catch (PrismClientException exception) when (exception.ResponseBody.Contains("invalid_state", StringComparison.Ordinal))
        {
            // L'hôte s'est déjà arrêté à l'échéance de maxTicks : rien à faire.
        }
        catch (Exception exception)
        {
            System.Console.Error.WriteLine($"PRISM stop : {exception.Message}");
        }

        if (run.Succeeded)
        {
            System.Console.WriteLine($"SYNE — boucle couplée terminée : {run.TicksCompleted}/{ticks} ticks OK.");
            if (loop is not null)
            {
                // PRISM-082 (run R2) : l'empreinte rend la reproductibilité
                // vérifiable — trois passes de même graine doivent la reproduire.
                // L'empreinte porte le tick absolu (départ + ticks exécutés) : un
                // run repris après un checkpoint doit produire celle du run
                // continu de même horizon, sinon la reprise n'est pas comparable.
                System.Console.WriteLine(
                    $"SYNE — empreinte couplée : {CoupledFingerprint.Compute(loop, (ulong)(startTick + run.TicksCompleted))}");
                if (synchronizer is not null)
                {
                    // Critère de succès du couplage : une position effectivement
                    // appliquée prouve que PRISM a incarné les agents et publie
                    // leurs observations (un run sans incarnation laisse ces
                    // compteurs à zéro — c'est le constat qui a invalidé R2).
                    int minds = loop.World.Entities.Count(entity => loop.Cognition.HasMind(entity.Id.Value));
                    System.Console.WriteLine(
                        $"SYNE — couplage effectif : {synchronizer.AppliedTotal} observation(s) positionnée(s), " +
                        $"{synchronizer.MovedTotal} déplacement(s), {minds}/{loop.World.Entities.Count} esprit(s).");

                    // Write-back : sans ces deux compteurs, un run où SYNE ne dit
                    // jamais rien à PRISM ressemblerait encore à un succès.
                    string kinds = string.Join(
                        ", ",
                        decisionsByKind
                            .OrderByDescending(pair => pair.Value)
                            .ThenBy(pair => pair.Key)
                            .Take(5)
                            .Select(pair => $"{pair.Key}={pair.Value}"));
                    string outcomes = commandOutcomes.Count == 0
                        ? "aucune issue publiée"
                        : string.Join(
                            ", ",
                            commandOutcomes
                                .OrderByDescending(pair => pair.Value)
                                .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                                .Take(6)
                                .Select(pair => $"{pair.Key}={pair.Value}"));
                    System.Console.WriteLine(
                        $"SYNE — write-back : {decisionsSeen} décision(s) dont {decisionsWithTarget} ciblée(s) " +
                        $"[{kinds}], {commandsSent} commande(s) émise(s), {resourceSites.Count} gisement(s) " +
                        $"dont {resourceSites.DrinkableCount} buvable(s) — " +
                        $"issues PRISM : {outcomes} ; refus durables : {failureMemory.Describe()}, " +
                        $"{commandsSuppressed} commande(s) non réémise(s) ; silence : " +
                        $"sans_commande={dropNoCommand}, macro_en_vol={dropPendingMacro}, " +
                        $"marche_en_vol={dropPendingMove}, deja_sur_place={dropStanding}, " +
                        $"dedoublonnee={dropDedup} ; attente : honoree_en_vol={honoredInFlight}, " +
                        $"marche_interrompue={moveInterrupted} ; " +
                        $"causes du silence : {string.Join(", ", noCommandCauses
                            .OrderByDescending(pair => pair.Value)
                            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                            .Select(pair => $"{pair.Key}={pair.Value}"))}.");
                    if (production is not null)
                    {
                        string unsupported = production.UnsupportedGoals.Count == 0
                            ? string.Empty
                            : $" ; objectifs sans recette : {string.Join(", ", production.UnsupportedGoals)}";
                        string completed = production.CompletedGoals.Count == 0
                            ? string.Empty
                            : $" [{string.Join(", ", production.CompletedGoals)}]";
                        System.Console.WriteLine(
                            $"SYNE — production : {production.CompletedRuns} chaîne(s) terminée(s){completed}, " +
                            $"{production.AbandonedRuns} abandon(s), " +
                            $"{production.StationMissingRefusals} refus station_missing, " +
                            $"{production.StaleFailures} refus non attribué(s), " +
                            $"récoltes (a) hors case d'approche {production.GatherMissOffApproach}, " +
                            $"(b) sur place sans perception {production.GatherMissUnperceived}, " +
                            $"prélèvements {DescribeCarried(production.GathersCompleted)}, " +
                            $"fabrications {production.CraftsCompleted}{unsupported}.");
                    }
                }
            }

            return 0;
        }

        System.Console.Error.WriteLine(
            $"SYNE — échec au tick {run.FailedAtTick} : {run.Failure?.Message}");
        return 1;
    }

    private static async Task RunBatchAsync(SimulationOptions options, CliOptions cli)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        (_, var world, SimulationLoop loop, EntityTemplate template) = BuildSimulation(options);
        int initialEntityCount = world.Entities.Count;

        // L'export du flux passe par l'émetteur d'observabilité : les trames
        // écrites sont exactement celles du WebSocket, et l'export n'ajoute
        // aucun tirage PRNG.
        string? runId = null;
        if (cli.ExportStream)
        {
            string streamDirectory = cli.ExportDirectory
                ?? throw new ArgumentException("--export-stream exige --export-dir.");
            runId = string.IsNullOrWhiteSpace(cli.RunId)
                ? ObservabilityContract.RunIdFor(options.Random.Seed)
                : cli.RunId;
            await using var stream = new BatchStreamFile(
                Path.Combine(streamDirectory, BatchStreamFile.DefaultFileName));
            var emitter = new Observability.ObservabilityTickEmitter(loop, options.Random.Seed, stream, runId);
            await emitter.RunAsync(options.Simulation.MaxTicks);
            System.Console.WriteLine($"  flux d'observabilité : {stream.Path} ({stream.FramesWritten} trame(s))");
        }
        else
        {
            loop.Run(options.Simulation.MaxTicks);
        }

        sw.Stop();

        if (cli.ExportDirectory is not null)
        {
            string resultPath = await BatchRunExporter.WriteResultAsync(
                loop,
                cli.Simulation ?? "reference",
                options.Random.Seed,
                (ulong)options.Agents.InitialCount,
                cli.ExportDirectory,
                cli.RunId ?? runId,
                cli.ExportStream ? BatchStreamFile.DefaultFileName : null);
            System.Console.WriteLine($"  résultat batch : {resultPath}");
        }

        if (cli.Headless != true)
        {
            PrintSummary(options, loop, template, sw.ElapsedMilliseconds, initialEntityCount);
        }
    }

    /// <summary>
    /// Mode --benchmark (SYNE-090…093) : pour chaque population
    /// ∈ {50, 500, 1000} × chaque seed ∈ {12345, 999, 7} (config) exécute
    /// <c>ticks</c> (défaut 300) et mesure le débit (t/s), les budgets par
    /// sous-système et le checksum d'état bit-à-bit. Rien de parallèle — la
    /// trajectoire reste déterministe.
    /// </summary>
    private static void RunBenchmark(SimulationOptions options, CliOptions cli)
    {
        ulong[] populations = cli.BenchmarkPopulations is { Length: > 0 } raw
            ? raw.Split(',').Select(ulong.Parse).ToArray()
            : [50, 500, 1000];
        int ticks = cli.BenchmarkTicks ?? 300;
        ulong[] seeds = cli.Seed is { } one
            ? [one]
            : [12_345, 999, 7];

        System.Console.WriteLine($"SYNE — benchmark PERFORMANCE.md §7 ({populations.Length} populations × {seeds.Length} seeds × {ticks} ticks, monde {options.Simulation.WorldWidth}×{options.Simulation.WorldHeight})");
        System.Console.WriteLine("Population | seed  | ticks | t/s    | tick moyen | part computation | perc. | mémo. | bes.  | déc.  | comm. | act.  | évén.");

        for (int p = 0; p < populations.Length; p++)
        {
            ulong population = populations[p];
            for (int s = 0; s < seeds.Length; s++)
            {
                ulong seed = seeds[s];
                var budgets = TickBudgetCollector.CreateEnabled();
                (_, Simulation.Core.World.IWorld world, SimulationLoop loop, _) = BuildSimulation(options, population, seed, budgets);

                var sw = System.Diagnostics.Stopwatch.StartNew();
                loop.Run(ticks);
                sw.Stop();

                TickBudgetSnapshot snap = budgets.Snapshot();
                double ticksPerSecond = ticks / (sw.Elapsed.TotalMilliseconds / 1000.0);
                System.Console.WriteLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{population,-10} | {seed,-5} | {ticks,-5} | {ticksPerSecond,6:F1} | {snap.MeanPipelineMs,10:F2} ms | {snap.ComputationShare() * 100,10:F1} % | {snap.MeanMs(TickPhase.Perception),6:F2} | {snap.MeanMs(TickPhase.MemoryBeliefs),5:F2} | {snap.MeanMs(TickPhase.NeedsGoals),5:F2} | {snap.MeanMs(TickPhase.UtilityDecision),5:F2} | {snap.MeanMs(TickPhase.Communication),5:F2} | {snap.MeanMs(TickPhase.ActionsMovement),5:F2} | {snap.MeanMs(TickPhase.EventsGroupsPopulation),5:F2}"));
            }
        }

        System.Console.WriteLine("Checksum d'état (FNV-1a, id;x;y;énergie — reproductible à seed égale) :");
        foreach (ulong population in populations)
        {
            foreach (ulong seed in seeds)
            {
                (_, Simulation.Core.World.IWorld world, SimulationLoop loop, _) = BuildSimulation(options, population, seed);
                loop.Run(ticks);
                System.Console.WriteLine($"  N={population,-5} seed={seed,-5} → 0x{ChecksumState(loop, population, ticks):x16}");
            }
        }
    }

    /// <summary>
    /// FNV-1a canonique de l'état du monde : préfixe
    /// « elément=population;ticks » puis une ligne par entité vivante
    /// (id;x;y;énergie trié par id). Reprodéterminé bit-à-bit à seed égale.
    /// </summary>
    private static ulong ChecksumState(SimulationLoop loop, ulong population, int ticks)
    {
        var text = new StringBuilder();
        text.Append("population=").Append(population.ToString(CultureInfo.InvariantCulture));
        text.Append(";ticks=").Append(ticks.ToString(CultureInfo.InvariantCulture));
        text.AppendLine();
        foreach (Entity entity in loop.World.Entities.OrderBy(e => e.Id.Value))
        {
            text.Append(entity.Id.Value.ToString(CultureInfo.InvariantCulture));
            text.Append(';');
            text.Append(entity.Position.X.ToString("0.00", CultureInfo.InvariantCulture));
            text.Append(';');
            text.Append(entity.Position.Y.ToString("0.00", CultureInfo.InvariantCulture));
            text.Append(';');
            double energy = loop.Cognition.HasMind(entity.Id.Value)
                ? loop.Cognition.MindOf(entity.Id.Value).Needs.Energy
                : 0.0;
            text.Append(energy.ToString("0.00", CultureInfo.InvariantCulture));
            text.AppendLine();
        }

        const ulong offset = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;
        ulong hash = offset;
        foreach (byte value in Encoding.UTF8.GetBytes(text.ToString()))
        {
            hash ^= value;
            hash *= prime;
        }

        return hash;
    }

    /// <summary>
    /// Mode --observe (SYNE-080) : boucle pilotée par l'émetteur, chaque tick
    /// diffusé en WebSocket (snapshot + événements) puis résumé final.
    /// </summary>
    private static async Task RunObservedAsync(SimulationOptions options, CliOptions cli)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        (_, var world, SimulationLoop loop, EntityTemplate template) = BuildSimulation(options);
        int initialEntityCount = world.Entities.Count;

        int port = cli.ObservePort ?? Observability.ObservabilityServer.DefaultPort;
        await using var server = new Observability.ObservabilityServer(port);
        server.Start();
        var emitter = new Observability.ObservabilityTickEmitter(loop, options.Random.Seed, server);
        await emitter.RunAsync(options.Simulation.MaxTicks);

        sw.Stop();

        if (cli.Headless != true)
        {
            PrintSummary(options, loop, template, sw.ElapsedMilliseconds, initialEntityCount);
            System.Console.WriteLine($"  observabilité : ws://127.0.0.1:{server.Port}/ | {emitter.TicksEmitted} ticks diffusés | {server.ClientCount} client(s)");
        }
    }

    /// <summary>
    /// Mode --serve (SYNE-113) : expose l'API HTTP REST de contrôle sur
    /// 127.0.0.1:[port] (défaut 5181). Le process
    /// reste en vie jusqu'à Ctrl+C ; aucun run n'est démarré automatiquement —
    /// il est lancé via POST /api/control/start.
    /// </summary>
    private static async Task RunServeAsync(SimulationOptions options, CliOptions cli)
    {
        int port = cli.ServePort ?? Control.ControlServer.DefaultPort;
        var observability = new Observability.ObservabilityServer(
            cli.ObservePort ?? Observability.ObservabilityServer.DefaultPort);
        await using var server = new Control.ControlServer(port, observability: observability);
        server.Start();

        System.Console.WriteLine($"SYNE — serveur de contrôle HTTP :{server.Port}/ (API_CONTRACTS.md §3)");
        System.Console.WriteLine($"  observabilité WebSocket : ws://127.0.0.1:{observability.Port}/");
        System.Console.WriteLine($"  POST /api/control/start|pause|resume|stop|reset | GET /api/control/status");
        System.Console.WriteLine($"  seed par défaut : {options.Random.Seed} | population : {options.Agents.InitialCount}");
        System.Console.WriteLine("  Ctrl+C pour arrêter.");

        var exit = new TaskCompletionSource();
        System.Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            exit.TrySetResult();
        };

        await exit.Task;
    }

    private static async Task<int> RunSupervisedAsync(SimulationOptions options, CliOptions cli)
    {
        if (!cli.AutoStart
            && (cli.Simulation is not null || cli.Ticks is not null || cli.ExportDirectory is not null
                || cli.Seed is not null || cli.MaxTicks is not null || cli.ConfigPath is not null
                || cli.RunId is not null || cli.ExportStream))
        {
            throw new ArgumentException("Les options de batch (--simulation, --seed, --ticks, --config, --export-dir, --run-id, --export-stream) exigent --autostart en mode supervisé.");
        }

        string sessionToken = Environment.GetEnvironmentVariable("LIVEX_SESSION_TOKEN")
            ?? throw new ArgumentException("LIVEX_SESSION_TOKEN est obligatoire avec --control-port.");
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            throw new ArgumentException("LIVEX_SESSION_TOKEN ne peut pas être vide.");
        }

        string correlationId = cli.CorrelationId!;
        if (!string.Equals(Environment.GetEnvironmentVariable("LIVEX_CORRELATION_ID"), correlationId, StringComparison.Ordinal))
        {
            throw new ArgumentException("--correlation-id doit correspondre à LIVEX_CORRELATION_ID.");
        }

        string workDirectory = Path.GetFullPath(cli.WorkDirectory!);
        string logDirectory = Path.GetFullPath(cli.LogDirectory!);
        Directory.CreateDirectory(workDirectory);
        Directory.CreateDirectory(logDirectory);

        string? exportDirectory = null;
        if (cli.AutoStart)
        {
            exportDirectory = ResolveExportDirectory(cli.ExportDirectory, workDirectory);
            Directory.CreateDirectory(exportDirectory);
        }
        else if (cli.ExportDirectory is not null)
        {
            throw new ArgumentException("--export-dir exige --autostart en mode service.");
        }

        // Configuration **effectivement appliquée** (profil de scénario +
        // surcouche + flags CLI) : le contrôleur reçoit le résolu complet au
        // prepare — sinon le prepare du contrôleur mergerait la seule surcouche
        // sur le profil de référence par défaut, et perdrait le scénario
        // demandé.
        string configJson = ConfigLoader.ToJson(options);
        Observability.ObservabilityServer? observability = cli.AutoStart && cli.ObservePort is null
            ? null
            : new Observability.ObservabilityServer(cli.ObservePort ?? Observability.ObservabilityServer.DefaultPort);
        await using var streamFile = cli.ExportStream
            ? new BatchStreamFile(Path.Combine(exportDirectory!, BatchStreamFile.DefaultFileName))
            : null;
        Observability.IObservabilitySink? sink = (Observability.IObservabilitySink?)observability ?? streamFile;
        if (observability is not null && streamFile is not null)
        {
            sink = new Observability.CompositeObservabilitySink(observability, streamFile);
        }

        await using var server = new Control.ControlServer(
            cli.ControlPort!.Value,
            controller: sink is null ? null : new Control.SimulationController(sink),
            observability: observability,
            sessionToken: sessionToken,
            instanceId: cli.InstanceId!,
            initiallyReady: false);

        if (cli.AutoStart)
        {
            // Listener (contrôle + observabilité) ouvert AVANT la préparation :
            // la trame `world_initialized` n'est diffusée qu'une fois, et un
            // consommateur live (analyse temps réel) doit pouvoir se connecter
            // avant elle — sinon le mode supervisé ne livre jamais la description
            // du monde à personne. Le contrôle reste fermé tant que MarkReady
            // n'a pas été appelé (initiallyReady = false).
            server.Start();
            var world = await server.Controller.PrepareAsync(options.Random.Seed, configJson);
            server.MarkReady();
            server.Controller.AcknowledgeReady(world.Version);
            await server.Controller.StartAsync(
                options.Random.Seed,
                configJson: null,
                cli.Ticks ?? cli.MaxTicks ?? options.Simulation.MaxTicks,
                requestedRunId: cli.RunId);
            await WriteComponentLogAsync(logDirectory, correlationId, "batch_started");
            System.Console.WriteLine($"SYNE — instance {cli.InstanceId} prête sur 127.0.0.1:{server.Port}; batch lancé.");

            Task finished = WaitUntilRunFinishedAsync(server.Controller);
            Task ended = await WaitForTerminationAsync(server.ShutdownRequested, finished);
            if (ended != finished)
            {
                await server.Controller.StopAsync();
                await WriteComponentLogAsync(logDirectory, correlationId, "batch_cancelled");
                return 130;
            }

            SimulationLoop loop = server.Controller.CurrentLoop
                ?? throw new InvalidOperationException("La boucle batch terminée est indisponible.");
            string resultPath = await BatchRunExporter.WriteResultAsync(
                loop,
                cli.Simulation ?? "reference",
                options.Random.Seed,
                (ulong)options.Agents.InitialCount,
                exportDirectory!,
                server.Controller.RunId,
                streamFile is null ? null : BatchStreamFile.DefaultFileName);
            await WriteComponentLogAsync(logDirectory, correlationId, "batch_completed");
            System.Console.WriteLine($"SYNE — batch terminé; résultat : {resultPath}");
            return 0;
        }

        server.Start();
        server.MarkReady();
        await WriteComponentLogAsync(logDirectory, correlationId, "service_ready");
        System.Console.WriteLine($"SYNE — instance {cli.InstanceId} prête sur 127.0.0.1:{server.Port}.");
        // Affichage **opt-in** du jeton de session, pour le développement : un
        // consommateur local (script de développement, outil de diagnostic) a besoin de le
        // présenter sur les `POST /api/control/*`. Jamais affiché par défaut —
        // cette ligne finit dans stdout.log, archivé : en production le secret
        // ne doit pas y figurer (le Launcher le transmet par l'environnement).
        if (string.Equals(Environment.GetEnvironmentVariable("LIVEX_SESSION_TOKEN_DISPLAY"), "1", StringComparison.Ordinal))
        {
            System.Console.WriteLine($"  jeton de session (dev) : {sessionToken}");
        }

        await WaitForTerminationAsync(server.ShutdownRequested);
        await WriteComponentLogAsync(logDirectory, correlationId, "service_stopping");
        return 0;
    }

    private static string ResolveExportDirectory(string? configuredDirectory, string workDirectory)
    {
        string configured = configuredDirectory ?? Path.Combine(workDirectory, "data");
        string exportDirectory = Path.GetFullPath(configured);
        string relative = Path.GetRelativePath(workDirectory, exportDirectory);
        if (Path.IsPathRooted(relative)
            || relative == ".."
            || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            || relative.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal))
        {
            throw new ArgumentException("--export-dir doit être situé dans --work-dir.");
        }

        return exportDirectory;
    }

    private static async Task WriteComponentLogAsync(string logDirectory, string correlationId, string eventName)
    {
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"{DateTimeOffset.UtcNow:O} correlationId={correlationId} event={eventName}{Environment.NewLine}");
        await File.AppendAllTextAsync(Path.Combine(logDirectory, "syne.log"), line);
    }

    private static async Task WaitUntilRunFinishedAsync(SimulationController controller)
    {
        while (controller.State != SimulationControlState.Finished)
        {
            await Task.Delay(20);
        }
    }

    private static async Task<Task> WaitForTerminationAsync(params Task[] tasks)
    {
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ConsoleCancelEventHandler handler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            signal.TrySetResult();
        };
        System.Console.CancelKeyPress += handler;
        try
        {
            return await Task.WhenAny(tasks.Append(signal.Task));
        }
        finally
        {
            System.Console.CancelKeyPress -= handler;
        }
    }

    private static (Xoshiro256StarStar Rng, Simulation.Core.World.IWorld World, SimulationLoop Loop, EntityTemplate Template) BuildSimulation(SimulationOptions options)
    {
        return BuildSimulation(options, (ulong)options.Agents.InitialCount, options.Random.Seed, budgets: null);
    }

    private static (Xoshiro256StarStar Rng, Simulation.Core.World.IWorld World, SimulationLoop Loop, EntityTemplate Template) BuildSimulation(
        SimulationOptions options,
        ulong population,
        ulong seed)
    {
        return BuildSimulation(options, population, seed, budgets: null);
    }

    private static (Xoshiro256StarStar Rng, Simulation.Core.World.IWorld World, SimulationLoop Loop, EntityTemplate Template) BuildSimulation(
        SimulationOptions options,
        ulong population,
        ulong seed,
        TickBudgetCollector? budgets)
    {
        Xoshiro256StarStar rng = Xoshiro256StarStar.Create(seed);
        Simulation.Core.World.IWorld world;

        EntityTemplate template = Simulation.Core.Configuration.AgentTemplateCompiler.Compile(options.Agents);
        if (options.World.ExternalWorld)
        {
            // SYNE-220 étape 2 : bascule par profil — SYNE ne génère plus de
            // monde local, il s'appuie sur l'adaptateur externe (PRISM).
            var external = new Simulation.Core.World.PrismWorldAdapter(
                new Simulation.Core.World.WorldSize(options.Simulation.WorldWidth, options.Simulation.WorldHeight),
                options.Agents.Perception.SpatialCellSize);

            // REV-44 : les zones de territoire de la configuration sont posées aussi
            // en mode couplé. Sans cet appel, `world.territories` était déclaré mais
            // aucune zone n'existait dans le monde PRISM, donc le suivi restait vide.
            external.ApplyConfiguredLayout(options.World);
            world = external;

            for (ulong i = 0; i < population; i++)
            {
                (Simulation.Core.Entities.Entity entity, Xoshiro256StarStar next) =
                    Simulation.Core.Entities.EntityFactory.CreateNext(template, world, rng, i + 1, bornAt: 0);
                rng = next;
                world.AddEntity(entity);
            }
        }
        else
        {
            var localWorld = new Simulation.Core.World.PrismWorldAdapter(
                new Simulation.Core.World.WorldSize(options.Simulation.WorldWidth, options.Simulation.WorldHeight));

            // Même peuplement que le serveur de contrôle (layout d'obstacles posé
            // avant les entités, aucune entité dans une case bloquée) : une seule
            // implémentation, pour que le run CLI et le run supervisé ne puissent pas
            // diverger sur le monde initial.
            rng = Simulation.Console.Control.SimulationFactory.Populate(localWorld, options, population, rng);
            world = localWorld;
        }

        var loop = new SimulationLoop(world, rng, options, budgets);
        return (rng, world, loop, template);
    }

    private static void PrintSummary(
        SimulationOptions options,
        SimulationLoop loop,
        EntityTemplate template,
        long elapsedMs,
        int initialEntityCount)
    {
        var summary = new System.Text.StringBuilder();
        var clock = Simulation.Core.Configuration.SimulationClock.From(options.Simulation);
        summary.AppendLine($"SYNE — boucle minimale ({template.Species}) :");
        summary.AppendLine($"  monde : {options.Simulation.WorldWidth} x {options.Simulation.WorldHeight}");
        summary.AppendLine($"  PRNG : {options.Random.Engine}, seed : {options.Random.Seed}");

        if (loop.CurrentTick > 0)
        {
            // La ligne « (tête) » décrit le tick 1 : les entités ne meurent qu'en
            // cours de run, son compte est donc le compte initial capturé avant la
            // boucle — pas le compteur final, qui faisait lire « tick 1 … 42 entités »
            // après une extinction.
            var head = BuildTickLine(1UL, initialEntityCount, clock);
            var tail = BuildTickLine(loop.CurrentTick, loop.World.Entities.Count, clock);
            summary.AppendLine("(tête) " + head);
            summary.AppendLine("  …    …");
            summary.AppendLine("(queue) " + tail);
        }

        summary.AppendLine($"  exécuté en {elapsedMs} ms | 1 tick = {clock.SimulatedSecondsPerTick} s simulées");
        System.Console.WriteLine(summary.ToString());
    }

    private static string BuildTickLine(ulong tick, int entityCount, Simulation.Core.Configuration.SimulationClock clock)
    {
        return $"tick {tick:D8}  {clock.FormatClock(tick)}  entités : {entityCount}";
    }
}
