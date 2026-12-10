// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Codec bit-à-bit des snapshots de simulation (SYNE-111) : capture l'état mutable durable d'un
//        SimulationLoop à l'instant T et le restaure sans tirage du PRNG.

using System.Text.Json;
using Simulation.Core.Cognition;
using Simulation.Core.Communication;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Observability;
using Simulation.Core.Prng;
using Simulation.Core.Social;
using Simulation.Core.World;

namespace Simulation.Core.Persistence;

/// <summary>
/// Codec bit-à-bit des snapshots de simulation (SYNE-111) : capture l'état
/// mutable durable d'un <see cref="SimulationLoop"/> à l'instant T et le
/// restaure sans tirage du PRNG. La sérialisation JSON est déterministe
/// (System.Text.Json en indentation simple, ordre de propriétés stable).
/// </summary>
public static class SimulationSnapshotCodec
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>
    /// Version du schéma de snapshot. 3 = books[] (jalon U8). 4 = ajout additif de
    /// <c>territories[]</c>, chaque territoire portant sa liste <c>members</c>
    /// (jalon review/refactor) : les territoires n'étaient pas persistés, donc une
    /// restauration perdait silencieusement toutes les zones et réassignait
    /// implicitement la terre nominale « Communes ». L'addition est
    /// rétro-compatible à la lecture : un snapshot v3 se restaure avec des listes
    /// vides. Bump MAJEUR uniquement pour une rupture de sémantique, pas pour un
    /// champ additif.
    /// </summary>
    // 4 → 5 (arbitrage A0-3, engineVersion 0.17.0) : suppression du champ
    // `collectiveObjective` de `MindSnapshotDto` (l'objectif collectif n'existe
    // plus dans la cognition) et ajout additif des distances de paires liées
    // (`maxBondDistance` / `meanBondDistance`, nullables = non mesuré) dans
    // `groups[]`.
    // L'état d'échange (`exchanges`) est additif et absent quand il est vide :
    // il ne change pas le numéro de schéma.
    public const int SchemaVersion = 5;

    /// <summary>Capte l'état complet du monde + cognition à l'instant T.</summary>
    public static SimulationSnapshot Capture(SimulationLoop loop)
    {
        ArgumentNullException.ThrowIfNull(loop);

        (ulong s0, ulong s1, ulong s2, ulong s3) = loop.Rng.State;

        var entities = new List<EntitySnapshotDto>();
        foreach (Entity entity in loop.World.Entities.OrderBy(static e => e.Id.Value))
        {
            entities.Add(new EntitySnapshotDto(
                entity.Id.Value,
                entity.Species,
                entity.Name,
                entity.Position.X,
                entity.Position.Y,
                entity.Traits.Values.ToList(),
                entity.BornAt));
        }

        var obstacles = new List<ObstacleSnapshotDto>(); // SYNE-220 étape 3c : plus d'obstacle local.

        IReadOnlyList<MindSnapshotDto> minds = CaptureMinds(loop);
        IReadOnlyList<GroupSnapshotDto> groups = CaptureGroups(loop);

        var books = loop.World.Books.Select(book => new BookSnapshotDto(
            book.Id, book.AuthorId, book.Title, book.Content, book.WrittenTick, book.Readers.ToArray())).ToArray();

        // Ordre de pose des zones (déterministe) ; membres en id croissant.
        var territories = loop.World.Territories
            .Select(zone => new TerritorySnapshotDto(
                zone.Id,
                zone.Center.X,
                zone.Center.Y,
                zone.Radius,
                loop.MembersOfTerritory(zone.Id)))
            .ToArray();

        // SYNE-220 étape 3c : plus de gisement local.
        IReadOnlyList<ResourceNodeSnapshotDto>? nodes = null;

        IReadOnlyDictionary<World.ResourceKind, double> stocks = loop.Resources.Snapshot();
        var world = new WorldSnapshotDto(
            loop.World.Size.Width,
            loop.World.Size.Height,
            loop.Options.Agents.Perception.SpatialCellSize,
            entities,
            obstacles,
            stocks[World.ResourceKind.Food],
            stocks[World.ResourceKind.Water],
            stocks[World.ResourceKind.Wood],
            stocks[World.ResourceKind.Mineral],
            books,
            territories,
            nodes);

        return new SimulationSnapshot(
            SchemaVersion,
            ObservabilityContract.EngineVersion,
            loop.CurrentTick,
            new RngStateDto(s0, s1, s2, s3),
            world,
            minds,
            groups,
            loop.Cognition.Groups.NextGroupId,
            RunIdentity.ConfigHash(loop.Options));
    }

    /// <summary>
    /// Capte la <b>cognition seule</b> (SYNE-220 étape 3a) : esprits, groupes,
    /// PRNG, tick et identité de configuration — <b>sans monde</b>, remplacé par une
    /// <see cref="WorldReferenceDto"/>. C'est le snapshot de la reprise couplée : en
    /// mode PRISM le monde appartient à l'hôte et son checkpoint fait foi, donc
    /// embarquer une copie locale ne servait qu'à risquer de la restaurer.
    /// </summary>
    /// <param name="loop">Boucle dont on capture l'état cognitif.</param>
    /// <param name="contentHash">
    /// Empreinte du contenu PRISM au tick capturé, quand l'hôte la fournit ; elle
    /// permet de refuser une cognition ré-alignée sur un monde différent.
    /// </param>
    public static SimulationSnapshot CaptureCognition(SimulationLoop loop, string? contentHash = null)
    {
        ArgumentNullException.ThrowIfNull(loop);

        (ulong s0, ulong s1, ulong s2, ulong s3) = loop.Rng.State;

        return new SimulationSnapshot(
            SchemaVersion,
            ObservabilityContract.EngineVersion,
            loop.CurrentTick,
            new RngStateDto(s0, s1, s2, s3),
            null,
            CaptureMinds(loop),
            CaptureGroups(loop),
            loop.Cognition.Groups.NextGroupId,
            RunIdentity.ConfigHash(loop.Options),
            new WorldReferenceDto(
                loop.World.Size.Width,
                loop.World.Size.Height,
                loop.Options.Agents.Perception.SpatialCellSize,
                string.IsNullOrWhiteSpace(contentHash) ? null : contentHash));
    }

    private static IReadOnlyList<MindSnapshotDto> CaptureMinds(SimulationLoop loop)
    {
        var minds = new List<MindSnapshotDto>();
        foreach ((ulong entityId, MindState mind) in loop.Cognition.MindPairsSorted())
        {
            minds.Add(CaptureMind(entityId, mind));
        }

        return minds;
    }

    private static IReadOnlyList<GroupSnapshotDto> CaptureGroups(SimulationLoop loop)
    {
        var groups = new List<GroupSnapshotDto>();
        foreach (Group group in loop.Cognition.Groups.Active)
        {
            groups.Add(new GroupSnapshotDto(
                group.Id,
                group.BornTick,
                group.Members.ToList(),
                group.MeanCohesion,
                group.LeaderId,
                group.Decision is { } decision ? (int)decision : null,
                group.Consensus,
                group.HadDecision,
                group.MaxBondDistance,
                group.MeanBondDistance));
        }

        return groups;
    }

    private static MindSnapshotDto CaptureMind(ulong entityId, MindState mind)
    {
        var beliefs = new List<BeliefSnapshotDto>();
        foreach (Belief belief in mind.Beliefs.OrderedByFact())
        {
            beliefs.Add(new BeliefSnapshotDto(
                belief.Fact.Subject,
                belief.Fact.Predicate,
                belief.Fact.Value,
                belief.Confidence,
                belief.Source,
                belief.BornTick,
                belief.UpdatedTick,
                belief.ExpiryTick,
                belief.IsDurable));
        }

        List<SpatialChunkSnapshotDto>? spatialChunks = null;
        foreach (SpatialChunkMemory chunk in mind.Spatial.Chunks)
        {
            (spatialChunks ??= []).Add(new SpatialChunkSnapshotDto(
                chunk.ChunkX,
                chunk.ChunkY,
                chunk.TagMask,
                chunk.Confidence,
                chunk.LastSeenTick));
        }

        var trust = new List<TrustSnapshotDto>();
        foreach ((ulong peerId, double value) in mind.Trust.Snapshot())
        {
            trust.Add(new TrustSnapshotDto(peerId, value));
        }

        var outgoing = new List<MessageSnapshotDto>();
        foreach (Message message in mind.Communication.OutgoingSnapshot)
        {
            outgoing.Add(new MessageSnapshotDto(
                message.MessageId,
                message.SenderId,
                message.TargetId,
                (int)message.Type,
                message.Payload,
                message.Confidence,
                message.Hops,
                message.Tick));
        }

        var memory = new List<MemoryEntrySnapshotDto>();
        foreach (MemoryEntry entry in mind.Memory.AllEntries)
        {
            memory.Add(new MemoryEntrySnapshotDto(
                entry.Sequence,
                (int)entry.Category,
                entry.Source,
                entry.Content,
                entry.Confidence,
                entry.StoredAt));
        }

        var successRates = new Dictionary<int, double>();
        foreach ((DesireKind kind, double rate) in mind.SuccessRatesSnapshot())
        {
            successRates[(int)kind] = rate;
        }

        // Champs additifs jalon (0.14.0) : émis seulement quand les drapeaux
        // correspondants sont actifs (sinon null — hash inchangé).
        InventorySnapshotDto? inventoryDto = null;
        if (mind.Inventory is { } inventory)
        {
            var amounts = new Dictionary<int, double>();
            foreach ((World.ResourceKind kind, double amount) in inventory.StateSnapshot())
            {
                if (amount > 0.0)
                {
                    amounts[(int)kind] = amount;
                }
            }

            inventoryDto = new InventorySnapshotDto(amounts);
        }

        IReadOnlyList<CommitmentSnapshotDto>? commitmentDtos = null;
        if (mind.Commitments.Count > 0)
        {
            var commitmentList = new List<CommitmentSnapshotDto>(mind.Commitments.Count);
            foreach (Cognition.Commitment commitment in mind.Commitments)
            {
                commitmentList.Add(new CommitmentSnapshotDto(
                    commitment.ToEntityId,
                    commitment.RequestType,
                    commitment.CreatedTick,
                    commitment.ExpiryTick,
                    (int)commitment.Status,
                    commitment.ResolvedTick));
            }

            commitmentDtos = commitmentList;
        }

        IReadOnlyList<int>? triggeredDtos = mind.TriggeredAtLastDeliberation.Count > 0
            ? mind.TriggeredAtLastDeliberation.Select(kind => (int)kind).ToList()
            : null;

        ExchangeSnapshotDto? exchangesDto = null;
        if (mind.PendingExchangeOffers.Count > 0 ||
            mind.PendingExchangeSettlements.Count > 0 ||
            mind.ProcessedExchangeOffers.Count > 0)
        {
            exchangesDto = new ExchangeSnapshotDto(
                mind.PendingExchangeOffers
                    .OrderBy(offer => offer.OfferId, StringComparer.Ordinal)
                    .Select(CaptureExchangeOffer)
                    .ToArray(),
                mind.PendingExchangeSettlements
                    .OrderBy(settlement => settlement.Offer.OfferId, StringComparer.Ordinal)
                    .Select(settlement => new ExchangeSettlementSnapshotDto(
                        CaptureExchangeOffer(settlement.Offer),
                        settlement.RequestedItem,
                        settlement.RequestedQuantity,
                        settlement.AcceptedTick))
                    .ToArray(),
                mind.ProcessedExchangeOffers
                    .OrderBy(offer => offer.OfferId, StringComparer.Ordinal)
                    .Select(offer => new ProcessedExchangeOfferSnapshotDto(offer.OfferId, offer.ExpiryTick))
                    .ToArray());
        }

        return new MindSnapshotDto(
            entityId,
            new NeedsSnapshotDto(
                mind.Needs.Hunger,
                mind.Needs.Thirst,
                mind.Needs.Fatigue,
                mind.Needs.Safety,
                mind.Needs.Social,
                mind.Needs.Curiosity,
                mind.Needs.Energy),
            new MemorySnapshotDto(mind.Memory.NextSequence, memory),
            beliefs,
            trust,
            outgoing,
            mind.Communication.RelayedIdsSnapshot.ToList(),
            successRates,
            mind.Intention is { } intention
                ? new GoalSnapshotDto(
                    (int)intention.Kind,
                    intention.BornTick,
                    intention.Target?.TargetType,
                    intention.Target?.Label,
                    intention.Target is { } aim ? FormatPosition(aim.Position) : null,
                    intention.Target?.ObservedTick ?? 0UL,
                    intention.Target?.Confidence ?? 0.0)
                : null,
            mind.LastDecision is { } last ? (int)last.Kind : null,
            inventoryDto,
            commitmentDtos,
            mind.LastDeliberationTick,
            triggeredDtos,
            CaptureDecision(mind),
            spatialChunks,
            exchangesDto);
    }

    private static ExchangeOfferSnapshotDto CaptureExchangeOffer(ExchangeOffer offer) =>
        new(
            offer.OfferId,
            offer.ProposerId,
            offer.RecipientId,
            offer.OfferedItem,
            offer.OfferedQuantity,
            (int)offer.RequestedNeed,
            offer.CreatedTick,
            offer.ExpiryTick);

    /// <summary>
    /// Position canonique d'une cible persistée : « X,Y » invariant à la culture
    /// (même format que la trace décisionnelle et les croyances).
    /// </summary>
    private static string FormatPosition(Position position) =>
        string.Concat(
            position.X.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            ",",
            position.Y.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// Trace décisionnelle persistée (D-18) : état, cible crue, scores décomposés,
    /// candidats rejetés, faits justificatifs et résultat d'exécution — la reprise
    /// doit continuer la <b>trajectoire</b> et l'<b>explication</b>.
    /// </summary>
    private static DecisionSnapshotDto? CaptureDecision(MindState mind)
    {
        if (mind.LastDecisionRecord is not { } record)
        {
            return null;
        }

        var scores = record.Scores
            .Select(score => new UtilityScoreSnapshotDto(
                (int)score.Kind,
                score.Benefit,
                score.Cost,
                score.Risk,
                score.Confidence,
                score.PersonalityModifier,
                score.Urgency,
                score.Utility,
                score.SuccessRate))
            .ToList();

        IReadOnlyList<DecisionEvidenceSnapshotDto>? evidence = record.Evidence is { Count: > 0 }
            ? record.Evidence
                .Select(item => new DecisionEvidenceSnapshotDto(item.Source, item.Subject, item.Confidence, item.ObservedTick))
                .ToList()
            : null;

        return new DecisionSnapshotDto(
            record.Tick,
            (int)record.State,
            record.Missing,
            (int)record.Chosen,
            record.Utility,
            scores,
            record.Target?.TargetType,
            record.Target?.Label,
            record.Target is { } target ? FormatPosition(target.Position) : null,
            record.Target?.ObservedTick ?? 0UL,
            record.Target?.Confidence ?? 0.0,
            record.Rejected?.Select(kind => (int)kind).ToList(),
            evidence,
            record.ResultOutcome,
            record.ResultReason);
    }

    /// <summary>Sérialise le snapshot en JSON déterministe (<c>tick_states.state</c>).</summary>
    public static string ToJson(SimulationSnapshot snapshot) =>
        JsonSerializer.Serialize(snapshot, JsonOptions);

    public static SimulationSnapshot FromJson(string json) =>
        JsonSerializer.Deserialize<SimulationSnapshot>(json, JsonOptions)
        ?? throw new InvalidOperationException("Snapshot JSON invalide (null).");

    /// <summary>Code de hachage stable (baseline bit-à-bit).</summary>
    public static ulong Hash(SimulationSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return Fnv1a64.HashUtf8(ToJson(snapshot));
    }
}
