// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : État mental d'une entité : besoins, désirs, croyances, souvenirs et intentions.

using Simulation.Core.Actions;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.World;

namespace Simulation.Core.Cognition;

// Arbitrage A0-3 (17/10/2026) : `GroupObjective` (SYNE-076) et
// `MindState.CollectiveObjective` restent supprimés. Une décision collective
// peut servir de repli d'action uniquement quand l'agent n'a pas de décision
// individuelle valide; elle n'est pas persistée dans l'état mental.

/// <summary>
/// État cognitif d'une entité (perception, mémoire,
/// croyances, décision) : mémoire, croyances, besoins, intention et trace de
/// décision (DecisionRecord minimal).
/// <para>
/// Depuis engineVersion 0.14.0 : inventaire (D8, si <c>agents.inventory.enabled</c>),
/// engagements (D5, si <c>agents.commitments.enabled</c>) et état de saillance
/// (D2 : besoins déclenchés à la dernière délibération, tick de celle-ci).
/// </para>
/// </summary>
public sealed class MindState
{
    private readonly Dictionary<DesireKind, double> _successRates = new();

    // Loi de datation (REV-115) : tick du dernier refus nommé par libellé de cible.
    private readonly Dictionary<string, ulong> _refutedAt = new(StringComparer.Ordinal);

    /// <summary>
    /// Loi de connaissance (REV-115) : <b>la connaissance la plus récente l'emporte</b>.
    /// Un refus nommé n'efface pas le souvenir — l'historique reste — il le
    /// <b>contredit</b> à partir de ce tick. Uniforme : aucun cas par ressource.
    /// </summary>
    public void Refute(string label, ulong tick)
    {
        if (!string.IsNullOrWhiteSpace(label))
        {
            _refutedAt[label] = tick;
        }
    }

    /// <summary>
    /// Vrai si un refus au moins aussi récent que le souvenir le contredit : la
    /// mémoire ne peut alors pas rétablir la croyance d'atteignabilité.
    /// </summary>
    public bool IsRefutedAt(string label, ulong storedAt) =>
        !string.IsNullOrWhiteSpace(label) &&
        _refutedAt.TryGetValue(label, out ulong refusedAt) &&
        refusedAt >= storedAt;

    public MindState(SimulationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Memory = new Memory(options.Agents.Memory);
        Beliefs = new BeliefSet();
        Spatial = new SpatialMemory();
        Trust = new Relationships(options.Agents.Trust);
        Needs = new BodyNeeds();
        Communication = new CommunicationState();
        Inventory = options.Agents.Actions.Inventory.Enabled
            ? new Inventory(options.Agents.Actions.Inventory.CapacityWeight)
            : null;
        KnowledgeBuilder.SeedRecipeKnowledge(Beliefs, options.Agents.Knowledge);
    }

    private MindState(SimulationOptions options, Memory memory, BeliefSet beliefs, Relationships trust)
    {
        ArgumentNullException.ThrowIfNull(options);
        Memory = memory;
        Beliefs = beliefs;
        Spatial = new SpatialMemory();
        Trust = trust;
        Needs = new BodyNeeds();
        Communication = new CommunicationState();
        Inventory = options.Agents.Actions.Inventory.Enabled
            ? new Inventory(options.Agents.Actions.Inventory.CapacityWeight)
            : null;
        KnowledgeBuilder.SeedRecipeKnowledge(Beliefs, options.Agents.Knowledge);
    }

    public Memory Memory { get; }

    public BeliefSet Beliefs { get; }

    /// <summary>
    /// Mémoire spatiale par chunk (SYNE-221) : masque de tags cru et confiance par
    /// région. Alimentée par les résumés de région du flux PRISM ; vide (et sans
    /// effet) tant qu'aucun résumé n'est reçu, donc la trajectoire locale est
    /// inchangée.
    /// </summary>
    public SpatialMemory Spatial { get; }

    public Relationships Trust { get; }

    /// <summary>
    /// Points de prospection <b>effectivement atteints</b> (REV-80), par besoin : ce que
    /// l'agent a déjà regardé, avec le tick. Une mare qu'il n'a pas encore vue n'est donc
    /// jamais crue connue : la mémoire de région dit « il y a de l'eau par ici », ces
    /// points disent « j'y suis allé et je n'ai rien vu ». Liste bornée et ordonnée par
    /// tick (éviction du plus ancien), sans PRNG : deux exécutions balaient les mêmes
    /// points dans le même ordre. <b>Transitoire</b> : perdue à la reprise d'un
    /// checkpoint, comme `Carried` — la prochaine décision rebalaie, sans décision
    /// fausse entre les deux.
    /// </summary>
    public IReadOnlyList<SearchedPoint> SearchedPoints => _searchedPoints;

    private readonly List<SearchedPoint> _searchedPoints = [];

    /// <summary>Nombre maximal de points de prospection retenus par entité.</summary>
    public const int MaximumSearchedPoints = 64;

    /// <summary>
    /// Enregistre un point de prospection atteint. Sans effet si un point du même besoin
    /// est déjà mémorisé à moins de <paramref name="tolerance"/> unités (le balayage ne
    /// répète pas le même endroit).
    /// </summary>
    internal void RecordSearchedPoint(DesireKind kind, World.Position position, ulong tick, double tolerance)
    {
        foreach (SearchedPoint known in _searchedPoints)
        {
            if (known.Kind == kind && known.Position.DistanceTo(position) <= tolerance)
            {
                return;
            }
        }

        _searchedPoints.Add(new SearchedPoint(kind, position, tick));
        while (_searchedPoints.Count > MaximumSearchedPoints)
        {
            _searchedPoints.RemoveAt(0);
        }
    }

    /// <summary>Vrai si un point de prospection de ce besoin est mémorisé à cette distance ou moins.</summary>
    internal bool HasSearchedNear(DesireKind kind, World.Position position, double tolerance)
    {
        foreach (SearchedPoint known in _searchedPoints)
        {
            if (known.Kind == kind && known.Position.DistanceTo(position) <= tolerance)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>État de communication (files sortante/entrante, relais — SYNE-050 → 054).</summary>
    public CommunicationState Communication { get; }

    /// <summary>
    /// Inventaire de l'entité (D8) — <c>null</c> tant
    /// que <c>agents.inventory.enabled</c> est faux (comportement historique :
    /// Eat/Drink consomment directement les réserves mondiales).
    /// </summary>
    public Inventory? Inventory { get; }

    /// <summary>
    /// Ce que l'agent <b>porte</b> d'après la dernière observation de l'hôte
    /// (SYNE-223) : identifiant de contenu → quantité. En mode couplé, c'est
    /// l'inventaire PRISM qui fait foi ; SYNE ne le devine pas et ne le modifie
    /// pas. <b>Transitoire</b> : ré-observé à chaque trame, il n'est pas persisté
    /// (une reprise le retrouve à la première observation, sans décision entre
    /// les deux).
    /// </summary>
    public IReadOnlyDictionary<string, int> Carried => _carried;

    private Dictionary<string, int> _carried = new(StringComparer.Ordinal);

    /// <summary>Quantité portée d'un objet (0 s'il n'en porte pas).</summary>
    public int CarriedCount(string item)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(item);
        return _carried.TryGetValue(item, out int quantity) ? quantity : 0;
    }

    /// <summary>Remplace l'inventaire observé (les piles vides sont omises).</summary>
    internal void ObserveCarried(IReadOnlyDictionary<string, int> carried)
    {
        ArgumentNullException.ThrowIfNull(carried);
        var next = new Dictionary<string, int>(carried.Count, StringComparer.Ordinal);
        foreach ((string item, int quantity) in carried)
        {
            if (quantity > 0 && !string.IsNullOrWhiteSpace(item))
            {
                next[item] = quantity;
            }
        }

        _carried = next;
    }

    /// <summary>Engagements communicationnels actifs (D5, version minimale — au plus un par pair).</summary>
    public List<Commitment> Commitments { get; } = new();

    internal List<ExchangeOffer> PendingExchangeOffers { get; } = new();

    internal List<ExchangeSettlement> PendingExchangeSettlements { get; } = new();

    internal List<ProcessedExchangeOffer> ProcessedExchangeOffers { get; } = new();

    /// <summary>Besoins dont le seuil était franchi à la dernière délibération (contrôle de saillance D2).</summary>
    internal IReadOnlyList<DesireKind> TriggeredAtLastDeliberation { get; private set; } = [];

    /// <summary>Tick de la dernière délibération complète (D2 : filet de sécurité périodique).</summary>
    internal ulong LastDeliberationTick { get; private set; }

    /// <summary>Score de saillance du dernier contrôle (D2 : traçabilité ECHOS).</summary>
    public double LastSalienceScore { get; internal set; }

    /// <summary>Vrai si la dernière itération a sauté la délibération faute de saillance (D2 : traçabilité ECHOS).</summary>
    public bool SkippedBySalience { get; internal set; }

    public BodyNeeds Needs { get; }

    /// <summary>Facteurs de personnalité dérivés des traits (résolus à la première exécution).</summary>
    public AgentFactors? Factors { get; set; }

    /// <summary>Objectif courant (intention) — nul tant qu'aucune délibération n'a eu lieu.</summary>
    public Goal? Intention { get; set; }

    /// <summary>
    /// Objet visé par le désir de production (SYNE-223) : renseigné à la
    /// délibération quand la section est active. L'intention <c>Produce</c> s'en
    /// sert pour porter un but stable (« item:stone_pickaxe ») d'un tick à l'autre.
    /// <b>Transitoire</b> : il est réévalué à chaque délibération.
    /// </summary>
    public string? ProductionGoal { get; set; }

    /// <summary>
    /// Plan en cours d'exécution (SYNE-223, planificateur actif seulement).
    /// <b>Transitoire</b> : non persisté — il est redérivé à la délibération
    /// suivante à partir des mêmes entrées (aucun tirage PRNG en jeu).
    /// </summary>
    public PlannerState? Plan { get; set; }

    /// <summary>
    /// Dernier changement de plan <b>du tick courant</b> (REV-46) : adopté, étape
    /// franchie, terminé ou replanifié, avec la cause brute. Remis à zéro au début
    /// de chaque tick (comme <see cref="DeliberatedThisTick"/>) ; l'observabilité le
    /// lit pour tracer le plan sans le reconstruire.
    /// </summary>
    public PlanTrace? LastPlanTrace { get; internal set; }

    public UtilityScore? LastDecision { get; private set; }

    /// <summary>Trace complète de la dernière décision.</summary>
    public DecisionRecord? LastDecisionRecord { get; private set; }

    /// <summary>
    /// État de la décision <b>du tick courant</b> (<c>New</c>, <c>Holdover</c>,
    /// <c>Interrupted</c>, <c>None</c>). Permet à l'observabilité de ne jamais
    /// publier un score ancien comme décision courante (B-10 / D-03) : un report
    /// est un report, une absence n'est pas un zéro.
    /// </summary>
    public DecisionState DecisionStateThisTick { get; internal set; } = DecisionState.None;

    /// <summary>Tick de la dernière perception effective (épistémique, distinct du taux de succès).</summary>
    public ulong LastPerceptionTick { get; private set; }

    /// <summary>Nombre d'objets perçus au dernier tick de perception (0 = zéro <b>observé</b>).</summary>
    public int LastObservationCount { get; private set; }

    /// <summary>Scores d'utilité des candidats de la dernière décision.</summary>
    public IReadOnlyList<UtilityScore> LastDecisionScores { get; private set; } = [];

    /// <summary>Résultat de l'action atomique du tick courant (SYNE-040/041/042).</summary>
    public ActionResult? LastActionResult { get; private set; }

    /// <summary>Vrai si un tick a délibéré (fréquence configurable).</summary>
    internal bool DeliberatedThisTick { get; set; }

    /// <summary>Vrai si un tick a interrompu l'action en cours (besoin critique).</summary>
    internal bool InterruptedThisTick { get; set; }

    /// <summary>
    /// Vrai pendant le tick où l'entité exécute <see cref="DesireKind.Defend"/>
    /// (D7) : le dégât d'une attaque subie ce tick est réduit de moitié. Réinitialisé
    /// à chaque itération du pipeline (comme <c>DeliberatedThisTick</c>).
    /// </summary>
    public bool DefendingThisTick { get; internal set; }

    /// <summary>Vitesse d'apprentissage du taux de succès observé d'une action (EMA).</summary>
    private const double ActionSuccessLearningRate = 0.25;

    internal void RecordAction(Actions.ActionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        LastActionResult = result;

        // Le taux de succès d'une action décrit la <b>réussite observée</b> de
        // cette action (S-04 / D-07) : moyenne exponentielle des issues, et non
        // « présence récente d'une observation quelconque ». Un échec
        // (Blocked) fait baisser le taux de la seule action concernée.
        double current = _successRates.TryGetValue(result.Kind, out double rate) ? rate : 0.7;
        double observed = result.Outcome == Actions.ActionOutcome.Executed ? 1.0 : 0.0;
        _successRates[result.Kind] = Math.Clamp(
            current + ((observed - current) * ActionSuccessLearningRate),
            0.05,
            0.95);

        if (LastDecisionRecord is { } record)
        {
            LastDecisionRecord = record with
            {
                ResultOutcome = result.Outcome.ToString(),
                ResultReason = result.Reason,
            };
        }
    }

    /// <summary>Enregistre l'état des besoins à la délibération (D2 : base de comparaison de saillance).</summary>
    internal void RecordDeliberationState(ulong tick, IReadOnlyList<DesireKind> triggered)
    {
        LastDeliberationTick = tick;
        TriggeredAtLastDeliberation = triggered;
    }

    internal void RecordDecision(
        IReadOnlyList<UtilityScore> scores,
        UtilityScore chosen,
        bool deliberated,
        bool interrupted,
        ulong tick,
        ulong entityId,
        GoalTarget? target = null,
        IReadOnlyList<DecisionEvidence>? evidence = null,
        IReadOnlyList<DesireKind>? rejected = null)
    {
        ArgumentNullException.ThrowIfNull(scores);

        LastDecision = chosen;
        LastDecisionScores = scores;
        DecisionStateThisTick = interrupted
            ? DecisionState.Interrupted
            : deliberated ? DecisionState.New : DecisionState.Holdover;
        LastDecisionRecord = new DecisionRecord(
            tick,
            entityId,
            deliberated,
            interrupted,
            chosen.Kind,
            chosen.Utility,
            scores,
            DecisionStateThisTick,
            Missing: false,
            Target: target,
            Evidence: evidence,
            Rejected: rejected);
    }

    /// <summary>
    /// Enregistre explicitement une <b>absence</b> de décision au tick courant
    /// (B-10) : l'absence n'est ni un zéro d'utilité ni la décision du tick
    /// précédent reportée — elle est nommée.
    /// </summary>
    internal void RecordMissingDecision(ulong tick, ulong entityId)
    {
        DecisionStateThisTick = DecisionState.None;
        LastDecision = null;
        LastDecisionScores = [];
        LastDecisionRecord = new DecisionRecord(
            tick,
            entityId,
            Deliberated: false,
            Interrupted: false,
            Chosen: DesireKind.Idle,
            Utility: null,
            Scores: [],
            State: DecisionState.None,
            Missing: true);
    }

    /// <summary>
    /// Naissance par fusion consentie (SYNE-020) : l'entité née
    /// hérite des traits (via l'Entity), de la **mémoire intergénérationnelle**
    /// et des **croyances** des deux parents. Les besoins sont
    /// vierges. La diffusion de cet état dans la simulation (action de
    /// reproduction) est câblée au moteur d'actions (ph4).
    /// </summary>
    public static MindState Born(
        SimulationOptions options,
        MindState parentA,
        MindState parentB,
        ulong birthTick)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(parentA);
        ArgumentNullException.ThrowIfNull(parentB);

        Memory memory = Inheritance.InheritMemory(
            parentA.Memory.AllEntries.Concat(parentB.Memory.AllEntries),
            options.Agents.Memory,
            birthTick,
            options.Agents.Inheritance.SalienceThreshold);

        BeliefSet beliefs = Inheritance.InheritBeliefs(
            parentA.Beliefs.All.Concat(parentB.Beliefs.All),
            options.Agents.Beliefs,
            birthTick);

        return new MindState(options, memory, beliefs, new Relationships(options.Agents.Trust));
    }

    /// <summary>
    /// Probabilité de succès du désir : base de
    /// capacité 0.7, renforcée par la conscience de l'environnement (perception
    /// récente). La calibration précise arrive avec le moteur d'actions (ph4).
    /// </summary>
    public double SuccessRate(DesireKind kind) => _successRates.TryGetValue(kind, out double rate) ? rate : 0.7;

    /// <summary>
    /// Constat des perceptions du tick courant. <b>N'alimente plus les taux de
    /// succès</b> (S-04 / D-07 : « voir quelque chose » n'est pas « réussir une
    /// action » — le taux de succès d'une action se mesure sur ses issues,
    /// <see cref="RecordAction"/>) : ce constat horodate la fraîcheur épistémique
    /// de l'agent, exploitable par l'analyse causale.
    /// </summary>
    internal void AcknowledgePerceptions(int observationCount, ulong tick)
    {
        LastObservationCount = Math.Max(0, observationCount);
        LastPerceptionTick = tick;
    }

    /// <summary>Taux de succès par désir (persistance bit-à-bit).</summary>
    internal IReadOnlyDictionary<DesireKind, double> SuccessRatesSnapshot()
    {
        var copy = new Dictionary<DesireKind, double>(_successRates);
        foreach (DesireKind kind in Enum.GetValues<DesireKind>())
        {
            if (!copy.ContainsKey(kind))
            {
                copy[kind] = 0.7;
            }
        }

        return copy;
    }

    /// <summary>Restauration des taux de succès par désir (persistance bit-à-bit).</summary>
    internal void RestoreSuccessRates(IReadOnlyDictionary<DesireKind, double> rates)
    {
        ArgumentNullException.ThrowIfNull(rates);
        _successRates.Clear();
        foreach ((DesireKind kind, double rate) in rates)
        {
            _successRates[kind] = rate;
        }
    }

    /// <summary>
    /// Restaure l'état cognitif complet d'une entité (persistance bit-à-bit,
    /// besoins, mémoire (avec séquence), croyances, relations,
    /// communication non-éphémère, taux de succès, intention
    /// et facteurs de personnalité.
    /// </summary>
    internal void RestoreState(
        BodyNeeds needs,
        Memory memory,
        BeliefSet beliefs,
        Relationships trust,
        CommunicationState communication,
        IReadOnlyDictionary<DesireKind, double> successRates,
        AgentFactors? factors,
        Goal? intention,
        IReadOnlyDictionary<World.ResourceKind, double>? inventoryAmounts = null,
        IReadOnlyList<Commitment>? commitments = null,
        ulong lastDeliberationTick = 0,
        IReadOnlyList<DesireKind>? triggeredAtLastDeliberation = null,
        SpatialMemory? spatial = null)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(beliefs);
        ArgumentNullException.ThrowIfNull(trust);
        ArgumentNullException.ThrowIfNull(communication);
        ArgumentNullException.ThrowIfNull(successRates);

        Needs.RestoreState(
            needs.Hunger, needs.Thirst, needs.Fatigue, needs.Safety,
            needs.Social, needs.Curiosity, needs.Energy);
        Memory.RestoreState(memory.AllEntries, memory.NextSequence);
        Beliefs.RestoreState(beliefs.All);
        if (spatial is not null)
        {
            Spatial.RestoreState(spatial.Chunks);
        }

        Trust.RestoreState(trust.Snapshot());
        Communication.RestoreState(communication.OutgoingSnapshot, communication.RelayedIdsSnapshot);
        RestoreSuccessRates(successRates);
        Factors = factors;
        Intention = intention;
        if (inventoryAmounts is { } amounts && Inventory is { } inventory)
        {
            inventory.RestoreState(amounts);
        }

        if (commitments is { } restoredCommitments)
        {
            Commitments.Clear();
            Commitments.AddRange(restoredCommitments);
        }

        LastDeliberationTick = lastDeliberationTick;
        TriggeredAtLastDeliberation = triggeredAtLastDeliberation ?? [];
    }

    /// <summary>
    /// Restaure le holdover de délibération (décision du dernier tick délibéré).
    /// Un <c>null</c> en entrée efface la décision : laisser l'ancienne décision en
    /// place après restauration feraitChooser à l'esprit une intention absente du
    /// snapshot — divergence silencieuse avec l'état sauvegardé.
    /// </summary>
    internal void RestoreLastDecision(DesireKind? kind)
    {
        LastDecision = kind is { } resolved
            ? new UtilityScore(resolved, 0, 0, 0, 0, 0, 0, 0)
            : null;
        if (kind is null)
        {
            LastDecisionRecord = null;
            DecisionStateThisTick = DecisionState.None;
        }
    }

    internal void RestoreExchangeState(
        IReadOnlyList<ExchangeOffer>? offers,
        IReadOnlyList<ExchangeSettlement>? settlements,
        IReadOnlyList<ProcessedExchangeOffer>? processedOffers)
    {
        PendingExchangeOffers.Clear();
        PendingExchangeOffers.AddRange(offers ?? []);
        PendingExchangeSettlements.Clear();
        PendingExchangeSettlements.AddRange(settlements ?? []);
        ProcessedExchangeOffers.Clear();
        ProcessedExchangeOffers.AddRange(processedOffers ?? []);
    }

    /// <summary>
    /// Restauration de la <b>trace diagnostique complète</b> (D-18) : sans elle, la
    /// trajectoire restait exacte après reprise mais l'explication repartait d'un
    /// score nul et d'une cible absente.
    /// </summary>
    internal void RestoreDecisionRecord(DecisionRecord? record)
    {
        LastDecisionRecord = record;
        if (record is null)
        {
            LastDecision = null;
            LastDecisionScores = [];
            DecisionStateThisTick = DecisionState.None;
            return;
        }

        // Une absence restaurée reste une <b>absence</b> : aucun score d'utilité
        // n'est reconstitué pour elle (B-10), mais la trace est conservée telle
        // quelle pour que l'explication continue après reprise (D-18).
        LastDecision = record.Missing
            ? null
            : new UtilityScore(
                record.Chosen,
                0.0,
                0.0,
                0.0,
                0.0,
                0.0,
                0.0,
                record.Utility ?? 0.0);
        LastDecisionScores = record.Scores;
        DecisionStateThisTick = record.State;
    }
}

/// <summary>
/// Point de prospection atteint (REV-80) : le besoin, la position exacte où l'agent
/// s'est arrêté et le tick. C'est le fait « j'ai regardé là », pas une croyance.
/// </summary>
public readonly record struct SearchedPoint(DesireKind Kind, World.Position Position, ulong Tick);
