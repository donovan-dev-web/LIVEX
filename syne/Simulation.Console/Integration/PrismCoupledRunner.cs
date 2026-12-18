// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Diagnostics;
using System.Threading.Channels;
using Prism.Contracts;
using Simulation.Core.Perception;

namespace Simulation.Console.Integration;

/// <summary>
/// Boucle couplée SYNE ↔ PRISM (SYNE-220/225, R2) : SYNE pilote PRISM tick par tick
/// via un délégué d'exécution et applique les observations
/// reçues à la cognition via <see cref="PrismObservationMapper"/>.
/// </summary>
/// <remarks>
/// Le délégué d'exécution est injectable pour rester testable sans hôte PRISM réel
/// (tests unitaires) ; en production il s'agit de <c>PrismClient.StepAsync</c>.
/// </remarks>
public sealed class PrismCoupledRunner
{
    private readonly Func<TickRequest, CancellationToken, Task<TickResult>> _stepAsync;
    private readonly Func<long, IReadOnlyList<ObservationEnvelope>, IReadOnlyList<CommandEnvelope>> _decide;
    private readonly Action<ulong, IReadOnlyList<Observation>, long>? _onObservations;
    private readonly Func<string, long, IReadOnlyList<ObservationEnvelope>, string, CancellationToken, Task>? _saveCheckpointAsync;
    private readonly Func<string, long, CancellationToken, Task>? _restoreCheckpointAsync;
    private readonly Action<ObservationEnvelope, long>? _onEnvelope;
    private readonly Func<long, CancellationToken, Task>? _onTickApplied;
    private readonly Action<TickResult>? _onTickResult;
    private readonly PrismResourceSites? _resourceSites;
    private readonly PrismItemCatalog? _itemCatalog;
    private readonly IReadOnlySet<ushort>? _tillableMaterials;
    private readonly IReadOnlySet<ushort>? _seedMaterials;
    private readonly Action<ulong, string, string, string, long>? _onCommandFailed;
    private readonly ChannelReader<string>? _manualCheckpointRequests;
    private readonly CoupledPace? _pace;
    private readonly PrismCoupledProfile? _profile = PrismCoupledProfile.FromEnvironment();

    public PrismCoupledRunner(
        Func<TickRequest, CancellationToken, Task<TickResult>> stepAsync,
        Func<long, IReadOnlyList<ObservationEnvelope>, IReadOnlyList<CommandEnvelope>>? decide = null,
        Action<ulong, IReadOnlyList<Observation>, long>? onObservations = null,
        Func<string, long, IReadOnlyList<ObservationEnvelope>, string, CancellationToken, Task>? saveCheckpointAsync = null,
        Func<string, long, CancellationToken, Task>? restoreCheckpointAsync = null,
        Action<ObservationEnvelope, long>? onEnvelope = null,
        Func<long, CancellationToken, Task>? onTickApplied = null,
        PrismResourceSites? resourceSites = null,
        Action<TickResult>? onTickResult = null,
        PrismItemCatalog? itemCatalog = null,
        IReadOnlySet<ushort>? tillableMaterials = null,
        IReadOnlySet<ushort>? seedMaterials = null,
        Action<ulong, string, string, string, long>? onCommandFailed = null,
        ChannelReader<string>? manualCheckpointRequests = null,
        CoupledPace? pace = null)
    {
        ArgumentNullException.ThrowIfNull(stepAsync);
        _stepAsync = stepAsync;
        _decide = decide ?? ((_, _) => Array.Empty<CommandEnvelope>());
        _onObservations = onObservations;
        _saveCheckpointAsync = saveCheckpointAsync;
        _restoreCheckpointAsync = restoreCheckpointAsync;
        _onEnvelope = onEnvelope;
        _onTickApplied = onTickApplied;
        _resourceSites = resourceSites;
        _onTickResult = onTickResult;
        _itemCatalog = itemCatalog;
        _tillableMaterials = tillableMaterials;
        _seedMaterials = seedMaterials;
        _onCommandFailed = onCommandFailed;
        _manualCheckpointRequests = manualCheckpointRequests;
        _pace = pace;
    }

    public async Task<PrismCoupledRunResult> RunAsync(
        long ticks,
        long startTick = 0,
        string? checkpointId = null,
        long checkpointEvery = 0,
        double ticksPerSecond = 0,
        IReadOnlyList<ObservationEnvelope>? initialObservations = null,
        CancellationToken cancellationToken = default)
    {
        if (ticks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticks));
        }

        if (startTick < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startTick));
        }

        if (checkpointEvery < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(checkpointEvery));
        }

        if (!double.IsFinite(ticksPerSecond) || ticksPerSecond < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        }

        if (initialObservations is not null &&
            initialObservations.Any(observation => observation.Tick != startTick - 1))
        {
            throw new ArgumentException(
                "Initial observations must belong to the tick immediately before startTick.",
                nameof(initialObservations));
        }

        var result = new PrismCoupledRunResult { StartTick = startTick, Profile = _profile };

        if (startTick > 0 && !string.IsNullOrWhiteSpace(checkpointId) && _restoreCheckpointAsync is not null)
        {
            await _restoreCheckpointAsync(checkpointId!, startTick, cancellationToken).ConfigureAwait(false);
            result.RestoredCheckpointId = checkpointId;
            result.RestoredCheckpointTick = startTick;
        }

        IReadOnlyList<ObservationEnvelope> previousObservations = initialObservations ?? [];
        for (long i = 0; i < ticks; i++)
        {
            // La cadence se relit à chaque tick : un réglage demandé pendant le
            // run s'applique à la frontière suivante, sans interrompre un tick
            // déjà engagé (REV-13).
            double currentTicksPerSecond = _pace?.TicksPerSecond ?? ticksPerSecond;
            TimeSpan tickInterval = currentTicksPerSecond > 0d
                ? TimeSpan.FromSeconds(1d / currentTicksPerSecond)
                : TimeSpan.Zero;
            long tickStarted = tickInterval > TimeSpan.Zero ? Stopwatch.GetTimestamp() : 0;
            long tick = startTick + i;
            if (cancellationToken.IsCancellationRequested)
            {
                result.Stopped = true;
                break;
            }

            _profile?.BeginDecide(tick);
            var commands = _decide(tick, previousObservations);
            _profile?.EndDecide(tick);

            TickResult tickResult;
            _profile?.BeginStep();
            try
            {
                tickResult = await _stepAsync(
                    new TickRequest(ProtocolVersion.Current.ToString(), tick, commands),
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                result.Stopped = true;
                break;
            }
            catch (Exception exception)
            {
                result.Failure = exception;
                result.FailedAtTick = tick;
                return result;
            }

            if (tickResult.Tick != tick)
            {
                result.Failure = new InvalidOperationException(
                    $"PRISM returned tick {tickResult.Tick} for requested tick {tick}.");
                result.FailedAtTick = tick;
                return result;
            }

            // Trace des issues de commandes (`action_completed` / `action_failed`) :
            // sans elle, une commande refusée par PRISM est invisible côté SYNE.
            _onTickResult?.Invoke(tickResult);

            // Un refus est **attribué** à la consigne envoyée (agent, nature,
            // payload) : c'est ce qui permet au write-back de cesser de redemander
            // une cible que PRISM vient de déclarer inatteignable. Sans cette
            // attribution, l'événement ne porte qu'un `commandId` que SYNE jette.
            if (_onCommandFailed is not null)
            {
                AttributeFailures(commands, tickResult, tick);
            }

            _profile?.EndStep();
            _profile?.BeginApply();
            int receivedChanges = 0;
            foreach (var envelope in tickResult.Observations)
            {
                receivedChanges += ChangeCount(envelope.Changes);
                // Le monde externe est mis à jour avant la cognition : la boucle
                // couplée lit ainsi l'état du tick qu'elle vient de recevoir.
                _onEnvelope?.Invoke(envelope, tick);

                var prismObservation = new PrismAgentObservation(
                    envelope.ProtocolVersion,
                    envelope.Tick,
                    envelope.AgentId,
                    envelope.Changes,
                    envelope.Self);
                var mapped = PrismObservationMapper.ToObservations(
                    prismObservation,
                    _resourceSites,
                    _itemCatalog,
                    _tillableMaterials,
                    _seedMaterials);
                _onObservations?.Invoke(envelope.AgentId, mapped, tick);
            }

            _profile?.EndApply(tickResult.Observations.Count, receivedChanges);

            // Hook d'après-tick (REV-02, décision P4) : SYNE peut publier son flux
            // d'observabilité une fois l'état du tick complètement appliqué. Ce hook
            // ne reçoit aucun état et ne rend rien : il observe, il ne décide pas.
            if (_onTickApplied is not null)
            {
                await _onTickApplied(tick, cancellationToken).ConfigureAwait(false);
            }

            previousObservations = tickResult.Observations;
            result.TicksCompleted++;

            bool shouldSave = checkpointEvery > 0
                && _saveCheckpointAsync is not null
                && (result.TicksCompleted % checkpointEvery == 0);
            if (shouldSave)
            {
                string id = string.IsNullOrWhiteSpace(checkpointId)
                    ? $"coupled-{tick}"
                    : $"{checkpointId}-{tick}";
                await _saveCheckpointAsync!(
                    id,
                    tick,
                    tickResult.Observations,
                    CoupledCheckpointOrigins.Automatic,
                    cancellationToken).ConfigureAwait(false);
                result.LastCheckpointId = id;
                result.LastCheckpointTick = tick;
            }

            while (_manualCheckpointRequests?.TryRead(out var requestedId) == true)
            {
                if (_saveCheckpointAsync is null)
                {
                    throw new InvalidOperationException("La sauvegarde couplée n'est pas configurée.");
                }

                await _saveCheckpointAsync(
                    requestedId,
                    tick,
                    tickResult.Observations,
                    CoupledCheckpointOrigins.Manual,
                    cancellationToken).ConfigureAwait(false);
                result.LastCheckpointId = requestedId;
                result.LastCheckpointTick = tick;
            }

            if (tickInterval > TimeSpan.Zero)
            {
                var remaining = tickInterval - Stopwatch.GetElapsedTime(tickStarted);
                if (remaining > TimeSpan.Zero)
                {
                    try
                    {
                        await Task.Delay(remaining, cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        result.Stopped = true;
                        break;
                    }
                }
            }
        }

        // Arrêt propre demandé : un dernier checkpoint au tick achevé garde un point de reprise.
        if (result.Stopped && result.TicksCompleted > 0 && _saveCheckpointAsync is not null)
        {
            long tick = startTick + result.TicksCompleted - 1;
            string id = $"stop-{tick}";
            try
            {
                await _saveCheckpointAsync(
                    id,
                    tick,
                    previousObservations,
                    CoupledCheckpointOrigins.Automatic,
                    CancellationToken.None).ConfigureAwait(false);
                result.LastCheckpointId = id;
                result.LastCheckpointTick = tick;
            }
            catch (Exception exception)
            {
                result.StopCheckpointError = exception.Message;
            }
        }

        return result;
    }

    /// <summary>
    /// Nombre d'entrées du diff de perception d'une enveloppe. Ce compteur est
    /// le premier suspect d'une dégradation : si PRISM renvoie un diff cumulatif
    /// plutôt que le diff du tick, le flux grossit sans qu'aucun calcul ne change.
    /// </summary>
    private static int ChangeCount(System.Text.Json.JsonElement changes)
    {
        return changes.ValueKind == System.Text.Json.JsonValueKind.Object &&
               changes.TryGetProperty("changes", out System.Text.Json.JsonElement array) &&
               array.ValueKind == System.Text.Json.JsonValueKind.Array
            ? array.GetArrayLength()
            : 0;
    }

    private void AttributeFailures(
        IReadOnlyList<CommandEnvelope> commands,
        TickResult tickResult,
        long tick)
    {
        Dictionary<string, CommandEnvelope> byCommandId = new(StringComparer.Ordinal);
        foreach (CommandEnvelope command in commands)
        {
            byCommandId[command.CommandId] = command;
        }

        if (byCommandId.Count == 0 || tickResult.Events.Count == 0)
        {
            return;
        }

        foreach (EventEnvelope entry in tickResult.Events)
        {
            if (!StringComparer.Ordinal.Equals(entry.Kind, "action_failed") ||
                entry.Payload.ValueKind != System.Text.Json.JsonValueKind.Object ||
                !entry.Payload.TryGetProperty("commandId", out System.Text.Json.JsonElement idElement) ||
                idElement.ValueKind != System.Text.Json.JsonValueKind.String)
            {
                continue;
            }

            string? commandId = idElement.GetString();
            if (commandId is null || !byCommandId.TryGetValue(commandId, out CommandEnvelope? command))
            {
                continue;
            }

            string reason = entry.Payload.TryGetProperty("reason", out System.Text.Json.JsonElement reasonElement) &&
                            reasonElement.ValueKind == System.Text.Json.JsonValueKind.String
                ? reasonElement.GetString()!
                : string.Empty;
            _onCommandFailed!(
                command.AgentId,
                command.Kind,
                command.Payload.GetRawText(),
                reason,
                tick);
        }
    }
}

public sealed class PrismCoupledRunResult
{
    public long StartTick { get; set; }
    public long TicksCompleted { get; set; }
    public Exception? Failure { get; set; }
    public long? FailedAtTick { get; set; }

    /// <summary>Identifiant du checkpoint restauré avant le démarrage (le cas échéant).</summary>
    public string? RestoredCheckpointId { get; set; }

    /// <summary>Tick associé au checkpoint restauré (le cas échéant).</summary>
    public long? RestoredCheckpointTick { get; set; }

    /// <summary>Identifiant du dernier checkpoint sauvegardé pendant le run (le cas échéant).</summary>
    public string? LastCheckpointId { get; set; }

    /// <summary>Tick associé au dernier checkpoint sauvegardé (le cas échéant).</summary>
    public long? LastCheckpointTick { get; set; }

    /// <summary>Vrai si la boucle s'est arrêtée sur une annulation coopérative (arrêt propre).</summary>
    public bool Stopped { get; set; }

    /// <summary>Cause d'échec du checkpoint d'arrêt, sans faire échouer l'arrêt propre.</summary>
    public string? StopCheckpointError { get; set; }

    /// <summary>Relevé de profilage du run (nul hors <c>SYNE_COUPLED_PROFILE</c>).</summary>
    public PrismCoupledProfile? Profile { get; set; }

    public bool Succeeded => Failure is null;
}
