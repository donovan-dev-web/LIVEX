// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : CognitionPipeline - partie Observation.

namespace Simulation.Core.Cognition;

using System.Globalization;
using Simulation.Core.Actions;
using Simulation.Core.Communication;
using Simulation.Core.Configuration;
using Simulation.Core.Entities;
using Simulation.Core.Perception;
using Simulation.Core.Performance;
using Simulation.Core.Population;
using Simulation.Core.Social;

public sealed partial class CognitionPipeline
{
    /// <summary>
    /// Applique des observations externes (par exemple perçues par PRISM) aux
    /// croyances et à la mémoire d'une entité, sans passer par la perception
    /// locale de SYNE. Utilisé par la boucle couplée SYNE ↔ PRISM (R2).
    /// </summary>
    public void ApplyExternalObservations(
        Entity self,
        IReadOnlyList<Observation> observations,
        ulong currentTick,
        string source = "prism")
    {
        ArgumentNullException.ThrowIfNull(self);
        ArgumentNullException.ThrowIfNull(observations);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        MindState mind = GetOrCreate(self.Id.Value, self);
        mind.Factors ??= new AgentFactors(self.Traits);
        AgentFactors shareFactors = mind.Factors ?? new AgentFactors(self.Traits);
        bool shared = false;

        foreach (Observation observation in observations)
        {
            // REV-145 (décision de Donovan du 18 décembre 2026) : le rayon de perception
            // de PRISM (16 blocs) est un disque 2D qui ignore la composante de marche. En
            // couplé, `PrismWalkableMap` (déjà construit dans Program.cs, exposé par
            // `Reachability`) dit si la case observée est dans la composante de l'agent :
            // une observation de gisement hors composante ne crée pas de croyance, car
            // `Reachable` l'écarterait de toute façon comme cible. Sans carte
            // d'atteignabilité (run local), rien n'est écarté.
            bool outOfComponent = IsNodeOutOfComponent(self, observation);

            // Partage d'une perception (REV-02, décisions P1 et P3) : seule une
            // information que l'agent ne détient pas encore a une valeur pour son
            // pair — partager ce qu'il croit déjà n'apprend rien et sature le canal.
            // Le test d'originalité est fait <b>avant</b> l'écriture de la croyance
            // par cette observation, sinon tout fait paraîtrait déjà cru. Une
            // pulsation par agent et par tick au plus, dans l'ordre canonique, avec
            // le budget d'envoi commun (aucun second budget).
            bool shareIt = !shared
                && _options.Communication.ShareObservedFacts
                && !outOfComponent
                && WantsToShare(shareFactors, observation)
                && !BelievesFact(mind, observation, currentTick);

            StoreObservation(mind, self, observation, currentTick, source);

            if (shareIt)
            {
                EnqueueSharePulse(self, observation, mind, currentTick);
                shared = true;
            }
        }
    }

    /// <summary>
    /// Un gisement observé hors de la composante de marche de l'agent : même
    /// prédicat que `Reachable` dans `KnowledgeBuilder.Build`, appliqué ici à
    /// l'écriture pour ne pas stocker une croyance inutilisable (REV-145).
    /// </summary>
    private bool IsNodeOutOfComponent(Entity self, Observation observation) =>
        observation.EntityType == "node" &&
        Reachability is not null &&
        !CanReach(self.Position, observation.Position);

    /// <summary>
    /// L'agent croit-il déjà le fait porté par cette observation ? Même prédicat que
    /// la déduplication de <see cref="StoreObservation"/> : une croyance absente ou
    /// expirée ne compte pas. Un type d'observation sans croyance associée (chantier,
    /// structure, obstacle) est réputé connu : il n'entre pas dans le partage.
    /// </summary>
    private bool BelievesFact(MindState mind, Observation observation, ulong currentTick) =>
        observation.EntityType switch
        {
            "entity" => Believes(
                mind,
                new Fact(
                    EntitySubject(observation.EntityId),
                    KnowledgeBuilder.EntityPositionPredicate,
                    CachedPosition(observation)),
                currentTick),
            "node" => Believes(mind, NodeStateFact(observation), currentTick),
            _ => true,
        };

    /// <summary>Croyance courante et non expirée sur ce fait — même seuil que la déduplication mémoire.</summary>
    private static bool Believes(MindState mind, Fact fact, ulong currentTick) =>
        mind.Beliefs.TryGet(fact, out Belief? known)
        && known is { } found
        && !found.IsExpired(currentTick);

    /// <summary>
    /// Activité canonique d'une entité perçue (REV-60) : <c>action|x,y,z|agentVisé</c>, la case
    /// cible remplacée par <c>-</c> quand l'action n'en nomme pas, et <c>0</c> quand elle ne vise
    /// aucun agent. Deux observations identiques se confirment donc sans pénalité de conflit.
    /// </summary>
    private static string CanonicalActivity(Observation observation, string action)
    {
        string target = observation.Attributes.TryGetValue("targetX", out string? x) &&
                        observation.Attributes.TryGetValue("targetY", out string? y) &&
                        observation.Attributes.TryGetValue("targetZ", out string? z)
            ? string.Concat(x, ",", y, ",", z)
            : "-";
        string targetAgent = observation.Attributes.TryGetValue("targetAgentId", out string? agent) &&
                             agent.Length > 0
            ? agent
            : "0";
        return string.Concat(action, "|", target, "|", targetAgent);
    }

    /// <summary>
    /// Fait de gisement canonique d'une observation : l'écriture de croyance et le
    /// test d'originalité lisent ainsi <b>exactement</b> le même sujet et la même valeur.
    /// </summary>
    private Fact NodeStateFact(Observation observation)
    {
        string label = observation.Attributes.TryGetValue("label", out string? resolved)
            ? resolved
            : observation.EntityId.ToString(CultureInfo.InvariantCulture);
        string amount = observation.Attributes.TryGetValue("amount", out string? quantity) ? quantity : "0";
        return new Fact(
            $"node-{label}",
            KnowledgeBuilder.NodeStatePredicate,
            string.Concat(CanonicalPosition(observation.Position), ",", amount));
    }

    /// <summary>
    /// Révision <b>négative</b> d'une croyance de gisement (REV-77) : le monde a
    /// refusé une acquisition en <c>source_not_found</c>, donc rien n'est perçu à
    /// l'endroit cru. Le fait est retiré au lieu d'être laissé à décroître — sans
    /// cela, la croyance encore saillante redevient la cible à la prochaine
    /// décision et l'agent redemande le même gisement vide (mesuré : le même nœud
    /// redemandé toutes les 300 ticks, cinq refus). La mémoire n'est pas touchée :
    /// elle porte un souvenir daté, pas une croyance courante.
    /// </summary>
    public bool DiscardNodeBelief(ulong entityId, string label, ulong tick = 0)
    {
        if (string.IsNullOrWhiteSpace(label) || !_minds.TryGetValue(entityId, out MindState? mind))
        {
            return false;
        }

        // Loi de datation (REV-115) : le refus est daté, il contredit le souvenir.
        if (tick > 0)
        {
            mind.Refute(label, tick);
        }

        return mind.Beliefs.Discard(string.Concat("node-", label), KnowledgeBuilder.NodeStatePredicate);
    }

    /// <summary>
    /// Applique l'<b>inventaire observé</b> d'une entité (SYNE-223) : la seule
    /// source honnête de « ce que je porte » en mode couplé. Remplace l'état
    /// précédent au lieu de le fusionner — une pile consommée doit disparaître.
    /// Aucun tirage, aucune décision : c'est un fait perçu, pas une action.
    /// </summary>
    public void ApplyExternalInventory(
        Entity self,
        IReadOnlyDictionary<string, int> carried,
        double carriedFood = 0.0)
    {
        ArgumentNullException.ThrowIfNull(self);
        ArgumentNullException.ThrowIfNull(carried);

        MindState mind = GetOrCreate(self.Id.Value, self);
        mind.ObserveCarried(carried);

        // Inventaire de ressources (REV-78) : le « stock porté » que lit
        // `ResolveTerminal`. Sans lui, un agent couplé ne pouvait pas manger ce
        // qu'il venait de ramasser.
        mind.Inventory?.Observe(World.ResourceKind.Food, carriedFood);
    }

    /// <summary>
    /// Applique des <b>résumés de région</b> (SYNE-221) à la mémoire spatiale
    /// d'une entité : un masque de tags par chunk, avec sa confiance et son
    /// horodatage. Utilisé par la boucle couplée (PRISM publie ses résumés de
    /// région dans les observations différentielles) ; aucun effet sur les
    /// croyances ni sur la mémoire épisodique — un résumé n'est pas un fait
    /// ponctuel.
    /// </summary>
    public void ApplyExternalSpatialObservations(
        Entity self,
        IReadOnlyList<SpatialChunkObservation> chunks,
        ulong currentTick)
    {
        ArgumentNullException.ThrowIfNull(self);
        ArgumentNullException.ThrowIfNull(chunks);
        if (chunks.Count == 0)
        {
            return;
        }

        MindState mind = GetOrCreate(self.Id.Value, self);
        foreach (SpatialChunkObservation chunk in chunks)
        {
            if (chunk.TagMask == 0)
            {
                // Aucun tag exposé : rien à mémoriser. Un chunk déjà cru n'est pas
                // effacé ici — c'est la décroissance temporelle qui l'oublie.
                continue;
            }

            mind.Spatial.Observe(chunk.ChunkX, chunk.ChunkY, chunk.TagMask, _options.Agents.Beliefs, currentTick);
        }
    }

    /// <summary>
    /// Stockage d'une observation : <b>mémoire</b> (récit canonique, source) puis
    /// <b>croyance</b> révisée par la formule du chapitre XI
    /// (<see cref="BeliefSet.ApplyObservation"/>) — croyance de <b>gisement</b>
    /// (<c>node-&lt;label&gt;</c> → « x,y,amount ») ou de <b>position d'entité</b>
    /// (<c>entity-&lt;id&gt;</c>). C'est la chaîne
    /// <c>perception → mémoire → croyance</c> rendue effective (S-02/S-07/S-08).
    /// </summary>
    private void StoreObservation(MindState mind, Entity self, Observation observation, ulong currentTick, string source)
    {
        // Le récit canonique n'est <b>formaté qu'à l'écriture effective</b> : la
        // déduplication ci-dessous écarte la plupart des réobservations d'un
        // voisinage stable, et formater d'abord payait une chaîne par observation
        // perçue pour un contenu aussitôt jeté (le formatage est pur : le déplacer
        // ne change ni la mémoire ni les croyances).
        bool storeInMemory = true;

        if (observation.EntityType == "entity")
        {
            Fact position = new(EntitySubject(observation.EntityId), KnowledgeBuilder.EntityPositionPredicate, CachedPosition(observation));

            // Déduplication par la croyance (même règle que les gisements) : une
            // position <b>déjà crue et non expirée</b> n'est pas réécrite en mémoire.
            // Sans cela, un voisinage stable réobservé à chaque rotation écrirait un
            // souvenir par entité et par passage — remplissait la mémoire et payait
            // une éviction de capacité à chaque écriture — pour une information déjà
            // connue. La croyance est, elle, rafraîchie à chaque passage (confiance,
            // âge) : c'est le fait qui fait foi.
            storeInMemory = !(mind.Beliefs.TryGet(position, out Belief? known) && !known.IsExpired(currentTick));
            mind.Beliefs.ApplyObservation(position, observation.Confidence, source, _options.Agents.Beliefs, currentTick);

            // REV-60 : ce que fait cet agent, sur le <b>même sujet</b> et dans le <b>même magasin</b>
            // que sa position (prédicat `activity`). L'âge du savoir est `Belief.UpdatedTick`,
            // l'expiration est celle des croyances, et une réobservation confirmée réarme l'échéance.
            // Aucune règle ne lit ce fait : l'agent apprend, il ne reçoit aucune consigne.
            if (observation.Attributes.TryGetValue("action", out string? observedAction) &&
                observedAction.Length > 0)
            {
                Fact activity = new(
                    EntitySubject(observation.EntityId),
                    KnowledgeBuilder.AgentActivityPredicate,
                    CanonicalActivity(observation, observedAction));
                mind.Beliefs.ApplyObservation(activity, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
            }
        }
        else if (observation.EntityType == "node")
        {
            // REV-145 : le gisement perçu hors de la composante de marche de l'agent
            // n'entre pas dans les croyances — `Reachable` l'écartait déjà de toute
            // cible. Le souvenir d'observation reste écrit comme avant : la mémoire est
            // bornée et relit ses gisements à travers `Reachable` dans `FillFromMemory`,
            // donc ne pas l'écrire ne ferait que déplacer les évictions de capacité et
            // changer les décisions sans raison (constat mesuré sur le run de référence).
            if (!IsNodeOutOfComponent(self, observation))
            {
                Fact state = NodeStateFact(observation);

                // Déduplication par la croyance (O(1), sans état caché : la croyance est
                // persistée) : un gisement dont l'état est <b>déjà cru et non expiré</b>
                // n'est pas réécrit en mémoire. Sans cela, un repère statique réobservé à
                // chaque passage écrit un souvenir par agent et par rotation, remplit la
                // mémoire et paie une éviction de capacité — pour une information déjà
                // connue. La croyance, elle, est rafraîchie à chaque passage (confiance, âge).
                storeInMemory = !(mind.Beliefs.TryGet(state, out Belief? known) && !known.IsExpired(currentTick));
                mind.Beliefs.ApplyObservation(state, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
            }
        }
        else if (observation.EntityType == "site")
        {
            // Chantier (SYNE-222) : deux croyances distinctes sur le même sujet —
            // où il en est (position + état) et combien de travail reste. Un chantier
            // n'est pas un gisement : il ne doit pas entrer dans les cibles de
            // ressource, donc il a son propre sujet `site-<id>`.
            string label = observation.Attributes.TryGetValue("label", out string? siteLabel) && siteLabel.Length > 0
                ? siteLabel
                : observation.EntityId.ToString(CultureInfo.InvariantCulture);
            string state = observation.Attributes.TryGetValue("state", out string? siteState) ? siteState : "0";
            Fact stateFact = new(
                $"site-{label}",
                KnowledgeBuilder.SiteStatePredicate,
                string.Concat(CanonicalPosition(observation.Position), ",", state));

            string completed = observation.Attributes.TryGetValue("amount", out string? workDone) ? workDone : "0";
            string required = observation.Attributes.TryGetValue("required", out string? workNeeded) ? workNeeded : "0";
            Fact progressFact = new(
                $"site-{label}",
                KnowledgeBuilder.SiteProgressPredicate,
                string.Concat(completed, ",", required));

            storeInMemory = !(mind.Beliefs.TryGet(stateFact, out Belief? knownSite) && !knownSite.IsExpired(currentTick));
            mind.Beliefs.ApplyObservation(stateFact, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
            mind.Beliefs.ApplyObservation(progressFact, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
        }
        else if (observation.EntityType == "structure")
        {
            // Effet d'abri éprouvé (SYNE-222) : l'agent s'est trouvé dans la
            // structure, il en connaît le bonus. Sert de fait justificatif au
            // planificateur (SYNE-223), pas encore d'objectif.
            string label = observation.Attributes.TryGetValue("label", out string? structureLabel) && structureLabel.Length > 0
                ? structureLabel
                : observation.EntityId.ToString(CultureInfo.InvariantCulture);
            string bonus = observation.Attributes.TryGetValue("shelterBonusPermille", out string? permille)
                ? permille
                : "0";
            Fact shelter = new($"structure-{label}", KnowledgeBuilder.StructureShelterPredicate, bonus);
            mind.Beliefs.ApplyObservation(shelter, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
        }
        else if (observation.EntityType == "parcel")
        {
            // Agriculture (REV-92) : le sol perçu devient un fait nommé
            // `parcel-<x>-<y>-<z>` — la même loi que le gisement, un autre sujet.
            // Ce n'est pas une cible de consommation : la conversion en désir relève
            // de la décision, pas de l'écriture du fait.
            string label = observation.Attributes.TryGetValue("label", out string? parcelLabel) && parcelLabel.Length > 0
                ? parcelLabel
                : $"parcel-{observation.Position.X}-{observation.Position.Y}-0";
            string amount = observation.Attributes.TryGetValue("amount", out string? parcelAmount) ? parcelAmount : "1";
            Fact state = new(
                label,
                KnowledgeBuilder.ParcelStatePredicate,
                string.Concat(CanonicalPosition(observation.Position), ",", amount));
            storeInMemory = !(mind.Beliefs.TryGet(state, out Belief? knownParcel) && !knownParcel.IsExpired(currentTick));
            mind.Beliefs.ApplyObservation(state, observation.Confidence, source, _options.Agents.Beliefs, currentTick);

            // Graine (REV-93) : le même sol peut rendre une graine quand on le
            // mine. C'est un fait du contenu, publié par le pont avec le bloc ;
            // il ouvre la capacité sans prescrire de comportement.
            if (observation.Attributes.TryGetValue("seedLabel", out string? seedLabel) && seedLabel.Length > 0)
            {
                Fact seed = new(
                    seedLabel,
                    KnowledgeBuilder.SeedStatePredicate,
                    string.Concat(CanonicalPosition(observation.Position), ",", amount));
                mind.Beliefs.ApplyObservation(seed, observation.Confidence, source, _options.Agents.Beliefs, currentTick);

                // REV-99 : la source de graine entre en mémoire comme un fait de
                // terrain, avec son libellé, pour revenir par FillFromMemory.
                mind.Memory.Store(
                    MemoryCategory.Observation,
                    EntitySubject(self.Id.Value),
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"seed|{seedLabel}|{observation.Position.X:0.00}|{observation.Position.Y:0.00}|{observation.Confidence:0.000}|{seedLabel}"),
                    observation.Confidence,
                    currentTick);
            }
        }
        else if (observation.EntityType == "seed")
        {
            // Graine (REV-93) : bloc perçu qui rend une graine (produit du pack).
            string label = observation.Attributes.TryGetValue("label", out string? seedLabel) && seedLabel.Length > 0
                ? seedLabel
                : $"seed-{observation.Position.X}-{observation.Position.Y}-0";
            string amount = observation.Attributes.TryGetValue("amount", out string? seedAmount) ? seedAmount : "1";
            Fact state = new(
                label,
                KnowledgeBuilder.SeedStatePredicate,
                string.Concat(CanonicalPosition(observation.Position), ",", amount));
            mind.Beliefs.ApplyObservation(state, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
        }
        else if (observation.EntityType == "obstacle")
        {
            // Le rayon n'est pas toujours fourni (une observation PRISM décrit un
            // bloc par son matériau et son altitude) : un index manquant levait une
            // KeyNotFoundException qui faisait échouer tout le tick couplé.
            string radius = observation.Attributes.TryGetValue("radius", out string? knownRadius)
                ? knownRadius
                : "0";
            Fact obstacle = new($"obstacle-{observation.EntityId}", "radius", radius);
            mind.Beliefs.ApplyObservation(obstacle, observation.Confidence, source, _options.Agents.Beliefs, currentTick);
        }

        if (storeInMemory)
        {
            mind.Memory.Store(MemoryCategory.Observation, EntitySubject(self.Id.Value), FormatContent(observation), observation.Confidence, currentTick);
        }
    }


    /// <summary>
    /// Partage social (SYNE-050, V0.1) : une entité sociable (trait ≥ 0.5) qui
    /// perçoit une entité vivante ou un gisement émet une pulsation
    /// <b>Information</b> publique — une au plus par tick (bien sous
    /// <c>maxSendsPerTick</c>). La décision de partage ne consomme aucun tirage du
    /// PRNG global. Le partage automatique est une <b>loi assumée</b> (arbitrage
    /// Phase 0) : son contenu est un témoignage interprétable par le récepteur, qui
    /// en fait une croyance dégradée (<see cref="ApplyReceivedMessages"/>).
    /// </summary>
    private static bool WantsToShare(AgentFactors factors, Observation observation)
    {
        if (observation.EntityType is not ("entity" or "node"))
        {
            return false;
        }

        // Facteurs déjà résolus pour l'entité (aucune recherche de trait par clé
        // textuelle par observation perçue).
        return factors.Sociability >= 0.5;
    }


    private void EnqueueSharePulse(Entity entity, Observation observation, MindState mind, ulong currentTick)
    {
        // Le payload porte le contenu canonique de l'observation : le récepteur
        // peut en faire une croyance de plein droit (provenance = émetteur).
        Message share = CommunicationSystem.CreateMessage(
            entity.Id.Value,
            targetId: null,
            MessageType.Information,
            FormatContent(observation),
            currentTick,
            sequence: 1);

        // File sortante bornée : au-delà de maxSendsPerTick en attente, la pulsance
        // la plus ancienne est abandonnée au profit de la plus récente (une
        // perception périmée n'a plus d'intérêt et la file ne doit pas croître).
        mind.Communication.Enqueue(share, _options.Communication.MaxSendsPerTick);
    }


    /// <summary>
    /// Récit canonique d'une observation, invariant à la culture — partagé par la
    /// mémoire et les messages : <c>entity|id|x.xx|y.yy|conf</c> ou
    /// <c>node|label|x.xx|y.yy|amount.0|conf</c>.
    /// </summary>
    private static string FormatContent(Observation observation)
    {
        // Interpolation à gestionnaire (une seule allocation, format invariant à la
        // culture) au lieu d'un tableau de fragments + 
        // <c>string.Join</c> : ce chemin est parcouru par observation perçue.
        if (observation.EntityType == "node")
        {
            string label = observation.Attributes.TryGetValue("label", out string? resolved) ? resolved : observation.EntityId.ToString(CultureInfo.InvariantCulture);
            string amount = observation.Attributes.TryGetValue("amount", out string? quantity) ? quantity : "0";
            return string.Create(
                CultureInfo.InvariantCulture,
                $"node|{label}|{observation.Position.X:0.00}|{observation.Position.Y:0.00}|{amount}|{observation.Confidence:0.000}");
        }

        // REV-99 : un fait de terrain mémorise son **libellé**, pour tous les
        // types, pas seulement l'agriculture. Sans lui, un souvenir de parcelle
        // n'a ni libellé ni niveau `z` et ne peut pas être reconstruit ;
        // `FillFromMemory` ne peut donc pas le faire revenir comme il fait
        // revenir un gisement. Le champ est **ajouté en fin** : un récit ancien
        // (5 champs) reste lisible, il ne porte simplement pas de libellé.
        string terrainLabel = observation.Attributes.TryGetValue("label", out string? knownLabel)
            ? knownLabel
            : string.Empty;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{observation.EntityType}|{observation.EntityId}|{observation.Position.X:0.00}|{observation.Position.Y:0.00}|{observation.Confidence:0.000}|{terrainLabel}");
    }


    /// <summary>Position canonique d'un fait : « X,Y » invariant à la culture.</summary>
    private static string CanonicalPosition(Simulation.Core.World.Position position) =>
        string.Create(CultureInfo.InvariantCulture, $"{position.X:0.00},{position.Y:0.00}");


    /// <summary>Sujet canonique « entity-N » d'une observation d'entité (mémoïsé par tick).</summary>
    private string EntitySubject(ulong entityId)
    {
        if (_entitySubjectCache.TryGetValue(entityId, out string? cached))
        {
            return cached;
        }

        string subject = string.Create(CultureInfo.InvariantCulture, $"entity-{entityId}");
        _entitySubjectCache[entityId] = subject;
        return subject;
    }


    /// <summary>Position canonique « X,Y » d'une observation d'entité (mémoïsée par tick).</summary>
    private string CachedPosition(Observation observation)
    {
        if (_positionCache.TryGetValue(observation.EntityId, out string? cached))
        {
            return cached;
        }

        string position = CanonicalPosition(observation.Position);
        _positionCache[observation.EntityId] = position;
        return position;
    }

}
