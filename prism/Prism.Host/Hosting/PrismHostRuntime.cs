using System.Text.Json;
using System.Threading.Channels;
using Prism.Content;
using Prism.Contracts;
using Prism.Core.Accounting;
using Prism.Core.Actions;
using Prism.Core.Navigation;
using Prism.Core.Time;
using Prism.Core.World;
using Prism.Host.Persistence;
using Prism.Host.Ticking;

namespace Prism.Host.Hosting;

public enum PrismHostState
{
    Idle,
    Loading,
    Ready,
    Running,
    Paused,
    Stopped,
    Failed,
}

public sealed record PrepareWorldRequest(
    ulong Seed,
    string ContentHash,
    string? ContentDirectory = null);

public sealed record StartWorldRequest(long? MaxTicks = null);

public sealed record CheckpointWorldRequest(string CheckpointId);

public sealed record RestoreWorldRequest(string CheckpointId, string ContentHash);

public sealed record PrismHostStatus(
    string State,
    long LastCompletedTick,
    ulong? Seed,
    string? ContentHash,
    string? Error);

public sealed record ReadStreamEnvelope(
    string ProtocolVersion,
    long Sequence,
    long Tick,
    string Kind,
    JsonElement Payload);

public sealed record WorldRegionDelta(
    int RegionId,
    int MinX,
    int MinY,
    int Width,
    int Height,
    SurfaceColumn[] SurfaceColumns,
    KeyValuePair<BlockCoordinate, BlockOverride>[] Overrides,
    ulong RegionHash);

public sealed record WorldDeltaSnapshot(
    long Tick,
    ulong WorldHash,
    WorldRegionDelta[] Regions);

public sealed record WorldChecksumSnapshot(long Tick, ulong WorldHash);

public sealed record ItemStockMetric(
    ushort ItemTypeId,
    long Agents,
    long Containers,
    long GroundItems);

public sealed record MatterRuleMetric(
    ushort ItemTypeId,
    string RuleId,
    long Created,
    long Destroyed);

public sealed record StructureMetric(
    string SiteId,
    string TemplateId,
    int ProgressPermille,
    int IntegrityPermille,
    bool EffectsActive);

public sealed record CommandFailureMetric(string Reason, long Count);

/// <summary>
/// Intervention demandée par un client de lecture (PRISM-116). Le host la traduit en commande
/// du contrat gelé : aucun kind nouveau, aucune écriture directe dans le monde.
/// </summary>
public sealed record InterventionRequest(
    ulong AgentId,
    string Kind,
    int X,
    int Y,
    int Z,
    int ItemTypeId,
    int MaterialId)
{
    public CommandEnvelope ToCommand(string protocolVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protocolVersion);
        if (Kind is not ("Poser" or "Retirer"))
        {
            throw new ArgumentException(
                "An intervention kind must be 'Poser' or 'Retirer'.",
                nameof(Kind));
        }

        var payload = Kind == "Poser"
            ? JsonSerializer.SerializeToElement(
                new { position = new { x = X, y = Y, z = Z }, item = ItemTypeId, material = MaterialId },
                ProtocolJson.Options)
            : JsonSerializer.SerializeToElement(
                new { position = new { x = X, y = Y, z = Z } },
                ProtocolJson.Options);
        return new CommandEnvelope(
            protocolVersion,
            0,
            $"intervention-{Guid.NewGuid():N}",
            AgentId,
            Kind,
            payload);
    }
}

public sealed record WorldMetricsSnapshot(
    long Tick,
    ItemStockMetric[] Stocks,
    MatterRuleMetric[] Matter,
    StructureMetric[] Structures,
    int ReservedStations,
    int ActiveStructureEffects,
    CommandFailureMetric[] Failures,
    long CellConflicts = 0,
    long OverwrittenPendingActions = 0,
    CellConflictTrace[]? RecentConflicts = null,
    long SharedCellPairs = 0,
    long SharedCellTicks = 0,
    int SharedCellPairsLastTick = 0);

public sealed record GeneratedWorldSnapshot(
    long Tick,
    int WorldGenVersion,
    ulong Seed,
    int Attempt,
    string ContentHash,
    ulong WorldHash,
    int OreBlocksPlaced,
    int WaterBlocksPlaced,
    int Width,
    int Height,
    int VerticalSize,
    int RegionSize,
    WorldZone[] Zones,
    StrataProfile[] StrataProfiles,
    SurfaceColumn[] SurfaceColumns,
    KeyValuePair<BlockCoordinate, BlockOverride>[] Overrides,
    PlacedTree[] Trees,
    BlockCoordinate[] SpawnSites,
    StructureConstructionSite[] ConstructionSites,
    StructureIntegritySnapshot[] StructureIntegrity,
    ActiveStructureEffect[] ActiveStructureEffects,
    AgentEntitySnapshot[]? Agents = null,
    GroundItem[]? GroundItems = null,
    // Table des matières du pack compilé, indexée par identifiant de bloc. Additive : sans
    // elle, un client ne peut pas connaître la matière d'un identifiant et doit deviner
    // (c'est la cause de l'eau invisible et de l'herbe orange, G6-05).
    string[]? MaterialKeys = null);

public sealed record AgentEntitySnapshotEnvelope(
    long Tick,
    AgentEntitySnapshot[] Agents,
    GroundItem[] GroundItems);

public sealed class PrismHostRuntime : IWorldHost
{
    private readonly object _gate = new();
    private readonly List<CommandEnvelope> _pendingInterventions = [];
    private long _interventionSequence;
    private readonly Func<IWorldHost>? _customWorldHostFactory;
    private readonly ReadStreamHub _readStream;
    private readonly WorldCheckpointStore? _checkpointStore;
    private readonly long _automaticCheckpointIntervalTicks;
    private readonly int _automaticCheckpointsToKeep;
    private readonly long _checksumIntervalTicks;
    private readonly bool _checkpointOnStop;
    private readonly bool _automaticCheckpointingEnabled;
    private WorldGenerationResult? _generatedWorld;
    private CompiledContentPack? _compiledPack;
    private StructureConstructionSystem? _construction;
    private MatterLedger? _ledger;
    private WorldContainerStore? _containers;
    private CraftingStationRegistry? _stations;
    private ConflictTraces? _conflicts;
    private SharedCellCounter? _sharedCells;
    private readonly SortedDictionary<string, long> _failures = new(StringComparer.Ordinal);
    private AgentLifecycleSystem? _agentLifecycle;
    private PrismHostState _state = PrismHostState.Idle;
    private IWorldHost? _worldHost;
    private ulong? _seed;
    private string? _contentHash;
    private string? _error;
    private long _lastCompletedTick = -1;
    private long? _maxTicks;
    private TickPagePlan? _tickPagePlan;

    public PrismHostRuntime(
        Func<IWorldHost>? worldHostFactory = null,
        int readStreamCapacity = 128,
        WorldCheckpointStore? checkpointStore = null,
        long automaticCheckpointIntervalTicks = 500,
        int automaticCheckpointsToKeep = 3,
        bool checkpointOnStop = true,
        long checksumIntervalTicks = 100,
        bool automaticCheckpointingEnabled = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(automaticCheckpointIntervalTicks);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(automaticCheckpointsToKeep);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(checksumIntervalTicks);
        _customWorldHostFactory = worldHostFactory;
        _readStream = new ReadStreamHub(readStreamCapacity);
        _checkpointStore = checkpointStore;
        _automaticCheckpointIntervalTicks = automaticCheckpointIntervalTicks;
        _automaticCheckpointsToKeep = automaticCheckpointsToKeep;
        _checksumIntervalTicks = checksumIntervalTicks;
        _checkpointOnStop = checkpointOnStop;
        _automaticCheckpointingEnabled = automaticCheckpointingEnabled;
    }

    public PrismHostStatus Status
    {
        get
        {
            lock (_gate)
            {
                return CreateStatus();
            }
        }
    }

    public bool IsReady
    {
        get
        {
            lock (_gate)
            {
                return _state is PrismHostState.Ready or PrismHostState.Running or PrismHostState.Paused;
            }
        }
    }

    public GeneratedWorldSnapshot? WorldSnapshot
    {
        get
        {
            lock (_gate)
            {
                return _generatedWorld is null
                    ? null
                    : CreateGeneratedWorldSnapshot(
                        _generatedWorld,
                        _lastCompletedTick,
                        _construction,
                        _agentLifecycle,
                        MaterialKeys());
            }
        }
    }

    public void Prepare(PrepareWorldRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ContentHash);
        lock (_gate)
        {
            if (_state is not (PrismHostState.Idle or PrismHostState.Stopped))
            {
                throw new HostLifecycleException("invalid_state", $"Cannot prepare a host in state '{_state}'.");
            }

            _state = PrismHostState.Loading;
            try
            {
                WorldGenerationResult? generatedWorld = null;
                CompiledContentPack? compiledPack = null;
                MovementRules? movementRules = null;
                Prism.Core.Perception.PerceptionRules? perceptionRules = null;
                IReadOnlyDictionary<string, StructureTemplateRule> templates =
                    new Dictionary<string, StructureTemplateRule>(StringComparer.Ordinal);
                if (request.ContentDirectory is not null)
                {
                    var compilation = new Prism.Content.ContentPackCompiler().CompileDirectory(request.ContentDirectory);
                    if (!compilation.Succeeded)
                    {
                        var details = string.Join("; ", compilation.Errors.Select(error => $"{error.Code}: {error.Path}"));
                        throw new HostLifecycleException("content_invalid", details);
                    }

                    if (!StringComparer.OrdinalIgnoreCase.Equals(compilation.Pack!.ContentHash, request.ContentHash))
                    {
                        throw new HostLifecycleException(
                            "content_hash_mismatch",
                            "The requested contentHash does not match the compiled pack.");
                    }

                    compiledPack = compilation.Pack!;
                    RequireRandomUpdatesCapability(compiledPack);
                    var generationConfig = WorldGenerationConfigCompiler.Compile(compiledPack);
                    generatedWorld = WorldGenerator.Generate(request.Seed, generationConfig);
                    templates = StructureTemplateRuntimeCompiler.Compile(compiledPack);
                    movementRules = MovementRuleRuntimeCompiler.Compile(compiledPack);
                    perceptionRules = PerceptionRuleRuntimeCompiler.Compile(compiledPack);
                    ClearDirtyRegions(generatedWorld.Grid);
                }

                _worldHost = CreateWorldHost(
                    generatedWorld,
                    templates,
                    movementRules,
                    perceptionRules,
                    compiledPack,
                    out var construction,
                    out var agentLifecycle,
                    out var matterLedger,
                    out var containerStore,
                    out var stationRegistry);
                _construction = construction;
                _agentLifecycle = agentLifecycle;
                _ledger = matterLedger;
                _containers = containerStore;
                _stations = stationRegistry;
                _failures.Clear();
                _pendingInterventions.Clear();
                _generatedWorld = generatedWorld;
                _compiledPack = compiledPack;
                _seed = request.Seed;
                _contentHash = request.ContentHash;
                _lastCompletedTick = -1;
                _maxTicks = null;
                _tickPagePlan = null;
                _error = null;
                _state = PrismHostState.Ready;
                PublishState("world_ready");
            }
            catch (Exception exception)
            {
                _generatedWorld = null;
                _compiledPack = null;
                _construction = null;
                _agentLifecycle = null;
                _ledger = null;
                _containers = null;
                _stations = null;
                _failures.Clear();
                _state = PrismHostState.Failed;
                _error = exception.Message;
                throw;
            }
        }
    }

    public void Start(StartWorldRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.MaxTicks is <= 0)
        {
            throw new HostLifecycleException("invalid_max_ticks", "maxTicks must be positive when specified.");
        }

        lock (_gate)
        {
            RequireState(PrismHostState.Ready, "start");
            _maxTicks = request.MaxTicks;
            _state = PrismHostState.Running;
        }
    }

    public void Pause()
    {
        lock (_gate)
        {
            RequireState(PrismHostState.Running, "pause");
            _state = PrismHostState.Paused;
        }
    }

    public void Resume()
    {
        lock (_gate)
        {
            RequireState(PrismHostState.Paused, "resume");
            _state = PrismHostState.Running;
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            if (_state is PrismHostState.Idle or PrismHostState.Stopped)
            {
                throw new HostLifecycleException("invalid_state", $"Cannot stop a host in state '{_state}'.");
            }

            if (_checkpointOnStop && _state != PrismHostState.Failed)
            {
                SaveAutomaticCheckpoint();
            }

            _state = PrismHostState.Stopped;
            PublishState("run_stopped");
        }
    }

    public void SaveCheckpoint(string checkpointId) => SaveCheckpoint(checkpointId, replaceExisting: false);

    private void SaveCheckpoint(string checkpointId, bool replaceExisting)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointId);
        lock (_gate)
        {
            if (_state is PrismHostState.Idle or PrismHostState.Loading or PrismHostState.Failed ||
                _worldHost is not ICheckpointableWorldHost checkpointable ||
                _seed is null ||
                _contentHash is null)
            {
                throw new HostLifecycleException("checkpoint_unavailable", "The current host cannot be checkpointed.");
            }

            if (_checkpointStore is null)
            {
                throw new HostLifecycleException("persistence_unavailable", "No checkpoint database is configured.");
            }

            var hostState = checkpointable.CaptureCheckpoint();
            if (checkpointable.LastCompletedTick != _lastCompletedTick)
            {
                throw new InvalidOperationException("The host tick and runtime tick are inconsistent.");
            }

            _checkpointStore.Save(new WorldCheckpoint(
                checkpointId,
                _lastCompletedTick,
                _seed.Value,
                _contentHash,
                hostState,
                _generatedWorld is null
                    ? null
                    : JsonSerializer.SerializeToUtf8Bytes(
                    new PersistedWorldState(
                        1,
                        CreateGeneratedWorldSnapshot(
                            _generatedWorld,
                            _lastCompletedTick,
                            _construction,
                            _agentLifecycle,
                            MaterialKeys()),
                        ToContentDefinition(_compiledPack)),
                    ProtocolJson.Options)), replaceExisting);
        }
    }

    public void RestoreCheckpoint(string checkpointId, string contentHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(checkpointId);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);
        lock (_gate)
        {
            if (_state is not (PrismHostState.Idle or PrismHostState.Stopped or PrismHostState.Ready) ||
                _state == PrismHostState.Ready && _lastCompletedTick != -1)
            {
                throw new HostLifecycleException("invalid_state", $"Cannot restore a host in state '{_state}'.");
            }

            if (_checkpointStore is null)
            {
                throw new HostLifecycleException("persistence_unavailable", "No checkpoint database is configured.");
            }

            WorldCheckpoint checkpoint;
            try
            {
                checkpoint = _checkpointStore.Load(checkpointId, contentHash);
            }
            catch (CheckpointContentMismatchException exception)
            {
                throw new HostLifecycleException("content_hash_mismatch", exception.Message);
            }

            var (generatedWorld, compiledPack) = checkpoint.WorldState is null
                ? (null, null)
                : RestoreGeneratedWorldState(checkpoint.WorldState, checkpoint);
            IReadOnlyDictionary<string, StructureTemplateRule> templates =
                new Dictionary<string, StructureTemplateRule>(StringComparer.Ordinal);
            MovementRules? movementRules = null;
            Prism.Core.Perception.PerceptionRules? perceptionRules = null;
            if (compiledPack is not null)
            {
                templates = StructureTemplateRuntimeCompiler.Compile(compiledPack);
                movementRules = MovementRuleRuntimeCompiler.Compile(compiledPack);
                perceptionRules = PerceptionRuleRuntimeCompiler.Compile(compiledPack);
            }

            var host = CreateWorldHost(
                generatedWorld,
                templates,
                movementRules,
                perceptionRules,
                compiledPack,
                out var construction,
                out var agentLifecycle,
                out var matterLedger,
                out var containerStore,
                out var stationRegistry,
                initializeGroundItems: false);
            if (host is not ICheckpointableWorldHost checkpointable)
            {
                throw new HostLifecycleException(
                    "checkpoint_unsupported",
                    "The configured world host does not support restoration.");
            }

            checkpointable.RestoreCheckpoint(checkpoint.HostState);
            if (checkpointable.LastCompletedTick != checkpoint.Tick)
            {
                throw new InvalidDataException("Checkpoint tick does not match the restored world host.");
            }

            _worldHost = host;
            _generatedWorld = generatedWorld;
            _compiledPack = compiledPack;
            _construction = construction;
            _agentLifecycle = agentLifecycle;
            _ledger = matterLedger;
            _containers = containerStore;
            _stations = stationRegistry;
            _failures.Clear();
            _seed = checkpoint.Seed;
            _contentHash = checkpoint.ContentHash;
            _lastCompletedTick = checkpoint.Tick;
            _maxTicks = null;
            _tickPagePlan = null;
            _error = null;
            _state = PrismHostState.Ready;
            PublishState("world_ready");
        }
    }

    /// <summary>
    /// Profilage opt-in du tick côté runtime (<c>PRISM_TICK_PROFILE=1</c>) : ce qui
    /// entoure le monde — validation du protocole, checkpoints automatiques,
    /// publications du flux de lecture — reste invisible dans le profil par phases
    /// d'<see cref="OrderedWorldHost"/>, alors que c'est du temps de tick.
    /// </summary>
    private static readonly bool RuntimeTickProfiling =
        Environment.GetEnvironmentVariable("PRISM_TICK_PROFILE") == "1";

    /// <summary>
    /// Vérification opt-in des caches (<c>PRISM_VERIFY_CACHES=1</c>, PRISM-108) : la fenêtre de
    /// perception et le mémo <c>CanStandAt</c> recalculent sans mémo et échouent franchement à la
    /// première divergence. Désactivé, le mode ne change ni le comportement ni une empreinte.
    /// </summary>
    private static readonly bool VerifyCaches =
        Prism.Core.Diagnostics.CacheVerification.FromEnvironment();

    public TickResult Step(TickRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            long stepEntered = RuntimeTickProfiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            RequireState(PrismHostState.Running, "step");
            // Les pages du tick précédent ne survivent pas à l'avancement du monde :
            // elles décriraient un tick que l'hôte ne peut plus garantir.
            _tickPagePlan = null;
            if (_pendingInterventions.Count > 0)
            {
                // Une intervention entre dans le tick comme n'importe quelle commande :
                // elle est journalisée, validée et appliquée par le monde autoritaire.
                var mergedCommands = new List<CommandEnvelope>(
                    request.Commands.Count + _pendingInterventions.Count);
                foreach (var intervention in _pendingInterventions)
                {
                    mergedCommands.Add(intervention with { Tick = request.Tick });
                }

                mergedCommands.AddRange(request.Commands);
                _pendingInterventions.Clear();
                request = request with { Commands = mergedCommands };
            }

            ProtocolJson.Serialize(request);
            if (request.Tick != checked(_lastCompletedTick + 1))
            {
                throw new HostLifecycleException(
                    "unexpected_tick",
                    $"Expected tick {_lastCompletedTick + 1}, received {request.Tick}.");
            }

            var tickCommitted = false;
            try
            {
                var previousWorldRevision = _generatedWorld?.Grid.Revision;
                var previousAgentRevision = _agentLifecycle?.Revision;
                Prism.Core.World.BodyProbe.SetTick(request.Tick);
                var result = _worldHost!.Step(request);
                double worldMs = RuntimeTickProfiling
                    ? (System.Diagnostics.Stopwatch.GetTimestamp() - stepEntered) * 1000.0 / System.Diagnostics.Stopwatch.Frequency
                    : 0.0;
                tickCommitted = true;
                _lastCompletedTick = result.Tick;
                // Le partage de case est une propriété assumée du monde (REV-03 R6) : ce compteur
                // ne fait que l'observer. Il tourne hors du flux de tick, ne lit que des positions
                // et n'écrit rien que /metrics ne lise : aucun ordre, aucun tirage, aucun
                // checkpoint, aucune empreinte ne dépend de lui.
                if (_agentLifecycle is not null)
                {
                    _sharedCells?.Observe(_agentLifecycle.SnapshotAgentCells());
                }

                TrackCommandFailures(result);
                long sideStarted = RuntimeTickProfiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                bool checkpointed = false;
                if (_automaticCheckpointingEnabled &&
                    result.Tick % _automaticCheckpointIntervalTicks ==
                    _automaticCheckpointIntervalTicks - 1)
                {
                    SaveAutomaticCheckpoint();
                    checkpointed = true;
                }

                if (_generatedWorld is not null &&
                    previousWorldRevision != _generatedWorld.Grid.Revision)
                {
                    var delta = CreateWorldDelta(_generatedWorld, _lastCompletedTick);
                    if (delta is not null)
                    {
                        _readStream.Publish(
                            "region_delta",
                            JsonSerializer.SerializeToElement(delta, ProtocolJson.Options),
                            CreateSnapshot);
                    }
                }

                if (_agentLifecycle is not null &&
                    previousAgentRevision != _agentLifecycle.Revision)
                {
                    var entities = new AgentEntitySnapshotEnvelope(
                        _lastCompletedTick,
                        _agentLifecycle.SnapshotAgents(),
                        _agentLifecycle.SnapshotGroundItems());
                    _readStream.Publish(
                        "entity_snapshot",
                        JsonSerializer.SerializeToElement(entities, ProtocolJson.Options),
                        CreateSnapshot);
                }

                double sideMs = RuntimeTickProfiling
                    ? (System.Diagnostics.Stopwatch.GetTimestamp() - sideStarted) * 1000.0 / System.Diagnostics.Stopwatch.Frequency
                    : 0.0;
                var payload = JsonSerializer.SerializeToElement(result, ProtocolJson.Options);
                _readStream.Publish("tick_result", payload, CreateSnapshot);
                if (RuntimeTickProfiling)
                {
                    double totalMs = (System.Diagnostics.Stopwatch.GetTimestamp() - stepEntered) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    Console.Error.WriteLine(string.Create(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $"[profile] runtime tick {result.Tick} total {totalMs:F1} ms (monde {worldMs:F1}, " +
                        $"hors-monde {sideMs:F1}, checkpoint {(checkpointed ? "oui" : "non")}, " +
                        $"abonnés {_readStream.SubscriberCount})"));
                }
                if (_generatedWorld is not null &&
                    result.Tick % _checksumIntervalTicks == _checksumIntervalTicks - 1)
                {
                    var checksum = new WorldChecksumSnapshot(
                        result.Tick,
                        WorldGridHasher.ComputeWorldHash(
                            _generatedWorld.Grid,
                            _generatedWorld.WorldGenVersion,
                            _generatedWorld.Seed,
                            _generatedWorld.Attempt,
                            _generatedWorld.Zones,
                            _generatedWorld.SpawnSites,
                            _generatedWorld.ContentHash));
                    _readStream.Publish(
                        "checksum",
                        JsonSerializer.SerializeToElement(checksum, ProtocolJson.Options),
                        CreateSnapshot);
                    _readStream.Publish(
                        "metrics",
                        JsonSerializer.SerializeToElement(CreateMetrics(), ProtocolJson.Options),
                        CreateSnapshot);
                }

                if (_maxTicks is { } maxTicks && result.Tick + 1 >= maxTicks)
                {
                    if (_checkpointOnStop)
                    {
                        SaveAutomaticCheckpoint();
                    }

                    _state = PrismHostState.Stopped;
                    PublishState("run_stopped");
                }

                return result;
            }
            catch (Exception exception)
            {
                if (tickCommitted ||
                    _worldHost is not OrderedWorldHost orderedHost ||
                    orderedHost.IsFaulted)
                {
                    _state = PrismHostState.Failed;
                    _error = exception.Message;
                }

                throw;
            }
        }
    }

    /// <summary>
    /// Intervention du viewer (PRISM-116) : appliquée au prochain tick sous l'autorité du monde.
    /// Le run reste marqué par la journalisation côté client ; le host ne décide de rien.
    /// </summary>
    public long QueueIntervention(CommandEnvelope command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!CommandKinds.All.Contains(command.Kind))
        {
            throw new HostLifecycleException(
                "invalid_intervention",
                $"Command kind '{command.Kind}' is not part of the contract vocabulary.");
        }

        lock (_gate)
        {
            RequireState(PrismHostState.Running, "intervention");
            _pendingInterventions.Add(command);
            return ++_interventionSequence;
        }
    }

    public ReadStreamSubscription SubscribeReadStream()
    {
        lock (_gate)
        {
            return _readStream.Subscribe(CreateSnapshot());
        }
    }

    /// <summary>
    /// Prépare la réponse bornée d'un tick (PRISM-142, ADR-014). La sérialisation
    /// complète du résultat a lieu ici, une seule fois : c'est elle qui décide s'il
    /// tient sous le plafond, et elle sert de corps quand c'est le cas.
    /// </summary>
    public TickPagePlan CreateTickPagePlan(
        TickResult result,
        int maximumPageBytes = TickTransportLimits.MaximumTickResponseBytes)
    {
        ArgumentNullException.ThrowIfNull(result);
        return TickPagePlan.Create(result, maximumPageBytes);
    }

    /// <summary>
    /// Retient les pages du tick qui vient d'être répondu, jusqu'au tick suivant :
    /// un lecteur peut alors réclamer les pages restantes sans que le monde avance.
    /// </summary>
    public void HoldTickPagePlan(TickPagePlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        lock (_gate)
        {
            _tickPagePlan = plan;
        }
    }

    /// <summary>
    /// Rend une page du dernier tick répondu. Refus explicite (409 côté HTTP) quand
    /// aucune séquence n'attend — les pages d'un tick ne sont jamais rejouées
    /// au-delà du tick suivant.
    /// </summary>
    public byte[] RenderTickPage(string cursor)
    {
        lock (_gate)
        {
            if (_tickPagePlan is not { } plan)
            {
                throw new HostLifecycleException(
                    "page_expired",
                    "No tick response is waiting to be paged; request the tick first.");
            }

            return plan.Render(cursor);
        }
    }

    public WorldMetricsSnapshot? CurrentMetrics
    {
        get
        {
            lock (_gate)
            {
                return _agentLifecycle is null && _construction is null && _ledger is null
                    ? null
                    : CreateMetrics();
            }
        }
    }

    /// <summary>
    /// Compteurs de recherche de chemin du monde courant (PRISM-104), ou <see langword="null"/>
    /// quand le monde n'a pas d'agents. Lecture seule : le profil s'en sert, la simulation jamais.
    /// </summary>
    public PathfindingMetricsSnapshot? PathfindingTotals
    {
        get
        {
            lock (_gate)
            {
                return _agentLifecycle?.Pathfinding.Snapshot();
            }
        }
    }

    private void TrackCommandFailures(TickResult result)
    {
        foreach (var eventEnvelope in result.Events)
        {
            if (!StringComparer.Ordinal.Equals(eventEnvelope.Kind, "action_failed"))
            {
                continue;
            }

            var reason = eventEnvelope.Payload.ValueKind == JsonValueKind.Object &&
                         eventEnvelope.Payload.TryGetProperty("reason", out var reasonElement) &&
                         reasonElement.ValueKind == JsonValueKind.String
                ? reasonElement.GetString() ?? "unspecified"
                : "unspecified";
            _failures[reason] = checked(_failures.GetValueOrDefault(reason) + 1);
        }
    }

    /// <summary>
    /// Audits matter conservation over the whole simulation (PRISM-027, run R1): every item the
    /// ledger reports as created must still be somewhere — agent inventory, container or ground —
    /// once what it reports as destroyed is removed. An empty list means the audit is green.
    /// </summary>
    /// <remarks>
    /// The audit is only meaningful between two ticks: a command whose duration is still running
    /// may hold inputs outside the counted places. Call it after a tick, never from inside one.
    /// </remarks>
    public IReadOnlyList<MatterAuditViolation> AuditConservation()
    {
        lock (_gate)
        {
            if (_ledger is null)
            {
                return [];
            }

            var (agentStocks, containerStocks, groundStocks) = CollectStocks();
            var counts = new SortedDictionary<ushort, long>(agentStocks);
            foreach (var (itemTypeId, quantity) in containerStocks)
            {
                counts[itemTypeId] = checked(counts.GetValueOrDefault(itemTypeId) + quantity);
            }

            foreach (var (itemTypeId, quantity) in groundStocks)
            {
                counts[itemTypeId] = checked(counts.GetValueOrDefault(itemTypeId) + quantity);
            }

            return _ledger.Audit(counts);
        }
    }

    private (SortedDictionary<ushort, long> Agent, SortedDictionary<ushort, long> Container, SortedDictionary<ushort, long> Ground) CollectStocks()
    {
        var agentStocks = new SortedDictionary<ushort, long>();
        var containerStocks = new SortedDictionary<ushort, long>();
        var groundStocks = new SortedDictionary<ushort, long>();
        if (_agentLifecycle is not null)
        {
            foreach (var agent in _agentLifecycle.SnapshotAgents())
            {
                foreach (var stack in agent.Inventory)
                {
                    AddStock(agentStocks, stack.ItemTypeId, stack.Quantity);
                }
            }

            foreach (var groundItem in _agentLifecycle.SnapshotGroundItems())
            {
                AddStock(groundStocks, groundItem.Stack.ItemTypeId, groundItem.Stack.Quantity);
            }
        }

        if (_containers is not null)
        {
            foreach (var container in _containers.Snapshot())
            {
                foreach (var stack in container.Snapshot())
                {
                    AddStock(containerStocks, stack.ItemTypeId, stack.Quantity);
                }
            }
        }

        return (agentStocks, containerStocks, groundStocks);
    }

    private WorldMetricsSnapshot CreateMetrics()
    {
        var (agentStocks, containerStocks, groundStocks) = CollectStocks();
        var itemIds = new SortedSet<ushort>(agentStocks.Keys);
        itemIds.UnionWith(containerStocks.Keys);
        itemIds.UnionWith(groundStocks.Keys);
        var stocks = itemIds
            .Select(itemTypeId => new ItemStockMetric(
                itemTypeId,
                agentStocks.GetValueOrDefault(itemTypeId),
                containerStocks.GetValueOrDefault(itemTypeId),
                groundStocks.GetValueOrDefault(itemTypeId)))
            .ToArray();

        var matter = _ledger is null
            ? []
            : _ledger.EnumerateEntries()
                .OrderBy(static entry => entry.ItemTypeId)
                .ThenBy(static entry => entry.RuleId, StringComparer.Ordinal)
                .Select(static entry => new MatterRuleMetric(
                    entry.ItemTypeId,
                    entry.RuleId,
                    entry.Created,
                    entry.Destroyed))
                .ToArray();

        var structures = _construction is null
            ? []
            : _construction.Sites
                .OrderBy(static site => site.Id, StringComparer.Ordinal)
                .Select(site =>
                {
                    var integrity = _construction.InspectIntegrity(site.Id);
                    var progress = site.WorkRequired == 0
                        ? 1000
                        : (int)((long)site.WorkCompleted * 1000 / site.WorkRequired);
                    return new StructureMetric(
                        site.Id,
                        site.TemplateId,
                        Math.Clamp(progress, 0, 1000),
                        integrity.IntegrityPermille,
                        integrity.EffectsActive);
                })
                .ToArray();

        return new WorldMetricsSnapshot(
            _lastCompletedTick,
            stocks,
            matter,
            structures,
            _stations?.ReservationCount ?? 0,
            _construction?.GetActiveEffects().Count() ?? 0,
            _failures
                .Select(static entry => new CommandFailureMetric(entry.Key, entry.Value))
                .ToArray(),
            _conflicts?.CellConflictCount ?? 0,
            _conflicts?.OverwrittenPendingActions ?? 0,
            _conflicts?.RecentTraces.ToArray() ?? [],
            _sharedCells?.SharedPairsTotal ?? 0,
            _sharedCells?.TicksWithSharedCell ?? 0,
            _sharedCells?.LastTickSharedPairs ?? 0);
    }

    private static void AddStock(SortedDictionary<ushort, long> stocks, ushort itemTypeId, int quantity) =>
        stocks[itemTypeId] = checked(stocks.GetValueOrDefault(itemTypeId) + quantity);

    private void RequireState(PrismHostState required, string operation)
    {
        if (_state != required)
        {
            throw new HostLifecycleException("invalid_state", $"Cannot {operation} a host in state '{_state}'.");
        }
    }

    private PrismHostStatus CreateStatus() =>
        new(_state.ToString().ToLowerInvariant(), _lastCompletedTick, _seed, _contentHash, _error);

    private void SaveAutomaticCheckpoint()
    {
        if (_checkpointStore is null)
        {
            return;
        }

        if (_seed is null || _contentHash is null)
        {
            throw new HostLifecycleException("checkpoint_unavailable", "The current host has no run identity.");
        }

        var prefix = $"auto:{_contentHash}:{_seed.Value}:";
        var checkpointId = $"{prefix}{_lastCompletedTick}";
        SaveCheckpoint(checkpointId, replaceExisting: true);
        _checkpointStore.PruneAutomaticCheckpoints(prefix, _automaticCheckpointsToKeep);
    }

    private JsonElement CreateSnapshot()
    {
        var status = CreateStatus();
        // Avant le premier tick, lastCompletedTick vaut -1 : le contrat du flux de
        // lecture interdit un tick négatif (PRISM-117), et un client qui se connecte
        // à un hôte déjà préparé doit recevoir l'instantané initial, pas une erreur.
        // Le monde est alors publié au tick 0, celui que le premier pas produira.
        var snapshotTick = Math.Max(0, _lastCompletedTick);
        var world = _generatedWorld is null
            ? null
            : CreateGeneratedWorldSnapshot(
                _generatedWorld,
                snapshotTick,
                _construction,
                _agentLifecycle,
                MaterialKeys());
        // Un viewer qui se branche au milieu d'un run doit voir les agents déjà
        // incarnés : sans eux dans cet instantané, il affiche « AGENTS: 0 » jusqu'à
        // la prochaine révision du cycle de vie, qui peut n'arriver jamais.
        var agents = _agentLifecycle?.SnapshotAgents() ?? [];
        var groundItems = _agentLifecycle?.SnapshotGroundItems() ?? [];
        return JsonSerializer.SerializeToElement(
            new
            {
                status.State,
                LastCompletedTick = snapshotTick,
                status.Seed,
                status.ContentHash,
                status.Error,
                world,
                agents,
                groundItems,
            },
            ProtocolJson.Options);
    }

    private static GeneratedWorldSnapshot CreateGeneratedWorldSnapshot(
        WorldGenerationResult generatedWorld,
        long tick,
        StructureConstructionSystem? construction,
        AgentLifecycleSystem? agentLifecycle,
        string[]? materialKeys = null)
    {
        var grid = generatedWorld.Grid;
        var columns = new SurfaceColumn[checked(grid.Width * grid.Height)];
        for (var y = 0; y < grid.Height; y++)
        {
            for (var x = 0; x < grid.Width; x++)
            {
                columns[x + grid.Width * y] = grid.GetSurfaceColumn(x, y);
            }
        }

        var worldHash = WorldGridHasher.ComputeWorldHash(
            grid,
            generatedWorld.WorldGenVersion,
            generatedWorld.Seed,
            generatedWorld.Attempt,
            generatedWorld.Zones,
            generatedWorld.SpawnSites,
            generatedWorld.ContentHash);
        return new GeneratedWorldSnapshot(
            tick,
            generatedWorld.WorldGenVersion,
            generatedWorld.Seed,
            generatedWorld.Attempt,
            generatedWorld.ContentHash,
            worldHash,
            generatedWorld.OreBlocksPlaced,
            generatedWorld.WaterBlocksPlaced,
            grid.Width,
            grid.Height,
            grid.VerticalSize,
            grid.RegionSize,
            generatedWorld.Zones.ToArray(),
            generatedWorld.StrataProfiles.ToArray(),
            columns,
            grid.EnumerateOverrides().ToArray(),
            generatedWorld.Trees.ToArray(),
            generatedWorld.SpawnSites.ToArray(),
            construction?.Sites.ToArray() ?? [],
            construction?.Sites
                .Select(site => construction.InspectIntegrity(site.Id))
                .ToArray() ?? [],
            construction?.GetActiveEffects().ToArray() ?? [],
            agentLifecycle?.SnapshotAgents() ?? [],
            agentLifecycle?.SnapshotGroundItems() ?? [],
            materialKeys);
    }

    /// <summary>
    /// Table identifiant → clé de matière du pack compilé. `StableIdRegistry` attribue
    /// l'identifiant par rang alphabétique : seule cette table dit quels blocs sont de l'eau.
    /// </summary>
    private string[]? MaterialKeys()
    {
        var materials = _compiledPack?.Registries.Materials;
        if (materials is null || materials.Count == 0)
        {
            return null;
        }

        var keys = new string[materials.Count];
        for (var id = 0; id < materials.Count; id++)
        {
            keys[id] = materials.GetKey((ushort)id);
        }

        return keys;
    }

    private static WorldDeltaSnapshot? CreateWorldDelta(
        WorldGenerationResult generatedWorld,
        long tick)
    {
        var grid = generatedWorld.Grid;
        var changedRegions = new List<WorldRegionDelta>();
        for (var regionId = 0; regionId < grid.RegionCount; regionId++)
        {
            if (!grid.IsRegionDirty(regionId))
            {
                continue;
            }

            var minX = (regionId % grid.RegionCountX) * grid.RegionSize;
            var minY = (regionId / grid.RegionCountX) * grid.RegionSize;
            var width = Math.Min(grid.RegionSize, grid.Width - minX);
            var height = Math.Min(grid.RegionSize, grid.Height - minY);
            var columns = new SurfaceColumn[checked(width * height)];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    columns[x + width * y] = grid.GetSurfaceColumn(minX + x, minY + y);
                }
            }

            changedRegions.Add(new WorldRegionDelta(
                regionId,
                minX,
                minY,
                width,
                height,
                columns,
                grid.EnumerateRegionOverrides(regionId).ToArray(),
                WorldGridHasher.ComputeRegionHash(grid, regionId)));
            grid.ClearRegionDirty(regionId);
        }

        if (changedRegions.Count == 0)
        {
            return null;
        }

        var worldHash = WorldGridHasher.ComputeWorldHash(
            grid,
            generatedWorld.WorldGenVersion,
            generatedWorld.Seed,
            generatedWorld.Attempt,
            generatedWorld.Zones,
            generatedWorld.SpawnSites,
            generatedWorld.ContentHash);
        return new WorldDeltaSnapshot(tick, worldHash, changedRegions.ToArray());
    }

    private static void ClearDirtyRegions(WorldGrid grid)
    {
        for (var regionId = 0; regionId < grid.RegionCount; regionId++)
        {
            if (grid.IsRegionDirty(regionId))
            {
                grid.ClearRegionDirty(regionId);
            }
        }
    }

    private static (WorldGenerationResult? World, CompiledContentPack? ContentPack) RestoreGeneratedWorldState(
        ReadOnlySpan<byte> serializedState,
        WorldCheckpoint checkpoint)
    {
        var persistedState = JsonSerializer.Deserialize<PersistedWorldState>(
            serializedState,
            ProtocolJson.Options);
        GeneratedWorldSnapshot snapshot;
        ContentPackDefinition? contentDefinition;
        if (persistedState is { FormatVersion: 1, World: not null })
        {
            snapshot = persistedState.World;
            contentDefinition = persistedState.ContentDefinition;
        }
        else
        {
            snapshot = JsonSerializer.Deserialize<GeneratedWorldSnapshot>(
                           serializedState,
                           ProtocolJson.Options)
                       ?? throw new InvalidDataException("Checkpoint world snapshot is empty.");
            contentDefinition = null;
        }

        // Le tick est comparé seul : un checkpoint présenté avec le mauvais tick doit dire lequel,
        // pas se fondre dans un message de dimensions (REV-12).
        if (snapshot.Tick != checkpoint.Tick)
        {
            throw new InvalidDataException(
                $"Checkpoint tick {checkpoint.Tick} does not match the world snapshot tick {snapshot.Tick}.");
        }

        if (snapshot.Seed != checkpoint.Seed ||
            !StringComparer.Ordinal.Equals(snapshot.ContentHash, checkpoint.ContentHash) ||
            snapshot.Width <= 0 ||
            snapshot.Height <= 0 ||
            snapshot.VerticalSize <= 0 ||
            snapshot.RegionSize <= 0 ||
            snapshot.Zones is null ||
            snapshot.StrataProfiles is null ||
            snapshot.SurfaceColumns is null ||
            snapshot.Overrides is null ||
            snapshot.Trees is null ||
            snapshot.SpawnSites is null ||
            snapshot.SurfaceColumns.Length != checked(snapshot.Width * snapshot.Height) ||
            snapshot.Zones.Length != snapshot.SurfaceColumns.Length ||
            snapshot.StrataProfiles.Length == 0)
        {
            throw new InvalidDataException("Checkpoint world snapshot metadata or dimensions are inconsistent.");
        }

        CompiledContentPack? contentPack = null;
        if (contentDefinition is not null)
        {
            var compilation = new ContentPackCompiler().Compile(contentDefinition);
            if (!compilation.Succeeded)
            {
                throw new InvalidDataException(
                    $"Checkpoint content definition is invalid: {string.Join("; ", compilation.Errors.Select(error => error.Code))}");
            }

            contentPack = compilation.Pack;
        }

        var grid = new WorldGrid(snapshot.Width, snapshot.Height, snapshot.RegionSize, snapshot.VerticalSize);
        for (var y = 0; y < snapshot.Height; y++)
        {
            for (var x = 0; x < snapshot.Width; x++)
            {
                grid.SetSurfaceColumn(x, y, snapshot.SurfaceColumns[x + snapshot.Width * y]);
            }
        }

        foreach (var (coordinate, block) in snapshot.Overrides)
        {
            grid.SetBlockOverride(coordinate, block);
        }

        var initialGroundItems = contentPack is null
            ? []
            : InitialGroundResourceGenerator.Generate(
                grid,
                snapshot.Seed,
                Prism.Content.WorldGenerationConfigCompiler.Compile(contentPack).InitialResources ?? [],
                snapshot.SpawnSites,
                MovementRuleRuntimeCompiler.Compile(contentPack));
        var restoredHash = WorldGridHasher.ComputeWorldHash(
            grid,
            snapshot.WorldGenVersion,
            snapshot.Seed,
            snapshot.Attempt,
            snapshot.Zones,
            snapshot.SpawnSites,
            snapshot.ContentHash);
        if (restoredHash != snapshot.WorldHash)
        {
            throw new InvalidDataException("Checkpoint world snapshot checksum does not match its contents.");
        }

        ClearDirtyRegions(grid);
        var world = new WorldGenerationResult(
            grid,
            snapshot.Zones,
            snapshot.StrataProfiles,
            snapshot.Trees,
            snapshot.OreBlocksPlaced,
            snapshot.WaterBlocksPlaced,
            snapshot.WorldGenVersion,
            snapshot.Seed,
            snapshot.Attempt,
            snapshot.SpawnSites,
            snapshot.ContentHash,
            snapshot.WorldHash,
            initialGroundItems);
        return (world, contentPack);
    }

    private void PublishState(string kind)
    {
        var payload = kind == "world_ready" ? CreateSnapshot() : CreateStatusSnapshot();
        _readStream.Publish(kind, payload, CreateSnapshot);
    }

    private JsonElement CreateStatusSnapshot() =>
        JsonSerializer.SerializeToElement(CreateStatus(), ProtocolJson.Options);

    private IWorldHost CreateWorldHost(
        WorldGenerationResult? generatedWorld,
        IReadOnlyDictionary<string, StructureTemplateRule> templates,
        MovementRules? movementRules,
        Prism.Core.Perception.PerceptionRules? perceptionRules,
        CompiledContentPack? compiledPack,
        out StructureConstructionSystem? construction,
        out AgentLifecycleSystem? agentLifecycle,
        out MatterLedger? matterLedgerOut,
        out WorldContainerStore? containerStoreOut,
        out CraftingStationRegistry? stationRegistryOut,
        bool initializeGroundItems = true)
    {
        if (_customWorldHostFactory is not null)
        {
            _conflicts = null;
            _sharedCells = null;
            construction = null;
            agentLifecycle = null;
            matterLedgerOut = null;
            containerStoreOut = null;
            stationRegistryOut = null;
            return _customWorldHostFactory();
        }

        _conflicts = new ConflictTraces();
        _sharedCells = new SharedCellCounter();
        return CreateDefaultWorldHost(
            generatedWorld,
            templates,
            movementRules,
            perceptionRules,
            compiledPack,
            _conflicts,
            out construction,
            out agentLifecycle,
            out matterLedgerOut,
            out containerStoreOut,
            out stationRegistryOut,
            initializeGroundItems);
    }

    private static IWorldHost CreateDefaultWorldHost(
        WorldGenerationResult? generatedWorld,
        IReadOnlyDictionary<string, StructureTemplateRule> templates,
        MovementRules? movementRules,
        Prism.Core.Perception.PerceptionRules? perceptionRules,
        CompiledContentPack? compiledPack,
        ConflictTraces conflicts,
        out StructureConstructionSystem? construction,
        out AgentLifecycleSystem? agentLifecycle,
        out MatterLedger? matterLedgerOut,
        out WorldContainerStore? containerStoreOut,
        out CraftingStationRegistry? stationRegistryOut,
        bool initializeGroundItems)
    {
        var wearDecayPermille = 0;
        if (compiledPack?.Parameters is { ValueKind: JsonValueKind.Object } wp &&
            wp.TryGetProperty("wear", out var wearObj) &&
            wearObj.ValueKind == JsonValueKind.Object &&
            wearObj.TryGetProperty("structure", out var structObj) &&
            structObj.ValueKind == JsonValueKind.Object &&
            structObj.TryGetProperty("decayPerTickPermille", out var decayEl) &&
            decayEl.TryGetInt32(out var decayValue))
        {
            wearDecayPermille = decayValue;
        }
        var wearIntervalTicks = wearDecayPermille > 0
            ? Math.Max(1, 1000 / wearDecayPermille)
            : 0;
        var constructionSystem = generatedWorld is null
            ? null
            : new StructureConstructionSystem(generatedWorld.Grid, templates, wearIntervalTicks);
        construction = constructionSystem;
        var perceptionSettings = compiledPack is null
            ? null
            : Prism.Content.PerceptionSettingsRuntimeCompiler.Compile(compiledPack);
        var agentLifecycleSystem = generatedWorld is null
            ? null
            : new AgentLifecycleSystem(
                generatedWorld.Grid,
                movementRules ?? new MovementRules([], []),
                perceptionRules,
                perceptionSettings,
                VerifyCaches);
        if (initializeGroundItems)
        {
            agentLifecycleSystem?.InitializeGroundItems(generatedWorld?.InitialGroundItems ?? []);
        }
        agentLifecycle = agentLifecycleSystem;
        if (agentLifecycleSystem is not null &&
            compiledPack?.Parameters is { ValueKind: JsonValueKind.Object } agentParameters &&
            agentParameters.TryGetProperty("agent", out var agentObject) &&
            agentObject.ValueKind == JsonValueKind.Object &&
            agentObject.TryGetProperty("moveBudgetPerTick", out var budgetElement) &&
            budgetElement.TryGetInt32(out var budgetValue) &&
            budgetValue > 0)
        {
            // REV-39 : le budget de déplacement est une règle du pack, pas une constante du code.
            agentLifecycleSystem.MoveBudgetPerTick = budgetValue;
        }
        if (agentLifecycleSystem is not null && constructionSystem is not null)
        {
            agentLifecycleSystem.StructureEffects = new StructureEffectConsumer(constructionSystem);
        }
        var ledger = new MatterLedger();
        if (initializeGroundItems && generatedWorld is not null)
        {
            foreach (var initialStock in generatedWorld.InitialGroundItems
                         .GroupBy(static item => item.Stack.ItemTypeId)
                         .OrderBy(static group => group.Key))
            {
                ledger.SetInitialCount(
                    initialStock.Key,
                    initialStock.Sum(static item => (long)item.Stack.Quantity));
            }
        }
        var stations = new CraftingStationRegistry();
        var containers = new WorldContainerStore();
        var containerDecayRules = compiledPack is null
            ? null
            : ContainerDecayRuntimeCompiler.Compile(compiledPack);
        matterLedgerOut = ledger;
        containerStoreOut = containers;
        stationRegistryOut = stations;
        var macros = new MacroActionSystem();
        var actionDurations = new ActionDurationTracker();
        var deferredResolutions = new DeferredActionResolutions();
        var macroCommandIds = new Dictionary<ulong, string>();
        var eventWheel = new EventWheel();
        var calendar = CreateCalendar(compiledPack);
        var mastery = new MasterySystem(
            compiledPack is null ? null : MasteryRuleRuntimeCompiler.Compile(compiledPack));
        var handlers = new List<IWorldCommandHandler>();
        if (constructionSystem is not null)
        {
            handlers.Add(new StructureConstructionCommandHandler(
                constructionSystem, "DemarrerChantier", agentLifecycleSystem, mastery));
            handlers.Add(new StructureConstructionCommandHandler(
                constructionSystem, "Contribuer", agentLifecycleSystem, mastery));
            handlers.Add(new StructureConstructionCommandHandler(
                constructionSystem, "DefinirAcces", agentLifecycleSystem, mastery));
        }

        if (agentLifecycleSystem is not null)
        {
            handlers.Add(new AgentLifecycleCommandHandler(agentLifecycleSystem, "Incarner"));
            handlers.Add(new AgentLifecycleCommandHandler(agentLifecycleSystem, "Retirer"));
            handlers.Add(new AgentLifecycleCommandHandler(agentLifecycleSystem, "Aller"));
        }

        CropActionRules? cropActionRules = null;
        if (compiledPack is not null && agentLifecycleSystem is not null && generatedWorld is not null)
        {
            var blockRules = BlockActionRuleRuntimeCompiler.Compile(compiledPack);
            var craftingRules = CraftingRuleRuntimeCompiler.Compile(compiledPack);
            cropActionRules = CropActionRuleRuntimeCompiler.Compile(compiledPack);
            var consumptionRules = ConsumptionRuleRuntimeCompiler.Compile(compiledPack);
            foreach (var kind in WorldActionCommandHandler.SupportedKinds)
            {
                handlers.Add(new WorldActionCommandHandler(
                    agentLifecycleSystem,
                    compiledPack,
                    generatedWorld.Grid,
                    blockRules,
                    craftingRules,
                    cropActionRules,
                    consumptionRules,
                    stations,
                    containers,
                    ledger,
                    eventWheel,
                    calendar,
                    mastery,
                    generatedWorld.Seed,
                    kind,
                    actionDurations,
                    constructionSystem is null ? null : new StructureEffectConsumer(constructionSystem),
                    containerDecayRules));
            }

            foreach (var kind in new[] { "ObtenirObjet", "FabriquerMacro", "Cultiver", "Annuler" })
            {
                handlers.Add(new MacroActionCommandHandler(
                    agentLifecycleSystem,
                    compiledPack,
                    generatedWorld.Grid,
                    cropActionRules,
                    macros,
                    macroCommandIds,
                    kind));
            }
        }

        var dispatch = new CommandDispatchPhase(
            handlers,
            durations: actionDurations,
            resolutions: deferredResolutions,
            conflicts: conflicts,
            // PRISM-147 : l'outil de la dernière action réussie est retenu là où l'état de soi
            // est construit. Le dispatch juge le succès (une fois), la vie de l'agent retient le
            // fait, la perception le publie au tick suivant.
            onToolUse: agentLifecycleSystem is null
                ? null
                : (agentId, toolItemTypeId, tick) =>
                    agentLifecycleSystem.RecordSuccessfulToolUse(agentId, toolItemTypeId, tick));
        if (agentLifecycleSystem is not null)
        {
            // REV-58 : l'observation publie ce que fait un agent — l'action différée en vol, lue
            // dans la seule table qui la détient, puis l'ordre de déplacement. Aucune copie d'état
            // et aucune décision : la donnée remonte par le chemin normal de l'observation.
            agentLifecycleSystem.DeferredEngagement = dispatch.ReadEngagement;
        }

        var actionState = new WorldActionStateTickPhase(ledger, stations, containers, mastery);
        var updates = ReadUpdatesSettings(compiledPack?.Parameters);
        var randomTicksPerRegion = updates.Enabled ? updates.TicksPerRegion : 0;
        GrassSpreadRule? grassSpreadRule = null;
        if (compiledPack is { } pack &&
            pack.Registries.Materials.TryGetId("grass", out _) &&
            pack.Registries.Materials.TryGetId("dirt", out _))
        {
            grassSpreadRule = GrassSpreadRuleRuntimeCompiler.Compile(pack);
        }

        var randomUpdates = new RandomUpdatesTickPhase(
            generatedWorld?.Grid,
            generatedWorld?.Seed ?? 0,
            randomTicksPerRegion,
            grassSpreadRule);
        var macroActions = new MacroActionTickPhase(
            macros,
            agentLifecycleSystem,
            compiledPack,
            generatedWorld?.Grid,
            cropActionRules,
            compiledPack is null ? null : BlockActionRuleRuntimeCompiler.Compile(compiledPack),
            containers,
            macroCommandIds,
            handlers,
            actionDurations,
            deferredResolutions,
            dispatch);
        var perturbations = compiledPack is null
            ? Array.Empty<WorldPerturbationRule>()
            : WorldPerturbationCompiler.Compile(compiledPack);
        var phases = Enum.GetValues<WorldTickPhase>()
            .Select(phase => phase switch
            {
                WorldTickPhase.Receive => (IWorldTickPhaseHandler)dispatch.ReceivePhase,
                WorldTickPhase.Lifecycle => new AgentLifecycleTickPhase(agentLifecycleSystem, ledger),
                WorldTickPhase.Arbitration => actionState,
                WorldTickPhase.StartOrCancelActions => dispatch,
                WorldTickPhase.AdvanceMacroActions => macroActions,
                WorldTickPhase.ApplyWrites => new ApplyWorldWritesTickPhase(),
                WorldTickPhase.ScheduledUpdates => new ScheduledUpdatesTickPhase(
                    new CropGrowthTickPhase(
                        generatedWorld?.Grid,
                        eventWheel,
                        generatedWorld?.Seed ?? 0,
                        calendar,
                        cropActionRules?.CropRules.Select(static rule => rule.Growth).ToArray() ?? []),
                    generatedWorld?.Grid,
                    perturbations),
                WorldTickPhase.RandomUpdates => randomUpdates,
                WorldTickPhase.Perception => new AgentPerceptionTickPhase(
                    agentLifecycleSystem, constructionSystem, mastery, calendar),
                WorldTickPhase.WearExpiryAndConstruction => new StructureConstructionTickPhase(
                    constructionSystem,
                    containers,
                    ledger,
                    constructionSystem is null ? null : new StructureEffectConsumer(constructionSystem),
                    containerDecayRules),
                WorldTickPhase.Calendar => new CalendarEventTickPhase(calendar),
                _ => new NoOpWorldTickPhase(phase),
            });
        return new OrderedWorldHost(phases);
    }

    private static WorldCalendar CreateCalendar(CompiledContentPack? pack)
    {
        var dayLengthTicks = ReadTimeParameter(pack?.Parameters, "dayLengthTicks", 480);
        var seasonLengthDays = ReadTimeParameter(pack?.Parameters, "seasonLengthDays", 4);
        return new WorldCalendar(dayLengthTicks, seasonLengthDays);
    }

    private static int ReadTimeParameter(JsonElement? parameters, string name, int defaultValue)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } root ||
            !root.TryGetProperty("time", out var time))
        {
            return defaultValue;
        }

        if (time.ValueKind != JsonValueKind.Object ||
            !time.TryGetProperty(name, out var value) ||
            !value.TryGetInt32(out var result) ||
            result <= 0)
        {
            throw new InvalidOperationException($"The compiled time.{name} parameter must be positive.");
        }

        return result;
    }

    /// <summary>
    /// REV-04 V2 : a profile states the capability instead of leaving it implied. A pack whose
    /// <c>params.json</c> has no <c>updates</c> group never starts, and the refusal names the file and
    /// the key. Packs that already declare random ticks keep their behaviour (<c>enabled</c> defaults
    /// to 1), so no existing world changes.
    /// </summary>
    private static void RequireRandomUpdatesCapability(CompiledContentPack pack)
    {
        if (pack.Parameters is not { ValueKind: JsonValueKind.Object } parameters)
        {
            return;
        }

        if (!parameters.TryGetProperty("updates", out var updates) ||
            updates.ValueKind != JsonValueKind.Object)
        {
            throw new HostLifecycleException(
                "updates.required",
                "params.json: 'updates.enabled' is required (0 or 1); the profile declares no random-updates capability.");
        }
    }

    /// <summary>
    /// Reads the random-updates capability. <c>updates.enabled</c> (integer 0 or 1) gates the phase
    /// when the pack declares it (REV-04 V1) ; an absent flag inside a present <c>updates</c> group
    /// is 1, as the normative documents state. The compiler refuses a flag that is not 0 or 1, and a
    /// host refuses one it cannot read. An active capability without
    /// <c>updates.randomTicksPerRegionPerTick</c> is refused with <c>updates.parameter_missing</c>
    /// (REV-04 V2, T5) instead of silently running with zero ticks.
    /// </summary>
    private static (bool Enabled, int TicksPerRegion) ReadUpdatesSettings(JsonElement? parameters)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } root ||
            !root.TryGetProperty("updates", out var updates) ||
            updates.ValueKind != JsonValueKind.Object)
        {
            return (true, 0);
        }

        var enabled = true;
        if (updates.TryGetProperty("enabled", out var flag))
        {
            if (flag.ValueKind != JsonValueKind.Number ||
                !flag.TryGetInt32(out var flagValue) ||
                flagValue is not (0 or 1))
            {
                throw new InvalidOperationException(
                    "Compiled parameter 'updates.enabled' must be the integer 0 or 1.");
            }

            enabled = flagValue == 1;
        }

        if (!updates.TryGetProperty("randomTicksPerRegionPerTick", out var value))
        {
            if (enabled)
            {
                throw new HostLifecycleException(
                    "updates.parameter_missing",
                    "params.json: 'updates.enabled' is 1 but 'updates.randomTicksPerRegionPerTick' is missing.");
            }

            return (false, 0);
        }

        if (value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt32(out var ticks) ||
            ticks < 0)
        {
            throw new InvalidOperationException(
                "Compiled parameter 'updates.randomTicksPerRegionPerTick' must be a non-negative integer.");
        }

        return (enabled, ticks);
    }

    private static ContentPackDefinition? ToContentDefinition(CompiledContentPack? pack) =>
        pack is null
            ? null
            : new ContentPackDefinition(
                pack.Manifest,
                pack.Tags,
                pack.Materials,
                pack.Items,
                pack.Recipes,
                pack.Templates,
                pack.GrowthRules,
                pack.Effects,
                pack.Parameters);

    private sealed record PersistedWorldState(
        int FormatVersion,
        GeneratedWorldSnapshot World,
        ContentPackDefinition? ContentDefinition);

    private sealed class NoOpWorldTickPhase(WorldTickPhase phase) : IWorldTickPhaseHandler
    {
        public WorldTickPhase Phase => phase;
        public void Execute(WorldTickContext context) => ArgumentNullException.ThrowIfNull(context);
    }
}

public sealed class HostLifecycleException(string errorCode, string message) : InvalidOperationException(message)
{
    public string ErrorCode { get; } = errorCode;
}

public sealed class ReadStreamSubscription : IAsyncDisposable
{
    private readonly ChannelReader<ReadStreamEnvelope> _reader;
    private readonly Action _unsubscribe;

    internal ReadStreamSubscription(ChannelReader<ReadStreamEnvelope> reader, Action unsubscribe)
    {
        _reader = reader;
        _unsubscribe = unsubscribe;
    }

    public IAsyncEnumerable<ReadStreamEnvelope> ReadAllAsync(CancellationToken cancellationToken = default) =>
        _reader.ReadAllAsync(cancellationToken);

    public ValueTask DisposeAsync()
    {
        _unsubscribe();
        return ValueTask.CompletedTask;
    }
}

internal sealed class ReadStreamHub
{
    private readonly object _gate = new();
    private readonly int _capacity;
    private readonly HashSet<Channel<ReadStreamEnvelope>> _subscribers = [];
    private long _sequence;

    public ReadStreamHub(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    /// <summary>Nombre d'abonnés au flux de lecture (diagnostic de profilage).</summary>
    public int SubscriberCount
    {
        get
        {
            lock (_gate)
            {
                return _subscribers.Count;
            }
        }
    }

    public ReadStreamSubscription Subscribe(JsonElement snapshot)
    {
        var channel = Channel.CreateBounded<ReadStreamEnvelope>(new BoundedChannelOptions(_capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
        });
        lock (_gate)
        {
            _subscribers.Add(channel);
            channel.Writer.TryWrite(CreateEnvelope("world_snapshot", snapshot));
        }

        return new ReadStreamSubscription(channel.Reader, () =>
        {
            lock (_gate)
            {
                _subscribers.Remove(channel);
                channel.Writer.TryComplete();
            }
        });
    }

    public void Publish(string kind, JsonElement payload, Func<JsonElement> snapshotFactory)
    {
        ArgumentNullException.ThrowIfNull(snapshotFactory);
        lock (_gate)
        {
            var envelope = CreateEnvelope(kind, payload);
            ReadStreamEnvelope? snapshotEnvelope = null;
            foreach (var subscriber in _subscribers)
            {
                if (subscriber.Writer.TryWrite(envelope))
                {
                    continue;
                }

                while (subscriber.Reader.TryRead(out _))
                {
                }

                snapshotEnvelope ??= CreateEnvelope("world_snapshot", snapshotFactory());
                subscriber.Writer.TryWrite(snapshotEnvelope);
            }
        }
    }

    private ReadStreamEnvelope CreateEnvelope(string kind, JsonElement payload) =>
        new(
            ProtocolVersion.Current.ToString(),
            _sequence++,
            payload.TryGetProperty("tick", out var tick) && tick.TryGetInt64(out var value)
                ? value
                : payload.TryGetProperty("lastCompletedTick", out var lastTick) && lastTick.TryGetInt64(out value)
                    ? value
                    : -1,
            kind,
            payload.Clone());
}
