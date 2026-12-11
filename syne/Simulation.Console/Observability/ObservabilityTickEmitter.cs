// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Émetteur du flux d'observabilité : une trame par tick vers les cibles.

using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Simulation.Core.Loop;
using Simulation.Core.Observability;
using Simulation.Core.Population;
using Simulation.Core.Social;
using Simulation.Core.World;

namespace Simulation.Console.Observability;

/// <summary>
/// Implémentée par les sinks capables d'indiquer si quelqu'un écoute. Une cible
/// qui ne l'implémente pas est traitée comme ayant toujours des abonnés, pour
/// ne jamais perdre une trame d'un sink de test existant.
/// </summary>
public interface IObservabilityDemand
{
    /// <summary>Vrai s'il existe au moins un consommateur des trames.</summary>
    bool HasSubscribers { get; }
}

/// <summary>
/// Boucle de simulation « observée » : avance d'un tick (même contrat que
/// <see cref="SimulationLoop.Run"/>), puis diffuse le snapshot + événements du
/// tick sur le serveur WebSocket. Ne tire aucun tirage PRNG supplémentaire
/// (déterminisme préservé).
/// </summary>
public sealed class ObservabilityTickEmitter
{
    /// <summary>
    /// Plafond d'attente d'une diffusion. L'émetteur ne fait pas confiance au
    /// sink pour être borné : un client lent ou un sink bloqué ne doit jamais
    /// figer la boucle de simulation.
    /// </summary>
    private static readonly TimeSpan SinkTimeout = TimeSpan.FromSeconds(5);

    private readonly SimulationLoop _loop;
    private readonly ulong _seed;
    private readonly string _runId;
    private readonly IObservabilitySink _sink;

    public ObservabilityTickEmitter(
        SimulationLoop loop,
        ulong seed,
        IObservabilitySink sink,
        string? runId = null)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(sink);
        _loop = loop;
        _seed = seed;
        _runId = string.IsNullOrWhiteSpace(runId)
            ? ObservabilityContract.RunIdFor(seed)
            : runId;
        _sink = sink;
    }

    public ulong TicksEmitted { get; private set; }

    /// <summary>
    /// Engagements de production à tracer (REV-46), en mode couplé seulement :
    /// l'exécutif vit dans la console de couplage, pas dans la boucle. Sans lui,
    /// aucun événement <c>production_engagement</c> n'est émis.
    /// </summary>
    private Integration.PrismProductionExecutive? _engagements;

    /// <summary>
    /// Branche la trace des engagements de production (REV-46). Lecture seule :
    /// l'émetteur ne fait qu'observer l'état des engagements, il ne le modifie pas.
    /// </summary>
    public void AttachProductionEngagements(Integration.PrismProductionExecutive executive)
    {
        ArgumentNullException.ThrowIfNull(executive);
        _engagements = executive;
    }

    /// <summary>Exécute la boucle jusqu'au tick n° <paramref name="maxTicks"/> en diffusant chaque tick.</summary>
    public async Task RunAsync(int maxTicks)
    {
        if (maxTicks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTicks), "maxTicks doit être &gt; 0.");
        }

        while (_loop.CurrentTick < (ulong)maxTicks)
        {
            _loop.AdvanceOneTick();
            await EmitCurrentTickAsync();
        }
    }

    /// <summary>
    /// Diffuse une trame sans jamais bloquer ni lever : l'observabilité est
    /// best-effort, l'échec d'un client ne doit pas remonter au run.
    /// </summary>
    private async Task SafeBroadcastAsync(string frame)
    {
        try
        {
            await _sink.BroadcastAsync(frame).WaitAsync(SinkTimeout).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException
            or WebSocketException or InvalidOperationException or ObjectDisposedException)
        {
            // Client mort, lent ou fermé : la trame est perdue (V0.1),
            // la simulation continue.
        }
    }

    /// <summary>Vrai si le sink peut diffuser à quelqu'un (cf. <see cref="IObservabilityDemand"/>).</summary>
    private bool HasSubscribers => _sink is not IObservabilityDemand demand || demand.HasSubscribers;

    /// <summary>
    /// Vide les tampons d'événements du tick. La couche d'observabilité en est
    /// le seul consommateur (et le seul appelant de ces <c>Clear*</c>) : sans ce
    /// vidage, un tick non diffusé ferait croître les tampons sans borne et
    /// rejouerait des événements obsolètes à la diffusion suivante.
    /// </summary>
    private void DrainTickBuffers()
    {
        _loop.ClearSeasonChanges();
        _loop.ClearTerritoryChanges();
        _loop.ClearBookChanges();
    }

    /// <summary>Diffuse le snapshot puis les événements du tick courant.</summary>
    public async Task EmitCurrentTickAsync()
    {
        if (!HasSubscribers)
        {
            // Aucun client connecté : la capture du snapshot coûte O(entités) et
            // part dans le vide. On saute ce travail mais on vide les tampons.
            DrainTickBuffers();
            return;
        }

        IReadOnlyList<EnvironmentChange> environmentChanges = Array.Empty<EnvironmentChange>();
        IReadOnlyList<Simulation.Core.Configuration.SeasonChange> seasonChanges = _loop.LastSeasonChanges;
        IReadOnlyList<Simulation.Core.World.TerritoryMembershipChange> territoryChanges = _loop.LastTerritoryChanges;
        IReadOnlyList<Simulation.Core.World.BookChange> bookChanges = _loop.LastBookChanges;

        WorldSnapshot snapshot = WorldSnapshot.Capture(_loop, _seed, _runId);
        await SafeBroadcastAsync(
            ObservabilitySerializer.ToJsonText(ObservabilitySerializer.SnapshotMessage(snapshot)));

        // REV-47 : journal du monde du tick. Chaque fait du monde entre ici avec sa
        // trame d'origine (même type, même charge utile) ; aucune trace par agent et
        // par tick n'y est recopiée, et aucun compteur n'y figure.
        var journal = new System.Collections.Generic.List<System.Text.Json.Nodes.JsonObject>();

        await SafeBroadcastAsync(
            ObservabilitySerializer.ToJsonText(
                ObservabilitySerializer.EventMessage(EventSensor.TickSummary(_loop.CurrentTick, snapshot.AliveCount))));

        if (environmentChanges.Count > 0)
        {
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(
                ObservabilitySerializer.WorldDeltaMessage(
                    _loop.CurrentTick, _runId, environmentChanges)));
            journal.Add(ObservabilitySerializer.WorldDeltaEntry(_loop.CurrentTick, environmentChanges));
        }

        foreach (Simulation.Core.Entities.Entity entity in _loop.World.Entities.OrderBy(e => e.Id.Value))
        {
            if (_loop.Cognition.HasMind(entity.Id.Value))
            {
                Simulation.Core.Cognition.MindState mind = _loop.Cognition.MindOf(entity.Id.Value);
                await SafeBroadcastAsync(
                    ObservabilitySerializer.ToJsonText(
                        ObservabilitySerializer.EventMessage(EventSensor.DecisionMade(_loop.CurrentTick, entity.Id.Value, mind))));

                if (mind.LastActionResult is { } actionResult)
                {
                    await SafeBroadcastAsync(
                        ObservabilitySerializer.ToJsonText(
                            ObservabilitySerializer.EventMessage(EventSensor.ActionCompleted(_loop.CurrentTick, entity.Id.Value, actionResult))));
                }

                // REV-46 : un changement de plan du tick est tracé une fois, au tick
                // exact, avec sa cause brute. Rien n'est émis quand rien ne change.
                if (mind.LastPlanTrace is { } planTrace)
                {
                    await SafeBroadcastAsync(
                        ObservabilitySerializer.ToJsonText(
                            ObservabilitySerializer.EventMessage(
                                EventSensor.PlanChanged(_loop.CurrentTick, entity.Id.Value, planTrace))));
                }
            }
        }

        // REV-46 : engagements de production ouverts, un par agent — objectif, étape,
        // commande en vol, échéance du prochain essai, motif de la dernière issue.
        if (_engagements is { } engagements)
        {
            foreach (Integration.ProductionEngagementObservation engagement in engagements.ObserveEngagements())
            {
                var value = new System.Text.Json.Nodes.JsonObject
                {
                    ["goal"] = engagement.Goal,
                    ["stepIndex"] = engagement.StepIndex,
                    ["stepCount"] = engagement.StepCount,
                    ["step"] = engagement.Step,
                    ["commandId"] = engagement.CommandId,
                    ["issuedTick"] = engagement.IssuedTick,
                    ["retryAtTick"] = engagement.RetryAtTick,
                    // REV-46 : `failures` retiré (décision du propriétaire du 11 décembre
                    // 2026) — un compteur se recalcule à la lecture sur `lastReason` et
                    // les trames d'événement. Aucun agrégat, même petit.
                    ["lastReason"] = engagement.LastReason,
                };
                var engagementEvent = new ExternalEvent(
                    ObservabilityContract.ProductionEngagement,
                    _loop.CurrentTick,
                    AgentId: engagement.AgentId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Action: engagement.Step,
                    Cause: engagement.LastReason,
                    Value: value);
                await SafeBroadcastAsync(
                    ObservabilitySerializer.ToJsonText(
                        ObservabilitySerializer.EventMessage(engagementEvent)));
            }
        }

        foreach (Simulation.Core.Communication.MessageSent sent in _loop.Cognition.Communication.LastSent)
        {
            JsonObject sentJson = ObservabilitySerializer.EventMessage(EventSensor.MessageSent(_loop.CurrentTick, sent));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(sentJson));
            journal.Add(sentJson);
        }

        foreach (Simulation.Core.Communication.MessageReceived received in _loop.Cognition.Communication.LastReceived)
        {
            JsonObject receivedJson = ObservabilitySerializer.EventMessage(EventSensor.MessageReceived(_loop.CurrentTick, received));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(receivedJson));
            journal.Add(receivedJson);
        }

        foreach (GroupFormation formed in _loop.Cognition.Groups.LastFormed)
        {
            // Un groupe peut se former puis se dissoudre dans le même tick : il
            // figure alors dans LastFormed mais plus dans Active. GroupOf renvoyait
            // une exception, ce qui interrompait la boucle de simulation.
            Group? group = GroupOf(formed.GroupId);
            if (group is null)
            {
                continue;
            }

            JsonObject formedJson = ObservabilitySerializer.EventMessage(EventSensor.GroupFormed(_loop.CurrentTick, group));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(formedJson));
            journal.Add(formedJson);
        }

        foreach (GroupDissolution dissolved in _loop.Cognition.Groups.LastDissolved)
        {
            JsonObject dissolvedJson = ObservabilitySerializer.EventMessage(EventSensor.GroupDissolved(_loop.CurrentTick, dissolved));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(dissolvedJson));
            journal.Add(dissolvedJson);
        }

        foreach (GroupDecision decision in _loop.Cognition.Groups.LastDecisions)
        {
            JsonObject decisionJson = ObservabilitySerializer.EventMessage(EventSensor.GroupDecision(_loop.CurrentTick, decision));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(decisionJson));
            journal.Add(decisionJson);
        }

        foreach (BirthObservation birth in _loop.Cognition.Birth.LastBirths)
        {
            JsonObject birthJson = ObservabilitySerializer.EventMessage(EventSensor.AgentSpawned(_loop.CurrentTick, birth));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(birthJson));
            journal.Add(birthJson);
        }

        foreach (DeathObservation death in _loop.Cognition.Death.LastDeaths)
        {
            JsonObject diedJson = ObservabilitySerializer.EventMessage(EventSensor.AgentDied(_loop.CurrentTick, death));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(diedJson));
            journal.Add(diedJson);
        }

        // SYNE-220 étape 3c : plus de modification d'environnement locale.

        foreach (Simulation.Core.Configuration.SeasonChange change in seasonChanges)
        {
            JsonObject seasonJson = ObservabilitySerializer.EventMessage(
                EventSensor.SeasonChanged(_loop.CurrentTick, change));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(seasonJson));
            journal.Add(seasonJson);
        }

        foreach (Simulation.Core.World.TerritoryMembershipChange change in territoryChanges)
        {
            JsonObject membershipJson = ObservabilitySerializer.EventMessage(
                EventSensor.TerritoryMembershipChanged(_loop.CurrentTick, change));
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(membershipJson));
            journal.Add(membershipJson);
        }

        foreach (Simulation.Core.World.BookChange change in bookChanges)
        {
            ExternalEvent bookEvent = change.Kind == Simulation.Core.World.BookChangeKind.Written
                ? EventSensor.BookWritten(_loop.CurrentTick, change)
                : EventSensor.BookRead(_loop.CurrentTick, change);
            JsonObject bookJson = ObservabilitySerializer.EventMessage(bookEvent);
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(bookJson));
            journal.Add(bookJson);
        }

        // REV-47 : la trame de journal clôt le tick — elle ne sort que si le tick a
        // produit au moins un fait du monde, jamais vide.
        if (journal.Count > 0)
        {
            await SafeBroadcastAsync(ObservabilitySerializer.ToJsonText(
                ObservabilitySerializer.WorldEventsMessage(_loop.CurrentTick, _runId, journal)));
        }

        DrainTickBuffers();
        TicksEmitted++;
    }

    /// <summary>
    /// Résout le groupe vivant d'un événement, ou <c>null</c> s'il n'est plus
    /// actif (dissolution dans le même tick).
    /// </summary>
    private Group? GroupOf(ulong groupId)
    {
        foreach (Group group in _loop.Cognition.Groups.Active)
        {
            if (group.Id == groupId)
            {
                return group;
            }
        }

        return null;
    }
}
