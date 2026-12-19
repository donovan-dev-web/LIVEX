# API_CONTRACTS — Contrat d'interface SYNE↔PRISM

**Composant** : PRISM
**Statut** : [CONTRAT EN 1.2.0 (12 DÉCEMBRE 2026) — ADDITIONS SEULES SUR LE GEL 1.0.0]
**Version de contrat** : `1.2.0` (12 décembre 2026) — ajoute l'élément d'état de soi `lastToolUse` (PRISM-147) aux additions de la `1.1.0` (le champ facultatif `engagement` de l'entrée d'agent, REV-58, et les trois clés d'état de soi `onPath`, `night`, `masteries`, PRISM-145) sur le gel `1.0.0` du 4 novembre, sans retirer ni renommer un champ. Les numéros et ce qu'ils couvrent vivent dans [`CONTRAT-VERSIONS.md`](CONTRAT-VERSIONS.md)
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`adr/ADR-008-contrat-syne-prism-macro-actions.md`](adr/ADR-008-contrat-syne-prism-macro-actions.md), [`SIMULATION_LOOP.md`](SIMULATION_LOOP.md), `../launcher/INTEGRATION_CONTRACT.md`
**Source Monographie** : §2.4

---

Deux numéros coexistent : `1.2.0` pour ce document **et** pour `ProtocolVersion.Current` du fil (`prism/Prism.Contracts/ProtocolVersion.cs:16`) — les deux bougent ensemble depuis PRISM-144 — et `2.0.0` pour la proposition non en vigueur de [`API_CONTRACTS-2.0.0.md`](API_CONTRACTS-2.0.0.md). Table complète : [`CONTRAT-VERSIONS.md`](CONTRAT-VERSIONS.md).

## 1. Principes

Le contrat est défini **indépendamment du transport** (ADR-008). Il repose sur **quatre familles de messages** et un **ordre de tick fixe**.

| Famille | Sens | Rôle |
| :-- | :-- | :-- |
| **Commandes** | SYNE → PRISM | Intentions des agents |
| **Observations** | PRISM → SYNE | Ce que chaque agent perçoit |
| **Événements** | PRISM → SYNE | Résultats, échecs, interruptions, effets |
| **Flux de lecture** | PRISM → ECHOS, visualiseur | Instantanés et deltas de chunks, métriques, état des chantiers |

Règles générales :
- JSON `camelCase`, champs `protocolVersion` et `tick` dans chaque message ; un composant **refuse** une version majeure inconnue.
- Identifiants (`agentId`, `regionId`, `blockTypeId`, `itemTypeId`, `recipeId`, `siteId`, `structureId`) **stables pendant un run**.
- Commandes **idempotentes** : chaque commande porte un `commandId` unique ; rejouer un `commandId` déjà exécuté renvoie le résultat stocké sans le dupliquer.
- Un **échec est toujours motivé** (code stable + détail).
- Les champs inconnus sont ignorés (compatibilité ascendante) ; l'absence d'un champ facultatif signifie « non mesuré », jamais `0`.

## 2. Cycle et ordre du tick

```text
SYNE tick t :  lire(observations[t-1], événements[t-1])
             → délibérer → émettre commandes[t]
PRISM tick t:  appliquer commandes[t] → simuler (SIMULATION_LOOP §2)
             → produire observations[t], événements[t]
```

Séquence de préparation (plan de contrôle HTTP + plan de données) :

```text
Prepare(config, seed, contentHash)
 → world_ready(worldVersion, worldChecksum, spawnSites[], calendar, params)
 → Start(maxTicks)
 → tick 0 : SYNE émet Incarner(agent…) pour la population initiale
 → [ tick t ← TickRequest ; TickResult ]*
```

L'ordre réel est **`Start` puis `Incarner` au tick 0** : le host tourne déjà quand la population initiale est incarnée. Le contrat `2.0.0` rend cet ordre normatif.

### 2.1 Plafond de réponse et pagination (ADR-014, PRISM-142)

Aucune réponse de tick ne dépasse **8 Mio** (8 388 608 octets, `TickTransportLimits.MaximumTickResponseBytes`), enveloppes comprises. La taille d'une réponse ne dépend donc jamais du nombre d'agents :

| Cas | Réponse |
| :-- | :-- |
| Le tick tient sous le plafond | `TickResult(protocolVersion, tick, observations[], events[])`, **inchangé** |
| Le tick dépasse le plafond | `TickPageEnvelope(protocolVersion, tick, page{index, pageCount, complete, cursor?}, chunk{observations[], events[]})` |

```text
POST /data/tick          → page 1 : { page: { index: 0, pageCount: N, complete: false, cursor: "…" },
                                        chunk: { observations: […], events: […] } }
GET  /data/tick/result?cursor=…  → page 2 … page N : même forme, last page { complete: true } (sans cursor)
```

Règles du contrat :

- les pages sont des **tranches contiguës** du flux — observations puis événements, dans l'ordre publié : les concaténer par `index` redonne le `TickResult` d'origine, à l'octet près ;
- `pageCount` est connu dès la fin du tick : un lecteur peut prouver qu'il a tout reçu, et un chaînage incomplet est une **erreur**, jamais une lecture partielle ;
- le contenu est sous `chunk` et la position sous `page`, **jamais à la racine** : une page ne peut pas être désérialisée comme un `TickResult`, donc un client qui ignore la pagination échoue au lieu d'appliquer un tick partiel ;
- `GET /data/tick/result` est en lecture seule : servir une page n'avance pas le monde et ne rejoue rien. Les pages restent valables jusqu'au tick suivant (`page_expired` ensuite, 409) ; un curseur illisible ou étranger est refusé (`page_invalid`, 409) ;
- si un **élément seul** dépasse le plafond (une observation qui ne peut pas être coupée en deux), l'hôte répond `413 payload_too_large` avec la taille fautive et n'envoie **aucun corps partiel** ; la liaison lockstep WebSocket refuse de la même façon et renvoie `{ "error": "payload_too_large" }`.

## 3. Commandes (SYNE → PRISM)

Toutes portent `{ commandId, agentId, tick }`. Chaque handler valide la forme de son payload avant exécution (`invalid_payload`) : `CommandPayloadValidator` couvre les champs obligatoires documentés ici (coordonnées, identifiants, quantités, listes de droits) et les handlers conservent leurs contrôles métier.

Un agent qui exécute une action à durée (`Miner`, `Fabriquer`, `Labourer`, `Planter`, `Recolter`) reste occupé jusqu'à `tick + durée` : toute action à durée reçue avant l'échéance échoue avec `agent_busy`, après validation des préconditions propres à l'action (un bloc non perçu ou un conteneur non vide reste signalé par son propre code). L'occupation est portée par `ActionDurationTracker`, exposée par `snapshot` et checkpointée avec la fenêtre d'idempotence du dispatch.

Une action à effet différé (`Miner`, `Fabriquer`, `Labourer`, `Planter`, `Recolter`) est enregistrée par le dispatch et résolue au tick `busyUntilTick` : l'événement `action_started` acquitte le début, `action_completed` ou `action_failed` arrive à l'échéance avec le même `commandId`. `Annuler` interrompt une action en attente sans appliquer d'effet et libère l'agent ; l'état en attente est checkpointé avec la fenêtre d'idempotence. Quand l'action vient d'une macro-étape, le dispatch renvoie son résultat à l'étape en attente (canal `DeferredActionResolutions`) : la macro publie `macro_step_deferred` au départ, n'avance pas tant que l'effet n'est pas appliqué, puis valide l'étape avec les quantités réellement produites. Une annulation annule aussi l'étape (`action_failed`, raison `cancelled`).

Chaque tick de cycle de vie applique la décroissance de fraîcheur des inventaires d'agents (1 000 ‰/tick) : une pile dont la fraîcheur atteint zéro est détruite, comptée `spoil` dans le ledger et publiée par un événement `item_spoiled` (`{itemTypeId, quantity}`). Les conteneurs posés suivent la même règle à chaque tick (`container.decayPermillePerTick`, défaut 1 000), avec un taux réduit dans le volume d'une structure `storage` achevée (`granary.decaySlowdownPermille`, 500 ‰ = taux divisé par deux) ; leur péremption publie le même événement `item_spoiled`.

| Commande | Paramètres | Durée | Échecs fréquents |
| :-- | :-- | :-- | :-- |
| `Aller` | `{target:{x,y,z}}` (ou `position`) ; chemin A* calculé à la réception | Un pas par tick | `path_not_found`, `path_budget_exceeded`, `path_interrupted`, `target_out_of_bounds`, `agent_not_found` |
| `Miner` | Bloc | Selon dureté, outil, maîtrise : `action_started` au tick de la commande, effet et `action_completed` à l'échéance | `agent_busy`, `tool_tier_insufficient`, `block_not_mineable`, `block_already_mined`, `target_out_of_world`, `not_adjacent`, `not_perceived` |
| `Poser` | Bloc, objet consommé | Courte | `block_not_placeable`, `item_block_mismatch`, `cell_occupied`, `item_missing`, `agent_in_cell`, `target_out_of_world`, `not_adjacent`, `not_perceived` |
| `Fabriquer` | Recette, station (si requise) | Durée de la recette : `action_started` au tick de la commande, effet et `action_completed` à l'échéance | `agent_busy`, `input_missing`, `tool_missing`, `station_absent`, `station_busy`, `mastery_insufficient`, `capacity_reached`, `not_adjacent`, `not_perceived`, `unknown_recipe` |
| `Labourer` | Sol | 1 tick : `action_started` au tick de la commande, effet et `action_completed` à l'échéance | `agent_busy`, `soil_unsuitable`, `tool_missing`, `target_out_of_world`, `not_adjacent`, `not_perceived` |
| `Planter` / `Recolter` | Parcelle, graine / culture | 1 tick : `action_started` au tick de la commande, effet et `action_completed` à l'échéance | `agent_busy`, `soil_unsuitable`, `cell_occupied`, `not_ripe`, `no_water`, `item_missing`, `seed_not_plantable`, `capacity_reached`, `crop_not_found`, `target_out_of_world`, `not_adjacent`, `not_perceived` |
| `Prendre` / `Deposer` | `{container:{x,y,z}, item, quantity}` | Courte ; `Prendre` applique le taux de décroissance du conteneur avant le retrait | `access_denied`, `capacity_reached`, `container_empty`, `container_not_found`, `container_not_empty`, `item_missing`, `item_spoiled`, `not_adjacent`, `not_perceived` |
| `Consommer` | Objet `edible`, bloc `drinkable` perçu et adjacent, ou volume `water_access` d'une structure achevée où se tient l'agent (le puits rend son volume buvable) | Courte | `item_missing`, `not_edible`, `not_drinkable`, `not_adjacent`, `not_perceived`, `target_out_of_world` |
| `DemarrerChantier` | `{siteId, templateId, origin:{x,y,z}}` (ou `position`) | Courte | `target_out_of_world`, `terrain_unsuitable`, `volume_not_clear`, `unknown_template`, `site_overlaps` |
| `Contribuer` | `{siteId}` ; une unité de travail et les matériaux dus par agent et par tick | Un tick par contribution | `site_not_found`, `site_not_active`, `duplicate_contribution`, `construction_block_obstructed`, `materials_missing`, `access_denied` |
| `Transferer` | Agent destinataire, objet, quantité | Courte | `refused`, `too_far`, `capacity_reached`, `item_missing`, `not_perceived` |
| `Echanger` | `{offerId, recipientAgentId, offeredItem, offeredQuantity, requestedItem, requestedQuantity}` ; règlement d'une offre acceptée côté SYNE | Courte | `refused`, `too_far`, `capacity_reached`, `item_missing`, `not_perceived`, `unknown_item`, `same_item` |
| `DefinirAcces` | `{siteId, rules:[{kind:"agent"\|"group", id, rights:["build", ...]}]}` | Courte | `not_owner`, `unknown_target`, `invalid_payload` |
| `DefinirAccesConteneur` | `{container:{x,y,z}, rules:[{kind:"agent"\|"group", id, rights:["take"\|"put", ...]}]}` | Courte | `not_owner`, `container_not_found`, `not_adjacent`, `not_perceived`, `invalid_payload` |
| `Incarner` / `Retirer` | `Incarner`: `{position:{x,y,z}, profile?}` ; `Retirer`: raison facultative | Immédiate | `invalid_position`, `agent_exists`, `agent_not_found` |
| `Annuler` | — | Immédiate | `nothing_to_cancel` |

**Macro-actions** (même enveloppe) : `ObtenirObjet{ type|tag, qty, hint }`, `Fabriquer{ recipeId }`, `FabriquerMacro{ recipeId }`, `Cultiver{ parcel }`, `Contribuer{ siteId }`. `ObtenirObjet`, `FabriquerMacro`, `Cultiver` et `Annuler` sont dispatchées par le host comme séquences multi-ticks pilotées par la phase `AdvanceMacroActions` ; `Fabriquer` reste l'action à effet différé décrite ci-dessus. La construction passe par `DemarrerChantier{ templateId, position }` puis `Contribuer{ siteId }` : il n'existe pas de kind `Construire` dispatché. `Demander`/`Offrir` demeurent des accords **SYNE-only**; après acceptation, SYNE peut demander un `Transferer` ou un règlement bilatéral `Echanger` à PRISM.

**Fin de macro-étape.** Un pas franchi émet `macro_step_completed` avec `{step, quantityAcquired}` (`prism/Prism.Host/Ticking/MacroActionTickPhase.cs:363` et `:708`). Une macro qui n'aboutit pas est retirée et l'échec porte `macro_stalled` (`MacroActionTickPhase.cs:129`).

**Transfert entre agents.** `Transferer` et `Echanger` ne transportent ni politique de prix ni valeur d'objet. `Echanger` est le point de règlement d'une offre bilatérale acceptée côté SYNE : les deux identifiants/quantités sont explicites, les deux agents doivent être proches et le destinataire doit avoir été perçu. Le noyau échange les deux inventaires en transaction tout-ou-rien; un manque, une capacité insuffisante ou une validation refusée ne laisse aucun transfert partiel. `offerId` est renvoyé dans le résultat pour relier le règlement à la négociation archivée côté SYNE. Le protocole d'offre/acceptation et sa politique BDI ne sont pas encore raccordés.

**Chantiers (socle host).** Avec un pack compilé, `DemarrerChantier`, `Contribuer` et `DefinirAcces` sont dispatchées de façon idempotente dans le tick. Chaque contribution apporte une unité de travail et débite atomiquement de l'inventaire les matériaux dus au prorata du travail ; une contribution refusée ne consomme rien. Le propriétaire et les droits `build` sont contrôlés, et matériaux consommés/manquants, progression, gabarits compilés et blocs posés survivent au checkpoint. La perception des chantiers est raccordée au flux d'observations et un consommateur applique les effets d'abri sous ACL `use` (agents seulement ; une ACL de groupe est inerte) ; les autres types d'effets restent à raccorder.

**ACL de groupe (constat du 10 décembre 2026).** Le noyau stocke les règles `kind: "group"`, mais l'hôte ne fournit jamais l'appartenance : la phase de perception passe `groupMembership: null`. Une ACL de groupe est donc **stockée et inerte**. Seuls les droits par agent (`kind: "agent"`) sont applicables en `1.0.0`. Aucun consommateur ne doit fonder un comportement sur une ACL de groupe ; le passage à des droits collectifs effectifs est l'objet de la décision D3 et du contrat `2.0.0`.

**Actions atomiques (socle host).** Avec un pack compilé, `Miner`, `Poser`, `Fabriquer`, `Labourer`, `Planter`, `Recolter`, `Consommer`, `Transferer`, `Echanger`, `Prendre` et `Deposer` sont dispatchées dans le tick. `Miner`, `Fabriquer`, `Labourer`, `Planter` et `Recolter` appliquent leur effet à l'échéance, après validation de leurs préconditions à la résolution ; les autres primitives s'exécutent au tick de la commande. `Poser` crée un inventaire de conteneur pour un objet portant le tag `container` ; la capacité host par défaut est de 24 emplacements. `Prendre`/`Deposer` prennent `{container:{x,y,z}, item, quantity}` et exigent un conteneur perçu et adjacent. Les conteneurs non vides empêchent le minage de leur bloc, et contenus, propriétaire et ACL du noyau survivent au checkpoint ; la configuration des ACL par commande et la péremption des piles sont raccordées, et les macro-actions attendent la résolution de l'action demandée avant d'avancer.

**Cycle de vie (socle host).** `Incarner` prend `agentId` dans l'enveloppe et une position `x/y/z` en cellules de grille (z = niveau des pieds) ; `profile` accepte `speedPermille` et `carrySlots`, avec valeurs par défaut du noyau. `Retirer` dépose l'inventaire au sol et les piles identiques de même taille se regroupent. `Aller` prend `{target:{x,y,z}}`, calcule un chemin A* à la réception puis avance d'une case par tick ; quand la cible demandée n'est pas atteignable depuis la case de l'agent — elle est hors de sa composante connexe —, l'hôte honore la marche vers la case atteignable la plus proche de cette cible, à égalité de distance l'ordre canonique (y puis x) tranche, et l'ordre publié porte la case retenue ; la démarche se pose d'abord sur une case <b>adjacente</b> à la cible quand il en existe une d'atteignable, donc viser une case d'eau mène à sa berge et la consommation depuis ce contact reste permise (`Consommer` accepte le cube 3×3×3) ; l'arrivée émet `action_completed` avec `result{completed:true}` et une interruption émet `action_failed` avec `path_interrupted`. Ordres de déplacement et position sont checkpointés. Ces commandes sont idempotentes, leurs entités et objets au sol apparaissent dans le flux de lecture et leur état survit aux checkpoints ; cela ne constitue pas encore une observation filtrée par agent.

## 4. Événements (PRISM → SYNE)

Chaque événement porte `{ eventId, tick, kind, agentId?, payload }`.

| Événement | Contenu |
| :-- | :-- |
| `action_started` | `commandId`, début d'une action à effet différé |
| `action_completed` | `commandId`, résultat (objets obtenus, bloc modifié) |
| `action_failed` | `commandId`, `reason` (code stable §3), `detail` |
| `macro_step_completed` | `step` (nom du pas), `quantityAcquired` — un pas de macro-action franchi |
| `item_consumed` | `source` (`item` ou `source`), objet ou matériau, **effets** (valeurs de besoins à appliquer par SYNE) |
| `item_spoiled` | `itemTypeId`, `quantity` |
| `crop_ripe` | Parcelle, position |
| `crop_withered` | Parcelle, position |
| `day_changed` / `season_changed` | Calendrier |
| `macro_step_deferred` | `commandId`, étape de macro en attente de résolution |
| `perturbation_applied` | `tick`, identifiant de la perturbation, aire, matériau |

**Réservés, non promis.** Six événements figurent encore dans des textes antérieurs mais ne sont émis par aucun host `1.0.0` : `action_interrupted`, `block_changed_nearby`, `site_progress`, `structure_completed`, `structure_damaged`, `agent_status_changed`. Ils sont **réservés** : aucun consommateur ne doit fonder un comportement dessus. Un host qui les émettrait violerait la promesse « aucun événement inconnu n'est requis », pas le contraire.

**Conflits.** En `1.0.0`, l'hôte n'émet ni `blocked_by_other` ni `target_gone` : l'ordre canonique `(agentId, commandId, kind)` tranche avant tout arbitrage, et le perdant est simplement la commande traitée plus tard (`SIMULATION_LOOP.md` §4). L'arbitrage équitable, et les raisons de conflit qui vont avec, sont l'objet de REV-03 et du contrat `2.0.0`. Un échec sans raison reste interdit par le contrat (sinon le planificateur ne peut pas replanifier).

## 5. Observations (PRISM → SYNE)

### 5.1 Trois niveaux de perception

| Niveau | Contenu | Rayon (départ) |
| :-- | :-- | :-- |
| **Proche** | Objets d'intérêt (blocs `perceivable`, objets au sol, agents, structures, chantiers) avec détail | 16 blocs |
| **Moyen** | **Résumé par région** : masque de tags présents (blocs exposés seulement), présence de structures, sans détail | 3 régions |
| **Lointain** | **Rien** : l'agent s'appuie sur sa mémoire spatiale | — |

Les observations sont envoyées sous forme de **différences** par rapport au tick précédent (apparu / modifié / disparu), pas d'instantanés complets, avec un plafond `maxObservedPerAgent`. L'observation contient aussi l'**état de soi** : `position`, `inventory`, `sheltered`, `shelterSiteId`, `fatigueRecoveryBonusPermille`, `onPath`, `night`, `masteries` et `lastToolUse` (`prism/Prism.Core/Perception/PerceptionSystem.cs:136-163`). Le noyau expose les blocs, objets au sol, agents, chantiers et masques de tags régionaux ; une entrée `ConstructionSite` porte `siteId`, état (`planned`/`in_progress`/`completed`), travail requis et achevé, et suit le même diff apparu/modifié/disparu. **1.1.0, REV-58** : une entrée `Agent` porte un champ facultatif `engagement` — `{action, target{x,y,z}?, targetAgentId}` — qui dit ce que fait l'agent perçu et sur quoi. Il est lu à la source (`CommandDispatchPhase._pending` pour l'action différée, ordre de déplacement sinon), il est omis du JSON quand il est nul, et il participe au diff : une entité qui change d'action est publiée même si sa position ne change pas. Le statut `sheltered` et le bonus de récupération sont calculés à partir des effets actifs, sous réserve du droit `use` de la structure. **1.1.0, PRISM-145** : `onPath` est vrai quand l'agent a un ordre de déplacement en cours, `night` vient du calendrier (`CalendarSnapshot.IsNight`), `masteries` est `[{category, permille}]`, dans l'ordre où le système de maîtrise les publie — aucun tri n'est garanti — et vaut `[]` quand l'agent n'en a aucune. `masteries` est omise seulement quand l'hôte tourne sans système de maîtrise : l'absence de la clé veut dire « non publié », `[]` veut dire « aucune maîtrise ». **1.2.0, PRISM-147** : `lastToolUse` porte `{toolItemTypeId, tick}` — l'outil qu'un agent a **réellement employé** lors de sa dernière action réussie, et le tick de cette action. L'identifiant est un `itemTypeId` du même registre que `inventory[]` : aucune nomenclature nouvelle. **L'élément entier est omis tant qu'aucune action réussie n'a pris d'outil** — jamais un zéro, jamais un objet vide, jamais une valeur inventée. Il est écrit depuis le seul endroit qui juge le succès (le dispatch des commandes, `CommandDispatchPhase.RecordToolUse`) et retenu sur l'agent (`AgentBody.LastToolUse`, dans le checkpoint) ; l'action doit être `Succeeded` et **non différée** : une action planifiée n'a encore rien fait. Une action à mains nues réussit sans outil, elle ne publie donc aucun outil. **L'outil en main n'est pas émis et ne sera pas émis en 1.x** : le noyau n'a pas d'état « outil tenu » ; il choisit le meilleur outil porté au moment de l'action (`BlockActionSystem`). `lastToolUse` est autre chose : un fait passé, pas un état présent. **Rien n'est écrit sur l'usage de cette clé** : c'est une capacité offerte, pas une règle.

### 5.2 Positions

À chaque tick, PRISM publie les **positions de tous les agents** (compactes) pour que SYNE calcule la communication (rayon 50). La visibilité *perceptive* d'un autre agent reste limitée au champ proche.

## 6. Flux de lecture (PRISM → ECHOS, visualiseur)

| Message | Contenu |
| :-- | :-- |
| `world_snapshot` | À la connexion : métadonnées, régions complètes, empreinte et, si disponibles, agents/inventaires, objets au sol, chantiers, intégrité et effets actifs |
| `region_delta` | État complet de chaque région modifiée (colonnes et surcharges, permettant aussi les suppressions), tick et empreintes de région/monde |
| `entity_snapshot` | Après `Incarner`/`Retirer` : agents (position, profil, inventaire) et objets au sol |
| `tick_result` | Résultat du tick : observations par agent, événements, positions et objets au sol ; consommé par `PrismReadStreamClient` et `ViewerLiveSession` |
| `entities` | Cible future, non émis : agents (`activeAction`), chantiers et structures ; agents et objets au sol sont couverts par `entity_snapshot` et `tick_result` |
| `metrics` | `{tick, stocks[], matter[], structures[], reservedStations, activeStructureEffects, failures[]}` : stocks par type (agents, conteneurs, sol), production/consommation par `ruleId`, avancement/intégrité/effets par chantier, réservations de stations et échecs de commande par raison. `activeStructureEffects` est un **entier** (nombre d'effets actifs), pas un booléen ; chaque entrée de `structures[]` porte `effectsActive`, un **booléen**. Publié à la même cadence que `checksum` (100 ticks par défaut). |
| `checksum` | Empreinte du monde tous les `checksumIntervalTicks` |

Le flux de lecture est **non intrusif** : ECHOS et le visualiseur ne modifient jamais le monde. Une interruption du visualiseur n'interrompt jamais le run.

Le host émet `checksum` et `metrics` tous les 100 ticks par défaut (intervalle configurable dans `PrismHostRuntime`) ; l'empreinte porte sur l'état courant de la grille et ses métadonnées de génération. La route HTTP `/metrics` expose les mêmes agrégats au format Prometheus (stocks, matière créée/détruite, échecs par raison, réservations et effets actifs) ; `prism_active_structure_effects` y est l'entier `activeStructureEffects`.
Chaque enveloppe porte `protocolVersion`, `sequence`, `tick`, `kind` et `payload`. La séquence est strictement croissante pour le host, mais un lecteur peut observer un saut lorsque le host remplace une file saturée par un nouveau `world_snapshot` complet. ECHOS accepte un démarrage sur un tel snapshot et un saut uniquement lorsqu'il est suivi d'un snapshot complet ; les messages différentiels après ce point doivent reprendre sans autre saut. ECHOS v8 conserve les enveloppes reçues et leur `contentHash` sans les projeter en métriques SYNE non présentes dans le contrat.
L'adaptateur SYNE consomme également ces enveloppes via `PrismReadStreamClient` et les mappe en croyances avec `PrismObservationMapper` et `CognitionPipeline.ApplyExternalObservations` ; le couplage `--prism-url` a été mesuré reproductible lors des campagnes datées R2 (6 novembre 2026, 50 agents × 5 000 ticks) et R3 (14 novembre 2026, 100 agents × 5 000 ticks) ; les empreintes couplées courantes se lisent dans [`DETERMINISM.md`](DETERMINISM.md) §4. Le lecteur accepte les resynchronisations par snapshot et refuse une version majeure ou un message incohérent. Le visualiseur dispose du même socle (`ViewerReadStreamClient`/`ViewerLiveSession`, resynchronisation comprise) et son CLI expose `--connect <url>` avec `--record <fichier>` (`prism/Prism.Viewer/Program.cs:25`, `:311`).

## 7. Plan de contrôle (HTTP)

Le host expose la readiness et le cycle de contrôle HTTP authentifié ; le lockstep et la lecture utilisent WebSocket JSON. Il lie actuellement le serveur à `127.0.0.1`. Avec `contentDirectory`, `Prepare` compile le pack et génère le monde ; `Incarner`/`Retirer` mettent à jour les agents/objets au sol, les observations différentielles par agent sont émises à la phase perception du tick, et les snapshots d'entités sont diffusés aux lecteurs. Les snapshots incluent aussi chantiers, intégrité et effets actifs ; `Contribuer` débite atomiquement les matériaux requis. Après une mutation de grille, `region_delta` publie l'état complet des régions concernées et leurs empreintes ; les checksums périodiques sont émis. Les métriques sont publiées dans le flux et exposées par `/metrics` ; la perception des chantiers et le consommateur d'effets d'abri sont raccordés, la compression du flux reste à implémenter. Détails : [`adr/ADR-012-transport.md`](adr/ADR-012-transport.md).

## 8. Versionnement et compatibilité

> **Contrat `1.1.0` (12 décembre 2026)** : additions seulement — le champ facultatif `engagement` de l'entrée d'agent (REV-58) et les clés `onPath`, `night` et `masteries` de `self` (PRISM-145). `ProtocolVersion.Current` vaut `1.1.0` (`prism/Prism.Contracts/ProtocolVersion.cs:12`) : PRISM-144 est fermé, le fil et ce document disent le même numéro. Les événements `macro_step_completed` et le motif `macro_stalled`, documentés ici depuis le 12 décembre 2026, ne sont **pas** des additions de la `1.1.0` : le host `1.0.0` les émettait déjà et la documentation les a rattrapés.
>
> **Contrat gelé en `1.0.0` le 4 novembre 2026** (PRISM-081) : 22 kinds de commande, les payloads et la compatibilité. **Un client `1.0.0` reste accepté** : la compatibilité se juge sur la MAJOR (`ProtocolVersion.IsCompatibleWith`), un `1.0.0` est donc servi normalement, il reçoit les ajouts en plus et doit les ignorer ; seule une MAJOR différente est refusée en `protocol_unsupported` (`UnsupportedProtocolVersionException`). La matrice contractuelle `CommandMatrixContractTests` couvre les 22 kinds de commande sur les trois liaisons (23/23 verts) et la campagne dorée réduite de `Prism.Bots.Tests` a produit des empreintes identiques avant et après l'optimisation du tick. Tout changement ultérieur du vocabulaire, des payloads ou de la sémantique est une **version MAJOR en pré-release** ; un ajout de champ facultatif reste MINOR.
>
> **Corrections de texte du 10 décembre 2026.** Le gel porte sur le vocabulaire, les payloads et la sémantique observés par un client. Quatre corrections alignent le texte sur ce que le host fait déjà, sans changer un octet du fil : comptage des kinds (22, `Annuler` inclus), phase 12 nommée « sortie du host, hors phases », ordre des écritures (file d'insertion), séquence `Start` puis `Incarner`. Les six événements jamais émis passent en « réservés, non promis », et les quatre événements réellement émis qui manquaient sont listés. Aucune empreinte ne bouge ; le contrat [`2.0.0`](API_CONTRACTS-2.0.0.md) reprend ces corrections et fixe la cible.

| Cas | Règle |
| :-- | :-- |
| Version majeure inconnue | Refus du message avec `protocol_unsupported` avant traitement ; HTTP `400` et erreur WebSocket |
| Ajout de champ facultatif / nouveau code d'échec | MINOR |
| Retrait ou changement de sémantique | MAJOR |
| Pack de contenu | Le `contentHash` est échangé et vérifié à `Prepare` |

Le contrat est distribué sous forme de **schémas JSON** dans [`schemas/`](schemas/) et de types `Prism.Contracts` ; les tests de contrat s'exécutent sur la liaison réseau et la liaison embarquée avec les mêmes jeux de cas. Les enveloppes lockstep sont versionnées ; les versions de même majeure sont acceptées, les majeures inconnues sont refusées avec `protocol_unsupported`. Le host applique également cette règle aux routes HTTP de données et au lockstep WebSocket ; les champs inconnus restent ignorés.

## 9. Tailles de départ

| Quantité | Ordre de grandeur (100 agents / 1 000 agents) |
| :-- | :-- |
| Commandes par tick | ≈ 10 / ≈ 100 (les macro-actions réduisent le volume) |
| Positions d'agents par tick | 100 × ~16 o / 1 000 × ~16 o |
| Observations différentielles | Plafond `maxObservedPerAgent` ; mesures dans `PERFORMANCE.md` |

Les mesures de référence sont datées dans [`PERFORMANCE.md`](PERFORMANCE.md) et dans `PERF-P9-PROFILE.md`.

## Points restés ouverts dans ce document

Q-02 (accès). Le transport de référence est tranché par ADR-012 ; les schémas JSON seront publiés dans `docs/prism/schemas/` en phase P7.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Contrat porté en `1.1.0` : champ facultatif `engagement` sur l'entrée d'agent (REV-58), puis `onPath`, `night` et `masteries` dans `self` (PRISM-145). Ajouts additifs seulement ; `1.0.0` reste accepté | PRISM-144, PRISM-145 |
| 12 décembre 2026 | Contrat porté en `1.2.0` : `lastToolUse` dans `self` — `{toolItemTypeId, tick}` de la dernière action réussie qui a employé un outil, élément omis tant qu'il n'y en a pas. `ProtocolVersion.Current` suit en `1.2.0`. Ajout additif seulement ; `1.0.0` et `1.1.0` restent acceptés | PRISM-147 |
| 12 décembre 2026 | `masteries` : la phrase qui promettait un tri par catégorie est retirée. Le host publie l'ordre du système de maîtrise, `MasterySystem.Snapshot()` ne trie pas. Aucun champ ajouté ni retiré, donc aucun changement de version | REV-63 |
| 12 décembre 2026 | Documentation rattrapée sans changement de fil : `macro_step_completed` (événement) et `macro_stalled` (motif d'échec) sont écrits — le host les émettait depuis la `1.0.0` ; `--connect` est documenté comme livré ; les tailles renvoient aux mesures | Audit documentation-code du 12 décembre |
| 11 novembre 2026 | Plafond de 8 Mio par réponse de tick et pagination à curseur (`TickPageEnvelope`, `GET /data/tick/result`), dépassement non paginable refusé en `413 payload_too_large` ; le `TickResult` d'un tick qui tient sous le plafond reste inchangé | PRISM-142, ADR-014 |
| 4 novembre 2026 | Péremption des conteneurs à chaque tick, ralentie dans le volume d'une structure `storage` ; `item_spoiled` est aussi publié pour les conteneurs (même payload) | PRISM-098 |
| 4 novembre 2026 | `Consommer` accepte en plus le volume `water_access` d'une structure achevée : même payload, même événement `item_consumed` (canal `source`, matériau d'eau du pack) — ajout compatible MINOR, aucun champ nouveau | PRISM-096 |
| 4 novembre 2026 | Contrat gelé en `1.0.0` : `ProtocolVersion.Current = 1.0.0`, matrice 23/23 sur les trois liaisons, empreintes de run identiques avant/après l'optimisation du tick | PRISM-081 |
| 3 novembre 2026 | Dispatch des macro-actions (`ObtenirObjet`, `FabriquerMacro`, `Cultiver`, `Annuler`), `DefinirAccesConteneur`, `tick_result` et client de lecture du viewer documentés ; `Construire` retiré du vocabulaire dispatché | Audit de cohérence avec le code |
| 2 novembre 2026 | Erreurs de version majeure cohérentes entre HTTP et WebSocket documentées | PRISM-078 |
| 2 novembre 2026 | Implémentation partielle du host HTTP/WebSocket documentée | P7 |
| 2 novembre 2026 | Perception et flux de lecture adaptés aux régions 2.5D | ADR-011/012 |
| 2 novembre 2026 | Transport de référence documenté | ADR-012 |
| 1er novembre 2026 | Création | Refonte V2 |
