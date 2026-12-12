# API_CONTRACTS.md

**Composant** : SYNE
**Statut** : [STABLE]
**Version du contrat** : `0.9.0` (`syne/Simulation.Core/Observability/ObservabilityContract.cs:63`)
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : `../COMMUNICATION.md`, `DATA_MODEL.md`
**Source Monographie** : §2.4 (contrats de transport), §5.4 (PRISM), §3.24 (événements), ADR-003/ADR-004

---

## 1. Objectif

Définit les **contrats de données** exposés par le moteur SYNE autonome aux
consommateurs V1, dont ECHOS et, en V1 seulement, PRISM Unreal via PRISM-LDK
(`PrismLdk`) — ce dernier a été retiré le 12 décembre 2026. Dans
le couplage PRISM V2, le contrat SYNE↔PRISM distinct est versionné en `1.0.0`
et décrit dans [`../prism/API_CONTRACTS.md`](../prism/API_CONTRACTS.md). Le
couplage actuel mappe les observations PRISM vers la cognition SYNE ; il ne
transforme pas les anciens snapshots SYNE en source de vérité du monde V2.
Toute évolution est gérée par `../../VERSIONING.md`.

Le service séparé `syne-mock`, qui simulait une partie de ces contrats et flux
pour développer le plugin sans démarrer le moteur, a été retiré le 12 décembre
2026. Les contrats sont désormais validés contre le moteur .NET et par la suite
de tests de PRISM ; pour développer PRISM sans SYNE, le remplaçant est
`Prism.Bots` (`../prism/TESTING.md` §8).

## 2. Contrat temps réel — WebSocket (5180 par défaut)

Trois types de trame existent : `snapshot`, `event` et `world.events` (journal du monde, une trame par tick, §2.3).

Avant tout `snapshot`, SYNE émet `world_initialized` avec `version`, `seed` et
`world`. La description versionnée contient `width`, `height`, `cellSize`,
`ticksPerSecond`, `simulatedSecondsPerTick`, `metersPerUnit`, `cellCountX`,
`cellCountY`, `agents[]`, `cells[]`,
`obstacles[]`, `resources[]` et `regions[]`.
**Version de description 1.1 (ADR-017, contrat 0.4.0)** : `simulatedSecondsPerTick`
(entier, 60 par défaut — 1 tick = 1 minute simulée ; toute valeur de `[1, 3600]` peut être déclarée par configuration)
et `metersPerUnit` (double informatif, défaut 1,0) sont **additifs** ; les champs
antérieurs sont inchangés et une référence à `"1.0"` reste acceptée par les
consommateurs qui comparent les versions. Chaque obstacle initial contient
`id`, `x`, `y` et `radius`; `cells[].obstacles[]` référence aussi les ID qui
recouvrent la cellule.
Chaque agent initial expose `id`, `species` et `position{x,y}` ; ces agents et
positions sont ceux du monde préparé et sont réutilisés pour le premier tick.
`world.resources[]` décrit les emplacements initiaux à instancier : trois
emplacements déterministes par type (`food`, `water`, `wood`, `mineral`) quand
la grille a au moins trois cellules **marchables**, avec `id`, `kind`, `x`, `y` (indices de
cellule) et `quantity`. Chaque emplacement tombe sur une case marchable : un tirage
qui tombe dans un obstacle avance jusqu'à la première case libre, et le nombre
par type suit les cases marchables disponibles — sur un monde très contraint il
descend sous trois, jusqu'à zéro quand aucune case n'est libre. Ces points de placement ne sont pas des stocks de nœuds
dynamiques : les ressources simulées restent les réserves globales par type
exposées dans les snapshots.
Chaque cellule expose `x`, `y`, `terrainType`, `walkable`, `height`, `movementCost` et
`obstacles[]`. Le layout est **indépendant de la seed** : il vient de la seule
configuration (`world.obstacleLayout[]`), sans un tirage de PRNG (SYNE-071). Deux
seeds sur la même configuration donnent donc le **même relief** — la seed ne fait
varier que les positions initiales des agents, les marqueurs de ressources et la
dynamique ; tout consommateur (PRISM) ne doit pas s'attendre à une carte
différente par seed, ni à ce qu'un changement de seed régénère les obstacles.
Les changements
d'obstacles/saisons/territoires existants restent les deltas applicables par un
consommateur (`world.construction_placed` et `world.construction_removed`
compris) ; le client Unreal de la V1 est retiré depuis le 12 décembre 2026.
SYNE n'a actuellement pas de configuration de biomes ou types de terrain :
`terrainType` vaut `plains` pour toutes les cellules. L'obstacle initial est
configurable via `world.obstacles` et `world.obstacleLayout`.
`POST /api/control/prepare` accepte `seed` et le champ optionnel
`ticksPerSecond` (entier strictement positif). La seed et la cadence sont
conservées avec le monde préparé ; la cadence est renvoyée dans
`world.ticksPerSecond` et utilisée pour les ticks du run qui suit. Après un
prepare explicite, `start` réutilise ce monde : un seed différent ou une
nouvelle configuration doit être envoyé via un nouveau `prepare`, sinon la
requête est refusée (409).

Le moteur émet exactement un message global `snapshot` par tick. Ce snapshot
est l'état dynamique autoritaire complet du tick : tous les agents, les stocks,
les obstacles, les groupes, les territoires et les livres actifs, plus
`worldChanges[]` et `actions[]` pour les mutations et actions exécutées pendant
ce tick. La topologie statique (`cells[]`, terrain et dimensions) est envoyée
une fois dans `world_initialized` ; les cellules modifiées doivent être
reconstruites à partir de `worldChanges[]` et des obstacles complets du snapshot.
Les événements `decision_made`, `action_completed` et `world_delta` restent
émis séparément pour compatibilité/diagnostic, mais les consommateurs qui
mettent à jour le monde doivent traiter le snapshot comme source de vérité et
éviter d'appliquer deux fois ses mutations.

Transport : WebSocket local, **trames texte UTF-8 contenant du JSON** (`camelCase`).
SYNE envoie `WebSocketMessageType.Text`, jamais une trame binaire. Deux types de
messages (Monographie §5.4.1) :

`runId` dans les snapshots est l'identité de contenu consommée par ECHOS. Elle
est opaque et stable pendant le run. Depuis la **calibration D1 (contrat 0.2.1)**,
les runs pilotés utilisent le **format canonique `run-<seed>-<12hex>`** : le seed
reste lisible dans l'identifiant (repli de dérivation ECHOS sur les flux ≤ 0.2.0)
et le suffixe hexadécimal garantit l'unicité entre deux runs de même seed (le
format `run-<seed>` collisionnait les runs successifs côté stockage ECHOS).
La réponse HTTP à `start`/`status` expose ce même identifiant pour permettre au
client de corréler le pilotage et le flux.

> **Implémentation actuelle (SYNE-080 — émetteur d'origine ; contrat courant 0.4.0)** : émetteur BCL (HttpListener + `AcceptWebSocketAsync`,
> zéro dépendance) dans `Simulation.Console`, activé par `--observe` (port `--observe-port`, défaut 5180,
> bind `127.0.0.1`). Chaque tick émet **1 snapshot global complet + 1 `tick_summary` + 1 `decision_made` + 1
> `action_completed` par entité, + événements de communication dès qu'un message circule**,
> diffusion à **tous** les consommateurs connectés. L'émission
> n'ajoute aucun tirage PRNG (déterminisme inchangé, DETERMINISM.md §3).

> **Limite déclarée — flux *best-effort* (S-30/D-19, BL-23).** La diffusion WebSocket
> est best-effort : `ObservabilityTickEmitter.SafeBroadcastAsync` borne l'envoi dans le
> temps (`SinkTimeout`), n'attend jamais un client et ne propage jamais d'exception ; un
> client lent, fermé ou mort **fait perdre la trame**, sans rejeu ni retransmission
> (`ObservabilityServer` : « diffusion fiable-en-fonction-du-mieux (V0.1) », envoi borné à
> 2 s par client). Ce flux ne doit donc **jamais** être la source unique de preuve d'un fait :
> une trame manquante n'est pas la preuve d'une absence, et les trames perdues ne sont pas
> reconstituables depuis le flux. L'**archive complète** est l'export batch
> `stream.jsonl` (`BatchStreamFile`, `--export-stream`), qui n'est **jamais** best-effort
> (un export non satisfait lève une `IOException`, il ne produit pas de fichier tronqué).
> ECHOS ingère les deux voies et porte les trous (`missing_ticks`, `completeness`) et la
> provenance par métrique. Non-intrusion : la diffusion n'altère pas la trajectoire
> (`ObservabilityNonIntrusionTests`).

### 2.1 `snapshot` — WorldSnapshot

| Champ | Type | Description |
| :-- | :-- | :-- |
| `version` | string | Version du contrat (SemVer) |
| `engineVersion` | string | Version du moteur (DETERMINISM.md §3.6.2) — identifie les règles du run |
| `runId` | string | Identifiant du run (format canonique piloté : `run-<seed>-<12hex>`) |
| `seed` | uint | **0.2.1 (additif, rétro-compatible)** — seed effectif du run. ECHOS n'a plus à dériver le seed du `runId` (dérivation qui perdait le seed des runs pilotés et invalidait `same_seed` dans `/api/compare`) |
| `tick` | uint | Numéro de tick courant |
| `simulatedTimeMinutes` | uint | Temps simulé (minutes, **plancher entier** — historique ECHOS stocké en `INTEGER`, inchangé) |
| `simulatedTimeSeconds` | uint | **0.4.0 (additif, ADR-017)** — temps simulé en secondes : `tick × simulatedSecondsPerTick` (60 par défaut ⇒ `minutes × 60`) |
| `aliveCount` | uint | Entités vivantes |
| `agents[]` | array | État complet exposé de chaque entité (position, besoins, intention, action exécutée, traits, croyances, objectifs, confiance, mémoire) — **0.3.0 (additif, sous drapeaux)** : `agents[].inventory` (quantités par type de ressource, D8) et `agents[].commitments` (engagements actifs/résolus, D5) sont émis **seulement** quand `agents.actions.inventory.enabled` / `agents.actions.commitments.enabled` sont actifs ; sortie bit-à-bit identique sinon (rétro-compatible à la lecture) |
| `resources[]` | array | Stocks globaux `{type, quantity}` — 4 types depuis **SYNE ph7c** (food, water, wood, **mineral**) (DATA_MODEL §8.1), pas des stocks localisés par nœud |
| `obstacles[]` | array | Constructions/obstacles statiques `{id, x, y, radius}` — depuis **SYNE ph11d** (SYNE-071), ordre d'insertion (déterminisme) (DATA_MODEL §2) |
| `groups[]`, `territories[]`, `books[]` | arrays | État complet courant des systèmes activés. `groups[]` : `{groupId, members[], size, leaderId?, bornTick, cohesion, consensus, decision?, maxBondDistance, meanBondDistance}` ; `maxBondDistance`/`meanBondDistance` (0.5.0, additif) sont `null` quand la distance des paires liées n'a pas été mesurée — **jamais 0.0**, et `leaderId` est absent pour un groupe sans leader |
| `worldChanges[]` | array | Mutations d'obstacle de ce tick `{kind, id, x, y, radius}` ; vide si aucune |
| `actions[]` | array | Résultat d'action du tick par agent : `{agentId, action, outcome, cause, energyDelta, hungerDelta, thirstDelta, fatigueDelta, reserve?, reserveConsumed?}` ; vide seulement si aucun agent |

Exemple (format condensé) :

```json
{ "type": "snapshot", "version": "0.9.0", "engineVersion": "0.19.0", "runId": "run-12345",
  "tick": 5010, "simulatedTimeMinutes": 5010, "simulatedTimeSeconds": 300600, "aliveCount": 98, "season": "spring", "seasonIndex": 0,
  "agents": [ { "id": "1", "species": "Entité A", "position": {"x": 53.0, "y": 76.5},
                "energy": 60, "hunger": 30, "thirst": 40,
                "currentIntention": "Explore", "currentAction": "Explore" } ],
  "resources": [ { "type": "food", "quantity": 90 }, { "type": "water", "quantity": 912 },
                  { "type": "wood", "quantity": 50 }, { "type": "mineral", "quantity": 0 } ],
  "obstacles": [ { "id": "maison-1", "x": 100.0, "y": 100.0, "radius": 10.0 } ],
  "territories": [ { "id": "camp", "x": 250.0, "y": 250.0, "radius": 40.0, 
                     "members": [1, 2, 3, 4, 5] } ],
  "groups": [ { "groupId": 1, "members": [1, 2, 3], "size": 3,
                "leaderId": 1, "bornTick": 5000, "cohesion": 0.42,
                "decision": "SeekFood", "consensus": 0.80,
                "maxBondDistance": 12.5, "meanBondDistance": 8.25 } ],
  "worldChanges": [ { "kind": "added", "id": "maison-1", "x": 100, "y": 100, "radius": 10 } ],
  "actions": [ { "agentId": "1", "action": "Explore", "outcome": "executed",
                 "energyDelta": -0.5, "hungerDelta": 0, "thirstDelta": 0,
                 "fatigueDelta": 0 } ] }
```

> Le contrat `0.4.0` (ADR-017) ajoute `simulatedTimeSeconds` au snapshot (additif) :
> le temps simulé exact voyage à côté du plancher `simulatedTimeMinutes`, que les
> consommateurs historiques continuent de valider et stocker tel quel.
> Le contrat `0.2.0` ajoute les champs agrégés `worldChanges[]` et `actions[]` au snapshot (additif).
> `agents[].id` est sérialisé comme chaîne décimale par SYNE ; `currentIntention` est l'objectif
> courant et `currentAction` l'action atomique exécutée au tick. Les deux peuvent être `Idle`.
> `runId` = `run-<seed>` ;
> `engineVersion` = `0.11.0` (jalon U8 — livres, SYNE-121 : `world.book_written` / `world.book_read` +
> champ `books[]` du snapshot, **additifs** MINOR ; les ajouts précédents de saisons/territoires restent actifs). Les champs `season`/`seasonIndex`
> (SYNE-072) donnent la saison courante (nom camelCase + index 0..3, déterministe depuis le tick).
> Le champ `territories[]` (SYNE-073, présent seulement si `world.territories.enabled`) liste les
> zones « points de survie » suivies `{id, x, y, radius, members[]}` : la **présence**
> des entités délimite le territoire effectif (décision n°21) — `members[]` par identifiant
> croissant, suivi déterministe 0 PRNG (DETERMINISM.md §3).
> Les champs `obstacles[]`
> (SYNE-071, ajout **additif**, MINOR) listent les constructions/obstacles du monde au tick :
> `{id, x, y, radius}`, ordre d'insertion stable. Le champ `groups[]`
> (syne-060/061, ajout **additif**, MINOR) liste les groupes actifs au tick : `groupId`,
> `members[]`, `size`, `leaderId`, `bornTick`, `cohesion` (cohésion moyenne au dernier LOD),
> `decision`/`consensus` (dernière décision collective, `SYSTEMS_SPEC` §5).
**Retraits 0.7.0 (11 décembre 2026).** `readCount` (dans `books[]`) et `memberCount` (dans `territories[]`) ont été retirés : ils valaient `readers.Count` et `members.Count`, recalculables par le lecteur. Aucun autre champ n'a été retiré.

> **Contrat 0.5.0 (arbitrage A0-3, additif)** : `maxBondDistance` et
> `meanBondDistance` (distance maximale / moyenne des paires liées, arrondies à
> 4 décimales) sont **émis dans `groups[]`** et dans `group_formed` ; la valeur
> est `null` quand aucune position n'a permis la mesure. Le consommateur doit
> distinguer l'absence d'un zéro observé (`0.0` = paires liées confondues).

### 2.2 `event` — ExternalEvent

| Champ | Type | Description |
| :-- | :-- | :-- |
| `type` | string | Type d'événement (`decision_made`, `action_completed`, `tick_summary`, `agent_spawned`, `agent_died`, `message_sent`, `message_received`, `group_formed`, `group_dissolved`, `group_decision`, `world.construction_placed`, `world.construction_removed`, `world.season_changed`, `world.territory_membership_changed`, `world.book_written`, `world.book_read`...) |
| `tick` | uint | Tick |
| `agentId?` | string | Entité concernée |
| `targetId?` | string | Cible |
| `action?` | string | Action (le cas échéant) |
| `cause?` | string | Cause |
| `value?` | object | Valeur contextuelle (détails) |

Exemple :

```json
{ "type": "decision_made", "tick": 5010, "agentId": "a1",
  "action": "Eat", "cause": "hunger 75", "value": { "utility": 15.5 } }
```

> Événements typés du prototype : `tick_summary`, `agent_spawned`, `agent_died`, `decision_made` (ADR-004).
> **Ajout additif (SYNE-222, lot 0.6.0)** : `action`/`intention` peut valoir `SecureFood`, désir
> instrumental (aller vers une source de nourriture connue pour constituer un stock). Aucun champ
> n'est ajouté ni renommé : les clients qui ignorent cette valeur continuent de fonctionner, elle
> n'apparaît que si `agents.desires.instrumental.enabled` est vrai (faux par défaut).
> **V0.1 émet** `tick_summary` (1/tick, `value.aliveCount`) et `decision_made` (1/entité/tick,
> `value = {intention, utility, deliberated, interrupted}`, `cause = "hunger=…,thirst=…,fatigue=…"`).
> `deliberated`/`interrupted` (bool, jalon SYNE ph3) indiquent si le tick a délibéré (fréquence
> configurable, décision n°14) ou interrompu l'action par besoin critique (décision n°15).
> **`action_completed` (jalon SYNE ph4)** : 1/entité/tick — suite de l'exécution atomique
> (SYNE-040) ; `action` = action exécutée (ex. `Eat`), `value = {outcome: executed|blocked,
> energyDelta, hungerDelta, thirstDelta, fatigueDelta, reserve?, reserveConsumed?}`,
> `cause` = raison du blocage éventuel (réserve vide).
> **`message_sent`/`message_received` (jalon SYNE ph5)** : diffusés par `ObservabilityTickEmitter`
> après les boucles entités dès qu'une pulsation circule. `message_sent` : `agentId` = émetteur
> (d'origine, préservé aux relais), `targetId?` = cible nominale, `action` = `MessageType`,
> `value = {messageId, hops, confidence, payloadLength}`. `message_received` : `agentId` = récepteur
> (interception incluse), `action` = `MessageType`, `value = {messageId, hops, confidence, understood}`
> (COMMUNICATION_PROTOCOL.md §8).
> **`group_formed`/`group_dissolved`/`group_decision` (jalon SYNE ph6)** : diffusés par
> `ObservabilityTickEmitter` à chaque révision LOD (défaut 10 ticks) par `Cognition.Groups`.
> `group_formed` : `agentId` = leader émergent, `value = {groupId, size, cohesion, maxBondDistance, members[]}`
> (`maxBondDistance` = 0.5.0, additif, `null` si non mesurée).
> `group_dissolved` : `agentId` = leader sortant, `value = {groupId, lifetime, success,
> membersOut, membersIn, members[]}` (bilan de vie + turnover brut — consommé par ECHOS
> `group_dynamics`). `group_decision` : `agentId` = leader, `action` = intention majoritaire,
> `value = {groupId, decision, consensus}` (votum pondéré par la confiance au leader).
> **`agent_spawned` (jalon SYNE ph6)** : émis par `BirthSystem` à la naissance — `agentId` = enfant
> (id nouvellement alloué, dernier du run), `cause = "birth"`, `value = {childId, motherId,
> fatherId, species, x, y}` ; traits/mémoire hérités consultables via la décision `Born` (SYNE-062/063).
> **`agent_died` (jalon SYNE ph7b, SYNE-074)** : émis par `DeathSystem` quand une entité atteint
> le seuil fatal (énergie nulle, épuisement) — `agentId` = défunt, `cause = "exhaustion"`,
> `value = {cause, species}` (Monographie §6.2.10). L'appelant purge ensuite l'esprit de la
> cognition et des groupes (les groupes vides sont dissous).
> **`world.construction_placed`/`world.construction_removed` (jalon SYNE ph11d, SYNE-071)** :
> modification d'environnement **sans agentId** (événement du monde) — une construction posée
> (`PlaceConstruction`) ou retirée (`RemoveConstruction`) d'un obstacle statique. `targetId` =
> id de l'obstacle, `value = {id, x, y, radius}` (positions/rayon arrondis à 4 décimales).
> Drainés par `ObservabilityTickEmitter` au tick suivant la modification, avant l'émission du
> snapshot correspondant (chaque modification est émise **exactement une fois**).
> **`world.season_changed` (jalon U8, SYNE-072)** : basculement du cycle de saisons (cycle actif
> `world.seasons.enabled`) — événement du monde **sans agentId**, émis **au tick exact** du
> basculement, uniquement quand la saison change. `targetId` = saison courante, `value =
> {previous, current}` (clés camelCase). Déterminisme total : la saison est une fonction pure
> du tick (0 tirage PRNG, DETERMINISM.md §3).
> **`world.territory_membership_changed` (jalon U8, SYNE-073)** : bascule d'appartenance d'une
> entité à une zone de territoire (`world.territories.zones[]`, disques « points de survie »,
> décision n°21) — suivi actif seulement (`world.territories.enabled`). `agentId` = entité qui
> franchit, `targetId` = id de la zone, `value = {kind: "entered" | "left"}`. Ordre déterministe :
> par zone (ordre de pose), identifiant croissant, **sorties avant entrées** ; chaque bascule
> émise **exactement une fois** (drainées par `ObservabilityTickEmitter` au tick de la
> modification). `Entered`/`Left` = changement de l'état de présence (function pure des positions,
> `distance ≤ radius`, 0 tirage PRNG — DETERMINISM.md §3) ; centré sur les répliques, chaque
> zone rejoue la même séquence.

> **`plan_changed` et `production_engagement` (REV-46, contrat 0.8.0 — additif)** : trace brute du
> planificateur et des engagements. `plan_changed` (1/entité/tick au plus, seulement quand le plan
> change) : `agentId` = entité, `action` = étape courante, `cause` = motif de l'issue quand il y en
> a un, `value = {kind: "adopted"|"stepped"|"completed"|"replanned", key, target, stepIndex,
> stepCount, steps: [{kind, label, state: "done"|"current"|"pending"}], reason}`. Le `reason` est
> le motif **existant** de l'issue d'action (`macro_stalled`, `source_not_found`, …) — aucun second
> vocabulaire. `production_engagement` (mode couplé, 1/agent et par tick tant qu'un engagement est
> ouvert) : `agentId`, `action` = étape, `cause` = dernier motif, `value = {goal, stepIndex,
> stepCount, step, commandId, issuedTick, retryAtTick, lastReason}`. `decision_made` porte
> en plus `value.plan` (même objet que ci-dessus, ou `null` sans plan) et `agents[].commitments[]`
> porte `resolvedTick` (0 tant que l'engagement est en attente). Donnée brute seulement : aucun
> compteur, aucune moyenne.

> **`world.book_written` / `world.book_read` (SYNE-121)** : mutations émises après le snapshot correspondant. Écriture : `agentId` auteur, `targetId` livre, `value = {id, title, writtenTick, cost}`. Lecture : `agentId` lecteur, `targetId` livre, `value = {id, readBenefit}`. Le snapshot `books[]` (seulement si `world.books.enabled`) contient `{id, authorId, title, content, writtenTick, readers[]}`. Les lecteurs distincts conservent l’ordre de première lecture. Aucun effet cognitif n’est appliqué avant le futur moteur mémoire.

### 2.3 `world.events` — journal du monde (contrat 0.9.0)

Émis une fois par tick, et seulement si le tick a produit au moins un fait du monde. Charge utile :
`{ "type": "world.events", "runId", "tick", "events": [ ... ] }` (`syne/Simulation.Core/Observability/ObservabilitySerializer.cs:317`).

Chaque entrée du tableau est l'objet d'origine, avec son type et ses clés : `world_delta`, `world.season_changed`,
`world.territory_membership_changed`, `world.book_written`, `world.book_read`, `world.construction_placed`,
`world.construction_removed`, `agent_spawned`, `agent_died`, `group_formed`, `group_dissolved`, `group_decision`,
`message_sent`, `message_received`. Aucun compteur, aucun total : une entrée ne porte que ce que la trame d'origine portait.

Les traces par agent et par tick (`decision_made`, `action_completed`, `plan_changed`, `production_engagement`,
`tick_summary`) restent **hors du journal**.

## 3. Contrat de contrôle — HTTP (5181 par défaut)

États : `idle`, `worldPreparing`, `ready`, `running`, `paused`, `finished`.
`POST /api/control/prepare` prépare le monde; `GET /api/world` le restitue.
`POST /api/control/ready` accepte `{ "worldVersion": "1.1" }` (optionnel, version
courante de la description — ADR-017) et
accuse réception de la préparation; le statut expose
`worldReadyAcknowledged`. Après un `prepare` explicite, `start` exige cet accusé
et répond `409 world_not_ready` sinon. Un `start` direct conserve
l'auto-préparation historique et est implicitement prêt.
Depuis la **calibration D1** : un `start` alors que l'état est `finished`
(run arrivé à son `maxTicks`) répond **`409 run_finished`** — « run terminé —
appelez /api/control/reset avant de redémarrer » — au lieu du `world_not_ready`
générique, qui orientait le client vers `prepare` au lieu de `reset`.
Les mutations d'obstacles sont regroupées dans `world_delta` :
`{type, runId, tick, changes:[{kind:"added"|"removed",id,x,y,radius}]}`.

API REST locale de contrôle consommée par les clients (le plugin PRISM sous
Unreal appartenait à la V1, retirée le 12 décembre 2026 ; Monographie §5.4.2) :

| Méthode | Endpoint | Corps |
| :-- | :-- | :-- |
| POST | `/api/control/prepare` | `{ seed?, ticksPerSecond?, config? }` |
| GET | `/api/world` | — |
| POST | `/api/control/ready` | `{ worldVersion? }` |
| POST | `/api/control/start` | `{ seed, config }` (optionnel) |
| POST | `/api/control/pause` | — |
| POST | `/api/control/resume` | — |
| POST | `/api/control/reset` | `{ seed?, config?, maxTicks? }` |
| POST | `/api/control/speed` | `{ ticksPerSecond }` (run couplé uniquement) |
| GET | `/api/control/status` | — |

- **Cadence à chaud (REV-13)** : en run couplé (`healthOnly`), `POST
  /api/control/speed` accepte `{ "ticksPerSecond": 0..1000 }` et répond
  `{ ok, ticksPerSecond, appliesAt: "next-tick" }`. La boucle couplée relit la
  cadence à chaque tick : le réglage s'applique à la frontière suivante, sans
  interrompre le tick en cours, sans changer l'ordre des décisions ni les
  empreintes. `0` signifie « aussi vite que possible » (pas une pause); pause et
  reprise restent les commandes de l'hôte PRISM. Hors run couplé, l'endpoint
  répond `404`.
- Binding local par défaut : `127.0.0.1:5181`. Le port HTTP se configure avec
  `--serve-port`; le port WebSocket avec `--observe-port` (défauts 5181 et
  5180). Vérifier la configuration effective plutôt que supposer des ports fixes.
- État interrogé par polling (~2 s, [HÉRITÉ]).
- **Implémentation V0.1 (SYNE-113, livré avec U8)** : serveur BCL (`HttpListener`,
  zéro dépendance, ADR-002/003) dans `Simulation.Console`, activé par `--serve`
  (`--serve-port`, défaut 5181). Machine à états : `idle → running ⇋ paused → finished`.
  `start { seed?, config? }` (JSON partiel fusionné sur les défauts, même règle que
  `--config`) construit le run et répond `{ ok, action, runId, state, tick, aliveCount, seed }` ;
  `pause`/`resume` gèlent/reprennent l'avancement des ticks ; `reset { seed?, config?, maxTicks? }`
  reconstruit un run sur le même modèle que `start` — la surcouche `config` (JSON partiel,
  même règle) construit le nouveau monde et son absence applique le profil de référence ;
  le `runId` du nouveau run est généré (il n'est pas utilisé pour restaurer — la reprise
  depuis le dernier `tick_states` reste le contrat de persistance §4 via
  `SqlitePersistenceStore`). `GET /api/control/status` expose
  `{ state, runId, tick, aliveCount, seed, maxTicks, worldPrepared, worldVersion,
  worldReadyAcknowledged, ticksPerSecond, simulatedSecondsPerTick }` (polling ECHOS) —
  `ticksPerSecond` et `simulatedSecondsPerTick` sont `null` tant qu'aucun monde
  n'est préparé puis valent la valeur du monde préparé (`simulatedSecondsPerTick`
  additif ADR-017, contrat 0.4.0).
  Ce contrat est **non intrusif** (SYNE-081, DETERMINISM.md §3) : aucune commande ne
  retire de tirage au PRNG ni ne change la trajectoire (vérifié par test — run piloté
  == run ininterrompu, état bit-à-bit). Consommé tel quel par le `ControlClient` ECHOS
  (`../../echos/echos/ingestion/control_client.py`) — testé en interop réel.

## 4. Contrat de persistance

Le schéma SQLite (Annexe G) sert de **contrat de persistance** — voir `PERSISTENCE.md`. Les tables `events_log` et `decision_traces` alimentent l'analyse ECHOS (voir `LOGGING_INSTRUMENTATION.md` ECHOS).

## 5. Compatibilité ascendante

- Ajout de champs = compatible (`MINOR`).
- Suppression/renommage/redéfinition de sens = **breaking** (`MAJOR`).
- Le champ `version` du snapshot permet aux consommateurs de détecter les changements.

---

## Points restés ouverts dans ce document
- Extension du `WorldSnapshot` : **clos de fait (constaté le 30/09/2026)** — le snapshot V0.1 expose agents, stocks, obstacles, groupes, territoires et livres actifs plus `worldChanges[]`/`actions[]` (cf. §2) ; les croyances/goals/relations ne sont **pas** exposées dans le snapshot (conformité à l'observabilité partielle §6.11) et transitent par les traces de décision et le contexte ECHOS. Toute extension future suit la règle MINOR/BREAKING ci-dessus.
- Nomenclature des types d'`ExternalEvent` : **clos de fait (constaté le 30/09/2026)** — la nomenclature est fixée par le code (`ExternalEvent.cs`) et verrouillée par `ObservabilitySensorTests` (capteurs `message_sent`/`received`, `agent_died`, `agent_spawned`, `action_completed`) ; les événements `world.season_changed`, `world.territory_membership_changed` et `world.construction_placed/removed` sont documentés en §2. Toute extension suit la règle MINOR/BREAKING ci-dessus.
- Multi-consommateur : **tranché en V0.1** — diffusion à tous les clients connectés (pas de règle single-consumer).
