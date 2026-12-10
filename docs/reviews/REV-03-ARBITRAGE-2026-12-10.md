# REV-03 — Arbitrage des commandes PRISM (préparation)

**Document** : préparation de REV-03, ticket P1 du [backlog de revue](BACKLOG-REVUE-LIVEX.md)
**Statut** : préparation documentaire ; décision de contrat déjà prise (sémantique « déterministe, sans équité », ordre `(agentId, commandId, kind)`) ; **sept décisions du propriétaire enregistrées le 10 décembre 2026 (§10)** ; **aucun code, aucun test, aucun profil modifié**
**Date** : 10 décembre 2026
**Branche** : `review/projet-v2`
**Contrat de référence** : SYNE↔PRISM `2.0.0` — [pré-release, non en vigueur](../prism/API_CONTRACTS-2.0.0.md)
**Décisions amont** : [REV-01 — décisions du 10 décembre 2026](REV-01-CONTRAT-TICK-2026-12-10.md) (D5, règle §10.2)
**Dépend de** : REV-01 — **fait**
**Interdit** : tout recalage d'empreinte dorée. Il appartient à REV-39, en une seule passe (§7).

---

## 1. Objet et méthode

REV-03 demande de « raccorder ou redéfinir l'arbitrage des commandes PRISM », avec quatre preuves :
l'ordre canonique `(agentId, commandId, kind)` appliqué en phase host, une sémantique séquentielle
explicitement sans promesse d'équité, un test de permutation d'entrée, et des conflits (bloc,
station, conteneur) qui vérifient gagnant, motif du perdant et conservation **avant** de choisir
un arbitrage de revendications.

La décision D5 est déjà prise : le contrat documente le comportement réel, « déterministe, sans
équité ». L'arbitrage équitable `(seed, tick, agentId)` n'est **pas** décidé. Ce document ne décide
rien : il décrit, il mesure par lecture, et il isole ce qui appartient au propriétaire.

Sources inspectées dans le code, au 10 décembre 2026 :

| Sujet | Source |
| :-- | :-- |
| Ordre canonique des commandes (P3) | `prism/Prism.Host/Ticking/WorldTickContext.cs` (`CanonicalizeCommands`), `prism/Prism.Host/Ticking/WorldActionStateTickPhase.cs` |
| Exécution des commandes (P4), actions différées | `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` |
| Application des écritures (P6) | `prism/Prism.Host/Ticking/WorldTickContext.cs` (`QueueWorldWrite`, `ApplyWorldWrites`) |
| Macro-actions (P5) | `prism/Prism.Host/Ticking/MacroActionTickPhase.cs` |
| Arbitre existant, non branché | `prism/Prism.Core/Simulation/ConflictArbitrator.cs`, `prism/Prism.Core.Tests/ConflictArbitratorTests.cs` |
| Bloc (miner, poser) | `prism/Prism.Core/Actions/BlockActionSystem.cs` |
| Objets au sol | `prism/Prism.Core/World/AgentLifecycleSystem.cs` (`TakeGroundItem`) |
| Station de craft et réservation | `prism/Prism.Core/Actions/CraftingSystem.cs` |
| Conteneur | `prism/Prism.Core/Actions/ContainerActionSystem.cs` |
| Échange, transfert, consommation | `prism/Prism.Core/Actions/ExchangeActionSystem.cs`, `TransferActionSystem.cs`, `ConsumptionSystem.cs` |
| Chantiers et structures | `prism/Prism.Core/World/StructureConstructionSystem.cs` |
| Branchement des handlers et des phases | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` |
| Contrat | `docs/prism/API_CONTRACTS-2.0.0.md` §3.3, §8, §13, §16 |
| Empreintes épinglées | `docs/prism/TESTING.md` §3.1, `prism/Prism.Bots.Tests/R1CampaignTests.cs`, `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs` |
| Campagne qui rencontre le conflit | `prism/Prism.Bots/R1Campaign.cs` (~lignes 915-925), `prism/Prism.Bots.Tests/R1CampaignTests.cs` (~lignes 52-55) |

Aucun test n'a été lancé, aucun build exécuté : ce document décrit ce que le code fait, lu.

---

## 2. Le comportement actuel, tel qu'il est écrit

### 2.1 Trois autorités d'ordre, successives

| Phase | Autorité | Ce qu'elle fait | Source |
| :-- | :-- | :-- | :-- |
| P3 | tri | `CanonicalizeCommands` trie `Request.Commands` par `AgentId`, puis `CommandId` (ordinal), puis `Kind` (ordinal) ; l'ordre d'arrivée est perdu | `WorldTickContext.cs:31-36` |
| P4 | exécution | `CommandDispatchPhase.Execute` parcourt `context.Commands` **dans cet ordre** et exécute chaque handler immédiatement | `CommandDispatchPhase.cs:137-175` |
| P5 → P6 | file | les pas de macro-actions empilent des écritures (`QueueWorldWrite`) ; elles sont appliquées **dans l'ordre d'insertion** | `MacroActionTickPhase.cs:222-232`, `WorldTickContext.cs:51-56` et `127-133` |

La phase P3 est bien celle qui porte le tri : `WorldActionStateTickPhase` déclare
`Phase => WorldTickPhase.Arbitration` et son `Execute` ne fait qu'appeler
`context.CanonicalizeCommands()` (`WorldActionStateTickPhase.cs:16-21`). Le nom de la phase
(`Arbitration`) est donc plus large que son contenu : elle **trie**, elle n'arbitre pas. Le contrat
le dit déjà dans sa table des phases — « trie les commandes par `(agentId, commandId, kind)` ;
aucune résolution de conflit » (`API_CONTRACTS-2.0.0.md:100`).

### 2.2 Ce que cela produit pour deux revendications dans le même tick

Deux commandes qui visent la même ressource dans le même tick sont exécutées l'une après l'autre,
et la première écrivaine gagne. Le gagnant est déterminé **avant** toute considération de besoin,
de distance ou d'ancienneté : c'est le plus petit `AgentId`, puis le plus petit `CommandId`
ordinal, puis le plus petit `Kind` ordinal.

Deux conséquences se lisent directement dans le code :

1. **Avantage structurel lié à l'ordre d'incarnation.** Le runner couplé incarne les agents avec
   des identifiants croissants (`agentId = index + 1` dans `R1Campaign.cs:917`). L'agent de plus
   petit identifiant gagne **toujours** un conflit de même tick. Ce n'est pas un tirage : c'est un
   biais systématique corrélé au rang d'incarnation, donc à l'ordre de création des agents.
2. **Aucune trace du conflit.** Rien dans le flux ne dit « deux agents ont revendiqué cette
   ressource, l'un a perdu ». Le perdant produit seulement son propre code d'échec, qui est
   indiscernable d'un échec sans concurrent (`block_already_mined` après qu'un autre agent a miné,
   c'est le même code que `block_already_mined` après que soi-même on a miné).

### 2.3 Les actions différées : une seule action en attente par agent

Une commande dont le résultat est `Deferred` est programmée dans `_pending`, **indexé par
`AgentId`** : `_pending[command.AgentId] = new PendingAction(...)`
(`CommandDispatchPhase.cs:190-199`). Une seconde action différée du même agent **remplace** la
première, sans erreur. Les échéances sont résolues au tick suivant dans l'ordre `AgentId`
(`CommandDispatchPhase.cs:202-230`).

C'est une troisième forme de revendication, interne à un agent, et elle n'a aucun rapport avec
`ConflictArbitrator` : elle porte sur un emplacement unique dans une table, pas sur une cible du
monde. Elle mérite d'être connue avant de choisir un modèle de revendications, parce qu'un
arbitre par cible ne la verrait pas.

### 2.4 `ConflictArbitrator` : ce qu'il fait, et où il n'est pas appelé

`ConflictArbitrator.Resolve(claims, runSeed, tick)` (`ConflictArbitrator.cs:32-107`) :

- regroupe les revendications par `ConflictTarget` (`Kind, X, Y, Z, EntityId`) ;
- calcule une priorité par revendication :
  `DeterministicRandom.CounterValue(runSeed, RandomStreamNames.Conflicts, tick, agentId)`
  (`ConflictArbitrator.cs:62-66`) — donc **équitable entre agents et entre ticks**, et
  reproductible ;
- **lève** `ArgumentException` si un même agent soumet deux revendications pour la même cible
  (`ConflictArbitrator.cs:47-56`) — le `Kind` et l'`IntentId` ne distinguent pas deux
  revendications du même agent ;
- désigne gagnant le plus petit couple `(priorité, agentId)`, puis rend les décisions triées par
  `(priorité, agentId, cible, intentId)`.

Il est testé (`ConflictArbitratorTests.cs` : indépendance à l'ordre d'entrée, répétabilité et
équité sur 10 000 ticks, refus du doublon, revendications distinctes d'un même agent) et **jamais
appelé** : une recherche de `ConflictArbitrator` dans `prism/` ne rend que sa définition et son
fichier de tests. L'hôte ne le construit pas, ne l'injecte pas, ne l'appelle pas
(`PrismHostRuntime.cs:1340-1440` : aucun usage).

---

## 3. Les situations où deux agents revendiquent la même ressource

Chaque ligne est lue dans le code, avec le chemin exact. « Gagnant » désigne celui dont l'écriture
tient ; « perdant » celui dont la commande échoue.

| # | Revendication | Où elle est tranchée | Gagnant | Motif du perdant | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| C1 | Deux `Miner` sur le même bloc | préflight puis écriture immédiate en P4 | premier dans l'ordre canonique | `block_already_mined` | `BlockActionSystem.cs:223` |
| C2 | Deux `Poser` sur la même case libre | idem | premier | `cell_occupied` (la case n'est plus de l'air) ou `agent_in_cell` (un agent y est déjà) | `BlockActionSystem.cs:367-374` |
| C3 | Deux `Prendre` / `ObtenirObjet` sur la même pile au sol | `TakeGroundItem` | premier servi | `source_not_found` si la pile a disparu, `item_missing` si la quantité restante est insuffisante | `AgentLifecycleSystem.cs:762-786` |
| C4 | Deux `Fabriquer` sur la même station | `IsBusy(position, tick)` puis `TryReserve(..., duration)` | premier réservataire | `station_busy` | `CraftingSystem.cs:251-256` et `296-306` |
| C5 | Deux `Deposer` dans le même conteneur | préflight `ContainerActionSystem` | premier | `capacity_reached` | `ContainerActionSystem.cs:577` |
| C6 | Deux `Prendre` dans le même conteneur | idem | premier | `item_missing` | `ContainerActionSystem.cs:582` |
| C7 | Deux `Recolter` sur la même culture | préflight `CropActionSystem` | premier | `crop_not_found` (si la culture a disparu) | `CropActionSystem.cs:266` |
| C8 | Deux `Contribuer` sur le même chantier | contrôle d'accès puis contribution | **les deux** — la contribution est coopérative | `duplicate_contribution` ne vise que le doublon d'une même unité de travail, pas un concurrent | `StructureConstructionSystem.cs:561`, `StructurePlacementTests.cs:64` |
| C9 | Deux `DemarrerChantier` sur la même emprise | `site_exists`, `site_overlaps` | premier | `site_exists` ou `site_overlaps` | `StructureConstructionSystem.cs:441-454` |
| C10 | Deux `Echanger` entre les mêmes agents | `ExchangeActionSystem` | premier (le second voit l'inventaire déjà changé) | `item_missing`, `capacity_reached`, `refused` | `ExchangeActionSystem.cs:34-74` |

### 3.1 C4 est déjà un arbitrage, et il dure plusieurs ticks

La station est le seul cas où la revendication **survit au tick** : `TryReserve` inscrit le
réservataire jusqu'à `tick + durée de la recette` (`CraftingSystem.cs:296-306`). Un second agent
qui arrive au tick suivant reçoit `station_busy` sans avoir rien tenté, et ce refus ne vient pas
de son propre état. C'est exactement ce que le contrat §8 affirme ne pas exister (voir §8).

### 3.2 Ce qui n'est **pas** un conflit

- `not_adjacent`, `not_perceived`, `access_denied`, `not_owner`, `tool_missing`,
  `soil_unsuitable` : conditions propres à l'appelant, sans concurrent.
- Deux agents sur la même case en déplacement : **non vérifié** dans ce document. `StartMoveOrder`
  construit un chemin par A* (`AgentLifecycleSystem.cs:608-638`) et je n'ai pas lu de contrôle
  d'occupation inter-agents sur ce chemin ; je ne conclus pas, faute de lecture complète du graphe
  de déplacement.
- `Aller` concurrent de `Poser` : le cas est couvert par `agent_in_cell`
  (`BlockActionSystem.cs:369-374`), qui lit les positions courantes — donc l'ordre canonique du
  tick décide aussi de qui peut poser.

---

## 4. Mesure par lecture de l'ampleur d'un branchement

### 4.1 Étendue en kinds

Le contrat liste **22 kinds** (`API_CONTRACTS-2.0.0.md:197-200`). Quatre ne revendiquent aucune
ressource du monde : `Incarner`, `Retirer`, `Aller`, `Annuler`. Les **18 autres** touchent une
cible : `Miner`, `Labourer`, `Recolter`, `Poser`, `Fabriquer`, `FabriquerMacro`, `Planter`,
`Consommer`, `Transferer`, `Echanger`, `Prendre`, `Deposer`, `DefinirAccesConteneur`,
`DemarrerChantier`, `Contribuer`, `DefinirAcces`, `ObtenirObjet`, `Cultiver`.

Un branchement de `ConflictArbitrator` ne touche pas les 18 de la même façon :

| Famille | Kinds | Ce qu'un branchement exige |
| :-- | :-- | :-- |
| Cible ponctuelle, effet immédiat | `Miner`, `Poser`, `Prendre`, `Deposer`, `Consommer` | une revendication par cible avant le préflight ; l'arbitre peut trancher dans le tick |
| Réservation multi-tick | `Fabriquer`, `FabriquerMacro` | l'arbitre ne connaît pas la durée : la réservation de station doit rester l'autorité, ou l'arbitre doit recevoir un état persistant |
| Machine à états | `ObtenirObjet`, `Cultiver`, `FabriquerMacro` | une revendication **par pas** ; or l'arbitre refuse deux revendications du même agent pour la même cible (`ConflictArbitrator.cs:47-56`), ce qui rend le cas courant impossible sans changer sa règle |
| Coopératif par construction | `Contribuer`, `Echanger`, `Transferer` | rien à arbitrer : deux contributions simultanées sont légitimes (C8) |
| Écriture différée en P6 | pas de macro-actions | l'ordre d'insertion de la file reste l'autorité ; un arbitre en P4 ne voit pas ce qui sera écrit en P6 |

### 4.2 Systèmes et fichiers à modifier

| Fichier | Changement nécessaire |
| :-- | :-- |
| `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` | collecter les revendications de toutes les commandes **avant** d'en exécuter une seule ; aujourd'hui la boucle exécute en avançant (`:137-175`) |
| `prism/Prism.Host/Ticking/WorldActionStateTickPhase.cs` | porter l'arbitrage (la phase s'appelle déjà `Arbitration`), ou un phase nouvelle |
| `prism/Prism.Core/Actions/BlockActionSystem.cs`, `ContainerActionSystem.cs`, `CropActionSystem.cs`, `ExchangeActionSystem.cs`, `TransferActionSystem.cs`, `ConsumptionSystem.cs` | exposer une cible de revendication et un préflight sans écriture |
| `prism/Prism.Core/World/AgentLifecycleSystem.cs` | idem pour `TakeGroundItem` |
| `prism/Prism.Core/Actions/CraftingSystem.cs` | décider si la réservation de station reste l'autorité ou devient une revendication |
| `prism/Prism.Core/Simulation/ConflictArbitrator.cs` | lever la règle du doublon, ou fournir une clé de revendication plus fine |
| 18 handlers (via `WorldActionCommandHandler.SupportedKinds`) | transmettre la cible ; `PrismHostRuntime.cs:1381-1384` |

### 4.3 Tests concernés

| Test existant | Ce qu'il fixe aujourd'hui | Effet d'un arbitrage équitable |
| :-- | :-- | :-- |
| `CraftingSystemTests.BusyStationAndMissingInputsFailWithoutChangingInventory` (`:51`) | `station_busy` au second | changerait seulement si le gagnant change |
| `ContainerActionSystemTests.FullContainerRejectsDepositWithoutRemovingInventoryItems` (`:88`) | `capacity_reached` | idem |
| `MacroActionSystemTests` (`:54`, `:93`, `:120`, `:268`) | `source_not_found` | idem |
| `StructurePlacementTests.ConstructionSitesAcceptMultipleWorkersAndPlaceBlocksProgressively` (`:64`) | contributions coopératives | ne doit pas changer |
| `ConflictArbitratorTests` (4 tests) | équité, répétabilité, doublon | resterait vert, mais ne prouverait pas le branchement |
| `R1CampaignTests` (`:45`, empreinte `70455f3b3b4068e6`) | une campagne entière | **peut** changer : voir §4.4 |

Aucun test n'affirme aujourd'hui le code `block_already_mined` : une recherche de ce littéral dans
`prism/Prism.Core.Tests` ne rend rien. Le cas C1 est donc **non couvert** au niveau unitaire, alors
qu'il est le conflit le plus fréquent de la campagne R1 (voir §4.4).

### 4.4 Empreintes : ce qui peut bouger, et ce qui est mesuré

Un arbitrage qui change un gagnant change une position, un inventaire ou un bloc ; la trajectoire
change donc, et l'empreinte d'octets avec elle. Les valeurs épinglées concernées sont :

| Empreinte | Où | Statut |
| :-- | :-- | :-- |
| `70455f3b3b4068e6` (R1, 5 agents, 200 ticks, graine 1) | `R1CampaignTests.cs:45` | **mesuré le 10 décembre 2026 (REV-39)** : `72c779a3ac97530e` — l'empreinte a bougé, mais par le budget de déplacement (C2), pas par un arbitrage |
| neuf empreintes de `DeterministicCampaignTests` (3 graines × 3 bots) | `TESTING.md:72` | **mesuré le 10 décembre 2026 (REV-39)** : six déplacées, trois inchangées (g1 planner, g2 greedy, g3 greedy) |
| empreintes couplées SYNE (deux valeurs épinglées de `Simulation.Core.Tests`) | hors PRISM | **mesuré le 10 décembre 2026 (REV-39)** : `0xadf3a379588ba8e8` → `0x61d66ce1d9143f2d`, déplacé par C3 (portée 50 blocs) |

La règle du propriétaire s'applique sans exception : ces valeurs ne se recalent pas ici. Le
document constate seulement qu'un arbitrage **est** un changement de comportement, donc un recalage
REV-39 — le contrat le dit déjà (`API_CONTRACTS-2.0.0.md:418-419`).

### 4.5 Coût, en une ligne par option

| Option | Coût de développement | Effet scientifique | Empreintes |
| :-- | :-- | :-- | :-- |
| A — documenter (statu quo) | nul, déjà fait dans le texte | aucun biais caché, mais biais **systématique** en faveur du petit `agentId` | aucune |
| B — statu quo + observabilité | faible (lecture des codes existants, pas d'événement nouveau) | le biais devient mesurable : nombre de conflits, gagnants, perdants | aucune si aucun événement n'est ajouté |
| C — brancher l'arbitre par tick sur les cibles exclusives | élevé (§4.2) | supprime le biais d'identifiant, garde la réservation de station | **oui** |
| D — arbitrage équitable complet `(seed, tick, agentId)` | élevé, plus la conception des revendications multi-tick | équité démontrable sur les conflits ponctuels ; les réservations restent un cas à part | **oui** |

---

## 5. Options présentées au propriétaire

**Option A — le contrat documente le comportement, rien ne change.**
C'est la décision D5 déjà prise. Elle est cohérente avec le code (§2.2) et ne recale rien. Elle
laisse deux choses non dites : le biais systématique lié au rang d'incarnation, et l'absence de
trace des conflits.

**Option B — statu quo + observabilité sans nouvel événement.**
Compter les conflits à partir de ce qui est déjà publié : un `action_failed` avec
`block_already_mined`, `cell_occupied`, `source_not_found`, `item_missing`, `capacity_reached` ou
`station_busy` dans un tick où un autre agent a réussi sur la même cible est un conflit probable.
Cette lecture se fait côté analyse (ECHOS), pas dans le host, donc **aucune empreinte ne bouge**.
Limite : elle reste une inférence, pas une déclaration.

**Option C — brancher `ConflictArbitrator` par tick sur les cibles exclusives.**
Coût : §4.2, avec la difficulté des macro-actions (§4.1) et des écritures différées en P6. Effet :
les gagnants deviennent équitables pour les cibles ponctuelles ; la station reste gouvernée par sa
réservation, ce qui donne **deux** autorités à documenter. Empreintes : oui.

**Option D — arbitrage équitable complet.**
Ajoute à C la conception des revendications multi-tick (station, actions différées, pas de macro) et
la preuve statistique d'équité, que `ConflictArbitratorTests.ArbitrationIsRepeatableAndFairAcrossManyTicks`
esquisse déjà. Empreintes : oui.

**Décision du propriétaire (10 décembre 2026)** : option **B**. Le statu quo est conservé ;
l'observabilité est ajoutée sans changer la trajectoire. Les options C et D restent disponibles,
mais seulement si une expérience les exige, et passent alors par REV-39 (§10, décision R1).

---

## 6. Tests à écrire ou à étendre

| # | Test | Ce qu'il doit prouver | Où |
| :-- | :-- | :-- | :-- |
| T1 | Permutation d'entrée | deux `TickRequest` qui ne diffèrent que par l'ordre des commandes produisent le même résultat, mêmes événements, même état | host, à côté de `CommandMatrixContractTests` |
| T2 | Conflit de bloc | deux agents minent le même bloc au même tick : gagnant selon l'ordre canonique, perdant `block_already_mined`, ledger inchangé pour le perdant | `Prism.Core.Tests` (aucun test actuel, §4.3) |
| T3 | Conflit de station | deux `Fabriquer` au même tick : premier réserve, second `station_busy` ; après la durée, la station est libre | étendre `CraftingSystemTests` |
| T4 | Conflit de conteneur | deux `Deposer` au même tick dans un conteneur à une place : un succès, un `capacity_reached`, conservation vérifiée | étendre `ContainerActionSystemTests` |
| T5 | Conservation du perdant | dans T2…T4, l'inventaire et le ledger du perdant sont **identiques** avant et après | avec T2…T4 |
| T6 | Invariant d'ordre | pour un tick donné, l'ordre d'exécution est `(agentId, commandId, kind)` et il est stable | host |
| T7 | Action différée écrasée | deux actions différées du même agent dans le même tick : comportement actuel constaté (§2.3) figé par un test, ou corrigé par décision | `CommandDispatchPhase` |
| T8 | Équité (si option D) | sur N ticks, chaque agent gagne environ la moitié des conflits à deux | étendre `ConflictArbitratorTests` |

---

## 7. Critères d'acceptation

Repris du backlog, puis rendus vérifiables :

1. L'ordre `(agentId, commandId, kind)` est appliqué en phase host et un test le prouve (T1, T6).
2. La sémantique séquentielle est écrite **sans** promesse d'équité, et le texte nomme le biais
   d'identifiant au lieu de le laisser implicite.
3. Les trois conflits demandés — bloc, station, conteneur — ont chacun un test qui vérifie
   **gagnant**, **motif du perdant** et **conservation** (T2, T3, T4, T5).
4. Aucun test existant n'est affaibli ; si une valeur change, elle change par la passe REV-39.
5. Le lien avec PRISM-055 est vérifié avant toute création de ticket (`docs/prism/ISSUES.md`).
6. Si l'option A ou B est retenue, un test fige le comportement actuel ; si C ou D est retenue, la
   liste des empreintes à recaler est jointe à REV-39.
7. Chaque conflit est enregistré — revendiquants, gagnant, motif du perdant — sans changer la
   trajectoire (décision R1).
8. Le biais d'identifiant est écrit dans le contrat **avec sa distribution observée** (R2) ;
   la distribution se mesure à partir de l'enregistrement de R1, pas d'un test ponctuel.
9. Les protocoles E1 à E7 randomisent l'ordre d'incarnation et l'attribution des identifiants, et
   consignent la graine de ce tirage en provenance (R3).
10. `station_busy` est décrit conformément au code, la réservation de station est nommée comme une
    exclusion réelle, et la règle d'occupation réelle est écrite : blocs et stations exclusifs,
    déplacement partagé (R4, R6).

---

## 8. Contradictions avec le contrat `2.0.0` — signalées, non corrigées

**X1 — `station_busy` est émis, alors que le contrat dit qu'il ne l'est pas.**
`API_CONTRACTS-2.0.0.md:292-294` : « le perdant échoue pour sa propre raison ; `blocked_by_other`,
`target_gone` et `station_busy` ne sont **pas** émis. » Or `CraftingSystem.cs:254` et `:302`
produisent `station_busy`, `CraftingSystemTests.cs:89` l'affirme, et la réservation dure la durée de
la recette. Sur `target_gone`, le contrat est exact (le code dit `source_not_found` ou
`block_already_mined`) ; sur `station_busy`, il est faux.

**X2 — « aucune résolution de conflit » en P3 est vrai de P3, faux du système.**
La table des phases (`:100`) décrit P3 comme un simple tri : exact. Mais la réservation de station
(`CraftingSystem.cs:296-306`) est une résolution de conflit, multi-tick, vivante dans le tick
courant. Un lecteur du contrat seul conclura qu'aucune exclusion n'existe.

**X3 — « le perdant échoue pour sa propre raison » ne couvre pas C4.**
Pour C4, la raison du perdant est la réservation d'un autre agent, pas son propre état. La phrase
du contrat est vraie pour C1, C3, C5, C6, C7 ; elle est fausse pour C4.

Ces trois points appartiennent au propriétaire du contrat : ils ne se corrigent pas dans ce
document, et aucune ligne de `API_CONTRACTS-2.0.0.md` n'est modifiée ici.

**Tranché le 10 décembre 2026** : X1 se corrige dans le texte, pas dans le code (R4) ; X2 et X3
se corrigent aussi par le texte, qui nomme la réservation de station comme une exclusion réelle.
Le mandat de cette passe ne couvre pas `API_CONTRACTS-2.0.0.md` : les corrections sont décidées et
listées en §11, pas appliquées.

---

## 9. Ce que ce document ne fait pas

- Il ne branche pas `ConflictArbitrator` et ne modifie aucun handler.
- Il enregistre la décision du 10 décembre 2026 (option B) ; il ne branche ni C ni D.
- Il ne lance aucun test, aucun build, aucune campagne : les effets sur les empreintes sont
  annoncés comme **non mesurés** quand ils le sont.
- Il ne recale aucune empreinte et ne touche ni `prism/content/*` ni les profils SYNE.
- Il ne corrige pas les trois contradictions du §8 : elles sont tranchées, pas réécrites (R4, §11).
- Il ne traite pas le cas du déplacement simultané sur une même case (§3.2) : non lu jusqu'au bout.

---

## 10. Décisions du propriétaire (10 décembre 2026)

Principe qui guide les sept décisions : **on ne change pas le moteur quand une campagne peut
corriger le biais ; on change le moteur seulement quand une expérience ne peut pas exister
autrement.** Aucune des sept expériences E1 à E7 n'est bloquée par ces décisions.

| # | Décision | Motif | Conséquence |
| :-- | :-- | :-- | :-- |
| R1 | **Option B** : statu quo, plus l'enregistrement de chaque conflit (revendiquants, gagnant, motif du perdant), sans changer la trajectoire | une campagne peut corriger le biais ; changer les gagnants n'est pas nécessaire à E1…E7 | C et D restent possibles, seulement si une expérience les exige, et alors dans la passe REV-39 |
| R2 | Le biais d'identifiant **s'écrit dans le contrat**, explicitement, avec sa distribution observée | il est réel ; un biais tu est un biais non interprétable | paragraphe à ajouter au §8 du contrat ; la distribution vient de l'enregistrement de R1 (§11) |
| R3 | **Règle de protocole** : l'ordre d'incarnation et l'attribution des identifiants sont randomisés dans les protocoles | sans cela, le biais est corrélé au traitement et E1 à E7 perdent leur validité | règle à écrire dans les protocoles de REV-08 ; tirage depuis la graine du run, consigné en provenance ; moteur inchangé |
| R4 | `station_busy` : **corriger le texte**, pas le comportement | le code est testé et utilisé par la campagne R1 ; le texte ne l'est pas | §8 du contrat : retirer `station_busy` des codes non émis, nommer la réservation de station comme exclusion multi-tick |
| R5 | Action différée écrasée : **documenter le fait et ajouter un compteur**, sans changer le comportement maintenant | le fait est réel et doit être visible ; le corriger changerait la trajectoire sans expérience qui l'exige | compteur exposé dans les métriques du host, hors flux de tick (donc sans empreinte) ; règle « une action en attente par agent » écrite au contrat |
| R6 | Deux agents sur la même case : **le partage est la règle**, propriété assumée du monde ; l'occupation exclusive existe pour les blocs (`agent_in_cell`) et pour les stations (`station_busy`), jamais pour le déplacement | le code a raison (Q-08, ADR-010) ; aucune métrique d'E1, E5 ni E7 ne lit une case, et interdire la case ajouterait un biais d'ordre sans rendre aucune mesure plus juste | règle écrite au contrat §10 ; aucun recalage d'empreinte, le point quitte REV-39 |
| R7 | **PRISM-055 est confirmé** comme ticket de référence | il couvre déjà l'arbitrage des intentions | la vérification GitHub reste à faire au moment de créer le ticket |

**Ce qui n'est pas décidé** : le branchement de `ConflictArbitrator` et l'arbitrage équitable
`(seed, tick, agentId)`. Ils restent hors périmètre de la `2.0.0`, comme le contrat l'écrit déjà
(`API_CONTRACTS-2.0.0.md:493`).

---

## 11. Suite — ce qui reste à écrire, hors de cette passe

Le mandat du 10 décembre 2026 couvre ce document, REV-04, le backlog et `DETERMINISM.md`. Les
corrections de contrat décidées ci-dessus ne sont donc **pas appliquées** ici.

| Fichier | Changement décidé | Décision |
| :-- | :-- | :-- |
| `docs/prism/API_CONTRACTS-2.0.0.md` §8 (l. 292-294) | retirer `station_busy` de la liste des codes non émis ; nommer la réservation de station comme une exclusion qui dure plusieurs ticks | R4 |
| même fichier, §8 | paragraphe sur le biais d'identifiant, avec sa distribution observée | R2 |
| même fichier, §3.3 / §8 | règle « une action en attente par agent » ; règle d'occupation « blocs et stations exclusifs, déplacement partagé » (§10, **écrite le 10 décembre 2026**) | R5, R6 |
| protocoles E1…E7 (REV-08) | randomisation de l'ordre d'incarnation et des identifiants, graine consignée | R3 |
| host PRISM | compteur de conflits et compteur d'actions différées écrasées, hors flux de tick | R1, R5 |
| passe REV-39 | seulement si C ou D est un jour exigée par une expérience | R1 |

---

## Constat de code — « une case par agent » (10 décembre 2026)

**Constat (10 décembre 2026)** : le déplacement ne tient aucune règle d'occupation exclusive.
`AgentLifecycleSystem.TryMoveOneStep` valide la cible contre `MovementGraph`, qui ne contient que
des blocs : la position des autres agents n'est jamais consultée. `TryMoveAdjacentToOneStep` et
l'ordre de déplacement (`StartMoveOrder`, `IssueMoveOrder`) écrivent la position par le même chemin,
sans contrôle d'occupation. Deux agents peuvent donc se tenir sur la même case sans refus, et rien
dans le host ne le rattrape.

**Décision du 10 décembre 2026 (R6 réécrite)** : le code a raison, le texte est faux. Le partage
d'une case est une **propriété assumée du monde**, déjà tranchée par Q-08 et ADR-010. L'occupation
exclusive existe pour les blocs (`agent_in_cell`) et pour les stations (`station_busy`), jamais pour
le déplacement. Le moteur n'est pas corrigé, aucune mesure d'E1, E5 ni E7 ne lit une case, et ce
point ne recale aucune empreinte : il quitte REV-39.

**Observations ajoutées sans changer la trajectoire** : `ConflictTraces` enregistre chaque conflit
de case (revendiquants, gagnant, motif) et compte les actions différées écrasées ;
`SharedCellCounter` compte les paires d'agents co-localisées, par tick. Ces compteurs ne sont lus
que par `/metrics`.

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 10 décembre 2026 | Préparation de REV-03 : état réel de l'arbitrage, dix situations de revendication, mesure du branchement, quatre options, trois contradictions signalées | REV-03 du backlog de revue |
| 10 décembre 2026 | Sept décisions du propriétaire enregistrées (R1 à R7) : option B, biais d'identifiant écrit au contrat, randomisation des identifiants en protocole, texte de `station_busy` corrigé, compteur d'actions différées, une case par agent, PRISM-055 confirmé | mandat du propriétaire du 10 décembre 2026 |
| 10 décembre 2026 | Traces de conflit et compteur d'actions différées écrasées implémentés (`ConflictTraces`, `/metrics`) ; constat de code : la règle « une case par agent » n'est pas tenue, écart porté en REV-39 | mandat du propriétaire du 10 décembre 2026 (R1, R5, R6) |
| 10 décembre 2026 | Test dédié des traces (`WorldTickHostTests.DispatchTracesContestedCellAndNamesTheClaimantItsActionServed`) : un conflit donne une trace complète, le gagnant est celui dont l'action a réussi, un tick sans conflit n'ajoute rien | mandat du propriétaire du 10 décembre 2026 (T7) |
| 10 décembre 2026 | R6 réécrite : le partage de case est la règle ; l'occupation exclusive se limite aux blocs et aux stations. Le point quitte REV-39 | décision du propriétaire du 10 décembre 2026, après constat de code |
| 10 décembre 2026 | Compteur de cases partagées (`SharedCellCounter`, exposé par `prism_shared_cell_pairs_total`, `prism_shared_cell_ticks_total` et `prism_shared_cell_pairs_last_tick`) et son test `SharedCellCounterTests.CountsOnePairWhenTwoAgentsShareACellAndNoneOtherwise` | la fréquence du partage manquait pour interpréter les runs |
