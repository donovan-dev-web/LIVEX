using System.Globalization;
using System.Text.Json;
using Prism.Contracts;
using Prism.Core.Actions;
using Prism.Core.Perception;
using Prism.Core.World;

namespace Prism.Host.Ticking;

public sealed class CommandDispatchPhase : ICheckpointableWorldTickPhaseHandler
{
    private const int DispatchCheckpointVersion = 3;
    private readonly IReadOnlyDictionary<string, IWorldCommandHandler> _handlers;
    private readonly CommandIdempotencyWindow<CommandExecutionResult> _idempotencyWindow;
    private readonly ActionDurationTracker? _durations;
    private readonly DeferredActionResolutions? _resolutions;
    private readonly ConflictTraces? _conflicts;
    private readonly Action<ulong, ushort, long>? _onToolUse;
    private readonly SortedDictionary<ulong, PendingAction> _pending = [];

    public CommandDispatchPhase(
        IEnumerable<IWorldCommandHandler> handlers,
        CommandIdempotencyWindow<CommandExecutionResult>? idempotencyWindow = null,
        ActionDurationTracker? durations = null,
        DeferredActionResolutions? resolutions = null,
        ConflictTraces? conflicts = null,
        Action<ulong, ushort, long>? onToolUse = null)
    {
        ArgumentNullException.ThrowIfNull(handlers);
        var handlerMap = new Dictionary<string, IWorldCommandHandler>(StringComparer.Ordinal);
        foreach (var handler in handlers)
        {
            ArgumentNullException.ThrowIfNull(handler);
            ArgumentException.ThrowIfNullOrWhiteSpace(handler.Kind);
            if (!handlerMap.TryAdd(handler.Kind, handler))
            {
                throw new ArgumentException($"A handler for command kind '{handler.Kind}' is already registered.", nameof(handlers));
            }
        }

        _handlers = handlerMap;
        _idempotencyWindow = idempotencyWindow ?? new CommandIdempotencyWindow<CommandExecutionResult>();
        _durations = durations;
        _resolutions = resolutions;
        _conflicts = conflicts;
        _onToolUse = onToolUse;
        ReceivePhase = new CommandReceivePhase(_idempotencyWindow, CreateFingerprint);
    }

    public CommandReceivePhase ReceivePhase { get; }
    public WorldTickPhase Phase => WorldTickPhase.StartOrCancelActions;

    public JsonElement CaptureState() =>
        JsonSerializer.SerializeToElement(
            new DispatchCheckpoint(
                DispatchCheckpointVersion,
                _idempotencyWindow.SnapshotEntries(),
                _durations?.CaptureState(),
                _pending.Values.ToArray(),
                CaptureResolutions()),
            ProtocolJson.Options);

    public void RestoreState(JsonElement state)
    {
        if (state.ValueKind == JsonValueKind.Array)
        {
            _idempotencyWindow.RestoreEntries(
                state.Deserialize<IdempotencyCacheEntry<CommandExecutionResult>[]>(ProtocolJson.Options)
                ?? throw new JsonException("The command idempotency checkpoint is empty."));
            return;
        }

        var checkpoint = state.Deserialize<DispatchCheckpoint>(ProtocolJson.Options)
                         ?? throw new JsonException("The command dispatch checkpoint is empty.");
        if (checkpoint.Version is not (1 or 2 or DispatchCheckpointVersion))
        {
            throw new JsonException("The command dispatch checkpoint version is unsupported.");
        }

        _idempotencyWindow.RestoreEntries(checkpoint.Entries ?? []);
        if (checkpoint.Durations is { } durations)
        {
            if (_durations is null)
            {
                throw new JsonException(
                    "The command dispatch checkpoint carries action durations but no tracker is configured.");
            }

            _durations.RestoreState(durations);
        }

        if (checkpoint.Resolutions is { } resolutions)
        {
            if (_resolutions is null)
            {
                throw new JsonException(
                    "The command dispatch checkpoint carries deferred resolutions but no channel is configured.");
            }

            _resolutions.RestoreState(resolutions);
        }

        foreach (var pending in checkpoint.Pending ?? [])
        {
            if (pending is null ||
                string.IsNullOrWhiteSpace(pending.CommandId) ||
                string.IsNullOrWhiteSpace(pending.Kind) ||
                pending.ResolveTick <= pending.StartedTick ||
                !_pending.TryAdd(pending.AgentId, pending))
            {
                throw new JsonException("The command dispatch checkpoint contains invalid pending actions.");
            }
        }
    }

    private byte[]? CaptureResolutions()
    {
        if (_resolutions is null || _resolutions.PendingCount == 0 && _resolutions.ResolvedCount == 0)
        {
            return null;
        }

        return _resolutions.CaptureState();
    }

    private sealed record DispatchCheckpoint(
        int Version,
        IReadOnlyList<IdempotencyCacheEntry<CommandExecutionResult>>? Entries,
        byte[]? Durations,
        PendingAction[]? Pending = null,
        byte[]? Resolutions = null);

    private sealed record PendingAction(
        string CommandId,
        string Kind,
        ulong AgentId,
        long StartedTick,
        long ResolveTick,
        JsonElement Payload);

    public void Execute(WorldTickContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ResolveDueActions(context);
        var claimGroups = CollectClaimGroups(context.Commands);
        var claimWinners = claimGroups is null ? null : new Dictionary<BlockCoordinate, string>();
        var emittedCommands = new HashSet<string>(StringComparer.Ordinal);
        foreach (var command in context.Commands)
        {
            var cancelled = false;
            if (command.Kind == "Annuler")
            {
                cancelled = _pending.Remove(command.AgentId, out var cancelledAction);
                if (cancelled && cancelledAction is not null)
                {
                    _durations?.Release(command.AgentId);
                    _conflicts?.Release(command.AgentId);
                    _resolutions?.Record(
                        cancelledAction.CommandId,
                        CommandExecutionResult.Failure("cancelled"));
                }
            }

            // REV-56, voie A (12 décembre 2026) : une macro-actions en vol n'est pas délogée
            // par un `Aller` concurrent du write-back de SYNE. Le refus se fait ici, avant le
            // handler, parce que `Aller` démarre son ordre de déplacement dans `Execute` :
            // refuser seulement l'écrasement dans `Schedule` laissait l'agent partir, et la
            // résolution du `Miner` tombait alors hors portée. La commande est refusée
            // (`macro_in_flight`), pas mise en attente : aucune file ni état de plus.
            var blockedByMacroAction = command.Kind == "Aller" && HasPendingMacroAction(command.AgentId);
            // Sonde temporaire REV-56 (verrou résiduel de la pierre) : inerte hors
            // `LIVEX_ALLER_PROBE`. Elle dit si un `Aller` a été accepté ou refusé.
            if (command.Kind == "Aller")
            {
                AllerDispatchProbe.Record(command.Tick, command.AgentId, !blockedByMacroAction);
            }

            var result = blockedByMacroAction
                ? CommandExecutionResult.Failure("macro_in_flight")
                : _idempotencyWindow.ExecuteOnce(
                    command,
                    () => _handlers.TryGetValue(command.Kind, out var handler)
                        ? handler.ValidatePayload(command.Payload, out _)
                            ? handler.Execute(command, context)
                            : CommandExecutionResult.Failure("invalid_payload")
                        : CommandExecutionResult.Failure("unknown_command"),
                    CreateFingerprint);
            if (cancelled && !result.Succeeded && result.ErrorCode == "nothing_to_cancel")
            {
                result = CommandExecutionResult.Success(JsonSerializer.SerializeToElement(
                    new { cancelled = true },
                    ProtocolJson.Options));
            }

            // Sonde de cycle de vie (REV-107), lecture seule : second chemin de
            // publication (commandes du monde : Aller, Consommer, Miner...).
            LifecycleProbe.RecordCommand(
                context.Tick, command.AgentId, command.Kind, command.CommandId, result.Succeeded, result.ErrorCode);

            RecordToolUse(command, result);

            if (claimGroups is not null &&
                result.Succeeded &&
                TryReadClaimedCell(command.Payload, out var claimedCell) &&
                claimGroups.ContainsKey(claimedCell))
            {
                claimWinners!.TryAdd(claimedCell, $"{command.AgentId}:{command.CommandId}");
            }

            if (result.Deferred)
            {
                Schedule(command, result);
            }

            if (emittedCommands.Add(command.CommandId))
            {
                context.AddEvent(CreateEvent(command, context.Tick, result));
            }
        }

        if (claimGroups is not null)
        {
            RecordSameTickClaims(context.Tick, claimGroups, claimWinners!);
        }
    }

    /// <summary>
    /// Registers an action whose effect must be applied at its due tick. Host commands are scheduled
    /// by <see cref="Execute"/>; macro steps schedule their own synthetic commands here.
    /// </summary>
    public bool Schedule(CommandEnvelope command, CommandExecutionResult result)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(result);
        if (!result.Deferred)
        {
            return false;
        }

        if (_pending.ContainsKey(command.AgentId))
        {
            _conflicts?.RecordOverwrittenPendingAction();
            // Sonde temporaire REV-56 (12 décembre 2026) : inerte hors `LIVEX_PENDING_PROBE`.
            // Elle nomme la commande qui remplace l'action différée en attente, parce que le
            // remplacement jette l'entrée précédente sans la résoudre.
            var replaced = _pending[command.AgentId];
            PendingActionProbe.RecordReplacement(
                command.Tick,
                command.AgentId,
                replaced.Kind,
                replaced.CommandId,
                command.Kind,
                command.CommandId);
        }

        _pending[command.AgentId] = new PendingAction(
            command.CommandId,
            command.Kind,
            command.AgentId,
            command.Tick,
            ReadResolveTick(command, result.Payload),
            command.Payload.Clone());

        if (_conflicts is not null && TryReadClaimedCell(command.Payload, out var cell) &&
            _conflicts.TryReserve(command.AgentId, cell, out var owner))
        {
            _conflicts.RecordCellConflict(
                command.Tick,
                cell,
                "pending_action",
                "already_reserved",
                owner.ToString(CultureInfo.InvariantCulture),
                [
                    owner.ToString(CultureInfo.InvariantCulture),
                    $"{command.AgentId}:{command.CommandId}",
                ]);
        }

        return true;
    }

    /// <summary>
    /// Vrai quand l'action différée en attente de cet agent est une étape de macro-actions
    /// (`macro:&lt;agent&gt;:&lt;tick&gt;:&lt;kind&gt;`, planifiée par <see cref="MacroActionTickPhase"/>).
    /// </summary>
    /// <summary>
    /// Ce que fait un agent, lu dans la seule table qui le sait (REV-58) : l'action différée en
    /// vol. La cible est la case que la charge utile nomme (`target`, ou `station` pour une
    /// fabrication à établi), sinon l'agent destinataire d'un échange. Lecture seule : rien ici
    /// n'entre dans une décision, et aucun état n'est copié.
    /// </summary>
    public AgentEngagement? ReadEngagement(ulong agentId)
    {
        if (!_pending.TryGetValue(agentId, out var pending))
        {
            return null;
        }

        BlockCoordinate? target = null;
        ulong recipientAgentId = 0;
        if (pending.Payload.ValueKind == JsonValueKind.Object)
        {
            if (TryReadCell(pending.Payload, "target", out var cell) ||
                TryReadCell(pending.Payload, "station", out cell))
            {
                target = cell;
            }

            if (pending.Payload.TryGetProperty("recipientAgentId", out var recipient) &&
                recipient.TryGetUInt64(out var recipientId))
            {
                recipientAgentId = recipientId;
            }
        }

        return new AgentEngagement(pending.Kind, target, recipientAgentId);
    }

    private static bool TryReadCell(JsonElement payload, string property, out BlockCoordinate cell)
    {
        cell = default;
        if (!payload.TryGetProperty(property, out var element) ||
            element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty("x", out var x) || !x.TryGetInt32(out var cellX) ||
            !element.TryGetProperty("y", out var y) || !y.TryGetInt32(out var cellY) ||
            !element.TryGetProperty("z", out var z) || !z.TryGetInt32(out var cellZ))
        {
            return false;
        }

        cell = new BlockCoordinate(cellX, cellY, cellZ);
        return true;
    }

    private bool HasPendingMacroAction(ulong agentId) =>
        _pending.TryGetValue(agentId, out var pending) &&
        pending.CommandId.StartsWith("macro:", StringComparison.Ordinal);

    private void ResolveDueActions(WorldTickContext context)
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var due = _pending.Values
            .Where(pending => pending.ResolveTick <= context.Tick)
            .OrderBy(static pending => pending.AgentId)
            .ToArray();
        foreach (var pending in due)
        {
            _pending.Remove(pending.AgentId);
            _conflicts?.Release(pending.AgentId);
            var command = new CommandEnvelope(
                ProtocolVersion.Current.ToString(),
                context.Tick,
                pending.CommandId,
                pending.AgentId,
                pending.Kind,
                pending.Payload);
            var result = _handlers.TryGetValue(pending.Kind, out var handler)
                ? handler.ResolveDeferred(command, context)
                : CommandExecutionResult.Failure("unknown_command");
            RecordToolUse(command, result);
            _resolutions?.Record(pending.CommandId, result);
            context.AddEvent(CreateEvent(command, context.Tick, result));
        }
    }

    /// <summary>
    /// Publie l'outil d'une action réussie (PRISM-147), depuis le seul endroit du code qui décide
    /// qu'une commande a réussi : le résultat rendu par le handler, ici. Trois conditions, une
    /// définition : <see cref="CommandExecutionResult.Succeeded"/> vrai, <see cref="CommandExecutionResult.Deferred"/>
    /// faux (une action planifiée n'a encore rien fait), et un outil nommé — une action à mains
    /// nues a réussi sans outil, elle n'en publie donc aucun. Aucun état n'est créé ailleurs, et
    /// rien ici ne lit la commande pour en deviner le succès.
    /// </summary>
    private void RecordToolUse(CommandEnvelope command, CommandExecutionResult result)
    {
        if (_onToolUse is null ||
            !result.Succeeded ||
            result.Deferred ||
            result.ToolItemTypeId is not { } toolItemTypeId)
        {
            return;
        }

        _onToolUse(command.AgentId, toolItemTypeId, command.Tick);
    }

    private static readonly string[] ClaimedCellProperties =
        ["target", "position", "station", "parcel", "source", "container"];

    /// <summary>
    /// Reads the cell a command claims, whatever the property the kind uses for it. A command that
    /// names no cell (incarnation, transfer, exchange) claims nothing.
    /// </summary>
    private static bool TryReadClaimedCell(JsonElement payload, out BlockCoordinate cell)
    {
        cell = default;
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var propertyName in ClaimedCellProperties)
        {
            if (!payload.TryGetProperty(propertyName, out var value) ||
                value.ValueKind != JsonValueKind.Object ||
                !value.TryGetProperty("x", out var xElement) ||
                !xElement.TryGetInt32(out var x) ||
                !value.TryGetProperty("y", out var yElement) ||
                !yElement.TryGetInt32(out var y) ||
                !value.TryGetProperty("z", out var zElement) ||
                !zElement.TryGetInt32(out var z))
            {
                continue;
            }

            cell = new BlockCoordinate(x, y, z);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Finds the cells claimed by more than one command of the same tick. Returns
    /// <see langword="null"/> when no cell is contested, so an uncontested tick allocates nothing.
    /// </summary>
    private static Dictionary<BlockCoordinate, List<CellClaimant>>? CollectClaimGroups(
        IReadOnlyList<CommandEnvelope> commands)
    {
        if (commands.Count < 2)
        {
            return null;
        }

        var byCell = new Dictionary<BlockCoordinate, List<CellClaimant>>();
        foreach (var command in commands)
        {
            if (!TryReadClaimedCell(command.Payload, out var cell))
            {
                continue;
            }

            if (!byCell.TryGetValue(cell, out var claimants))
            {
                claimants = [];
                byCell.Add(cell, claimants);
            }

            claimants.Add(new CellClaimant(command.AgentId, command.CommandId));
        }

        Dictionary<BlockCoordinate, List<CellClaimant>>? contested = null;
        foreach (var (cell, claimants) in byCell)
        {
            if (claimants.Count < 2)
            {
                continue;
            }

            contested ??= [];
            contested.Add(cell, claimants);
        }

        return contested;
    }

    /// <summary>
    /// Records the conflicts of a tick. The winner is the first claimant, in the canonical dispatch
    /// order, whose action succeeded; a cell no claimant served has no winner. This reads the
    /// results, it never decides them.
    /// </summary>
    private void RecordSameTickClaims(
        long tick,
        Dictionary<BlockCoordinate, List<CellClaimant>> groups,
        Dictionary<BlockCoordinate, string> winners)
    {
        if (_conflicts is null)
        {
            return;
        }

        foreach (var (cell, claimants) in groups
                     .OrderBy(static entry => entry.Key.X)
                     .ThenBy(static entry => entry.Key.Y)
                     .ThenBy(static entry => entry.Key.Z))
        {
            var winner = winners.GetValueOrDefault(cell);
            _conflicts.RecordCellConflict(
                tick,
                cell,
                "same_tick",
                winner is null ? "no_winner" : "first_success",
                winner,
                claimants
                    .Select(static claimant => $"{claimant.AgentId}:{claimant.CommandId}")
                    .ToArray());
        }
    }

    private readonly record struct CellClaimant(ulong AgentId, string CommandId);

    private static long ReadResolveTick(CommandEnvelope command, JsonElement payload) =>
        payload.ValueKind == JsonValueKind.Object &&
        payload.TryGetProperty("busyUntilTick", out var busyUntil) &&
        busyUntil.ValueKind == JsonValueKind.Number &&
        busyUntil.TryGetInt64(out var resolveTick) &&
        resolveTick > command.Tick
            ? resolveTick
            : checked(command.Tick + 1);

    private static string CreateFingerprint(CommandEnvelope command) =>
        ProtocolJson.Serialize(new CommandFingerprint(
            command.ProtocolVersion,
            command.AgentId,
            command.Kind,
            command.Payload));

    private static EventEnvelope CreateEvent(
        CommandEnvelope command,
        long tick,
        CommandExecutionResult result)
    {
        var payload = JsonSerializer.SerializeToElement(
            new CommandEventPayload(command.CommandId, result.ErrorCode, result.Payload),
            ProtocolJson.Options);
        // Sonde de cycle de vie (REV-107), lecture seule : l'issue publiée.
        LifecycleProbe.RecordOutcome(tick, command.AgentId, command.CommandId, command.Kind, result.ErrorCode);
        return new EventEnvelope(
            ProtocolVersion.Current.ToString(),
            tick,
            $"{command.CommandId}:{tick}",
            result.Deferred
                ? "action_started"
                : result.Succeeded
                    ? "action_completed"
                    : "action_failed",
            command.AgentId,
            payload);
    }

    private sealed record CommandFingerprint(
        string ProtocolVersion,
        ulong AgentId,
        string Kind,
        JsonElement Payload);

    private sealed record CommandEventPayload(
        string CommandId,
        string? Reason,
        JsonElement Result);
}
