# REV-01 — Autorités et contrat causal du tick SYNE↔PRISM

**Document** : proposition de contrat normatif du tick
**Statut** : proposition soumise au propriétaire — **aucune règle n'est tranchée ici sans son accord**
**Date** : 10 décembre 2026
**Branche** : `review/projet-v2`
**Portée** : tick couplé SYNE↔PRISM tel qu'il est implémenté dans le dépôt à cette date
**Contrat de référence** : SYNE↔PRISM `1.0.0`, gelé le 4 novembre 2026 — **non modifié par ce document**
**Périmètre de monde** : 2,5D par colonnes, accepté par le propriétaire (ADR-011) — aucune revalidation demandée
**Ticket** : REV-01, P0 du [backlog de revue](BACKLOG-REVUE-LIVEX.md)

---

## 1. Objet et méthode

REV-01 demande une table normative des phases du tick, la liste des états, commandes,
observations et événements, la frontière d'autorité entre SYNE et PRISM, des décisions
explicites pour la communication, les croyances et les groupes, un cadrage des changements
de population, des exemples, un versionnement et la liste des écarts entre le contrat écrit
et le code.

Ce document décrit **ce que le code fait**, puis propose les règles qui manquent. Il ne
corrige aucun code et ne modifie aucun document existant. Quand un document contredit le
code, la contradiction est signalée au §11 et non corrigée.

Sources inspectées :

| Sujet | Source |
| :-- | :-- |
| Boucle couplée SYNE | `syne/Simulation.Console/Integration/PrismCoupledRunner.cs`, `syne/Simulation.Console/Program.cs` (délégué `decide`) |
| Cognition couplée | `syne/Simulation.Core/Cognition/CognitionPipeline.Coupled.cs`, `CognitionPipeline.cs` (`StepSocialSystems`) |
| Miroir de monde SYNE | `syne/Simulation.Core/World/PrismWorldAdapter.cs`, `PrismWorldSynchronizer.cs` |
| Commandes SYNE→PRISM | `PrismDecisionCommandMapper.cs`, `PrismProductionCommandMapper.cs`, `PrismExchangeCommandMapper.cs`, `PrismIncarnation.cs` |
| Tick PRISM | `prism/Prism.Host/Ticking/OrderedWorldHost.cs`, `WorldTickPhase.cs`, `WorldTickContext.cs` |
| Branchement des phases | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` (`CreateWorldHost`, `Step`) |
| Contrat écrit | `docs/prism/API_CONTRACTS.md` (1.0.0), `docs/prism/SIMULATION_LOOP.md`, `docs/prism/AGENT_INTERFACE.md`, `docs/prism/RESPONSIBILITIES.md`, ADR-008, ADR-011, ADR-012 |
| Revue de fondations | `docs/reviews/REVUE-FONDATIONS-SYNE-PRISM.md` (constats F-01 à F-03) |

---

## 2. Faits mesurés dans le code (état du 10 décembre 2026)

### 2.1 Qui parle à qui

- SYNE envoie `TickRequest(protocolVersion, tick, commands[])` et reçoit
  `TickResult(protocolVersion, tick, observations[], events[])`. C'est le seul échange de
  données du contrat. Le plan de contrôle HTTP de PRISM (`/control/prepare`, `start`,
  `pause`, `resume`, `stop`, `checkpoint`, `restore`, `shutdown`, `/control/status`) sert au
  cycle de vie et à la persistance.
- La communication SYNE, les groupes, la confiance, les engagements et les offres d'échange
  vivent **entièrement dans le processus SYNE**. Rien de social ne traverse le contrat,
  sauf l'identifiant de groupe présent dans les règles d'accès (`DefinirAcces`,
  `DefinirAccesConteneur`) et l'`offerId` du règlement `Echanger`.
- ECHOS et le viewer ne lisent que le flux de lecture PRISM (`world_snapshot`,
  `region_delta`, `entity_snapshot`, `tick_result`, `checksum`, `metrics`). Ils ne parlent
  pas à SYNE dans le chemin couplé.

### 2.2 Ordre effectif d'un tick couplé

Le runner exécute, pour chaque tick `t` à partir de `startTick` :

1. si `t == startTick` et qu'une incarnation est à faire : SYNE n'observe rien, ne délibère
   pas, et n'émet que les commandes `Incarner` de la population initiale ;
2. sinon, si au moins une observation a été reçue : SYNE délibère (`StepCoupled`), puis
   traduit les décisions en commandes ;
3. SYNE envoie la requête et attend la réponse (lockstep strict) ;
4. à la réception, SYNE contrôle que `tickResult.Tick == t`, attribue les `action_failed` à
   leur `commandId`, puis applique les observations : position au miroir de monde,
   inventaire observé, mémoire spatiale, croyances.

La délibération lit donc les observations du tick `t − 1`, et les commandes du tick `t`
sont appliquées par PRISM pendant `t`. C'est la latence causale d'un tick décrite par
`SIMULATION_LOOP.md` §1.1, et le code la respecte.

### 2.3 Ordre effectif à l'intérieur de SYNE (`StepCoupled`)

| Rang | Étape | Ce qui est écrit |
| :-- | :-- | :-- |
| S1 | Remise à zéro des drapeaux du tick par agent, dans l'ordre des identifiants | `MindState.DeliberatedThisTick`, etc. |
| S2 | `Needs.Advance` par agent | besoins (faim, soif, fatigue, social, curiosité) |
| S3 | Lecture de la préférence de groupe (`GroupSystem.DecisionForMember`) | décision seulement |
| S4 | `Deliberate` par agent | décision retenue, plan, cibles |
| S5 | Décroissance des croyances, de la mémoire spatiale et de la confiance | croyances, `SpatialMemory`, `Trust` |
| S6 | Communication : émission, messages d'échange, réception, engagements | messages, croyances des destinataires, engagements |
| S7 | **Seconde** décroissance des croyances, de la mémoire spatiale et de la confiance, puis résolution des engagements | croyances, `SpatialMemory`, `Trust` |
| S8 | Révision des groupes si `tick % reviewIntervalTicks == 0` (défaut 10) | groupes, liens, décisions collectives |
| — | **Pas** de naissance, **pas** de mortalité (`managePopulation: false`) | population inchangée |

Point important : `StepSocialSystems(..., managePopulation: false)` exécute bien la
communication et les groupes. Le commentaire de la revue de fondations (F-01) qui dit le
contraire n'est plus exact pour ces deux systèmes ; il reste exact pour les naissances et la
mortalité. Voir §11.

Second point, mesuré et non voulu : `StepCoupled` applique la décroissance une première fois,
pour appeler ensuite `StepSocialSystems`, qui l'applique **une seconde fois** dans le même
tick. La confiance décroît donc de `0,9 × 0,9 = 0,81` par tick couplé. Voir E21. Le tableau
S1–S8 décrit cet ordre réel, pas un ordre souhaité.

### 2.4 Ordre effectif à l'intérieur de PRISM (`OrderedWorldHost.Step`)

Les douze phases sont exécutées dans l'ordre de l'énumération `WorldTickPhase`, une seule
fois chacune, sous un verrou unique. Le host vérifie que les ticks sont consécutifs
(`lastCompletedTick + 1`).

| # | Phase (code) | Implémentation branchée | Ce qu'elle fait réellement |
| :-- | :-- | :-- | :-- |
| 1 | `Receive` | `CommandReceivePhase` | contrôle de version, de forme, d'idempotence ; mémoïse le résultat par `commandId` |
| 2 | `Lifecycle` | `AgentLifecycleTickPhase` | avance les ordres de déplacement d'un pas et émet les événements de fin/interruption ; applique la décroissance de fraîcheur et émet `item_spoiled` |
| 3 | `Arbitration` | `WorldActionStateTickPhase` | **trie seulement** les commandes par `(agentId, commandId, kind)` ; aucune résolution de conflit |
| 4 | `StartOrCancelActions` | `CommandDispatchPhase` | résout d'abord les actions différées échues (ordre des identifiants), puis exécute les commandes dans l'ordre canonique ; émet `action_started`/`action_completed`/`action_failed` |
| 5 | `AdvanceMacroActions` | `MacroActionTickPhase` | avance les macro-actions, peut programmer des commandes synthétiques via le dispatch, émet `macro_step_deferred` |
| 6 | `ApplyWrites` | `ApplyWorldWritesTickPhase` | applique les écritures différées **dans l'ordre de la file** |
| 7 | `ScheduledUpdates` | `ScheduledUpdatesTickPhase` | roue temporelle (croissance des cultures) puis perturbations exogènes du pack, dans l'ordre `(tick, id)` |
| 8 | `RandomUpdates` | `RandomUpdatesTickPhase` | `RandomTickProcessor` + `GrassSpreadSystem`, si le pack déclare `updates.randomTicksPerChunkPerTick` et les matériaux `grass`/`dirt` |
| 9 | `WearExpiryAndConstruction` | `StructureConstructionTickPhase` | péremption des conteneurs, avancement et intégrité des chantiers/structures |
| 10 | `Calendar` | `CalendarEventTickPhase` | `day_changed` puis `season_changed` aux frontières |
| 11 | `Perception` | `AgentPerceptionTickPhase` | une observation par agent : `changes` (diff) et `self` (position en milli-blocs, inventaire, statut d'abri) |
| 12 | `Output` | `NoOpWorldTickPhase` | **ne fait rien** ; la réponse est assemblée et sérialisée par `OrderedWorldHost.Step` après la boucle, et les messages `checksum`/`metrics` sont publiés par `PrismHostRuntime` après le tick |

Deux conséquences à retenir :

- `Incarner` et `Retirer` sont exécutées en phase 4 comme toutes les commandes, **pas** en
  phase 2. La phase 2 porte le mouvement et la fraîcheur.
- Une commande `Aller` reçoit un `action_completed` immédiat (résultat `accepted`) puis un
  second événement `action_completed`/`action_failed` à l'arrivée ou à l'interruption, avec
  le même `commandId`. Voir §11.

### 2.5 États possédés (relevé)

| État | Propriétaire | Où il vit | Persisté par |
| :-- | :-- | :-- | :-- |
| Colonnes, surcharges de blocs, régions | PRISM | `WorldGrid` | checkpoint PRISM |
| Agents physiques : position, profil de corps, ordre de déplacement, inventaire | PRISM | `AgentLifecycleSystem` | checkpoint PRISM |
| Objets au sol, conteneurs, péremption | PRISM | `AgentLifecycleSystem`, `WorldContainerStore` | checkpoint PRISM |
| Stations, maîtrises | PRISM | `CraftingStationRegistry`, `MasterySystem` | checkpoint PRISM |
| Chantiers, structures, intégrité, effets, ACL | PRISM | `StructureConstructionSystem` | checkpoint PRISM |
| Roue temporelle, calendrier, perturbations | PRISM | `EventWheel`, `WorldCalendar` | checkpoint PRISM |
| Ledger de matière | PRISM | `MatterLedger` | checkpoint PRISM |
| Fenêtre d'idempotence, actions différées en attente, macro-actions | PRISM | `CommandDispatchPhase`, `MacroActionSystem` | checkpoint PRISM |
| Graines et flux de hasard du monde | PRISM | `Mix64(runSeed, flow)` | checkpoint PRISM |
| Besoins, croyances, mémoire spatiale, confiance, plans, décisions | SYNE | `MindState` | snapshot SYNE (cognition seule) |
| Groupes, liens, décisions collectives | SYNE | `GroupSystem` | snapshot SYNE |
| Messages, engagements, offres et acceptations d'échange | SYNE | `CommunicationSystem`, groupes, échange | snapshot SYNE |
| Mémoire des refus durables (300 ticks) | SYNE | `PrismCommandFailureMemory` | **non persistée** |
| Miroir observé du monde (positions, inventaires) | SYNE | `PrismWorldAdapter` | reconstruit par les observations ; non persisté en tant que tel |

### 2.6 Commandes réellement émises par SYNE

Le vocabulaire du contrat compte **22 kinds** (`CommandKinds.All`). SYNE n'en émet que 7 :

| Commande | Émetteur | Sens |
| :-- | :-- | :-- |
| `Incarner` | `PrismIncarnation` | population initiale, au tick `startTick` ; sans `profile`, donc sans `speedPermille` |
| `Aller` | `PrismDecisionCommandMapper` | déplacement vers une cible perçue ou crue |
| `Consommer` | `PrismDecisionCommandMapper` | objet porté (`{item}`) ou source (`{target}`) |
| `ObtenirObjet` | `PrismDecisionCommandMapper`, `PrismProductionCommandMapper` | macro-action d'acquisition avec indice et `hintRadius` 8 |
| `FabriquerMacro` | `PrismProductionCommandMapper` | étape de fabrication d'un plan de recettes |
| `Poser` | `PrismProductionCommandMapper` | pose d'un objet de production |
| `Echanger` | `PrismExchangeCommandMapper` | règlement d'une offre acceptée côté SYNE |

Jamais émises par SYNE aujourd'hui : `Retirer`, `Miner`, `Labourer`, `Recolter`,
`Fabriquer`, `Planter`, `Transferer`, `Prendre`, `Deposer`, `DefinirAcces`,
`DefinirAccesConteneur`, `DemarrerChantier`, `Contribuer`, `Cultiver`, `Annuler`.
Ces kinds sont implémentés côté hôte, testés, mais sans producteur cognitif.

### 2.7 Contrôles de flux côté SYNE

- Une commande identique (même kind, même payload) n'est pas réémise avant
  `PrismCommandRefreshTicks = 30` ticks ; une cible nouvelle passe immédiatement.
- Un refus durable (`path_not_found`, `source_not_found`) est mémorisé 300 ticks pour le
  couple (agent, kind, payload).
- Le profil de production n'est pas soumis à ce rafraîchissement : une macro-action en vol
  n'émet rien.
- La cadence se relit à chaque tick (`CoupledPace`), sans changer l'ordre des décisions.

### 2.8 Événements réellement émis par PRISM

| Événement | Émetteur dans le code |
| :-- | :-- |
| `action_started` | `CommandDispatchPhase` (action différée) |
| `action_completed` | `CommandDispatchPhase`, `AgentLifecycleTickPhase`, `MacroActionTickPhase` |
| `action_failed` | les mêmes |
| `item_spoiled` | `AgentLifecycleTickPhase`, `StructureConstructionTickPhase` |
| `item_consumed` | `WorldActionCommandHandler` |
| `crop_ripe`, `crop_withered` | `CropGrowthTickPhase` |
| `day_changed`, `season_changed` | `CropGrowthTickPhase` (phase Calendrier) |
| `perturbation_applied` | `ScheduledUpdatesTickPhase` |
| `macro_step_deferred` | `MacroActionTickPhase` |

Annoncés par `API_CONTRACTS.md` §4 mais **jamais émis** : `action_interrupted`,
`block_changed_nearby`, `site_progress`, `structure_completed`, `structure_damaged`,
`agent_status_changed`. Aucune occurrence de ces chaînes dans `prism/**/*.cs`.

---

## 3. Proposition — table normative des phases

### 3.1 Cycle externe du tick `t`

| # | Étape | Autorité | Lit | Écrit | Règle proposée |
| :-- | :-- | :-- | :-- | :-- | :-- |
| T1 | Ouverture du tick | SYNE | observations et événements `t−1` | — | un tick ne lit jamais `t` |
| T2 | Délibération | SYNE | croyances, besoins, plans, groupes, messages | décisions, plans, besoins | ordre des agents par identifiant croissant |
| T3 | Traduction en commandes | SYNE | décisions, catalogue de contenu, inventaire observé | `TickRequest.commands` | une décision traduisible au plus par agent et par tick |
| T4 | Tick physique | PRISM | `TickRequest(t)` | monde, états PRISM, observations et événements `t` | douze phases du §3.2, un seul écrivain physique |
| T5 | Application | SYNE | observations et événements `t` | miroir, croyances, mémoire, besoins, groupes | jamais d'écriture physique |
| T6 | Lecture | ECHOS, viewer | flux de lecture | base ECHOS | lecture seule, ne fait pas avancer le monde |

### 3.2 Les douze phases PRISM, avec autorité et états

| # | Phase normative | Autorité | États possédés pendant la phase | Sortie publique |
| :-- | :-- | :-- | :-- | :-- |
| P1 | Réception et idempotence | PRISM | fenêtre d'idempotence | — |
| P2 | Cycle de vie physique et fraîcheur | PRISM | ordres de déplacement, inventaires, ledger | `action_completed`, `action_failed`, `item_spoiled` |
| P3 | Ordre canonique des commandes | PRISM | file de commandes du tick | — |
| P4 | Démarrage et annulation | PRISM | actions différées, durées, inventaires, positions | `action_started`, `action_completed`, `action_failed` |
| P5 | Avancement des macro-actions | PRISM | machine à états des macro-actions | `macro_step_deferred` |
| P6 | Application des écritures | PRISM | blocs, inventaires, conteneurs, ledger | — |
| P7 | Mises à jour programmées et perturbations | PRISM | roue temporelle, cultures, grille | `crop_ripe`, `crop_withered`, `perturbation_applied` |
| P8 | Mises à jour aléatoires | PRISM | colonnes, grille | — |
| P9 | Usure, péremption, chantiers | PRISM | conteneurs, chantiers, structures, ledger | `item_spoiled` |
| P10 | Calendrier | PRISM | calendrier | `day_changed`, `season_changed` |
| P11 | Perception | PRISM | fenêtre de perception, caches | observations par agent |
| P12 | Sortie | PRISM (host) | réponse sérialisée, empreintes, flux | `TickResult`, `checksum`, `metrics` |

### 3.3 Sous-phases SYNE d'un tick

| # | Sous-phase | Autorité | Écrit | Émet |
| :-- | :-- | :-- | :-- | :-- |
| S1 | Besoins | SYNE | besoins | — |
| S2 | Préférence de groupe | SYNE | — | — |
| S3 | Délibération | SYNE | décisions, plans | — |
| S4 | Décroissance | SYNE | croyances, mémoire, confiance | — |
| S5 | Communication | SYNE | messages, croyances reçues, engagements | messages internes |
| S6 | Groupes | SYNE | groupes, liens, décisions collectives | — |
| S7 | Traduction et envoi | SYNE | commandes | `TickRequest` |

**Règle d'autorité proposée** : une phase physique (P1–P12) n'est jamais écrite par SYNE ;
une phase cognitive (S1–S7) n'est jamais écrite par PRISM. Le seul pont est la requête et la
réponse du tick.

---

## 4. Proposition — frontière d'autorité

| Sujet | SYNE | PRISM | Règle proposée |
| :-- | :-- | :-- | :-- |
| Cognition, besoins, plans | possède | ignore | PRISM ne reçoit jamais un besoin, un plan ou une utilité |
| Croyances, mémoire spatiale, confiance | possède | n'alimente que par les observations | aucun accès direct à l'état du monde |
| Communication | possède | ignore | le contrat ne transporte pas de message |
| Groupes | possède | ignore la notion | PRISM ne reçoit que des identifiants autorisés |
| Accord, offre, engagement | possède | exécute un règlement accepté | `Echanger` suppose un accord déjà conclu |
| Position, corps, mouvement | observe | possède | SYNE ne déplace jamais une entité |
| Inventaire, conteneurs, objets | observe | possède | l'inventaire observé n'est jamais autoritaire |
| Blocs, colonnes, terrain | ignore | possède | aucun scan global côté SYNE |
| Chantiers, structures, ACL | décide quoi bâtir | possède l'état et les effets | PRISM applique les droits, SYNE les émet |
| Recettes, stations | connaît | possède l'exécution | PRISM ne choisit pas la recette |
| Croissance, péremption, calendrier | reçoit | possède | SYNE ne calcule jamais une date de maturité |
| Population (naissance, mort) | **à trancher** | possède les corps | voir §9 et D4 |
| Mesures d'analyse | — | — | ECHOS possède |

**Invariants proposés** :

1. une seule autorité écrit un état donné ;
2. aucun message du contrat ne transporte un besoin, un plan, une utilité ou un message social ;
3. un refus est toujours motivé, et SYNE n'invente jamais un état physique à la place de PRISM ;
4. une information reçue par un agent ne peut changer sa décision qu'au tick suivant ;
5. aucun état physique n'est créé ou détruit sans commande du contrat, sauf par une règle
   du monde (perturbation, péremption, croissance) déclarée par le pack.

---

## 5. Décisions proposées — communication, croyances, groupes

Ces propositions sont des **recommandations** ; chacune renvoie à une question du §10.

### 5.1 Communication

**Proposition** : SYNE reste l'unique autorité de la communication. Le contrat ne transporte
pas de message. La pulsation continue d'utiliser les positions du tick `t−1`, la portée étant
un paramètre SYNE. Une information reçue au tick `t` ne peut influencer une décision qu'au
tick `t+1` ou plus tard.

Ce que cela change : rien dans le contrat ; en revanche, ECHOS ne peut pas observer la
communication par le flux PRISM. Si l'observation des messages est un besoin scientifique,
elle doit passer par le contrat d'observabilité SYNE, pas par celui-ci.

### 5.2 Croyances

**Proposition** : PRISM est la source de vérité des **faits physiques** ; SYNE est la source
de vérité des **faits épistémiques**. Une observation PRISM met à jour une croyance, elle ne
la remplace pas. Un agent peut croire faux, et un `source_not_found` doit réviser la croyance
qui visait cette source, pas seulement supprimer la commande.

Ce que cela change : deux comportements actuels sont en écart avec cette règle — la mémoire
des refus durables n'est pas persistée, et SYNE cesse de redemander sans réviser la croyance
(§11). Aucun changement de contrat n'est nécessaire ; ce sont des changements SYNE.

### 5.3 Groupes

**Proposition** : SYNE possède la notion de groupe et son évolution. PRISM ne reçoit que des
**identifiants autorisés**, et doit pouvoir résoudre un droit accordé à un groupe vers ses
membres au moment du contrôle.

Deux voies sont possibles :

| Voie | Mécanisme | Effet |
| :-- | :-- | :-- |
| **A** | nouvelle famille de message SYNE→PRISM : appartenance des agents aux groupes, en diff versionné | les ACL de groupe deviennent effectives ; ajout de contrat MAJOR |
| **B** | SYNE n'accorde des droits qu'à des agents ; les groupes restent une notion d'analyse | aucun ajout de contrat ; les ACL de groupe sont retirées du contrat ou déclarées inertes |

L'état actuel est un troisième cas, non décidé : le noyau PRISM sait résoudre une
appartenance (`GroupMembership`, testé), mais l'hôte passe toujours `groupMembership: null`
en perception. Une ACL de groupe est donc **stockée mais jamais applicable**. Voir D3.

---

## 6. Cadrage — changements de population (phase traditions ultérieure)

Aujourd'hui, en mode couplé :

- la population est **fixée à l'incarnation** ; `StepCoupled` ne crée ni ne retire d'entité ;
- `Retirer` n'est jamais émis par SYNE ; aucun code du runner ne produit `Incarner` après
  `startTick` ;
- une naissance SYNE consommerait un identifiant que PRISM ne connaît pas, et une mort SYNE
  laisserait un corps physique dans le monde ;
- l'identifiant d'agent est stable pendant un run, ce qui est une règle du contrat.

**Proposition de cadre, pour la phase traditions uniquement** :

1. SYNE décide la naissance et la mort (ce sont des faits cognitifs et sociaux : besoins,
   âge, liens), PRISM reste l'unique autorité du corps.
2. Une naissance devient une commande `Incarner` avec un identifiant alloué par SYNE,
   monotone, jamais réutilisé, et une position choisie parmi les sites d'apparition déclarés
   par PRISM. PRISM refuse un identifiant existant ou une position invalide.
3. Une mort devient une commande `Retirer` ; PRISM dépose l'inventaire au sol selon sa règle
   actuelle, puis SYNE purge l'esprit, les liens de groupe et les engagements.
4. Le budget de population est un paramètre de profil, vérifié au démarrage ; un dépassement
   est un refus motivé, jamais une naissance silencieuse.
5. Tant que cette phase n'est pas ouverte, le mode couplé **déclare** la population fixe dans
   ses métadonnées de run ; aucun profil ne doit laisser croire à une démographie active.
6. La transmission intergénérationnelle (REV-17) dépend de ce cadre et ne peut pas être
   spécifiée avant lui.

Aucune de ces règles n'est implémentée à ce jour. Elles ne doivent pas être présentées comme
acquises.

---

## 7. Exemples d'un tick complet

Les exemples utilisent deux agents, identifiants 1 et 2, un pack minimal, et les formes de
payload du code actuel.

### 7.1 Tick 0 — incarnation

```text
SYNE  decide(0) : aucune observation reçue
      → [Incarner{a:1, position:{x:128,y:96,z:0}},
         Incarner{a:2, position:{x:129,y:96,z:0}}]

PRISM P1 : les deux commandes sont valides, `commandId` unique
      P2 : aucun ordre de déplacement, aucune fraîcheur à décroître
      P3 : ordre canonique (1,2)
      P4 : Incarner a:1, a:2 → action_completed ×2
      P5-P10 : rien
      P11 : observation de 1 et de 2 (self.position, inventaire vide)
      P12 : TickResult(0, observations[2], events[2])

SYNE  applique : miroir de monde = positions PRISM, inventaire observé vide
```

### 7.2 Tick 1 — première décision et premier déplacement

```text
SYNE  decide(1) : lit les observations du tick 0
      agent 1 : soif → Aller{target:{x:140,y:96,z:0}}
      agent 2 : faim, aucune source connue → rien

PRISM P1 : Aller valide
      P2 : pas encore d'ordre de déplacement pour l'agent 1
      P3 : ordre canonique
      P4 : Aller → StartMoveOrder, chemin A* calculé, accepted = true
           → action_completed (même commandId)
      P11 : self.position de l'agent 1 = case de départ (aucun pas encore)

SYNE  applique : la position de l'agent 1 n'a pas bougé
```

Conséquence normative proposée : une commande émise au tick `t` produit son premier pas
physique au tick `t+1`, parce que la phase P2 précède la phase P4. C'est cohérent avec la
latence d'un tick, mais ce n'est écrit nulle part aujourd'hui.

### 7.3 Tick 41 — acquisition, consommation et message

```text
SYNE  decide(41) :
      agent 1 : SeekFood → ObtenirObjet{tag:"edible", quantity:1,
                                        hint:{x:150,y:100,z:0}, hintRadius:8}
      agent 2 : Socialize → Aller{target:{x:130,y:97,z:0}}
      S5 : l'agent 1 émet une pulsation ; l'agent 2 la reçoit
           (portée SYNE, positions du tick 40)

PRISM P4 : ObtenirObjet → macro-action créée (action_completed d'acceptation)
      P5 : la macro avance : se rendre à la source perçue, prélever
      P11 : observation de 2 : rien de nouveau dans le champ proche
      P12 : TickResult(41, observations, events)

SYNE  applique : croyance de l'agent 2 mise à jour par le message
      decide(42) : l'agent 2 peut utiliser cette connaissance ; sa décision
                   du tick 41 n'a pas pu en dépendre
```

### 7.4 Tick 60 — consommation et effet de besoin

```text
SYNE  decide(60) : agent 1 porte un objet comestible identifié
      → Consommer{item:12}

PRISM P4 : ConsumptionSystem → action_completed
           item_consumed{source:"item", item:12, effects:{...}}
      P11 : inventaire de 1 sans l'objet 12

SYNE  applique : besoin de faim réduit par l'effet porté par l'événement,
      pas par une valeur calculée dans SYNE
```

---

## 8. Versionnement proposé

### 8.1 Règle de base

1. Le contrat `1.0.0` reste **gelé et inchangé**. Ce document ne le modifie pas, ne le
   réécrit pas et ne change pas `ProtocolVersion.Current`.
2. Le présent document est une **proposition de contrat de tick `2.0.0`**, non applicable
   tant que le propriétaire n'a pas tranché les questions du §10 et qu'aucune implémentation
   ne l'accompagne.
3. Un ajout de champ facultatif ou d'un code d'échec reste MINOR ; un nouveau kind, une
   nouvelle famille de message, un changement de sémantique de phase ou de cycle de vie sont
   MAJOR. C'est la règle déjà écrite dans `API_CONTRACTS.md` §8.
4. Le numéro du contrat est distinct de la version du composant PRISM (`2.0.0` visé) et de
   SYNE (`0.19.0` sur la branche V2). Le document doit continuer à le dire.

### 8.2 Contenu proposé d'une `2.0.0`

| Élément | Nature | Motif |
| :-- | :-- | :-- |
| Appartenance de groupe SYNE→PRISM, en diff versionné | MAJOR, nouvelle famille | rendre les ACL de groupe effectives (D3) |
| Sémantique de `Aller` : `action_started` au dispatch, `action_completed` à l'arrivée | MAJOR, sémantique | supprimer le double `action_completed` |
| Phase 12 « Sortie » déclarée hors des douze phases ou dotée d'un handler réel | MAJOR, sémantique | le contrat décrit une phase qui ne fait rien |
| Phase 3 : ordre canonique **sans équité** déclaré explicitement | MAJOR, sémantique | le contrat promet aujourd'hui une résolution équitable |
| `Incarner` avec profil de corps (`speedPermille`, `carrySlots`) obligatoire pour la population initiale | MAJOR, sémantique | le trait de vitesse SYNE n'est jamais transmis |
| Événements réservés : `site_progress`, `structure_completed`, `structure_damaged`, `block_changed_nearby`, `agent_status_changed`, `action_interrupted` | MAJOR, retrait ou implémentation | six événements promis, jamais émis |
| `crop_withered`, `item_spoiled`, `macro_step_deferred`, `perturbation_applied` ajoutés au contrat écrit | MAJOR, documentaire | émis par le code, absents du texte |

### 8.3 Compatibilité et transition

- Un hôte `2.x` devrait accepter un client `1.x` en mode dégradé : pas d'appartenance de
  groupe, donc ACL de groupe inertes et signalées comme telles.
- Un client `2.x` face à un hôte `1.x` doit refuser au `Prepare`, avec un motif explicite,
  plutôt que de perdre silencieusement les droits de groupe.
- Le gel de `1.0.0` reste la référence de compatibilité de la branche `review/projet-v2`
  jusqu'à ce que l'implémentation de `2.0.0` soit livrée et testée.
- Aucune empreinte dorée ne doit être recalée par la seule publication de ce document.

Ce que je ne propose pas : modifier `ProtocolVersion.Current`, changer un payload existant
dans `1.x`, ou publier une `2.0.0` avant décision du propriétaire.

---

## 9. Écarts entre le contrat écrit et le code

Chaque ligne est vérifiée dans le code au 10 décembre 2026. Aucune n'est corrigée ici.

| # | Document | Ce qui est écrit | Ce que le code fait | Gravité |
| :-- | :-- | :-- | :-- | :-- |
| E1 | `SIMULATION_LOOP.md` §2 (phase 2) | `Incarner`/`Retirer` en phase Cycle de vie, dépôt d'inventaire | `Incarner`/`Retirer` sont dispatchées en phase 4 ; la phase 2 avance le mouvement et la fraîcheur | moyenne |
| E2 | `SIMULATION_LOOP.md` §4, `DETERMINISM.md` §2 | résolution des conflits équitable, priorité `(seed, tick, agentId)` | tri canonique `(agentId, commandId, kind)` ; l'agent de plus petit identifiant gagne systématiquement ; `ConflictArbitrator` n'est appelé par aucun handler de l'hôte | **haute** |
| E3 | `SIMULATION_LOOP.md` §2 (phase 6) | écritures appliquées dans un ordre de priorité | `ApplyWorldWrites` applique la file dans l'ordre d'insertion | moyenne |
| E4 | `SIMULATION_LOOP.md` §2 (phase 12) | événements, empreintes, audit et flux produits par la phase Sortie | la phase 12 est un no-op ; la sortie est faite après la boucle, dans l'hôte | faible, mais trompeuse |
| E5 | `API_CONTRACTS.md` §2 | séquence `Prepare → world_ready → Incarner → Start` | le runner fait `Start` **puis** envoie les `Incarner` au tick `startTick` | moyenne |
| E6 | `API_CONTRACTS.md` §1 et §8 | 21 kinds de commande, 23/23 tests | `CommandKinds.All` en contient **22** (`Annuler` compris) | moyenne |
| E7 | `API_CONTRACTS.md` §3 (`Aller`) | l'arrivée émet `action_completed`, l'interruption `action_failed` | un `action_completed` est aussi émis au dispatch (`accepted`), puis un second à l'arrivée ; deux événements pour un `commandId` | moyenne |
| E8 | `API_CONTRACTS.md` §4 | six événements (`action_interrupted`, `block_changed_nearby`, `site_progress`, `structure_completed`, `structure_damaged`, `agent_status_changed`) | aucun n'est émis nulle part dans `prism/**/*.cs` | **haute** pour un consommateur qui les attend |
| E9 | `API_CONTRACTS.md` §4 | liste des événements | `crop_withered`, `item_spoiled`, `macro_step_deferred`, `perturbation_applied` sont émis mais non listés | moyenne |
| E10 | `API_CONTRACTS.md` §3 (chantiers) | `DemarrerChantier`, `Contribuer`, `DefinirAcces` dispatchées de façon idempotente | vrai côté hôte, mais SYNE n'émet jamais ces kinds ; aucun producteur cognitif | moyenne, à dire dans la limite |
| E11 | `AGENT_INTERFACE.md` §6 | communication rayon **50 blocs** | `CommunicationSettings.TransmissionRange` vaut **55** par défaut, et `reference.json` ne le surcharge pas | moyenne |
| E12 | `SIMULATION_LOOP.md` §8 | le trait `speed` SYNE est transmis à l'incarnation en permille | `PrismIncarnation.Build` n'envoie aucun `profile` ; PRISM applique son profil de corps par défaut | **haute** pour le déterminisme des trajectoires |
| E13 | `AGENT_INTERFACE.md` §6, `RESPONSIBILITIES.md` §2 | PRISM reçoit des listes d'identifiants autorisés et applique les ACL | l'hôte passe `groupMembership: null` en perception : une ACL de groupe est stockée mais jamais applicable | **haute** |
| E14 | `REVUE-FONDATIONS-SYNE-PRISM.md` F-01 | `StepCoupled` exclut communication, groupes, naissances, mortalité | communication, messages, engagements et groupes **tournent** ; seules naissances et mortalité sont exclues | **haute** (constat de revue périmé) |
| E15 | `REVUE-FONDATIONS-SYNE-PRISM.md` F-03 | `RandomUpdates` est un no-op | `PrismHostRuntime` branche `RandomUpdatesTickPhase` ; la phase est active si le pack déclare `updates.randomTicksPerChunkPerTick` et `grass`/`dirt` | **haute** (constat de revue périmé) |
| E16 | `API_CONTRACTS.md` §5.2 | PRISM publie les positions de tous les agents chaque tick | les positions voyagent dans `self.position` de l'observation de chaque agent ; il n'existe pas de tableau de positions séparé | faible, à reformuler |
| E17 | `RESPONSIBILITIES.md` §2 | groupes : PRISM « ignore » la notion | `Prism.Core.World.GroupMembership` et les ACL de groupe existent et sont testés ; l'hôte ne les alimente pas | moyenne |
| E18 | `docs/prism/ISSUES.md` PRISM-081 | `ProtocolVersion.Current = 1.0.0`, gel stable | exact ; mais le vocabulaire a grossi (`Annuler`, `Echanger`) sans que la matrice ni le texte ne suivent | moyenne |
| E19 | `CoupledCheckpointStore` | reprise sans double commande ni événement | l'état PRISM et le snapshot SYNE sont écrits au même identifiant, avec manifeste de commit ; la mémoire des refus et le miroir de monde ne sont pas persistés, donc reconstruits | moyenne |
| E20 | `PrismDecisionCommandMapper` | une décision au plus par agent et par tick | exact ; mais le rafraîchissement de 30 ticks peut faire disparaître une commande encore valide d'un tick à l'autre sans que le contrat le sache | faible |
| E21 | `CognitionPipeline.Coupled.cs` | une décroissance de croyances, mémoire et confiance par tick | la décroissance est appliquée **deux fois** par tick couplé (une fois dans `StepCoupled`, une fois dans `StepSocialSystems`) : confiance `0,81`/tick au lieu de `0,9` | **haute** (groupes et confiance) |

Deux contradictions entre documents existants, signalées et **non corrigées** :

- `REVUE-FONDATIONS-SYNE-PRISM.md` F-01 et F-03 ne décrivent plus le code (E14, E15). Le
  backlog REV-02 et REV-04 s'appuie sur ces constats ; leur périmètre doit être relu avant
  exécution, sans quoi REV-02 pourrait « rebrancher » des systèmes déjà branchés.
- `docs/ARCHITECTURE.md` et `API_CONTRACTS.md` présentent la phase 12 du contrat comme
  porteuse de la sortie ; le code la laisse vide (E4).

---

## 10. À trancher par le propriétaire

Chaque question est une décision de conception, pas une correction de bug. Les options sont
réelles ; la recommandation est la mienne et n'engage rien.

### D1 — Autorité de la communication

- **Option A** : SYNE reste seul propriétaire, le contrat ne transporte rien. Le moins cher,
  le plus déterministe ; ECHOS ne voit pas les messages sans un autre canal.
- **Option B** : les messages traversent le contrat (nouvelle famille), PRISM les transporte
  sans les interpréter. Observabilité directe ; coût de volume et de version MAJOR.
- **Option C** : PRISM arbitre la portée des pulsations sur les positions qu'il possède.
  Une seule géométrie ; PRISM apprend une notion sociale, ce que `RESPONSIBILITIES.md` refuse.

**Recommandation : A.** La communication est un fait cognitif ; l'observer est un besoin
d'ECHOS, pas un besoin du monde. Si l'observabilité manque, elle doit passer par le contrat
d'observabilité SYNE.

### D2 — Autorité des croyances

- **Option A** : PRISM source des faits, SYNE source des croyances ; une observation met à
  jour, ne remplace pas. Cohérent avec l'architecture actuelle.
- **Option B** : PRISM expose un état « connu » par agent et SYNE le recopie. Plus simple à
  vérifier ; supprime la possibilité de croire faux.
- **Option C** : SYNE peut interroger PRISM hors tick (« où est le fer le plus proche ? »).
  Pratique ; détruit l'information locale et la valeur de l'exploration.

**Recommandation : A.** C'est déjà la règle implicite du code ; il manque la révision de
croyance sur refus durable.

### D3 — Groupes et ACL

- **Option A** : appartenance envoyée par SYNE à PRISM, en diff versionné. ACL de groupe
  effectives ; version MAJOR.
- **Option B** : ACL par agent seulement ; les groupes restent une notion d'analyse SYNE.
  Aucun ajout de contrat ; on retire les ACL de groupe du texte ou on les déclare inertes.
- **Option C** : PRISM déduit l'appartenance d'un identifiant porté à l'incarnation. Peu de
  messages ; un groupe devient un fait physique figé, ce qui contredit SYNE propriétaire.

**Recommandation : B pour la phase actuelle, A quand une expérience exige réellement un
droit collectif.** Aujourd'hui une ACL de groupe ne peut pas fonctionner ; le texte doit le
dire, pas le laisser croire.

### D4 — Changements de population

- **Option A** : SYNE décide, PRISM valide et exécute `Incarner`/`Retirer`. Cohérent avec la
  séparation ; demande un identifiant stable, un budget et un placement.
- **Option B** : PRISM décide la mort (faim, noyade), SYNE la naissance. Deux autorités sur
  un même cycle de vie, mais la mort devient un fait physique.
- **Option C** : population fixe jusqu'à la phase traditions, déclarée explicitement.

**Recommandation : C maintenant, A pour la phase traditions.** Le mode couplé doit déclarer
une population fixe ; aucune campagne ne doit laisser croire à une démographie active.

### D5 — Arbitrage des conflits

- **Option A** : garder l'ordre canonique, documenter « déterministe, sans équité ». Aucun
  changement de code ; l'agent de plus petit identifiant gagne.
- **Option B** : brancher `ConflictArbitrator` dans la phase 3, avec priorité
  `(seed, tick, agentId)`. Conforme au texte actuel ; recale les empreintes et change des
  résultats.
- **Option C** : arbitrage par revendication (bloc, station, conteneur) dans la phase 6.

**Recommandation : A pour la documentation, B comme changement mesuré séparé.** L'équité
n'est pas gratuite : elle recale les runs dorés. C'est le sujet de REV-03, pas de REV-01.

### D6 — Sémantique de `Aller`

- **Option A** : garder les deux `action_completed` et les distinguer par le payload.
- **Option B** : `action_started` au dispatch, un seul `action_completed` à l'arrivée.
  Plus propre ; MAJOR, et les bots qui comptent les complétions changent.
- **Option C** : un événement dédié `move_started`.

**Recommandation : B**, en même temps qu'une `2.0.0`, avec recale assumé des empreintes.

### D7 — Phase 12 « Sortie »

- **Option A** : renommer le texte (« sortie du host, hors phases ») sans changer le code.
- **Option B** : créer un vrai handler de phase 12 (empreintes, flux, audit) et la déclarer
  dans le contrat.

**Recommandation : A.** Le comportement est correct ; seule la description est fausse.

### D8 — Mises à jour aléatoires et profils

- **Option A** : garder la phase branchée ; un profil qui ne déclare pas le paramètre obtient
  zéro mise à jour et doit le dire.
- **Option B** : imposer un drapeau de profil explicite (`updates.enabled`), refusé au
  démarrage s'il manque.
- **Option C** : retirer la phase du socle et la réserver aux expériences d'écologie.

**Recommandation : B.** Une capacité silencieusement inactive est un piège d'interprétation.

### D9 — Vocabulaire des événements

- **Option A** : implémenter les six événements promis et non émis.
- **Option B** : les retirer du contrat et les marquer « réservés, non promis ».
- **Option C** : les garder au texte en indiquant « non émis en 1.x ».

**Recommandation : B.** Un contrat qui promet un événement jamais émis trompe tout
consommateur qui replanifie dessus.

### D10 — Propriété du point de reprise

- **Option A** : ordre actuel — checkpoint PRISM d'abord, snapshot SYNE ensuite, manifeste de
  commit après les deux. Refus explicite si le tick ou le `contentHash` diffère.
- **Option B** : un seul fichier conteneur avec les deux états.
- **Option C** : le Launcher possède le manifeste.

**Recommandation : A.** L'ordre actuel est correct et testé ; le point ouvert est la
persistance de la mémoire des refus et du miroir, pas la propriété du manifeste.

---

## 11. Contradictions signalées, non corrigées

1. `REVUE-FONDATIONS-SYNE-PRISM.md` F-01 : la communication et les groupes tournent en
   couplage depuis le branchement de `StepSocialSystems` dans `StepCoupled`. Le constat reste
   valable pour les naissances et la mortalité. REV-02 doit être relu avant exécution.
2. `REVUE-FONDATIONS-SYNE-PRISM.md` F-03 : `RandomUpdates` est branchée par l'hôte ; elle est
   inactive seulement si le pack ne déclare pas le paramètre. REV-04 doit être relu.
3. `SIMULATION_LOOP.md` §4 et `DETERMINISM.md` §2 promettent une résolution équitable des
   conflits qui n'existe pas dans l'hôte (E2). C'est le sujet de REV-03.
4. `API_CONTRACTS.md` §1 et §8 annoncent 21 kinds ; le code en publie 22 (E6).
5. `docs/prism/ISSUES.md` PRISM-081 présente le gel `1.0.0` comme complet ; le vocabulaire a
   changé depuis (`Echanger`, `Annuler`) sans mise à jour de la matrice annoncée.

Aucune de ces contradictions n'est corrigée par ce document, conformément à la consigne.

---

## 12. Ce que cette proposition ne fait pas

- Elle ne modifie pas `ProtocolVersion.Current`, ni un payload, ni un schéma.
- Elle ne modifie pas `docs/prism/API_CONTRACTS.md`, `SIMULATION_LOOP.md`,
  `AGENT_INTERFACE.md` ni les ADR.
- Elle ne rebranche aucun système social : communication et groupes tournent déjà.
- Elle ne crée aucun ticket, ne pousse aucune branche et n'ouvre aucune PR.
- Elle ne déclare aucun run scientifique, aucune mesure de débit, aucune validation de
  déterminisme interplateforme.
- Elle ne tranche aucune question du §10 : chaque décision reste au propriétaire.

---

## 13. Suites proposées, dans l'ordre des dépendances

| Ordre | Suite | Dépend de |
| :-- | :-- | :-- |
| 1 | Décisions D1 à D10 consignées par le propriétaire | ce document |
| 2 | Texte de contrat `2.0.0` rédigé à partir des décisions retenues | D1–D10 |
| 3 | REV-03 : arbitrage, puis recale assumé des empreintes | D5 |
| 4 | REV-04 : profil de mises à jour aléatoires explicite | D8 |
| 5 | REV-02 : mécanismes collectifs choisis, avec test d'influence d'un message | D1, D2, D3 |
| 6 | Cadre de population et phase traditions | D4 |
| 7 | `2.0.0` implémentée, tests de contrat sur les trois liaisons | 2 |

---

**Auteur** : proposition d'agent, pour décision du propriétaire.
**Aucun code, aucun test et aucun document existant n'a été modifié.**
