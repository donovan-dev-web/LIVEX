// SPDX-FileCopyrightText: 2026 Donovan Chartrain
// SPDX-License-Identifier: GPL-3.0-or-later

// Projet : LIVEX (SYNE)
// Auteur : CHARTRAIN Donovan
// Rôle : Contrat d'observabilité (SYNE-080) : messages JSON camelCase sur WebSocket, versionnés.

using System.Reflection;

namespace Simulation.Core.Observability;

/// <summary>
/// Contrat d'observabilité (SYNE-080) : messages JSON
/// camelCase sur WebSocket, versionnés. Chaque message est un objet avec un
/// champ <c>type</c> ("snapshot" ou "event").
/// </summary>
public static class ObservabilityContract
{
    /// <summary>
    /// Version du contrat d'observabilité. 0.3.0 → 0.4.0 :
    /// champs additifs de l'échelle temporelle — ``simulatedTimeSeconds``
    /// dans le snapshot, ``simulatedSecondsPerTick``/``metersPerUnit`` dans la
    /// description ``world_initialized`` (version de description 1.0 → 1.1) et
    /// dans ``/api/control/status``. Rétrocompatible : les champs existants
    /// (dont ``simulatedTimeMinutes``, plancher entier) sont inchangés.
    /// 0.4.0 → 0.5.0 (arbitrage A0-3, engineVersion 0.17.0) : champs additifs
    /// ``maxBondDistance``/``meanBondDistance`` (nullable = non mesuré) dans
    /// ``groups[]`` du snapshot et ``maxBondDistance`` dans ``group_formed`` —
    /// instrumentations de la distance des paires liées de groupe. Aucun champ
    /// existant retiré ni altéré côté observabilité.
    /// </summary>
    /// <remarks>
    /// 0.6.0 → 0.7.0 (REV-50, 11 décembre 2026) : **retrait** de deux agrégats
    /// recalculables réémis à chaque tick — `readCount` dans `books[]` (valait
    /// `readers.Count`) et `memberCount` dans `territories[]` (valait
    /// `members.Count`). Décision du propriétaire du 11 décembre 2026 : un test n'est pas
    /// un consommateur légitime ; les tests concernés calculent désormais la valeur sur
    /// les membres. Aucun autre champ n'est retiré ; rien d'autre ne change.
    ///
    /// 0.7.0 → 0.8.0 (REV-46, 11 décembre 2026) : **champs additifs** de trace du
    /// planificateur et des engagements — `plan` dans `decision_made`
    /// (`{key, target, stepIndex, stepCount, steps[]}`, `null` sans plan), deux
    /// événements typés `plan_changed` (`{key, target, stepIndex, stepCount, kind,
    /// steps[], reason?}`) et `production_engagement` (`{goal, stepIndex, stepCount,
    /// step, commandId, issuedTick, retryAtTick, failures, lastReason}`), et
    /// `resolvedTick` dans `agents[].commitments[]`. Donnée brute seulement, aucun
    /// compteur ni moyenne ; `reason` reprend le motif d'issue existant
    /// (`macro_stalled`, `source_not_found`, …). Rien n'est retiré, renommé ni
    /// altéré côté contrat SYNE↔PRISM.
    ///
    /// 0.8.0 → 0.9.0 (REV-47, 11 décembre 2026) : **journal du monde** additif —
    /// message <c>world.events</c>, une trame par tick, qui réunit les faits du monde
    /// déjà émis ce tick-là (mêmes types, mêmes charges utiles ; rien n'est renommé
    /// ni dupliqué dans le vocabulaire) : <c>world_delta</c>, saison, territoire,
    /// livre, construction, naissance, mort, groupe, message. Aucun compteur, aucun
    /// total. Les traces par agent et par tick (<c>decision_made</c>,
    /// <c>action_completed</c>, <c>plan_changed</c>, <c>production_engagement</c>,
    /// <c>tick_summary</c>) restent hors du journal : ce sont des traces d'agent, pas
    /// des faits du monde, et les y dupliquer doublerait le volume. REV-46 :
    /// <c>failures</c> retiré de <c>production_engagement</c> (compteur recalculable,
    /// décision du propriétaire du 11 décembre 2026).
    ///
    /// 0.9.0 → 0.10.0 (REV-75, 12 décembre 2026) : **retraits** des champs et
    /// messages dont la capacité n'existait pas — `obstacles[]` et
    /// `worldChanges[]` du snapshot, la trame `world_delta`, les événements
    /// `world.construction_placed`/`world.construction_removed` (la géométrie
    /// appartient à PRISM, aucune n'était émise), `books[]` du snapshot et les
    /// événements `world.book_written`/`world.book_read` (aucun écrivain).
    /// Les clés `world.events`, `world.obstacles`, `world.obstacleLayout` et
    /// `world.books` disparaissent de la configuration. Le message de journal
    /// `world.events` reste : c'est un type de trame d'observabilité, pas la clé
    /// de configuration homonyme. Aucun run ne change : ces champs étaient
    /// toujours vides ou ne sortaient jamais.
    /// </remarks>
    public const string Version = "0.10.0";

    /// <summary>
    /// Version du moteur : identifie les
    /// règles de simulation ; incrémentée MINOR à toute altération de la trajectoire
    /// bit-à-bit (jalon SYNE ph6 → 0.5.0 : groupes émergents, décisions collectives,
    /// naissance par fusion ; jalon SYNE ph7b → 0.6.0 : mortalité, naissance consentie
    /// fidèle, décision collective → objectifs des membres, cheminement A* déterministe ;
    /// jalon SYNE ph7c → 0.7.0 : cycle des ressources — minéraux + régénération/
    /// dégradation périodique appliquées en fin de tick (SYNE-070) — l'altération porte
    /// sur les réserves du monde, pas sur la cognition du scénario de référence (checksum
    /// doré ré-épinglé inchangé, pin contractuel) ;
    /// jalon SYNE U8 → 0.8.0 : constructions = obstacles statiques configurables,
    /// pose/retrait tracés (world.construction_placed/_removed) et réémis dans le
    /// snapshot (SYNE-071) — aucun obstacle du scénario de référence n'est modifié,
    /// checksums dorés ré-épinglés inchangés (pin contractuel ph7b) ;
    /// jalon SYNE U8 → 0.9.0 : cycle de saisons (SYNE-072) — <c>world.seasons</c>
    /// (l'ancien drapeau booléen homonyme, mort, devient un bloc actif), événement
    /// world.season_changed et champ snapshot season/seasonIndex (additif) ;
    /// désactivé par défaut ⇒ trajectoire du scénario de référence inchangée,
    /// checksums dorés ré-épinglés inchangés (pin contractuel) ;
    /// jalon SYNE U8 → 0.10.0 : territoires (SYNE-073) — <c>world.territories</c>
    /// (zones « point de survie », appartenance suivie par la présence des entités),
    /// événement world.territory_membership_changed et champ snapshot territories[]
    /// (additif) ; désactivé par défaut ⇒ trajectoire du scénario de référence
    /// inchangée, checksums dorés ré-épinglés inchangés (pin contractuel) ;
    /// jalon SYNE U8 → 0.11.0 : livres (SYNE-121,
    ///— <c>world.books</c> (connaissances matérialisées), événements
    /// world.book_written / world.book_read, champ snapshot books[] (additif) ;
    /// désactivé par défaut ⇒ trajectoire du scénario de référence inchangée,
    /// checksums dorés ré-épinglés inchangés (pin contractuel).
    /// jalon review/refactor → 0.12.0 : **altération volontaire de trajectoire** —
    /// activation du garde anti-relay de <c>CommunicationSystem.CanRelay</c> (le
    /// suivi « déjà relayé » était écrit mais jamais consulté : une même entité
    /// pouvait relayer indéfiniment un message reçu par des canaux distincts).
    /// Scénario de référence : 0x27fad50065d8c4a4 → 0xdb57f58566418f5d, cause isolée
    /// et vérifiée (voir DeterminismRegressionTests.GoldenChecksum_IsPinned) ; bump
    /// MINOR appliqué conformément au contrat. Les autres correctifs de ce
    /// jalon (atomicité des réserves, file de messages bornée, grille rectangulaire,
    /// IDs de naissance, persistance des territoires) sont mesurés neutres sur ce
    /// scénario. Champ snapshot territories[] (additif) et SchemaVersion 3 → 4.
    /// Émise dans chaque snapshot.
    /// jalon calibration D1 → 0.13.0 : **altération volontaire de trajectoire** —
    /// rééquilibrage de l'arbitrage utilitaire (bénéfice Eat/Drink déplafonné :
    /// min(need, 100) × 0.6, monotone jusqu'à 60) et bilan énergétique compensé
    /// (catalog eat.energyRecovery 2.0, drink 1.0) portés par le profil de
    /// référence (SimulationProfiles.Reference + configs/simulation/reference.json).
    /// Sans cela : mort lente (énergie moyenne 69 → 49 entre t800 et t1200,
    /// 2 extinctions sur 3) et Eat/Drink écrasés par Socialize/Explore faim
    /// saturée (utilité moyenne 13,9 vs 83,7). de calibration en référence
    /// (docs/syne/adr/), checksums dorés et fixtures analysis_golden.json
    /// re-calés dans le même commit (procédure).
    /// jalon cognitifs → 0.14.0 : implémentation des acceptés du 30/09/2026,
    /// tous portés par des drapeaux désactivés par défaut (trajectoire du scénario
    /// de référence et checksums dorés inchangés — pin contractuel conservé) :
    /// D7 primitives d'actions (Take/Give/Trade/Attack/Defend, ajoutés EN QUEUE de
    /// DesireKind), D8 inventaire (capacité poids par entité), D3 bibliothèque de
    /// plans (candidats Take/Trade par objectif de besoin), D5 engagements
    /// communicationnels (Commitment + TrustLevel) et D2 contrôle de saillance
    /// (étape 3bis, reconsidération déclenchée + filet de sécurité). Contrat
    /// d'observabilité 0.2.1 → 0.3.0 (champs snapshot additifs émis sous drapeaux,
    /// rétro-compatibles à la lecture).
    /// jalon calibration B1 → 0.15.0 : **altération volontaire de trajectoire** —
    /// les défauts intégrés deviennent le profil calibré : coût de
    /// déplacement 0,5 → 0,03, gains Eat/Drink 0/0 → 2,0/1,0, Rest 0,5/1 → 1,5/2,
    /// dérives social/curiosité 0,001/0,002 → 0,0002/0,0005 (un besoin sans
    /// satisfaction finissait par monopoliser Socialize/Explore), réserves
    /// nourriture/eau 100/1 000 → 20 000/20 000 avec régénération nette 20/10
    /// (dégradation de la nourriture neutralisée) et coûts de communication
    /// neutres (relais coupé, 1 envoi/1 réception). Objectif : 0 extinction et
    /// énergie stable sur 2500 ticks à 50 et 100 agents. Checksums dorés
    /// re-calés dans le même commit.
    /// réalignement des divergences fondamentales → 0.16.0 : **altération
    /// volontaire de trajectoire**, portée par le noyau décisionnel et non par la
    /// calibration :
    /// (1) ressources <b>localisées</b> (`resources.localized`) — un gisement est une
    /// source perceptible, mémorisable, croyable, consommable ; Eat/Drink exigent le
    /// gisement sous la main, la cible d'une poursuite vient d'une croyance, et
    /// l'objectif est <b>accompli à l'arrivée</b> (plus d'hystérésis sur un objectif
    /// terminé) — le modèle global reste disponible et déclaré ;
    /// (2) <b>fenêtre causale fermée</b> (chapitre III) : déplacements et effets
    /// inter-entités sont mis en file et appliqués au commit de fin de tick ;
    /// (3) décision fondée sur la <b>connaissance active</b> (croyances + repli
    /// mémoire) : candidats, cibles et confiance épistémique — le taux de succès
    /// observé est désormais distinct de la confiance, et les cibles des primitives
    /// inter-entités sont crues (aucun balayage global) ;
    /// (4) <b>une croyance courante par sujet et prédicat</b> (révision ch. XI,
    /// pénalité de conflit effective pour un sujet mobile) ;
    /// (5) messages compris → croyance (provenance, confiance dégradée) ;
    /// (6) dérives social/curiosité rétablies (0,003 / 0,002) parce que
    /// Socialize/Explore <b>satisfont</b> désormais leur besoin ;
    /// (7) traces : identité de run (hash de configuration), trace décisionnelle
    /// complète (cible, preuves, candidats rejetés, résultat, holdover, absence),
    /// utlité nullable pour une absence (jamais 0.0). Checksums dorés
    /// ré-épinglés dans le même commit, avec leurs causes.
    /// Négociation d'échange SYNE↔PRISM → 0.19.0 : offre ciblée, acceptation liée
    /// à l'utilité individuelle, règlement PRISM atomique et état négocié persisté.
    /// L'ajout d'état de snapshot est nullable et absent hors négociation.
    ///
    /// faim de la graine 23 et marche vers sa propre case → 0.29.0 (REV-83, 13 décembre 2026) :
    /// **altération volontaire de trajectoire**. (1) Une **recherche** (`search-SeekFood`,
    /// point à 8 blocs) n'est plus traduite en `ObtenirObjet` : un point se parcourt, il n'a
    /// pas de source à prélever. L'hôte refusait chaque tentative en `source_not_found` et
    /// l'agent restait immobile, faim à 100 (graine 23 : 4 puis 2 consommations par tranche
    /// après t ≈ 1 500 ; après, 20 à 34 de faim minimale et 318 consommations). (2) Le pont
    /// n'émet plus de `Aller` vers la case où l'agent se tient déjà : 107 marches à
    /// `stepCount = 0` sur 289 disparaissent entièrement. `stateChecksum` et
    /// `--disable salience` restent inchangés.
    ///
    /// macros en vol → 0.27.0 (REV-82, 12 décembre 2026) : **altération volontaire de
    /// trajectoire**. Une seule marche (`Aller`) en vol par agent : elle reste ouverte jusqu'à
    /// son issue et n'est plus réémise toutes les 30 ticks. Sans cette règle, un agent
    /// immobile réémettait une marche qui remplaçait la précédente avant son avance (graine 7 :
    /// 940 `Aller` pour 398 arrivées, faim et soif saturées après t ≈ 1 000). `stateChecksum`
    /// et `--disable salience` restent inchangés.
    ///
    /// graine 7 et portage → 0.26.0 (REV-81, 12 décembre 2026) : **altération volontaire
    /// de trajectoire**. (1) Une colonne d'eau est réclamée par le premier bloc qui aboutit
    /// à une case d'approche, et non par le premier bloc rencontré : la graine 7 publie
    /// 652 gisements buvables au lieu de 262, donc les agents boivent. (2) La quantité
    /// prélevée par `ObtenirObjet` est bornée à la place libre **en objets** : plus de
    /// refus `capacity_reached` quand une partie seulement rentre. `stateChecksum` et
    /// `--disable salience` restent inchangés.
    ///
    /// tenue de la soif → 0.25.0 (REV-80, 12 décembre 2026) : **altération volontaire
    /// de trajectoire**. (1) Une recherche d'eau **balaie une région crue** : quatre points
    /// par région (aux quarts et trois quarts), un point atteint entre dans la mémoire des
    /// prospections (`MindState.SearchedPoints`, bornée, transitoire) et n'est plus visé —
    /// une mare qu'on n'a pas vue n'est pas crue connue. (2) Un refus `source_not_found`
    /// retire la croyance du gisement, **même avant** la case d'approche (renverse la
    /// restriction REV-43). (3) Les piles de galettes sont posées **après** la sélection des
    /// sites d'apparition et recentrées sur eux. (4) La quantité d'une acquisition est la
    /// place **libre** de l'inventaire. `stateChecksum` et `--disable salience` restent
    /// inchangés.
    ///
    /// accès à l'eau et débit → 0.24.0 (REV-79, 12 décembre 2026) : **altération
    /// volontaire de trajectoire**. (1) La recherche d'eau vise la **région crue** qui porte le
    /// bit `drinkable` du masque de région (information reçue, publiée par PRISM) au lieu d'une
    /// direction aveugle. (2) Une acquisition est une macro **dépensée** : sa quantité demandée
    /// est la capacité de portage du pack, et l'empreinte de dédoublonnage est effacée quand
    /// l'hôte publie `result.completed` — pas à l'accusé de réception. (3) Le monde par défaut
    /// pose des mares (`world.ponds`), donc l'eau est à portée de marche. `stateChecksum` et
    /// `--disable salience` restent inchangés (le modèle global ne lit aucun de ces points).
    ///
    /// survie, eau et recherche → 0.23.0 (REV-78, 12 décembre 2026) : **altération
    /// volontaire de trajectoire**. (1) Un besoin déclenché sans source connue produit
    /// une **recherche** : la poursuite reste candidate et le pipeline l'ancre sur un
    /// point de prospection déterministe (pas de 8 blocs, direction tirée de
    /// l'identité, du tick et du besoin ; aucun tirage du PRNG). (2) Une action sociale
    /// sans pair cru n'est plus candidate — elle ne pouvait pas s'exécuter. (3) Le repère
    /// d'exploration est le gisement cru le plus ancien, plus le plus lointain. (4) Un
    /// plan ne comporte une étape terminale que si la cible est un **gisement** : planifier
    /// « boire un point » produisait des `Consommer` refusés `not_perceived`. (5) Le
    /// « stock porté » lit l'inventaire observé (`Inventory.Observe`) : un agent couplé
    /// peut enfin manger ce qu'il ramasse. La trajectoire locale change aussi :
    /// perception de référence 0x1154163047aa036c → 0x67b8fcc909665b19 ; `stateChecksum`
    /// et `--disable salience` sont inchangés (le modèle global ne lit aucun de ces points).
    ///
    /// suivi de chemin → 0.22.0 (REV-77, 12 décembre 2026) : **altération
    /// volontaire de trajectoire du chemin couplé uniquement**. (1) Une poursuite
    /// de besoin sans cible croyue n'est ni générée ni retenue comme objectif :
    /// elle n'était pas exécutable et figeait l'agent (1 000 décisions `SeekFood`
    /// sans cible). (2) `Aller` différé n'est plus ré-exécuté (l'ordre était
    /// recalculé à chaque tick) ; une macro réussie annule la marche en vol
    /// (`superseded`), donc un seul ordre déplace le corps. (3) Une seule
    /// commande de chaque `kind` par agent en vol, et `source_not_found` retire
    /// la croyance du gisement (`DiscardNodeBelief`). Le run de référence couplé
    /// change : consommation répartie sur 2 000 ticks au lieu de s'arrêter t=506.
    /// Les empreintes CLI (perception `0x1154163047aa036c`, `stateChecksum`
    /// `0x9b1846106418c88b`, ablation `0x76d81287deaade07`) sont inchangées :
    /// le chemin local ne lit aucun de ces points (garde et révision bornées au
    /// modèle localisé du chemin couplé).
    ///
    /// survie en mode couplé → 0.21.0 (REV-76, 12 décembre 2026) : **altération
    /// volontaire de trajectoire**, dans le chemin couplé uniquement. Un `Consommer`
    /// accepté par PRISM applique désormais la satisfaction du catalogue SYNE
    /// (`ApplyExternalConsumption`), l'indice d'acquisition porte le niveau des pieds
    /// de la case crue (les 3D de `IsWithinHint`) et une rive un niveau au-dessus de
    /// l'eau est un gisement buvable (`PrismResourceSites`). Le run de référence
    /// couplé change : faim et soif redescendent, `Eat`/`Drink`/`SecureFood`
    /// s'exécutent. Les empreintes CLI (perception `0x1154163047aa036c`,
    /// `stateChecksum` `0x9b1846106418c88b`, ablation `0x76d81287deaade07`) sont
    /// inchangées : le chemin local ne lit aucun de ces trois points.
    ///
    /// pile complète par défaut → 0.20.0 (REV-73, 12 décembre 2026) :
    /// **altération volontaire de trajectoire**. La configuration de référence
    /// n'est plus un profil appauvri : `agents.knowledge` (avec ses deux recettes
    /// de référence), `agents.planner`, `agents.actions.plans`, `inventory`,
    /// `salience`, `commitments`, `agents.desires.instrumental`, `world.seasons`,
    /// `world.territories`, `groups.coPresenceTrust` et
    /// `communication.relayEnabled` sont actifs par défaut. Chaque section
    /// s'éteint par <c>--disable section</c> (ablation mesurable). Empreinte de
    /// perception de référence 0x61d66ce1d9143f2d → 0x1154163047aa036c.
    ///
    /// arbitrage A0-3 (groupes) → 0.17.0 : **altération volontaire de trajectoire**
    /// (1) la décision collective n'est plus INJECTÉE dans l'utilité individuelle :
    /// la propagation SYNE-076 (`PropagateObjectives`, `GroupObjective`, bonus
    /// `collectiveAlignBonus`) est supprimée — elle reste exposée (état du groupe,
    /// `group_decision`, snapshot) ;
    /// (2) la liaison de cohésion n'a plus de clause de proximité explicite
    /// (`groups.proximityRequired`/`proximityRadius` supprimés) : la confiance
    /// décroissante éteint les liens distants, et la distance des paires liées est
    /// instrumentée (`maxBondDistance`/`meanBondDistance`, null = non mesuré) ;
    /// (3) schemaVersion 4 → 5 (retrait de `collectiveObjective` dans `minds[]`,
    /// ajout des distances dans `groups[]`).
    /// **Mesuré le 17/10** : la trajectoire des runs de référence est
    /// **inchangée** — les pins dorés (`0xc8116c934c424b28`, `0x6f1a7ec30e563337`)
    /// restent valides et ont été revérifiés après la passe, **sans
    /// ré-épinglage nécessaire** : sur ces trajectoires aucune décision collective
    /// n'était adoptée et toutes les paires liées étaient déjà spatialement
    /// proches — les mécanismes supprimés y étaient inertes. Le bump MINOR porte
    /// les règles et le schéma, pas une altération mesurée.
    ///
    /// La valeur n'est pas écrite ici : elle vient de <c>syne/Directory.Build.props</c>
    /// (<c>&lt;Version&gt;</c>), publiée en métadonnée d'assemblage <c>EngineVersion</c>
    /// et lue au démarrage. Un seul endroit à changer pour le moteur, le serveur
    /// de contrôle et les tests.
    /// </summary>
    public static readonly string EngineVersion = ReadEngineVersion();

    private static string ReadEngineVersion()
    {
        foreach (AssemblyMetadataAttribute attribute in typeof(ObservabilityContract).Assembly
                     .GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (attribute.Key == "EngineVersion" && !string.IsNullOrWhiteSpace(attribute.Value))
            {
                return attribute.Value;
            }
        }

        throw new InvalidOperationException(
            "Métadonnée d'assemblage « EngineVersion » absente : renseigner <Version> dans syne/Directory.Build.props.");
    }

    public const string SnapshotType = "snapshot";
    public const string EventType = "event";

    /// <summary>Types d'événements typés émis (nomenclature V0.1).</summary>
    public const string DecisionMade = "decision_made";
    public const string TickSummary = "tick_summary";

    /// <summary>Exécution d'action terminée (SYNE-040).</summary>
    public const string ActionCompleted = "action_completed";

    /// <summary>
    /// Changement de plan d'un esprit (REV-46) : plan adopté, étape franchie, plan
    /// terminé, ou replanification après échec. Émis par l'émetteur au tick exact,
    /// uniquement quand le planificateur est actif et qu'un changement a eu lieu.
    /// Charge utile {kind, key, target, stepIndex, stepCount, steps[], reason?}.
    /// </summary>
    public const string PlanChanged = "plan_changed";

    /// <summary>
    /// Engagement de production d'un agent (REV-46) : objectif visé, étape courante,
    /// commande en vol, échéance du prochain essai et motif brut de la dernière
    /// issue (`macro_stalled`, `source_not_found`, `station_missing`, …). Émis par
    /// l'émetteur en mode couplé, pour chaque agent ayant un engagement ouvert.
    /// Charge utile {goal, stepIndex, stepCount, step, commandId, issuedTick,
    /// retryAtTick, failures, lastReason}.
    /// </summary>
    public const string ProductionEngagement = "production_engagement";

    /// <summary>Pulsation émise (envoi ou relais) — SYNE-050,.</summary>
    public const string MessageSent = "message_sent";

    /// <summary>Pulsation reçue (y compris interception) — SYNE-051,.</summary>
    public const string MessageReceived = "message_received";

    /// <summary>Formation d'un groupe émergent — SYNE-060,.</summary>
    public const string GroupFormed = "group_formed";

    /// <summary>Dissolution d'un groupe (bilan + turnover) — SYNE-060,.</summary>
    public const string GroupDissolved = "group_dissolved";

    /// <summary>Décision collective adoptée par consenssus — SYNE-061,.</summary>
    public const string GroupDecision = "group_decision";

    /// <summary>Naissance par fusion consentie — SYNE-062,.</summary>
    public const string AgentSpawned = "agent_spawned";

    /// <summary>Mort par épuisement — SYNE-074,.</summary>
    public const string AgentDied = "agent_died";

    /// <summary>
    /// Changement de saison du cycle environnemental (SYNE-072) :
    /// émis au tick exact du basculement quand <c>world.seasons.enabled</c> (0 tirage
    /// PRNG — la saison est une fonction pure du tick). Charge utile {previous, current}.
    /// </summary>
    public const string SeasonChanged = "world.season_changed";

    /// <summary>
    /// Changement d'appartenance à une zone de territoire (SYNE-073,
    /// une entité est entrée dans ou sortie du disque d'un
    /// « point de survie » quand <c>world.territories.enabled</c> (0 tirage PRNG —
    /// l'appartenance est une fonction pure des positions). Charge utile {kind}.
    /// </summary>
    public const string TerritoryMembershipChanged = "world.territory_membership_changed";

    /// <summary>
    /// Journal du monde (REV-47) : <b>message</b> récapitulatif, une trame par tick,
    /// qui réunit les faits du monde du tick. Ce n'est pas un type de fait : les
    /// entrées gardent leur type d'origine (<c>world.season_changed</c>,
    /// <c>agent_spawned</c>, …). Émis seulement si le tick a produit au moins un
    /// fait. À ne pas confondre avec l'ancienne clé de configuration
    /// <c>world.events</c>, retirée par REV-75.
    /// </summary>
    public const string WorldEvents = "world.events";

    public static string RunIdFor(ulong seed) => $"run-{seed}";
}
