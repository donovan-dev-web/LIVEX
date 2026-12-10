// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Restauration bit-à-bit d'un snapshot : reconstruit l'état sans consommer de tirages PRNG.

using Simulation.Core.Cognition;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Loop;
using Simulation.Core.Observability;
using Simulation.Core.Prng;
using Simulation.Core.Social;
using WorldNamespace = Simulation.Core.World;

namespace Simulation.Core.Persistence;

/// <summary>
/// Restauration bit-à-bit (SYNE-111/112) : reconstruit un <see cref="SimulationLoop"/>
/// depuis un <see cref="SimulationSnapshot"/> sans retirer de tirages au PRNG.
/// Les états dérivés (grille spatiale, cache de chemins, buffers par-tick) sont
/// reconstruits déterministiquement. La boucle reprend exactement au tick T.
/// </summary>
public static class SimulationSnapshotRestorer
{
    /// <summary>
    /// Restaure une boucle exécutable depuis le snapshot. L'appelant doit fournir
    /// les options de config du run (persistées par ailleurs : <c>runs.config</c>).
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Le snapshot ne porte pas de monde (capture de cognition seule, étape 3a) :
    /// ce chemin reconstruirait une boucle vide et la ferait passer pour une
    /// reprise. Le monde doit alors venir de l'hôte, et la reprise passer par
    /// <see cref="RestoreCognition"/>.
    /// </exception>
    public static SimulationLoop Restore(SimulationSnapshot snapshot, SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(options);

        if (snapshot.World is not { } worldDto)
        {
            throw new InvalidOperationException(
                "Snapshot de cognition seule (sans monde) : impossible de reconstruire une boucle locale. " +
                "Le monde doit venir de l'hôte (PRISM) et l'état cognitif être réappliqué par RestoreCognition.");
        }

        WorldNamespace.PrismWorldAdapter world = RestoreWorld(worldDto);
        var territoryMembership = RestoreTerritoryMembership(worldDto);

        var rng = new Xoshiro256StarStar(
            snapshot.Rng.S0,
            snapshot.Rng.S1,
            snapshot.Rng.S2,
            snapshot.Rng.S3);

        var loop = new SimulationLoop(world, rng, options);

        // Gisements localisés (Phase 0) : la disposition sauvegardée (quantités
        // comprises) remplace celle que l'init vient de poser — sinon une reprise
        // repartirait sur des gisements pleins alors que la trajectoire continue sur
        // des sources entamées, et le prochain tick divergerait du run continu.
        loop.RestoreResourceNodes(worldDto.ResourceNodes);
        loop.Resources.RestoreState(worldDto.FoodStock, worldDto.WaterStock, worldDto.WoodStock, worldDto.MineralStock);
        loop.RestoreTerritoryMembership(territoryMembership);

        RestoreCognition(loop, snapshot);
        return loop;
    }

    private static WorldNamespace.PrismWorldAdapter RestoreWorld(WorldSnapshotDto dto)
    {
        var world = new WorldNamespace.PrismWorldAdapter(
            new WorldNamespace.WorldSize((int)dto.Width, (int)dto.Height),
            contentHash: null);

        foreach (TerritorySnapshotDto territory in dto.Territories ?? [])
        {
            world.AddTerritory(new WorldNamespace.Territory(
                territory.Id,
                new WorldNamespace.Position(territory.CenterX, territory.CenterY),
                territory.Radius));
        }

        foreach (BookSnapshotDto bookDto in dto.Books ?? [])
        {
            var book = new WorldNamespace.Book(bookDto.Id, bookDto.AuthorId, bookDto.Title, bookDto.Content)
            {
                WrittenTick = bookDto.WrittenTick,
            };
            book.RestoreReaders(bookDto.Readers);
            world.AddBook(book);
        }

        foreach (EntitySnapshotDto entity in dto.Entities)
        {
            var traits = new TraitSet(entity.Traits.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
            var rebuilt = new Entity(
                new EntityId(entity.Id),
                entity.Species,
                entity.Name,
                new WorldNamespace.Position(entity.X, entity.Y),
                traits,
                entity.BornAt);
            world.AddEntity(rebuilt);
        }

        return world;
    }

    /// <summary>
    /// Appartenance effective par zone au tick T. Alimente l'état précédent du
    /// suivi de territoire pour que le premier tick restauré ne réémette pas
    /// d'entrées déjà acquises avant la sauvegarde.
    /// </summary>
    private static IReadOnlyDictionary<string, IReadOnlyList<ulong>> RestoreTerritoryMembership(WorldSnapshotDto dto)
    {
        var membership = new Dictionary<string, IReadOnlyList<ulong>>(StringComparer.Ordinal);
        foreach (TerritorySnapshotDto territory in dto.Territories ?? [])
        {
            membership[territory.Id] = territory.Members;
        }

        return membership;
    }

    /// <summary>
    /// Restaure la cognition, le tick SYNE et son état PRNG dans une boucle
    /// existante, sans toucher au monde (SYNE-225).
    /// </summary>
    /// <remarks>
    /// C'est le point d'entrée de la reprise couplée : en mode PRISM, le monde
    /// appartient à l'hôte externe et le reconstruire localement écraserait
    /// l'état autoritaire. La cognition et le curseur local de reprise reviennent
    /// du snapshot ; les entités sont ré-alignées par les observations du premier
    /// tick reçu.
    /// </remarks>
    public static void RestoreCognition(
        SimulationLoop loop,
        SimulationSnapshot snapshot,
        string? expectedContentHash = null)
    {
        ArgumentNullException.ThrowIfNull(loop);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (expectedContentHash is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(expectedContentHash);
        }

        if (snapshot.World is null)
        {
            WorldReferenceDto worldReference = snapshot.WorldReference
                ?? throw new InvalidOperationException("Snapshot cognitif sans référence de monde.");
            ulong expectedConfigHash = RunIdentity.ConfigHash(loop.Options);
            if (snapshot.ConfigHash != expectedConfigHash)
            {
                throw new InvalidOperationException(
                    "La configuration SYNE du snapshot ne correspond pas à la configuration de reprise.");
            }

            if (!string.Equals(snapshot.EngineVersion, ObservabilityContract.EngineVersion, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "La version du moteur SYNE du snapshot ne correspond pas à la version de reprise.");
            }

            if (worldReference.Width != loop.World.Size.Width ||
                worldReference.Height != loop.World.Size.Height ||
                worldReference.CellSize != loop.Options.Agents.Perception.SpatialCellSize)
            {
                throw new InvalidOperationException(
                    "Les dimensions ou la taille de cellule du monde SYNE ne correspondent pas au snapshot.");
            }

            if (expectedContentHash is not null &&
                !string.Equals(worldReference.ContentHash, expectedContentHash, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Le contentHash PRISM du snapshot ne correspond pas au monde restauré.");
            }
        }

        var minds = new Dictionary<ulong, MindState>();
        // Les esprits restaurés reconstruisent mémoire/confiance depuis les
        // options **effectives** de la boucle (sous-arbre agents mis à
        // l'échelle temporelle) — avec un profil à dt ≠ 1, les taux de
        // décroissance restaurés doivent être ceux du run sauvé, pas ceux du
        // fichier de config brut.
        SimulationOptions mindOptions = loop.Cognition.EffectiveOptions;
        foreach (MindSnapshotDto mindDto in snapshot.Minds)
        {
            minds[mindDto.EntityId] = RestoreMind(mindDto, mindOptions);
        }

        // Les entités absentes du monde (monde externe pas encore ré-observé) ne
        // doivent pas empêcher la reprise : leurs esprits reviennent et seront
        // rattachés dès que l'adaptateur les aura ré-indexés.

        var groups = new List<Group>();
        foreach (GroupSnapshotDto group in snapshot.Groups)
        {
            var rebuilt = new Group(group.Id, group.BornTick, group.Members.ToList())
            {
                MeanCohesion = group.MeanCohesion,
                LeaderId = group.LeaderId,
                Decision = group.Decision is { } decision ? (DesireKind)decision : null,
                Consensus = group.Consensus,
                HadDecision = group.HadDecision,
                MaxBondDistance = group.MaxBondDistance,
                MeanBondDistance = group.MeanBondDistance,
            };
            groups.Add(rebuilt);
        }

        loop.Cognition.RestoreState(minds, groups, snapshot.NextGroupId);
        loop.RestoreState(
            snapshot.Tick,
            new Xoshiro256StarStar(snapshot.Rng.S0, snapshot.Rng.S1, snapshot.Rng.S2, snapshot.Rng.S3));
    }

    /// <summary>
    /// Reconstruction de la trace décisionnelle persistée (D-18) : état, cible
    /// crue (avec âge et confiance), scores décomposés, candidats rejetés, faits
    /// justificatifs et résultat d'exécution.
    /// </summary>
    private static DecisionRecord RestoreDecision(DecisionSnapshotDto dto)
    {
        var scores = dto.Scores
            .Select(score => new UtilityScore(
                (DesireKind)score.Kind,
                score.Benefit,
                score.Cost,
                score.Risk,
                score.Confidence,
                score.PersonalityModifier,
                score.Urgency,
                score.Utility,
                score.SuccessRate))
            .ToList();

        GoalTarget? target = null;
        if (dto.TargetLabel is { } label &&
            KnowledgeBuilder.TryParsePosition(dto.TargetPosition ?? string.Empty, out WorldNamespace.Position position))
        {
            target = new GoalTarget(
                dto.TargetType ?? "node",
                Prng.Fnv1a64.HashUtf8(label),
                label,
                position,
                dto.TargetObservedTick,
                dto.TargetConfidence);
        }

        IReadOnlyList<DecisionEvidence>? evidence = dto.Evidence?
            .Select(item => new DecisionEvidence(item.Source, item.Subject, item.Confidence, item.ObservedTick))
            .ToList();
        IReadOnlyList<DesireKind>? rejected = dto.Rejected?.Select(kind => (DesireKind)kind).ToList();

        return new DecisionRecord(
            dto.Tick,
            EntityId: 0,
            Deliberated: dto.State is (int)DecisionState.New,
            Interrupted: dto.State is (int)DecisionState.Interrupted,
            (DesireKind)dto.Chosen,
            dto.Utility,
            scores,
            (DecisionState)dto.State,
            dto.Missing,
            target,
            evidence,
            rejected,
            dto.ResultOutcome,
            dto.ResultReason);
    }

    /// <summary>
    /// Objectif persisté → objectif restauré, <b>cible comprise</b>. Une intention
    /// restaurée sans sa destination ferait diverger le premier tick repris du run
    /// continu (le but n'est plus le même état visé) : la cible fait donc partie du
    /// contrat d'état de reprise.
    /// </summary>
    private static Goal RestoreGoal(GoalSnapshotDto dto)
    {
        GoalTarget? target = null;
        if (dto.TargetLabel is { } label &&
            KnowledgeBuilder.TryParsePosition(dto.TargetPosition ?? string.Empty, out WorldNamespace.Position position))
        {
            target = new GoalTarget(
                dto.TargetType ?? "node",
                Prng.Fnv1a64.HashUtf8(label),
                label,
                position,
                dto.TargetObservedTick,
                dto.TargetConfidence);
        }

        return new Goal((DesireKind)dto.Kind, dto.BornTick, target);
    }

    private static MindState RestoreMind(MindSnapshotDto dto, SimulationOptions options)
    {
        var mind = new MindState(options)
        {
            Intention = dto.Intention is { } intention ? RestoreGoal(intention) : null,
        };

        var memory = new List<MemoryEntry>(dto.Memory.Entries.Count);
        foreach (MemoryEntrySnapshotDto entry in dto.Memory.Entries)
        {
            memory.Add(new MemoryEntry(
                entry.Sequence,
                (MemoryCategory)entry.Category,
                entry.Source,
                entry.Content,
                entry.Confidence,
                entry.StoredAt));
        }

        var beliefs = new List<Belief>();
        foreach (BeliefSnapshotDto belief in dto.Beliefs)
        {
            beliefs.Add(new Belief(
                new Fact(belief.Subject, belief.Predicate, belief.Value),
                belief.Confidence,
                belief.Source,
                belief.BornTick,
                belief.UpdatedTick,
                belief.ExpiryTick,
                belief.Durable));
        }

        var trust = new List<(ulong PeerId, double Trust)>();
        foreach (TrustSnapshotDto relation in dto.Trust)
        {
            trust.Add((relation.PeerId, relation.Trust));
        }

        var outgoing = new List<Message>();
        foreach (MessageSnapshotDto message in dto.OutgoingMessages)
        {
            outgoing.Add(new Message(
                message.MessageId,
                message.SenderId,
                message.TargetId,
                (MessageType)message.Type,
                message.Payload,
                message.Confidence,
                message.Hops,
                message.Tick));
        }

        var successRates = new Dictionary<DesireKind, double>();
        foreach ((int kind, double rate) in dto.SuccessRates)
        {
            successRates[(DesireKind)kind] = rate;
        }

        // Champs additifs jalon (0.14.0) — absents des snapshots antérieurs.
        IReadOnlyDictionary<WorldNamespace.ResourceKind, double>? inventoryAmounts = null;
        if (dto.Inventory is { } inventoryDto)
        {
            var amounts = new Dictionary<WorldNamespace.ResourceKind, double>();
            foreach ((int kind, double amount) in inventoryDto.Amounts)
            {
                amounts[(WorldNamespace.ResourceKind)kind] = amount;
            }

            inventoryAmounts = amounts;
        }

        IReadOnlyList<Commitment>? commitments = null;
        if (dto.Commitments is { } commitmentDtos)
        {
            var restored = new List<Commitment>(commitmentDtos.Count);
            foreach (CommitmentSnapshotDto commitmentDto in commitmentDtos)
            {
                restored.Add(Commitment.Restore(
                    commitmentDto.ToEntityId,
                    commitmentDto.RequestType,
                    commitmentDto.CreatedTick,
                    commitmentDto.ExpiryTick,
                    (CommitmentStatus)commitmentDto.Status,
                    commitmentDto.ResolvedTick));
            }

            commitments = restored;
        }

        IReadOnlyList<DesireKind>? triggered = dto.TriggeredAtLastDeliberation is { } triggeredDtos
            ? triggeredDtos.Select(kind => (DesireKind)kind).ToList()
            : null;

        var needs = BodyNeeds.FromState(
            dto.Needs.Hunger,
            dto.Needs.Thirst,
            dto.Needs.Fatigue,
            dto.Needs.Safety,
            dto.Needs.Social,
            dto.Needs.Curiosity,
            dto.Needs.Energy);

        var memoryState = new Memory(options.Agents.Memory);
        memoryState.RestoreState(memory, dto.Memory.NextSequence);
        var beliefsState = new BeliefSet();
        beliefsState.RestoreState(beliefs);
        SpatialMemory? spatialState = null;
        if (dto.SpatialChunks is { Count: > 0 } spatialChunks)
        {
            spatialState = new SpatialMemory();
            spatialState.RestoreState(spatialChunks.Select(chunk => new SpatialChunkMemory(
                chunk.ChunkX,
                chunk.ChunkY,
                chunk.TagMask,
                chunk.Confidence,
                chunk.LastSeenTick)));
        }

        var trustState = new Relationships(options.Agents.Trust);
        trustState.RestoreState(trust);
        var communicationState = new CommunicationState();
        communicationState.RestoreState(outgoing, dto.RelayedMessageIds);

        mind.RestoreState(
            needs,
            memoryState,
            beliefsState,
            trustState,
            communicationState,
            successRates,
            factors: null,
            mind.Intention,
            inventoryAmounts,
            commitments,
            dto.LastDeliberationTick,
            triggered,
            spatialState);
        if (dto.Exchanges is { } exchangesDto)
        {
            mind.RestoreExchangeState(
                exchangesDto.PendingOffers.Select(RestoreExchangeOffer).ToArray(),
                exchangesDto.PendingSettlements.Select(settlement => new ExchangeSettlement(
                    RestoreExchangeOffer(settlement.Offer),
                    settlement.RequestedItem,
                    settlement.RequestedQuantity,
                    settlement.AcceptedTick)).ToArray(),
                exchangesDto.ProcessedOffers
                    .Select(offer => new ProcessedExchangeOffer(offer.OfferId, offer.ExpiryTick))
                    .ToArray());
        }

        mind.RestoreLastDecision(dto.LastDecisionKind is { } lastKind ? (DesireKind)lastKind : null);
        if (dto.Decision is { } decisionDto)
        {
            // Continuation de l'EXPLICATION (D-18) : trace complète restaurée —
            // état, cible crue, scores décomposés, candidats rejetés, faits
            // justificatifs et résultat. Le snapshot d'état ne suffisait pas.
            mind.RestoreDecisionRecord(RestoreDecision(decisionDto));
        }

        return mind;
    }

    private static ExchangeOffer RestoreExchangeOffer(ExchangeOfferSnapshotDto dto) =>
        new(
            dto.OfferId,
            dto.ProposerId,
            dto.RecipientId,
            dto.OfferedItem,
            dto.OfferedQuantity,
            (ExchangeNeedKind)dto.RequestedNeed,
            dto.CreatedTick,
            dto.ExpiryTick);
}
