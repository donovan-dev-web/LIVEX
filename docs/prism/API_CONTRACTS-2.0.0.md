# API_CONTRACTS 2.0.0 — Contrat SYNE↔PRISM

**Composant** : PRISM (contrat avec SYNE, lecture ECHOS)
**Version de contrat** : `2.0.0` — **non en vigueur** (voir §15)
**Statut** : [PRÉ-RELEASE — TEXTE NORMATIF PROPOSÉ, IMPLÉMENTATION EN ATTENTE]
**Date** : 10 décembre 2026
**Remplace** : contrat `1.0.0` du 4 novembre 2026, **gelé et non modifié** ; la `1.0.0` reste la version en vigueur jusqu'à la clôture de REV-39
**Dépend de** : [ADR-008](adr/ADR-008-contrat-syne-prism-macro-actions.md), [ADR-011](adr/ADR-011-modele-25d.md), [ADR-012](adr/ADR-012-transport.md), [REV-01 — décisions du 10 décembre 2026](../reviews/REV-01-CONTRAT-TICK-2026-12-10.md)
**Périmètre de monde** : 2,5D par colonnes (ADR-011), accepté ; aucune promesse de topologie 3D

---

## 1. Objet et autorité de ce document

Ce document est une **proposition** de contrat du tick entre SYNE (cognition) et PRISM (monde
physique). Il **n'est pas en vigueur** : le contrat gelé `1.0.0` reste la référence de
compatibilité du fil, et les conditions de mise en vigueur sont au §15. Le texte est autonome
pour la lecture : un lecteur n'a pas besoin de la `1.0.0` pour le comprendre.

Il reprend les décisions du propriétaire du 10 décembre 2026 (D1 à D11) et décrit l'état
**exigé** en `2.0.0`. Quand l'état exigé n'est pas encore celui du code, la mention
« **exigé, non implémenté** » le dit explicitement, avec le correctif qui le portera.

Règle de lecture :

| Situation | Ce qui s'applique |
| :-- | :-- |
| Aujourd'hui, branche `review/projet-v2` | contrat `1.0.0` (`API_CONTRACTS.md`) pour la compatibilité du fil |
| Après clôture de REV-39 | ce document, `2.0.0`, pour la sémantique **et** la compatibilité |
| Entre les deux | la `1.0.0` gouverne le fil ; ce document gouverne la cible et les tests à écrire |

---

## 2. Principes et familles de messages

| Famille | Sens | Rôle |
| :-- | :-- | :-- |
| **Commandes** | SYNE → PRISM | intentions des agents, idempotentes |
| **Observations** | PRISM → SYNE | ce que chaque agent perçoit |
| **Événements** | PRISM → SYNE | résultats, échecs, effets, calendrier |
| **Flux de lecture** | PRISM → ECHOS, viewer | instantanés, deltas, métriques, empreintes |

Règles générales, inchangées depuis `1.0.0` :

- JSON `camelCase` ; `protocolVersion` et `tick` dans chaque message ; une version majeure
  inconnue est refusée (`protocol_unsupported`), HTTP `400` et erreur WebSocket.
- Identifiants stables pendant un run ; un `commandId` rejoué renvoie le résultat stocké sans
  réexécuter.
- Un échec est toujours motivé par un code stable.
- Les champs inconnus sont ignorés ; un champ facultatif absent signifie « non mesuré »,
  jamais `0`.
- Aucun message ne transporte un besoin, un plan, une utilité, un message social ou une
  appartenance de groupe.

Transport (ADR-012) : contrôle HTTP local, données et lecture en WebSocket JSON, appel direct
`IWorldHost` pour les campagnes embarquées. Aucun codec binaire n'est ajouté sans mesure.

---

## 3. Le tick

### 3.1 Causalité

À un tick `t`, SYNE lit les observations et événements de `t − 1`, délibère, puis émet les
commandes de `t`. PRISM applique ces commandes pendant `t` et produit les observations de `t`.
Une action décidée sur une perception a donc toujours **au moins un tick de latence**. C'est
une garantie, pas un réglage.

### 3.2 Cycle externe

| # | Étape | Autorité | Lit | Écrit |
| :-- | :-- | :-- | :-- | :-- |
| T1 | Ouverture du tick | SYNE | observations et événements `t−1` | — |
| T2 | Délibération | SYNE | besoins, croyances, plans, groupes, messages | décisions, plans, besoins |
| T3 | Traduction en commandes | SYNE | décisions, catalogue, inventaire observé | `TickRequest.commands` |
| T4 | Tick physique | PRISM | `TickRequest(t)` | monde, observations et événements `t` |
| T5 | Application | SYNE | observations et événements `t` | miroir, croyances, mémoire, besoins, groupes |
| T6 | Lecture | ECHOS, viewer | flux de lecture | base ECHOS |

Séquence de préparation, `2.0.0` normative :

```text
Prepare(config, seed, contentHash)
 → world_ready(worldVersion, worldChecksum, spawnSites[], calendar, params)
 → Start(maxTicks)
 → tick 0 : Incarner(agent…) pour la population initiale
 → [ tick t ← TickRequest ; TickResult ]*
```

`Start` précède l'incarnation : le host tourne déjà quand la population initiale est incarnée
au tick 0. C'est l'ordre observé, et il devient normatif ici.

### 3.3 Les douze phases PRISM

Une phase, un handler, dans cet ordre exact, sous un verrou unique. Les ticks sont consécutifs
(`lastCompletedTick + 1`).

| # | Phase | Autorité | Ce qu'elle fait | Sortie publique |
| :-- | :-- | :-- | :-- | :-- |
| P1 | Réception et idempotence | PRISM | contrôle de version, de forme, de `commandId` | — |
| P2 | Cycle de vie physique | PRISM | avance les ordres de déplacement d'un pas ; décroissance de fraîcheur | `action_completed`, `action_failed`, `item_spoiled` |
| P3 | Ordre canonique | PRISM | trie les commandes par `(agentId, commandId, kind)` ; aucune résolution de conflit | — |
| P4 | Démarrage et annulation | PRISM | résout les actions différées échues, puis exécute les commandes (y compris `Incarner`, `Retirer`) | `action_started`, `action_completed`, `action_failed` |
| P5 | Avancement des macro-actions | PRISM | avance les machines à états, peut programmer des commandes de macro | `macro_step_deferred` |
| P6 | Application des écritures | PRISM | applique la file d'écritures **dans l'ordre d'insertion** | — |
| P7 | Mises à jour programmées | PRISM | roue temporelle (cultures), perturbations du pack dans l'ordre `(tick, id)` | `crop_ripe`, `crop_withered`, `perturbation_applied` |
| P8 | Mises à jour aléatoires | PRISM | `randomTicksPerRegionPerTick` colonnes par région, puis propagation d'herbe | — |
| P9 | Usure, péremption, chantiers | PRISM | péremption des conteneurs, avancement et intégrité des structures | `item_spoiled` |
| P10 | Calendrier | PRISM | jour et saison | `day_changed`, `season_changed` |
| P11 | Perception | PRISM | une observation par agent : `changes` et `self` | observations |
| P12 | Sortie du host (hors phases) | PRISM | réponse sérialisée, empreintes, flux de lecture ; le handler de phase est vide | `TickResult`, `checksum`, `metrics` |

Deux précisions normatives :

- `Incarner` et `Retirer` sont des commandes : elles s'exécutent en **P4**, pas en P2.
- `P12` n'est pas une phase de simulation. Le contrat la nomme « sortie du host, hors phases »
  pour qu'aucun lecteur ne croie qu'un handler y calcule l'état. C'est une correction de
  texte (D7), sans changement de comportement.

Mises à jour aléatoires (D8, état constaté le 2026-12-10) : la capacité est **exigée et en
place**. La phase est active seulement si le profil déclare `updates.enabled`, un **entier 0 ou
1** ; toute autre valeur est refusée. Trois refus stables la rendent visible : `updates.required`
au démarrage quand le groupe `updates` est absent, avec un message qui nomme `params.json` et la
clé ; `updates.parameter_missing` au démarrage quand la capacité est active (`enabled: 1` ou
absent) sans `updates.randomTicksPerRegionPerTick` ; et `updates.materials_missing` à la
compilation quand `enabled: 1` est déclaré sans les matériaux `grass` et `dirt`. Une capacité
inactive ne doit jamais l'être en silence.

Le drapeau **absent** (dans un groupe `updates` présent) vaut 1. Depuis REV-39 (10 décembre 2026), les huit packs déclarent
explicitement `updates.enabled: 1` et la clé `updates.randomTicksPerRegionPerTick` : leur
`contentHash` change, aucune trajectoire ne change.

Ordre par identifiant (texte corrigé le 2026-12-10, REV-03 R2) : P3 trie les commandes par
`(agentId, commandId, kind)`. Quand deux commandes visent la même ressource, l'agent de plus
petit identifiant est donc servi d'abord. C'est un **biais d'identifiant connu et assumé** pour
la `2.0.0` : l'ordre est déterministe, il n'est pas équitable. Les protocoles E1 à E7 doivent
donc **randomiser l'ordre d'incarnation et l'attribution des identifiants**, et consigner la
graine de ce tirage en provenance ; sans cela, un écart entre deux bras peut venir de
l'identifiant et non du mécanisme étudié.

**Distribution observée de ce biais (mesurée le 18 décembre 2026, REV-03 R2).** Protocole : test
dédié `ArbitrationIdentifierBiasTests.IdentifierBiasDistributionOnBlockAndStationConflicts`
(`prism/Prism.Host.Tests`), graine `20261218`, 1 000 conflits à deux agents par cible, phase
d'arbitrage réelle et systèmes réels `BlockActionSystem.Mine` (bloc) et `CraftingSystem.Craft`
(station) ; l'attribution des identifiants 1 et 2 aux deux positions et l'ordre d'arrivée des
commandes sont tirés au hasard à chaque essai. Résultat : sur 1 000 conflits de bloc et 1 000
conflits de station, l'agent d'identifiant 1 gagne **2 000 / 2 000 (100 %)** et l'agent
d'identifiant 2 gagne **0 / 2 000 (0 %)**, ni la position ni l'ordre d'arrivée ne changeant
l'issue. Le biais est donc total en faveur du plus petit identifiant ; la randomisation des
identifiants en protocole reste la règle pour E1 à E7.

### 3.4 Ordre SYNE d'un tick

| # | Sous-phase | Autorité | Écrit |
| :-- | :-- | :-- | :-- |
| S1 | Besoins | SYNE | besoins |
| S2 | Préférence de groupe | SYNE | — |
| S3 | Délibération par agent (ordre des identifiants) | SYNE | décisions, plans |
| S4 | Décroissance des croyances, de la mémoire spatiale et de la confiance, **une seule fois** | SYNE | croyances, mémoire, confiance |
| S5 | Communication : émission, messages, réception, engagements | SYNE | messages, croyances reçues |
| S6 | Groupes, si `tick % reviewIntervalTicks == 0` | SYNE | groupes, liens, décisions collectives |
| S7 | Traduction et envoi des commandes | SYNE | `TickRequest` |

**Exigé, non implémenté** (C1) : le code applique aujourd'hui la décroissance en S4 **et** de
nouveau dans les systèmes sociaux. La `2.0.0` exige une seule décroissance par tick. C'est un
défaut, pas une variante.

---

## 4. États possédés

| État | Propriétaire | Persistance |
| :-- | :-- | :-- |
| Colonnes, surcharges de blocs, régions | PRISM | checkpoint PRISM |
| Agents : position, profil de corps, ordre de déplacement, inventaire | PRISM | checkpoint PRISM |
| Objets au sol, conteneurs, péremption | PRISM | checkpoint PRISM |
| Stations, maîtrises | PRISM | checkpoint PRISM |
| Chantiers, structures, intégrité, effets, ACL | PRISM | checkpoint PRISM |
| Roue temporelle, calendrier, perturbations | PRISM | checkpoint PRISM |
| Ledger de matière | PRISM | checkpoint PRISM |
| Fenêtre d'idempotence, actions différées, macro-actions | PRISM | checkpoint PRISM |
| Flux de hasard nommés | PRISM | dérivés de `runSeed` |
| Besoins, croyances, mémoire spatiale, confiance, plans, décisions | SYNE | snapshot SYNE |
| Groupes, liens, décisions collectives | SYNE | snapshot SYNE |
| Messages, engagements, offres et acceptations | SYNE | snapshot SYNE |
| Mémoire des refus durables | SYNE | **non persistée** ; reconstruite vide |
| Miroir observé (positions, inventaires) | SYNE | reconstruit par les observations |

---

## 5. Frontière d'autorité

> **SYNE décide, PRISM exécute et constate.** Aucune autorité n'écrit un état qu'elle ne
> possède pas.

| Sujet | Décision `2.0.0` | Règle |
| :-- | :-- | :-- |
| Communication | D1, option A | SYNE seul propriétaire ; PRISM n'apprend aucune notion sociale. L'observabilité des messages passe par le contrat d'observabilité SYNE, jamais par le monde |
| Croyances | D2, option A | PRISM donne les faits, SYNE garde les croyances ; une observation met à jour, ne remplace pas. Un agent peut croire faux |
| Groupes et ACL | D3, option B | seuls les droits **par agent** sont applicables. Une ACL de groupe est stockée et **inerte** (l'hôte envoie `groupMembership: null`) |
| Population | D4, option C | population **fixe** et **déclarée** pendant le run couplé. Les naissances et la mortalité appartiennent à la phase traditions |
| Position, corps, mouvement | PRISM | SYNE ne déplace jamais une entité |
| Inventaire, conteneurs | PRISM | l'inventaire observé n'est jamais autoritaire |
| Blocs, terrain, ressources | PRISM | aucun scan global côté SYNE ; l'acquisition passe par un indice de croyance |
| Chantiers, structures | PRISM possède l'état | SYNE décide quoi bâtir, PRISM applique les droits |
| Recettes, stations | PRISM possède l'exécution | SYNE ne choisit jamais à la place de PRISM |
| Croissance, péremption, calendrier | PRISM | SYNE ne calcule aucune date de maturité |
| Mesures d'analyse | ECHOS | lecture seule |

Invariants :

1. une seule autorité écrit un état donné ;
2. aucun message du contrat ne transporte un besoin, un plan, une utilité ou un fait social ;
3. un refus est toujours motivé ; SYNE n'invente jamais un état physique ;
4. une information reçue au tick `t` ne change une décision qu'au tick `t+1` ou plus tard ;
5. aucun état physique n'est créé ou détruit sans commande, sauf par une règle du monde
   déclarée par le pack (perturbation, péremption, croissance).

---

## 6. Commandes

Toutes portent `{protocolVersion, tick, commandId, agentId, kind, payload}`. Le vocabulaire
canonique compte **22 kinds** (C4) :

```text
Incarner, Retirer, Aller, Miner, Labourer, Recolter, Poser, Fabriquer,
FabriquerMacro, Planter, Consommer, Transferer, Echanger, Prendre, Deposer,
DefinirAccesConteneur, DemarrerChantier, Contribuer, DefinirAcces,
ObtenirObjet, Cultiver, Annuler
```

SYNE n'en émet aujourd'hui que sept : `Incarner`, `Aller`, `Consommer`, `ObtenirObjet`,
`FabriquerMacro`, `Poser`, `Echanger`. Les autres sont implémentées côté host, sans producteur
cognitif ; la `2.0.0` ne crée pas ces producteurs.

### 6.1 Sémantique de `Aller` (D6)

**Exigé par la `2.0.0`, non implémenté.**

| Moment | Événement |
| :-- | :-- |
| réception et acceptation du chemin | `action_started`, `result{agentId, target, stepCount, accepted:true}` |
| arrivée | `action_completed`, `result{completed:true}` |
| interruption | `action_failed`, `reason:"path_interrupted"` |

Une commande `Aller` produit donc **un seul `action_completed`**, à l'arrivée. Aujourd'hui le
host en émet deux (un `action_completed` au dispatch, un second à l'arrivée), ce qui fausse
tout comptage et tout calcul d'empreinte fondé sur les événements.

Premier pas : un `Aller` reçu en P4 ne produit son premier pas qu'en P2 du tick suivant.

### 6.2 Incarnation (C2)

**Exigé par la `2.0.0`, non implémenté.**

`Incarner` porte obligatoirement un profil de corps dès la population initiale :

```json
{ "position": { "x": 128, "y": 96, "z": 0 },
  "profile": { "speedPermille": 1000, "carrySlots": 24 } }
```

`speedPermille` dérive du trait `speed` de SYNE, ∈ [0,5 ; 1,5] → [500 ; 1500]. Sans profil, le
corps prend les valeurs par défaut de PRISM et le trait SYNE n'a aucun effet, ce qui rend deux
agents différents identiques dans le monde.

### 6.3 Autres commandes

Les paramètres, durées et codes d'échec de `Miner`, `Poser`, `Fabriquer`, `Labourer`,
`Planter`, `Recolter`, `Prendre`, `Deposer`, `Consommer`, `Transferer`, `Echanger`,
`DemarrerChantier`, `Contribuer`, `DefinirAcces`, `DefinirAccesConteneur`, `Annuler` et des
macro-actions `ObtenirObjet`, `FabriquerMacro`, `Cultiver` sont ceux de la `1.0.0` (§3), sans
changement de vocabulaire ni de payload. Les ACL `kind:"group"` restent acceptées à la saisie
et restent **inertes**.

Un agent qui exécute une action à durée reste occupé jusqu'à son échéance (`agent_busy`). Une
action à effet différé est résolue à `busyUntilTick` ; `Annuler` la retire et libère l'agent
sans effet.

Le dispatch garde **au plus une action différée par agent**, indexée par `agentId` (texte
corrigé le 2026-12-10, REV-03 R5). Si une nouvelle commande différée du même agent est
programmée alors qu'une action attend, la nouvelle **remplace** l'ancienne dans cet
emplacement : l'ancienne n'est jamais résolue, et son `action_completed` ou `action_failed`
n'arrive jamais. Le remplacement est compté et publié (`prism_overwritten_pending_actions_total`
dans `/metrics`). En pratique, le refus `agent_busy` intervient d'abord pour les kinds à durée
(`Miner`, `Fabriquer`, `Labourer`, `Planter`, `Recolter`), donc le remplacement reste rare ; il
n'est pas une garantie d'ordre.

---

## 7. Observations

| Niveau | Contenu | Rayon de départ |
| :-- | :-- | :-- |
| Proche | blocs, objets au sol, agents, structures, chantiers, avec détail | 16 blocs |
| Moyen | résumé par région : masque de tags, présence de structures | 3 régions |
| Lointain | rien : l'agent s'appuie sur sa mémoire spatiale | — |

Chaque observation porte `{protocolVersion, tick, agentId, changes, self}` :

- `changes` : diff apparu / modifié / disparu, plafonné par `maxObservedPerAgent` ;
- `self` : position en **milli-blocs** (`x`, `y`, `z`), inventaire observé, statut d'abri (`sheltered`, `shelterSiteId`,
  `fatigueRecoveryBonusPermille`), `onPath`, `night`, et `masteries` en `[{category, permille}]` — ces trois dernières closes
  depuis la `1.1.0` (PRISM-145).

Ne sont pas publiés : l'outil en main et l'appartenance de groupe. Un client ne doit pas les attendre. L'outil en main reste
non publié en `2.0.0` : le noyau n'a pas d'état « outil tenu », il choisit le meilleur outil porté au moment de l'action ;
publier cette clé demande une règle de choix, donc une décision de contrat et non un raccordement.

---

## 8. Événements

Chaque événement porte `{protocolVersion, tick, eventId, kind, agentId?, payload}`.

| Événement | Contenu |
| :-- | :-- |
| `action_started` | `commandId`, début d'une action à effet différé |
| `action_completed` | `commandId`, résultat (objets obtenus, bloc modifié) |
| `action_failed` | `commandId`, `reason`, `detail` |
| `item_consumed` | source (objet ou matériau), effets de besoins à appliquer par SYNE |
| `item_spoiled` | `itemTypeId`, `quantity` |
| `crop_ripe` | parcelle, position |
| `crop_withered` | parcelle, position |
| `day_changed` / `season_changed` | jour, saison |
| `macro_step_deferred` | `commandId`, étape en attente de résolution |
| `perturbation_applied` | tick, identifiant, aire, matériau |

Code d'échec ajouté le 11 décembre 2026 (REV-43) — **MINOR**, par la règle du §14 :

- `macro_stalled` — une macro-actions (`ObtenirObjet`, `FabriquerMacro`, `Cultiver`) a duré
  plus de 300 ticks sans aboutir ; elle est retirée et l'échec est motivé. Avant ce correctif,
  la macro disparaissait sans événement : mesuré le 11 décembre 2026, 24 macros de pierre sur
  26 n'avaient ni succès ni refus à 500 ticks, et rien ne le disait. La borne est un constat
  daté (3,7 × la macro productive la plus longue mesurée, 81 ticks), pas une garantie : un
  profil dont l'indice dépasserait 8 blocs la dépasserait. Détail :
  [REV-43](../reviews/REV-43-ETUDE-MACRO-ABANDON-2026-12-11.md).

**Réservés, non promis** (D9) : `action_interrupted`, `block_changed_nearby`, `site_progress`,
`structure_completed`, `structure_damaged`, `agent_status_changed`. Aucun host `1.0.0` ne les
émet ; la `2.0.0` ne les promet pas. Un consommateur ne doit jamais fonder une replanification
sur eux.

Conflits : l'ordre canonique `(agentId, commandId, kind)` tranche avant tout arbitrage. Le
perdant échoue pour sa propre raison ; `blocked_by_other` et `target_gone` ne sont **pas**
émis, parce qu'aucun arbitrage équitable n'est branché. L'arbitrage équitable est l'objet de
REV-03 et d'une version ultérieure.

`station_busy` **est** émis, et ce n'est pas un code d'arbitrage (texte corrigé le 2026-12-10,
REV-03 R4). Quand une recette exige une station, la première `Fabriquer` réserve la station
pour la durée de l'action ; toute autre `Fabriquer` sur la même station, jusqu'à l'échéance de
la réservation, échoue avec `station_busy`. C'est une exclusion réelle par station, pas une
promesse d'équité entre agents.

---

## 9. Communication

- Portée : **50 blocs** (D11), distance horizontale, positions du tick `t−1`. La `1.0.0` écrite
  dit 50 ; le code applique 55 par défaut. La `2.0.0` tranche pour 50 : le contrat fait
  autorité, et une portée courte garde l'information locale. **Exigé, non implémenté** (C3).
- **Contact** (défini le 2026-12-10) : le contact entre deux agents se mesure dans le **rayon de
  perception**, jamais par le partage de case. Le partage d'une case n'est ni nécessaire ni
  suffisant pour échanger.
- Aucun message ne traverse le contrat. PRISM ne connaît ni émetteur, ni destinataire, ni
  contenu.
- Un message reçu au tick `t` peut modifier une croyance au tick `t` et une décision au tick
  `t+1` au plus tôt.

---

## 10. Population

Pendant toute la durée d'un run couplé `2.0.0` :

1. la population est **fixe** : elle est créée par les `Incarner` du tick 0 et ne change plus ;
2. le run **déclare** cette fixité dans ses métadonnées ; un rapport qui ne le dit pas est
   incomplet ;
3. SYNE ne crée ni ne retire d'entité : `StepCoupled` ne gère pas la population ;
4. aucun profil ne doit laisser croire à une démographie active.

Occupation d'une case (règle écrite le 2026-12-10, REV-03 R6) : deux agents peuvent partager une
case — c'est voulu (Q-08, ADR-010) — et l'occupation exclusive existe seulement pour les blocs
(`agent_in_cell` à la pose) et pour les stations de fabrication (`station_busy` jusqu'à l'échéance
de la réservation), jamais pour le déplacement ; le contact, lui, se mesure dans le rayon de
perception (§9) ; aucun recalage d'empreinte n'est attaché à ce point.

Cadre réservé à la phase traditions (D4, option A, non implémentée) : SYNE décide naissance et
mort, PRISM valide et exécute `Incarner`/`Retirer` ; identifiant monotone jamais réutilisé ;
position prise parmi les sites d'apparition déclarés par PRISM ; budget de population vérifié
au démarrage ; un dépassement est un refus motivé. La transmission intergénérationnelle
(REV-17) ne peut pas être spécifiée avant ce cadre.

---

## 11. Exemples de tick

### 11.1 Tick 0 — préparation et incarnation

```text
Prepare(config, seed, contentHash) → world_ready(...)
Start(maxTicks)

SYNE decide(0) : aucune observation → Incarner a:1 {x:128,y:96,z:0, profile{speedPermille:1000}},
                                      Incarner a:2 {x:129,y:96,z:0, profile{speedPermille:900}}

PRISM P1 : commandes valides, commandId uniques
      P4 : Incarner ×2 → action_completed ×2
      P11 : observations de 1 et 2 (self.position, inventaire vide)
      P12 : TickResult(0, 2 observations, 2 événements)
```

### 11.2 Tick 1 — premier ordre de déplacement

```text
SYNE decide(1) : agent 1 a soif → Aller{target:{x:140,y:96,z:0}}

PRISM P2 : aucun ordre pour l'agent 1 (le tick commence)
      P3 : ordre canonique
      P4 : Aller accepté → action_started{stepCount:12}
      P11 : self.position de 1 = case de départ
```

### 11.3 Tick 13 — arrivée, puis consommation

```text
PRISM P2 : dernier pas → position {x:140,y:96,z:0} → action_completed{completed:true}

SYNE decide(14) : agent 1 porte un objet comestible → Consommer{item:12}

PRISM P4 : consumption → action_completed ; item_consumed{source:"item", item:12, effects{...}}
      P11 : inventaire de 1 sans l'objet 12

SYNE : besoin de faim réduit par l'effet de l'événement, pas par une valeur calculée localement
```

---

## 12. Changements depuis `1.0.0`

Deux natures, à ne pas confondre :

- **lignes 1 à 9** : corrections de texte, **déjà appliquées** au document `1.0.0` le
  10 décembre 2026, sans aucun changement du fil ; la `2.0.0` les rend normatives ;
- **lignes 10 à 15** : changements de comportement, **encore à implémenter** ; ils recalent
  les empreintes dans la passe unique REV-39.

| # | `1.0.0` | `2.0.0` | Motif | Décision |
| :-- | :-- | :-- | :-- | :-- |
| 1 | phase 12 « Sortie » dans les phases | « sortie du host, hors phases » | le handler est vide ; la sortie est faite après la boucle | D7 |
| 2 | six événements promis | six événements réservés, non promis | jamais émis ; une promesse fausse trompe le consommateur | D9 |
| 3 | quatre événements émis non listés | listés | le texte doit décrire le fil | D9 |
| 4 | 21 kinds annoncés | 22 kinds | `Annuler` était déjà dans le schéma | C4 |
| 5 | ACL de groupe présentées comme applicables | ACL de groupe stockées et inertes ; droits par agent seulement | l'hôte envoie `groupMembership: null` | D3 |
| 6 | arbitrage « déterministe mais équitable » | « déterministe, sans équité », ordre `(agentId, commandId, kind)` | l'arbitre équitable n'est pas branché | D5 |
| 7 | conflits avec `blocked_by_other` / `target_gone` | pas émis ; la commande perdante échoue pour sa raison | aucun arbitrage branché | D5 |
| 8 | `Incarner` puis `Start` (texte d'origine) | `Start` puis `Incarner` au tick 0 | ordre réel du runner | constat |
| 9 | écritures « par priorité » | ordre d'insertion de la file | comportement réel | constat |
| 10 | `Aller` : une complétion à l'arrivée (texte) / deux en pratique | `action_started`, puis une seule `action_completed` | deux complétions faussent les comptages | D6 |
| 11 | profil de corps facultatif à l'incarnation | obligatoire, `speedPermille` dérivé du trait SYNE | sans lui, le trait n'a aucun effet | C2 |
| 12 | portée 50 au texte, 55 en défaut | 50 blocs, code aligné | le contrat fait autorité, information locale | D11 |
| 13 | population non déclarée | population fixe déclarée | une fixité tacite fausse les interprétations | D4 |
| 14 | décroissance unique implicite | une seule décroissance par tick | le code en applique deux | C1 |
| 15 | `updates` silencieusement inactif | `updates.enabled` obligatoire, refus au démarrage | une capacité muette est un piège | D8 |

---

### Corrections de texte du 2026-12-10 (REV-03 §11)

Quatre phrases réécrites dans ce document, sans code, sans test, sans empreinte :

- `station_busy` décrit ce que le code fait — une exclusion de station jusqu'à l'échéance d'une
  réservation — au lieu de le ranger parmi les codes jamais émis (§8).
- L'ordre par identifiant est écrit comme un **biais connu**, avec l'obligation pour E1 à E7 de
  randomiser incarnation et identifiants (§3.3).
- « Une case par agent » est remplacée par la règle réelle : le déplacement partage la case, seuls
  les blocs et les stations excluent (décision du 10 décembre 2026, §10).
- Le **contact** est défini dans le rayon de perception, jamais par le partage de case : le partage
  d'une case n'est ni nécessaire ni suffisant pour échanger (§9).
- « Une action différée par agent » décrit le remplacement réel et son compteur (§6.3).
- Les mises à jour aléatoires ne sont plus « non implémentées » : `updates.enabled` entier 0/1,
  refus `updates.required` au démarrage, refus `updates.materials_missing` à la compilation ;
  drapeau absent = 1, huit packs et renommage de clé en REV-39 (§3.3).

`CONTENT_SPEC.md` n'est pas touché : aucune de ces quatre phrases ne s'y trouve.

---

## 13. Ce qui change dans une empreinte

Une empreinte dorée ne bouge que si le comportement, le flux de commandes ou le flux
d'événements change. Liste **exacte** des changements de la passe unique REV-39, appliquée le
10 décembre 2026 :

| Correctif | Effet sur la trajectoire | Premier effet attendu |
| :-- | :-- | :-- |
| C1 — une seule décroissance | croyances, mémoire spatiale et confiance évoluent moins vite ; les groupes se forment et se dissolvent différemment | dès le premier tick cognitif, via la confiance et la décision de groupe |
| C2 — profil de corps transmis | budgets de déplacement différents ; les positions divergent | au premier pas d'un agent dont `speedPermille ≠ 1000` |
| C3 — portée 55 → 50 | moins de liens de communication ; croyances moins partagées | au premier message émis à une distance de 51 à 55 blocs |
| D6 — une seule complétion pour `Aller` | flux d'événements plus court ; compteurs d'événements par type modifiés | au premier `Aller` accepté |

Précisions :

- C1, C2 et C3 changent la **trajectoire** du monde (positions, inventaires, groupes).
- D6 change le **flux** (empreinte d'octets) et, par les compteurs d'événements par type, la
  trajectoire au sens de `DETERMINISM.md` §4.
- Si l'option B de D5 (arbitrage équitable) est un jour retenue, elle entre dans la **même**
  passe : elle change les gagnants de conflit, donc positions et inventaires.
- Ne changent **aucune** empreinte : D7 (renommage), D9 (déclaration des événements, sans
  changement d'émission), C4 (comptage), D3 (déclaration d'inertie), la déclaration de
  population fixe (métadonnée de run, hors état du monde).
- Règle : **une seule** passe de recalage, une seule nouvelle référence datée, avec la liste
  des motifs et le premier tick de divergence. Aucun ticket ne recale seul (REV-01 §10.2).
- **Appliquée le 10 décembre 2026 (REV-39)** : C1, C2, C3 et D6 sont dans le code, et les
  empreintes ont été re-mesurées une fois — R1 réduite `72c779a3ac97530e`, six des neuf valeurs
  dorées déplacées, trois empreintes de monde `WorldGenVersion 2` déplacées par le `contentHash`
  du pack minimal (`4001351F…5DF4F`). Le premier tick de divergence n'a pas été isolé par
  correctif : les quatre changements sont arrivés ensemble, et la référence antérieure n'est plus
  reproductible depuis le code courant. La colonne « premier effet attendu » reste la prévision,
  pas une mesure.

---

## 14. Versionnement et compatibilité

| Cas | Règle |
| :-- | :-- |
| Version majeure inconnue | refus `protocol_unsupported` avant traitement |
| Ajout de champ facultatif / nouveau code d'échec | MINOR |
| Retrait, nouveau kind, nouvelle famille, changement de sémantique | MAJOR |
| Pack de contenu | `contentHash` échangé et vérifié à `Prepare` |

La `2.0.0` est MAJOR pour un changement de sémantique **observable par un client** : `Aller`
produit une seule complétion au lieu de deux. Les autres lignes sont des corrections de texte
déjà appliquées (aucun octet) ou des exigences internes. Le vocabulaire et les payloads ne
gagnent aucun kind.

Transition :

- les majeures inconnues restent refusées ; un host `2.x` refuse donc un client `1.x` au
  `Prepare`, avec un motif explicite, plutôt que de lui servir une sémantique mixte ;
- un client `2.x` face à un host `1.x` est refusé de la même façon ;
- `ProtocolVersion.Current` reste `1.0.0` jusqu'à l'activation (§15) ; le passer à `2.0.0`
  fait partie de la même passe.

---

## 15. État de publication

> **La `2.0.0` n'est pas en vigueur.** Elle est un texte normatif de pré-release. Le contrat
> `1.0.0` reste la référence de compatibilité du fil, et aucune empreinte n'est recalée par la
> publication de ce document.

La `2.0.0` ne peut être déclarée en vigueur que si **toutes** les conditions suivantes sont
remplies :

1. **REV-39 est fermée** : une seule passe de recalage, une seule référence datée, avec la
   liste des motifs et le premier tick de divergence.
2. **C1** : une seule décroissance par tick dans `StepCoupled`, vérifiée par un test.
3. **C2** : `Incarner` porte `{speedPermille, carrySlots}` dès le tick 0, vérifié par un test.
4. **C3** : `TransmissionRange` vaut 50 par défaut, et `reference.json` ne le contredit pas.
5. **D6** : `Aller` émet `action_started` puis une seule `action_completed`, vérifié par un
   test sur les trois liaisons.
6. **D8** : `updates.enabled` est obligatoire et le démarrage refuse son absence.
7. La matrice de contrat couvre les 22 kinds sur les trois liaisons (embarquée, HTTP,
   WebSocket) et les événements réellement émis.
8. `ProtocolVersion.Current` passe à `2.0.0` dans le même changement, et les rapports
   antérieurs restent cités avec leur propre référence.
9. La décision d'activation est consignée par le propriétaire.

Tant que ces conditions ne sont pas remplies, toute affirmation « contrat 2.0.0 en vigueur »
est fausse.

---

## 16. Ce que la `2.0.0` exige du code

Résumé exécutable, sans décision de conception restante :

| Exigence | État | Ticket |
| :-- | :-- | :-- |
| une seule décroissance des croyances, mémoire et confiance par tick | à corriger (C1) | REV-39 |
| `Incarner` avec `speedPermille` et `carrySlots` | à corriger (C2) | REV-39 |
| portée de communication à 50 blocs | à corriger (C3) | REV-39 |
| `Aller` : `action_started` + une seule complétion | à corriger (D6) | REV-39 |
| `updates.enabled` obligatoire, et trois refus stables (`updates.required`, `updates.parameter_missing`, `updates.materials_missing`) | fait (REV-04) | REV-04 |
| ACL de groupe déclarées inertes | fait dans le texte | REV-01 |
| recalage unique des empreintes | à faire | REV-39 |
| arbitrage équitable | hors périmètre de la `2.0.0` | REV-03 |

Aucun producteur cognitif nouveau n'est exigé : les kinds déjà implémentés côté host restent
sans émetteur SYNE.

---

## 17. Hors périmètre

- Cavernes, surplombs et topologie 3D : exclus par ADR-011.
- Appartenance de groupe transmise à PRISM (D3 option A) : reportée à une expérience qui
  exige un droit collectif.
- Naissance, mortalité, transmission intergénérationnelle (D4 option A, REV-17) : phase
  ultérieure.
- Persistance de la mémoire des refus et du miroir de monde : sujet de REV-12.
- Compression du flux de lecture : sujet de performance, hors contrat.
- Mesures de débit, campagnes scientifiques, validation interplateforme : hors contrat.

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 10 décembre 2026 | Création de la pré-release `2.0.0` : décisions D1 à D11, table des phases, états, commandes, observations, événements, frontière, population fixe, exemples, effets sur les empreintes, état de publication | REV-01 |
| 10 décembre 2026 | Définition du contact : rayon de perception, jamais le partage de case (§9, §10) | décision du propriétaire du 10 décembre 2026, après l'analyse de la règle d'occupation (REV-03 R6) |
| 11 décembre 2026 | Nouveau code d'échec `macro_stalled` documenté au §8 (ajout **MINOR**, aucun kind ni événement nouveau) | REV-43 : une macro qui n'aboutit pas rendait auparavant aucun événement (24 cas mesurés sur 26) |
