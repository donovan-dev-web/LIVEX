using System.Text.Json;
using Prism.Core.Accounting;
using Prism.Core.Actions;
using Prism.Core.Diagnostics;
using Prism.Core.Perception;
using Prism.Core.Navigation;

namespace Prism.Core.World;

public sealed record AgentEntitySnapshot(
    ulong AgentId,
    AgentPosition Position,
    AgentBodyProfile Profile,
    AgentItemStack[] Inventory);

public sealed record AgentPerceptionSnapshot(ulong AgentId, PerceptionFrame Frame);

public sealed record AgentSpoilage(ulong AgentId, Accounting.SpoilageEvent Spoilage);

public sealed record MoveOrderStatus(
    ulong AgentId,
    string CommandId,
    bool Completed,
    string? ErrorCode,
    int StepsRemaining,
    BlockCoordinate Target);

public sealed class AgentLifecycleSystem
{
    private const int CheckpointVersion = 4;

    /// <summary>Pas le plus cher (diagonal hors chemin) : plafond d'un pas (REV-39).</summary>
    private const int MaximumStepCost = 1414;

    /// <summary>Borne d'un appel de déplacement : un pas par case du chemin, jamais plus.</summary>
    private const int MaximumStepsPerCall = 64;
    private static readonly JsonSerializerOptions CheckpointJsonOptions = new(JsonSerializerDefaults.Web);

    private readonly WorldGrid _world;
    private StructureEffectConsumer? _structureEffects;
    private MovementGraph _movement;

    // Étiquettes de composantes (REV-113) : la connexité est un fait du terrain.
    // Recalculées seulement quand la grille change.
    private ComponentLabels? _components;
    private readonly PerceptionSystem _perception;

    /// <summary>
    /// Index spatial du voisinage, reconstruit une fois par <see cref="ObserveAgents"/> : sans lui,
    /// chaque agent parcourait tous les agents et copiait tous les objets au sol du monde
    /// (PRISM-141). Il ne filtre que des candidats, jamais des entrées : l'ensemble observé reste
    /// celui d'un balayage complet.
    /// </summary>
    private readonly PerceptionSpatialIndex _perceptionIndex = new();

    /// <summary>
    /// <c>PRISM_PERCEPTION_FULL_SCAN=1</c> force l'ancien balayage complet (PRISM-141). Le chemin
    /// ne rend pas d'entrées différentes — un test compare les deux — il sert à mesurer le gain
    /// sur le même binaire, donc sans confondre l'effet avec la dérive d'une machine partagée.
    /// </summary>
    private static readonly bool FullPerceptionScan =
        Environment.GetEnvironmentVariable("PRISM_PERCEPTION_FULL_SCAN") == "1";
    private readonly bool _verifyCaches;
    private PerceptionRules? _perceptionRules;
    private readonly PerceptionSettings _perceptionSettings;
    private AgentRegistry _agents = new();
    private GroundItemStore _groundItems = new();
    private readonly SortedDictionary<ulong, MoveOrderState> _moveOrders = [];
    private long _revision;

    /// <summary>
    /// Chemin déjà calculé vers une cible, par agent. Sans ce cache, chaque pas
    /// d'un agent relançait une recherche A* complète (budget : le monde entier),
    /// et une cible inatteignable épuisait ce budget à chaque tick — 1,9 s/tick
    /// mesuré à 100 agents en production.
    /// <para>
    /// PRISM-104 : l'entrée ne porte plus la révision globale du monde mais
    /// <see cref="RegionReadSet"/>, l'ensemble des régions que la recherche a lues. C'est la
    /// condition exacte de validité : un résultat d'A* dépend de chaque case qu'il a
    /// <em>évaluée</em>, pas seulement des cases du chemin retenu, et une région est invalidée
    /// en bloc dès qu'une de ses cases est écrite. Une révision globale périmait le chemin de
    /// <b>tous</b> les agents à chaque minage, donc chaque tick en production relançait toutes
    /// les recherches ; une invalidation par le seul chemin retenu aurait été trop étroite et
    /// aurait changé des trajectoires en silence.
    /// </para>
    /// <para>
    /// PRISM-109 : l'entrée retient aussi la <b>case de départ</b> de la recherche. Un échec n'est
    /// vrai que depuis cette case ; <see cref="StartMoveOrder"/> déplace l'agent sans passer par ce
    /// cache, donc réutiliser un échec depuis une autre case aurait fait renoncer un agent à une
    /// route qui existe de là où il se trouve.
    /// </para>
    /// </summary>
    private readonly Dictionary<ulong, CachedPath> _paths = [];

    /// <summary>
    /// Champs de distance par classe de cible (PRISM-143). Caches par (classe, revision du monde) :
    /// un champ survit tant que le monde n'a pas ete ecrit, et est recalcule une seule fois par
    /// classe et par revision, au lieu d'une recherche A* par agent. Active via
    /// <c>PRISM_DISTANCE_FIELDS=1</c> pour ne pas changer les trajectoires existantes tant que
    /// la mesure n'est pas faite.
    /// </summary>
    private readonly Dictionary<string, (long Revision, int SourceHash, DistanceField Field)> _distanceFields = new();

    /// <summary>
    /// Champs de guidage par classe (PRISM-143, lot L6), construits sur le graphe de mouvement.
    /// Distincts de <see cref="_distanceFields"/> : le champ de rejet doit etre exact au sens
    /// strict (une cible declaree injoignable l'est vraiment), donc il reste indexe sur la
    /// revision du monde ; celui de guidage n'est qu'une aide au deplacement, il est rafraichi
    /// au plus une fois par classe et par tick et un refus de pas retombe sur l'A*. La entree
    /// conserve l'instance du champ pour reutiliser son tableau, au lieu d'allouer 256 Kio par
    /// classe et par recalcul.
    /// </summary>
    private readonly Dictionary<string, (int SourceHash, long Revision, long Tick, DistanceField Field)> _guidanceFields = new();

    public static DistanceFieldMode ParseDistanceFieldMode(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "1" or "on" or "reject" or "rejection" => DistanceFieldMode.Rejection,
        "2" or "movement" or "guidance" => DistanceFieldMode.Guidance,
        _ => DistanceFieldMode.Off,
    };

    /// <summary>
    /// Mode des champs de distance (PRISM-143). Lu depuis <c>PRISM_DISTANCE_FIELDS</c> a la
    /// construction, puis reglable (tests et harnais de mesure) : <c>1</c> = rejet seul,
    /// <c>movement</c> = rejet + guidage.
    /// </summary>
    public DistanceFieldMode DistanceFields { get; set; } = ParseDistanceFieldMode(
        Environment.GetEnvironmentVariable("PRISM_DISTANCE_FIELDS"));

    /// <summary>Champs de guidage construits depuis la creation (diagnostic, jamais lu par la simulation).</summary>
    public long DistanceFieldBuilds { get; private set; }

    /// <summary>Pas effectues en descendant un champ de guidage (diagnostic).</summary>
    public long GuidanceSteps { get; private set; }

    /// <summary>Pas de guidage refuses par le graphe, retombes sur l'A* (diagnostic).</summary>
    public long GuidanceFallbacks { get; private set; }
    /// <summary>
    /// Résultats de recherche partagés par tous les agents (PRISM-104). Deux agents qui
    /// interrogent la même (case de départ, cible) ne développent plus les nœuds deux fois, et
    /// une entrée survit tant qu'aucune région lue n'a été écrite — au lieu de mourir à la
    /// première écriture du monde.
    /// </summary>
    private readonly PathfindingCache _searchCache = new(PathCacheCapacity);

    /// <summary>
    /// Compteurs exposés au profil opt-in : recherches exécutées, servies par le cache, nœuds
    /// développés, échecs et budgets épuisés (PRISM-104).
    /// </summary>
    private readonly PathfindingMetrics _pathfinding = new();

    private const int PathCacheCapacity = 4096;

    /// <remarks>
    /// <c>verifyCaches</c> is <c>PRISM_VERIFY_CACHES=1</c> (PRISM-108): the perception window and
    /// the <c>CanStandAt</c> memo recompute themselves without their memo and fail on the first
    /// divergence. Off by default, and free when off.
    /// </remarks>
    public AgentLifecycleSystem(
        WorldGrid world,
        MovementRules rules,
        PerceptionRules? perceptionRules = null,
        PerceptionSettings? perceptionSettings = null,
        bool verifyCaches = false)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(rules);
        _world = world;
        _verifyCaches = verifyCaches;
        _perception = new PerceptionSystem(verifyCaches);
        _movement = new MovementGraph(
            world, rules, () => _structureEffects?.GetActiveEffects() ?? [], verifyCaches);
        _perceptionRules = perceptionRules;
        _perceptionSettings = perceptionSettings ?? new PerceptionSettings();
        _perceptionSettings.Validate();
    }

    public StructureEffectConsumer? StructureEffects
    {
        get => _structureEffects;
        set => _structureEffects = value;
    }

    /// <summary>
    /// Ce que fait un agent, quand ce système ne le sait pas lui-même : l'action différée en vol,
    /// que seule la phase de dispatch détient (REV-58). Posée par l'hôte ; lue pour l'observation,
    /// jamais pour une décision.
    /// </summary>
    public Func<ulong, AgentEngagement?>? DeferredEngagement { get; set; }

    public int AgentCount => _agents.Count;
    public int GroundItemCount => _groundItems.Count;
    public int MoveOrderCount => _moveOrders.Count;
    public long Revision => _revision;

    /// <summary>
    /// Compteurs de recherche de chemin (PRISM-104), lus par le profil opt-in. Cumulés depuis la
    /// création du système ; <see cref="PathfindingMetricsSnapshot"/> se soustrait pour obtenir le
    /// delta d'un tick.
    /// </summary>
    public PathfindingMetrics Pathfinding => _pathfinding;

    /// <summary>Cache de chemins partagé par les agents, pour le profil (hits / invalidations).</summary>
    public PathCacheStatistics PathCache => _searchCache.Statistics;

    public AgentEntitySnapshot[] SnapshotAgents() =>
        _agents.Agents
            .Select(agent => new AgentEntitySnapshot(
                agent.AgentId,
                agent.Position,
                agent.Profile,
                agent.Inventory.Snapshot().ToArray()))
            .ToArray();

    public GroundItem[] SnapshotGroundItems() => _groundItems.Snapshot().ToArray();

    /// <summary>
    /// Positions only, without copying an inventory per agent. The host reads them once per tick
    /// to count cells shared by several agents (REV-03 R6) : <see cref="SnapshotAgents"/> copies
    /// every inventory, which a diagnostic must not pay at each tick. Nothing in the simulation
    /// calls this method.
    /// </summary>
    public (ulong AgentId, BlockCoordinate Cell)[] SnapshotAgentCells() =>
        _agents.Agents
            .Select(agent => (agent.AgentId, new BlockCoordinate(
                agent.Position.CellX, agent.Position.CellY, agent.Position.FeetZ)))
            .ToArray();

    public void InitializeGroundItems(IReadOnlyList<InitialGroundItemSpawn> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (_agents.Count != 0 || _groundItems.Count != 0 || _moveOrders.Count != 0 || _revision != 0)
        {
            throw new InvalidOperationException("Initial ground items can only be loaded into a new lifecycle system.");
        }

        foreach (var item in items)
        {
            if (item.Position.X < 0 ||
                item.Position.X >= _world.Width ||
                item.Position.Y < 0 ||
                item.Position.Y >= _world.Height ||
                item.Position.Z < 0 ||
                item.Position.Z >= _world.VerticalSize ||
                !item.Stack.HasValidState)
            {
                throw new InvalidDataException("Initial ground item has an invalid position or stack.");
            }
        }

        foreach (var item in items)
        {
            _groundItems.AddItem(item.Stack, item.Position);
        }

        if (items.Count > 0)
        {
            _revision++;
        }
    }

    public bool TryGetAgent(ulong agentId, out AgentBody? agent) =>
        _agents.TryGet(agentId, out agent);

    /// <summary>
    /// Enregistre l'outil d'une action réussie (PRISM-147). Appelée depuis l'unique endroit qui
    /// juge le succès (le dispatch des commandes) ; elle ne juge rien et ne décide rien : elle
    /// retient un fait. Un agent inconnu est ignoré — un refus de commande le signale déjà.
    /// </summary>
    public void RecordSuccessfulToolUse(ulong agentId, ushort toolItemTypeId, long tick)
    {
        if (_agents.TryGet(agentId, out var agent) && agent is not null)
        {
            agent.LastToolUse = new LastToolUseObservation(toolItemTypeId, tick);
        }
    }

    public bool HasPerceivedBlock(ulong agentId, BlockCoordinate position) =>
        _perception.HasPerceivedBlock(agentId, position);

    public bool HasPerceivedAgent(ulong observerAgentId, ulong targetAgentId) =>
        _perception.HasPerceivedAgent(observerAgentId, targetAgentId);

    public IReadOnlyList<PerceptionEntry> GetPerceivedEntries(ulong agentId) =>
        _perception.GetPerceivedEntries(agentId);

    /// <summary>
    /// Avance l'agent vers <paramref name="target"/> tant que son budget de déplacement le permet
    /// (REV-39) : plusieurs pas dans le même tick, dans la limite du budget accumulé. Un pas coûte
    /// 1 000 en cardinal, 1 414 en diagonal, divisé par <c>PathSpeedupPermille</c> quand les deux
    /// cases sont sur un chemin. Un budget épuisé n'est pas un échec : la méthode rend
    /// <see langword="true"/> avec <paramref name="steps"/> à zéro, et l'appelant réessaiera au
    /// tick suivant. Seuls un agent inconnu, une route absente et une arête disparue sont des
    /// échecs.
    /// </summary>
    public bool TryMoveToward(
        ulong agentId,
        BlockCoordinate target,
        out string? errorCode,
        out int steps)
    {
        errorCode = null;
        steps = 0;
        if (!_agents.TryGet(agentId, out var agent))
        {
            errorCode = "agent_not_found";
            return false;
        }

        if (_paths.TryGetValue(agentId, out CachedPath? cached) &&
            !cached.Reads.IsStillValid(_world))
        {
            _paths.Remove(agentId);
            cached = null;
        }

        if (cached is not null && cached.Target == target && cached.Failed)
        {
            // Un échec ne vaut que depuis la case où la recherche est partie : un ordre de
            // déplacement (`IssueMoveOrder`) écrit la position sans toucher `_paths`, et la
            // route absente d'ici peut exister de là-bas. La case de départ fait donc partie
            // de la clé de validité, comme la cible et les régions lues.
            if (cached.StartX == agent!.Position.CellX &&
                cached.StartY == agent.Position.CellY)
            {
                if (_verifyCaches)
                {
                    VerifyCachedPath(agentId, cached);
                }

                errorCode = cached.ErrorCode;
                return false;
            }
        }

        for (var guard = 0; guard < MaximumStepsPerCall; guard++)
        {
            if (agent!.Position.CellX == target.X && agent.Position.CellY == target.Y)
            {
                return true;
            }

            // Le chemin est une suite de cases déjà validée : on ne repart de la
            // position courante toute la suite n'est plus la bonne.
            if (cached is not null && cached.Target == target && !cached.Failed &&
                cached.Offset < cached.Cells.Length &&
                cached.Cells[cached.Offset].X == agent.Position.CellX &&
                cached.Cells[cached.Offset].Y == agent.Position.CellY)
            {
                if (_verifyCaches)
                {
                    VerifyCachedPath(agentId, cached);
                }

                if (cached.Cells.Length - cached.Offset <= 1)
                {
                    return true;
                }

                var step = cached.Cells[cached.Offset + 1];
                if (!_movement.TryGetStepCost(
                        agent.Position.CellX, agent.Position.CellY, step.X, step.Y, out var cost))
                {
                    errorCode = "step_blocked";
                    return false;
                }

                if (!agent.TrySpendMoveBudget(cost))
                {
                    // Budget épuisé : pas un échec, l'agent reprendra au tick suivant.
                    return true;
                }

                EnsureRevisionAvailable();
                agent.Position = AgentPosition.AtCell(step.X, step.Y, step.FeetZ);
                _revision++;
                cached.Offset++;
                steps++;
                continue;
            }

            var startX = agent.Position.CellX;
            var startY = agent.Position.CellY;
            var path = AStarPathfinder.FindPath(
                _movement,
                startX,
                startY,
                target.X,
                target.Y,
                MoveSearchNodes(startX, startY, target),
                _searchCache,
                _pathfinding);
            if (path.Status != PathfindingStatus.Found)
            {
                errorCode = path.Status == PathfindingStatus.NodeBudgetExceeded
                    ? "path_budget_exceeded"
                    : "path_not_found";

                // REV-85 : un refus ne dit pas si la cible était atteignable. La trace rejoue la
                // recherche au budget du monde et écrit le chiffre qui tranche (inerte sans
                // PRISM_DEBUG_PATH=1).
                if (path.Status == PathfindingStatus.NodeBudgetExceeded)
                {
                    PathDiagnostics.Record(
                        agentId,
                        startX,
                        startY,
                        target,
                        MoveSearchNodes(startX, startY, target),
                        path.ExpandedNodes,
                        _movement);
                }

                // Un échec ne dépend que des régions lues et de la cible : le mémoriser
                // évite de relancer la même recherche impossible à chaque tick. Un échec
                // sans lecture (`Reads` nul) n'a lancé aucune recherche — la cible n'est
                // pas une case où l'on peut se tenir —, donc il n'y a rien à mémoriser :
                // le refus est rendu par le même `GetNode` bon marché au tick suivant.
                if (path.Reads is { } failureReads)
                {
                    _paths[agentId] = new CachedPath(
                        target, startX, startY, failureReads, [], 0, true, errorCode);
                }

                return false;
            }

            var reads = path.Reads ?? throw new InvalidOperationException(
                "A path search that found a route must report the regions it read.");

            cached = new CachedPath(
                target,
                startX,
                startY,
                reads,
                path.Path.Select(static cell => (cell.X, cell.Y, cell.FeetZ)).ToArray(),
                0,
                false,
                null);
            _paths[agentId] = cached;

            if (cached.Cells.Length <= 1)
            {
                return true;
            }
        }

        return true;
    }

    /// <summary>
    /// PRISM-108 : rejoue un résultat mémorisé depuis <em>sa propre</em> case de départ et lève à la
    /// première différence.
    /// </summary>
    /// <remarks>
    /// La vérification part de la case d'origine, pas de la case courante : A* est déterministe à
    /// graphe, départ, cible et budget identiques, donc le rejeu doit rendre exactement le chemin
    /// mémorisé — y compris les égalités de coût. Une recherche relancée depuis la case courante
    /// pourrait légitimement rendre un autre suffixe de même coût (l'ordre de la file dépend de
    /// l'historique d'exploration) et signaler une faute qui n'en est pas une.
    /// <para>
    /// Ce que la vérification attrape est précisément l'invalidation trop étroite : si une écriture
    /// a changé une région absente de <see cref="RegionReadSet"/>, l'ensemble lu reste valide, le
    /// chemin mémorisé est suivi, mais le rejeu ne le retrouve plus. C'est le seul défaut de cette
    /// optimisation qui ne se voit pas autrement.
    /// </para>
    /// </remarks>
    private void VerifyCachedPath(ulong agentId, CachedPath cached)
    {
        var fresh = AStarPathfinder.FindPath(
            _movement,
            cached.StartX,
            cached.StartY,
            cached.Target.X,
            cached.Target.Y,
            MoveSearchNodes(cached.StartX, cached.StartY, cached.Target));

        var location =
            $"({cached.StartX},{cached.StartY}) -> ({cached.Target.X},{cached.Target.Y})";

        if (cached.Failed)
        {
            var expected = cached.ErrorCode == "path_budget_exceeded"
                ? PathfindingStatus.NodeBudgetExceeded
                : PathfindingStatus.NotFound;
            if (fresh.Status != expected)
            {
                throw new CacheVerificationException(
                    "lifecycle.pathCache",
                    _movement.Tick,
                    agentId,
                    location,
                    $"the memo holds the failure '{cached.ErrorCode}', a fresh search answers " +
                    $"{DescribePathStatus(fresh.Status)}");
            }

            return;
        }

        if (fresh.Status != PathfindingStatus.Found)
        {
            throw new CacheVerificationException(
                "lifecycle.pathCache",
                _movement.Tick,
                agentId,
                location,
                $"the memo holds a route of {cached.Cells.Length} cells, a fresh search answers " +
                $"{DescribePathStatus(fresh.Status)}");
        }

        if (fresh.Path.Count != cached.Cells.Length)
        {
            throw new CacheVerificationException(
                "lifecycle.pathCache",
                _movement.Tick,
                agentId,
                location,
                $"the memo holds a route of {cached.Cells.Length} cells, a fresh search " +
                $"returns {fresh.Path.Count}");
        }

        for (var index = 0; index < cached.Cells.Length; index++)
        {
            var memoized = cached.Cells[index];
            var replayed = fresh.Path[index];
            if (memoized.X != replayed.X ||
                memoized.Y != replayed.Y ||
                memoized.FeetZ != replayed.FeetZ)
            {
                throw new CacheVerificationException(
                    "lifecycle.pathCache",
                    _movement.Tick,
                    agentId,
                    location,
                    $"the memo steps through ({memoized.X},{memoized.Y},{memoized.FeetZ}) at " +
                    $"index {index}, a fresh search through " +
                    $"({replayed.X},{replayed.Y},{replayed.FeetZ})");
            }
        }
    }

    private static string DescribePathStatus(PathfindingStatus status) => status switch
    {
        PathfindingStatus.Found => "Found",
        PathfindingStatus.NotFound => "NotFound",
        _ => "NodeBudgetExceeded",
    };

    /// <summary>
    /// The approach cell already chosen for an (agent, block) pair. <see cref="FindApproachCell"/>
    /// is recomputed from the agent's position, so as the agent walks the "nearest" neighbour
    /// flips between two cells of a cliff: the macro then emitted a <c>Move</c> per tick, each one
    /// a fresh A* search, and the agent shuttled between two altitudes for the rest of the run
    /// (0,7 s/tick measured on R1). Keeping the first approach cell makes the walk monotone; a cell
    /// that turns out unreachable fails once and the macro exhausts the source instead of looping.
    /// </summary>
    private readonly Dictionary<(ulong AgentId, BlockCoordinate Block), BlockCoordinate> _approachCells = [];

    /// <summary>Chemin mémorisé vers une cible, ou échec mémorisé tant que ses régions sont intactes.</summary>
    private sealed record CachedPath(
        BlockCoordinate Target,
        int StartX,
        int StartY,
        RegionReadSet Reads,
        (int X, int Y, int FeetZ)[] Cells,
        int Offset,
        bool Failed,
        string? ErrorCode)
    {
        public int Offset { get; set; } = Offset;
    }

    /// <summary>
    /// Budget d'une recherche : le monde entier. Une recherche vers une cible inatteignable
    /// explore le monde complet (65 536 nœuds, ~350 ms) ; neuf agents dans ce cas suffisaient à
    /// porter le tick couplé à 3 000 ms (REV-42, 10 décembre 2026).
    /// </summary>
    private int MaximumSearchNodes => Math.Max(1, checked(_world.Width * _world.Height));

    /// <summary>
    /// Étiquettes de composantes du terrain (REV-113), recalculées quand la grille
    /// change. La connexité ne dépend pas du nombre de nœuds visités.
    /// </summary>
    private ComponentLabels EnsureComponents()
    {
        if (_components is null || _components.Revision != _world.Revision)
        {
            _components = ComponentLabels.Build(_world, _movement);
        }

        return _components;
    }

    /// <summary>
    /// Budget d'une recherche de <b>déplacement</b>, proportionnel à la distance à vol d'oiseau
    /// (REV-42, décision du propriétaire du 10 décembre 2026). Le 10 novembre 2026, une borne de
    /// ce type avait été retirée : elle cassait deux empreintes de campagne (graines 1 et 3, bot
    /// <c>random</c>) parce qu'elle refusait des recherches qui auraient abouti. Le propriétaire a
    /// autorisé la réécriture de ces deux empreintes, et la borne est calibrée large pour ne
    /// couper que les explorations sans issue : 64 nœuds par bloc de distance plus 1 024.
    /// </summary>
    private int MoveSearchNodes(int startX, int startY, BlockCoordinate target)
    {
        int dx = Math.Abs(target.X - startX);
        int dy = Math.Abs(target.Y - startY);
        int distance = Math.Max(dx, dy);
        // 256 nœuds par bloc depuis REV-43 : dans une forêt dense, un trajet de 100 blocs
        // consomme plus de six nœuds par bloc ; 64 refusait des routes qui aboutissaient
        // (474 `path_budget_exceeded` sur 500 ticks, agents bloqués loin de leur gisement).
        long budget = 1_024L + (256L * distance);
        return (int)Math.Min(MaximumSearchNodes, budget);
    }

    /// <summary>
    /// Allocation de déplacement d'un tick, en milli-blocs, lue dans le pack
    /// (<c>agent.moveBudgetPerTick</c>).
    /// </summary>
    public int MoveBudgetPerTick { get; set; } = 1000;

    private long _budgetTick = -1;

    /// <summary>
    /// Crédite une fois par tick le budget de déplacement de chaque agent (REV-39) :
    /// <c>SpeedPermille × MoveBudgetPerTick / 1000</c>, plafonné à une allocation plus un pas
    /// maximal. Le plafond borne ce qu'un agent immobile peut accumuler sans jamais interdire un
    /// pas diagonal. Un second appel dans le même tick ne crédite rien.
    /// </summary>
    public void BeginTick(long tick)
    {
        if (_budgetTick == tick)
        {
            return;
        }

        _budgetTick = tick;
        ProbeResourcesAtTick(tick);
        foreach (var agent in _agents.Agents)
        {
            var allowance = (long)agent.Profile.SpeedPermille * MoveBudgetPerTick / 1000;
            agent.CreditMoveBudget(allowance, allowance + MaximumStepCost);
        }
    }

    /// <summary>
    /// Sonde de mesure (REV-88) : au tick demandé, pour chaque agent, trouve la case d'eau la plus
    /// proche et la pile de nourriture la plus proche, et écrit si elles appartiennent à sa
    /// composante. Inerte sans <c>PRISM_DEBUG_PATH=1</c> et hors des ticks de mesure.
    /// </summary>
    public void ProbeResourcesAtTick(long tick)
    {
        if (!PathDiagnostics.IsEnabled || tick != 250)
        {
            return;
        }

        var liquids = _movement.Rules.LiquidMaterials;
        var water = new List<(int X, int Y)>();
        for (int y = 0; y < _world.Height; y++)
        {
            for (int x = 0; x < _world.Width; x++)
            {
                SurfaceColumn column = _world.GetSurfaceColumn(x, y);
                if (liquids.Contains(column.MaterialId))
                {
                    water.Add((x, y));
                    continue;
                }

                // L'eau est posée en surcharge au-dessus du sol (mare, mer).
                bool wet = false;
                for (int dz = -1; dz <= 2 && !wet; dz++)
                {
                    if (_world.TryGetBlockOverride(
                            new BlockCoordinate(x, y, column.SurfaceZ + dz), out var block)
                        && !block.IsAir && liquids.Contains(block.MaterialId))
                    {
                        wet = true;
                    }
                }

                if (wet)
                {
                    water.Add((x, y));
                }
            }
        }

        var food = _groundItems.Snapshot()
            .Select(static item => (item.Position.X, item.Position.Y))
            .Distinct()
            .ToList();

        foreach (AgentBody agent in _agents.Agents)
        {
            ProbeNearest(agent, water, "water");
            ProbeNearest(agent, food, "food");
        }
    }

    private void ProbeNearest(AgentBody agent, List<(int X, int Y)> cells, string kind)
    {
        if (cells.Count == 0)
        {
            return;
        }

        int startX = agent.Position.CellX;
        int startY = agent.Position.CellY;
        (int X, int Y) nearest = cells[0];
        int best = int.MaxValue;
        foreach (var cell in cells)
        {
            int distance = Math.Max(Math.Abs(cell.X - startX), Math.Abs(cell.Y - startY));
            if (distance < best || distance == best && (cell.Y < nearest.Y || cell.Y == nearest.Y && cell.X < nearest.X))
            {
                best = distance;
                nearest = cell;
            }
        }

        var target = new BlockCoordinate(nearest.X, nearest.Y, 0);
        var path = AStarPathfinder.FindPath(
            _movement, startX, startY, nearest.X, nearest.Y, MaximumSearchNodes);
        bool reachable = path.Status == PathfindingStatus.Found;
        int resolvedX = nearest.X;
        int resolvedY = nearest.Y;
        int expanded = path.ExpandedNodes;
        if (!reachable && kind.Equals("water", StringComparison.Ordinal))
        {
            // Pour l'eau seulement : la case atteignable la plus proche, si elle existe.
            if (AStarPathfinder.FindNearestReachable(
                    _movement, startX, startY, nearest.X, nearest.Y, MaximumSearchNodes) is { } reach)
            {
                resolvedX = reach.X;
                resolvedY = reach.Y;
            }
        }

        PathDiagnostics.RecordResolution(
            kind, agent.AgentId, startX, startY, target, reachable, resolvedX, resolvedY, expanded, _movement);
    }

    /// <summary>
    /// Walks one step toward a block the agent has to stand <em>next to</em>.
    /// Mining, harvesting and crafting at a station all require adjacency
    /// (<see cref="BlockActionSystem.IsAdjacent"/>), and the block's own cell is never walkable,
    /// so a path to the block itself can only fail. The nearest walkable neighbour whose feet are
    /// within one level of the block (feet level, head level, or one below) is the cell that makes
    /// the action legal.
    /// </summary>
    public bool TryMoveAdjacentToOneStep(ulong agentId, BlockCoordinate block, out string? errorCode)
    {
        errorCode = null;
        if (!_agents.TryGet(agentId, out var agent))
        {
            errorCode = "agent_not_found";
            return false;
        }

        if (BlockActionSystem.IsAdjacent(agent!.Position, block))
        {
            return true;
        }

        var key = (agentId, block);
        if (!_approachCells.TryGetValue(key, out var target) ||
            !_movement.CanStandAt(target.X, target.Y, out var standingZ) ||
            standingZ != target.Z)
        {
            var approach = FindApproachCell(agent.Position, block);
            if (approach is not { } fresh)
            {
                // No neighbour is standable at the block's height: from here the block cannot be
                // touched at all (an upper tree trunk, a block over a cliff). Reported as a path
                // failure so the macro-action exhausts this source instead of looping on it.
                errorCode = "path_not_found";
                return false;
            }

            target = fresh;
            _approachCells[key] = target;
        }

        var moved = TryMoveToward(agentId, target, out errorCode, out _);
        if (!moved)
        {
            // A target that cannot be reached must not be retried for ever: dropping it lets the
            // next call answer `path_not_found` and the macro move on to another source.
            _approachCells.Remove(key);
        }
        else if (BlockActionSystem.IsAdjacent(agent.Position, block))
        {
            _approachCells.Remove(key);
        }

        return moved;
    }

    /// <summary>Vrai si la colonne (x, y) est dans la composante de marche de l'agent.</summary>
    public bool IsColumnInAgentComponent(ulong agentId, int x, int y)
    {
        if (!_agents.TryGet(agentId, out var agent))
        {
            return false;
        }

        ComponentLabels components = EnsureComponents();
        return components.SameComponent(agent!.Position.CellX, agent.Position.CellY, x, y);
    }

    /// <summary>
    /// The walkable cell from which <paramref name="block"/> is adjacent, or null when none
    /// exists. Deterministic: nearest to the agent, then lowest Y, then lowest X.
    /// </summary>
    public BlockCoordinate? FindApproachCell(AgentPosition position, BlockCoordinate block)
    {
        BlockCoordinate? best = null;
        var bestDistance = long.MaxValue;
        foreach (var (dx, dy) in ApproachOffsets)
        {
            var x = block.X + dx;
            var y = block.Y + dy;
            if (x < 0 || y < 0 || x >= _world.Width || y >= _world.Height)
            {
                continue;
            }

            // The approach cell has to be one the action accepts. <see
            // cref="BlockActionSystem.IsAdjacent"/> is a 3×3×3 cube centred on the feet, so a
            // neighbouring column is adjacent when its feet are at the block's level (dz = 0),
            // one below (block at head level, dz = -1) or one above (block at feet-1, dz = +1).
            // Allowing only { z, z+1 } made head-level blocks unreachable: the block above a tree
            // base, or an ore face one step above the ground beside it, was visible to the agent
            // and adjacent by the action rule, yet no approach cell was ever chosen, so the
            // obtain exhausted it as `path_not_found`.
            if (!_movement.CanStandAt(x, y, out var feetZ) || feetZ < block.Z - 1 || feetZ > block.Z + 1)
            {
                continue;
            }

            var distance = Math.Abs((long)position.CellX - x) + Math.Abs((long)position.CellY - y);
            if (distance < bestDistance ||
                distance == bestDistance && best is { } current &&
                (y < current.Y || y == current.Y && x < current.X))
            {
                best = new BlockCoordinate(x, y, feetZ);
                bestDistance = distance;
            }
        }

        return best;
    }

    // Loi de cible (REV-109) : le contact est le cube 3×3×3 — huit cases autour de
    // la source dans le plan de marche, et |dz| ≤ 1 (vérifié sur les pieds). Ordre
    // déterministe : orthogonales d'abord, puis diagonales.
    private static readonly (int Dx, int Dy)[] ApproachOffsets =
    [
        (0, -1), (-1, 0), (1, 0), (0, 1),
        (-1, -1), (1, -1), (-1, 1), (1, 1),
    ];

    public bool StartMoveOrder(
        ulong agentId,
        string commandId,
        BlockCoordinate target,
        out string? errorCode,
        out int stepCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandId);
        errorCode = null;
        stepCount = 0;
        if (!_agents.TryGet(agentId, out var agent))
        {
            errorCode = "agent_not_found";
            return false;
        }

        if ((uint)target.X >= (uint)_world.Width || (uint)target.Y >= (uint)_world.Height)
        {
            errorCode = "target_out_of_bounds";
            return false;
        }

        // Loi de connexité (REV-113) : si la cible praticable n'est pas dans la même
        // composante que l'agent, aucun chemin n'existe — le refus est nommé et
        // immédiat, sans explorer la composante entière pour le découvrir.
        ComponentLabels components = EnsureComponents();
        if (_movement.CanStandAt(target.X, target.Y, out _) &&
            !components.SameComponent(agent!.Position.CellX, agent.Position.CellY, target.X, target.Y))
        {
            errorCode = "not_connected";
            return false;
        }

        var path = AStarPathfinder.FindPath(
            _movement,
            agent!.Position.CellX,
            agent.Position.CellY,
            target.X,
            target.Y,
            // Loi de connexité (REV-113) : dans la même composante, un chemin existe.
            // La recherche doit donc aboutir : le budget est celui du monde, pas un
            // plafond arbitraire qui dirait « je ne sais pas ».
            components.SameComponent(agent.Position.CellX, agent.Position.CellY, target.X, target.Y)
                ? MaximumSearchNodes
                : MoveSearchNodes(agent.Position.CellX, agent.Position.CellY, target),
            _searchCache,
            _pathfinding);
        if (path.Status != PathfindingStatus.Found)
        {
            // REV-85 : la trace qui tranche entre « plafond court » et « cible inatteignable ».
            if (path.Status == PathfindingStatus.NodeBudgetExceeded)
            {
                PathDiagnostics.Record(
                    agentId,
                    agent!.Position.CellX,
                    agent.Position.CellY,
                    target,
                    MoveSearchNodes(agent.Position.CellX, agent.Position.CellY, target),
                    path.ExpandedNodes,
                    _movement);
            }

            // Loi du monde (REV-86) : une cible hors de la composante de l'agent n'est pas une
            // impasse. Le budget proportionnel d'abord, puis, s'il ne suffit pas, la composante
            // entière ; si la cible n'y est toujours pas, le monde offre la case atteignable la
            // plus proche d'elle. L'agent n'apprend rien de nouveau : la marche qu'il a demandée
            // est honorée jusqu'où le monde le permet. Mesuré en REV-85 : 312 refus, 33 cibles
            // praticables et hors composante (composante 6 000 cases, budget médian 3 840).
            int startX = agent!.Position.CellX;
            int startY = agent.Position.CellY;
            PathfindingResult full = AStarPathfinder.FindPath(
                _movement, startX, startY, target.X, target.Y, MaximumSearchNodes);
            if (full.Status == PathfindingStatus.Found)
            {
                path = full;
            }
            else if (TryResolveApproach(startX, startY, target) is { } approach
                     && AStarPathfinder.FindPath(
                             _movement, startX, startY, approach.X, approach.Y, MaximumSearchNodes)
                         is { Status: PathfindingStatus.Found } toReach)
            {
                path = toReach;
                target = approach;
            }
            else
            {
                // Loi de cible (REV-109) : quand aucune case de contact n'existe,
                // le refus est **nommé**. Une cible qui n'est pas une case où l'on
                // se tient (eau, paroi, bloc plein) n'a pas de chemin par
                // construction : c'est la source qu'on ne peut pas approcher, pas
                // un chemin qu'on n'a pas trouvé. Le silence `path_not_found` a
                // coûté huit tours de lecture.
                bool standable = _movement.CanStandAt(target.X, target.Y, out int targetFeetZ) &&
                                 Math.Abs(targetFeetZ - target.Z) <= 1;
                errorCode = standable ? "path_not_found" : "source_not_found";
                return false;
            }
        }

        var start = new BlockCoordinate(agent.Position.CellX, agent.Position.CellY, agent.Position.FeetZ);
        var steps = path.Path
            .Skip(1)
            .Select(static node => new BlockCoordinate(node.X, node.Y, node.FeetZ))
            .ToArray();
        EnsureRevisionAvailable();
        // REV-123 : une marche qui en remplace une autre le dit, avec ce qu'il restait.
        if (BodyProbe.Enabled && _moveOrders.TryGetValue(agentId, out MoveOrderState? replaced))
        {
            BodyProbe.RecordReplaced(
                BodyProbe.CurrentTick,
                agentId,
                replaced.CommandId,
                replaced.Target,
                replaced.Steps.Length - replaced.NextStep,
                commandId,
                target);
        }

        _moveOrders[agentId] = new MoveOrderState(
            commandId,
            target,
            start,
            steps,
            NextStep: 0);
        stepCount = steps.Length;
        _revision++;
        return true;
    }

    /// <summary>
    /// Loi du monde (REV-89, décision de Donovan) : <b>la berge est un contact</b>. Quand la cible
    /// d'une marche n'est pas atteignable — une case d'eau, par exemple, où l'on ne se tient jamais —
    /// le monde pose la démarche sur une case <b>adjacente</b> à la cible : l'agent arrive au
    /// contact, et la consommation depuis ce contact est déjà permise (`DrinkFromSource` accepte le
    /// cube 3×3×3). À défaut de case adjacente atteignable, il retient la case atteignable la plus
    /// proche de la cible (REV-86).
    /// </summary>
    private BlockCoordinate? TryResolveApproach(int startX, int startY, BlockCoordinate target)
    {
        int waterZ = target.Z;
        foreach (var offset in ApproachOffsets)
        {
            int x = target.X + offset.Dx;
            int y = target.Y + offset.Dy;
            if (!_movement.CanStandAt(x, y, out int feetZ) || Math.Abs(feetZ - waterZ) > 1)
            {
                continue;
            }

            if (AStarPathfinder.FindPath(_movement, startX, startY, x, y, MaximumSearchNodes)
                is { Status: PathfindingStatus.Found })
            {
                return new BlockCoordinate(x, y, feetZ);
            }
        }

        // Loi de niveau (REV-109) : la case atteignable la plus proche n'est une
        // destination que si elle est **en contact** avec la source. Une case
        // proche mais hors du cube 3×3×3 ferait arriver l'agent sans qu'il puisse
        // toucher : ce n'est pas une arrivée, c'est une information incomplète.
        return AStarPathfinder.FindNearestReachable(
            _movement, startX, startY, target.X, target.Y, MaximumSearchNodes) is { } reach
            && (reach.X != startX || reach.Y != startY)
            && Math.Abs(reach.X - target.X) <= 1
            && Math.Abs(reach.Y - target.Y) <= 1
            && Math.Abs(reach.FeetZ - target.Z) <= 1
                ? new BlockCoordinate(reach.X, reach.Y, reach.FeetZ)
                : null;
    }

    public bool CancelMoveOrder(ulong agentId) => _moveOrders.Remove(agentId);

    /// <summary>
    /// Annule l'ordre de déplacement en vol d'un agent et rend son état, pour que
    /// l'appelant publie une issue plutôt que de le perdre en silence (REV-77).
    /// </summary>
    /// <remarks>
    /// Un agent n'a qu'<b>un</b> corps et donc qu'une autorité de déplacement : une
    /// macro-action qui démarre annule la marche en cours. Sans cela, la marche et
    /// la macro déplaçaient le même agent, et l'ordre de marche cassait au tick
    /// suivant (`path_interrupted`).
    /// </remarks>
    public bool TryCancelMoveOrder(
        ulong agentId,
        out string commandId,
        out BlockCoordinate target,
        out int stepsRemaining)
    {
        commandId = string.Empty;
        target = default;
        stepsRemaining = 0;
        if (!_moveOrders.Remove(agentId, out MoveOrderState? order))
        {
            return false;
        }

        commandId = order.CommandId;
        target = order.Target;
        stepsRemaining = order.Steps.Length - order.NextStep;
        return true;
    }

    /// <summary>
    /// Engagement d'un agent, lu aux deux sources existantes (REV-58) : l'action différée en vol
    /// d'abord, puis l'ordre de déplacement que ce système exécute. Aucun état n'est créé ici.
    /// </summary>
    private AgentEngagement? EngagementFor(ulong agentId)
    {
        AgentEngagement? deferred = DeferredEngagement?.Invoke(agentId);
        if (deferred is not null)
        {
            return deferred;
        }

        return _moveOrders.TryGetValue(agentId, out MoveOrderState? order)
            ? new AgentEngagement("Aller", order.Target)
            : null;
    }

    public IReadOnlyList<MoveOrderStatus> AdvanceMoveOrders()
    {
        if (_moveOrders.Count == 0)
        {
            return [];
        }

        var statuses = new List<MoveOrderStatus>();
        foreach (var agentId in _moveOrders.Keys.ToArray())
        {
            var order = _moveOrders[agentId];
            if (!_agents.TryGet(agentId, out var agent))
            {
                _moveOrders.Remove(agentId);
                statuses.Add(new MoveOrderStatus(
                    agentId,
                    order.CommandId,
                    Completed: false,
                    "agent_not_found",
                    order.Steps.Length - order.NextStep,
                    order.Target));
                continue;
            }

            if (order.NextStep >= order.Steps.Length)
            {
                _moveOrders.Remove(agentId);
                statuses.Add(new MoveOrderStatus(
                    agentId,
                    order.CommandId,
                    Completed: true,
                    null,
                    0,
                    order.Target));
                continue;
            }

            var expected = order.NextStep == 0
                ? order.Start
                : order.Steps[order.NextStep - 1];
            if (agent!.Position.CellX != expected.X ||
                agent.Position.CellY != expected.Y ||
                agent.Position.FeetZ != expected.Z)
            {
                _moveOrders.Remove(agentId);
                statuses.Add(new MoveOrderStatus(
                    agentId,
                    order.CommandId,
                    Completed: false,
                    "path_interrupted",
                    order.Steps.Length - order.NextStep,
                    order.Target));
                continue;
            }

            // Plusieurs pas dans le même tick, dans la limite du budget (REV-39). Un ordre ne
            // rend qu'un statut par tick : l'arrivée, ou l'interruption.
            var blocked = false;
            while (order.NextStep < order.Steps.Length)
            {
                var next = order.Steps[order.NextStep];
                if (!_movement.TryGetStepCost(
                        agent.Position.CellX, agent.Position.CellY, next.X, next.Y, out var cost))
                {
                    blocked = true;
                    break;
                }

                if (!agent.TrySpendMoveBudget(cost))
                {
                    break;
                }

                EnsureRevisionAvailable();
                agent.Position = AgentPosition.AtCell(next.X, next.Y, next.Z);
                _revision++;
                order = order with { NextStep = order.NextStep + 1 };
            }

            if (blocked)
            {
                _moveOrders.Remove(agentId);
                statuses.Add(new MoveOrderStatus(
                    agentId,
                    order.CommandId,
                    Completed: false,
                    "step_blocked",
                    order.Steps.Length - order.NextStep,
                    order.Target));
                continue;
            }

            var remaining = order.Steps.Length - order.NextStep;
            if (remaining == 0)
            {
                _moveOrders.Remove(agentId);
                statuses.Add(new MoveOrderStatus(
                    agentId,
                    order.CommandId,
                    Completed: true,
                    null,
                    0,
                    order.Target));
                continue;
            }

            _moveOrders[agentId] = order;
        }

        return statuses;
    }

    public bool TakeGroundItem(
        ulong agentId,
        ulong groundItemId,
        int quantity,
        BlockActionRules rules,
        out int takenQuantity,
        out string? errorCode)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        takenQuantity = 0;
        errorCode = null;
        if (!_agents.TryGet(agentId, out var agent))
        {
            errorCode = "agent_not_found";
            return false;
        }

        if (!_groundItems.TryGet(groundItemId, out var groundItem) ||
            !_perception.GetPerceivedEntries(agentId).Any(entry =>
                entry.Kind == PerceptionEntityKind.GroundItem &&
                entry.Id == groundItemId))
        {
            errorCode = "source_not_found";
            return false;
        }

        if (!rules.TryGetItem(groundItem.Stack.ItemTypeId, out var itemRule))
        {
            errorCode = "unknown_item";
            return false;
        }

        if (!BlockActionSystem.IsAdjacent(agent!.Position, groundItem.Position))
        {
            errorCode = "not_adjacent";
            return false;
        }

        if (quantity > groundItem.Stack.Quantity)
        {
            errorCode = "item_missing";
            return false;
        }

        if (groundItem.Stack.MaxStackSize != itemRule.MaxStackSize)
        {
            errorCode = "inventory_stack_limit_mismatch";
            return false;
        }

        // REV-81 : la prise se borne à la place **libre**, en objets. Demander la
        // quantité nominale (12 objets d'un coup) et refuser le tout quand la place
        // manquait produisait 832 `capacity_reached` sur la graine 23, alors que
        // l'inventaire pouvait encore prendre une partie. Refuser reste juste quand
        // la place libre vaut zéro.
        int take = Math.Min(quantity, agent.Inventory.FreeSpace(groundItem.Stack.ItemTypeId, groundItem.Stack.MaxStackSize));
        take = Math.Min(take, groundItem.Stack.Quantity);
        if (take <= 0)
        {
            errorCode = "capacity_reached";
            return false;
        }

        var stack = groundItem.Stack with { Quantity = take };
        EnsureRevisionAvailable();
        if (!_groundItems.TryTake(groundItemId, take, out var removed))
        {
            // Course normale entre deux agents sur la même pile (REV-76) : le
            // contrôle ci-dessus a lu la quantité d'avant le prélèvement de
            // l'autre. Refus attribué à la commande (`item_missing`), jamais une
            // exception : mesuré le 12 décembre 2026, un `Take` concurrent tuait
            // l'hôte à HTTP 500 au tick 614 du run couplé.
            errorCode = "item_missing";
            return false;
        }

        if (!agent.Inventory.TryAddStacks([removed]))
        {
            // Invariant d'inventaire : rendre la pile au sol plutôt que de perdre
            // de la matière, et refuser la prise avec un code lisible.
            _groundItems.AddItem(removed, groundItem.Position);
            errorCode = "capacity_reached";
            return false;
        }

        takenQuantity = take;
        _revision++;
        return true;
    }

    public bool IsWithinPerceptionRadius(ulong agentId, BlockCoordinate position)
    {
        if (!_agents.TryGet(agentId, out var agent))
        {
            return false;
        }

        var dx = (long)agent!.Position.CellX - position.X;
        var dy = (long)agent.Position.CellY - position.Y;
        var radius = _perceptionSettings.NearRadius;
        return dx * dx + dy * dy <= (long)radius * radius;
    }

    public BlockActionResult MineBlock(
        ulong agentId,
        BlockActionRules rules,
        MatterLedger ledger,
        ulong runSeed,
        long tick,
        BlockCoordinate target,
        int masteryPermille = 0)
    {
        if (!_agents.TryGet(agentId, out var agent))
        {
            return BlockActionResult.Failure("agent_not_found");
        }

        var result = BlockActionSystem.Mine(
            _world,
            agent!,
            _groundItems,
            rules,
            ledger,
            runSeed,
            tick,
            target,
            _perception.HasPerceivedBlock(agentId, target),
            masteryPermille);
        if (result.Succeeded)
        {
            _revision = checked(_revision + 1);
        }

        return result;
    }

    public BlockActionResult PlaceBlock(
        ulong agentId,
        BlockActionRules rules,
        MatterLedger ledger,
        BlockCoordinate target,
        ushort itemTypeId,
        ushort materialId)
    {
        if (!_agents.TryGet(agentId, out var agent))
        {
            return BlockActionResult.Failure("agent_not_found");
        }

        var result = BlockActionSystem.Place(
            _world,
            agent!,
            rules,
            ledger,
            target,
            itemTypeId,
            materialId,
            _agents,
            IsWithinPerceptionRadius(agentId, target));
        if (result.Succeeded)
        {
            _revision = checked(_revision + 1);
        }

        return result;
    }

    public void NotifyAgentMutation() => _revision = checked(_revision + 1);

    /// <summary>
    /// Compteurs de la fenêtre de perception (PRISM-105/119) : reconstructions, glissades, patchs
    /// et replis sur un saut. Diagnostics seuls : aucun n'est lu par la simulation, donc aucun ne
    /// peut déplacer une trajectoire — c'est ce qui rend « la glissade domine » mesurable au lieu
    /// d'être supposé.
    /// </summary>
    /// <summary>
    /// Tests de rayon exacts effectués au dernier tick, agents et objets séparément (PRISM-141).
    /// Diagnostics seuls, même contrat que <see cref="PerceptionWindowCounters"/>.
    /// </summary>
    public (long Agents, long Items) PerceptionCandidates =>
        (_perception.AgentCandidatesExamined, _perception.ItemCandidatesExamined);

    public (long Builds, long Slides, long Patches, long MoveRebuilds) PerceptionWindowCounters =>
        (_perception.BlockWindowBuilds, _perception.BlockWindowSlides,
            _perception.BlockWindowPatches, _perception.BlockWindowMoveRebuilds);

    /// <summary>
    /// Observes every live agent. <paramref name="tick"/> is only used by the cache-verification
    /// diagnostics (PRISM-108) and by the movement memo's own diagnostic; it never enters the
    /// perception frame.
    /// </summary>
    public AgentPerceptionSnapshot[] ObserveAgents(
        IReadOnlyList<StructureConstructionSite>? constructionSites = null,
        StructureEffectConsumer? structureEffects = null,
        GroupMembership? groupMembership = null,
        long tick = -1,
        bool night = false,
        IReadOnlyList<MasteryLevelSnapshot>? masteries = null)
    {
        _movement.Tick = tick;
        if (_perceptionRules is null)
        {
            return [];
        }

        long setupStamp = PerceptionSystem.AllocProbe
            ? System.Diagnostics.Stopwatch.GetTimestamp()
            : 0;
        var activeAgents = _agents.Agents.ToArray();
        var activeIds = new HashSet<ulong>(activeAgents.Length);
        foreach (var agent in activeAgents)
        {
            activeIds.Add(agent.AgentId);
        }

        foreach (var previousAgentId in _perception.KnownAgents.Where(id => !activeIds.Contains(id)))
        {
            _perception.ForgetAgent(previousAgentId);
        }

        // Reconstruit une fois pour tout le tick : coût linéaire en agents + objets, au lieu d'un
        // parcours complet par agent. Les candidats sont ensuite filtrés par le test de rayon
        // exact, donc l'ensemble des entrées observées est inchangé.
        if (!FullPerceptionScan)
        {
            _perceptionIndex.Rebuild(activeAgents, _groundItems);
        }

        _perception.BeginTick();

        var snapshots = new AgentPerceptionSnapshot[activeAgents.Length];
        // Une seule résolution par tick, et aucune quand rien n'est en cours : la perception ne
        // paie un regard sur l'engagement que s'il y a un engagement à publier (REV-58).
        Func<ulong, AgentEngagement?>? engagements =
            DeferredEngagement is null && _moveOrders.Count == 0 ? null : EngagementFor;
        // Une seule passe sur les maîtrises par tick : chaque agent qui en possède reçoit sa petite
        // liste, les autres le tableau vide partagé. Aucune copie par observation, et le JSON dit
        // `[]` (aucune maîtrise) au lieu d'omettre la clé quand l'hôte a un système de maîtrise
        // (PRISM-145).
        Dictionary<ulong, List<AgentMasteryEntry>>? masteriesByAgent = null;
        if (masteries is not null)
        {
            masteriesByAgent = new Dictionary<ulong, List<AgentMasteryEntry>>();
            foreach (var entry in masteries)
            {
                if (!masteriesByAgent.TryGetValue(entry.AgentId, out var list))
                {
                    list = new List<AgentMasteryEntry>(2);
                    masteriesByAgent.Add(entry.AgentId, list);
                }

                list.Add(new AgentMasteryEntry(entry.Category, entry.Permille));
            }
        }
        if (PerceptionSystem.AllocProbe)
        {
            PerceptionSystem.ProbeSetupTicks += System.Diagnostics.Stopwatch.GetTimestamp() - setupStamp;
        }

        for (var index = 0; index < activeAgents.Length; index++)
        {
            var agent = activeAgents[index];
            StructureUsage? shelter = null;
            long shelterStamp = PerceptionSystem.AllocProbe
                ? System.Diagnostics.Stopwatch.GetTimestamp()
                : 0;
            if (structureEffects is not null)
            {
                shelter = groupMembership is null
                    ? structureEffects.QueryShelter(
                        agent.AgentId,
                        new BlockCoordinate(
                            agent.Position.CellX,
                            agent.Position.CellY,
                            agent.Position.FeetZ))
                    : structureEffects.QueryShelterWithGroups(
                        agent.AgentId,
                        new BlockCoordinate(
                            agent.Position.CellX,
                            agent.Position.CellY,
                            agent.Position.FeetZ),
                        groupMembership);
            }

            if (PerceptionSystem.AllocProbe)
            {
                long now = System.Diagnostics.Stopwatch.GetTimestamp();
                PerceptionSystem.ProbeShelterTicks += now - shelterStamp;
                shelterStamp = now;
            }

            var frame = _perception.Observe(
                agent,
                _world,
                _agents,
                _groundItems,
                _perceptionRules,
                _perceptionSettings,
                constructionSites,
                shelter,
                tick,
                FullPerceptionScan ? null : _perceptionIndex,
                engagements,
                _moveOrders.ContainsKey(agent.AgentId),
                night,
                masteriesByAgent is null
                    ? null
                    : masteriesByAgent.TryGetValue(agent.AgentId, out var agentMasteries)
                        ? agentMasteries
                        : Array.Empty<AgentMasteryEntry>(),
                agent.LastToolUse);

            if (PerceptionSystem.AllocProbe)
            {
                long now = System.Diagnostics.Stopwatch.GetTimestamp();
                PerceptionSystem.ProbeObserveCallTicks += now - shelterStamp;
                shelterStamp = now;
            }

            snapshots[index] = new AgentPerceptionSnapshot(agent.AgentId, frame);
            if (PerceptionSystem.AllocProbe)
            {
                PerceptionSystem.ProbeSnapshotTicks +=
                    System.Diagnostics.Stopwatch.GetTimestamp() - shelterStamp;
            }
        }

        return snapshots;
    }

    /// <summary>
    /// Retourne le champ de distance pour la classe de cible donnee, en le recalculant si le
    /// monde a change depuis le dernier calcul. Retourne null si les champs ne sont pas actives
    /// (<c>PRISM_DISTANCE_FIELDS=1</c>) ou si la classe n'a pas de source.
    /// </summary>
    public DistanceField? GetDistanceField(
        string classKey,
        Func<int, int, bool> isSource,
        Func<int, int, bool> isWalkable,
        int maxDistance = 0)
    {
        if (DistanceFields == DistanceFieldMode.Off || string.IsNullOrEmpty(classKey))
        {
            return null;
        }

        if (_distanceFields.TryGetValue(classKey, out var cached) && cached.Revision == _world.Revision)
        {
            return cached.Field;
        }

        var field = DistanceField.Compute(_world.Width, _world.Height, isSource, isWalkable, maxDistance);
        _distanceFields[classKey] = (_world.Revision, 0, field);
        return field;
    }

    /// <summary>
    /// Construit (ou reutilise) le champ de distance pour la classe donnee, a partir de la liste
    /// des sources perçues. Renvoie null si les champs ne sont pas actives, si la classe est vide
    /// ou s'il n'y a aucune source. Le cache est invalide des que la revision du monde change ou
    /// que l'ensemble des sources change (hash), donc un champ ne survit pas a une ecriture ni a
    /// un changement de perception.
    /// </summary>
    public DistanceField? TryGetDistanceField(string? classKey, IEnumerable<BlockCoordinate> sources)
    {
        if (DistanceFields == DistanceFieldMode.Off || string.IsNullOrEmpty(classKey))
        {
            return null;
        }

        var sourceList = sources as IReadOnlyList<BlockCoordinate> ?? sources.ToArray();
        if (sourceList.Count == 0)
        {
            return null;
        }

        var sourceHash = 0;
        foreach (var source in sourceList)
        {
            sourceHash = HashCode.Combine(sourceHash, source.X, source.Y, source.Z);
        }

        if (_distanceFields.TryGetValue(classKey!, out var cached) &&
            cached.Revision == _world.Revision &&
            cached.SourceHash == sourceHash)
        {
            return cached.Field;
        }

        var field = DistanceField.Compute(
            _world.Width,
            _world.Height,
            (x, y) => sourceList.Any(s => s.X == x && s.Y == y),
            (x, y) => _movement.CanStandAt(x, y, out _));

        _distanceFields[classKey!] = (_world.Revision, sourceHash, field);
        return field;
    }

    /// <summary>Invalide explicitement tous les champs (ex. apres une ecriture hors revision).</summary>
    public void InvalidateDistanceFields()
    {
        _distanceFields.Clear();
        _guidanceFields.Clear();
    }

    /// <summary>
    /// Champ de guidage vers la classe de cible (PRISM-143, mode <c>movement</c>). Construit sur
    /// le graphe de mouvement, donc chaque pas propose par <see cref="DistanceField.NextStep"/> est
    /// une arete reelle : montee 1, descente 3 et coupe de coin comprises. Le champ est rafraichi
    /// au plus une fois par classe et par tick ; dans le meme tick, une ecriture le laisse tel
    /// quel (l'agent peut alors rater son pas, et le host retombe sur l'A*). Rien ici ne peut
    /// rendre un resultat non deterministe : la cle est (classe, hash des sources, revision,
    /// tick), jamais une duree ni un ordre d'arrivee.
    /// </summary>
    public DistanceField? TryGetGuidanceField(
        string? classKey,
        IEnumerable<BlockCoordinate> sources,
        long tick)
    {
        if (DistanceFields != DistanceFieldMode.Guidance || string.IsNullOrEmpty(classKey))
        {
            return null;
        }

        var sourceList = sources as IReadOnlyList<BlockCoordinate> ?? sources.ToArray();
        if (sourceList.Count == 0)
        {
            return null;
        }

        var sourceHash = 0;
        foreach (var source in sourceList)
        {
            sourceHash = HashCode.Combine(sourceHash, source.X, source.Y, source.Z);
        }

        DistanceField? field = null;
        if (_guidanceFields.TryGetValue(classKey!, out var cached))
        {
            if (cached.SourceHash == sourceHash)
            {
                // Deja rafraichi dans ce tick : une ecriture du meme tick ne le reconstruit pas
                // (borne de cout, deterministe : la cle porte le tick, pas une duree).
                if (cached.Tick == tick)
                {
                    return cached.Field;
                }

                if (cached.Revision == _world.Revision)
                {
                    _guidanceFields[classKey!] = (sourceHash, cached.Revision, tick, cached.Field);
                    return cached.Field;
                }
            }

            // Autre ensemble de sources (la perception a bouge) : on reconstruit, meme dans le
            // meme tick — un champ construit pour d'autres sources n'est pas « un peu perime »,
            // il repond a une autre question.
            field = cached.Field;
        }

        field ??= new DistanceField(_world.Width, _world.Height);

        // Pas de nouvelle generation de memo ici : `CanStandAt` est deja protege par la revision
        // de la region de la case, comme le cache A*. Rouvrir la generation a chaque classe
        // repayait 65 536 evaluations de colonne par construction (mesure du 29/11 : 150 ms au
        // lieu de 40 ms) ; le memo partage est verifie par PRISM_VERIFY_CACHES=1.
        var canStep = new Func<int, int, int, int, bool>(_movement.CanStep);
        field.RecomputeDirected(sourceList.Select(static source => (source.X, source.Y)), canStep);
        _guidanceFields[classKey!] = (sourceHash, _world.Revision, tick, field);
        DistanceFieldBuilds++;
        return field;
    }

    /// <summary>
    /// Avance l'agent d'une case exactement, si et seulement si le graphe de mouvement contient
    /// l'arete (PRISM-143, mode <c>movement</c>). C'est le pas d'une descente de champ : il ne
    /// lance aucune recherche et ne peut pas produire un chemin plus long que l'arete choisie.
    /// Le chemin memorise de l'agent est oublie, sa case de depart n'etant plus la sienne.
    /// </summary>
    public bool TryStepTo(ulong agentId, BlockCoordinate cell, out string? errorCode)
    {
        errorCode = null;
        if (!_agents.TryGet(agentId, out var agent))
        {
            errorCode = "agent_not_found";
            return false;
        }

        var fromX = agent!.Position.CellX;
        var fromY = agent.Position.CellY;
        if (!_movement.TryGetStepCost(fromX, fromY, cell.X, cell.Y, out var cost))
        {
            errorCode = "step_blocked";
            return false;
        }

        if (!agent.TrySpendMoveBudget(cost))
        {
            errorCode = "move_budget_exhausted";
            return false;
        }

        _movement.CanStandAt(cell.X, cell.Y, out var feetZ);
        EnsureRevisionAvailable();
        agent.Position = AgentPosition.AtCell(cell.X, cell.Y, feetZ);
        _revision++;
        _paths.Remove(agentId);
        GuidanceSteps++;
        return true;
    }

    /// <summary>Compte un repli de guidage sur l'A* (diagnostic).</summary>
    public void CountGuidanceFallback() => GuidanceFallbacks++;

    public AgentBody Incarnate(ulong agentId, AgentPosition position, AgentBodyProfile profile)
    {
        EnsureRevisionAvailable();
        var agent = _agents.Incarnate(agentId, position, profile, _movement);
        _revision++;
        return agent;
    }

    public bool Retire(ulong agentId)
    {
        if (!_agents.TryGet(agentId, out _))
        {
            return false;
        }

        EnsureRevisionAvailable();
        if (!_agents.Retire(
                agentId,
                _groundItems))
        {
            return false;
        }

        _revision++;
        return true;
    }

    private void EnsureRevisionAvailable()
    {
        if (_revision == long.MaxValue)
        {
            throw new InvalidOperationException("The agent lifecycle revision space is exhausted.");
        }
    }

    public IReadOnlyList<AgentSpoilage> AdvanceFreshness(
        long tick,
        int decayPermillePerTick,
        Accounting.MatterLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        var spoiled = new List<AgentSpoilage>();
        foreach (var agent in _agents.Agents)
        {
            foreach (var spoilage in agent.Inventory.ApplyDecay(tick, decayPermillePerTick, ledger))
            {
                spoiled.Add(new AgentSpoilage(agent.AgentId, spoilage));
            }
        }

        return spoiled;
    }

    public byte[] CaptureState()
    {
        var rules = _movement.Rules;
        var checkpoint = new AgentLifecycleCheckpoint(
            CheckpointVersion,
            rules.SolidMaterials.Order().ToArray(),
            rules.LiquidMaterials.Order().ToArray(),
            rules.MaximumAscent,
            rules.MaximumDescent,
            rules.PathMaterials.Order().ToArray(),
            rules.PathSpeedupPermille,
            _revision,
            _agents.Agents
                .Select(agent => new AgentCheckpoint(
                    agent.AgentId,
                    agent.Position,
                    agent.Profile,
                    agent.Inventory.CaptureSlots(),
                    agent.MoveBudgetMilli,
                    agent.LastToolUse?.ToolItemTypeId,
                    agent.LastToolUse?.Tick))
                .ToArray(),
            _groundItems.Snapshot().ToArray(),
            _groundItems.NextId,
            _perceptionRules?.AirMaterialId,
            _perceptionRules?.SnapshotMaterials()
                .Select(static entry => new PerceptionMaterialCheckpoint(entry.Key, entry.Value))
                .ToArray(),
            _perception.CaptureState(),
            _moveOrders
                .Select(static entry => new MoveOrderCheckpoint(
                    entry.Key,
                    entry.Value.CommandId,
                    entry.Value.Target,
                    entry.Value.Start,
                    entry.Value.Steps,
                    entry.Value.NextStep))
                .ToArray());
        return JsonSerializer.SerializeToUtf8Bytes(checkpoint, CheckpointJsonOptions);
    }

    public void RestoreState(ReadOnlySpan<byte> checkpointBytes)
    {
        if (_agents.Count != 0 || _groundItems.Count != 0 || _moveOrders.Count != 0 || _revision != 0)
        {
            throw new InvalidOperationException("Agent lifecycle state can only be restored into a new system.");
        }

        var checkpoint = JsonSerializer.Deserialize<AgentLifecycleCheckpoint>(
                             checkpointBytes,
                             CheckpointJsonOptions)
                         ?? throw new InvalidDataException("Agent lifecycle checkpoint is empty.");
        if (checkpoint.Version != CheckpointVersion)
        {
            throw new InvalidDataException(
                $"Agent lifecycle checkpoint version {checkpoint.Version} is not supported: " +
                $"version {CheckpointVersion} is required because the movement budget (REV-39) and " +
                "the last successful tool use (PRISM-147) are now part of the state. " +
                "Replay the run from its start instead of resuming it.");
        }

        if (checkpoint.SolidMaterials is null ||
            checkpoint.LiquidMaterials is null ||
            checkpoint.PathMaterials is null ||
            checkpoint.Agents is null ||
            checkpoint.GroundItems is null ||
            checkpoint.Revision < 0)
        {
            throw new InvalidDataException("Agent lifecycle checkpoint version or contents are invalid.");
        }

        MovementRules rules;
        try
        {
            rules = new MovementRules(
                checkpoint.SolidMaterials,
                checkpoint.LiquidMaterials,
                checkpoint.MaximumAscent,
                checkpoint.MaximumDescent,
                checkpoint.PathMaterials,
                checkpoint.PathSpeedupPermille);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("Agent lifecycle checkpoint movement rules are invalid.", exception);
        }

        var movement = new MovementGraph(
            _world, rules, () => _structureEffects?.GetActiveEffects() ?? [], _verifyCaches);
        var agents = new AgentRegistry();
        foreach (var entry in checkpoint.Agents)
        {
            if (entry is null || entry.Profile is null || entry.InventorySlots is null)
            {
                throw new InvalidDataException("Agent lifecycle checkpoint contains an invalid agent.");
            }

            AgentBody agent;
            try
            {
                entry.Profile.Validate();
                agent = agents.Incarnate(entry.AgentId, entry.Position, entry.Profile, movement);
            }
            catch (Exception exception) when (exception is AgentLifecycleException or ArgumentException)
            {
                throw new InvalidDataException(
                    $"Agent lifecycle checkpoint contains invalid agent '{entry.AgentId}'.",
                    exception);
            }

            agent.Inventory.RestoreSlots(entry.InventorySlots);
            agent.MoveBudgetMilli = entry.MoveBudgetMilli;
            agent.LastToolUse = entry.LastToolItemTypeId is { } restoredTool &&
                                entry.LastToolUseTick is { } restoredTick
                ? new LastToolUseObservation(restoredTool, restoredTick)
                : null;
        }

        var groundItems = new GroundItemStore();
        groundItems.Restore(checkpoint.GroundItems, checkpoint.NextGroundItemId);
        if (checkpoint.GroundItems.Any(item =>
                (uint)item.Position.X >= (uint)_world.Width ||
                (uint)item.Position.Y >= (uint)_world.Height ||
                (uint)item.Position.Z >= (uint)_world.VerticalSize))
        {
            throw new InvalidDataException("Agent lifecycle checkpoint contains ground items outside the world.");
        }

        PerceptionRules? perceptionRules = null;
        if (checkpoint.PerceptionAirMaterialId is { } airMaterialId ||
            checkpoint.PerceptionMaterials is not null)
        {
            if (checkpoint.PerceptionAirMaterialId is not { } validAirMaterialId ||
                checkpoint.PerceptionMaterials is null)
            {
                throw new InvalidDataException("Agent lifecycle checkpoint perception rules are incomplete.");
            }

            var materials = new Dictionary<ushort, PerceptionMaterialRule>();
            foreach (var material in checkpoint.PerceptionMaterials)
            {
                if (material is null || !materials.TryAdd(material.MaterialId, material.Rule))
                {
                    throw new InvalidDataException("Agent lifecycle checkpoint perception rules are invalid.");
                }
            }

            try
            {
                perceptionRules = new PerceptionRules(materials, validAirMaterialId);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException("Agent lifecycle checkpoint perception rules are invalid.", exception);
            }
        }

        if (checkpoint.PerceptionState is not null)
        {
            _perception.RestoreState(checkpoint.PerceptionState);
        }

        if (checkpoint.MoveOrders is not null)
        {
            foreach (var order in checkpoint.MoveOrders)
            {
                if (order is null ||
                    string.IsNullOrWhiteSpace(order.CommandId) ||
                    order.Steps is null ||
                    order.NextStep < 0 ||
                    order.NextStep > order.Steps.Length ||
                    !agents.TryGet(order.AgentId, out _) ||
                    !_moveOrders.TryAdd(order.AgentId, new MoveOrderState(
                        order.CommandId,
                        order.Target,
                        order.Start,
                        order.Steps,
                        order.NextStep)))
                {
                    throw new InvalidDataException(
                        "Agent lifecycle checkpoint contains an invalid move order.");
                }
            }
        }

        _movement = movement;
        _agents = agents;
        _groundItems = groundItems;
        _perceptionRules = perceptionRules;
        _revision = checkpoint.Revision;
    }

    private sealed record AgentLifecycleCheckpoint(
        int Version,
        ushort[] SolidMaterials,
        ushort[] LiquidMaterials,
        int MaximumAscent,
        int MaximumDescent,
        ushort[] PathMaterials,
        int PathSpeedupPermille,
        long Revision,
        AgentCheckpoint[] Agents,
        GroundItem[] GroundItems,
        ulong NextGroundItemId,
        ushort? PerceptionAirMaterialId = null,
        PerceptionMaterialCheckpoint[]? PerceptionMaterials = null,
        byte[]? PerceptionState = null,
        MoveOrderCheckpoint[]? MoveOrders = null);

    private sealed record MoveOrderCheckpoint(
        ulong AgentId,
        string CommandId,
        BlockCoordinate Target,
        BlockCoordinate Start,
        BlockCoordinate[] Steps,
        int NextStep);

    private sealed record MoveOrderState(
        string CommandId,
        BlockCoordinate Target,
        BlockCoordinate Start,
        BlockCoordinate[] Steps,
        int NextStep);

    private sealed record AgentCheckpoint(
        ulong AgentId,
        AgentPosition Position,
        AgentBodyProfile Profile,
        AgentItemStack?[] InventorySlots,
        long MoveBudgetMilli,
        ushort? LastToolItemTypeId = null,
        long? LastToolUseTick = null);

    private sealed record PerceptionMaterialCheckpoint(
        ushort MaterialId,
        PerceptionMaterialRule Rule);
}
