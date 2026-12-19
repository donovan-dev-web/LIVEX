// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : CognitionPipeline - partie Desires.

namespace Simulation.Core.Cognition;

using System.Globalization;
using Simulation.Core.Actions;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Perception;
using Simulation.Core.Performance;
using Simulation.Core.Population;
using Simulation.Core.Prng;
using Simulation.Core.Social;

public sealed partial class CognitionPipeline
{

    /// <summary>
    /// Objectif du tick : conserve l'intention courante (et donc sa
    /// <b>destination persistante</b>) tant que le type est identique et que la
    /// cible reste cru ; sinon l'objectif est ré-ancré sur la cible dérivée de la
    /// connaissance — ou sans cible si l'agent ne sait rien (B-01/B-02).
    /// </summary>
    private Goal? BuildGoal(
        DesireKind kind,
        MindState mind,
        CognitionKnowledge? knowledge,
        bool knowledgeFresh,
        ulong currentTick,
        World.Position self,
        ulong entityId)
    {
        // Agriculture (REV-97) : le but repasse par **la même évaluation** que sa
        // création. Sans cela, un but agricole survivait au tick où la graine
        // n'était plus portée : 2 153 décisions pour zéro action (mesuré). La
        // précondition tombée, l'intention tombe ; si elle revient, le désir
        // renaît à la délibération suivante — aucun état « déjà refusé ».
        if (kind == DesireKind.Cultivate && knowledgeFresh)
        {
            GoalTarget? farmGoal = AgriculturalDesires.Evaluate(mind, knowledge);
            bool canAct = AgriculturalDesires.CanAct(mind, knowledge);
            // REV-98 : lecture seule. Ce que la sonde dit décide de la suite ;
            // elle ne change aucune décision.
            AgriProbe.Emit(
                currentTick,
                entityId,
                knowledge?.Parcel is not null,
                knowledge?.SeedSource is not null,
                mind.CarriedCount(AgriculturalDesires.SeedItemKey) > 0,
                farmGoal is null || !canAct
                    ? "abandon"
                    : string.Equals(farmGoal.Value.TargetType, "seed", StringComparison.Ordinal)
                        ? "graine"
                        : "parcelle");
            return farmGoal is { } farm && canAct
                ? new Goal(kind, currentTick, farm)
                : null;
        }
        // Holdover sans connaissance rafraîchie : l'intention est conservée
        // <b>telle quelle</b>, cible comprise — on ne « perd » pas une destination
        // simplement parce qu'on n'a pas relu le monde ce tick.
        if (!knowledgeFresh && mind.Intention is { } held && held.Kind == kind)
        {
            if (kind == DesireKind.Cultivate &&
                mind.CarriedCount(AgriculturalDesires.SeedItemKey) > 0 &&
                !AgriculturalDesires.CarriesTool(mind))
            {
                return null;
            }

            return held;
        }

        GoalTarget? target = ResolveTarget(kind, mind, knowledge, self, entityId, currentTick);

        if (mind.Intention is { } current && current.Kind == kind)
        {
            if (current.Target is { } kept && target is { } derived &&
                string.Equals(kept.Label, derived.Label, StringComparison.Ordinal))
            {
                return current;
            }

            if (current.Target is null && target is null)
            {
                return current;
            }
        }

        return new Goal(kind, currentTick, target);
    }


    /// <summary>Cible concrète d'une action, dérivée de la connaissance active.</summary>
    private GoalTarget? ResolveTarget(
        DesireKind kind,
        MindState mind,
        CognitionKnowledge? knowledge,
        World.Position self,
        ulong entityId,
        ulong currentTick) =>
        kind switch
        {
            DesireKind.Flee => knowledge?.FleeDestination(self, _options.Agents.Perception.Radius * 0.5, _world.Size),
            // Production (SYNE-223) : la cible est un OBJET (identifiant de
            // contenu), pas un lieu ; elle vient du désir, pas de la perception.
            DesireKind.Produce when !string.IsNullOrWhiteSpace(mind.ProductionGoal) =>
                ProductionDesires.Target(mind.ProductionGoal!, self),
            // Agriculture (REV-101) : la cible passe par **l'évaluation du désir**,
            // pas par la seule connaissance. `TargetFor` rendait la parcelle sans
            // regarder si l'agent porte une graine : la décision gagnait, la
            // commande ne partait pas (mesuré : 10 697 décisions, 0 `Cultiver`).
            DesireKind.Cultivate => AgriculturalDesires.Evaluate(mind, knowledge),
            // Recherche motivée (REV-78) : aucune source connue, mais le besoin est
            // déclenché — l'agent choisit un point de prospection. Le point est une
            // destination comme une autre pour l'exécution (`Aller`), mais sa
            // confiance épistémique reste neutre : la formule ne le fait pas passer
            // pour une source.
            DesireKind.SeekFood or DesireKind.SeekWater when knowledge?.TargetFor(kind) is null =>
                SearchDestination(kind, mind, self, entityId, currentTick),
            _ => knowledge?.TargetFor(kind),
        };

    /// <summary>
    /// REV-131 : connaissance d'atteignabilité (cases entières, en blocs). Sans
    /// connaissance fournie, toute case est réputée joignable : comportement inchangé.
    /// </summary>
    private bool CanReach(World.Position self, World.Position cell) =>
        Reachability is null ||
        Reachability.CanReach(
            (int)Math.Floor(self.X),
            (int)Math.Floor(self.Y),
            (int)Math.Floor(cell.X),
            (int)Math.Floor(cell.Y));

    /// <summary>
    /// Destination d'une <b>recherche</b> (REV-78) : un point à un pas de 8 blocs de
    /// perception, dans une direction déterministe tirée de (identité, tick, besoin).
    /// Aucun tirage du PRNG, aucun biais de comportement : la direction change à
    /// chaque point atteint, pas à chaque tick. Tant que le point est devant, il est
    /// conservé — c'est la même loi qu'une destination persistante (B-01/B-02) ;
    /// arrivé, l'agent en choisit un autre. La recherche s'arrête d'elle-même dès
    /// qu'une source est crue : `ResolveTarget` rend alors la source, et l'abandon
    /// explicite (`AbandonSearch`) la libère quand le monde refuse la destination.
    /// </summary>
    private GoalTarget? SearchDestination(
        DesireKind kind,
        MindState mind,
        World.Position self,
        ulong entityId,
        ulong currentTick)
    {
        if (mind.Intention is { } held &&
            held.Kind == kind &&
            held.Target is { } arrived &&
            string.Equals(arrived.TargetType, "point", StringComparison.Ordinal) &&
            self.DistanceTo(arrived.Position) <= _options.Resources.InteractionRadius)
        {
            // Le point est **atteint** (REV-80) : c'est un fait, pas une croyance. Il entre
            // dans la liste des points balayés pour que la recherche suivante ne
            // repasse pas au même endroit — une mare qu'on n'a pas encore vue n'est
            // jamais crue connue.
            mind.RecordSearchedPoint(
                kind,
                arrived.Position,
                currentTick,
                _options.Resources.InteractionRadius);
        }

        if (mind.Intention is { } pursued &&
            pursued.Kind == kind &&
            pursued.Target is { } previous &&
            string.Equals(previous.TargetType, "point", StringComparison.Ordinal) &&
            self.DistanceTo(previous.Position) > _options.Resources.InteractionRadius)
        {
            return previous;
        }

        // Région crue qui contient de l'eau (REV-79) : le masque de tags des résumés de
        // région est une information **reçue** (perception), pas une supposition. Quand
        // le pack publie le bit du tag buvable et qu'un chunk cru le porte, la recherche
        // d'eau vise ce chunk au lieu de tirer une direction : elle va là où elle croit
        // qu'il y a de l'eau. Aucune constante : la région est un souvenir.
        if (kind == DesireKind.SeekWater &&
            TryKnownWaterRegion(mind, self, entityId, currentTick) is { } region)
        {
            return region;
        }

        // Portée d'un pas de recherche : le rayon dans lequel l'hôte cherche une
        // source autour de l'indice (`AcquisitionHintRadius`, 8 blocs). Un pas plus
        // long demandait un A* que le budget de nœuds refuse sur un relief accidenté
        // (mesuré REV-78 : 113 `path_budget_exceeded`), donc la recherche ne bougeait
        // pas. Ce n'est pas un réglage de comportement : c'est la distance à laquelle
        // l'agent peut *voir le résultat* de son pas.
        const double SearchReach = 8.0;
        double reach = SearchReach;


        ulong hash = entityId;
        hash ^= currentTick * SplitMix64.Gamma;
        hash ^= (ulong)kind * 0xBF58476D1CE4E5B9UL;
        hash = SplitMix64.Avalanche(hash);

        double angle = ((hash % 10000) / 10000.0) * 2.0 * Math.PI;
        var destination = World.Position.Clamp(
            new World.Position(
                self.X + (Math.Cos(angle) * reach),
                self.Y + (Math.Sin(angle) * reach)),
            _world.Size);

        // REV-131 : le pas de recherche vise une case atteignable. Si la direction
        // tirée par le hash tombe hors de la composante de marche de l'agent, les
        // sept directions suivantes (pas de 45°) sont essayées dans l'ordre ; aucune
        // n'est joignable : pas de point, la recherche ne propose rien.
        if (!CanReach(self, destination))
        {
            bool reachable = false;
            for (int turn = 1; turn < 8 && !reachable; turn++)
            {
                double turned = angle + (turn * (Math.PI / 4.0));
                var candidate = World.Position.Clamp(
                    new World.Position(
                        self.X + (Math.Cos(turned) * reach),
                        self.Y + (Math.Sin(turned) * reach)),
                    _world.Size);
                if (CanReach(self, candidate))
                {
                    destination = candidate;
                    reachable = true;
                }
            }

            if (!reachable)
            {
                return null;
            }
        }

        return new GoalTarget(
            "point",
            hash,
            string.Concat("search-", kind),
            destination,
            currentTick,
            1.0);
    }

    /// <summary>
    /// Chunk cru qui porte le tag buvable (REV-79) : le plus proche de l'agent, à
    /// confiance égale le plus sûr puis l'ordre canonique des coordonnées. Le chunk où
    /// l'agent se tient déjà est écarté — il y est, il n'y voit pas d'eau, y retourner
    /// ne l'apprendrait rien. Rend <see langword="null"/> quand le pack ne publie pas
    /// le bit (recherche aveugle) ou qu'aucun chunk cru ne le porte.
    /// </summary>
    private GoalTarget? TryKnownWaterRegion(
        MindState mind,
        World.Position self,
        ulong entityId,
        ulong currentTick)
    {
        SpatialMemorySettings spatial = _options.Agents.Beliefs.SpatialMemory;
        uint tagMask = spatial.WaterTagMask;
        int regionSize = spatial.RegionSizeCells;
        if (tagMask == 0 || regionSize <= 0)
        {
            return null;
        }

        // Balayage d'une région crue (REV-80) : le masque dit « de l'eau par ici »,
        // il ne dit pas où. Une mare du pack est un disque de rayon 2 (5 × 5 blocs) ;
        // la parcourir demande des points espacés d'une demi-région — quatre points
        // aux quarts et trois quarts de la région, donc à 8 blocs au plus d'un bord.
        // Depuis l'un d'eux, une mare de la région est à moins de 16 blocs : la
        // perception de contact la voit. Le pas suit la taille d'une mare, pas celle
        // du chunk.
        double quarter = regionSize * 0.25;
        double tolerance = regionSize * 0.25;
        GoalTarget? nearest = null;
        double nearestDistance = double.MaxValue;
        int nearestChunkX = 0;
        int nearestChunkY = 0;
        int nearestQuarter = 0;
        double nearestConfidence = 0.0;
        foreach (SpatialChunkMemory chunk in mind.Spatial.Chunks)
        {
            if ((chunk.TagMask & tagMask) == 0)
            {
                continue;
            }

            for (int index = 0; index < 4; index++)
            {
                var point = new World.Position(
                    chunk.ChunkX * regionSize + quarter + (index % 2 == 1 ? regionSize * 0.5 : 0.0),
                    chunk.ChunkY * regionSize + quarter + (index >= 2 ? regionSize * 0.5 : 0.0));
                if (mind.HasSearchedNear(DesireKind.SeekWater, point, tolerance))
                {
                    continue;
                }

                // REV-131 : un point de balayage hors de la composante de marche de
                // l'agent n'est pas un lieu à visiter.
                if (!CanReach(self, point))
                {
                    continue;
                }

                double distance = self.DistanceTo(point);
                if (distance <= _options.Resources.InteractionRadius)
                {
                    // Déjà sur place : ce point est balayé sans déplacement.
                    mind.RecordSearchedPoint(
                        DesireKind.SeekWater,
                        point,
                        currentTick,
                        _options.Resources.InteractionRadius);
                    continue;
                }

                // Ordre total : distance, puis coordonnées du chunk, puis quart. Deux
                // exécutions balaient donc les mêmes points dans le même ordre.
                bool better = nearest is null ||
                              distance < nearestDistance ||
                              (distance == nearestDistance && chunk.ChunkX < nearestChunkX) ||
                              (distance == nearestDistance && chunk.ChunkX == nearestChunkX &&
                               chunk.ChunkY < nearestChunkY) ||
                              (distance == nearestDistance && chunk.ChunkX == nearestChunkX &&
                               chunk.ChunkY == nearestChunkY && index < nearestQuarter);
                if (!better)
                {
                    continue;
                }

                nearest = new GoalTarget(
                    "point",
                    SplitMix64.Avalanche(
                        ((ulong)(uint)chunk.ChunkX << 32) | (uint)chunk.ChunkY),
                    string.Concat("search-", DesireKind.SeekWater),
                    World.Position.Clamp(point, _world.Size),
                    currentTick,
                    chunk.Confidence);
                nearestDistance = distance;
                nearestChunkX = chunk.ChunkX;
                nearestChunkY = chunk.ChunkY;
                nearestQuarter = index;
                nearestConfidence = chunk.Confidence;
            }
        }

        _ = nearestConfidence;
        return nearest;
    }

    /// <summary>
    /// Loi de connaissance (REV-114) : <b>un refus nommé retire la croyance
    /// d'atteignabilité de cette cible</b>, quel que soit le motif. Ce n'est pas une
    /// règle de conduite : l'expérience corrige la croyance, et rien d'autre. Elle
    /// vaut pour toute cible — eau, nourriture, bloc, poste de travail.
    /// </summary>
    public bool RetireRefusedTarget(ulong entityId, string reason, ulong tick)
    {
        if (!_minds.TryGetValue(entityId, out MindState? mind) ||
            mind.Intention is not { } intention)
        {
            return false;
        }

        bool retired = false;
        if (intention.Target is { } target && !string.IsNullOrWhiteSpace(target.Label))
        {
            // Loi de datation (REV-115) : le refus contredit le souvenir à partir de
            // ce tick ; la mémoire ne peut plus rétablir cette cible.
            mind.Refute(target.Label, tick);
            retired = DiscardNodeBelief(entityId, target.Label);
        }

        // L'intention est libérée : l'agent ne s'entête pas sur une cible que le
        // monde vient de lui refuser. La délibération suivante choisit ailleurs.
        mind.Intention = null;
        _ = reason;
        return retired;
    }

    /// <summary>
    /// Abandon d'une recherche (REV-78) : le monde a refusé la destination
    /// (`path_not_found`). L'intention est libérée, la délibération suivante choisit
    /// un autre point — une recherche qui ne peut pas aboutir ne s'entête pas.
    /// </summary>
    public bool AbandonSearch(ulong entityId, string reason)
    {
        if (!_minds.TryGetValue(entityId, out MindState? mind) ||
            mind.Intention is not { } intention ||
            intention.Target is not { } target ||
            !string.Equals(target.TargetType, "point", StringComparison.Ordinal))
        {
            return false;
        }

        mind.Intention = null;
        _ = reason;
        return true;
    }

    /// <summary>
    /// Faits justificatifs d'un choix : provenance, sujet, confiance et âge de la
    /// croyance qui porte la cible (ou mention explicite d'une cible <b>mémorée</b>
    /// faute de croyance vive). C'est ce qui permet de remonter la décision jusqu'à
    /// ses entrées (D-06).
    /// </summary>
    internal static IReadOnlyList<DecisionEvidence> EvidenceFor(MindState mind, GoalTarget? target)
    {
        if (target is not { } aimed)
        {
            return [];
        }

        string subject = aimed.TargetType == "node" ? $"node-{aimed.Label}" : aimed.Label;
        var evidence = new List<DecisionEvidence>();
        foreach (Belief belief in mind.Beliefs.AllInPlace)
        {
            if (!string.Equals(belief.Fact.Subject, subject, StringComparison.Ordinal))
            {
                continue;
            }

            evidence.Add(new DecisionEvidence(
                belief.Source,
                $"{belief.Fact.Subject}.{belief.Fact.Predicate}",
                belief.Confidence,
                belief.UpdatedTick));
        }

        if (evidence.Count == 0)
        {
            evidence.Add(new DecisionEvidence("memory", subject, aimed.Confidence, aimed.ObservedTick));
        }

        return evidence;
    }


    /// <summary>
    /// Score de saillance (D2) : généralisation O(k) des conditions d'interruption
    /// — lit les deltas déjà produits par les étapes 1-3 sans recalculer la boucle
    /// cognitive. Une condition d'interruption remplie déclenche la reconsidération
    /// indépendamment du seuil (RETOURNER SEUIL_MAX, invalidation incluse).
    /// </summary>
    private double ComputeSalience(MindState mind, ActionSettings actions)
    {
        double score = 0.0;
        IReadOnlyList<DesireKind> triggered = TriggeredNeeds(mind, _options.Agents.Needs);
        foreach (DesireKind kind in triggered)
        {
            if (!mind.TriggeredAtLastDeliberation.Contains(kind))
            {
                score += actions.Salience.NeedThresholdWeight;
            }
        }

        // Condition d'interruption remplie (critique) : reconsidération forcée.
        if (mind.Needs.IsCriticalFor(actions.Interruption))
        {
            return double.MaxValue;
        }

        return score;
    }


    private IReadOnlyList<DesireKind> TriggeredNeeds(MindState mind, NeedsSettings needs)
    {
        var triggered = new List<DesireKind>();
        foreach (DesireKind kind in Enum.GetValues<DesireKind>())
        {
            if (kind is DesireKind.Idle or DesireKind.Take or DesireKind.Give or DesireKind.Trade
                or DesireKind.Attack or DesireKind.Defend)
            {
                continue;
            }

            if (mind.Needs.IsTriggered(kind, needs))
            {
                triggered.Add(kind);
            }
        }

        return triggered;
    }


    /// <summary>Fréquence de délibération configurable (décalée par entité pour lisser la charge).</summary>
    private bool ShouldDeliberate(Entity entity, ulong currentTick) =>
        (currentTick + entity.Id.Value) % (ulong)_options.Agents.Actions.Deliberation.IntervalTicks == 0;


    /// <summary>
    /// Objectifs encore actifs : besoin encore déclenché ou objectif récemment
    /// défini (poursuite), <b>et cible encore crue</b>. Une cible dont la croyance a
    /// expiré n'est plus un objectif : il est abandonné et la délibération ré-ancre
    /// l'agent (B-01 : « abandon / révision » d'une cible devenue invalide). Les
    /// actions terminales Eat/Drink ne persistent pas et exigent la source à portée.
    /// </summary>
    private IReadOnlyList<Goal> ActiveGoals(MindState mind, Entity self, ulong currentTick, CognitionKnowledge? knowledge)
    {
        if (mind.Intention is not { } intention)
        {
            return [];
        }

        // Objectif <b>accompli</b> (B-01/B-02) : une poursuite dont la cible connue
        // est atteinte cesse d'être un objectif — sans quoi elle serait rejouée à
        // chaque délibération (le déplacement vers un point qu'on occupe), et
        // l'hystérésis anti-oscillation comparerait l'action terminale au
        // <i>même</i> objectif sous sa forme « poursuite » (à utilité égale, la
        // poursuite l'emportait : l'agent campait sur la source sans jamais
        // consommer). La satisfaction d'arrivée est appliquée par l'exécuteur ; la
        // délibération suivante repart de la connaissance et choisit l'action
        // terminale (Eat/Drink) ou un nouvel objectif.
        if (IsPursuit(intention.Kind) && TargetReached(self, mind))
        {
            return [];
        }

        // Désir instrumental (SYNE-222) : il n'existe que par la section active —
        // une intention SecureFood n'est donc pas poursuivie si
        // `agents.desires.instrumental.enabled` est faux (aucune règle de
        // satisfaction applicable).
        if (intention.Kind == DesireKind.SecureFood && _instrumental is null)
        {
            return [];
        }

        if (intention.Kind == DesireKind.Cultivate &&
            !AgriculturalDesires.CanAct(mind, knowledge))
        {
            return [];
        }

        bool stillNeeded = intention.Kind == DesireKind.SecureFood
            ? _instrumental is { } instrumental && !InstrumentalDesires.IsSecure(mind, instrumental)
            : mind.Needs.IsTriggered(intention.Kind, _options.Agents.Needs);
        bool recent = intention.Age(currentTick) < 100;

        // Viabilité (SYNE-222) : manger/boire est possible à portée d'un gisement
        // <b>ou</b> à même le stock porté — sinon une réserve constituée ne
        // servirait à rien.
        bool viable = intention.Kind switch
        {
            DesireKind.Eat => knowledge is { } knownFood
                ? knownFood.AtFoodSource || CanConsumeFromStock(mind, DesireKind.Eat)
                : _catalog.IsViable(DesireKind.Eat, _stocks) || CanConsumeFromStock(mind, DesireKind.Eat),
            DesireKind.Drink => knowledge is { } knownWater
                ? knownWater.AtWaterSource || CanConsumeFromStock(mind, DesireKind.Drink)
                : _catalog.IsViable(DesireKind.Drink, _stocks) || CanConsumeFromStock(mind, DesireKind.Drink),
            _ => true,
        };
        // Une poursuite de besoin sans cible n'est pas poursuivable (REV-77) : elle
        // ne peut produire aucun déplacement, et sa forte utilité l'emporterait sur
        // toute exploration. Le cas mesuré : `SeekFood` gardé comme objectif actif
        // après la disparition du gisement, faim à 100, agent immobile pendant
        // 1 360 ticks. L'exploration sans cible reste valide : c'est la prospection.
        // Une destination de recherche est un point choisi par l'agent : elle ne
        // dépend d'aucune croyance à vérifier (REV-78).
        bool targetKnown = intention.Target is { } aimed
            ? string.Equals(aimed.TargetType, "point", StringComparison.Ordinal) ||
              knowledge is null ||
              TargetStillKnown(aimed, knowledge.Value)
            : intention.Kind is not (DesireKind.SeekFood or DesireKind.SeekWater or DesireKind.SecureFood);

        return (stillNeeded || (recent && !IsTerminal(intention.Kind))) && viable && targetKnown ? [intention] : [];
    }


    /// <summary>
    /// La cible connue de l'intention est-elle <b>atteinte</b> ? C'est la condition
    /// d'accomplissement d'une poursuite : le but cesse alors d'être poursuivi,
    /// l'action terminale peut être choisie. Un <b>gisement</b> est atteint au
    /// contact (case à Chebyshev ≤ 1, la règle du monde — REV-91) ; tout autre
    /// point l'est à portée d'interaction.
    /// </summary>
    private bool TargetReached(Entity self, MindState mind) =>
        mind.Intention is { Target: { } target } &&
        (string.Equals(target.TargetType, "node", StringComparison.Ordinal)
            ? KnowledgeBuilder.IsAtContact(self.Position, target.Position)
            : self.Position.DistanceTo(target.Position) <= _options.Resources.InteractionRadius);


    /// <summary>
    /// La réserve <b>portée</b> couvre-t-elle la consommation d'une action qui exige
    /// une ressource (Eat/Drink) ? C'est ce qui rend un stock utilisable hors de la
    /// présence d'un gisement (sécurité alimentaire, SYNE-222). Faux sans inventaire
    /// — la trajectoire de référence ne passe jamais par ici.
    /// </summary>
    private bool CanConsumeFromStock(MindState mind, DesireKind kind)
    {
        if (mind.Inventory is not { } inventory)
        {
            return false;
        }

        ActionDefinition definition = _catalog[kind];
        return definition.RequiresReserve is { } reserve
            && inventory.Amount(reserve) >= definition.ReserveConsumption;
    }


    /// <summary>Une poursuite (déplacement vers une cible connue) s'oppose aux actions terminales, qui ne persistent pas.</summary>
    private static bool IsPursuit(DesireKind kind) => Planner.IsPursuit(kind);


    /// <summary>La cible crue de l'intention est-elle encore présente dans la connaissance active ?</summary>
    private static bool TargetStillKnown(GoalTarget target, CognitionKnowledge knowledge) =>
        string.Equals(knowledge.FoodSource?.Label, target.Label, StringComparison.Ordinal) ||
        string.Equals(knowledge.WaterSource?.Label, target.Label, StringComparison.Ordinal) ||
        string.Equals(knowledge.Landmark?.Label, target.Label, StringComparison.Ordinal) ||
        string.Equals(knowledge.Peer?.Label, target.Label, StringComparison.Ordinal);


    private static bool IsTerminal(DesireKind kind) => kind is DesireKind.Eat or DesireKind.Drink;


    /// <summary>
    /// Repli d'une action terminale poursuivie (holdover) : la source n'est plus à
    /// portée → poursuite ciblée si l'agent connaît un gisement, prospection sinon.
    /// </summary>
    private DesireKind HoldoverFallback(DesireKind kind, CognitionKnowledge? knowledge)
    {
        if (knowledge is { } known)
        {
            if (kind == DesireKind.Eat && !known.AtFoodSource)
            {
                return known.KnowsFood ? DesireKind.SeekFood : DesireKind.Explore;
            }

            if (kind == DesireKind.Drink && !known.AtWaterSource)
            {
                return known.KnowsWater ? DesireKind.SeekWater : DesireKind.Explore;
            }

            if (kind == DesireKind.SecureFood)
            {
                return known.KnowsFood ? DesireKind.SecureFood : DesireKind.Explore;
            }

            return kind;
        }


        if (kind == DesireKind.Eat && !_catalog.IsViable(DesireKind.Eat, _stocks))
        {
            return DesireKind.SeekFood;
        }

        if (kind == DesireKind.Drink && !_catalog.IsViable(DesireKind.Drink, _stocks))
        {
            return DesireKind.SeekWater;
        }

        return kind;
    }

    /// <summary>
    /// Évalue toutes les actions candidates et sélectionne (SYNE-030/031/033) :
    /// utilité maximale ; à conflit (candidats à moins de <c>conflictTieMargin</c>
    /// du maximum), résolution probabiliste force × confiance ;
    /// puis hystérésis anti-oscillation (<c>actionSwitchMargin</c>).
    /// Chaque candidat reçoit la confiance épistémique de sa cible
    /// (<see cref="CognitionKnowledge.EpistemicFor"/>) : deux agents à état
    /// physiologique identique mais à connaissances différentes évaluent donc
    /// différemment — c'est la porte du gate de la Phase 2.
    /// </summary>
    private (IReadOnlyList<UtilityScore> Scores, UtilityScore Best) Deliberate(
        MindState mind,
        IReadOnlyList<Goal> candidates,
        ulong currentTick,
        ulong entityId,
        Simulation.Core.World.Position self,
        CognitionKnowledge? knowledge,
        DesireKind? currentIntention,
        IReadOnlyDictionary<DesireKind, double>? benefitOverrides = null)
    {
        AgentFactors factors;
        if (mind.Factors is { } resolved)
        {
            factors = resolved;
        }
        else
        {
            factors = new AgentFactors(TraitSet.NeutralAll);
        }

        ActionSettings actions = _options.Agents.Actions;
        double? Epistemic(DesireKind kind) => knowledge?.EpistemicFor(kind);

        // Bénéfices portés par l'appelant (désirs instrumentaux, SYNE-222) : le
        // manque de réserve n'est pas un besoin physiologique, donc il ne peut pas
        // sortir de `BenefitOf` — il est fourni ici, sans changer la formule.
        double? Override(DesireKind kind) =>
            benefitOverrides is { } map && map.TryGetValue(kind, out double value) ? value : null;

        // REV-106 : la loi de faisabilité, en une entrée uniforme. Le délai vient
        // du trajet vers le lieu du paiement plus la durée de réalisation déclarée
        // par le contenu. Pour un bénéfice différé (délai déclaré > 0), l'horizon
        // est la limite létale réelle (énergie) : faim et soif à 100 ne tuent pas
        // et restent récupérables, et leur plafond de 142 ticks ne peut jamais
        // couvrir une culture de 450 ticks. Un bénéfice immédiat garde l'horizon
        // des besoins courants. Aucun nom de désir dans la règle.
        Feasibility Verdict(Goal goal)
        {
            double declared = actions.BenefitDelayTicks.TryGetValue(goal.Kind.ToString(), out double ticks)
                ? ticks
                : 0.0;
            double horizon = declared > 0.0
                ? FeasibilityLaw.SurvivalHorizonTicks(mind.Needs, actions, _options.Agents.Life)
                : FeasibilityLaw.HorizonTicks(mind.Needs, _options.Agents.Needs);
            double travel = goal.Target is { } target
                ? Math.Max(
                    Math.Abs(target.Position.X - self.X),
                    Math.Abs(target.Position.Y - self.Y))
                : 0.0;
            return new Feasibility(FeasibilityLaw.DelayTicks(travel, declared), horizon);
        }

        var scores = new List<UtilityScore>(candidates.Count + 1)
        {
            UtilityEvaluator.Evaluate(
                DesireKind.Idle,
                mind.Needs,
                factors,
                mind.SuccessRate(DesireKind.Idle),
                goalAge: 0,
                actions),
        };

        foreach (Goal goal in candidates)
        {
            if (goal.Kind == DesireKind.Idle)
            {
                continue;
            }

            Feasibility verdict = Verdict(goal);
            AgriProbe.EmitFeasibility(currentTick, entityId, goal.Kind, verdict.DelayTicks, verdict.HorizonTicks);
            UtilityScore score = UtilityEvaluator.Evaluate(
                goal.Kind,
                mind.Needs,
                factors,
                mind.SuccessRate(goal.Kind),
                goal.Age(currentTick),
                actions,
                currentIntention,
                benefitOverride: Override(goal.Kind),
                knowledgeConfidence: Epistemic(goal.Kind),
                feasibility: verdict);
            scores.Add(score);
            ScoreProbe.Emit(
                currentTick, entityId, goal, verdict, score, currentIntention, currentIntention,
                Override(goal.Kind) ?? UtilityEvaluator.BenefitOf(goal.Kind, mind.Needs, actions),
                Epistemic(goal.Kind), mind.Needs, actions, self);
        }

        // Engagements (D5) : chaque engagement actif ajoute un candidat d'aide
        // (Socialize) dont le bénéfice dérive de la confiance envers le demandeur
        // (40 × confiance — jusqu'à 40, comparable à Socialize saturé) au lieu d'un
        // besoin physiologique. La formule d'utilité est inchangée (benefitOverride).
        if (_options.Agents.Actions.Commitments.Enabled)
        {
            foreach (Commitment commitment in mind.Commitments)
            {
                if (!commitment.IsActive(currentTick))
                {
                    continue;
                }

                double trust = mind.Trust.TrustWith(commitment.ToEntityId);
                scores.Add(UtilityEvaluator.Evaluate(
                    DesireKind.Socialize,
                    mind.Needs,
                    factors,
                    mind.SuccessRate(DesireKind.Socialize),
                    goalAge: 0,
                    actions,
                    mind.Intention?.Kind,
                    benefitOverride: 40.0 * trust));
            }
        }

        double maximum = scores.Max(score => score.Utility);
        var contested = scores.Where(score => maximum - score.Utility <= actions.Deliberation.ConflictTieMargin).ToList();
        UtilityScore selected = contested.Count > 1
            ? PriorityConflictResolver.Resolve(contested, mind.Needs, entityId, currentTick)
            : contested[0];

        if (currentIntention is { } current)
        {
            UtilityScore adjusted = UtilityEvaluator.ApplyActionSwitchMargin(
                selected,
                current,
                mind.Needs,
                factors,
                mind.SuccessRate(current),
                mind.Intention?.Age(currentTick) ?? 0UL,
                actions,
                Epistemic(current),
                currentBenefitOverride: Override(current));

            if (adjusted.Kind != selected.Kind)
            {
                scores.Add(adjusted);
                selected = adjusted;
            }
        }

        return (scores, selected);
    }

}
