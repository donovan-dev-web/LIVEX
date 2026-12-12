# TESTING.md

**Composant** : SYNE
**Statut** : [STABLE]
**Dernière mise à jour** : 15 novembre 2026
**Dépend de** : `DETERMINISM.md`, `ARCHITECTURE.md`
**Source Monographie** : §7.1 (xUnit), Annexe J (jalons de validation, 160+ tests), Annexe I (benchmarks)

---

## 1. Objectif

Au relevé du **15 novembre 2026**, la suite exécutée compte **813 tests réussis : 600 Core + 213 Console**. Le pourcentage de couverture n'a pas été recalculé dans ce relevé ; les valeurs de couverture plus anciennes restent datées et ne doivent pas être lues comme une mesure du 15 novembre. Le relevé complet est dans le [statut transversal actuel](../governance/LIVEX-CURRENT-STATUS.md). La validation de la release V1 et ses compteurs détaillés sont conservés dans [`../governance/LIVEX-STATUS.md`](../governance/LIVEX-STATUS.md).

## 2. Stack de tests (Monographie §7.1)

- **xUnit** — framework de test.
- **XPlat Code Coverage** (Coverlet) — mesurer la couverture.
- CI : exécuté dans `ci.yml` GitHub Actions.

## 3. Périmètre des tests par système

| Système | Tests ciblés |
| :-- | :-- |
| Perception | rayon, plage de confiance, grille spatiale, perception étagée, **ligne de vue obstacle (ADR-013)**, ordre distance/id, obstacles observés |
| Pipeline BDI | boucle croyance→désir→intention à chaque tick, rotation, déterminisme inter-runs, blocage mouvement |
| Mémoire | décroissance exponentielle, purge au seuil 0.01, capacité 1000, éviction épinglée |
| Croyances | révision (alignement/conflit/sources différentes), expiration, plafond par snap |
| Besoins & Objectifs | seuils, filtrage de faisabilité, priorisation |
| Décision / Utilité (SYNE ph3) | formule complète, **bonus d'alignement ×1.2**, hystérésis (`actionSwitchMargin`), interruptions par besoin critique, **fréquence de délibération configurable**, **conflits de priorités force × confiance**, **DecisionRecord** |
| Actions (SYNE ph4) | catalogue déclaratif complet + échec déclaratif, exécution atomique (Eat/Drink/rest/mouvement), déplacement déterministe sans obstacle, **réserves globales** (consommation, clamp, copie), **déclencheur d'interruption centralisé** (faim→Eat/SeekFood, énergie→Rest, marge, cas nominal), seuils de besoins **≥ 50**, terminal Eat/Drink en pipeline, événement `action_completed` (API_CONTRACTS §2.2) |
| Communications (SYNE ph5) | portée + **ligne de vue**, **interception publique** (décision n°8), **coûts hérités configurables** (0.5+p×0.1 / 0.2+p×0.05, décision n°9), **confiance ajustée par le récepteur**, caps `maxSends`/`maxReceives`, **relais × 0.9/hop** + borne `maxHops` + anti-boucle, **déterminisme** (id SplitMix64, incompréhension, égalité inter-runs) — `CommunicationSystemTests` |
| Observabilité (SYNE-080) | format camelCase des messages (snapshot/event), épinglage et déterminisme d'émission, contrat `decision_made` + `action_completed` (avec réserves) + `message_sent`/`message_received` (contrats de livraison/réception) + `agent_died` ({cause, species}) + `agent_spawned` (parentage), `resources` peuplées (4 types dep. SYNE-070), `obstacles[]` (dep. SYNE-071), `season`/`seasonIndex` + `world.season_changed` (dep. SYNE-072), `territories[]` + `world.territory_membership_changed` (dep. SYNE-073), **engineVersion** ; **tests de fil WebSocket réels** (`Simulation.Console.Tests`) |
| Groupes (SYNE ph6) | cohésion confiance × affinité (lien = confiance **et** part commune), composantes union-find, **cycle de vie par correspondance exacte des membres** (turnover ⇒ dissolution [+refonte]), taille minimale, leader par confiance entrante (tie-break id), décisions pondérées + quorum, formation/dissolution/décision événements + snapshot `groups[]` — `GroupSystemTests` |
| Naissance & Héritage (SYNE ph6) | fusion consentie (min confiance réciproque ≥ seuil, paire d'id minimal, enfant médian clampé), allocation d'id croissante, naissances fusionnées post-boucle, `agent_spawned` (parentage), **dominance [0,1] parent exprimant**, **mutation déterministe** + bornes [0,2], seuil de salience configuré — `BirthSystemTests`, `InheritanceTests` |
| Groupes/Births (déterminisme ph6) | mêmes options + seed ⇒ même séquence de groupes/naissances en 200 ticks, seeds différents ⇒ divergences, événements groupes via contrat — `GroupBirthDeterminismTests` |
| Ressources | réserves globales SYNE-042 (initialisation, consommation, clamp, copie snapshot), épuisement |
| Cycle des ressources (SYNE-070, jalon U8) | minéral 4ᵉ réserve (défaut 0), régénération bornée par tick, **dégradation périodique** (`− rate × degradationTick` tous les `degradationTick`), non-négativité, déterminisme du cycle (deux répliques ⇒ mêmes niveaux), bornes `resources.*` validées — `ResourceStocksTests`, `SimulationOptionsValidatorTests` |
| Constructions / obstacles statiques (SYNE-071, U8) | config `world.obstacles` + `world.obstacleLayout[]` (défauts, chargement JSON, bornes `id`/`radius`/`x`/`y`, layout rejeté quand flag `false`) ; mutation dynamique : `AddObstacle` hors bornes / id dupliqué rejetés, révision incrémentée, trace `PlaceConstruction`/`RemoveConstruction` + drain `ClearEnvironmentChanges` ; **grille A\* re-rasterisable** : `Refresh()` purge le cache et re-rasterise (re-routage après pose, route rétablie après retrait, **no-op** quand rien n'a changé) ; observabilité : `world.construction_placed`/`world.construction_removed` drainés (Console end-to-end), snapshot `obstacles[]` additif, déterminisme non altéré — `WorldTests`, `AStarPathfinderTests`, `PathCacheTest`(s), `ConfigLoaderTests`, `SimulationOptionsValidatorTests`, `ObservabilitySensorTests`, `ObservabilityConstructionTests` |
| Persistance (jalon U8) | reprise bit-à-bit après SQLite (état monde+cognition+RNG), sauvegarde atomique des **11 tables** (PERSISTENCE.md §3, `PRAGMA user_version=2`), rotation `maxBackups`, reprise après crash au dernier `tick_states` — `PersistenceTests` |
| Contrôle HTTP (SYNE-113, U8) | serveur de contrôle :5181 piloté par API (_state machine_ `idle→running⇋paused→finished`) — **`ControlServerWireTests`** : start (`seed`/`maxTicks`) + `state=Running`, pause gèle le tick / resume reprend, reset régénère un `runId`, **non-intrusion** (run piloté tick-à-tick == run ininterrompu, bit-à-bit), 404 JSON sur action inconnue |
| Configuration / Validation (SYNE-100) | toutes les branches du `SimulationOptionsValidator` : bornes monde/débits, sauvegarde (`autoSaveEveryNTicks`, `maxBackups`), perception, communication (caps, portée, `maxHops`, coûts, incompréhension), besoins (rates/triggers/drifts), croyances (plafonds, décroissance), groupe (catalogue eat/drink/rest, merge, mortalité — la règle `collectiveAlignBonus` a été supprimée par l'arbitrage A0-3), A* (`cellSize`, `maxExpansionCells`, `cacheCapacity`), `null` — `Ph10ValidationCoverageTests` (**`SimulationOptionsValidator.cs` 100 %**) |
| Déterminisme | `DeterminismRegressionTests` (hash épinglé SYNE-015), auto-égalité, checksums ; **`Ph10DeterminismBaselineTests` (SYNE-102)** — journal d'état **complet** (positions, énergie, besoins, mémoire, confiance, groupes, naissances, décès) bit-à-bit pour seeds {12345, 7, 999}, divergence seed différente, baseline épinglée `0x072a488aa18c05eb` |
| Intégration boucle complète (SYNE-101) | **`ObservabilityChainedLoopTests`** — 150 ticks chaînés sans perte : 1 snapshot + 1 `tick_summary`/tick, ticks contigus 1..N, trames JSON valides, 6 sous-systèmes engagés (`decision_made`, `action_completed`, `message_sent`/`message_received`…) + au moins un événement social/population ; agents décédés absents des snapshots post-mortem |
| Performance | `PerceptionBenchmarkTests` (SYNE-012) — budget 10 ms/requête en CI ; **`ObjectPoolTests` + `TickBudgetTests` + `ScaleTargetsTests` (SYNE ph9)** — pooling actif, part computation ≥ 30 %, trajectoire non altérée, planchers anti-régression 50/500/1000, checksum bit-à-bit à l'échelle |

## 4. Tests de déterminisme (critiques)

- **Reproductibilité** : exécuter deux runs identiques → checksums identiques.
- **Reprise** : sauvegarder au tick N, charger, poursuivre → même trajectoire qu'un run ininterrompu (état RNG inclus).
- **Anti-triche** : vérifier que les entités ne voient jamais plus que leur rayon (observabilité partielle).

## 5. Tests de performance

- Les benchmarks (Annexe I) sont des **tests intégrés** : débit, mémoire, CPU.
- Seuil d'échec = objectifs de ticks/s (Annexe I.3).
- **Jalon ph9 (SYNE-090…093)** : `TickBudgetTests` (part computation ≥ 30 % @250 entités/50 ticks, collecte n'altère pas la trajectoire, golden épinglé `0x27fad50065d8c4a4`), `ObjectPoolTests` (Rent/Return, équilibre des buffers de tri), `ScaleTargetsTests` (planchers anti-régression **50 → ≥ 120 t/s, 500 → ≥ 30 t/s, 1000 → ≥ 20 t/s**, meilleur de 3 ; checksum d'état reproductible à 500 entités × 30 ticks). Les planchers retiennent une **marge × ~7 en-deçà des mesures réelles** (PERFORMANCE.md §9.4) pour absorber la contention CI.

## 6. Jalons de validation (Annexe J.2)

| Phase | Critère | Commande indicative |
| :-- | :-- | :-- |
| BDI+Perception | 50 ent., 1000 ticks, pas de crash ; **pipeline BDI testé (SYNE ph1)** | `dotnet test -c Release` ≥ 122 tests |
| Mémoire+Croyances | 50 ent., 2000 ticks, croyances divergentes | `dotnet test --filter "MemoryTests\|BeliefTests"` |
| Décision+Utilité | traits différents → décisions différentes | `dotnet test --filter "UtilityEvaluatorTests\|CognitionPipelineTests"` |
| Communication (SYNE ph5) | information locale (rayon), interception, relais ≤ 2 sauts | `dotnet test --filter "CommunicationSystemTests"` |
| Performance | micro-benchmark grille < budget CI ; **débits 50/500/1000 ≥ 120/30/20 t/s (ph9)** | `dotnet test --filter "PerceptionBenchmarkTests\|ScaleTargetsTests"` |
| Tests | **813 tests (600 Core + 213 Console) au 15 novembre 2026** (≥ 80 % requis, SYNE-100) ; couverture non recalculée dans ce relevé (dernière valeur datée : 94,01 %) ; jalons T0–T5 activés (SYNE-122) | `dotnet test --collect:"XPlat Code Coverage"` |
| Déterminisme (SYNE-102) | golden `0x27fad50065d8c4a4` + baseline d'état `0x072a488aa18c05eb` (journaux normalisés LF, indépendants de l'OS) | `dotnet test --filter "DeterminismRegressionTests\|Ph10DeterminismBaselineTests"` |
| Intégration (SYNE-101) | 150 ticks chaînés sans perte (contiguïté 1..N) | `dotnet test --filter "ObservabilityChainedLoopTests"` |
| Contrôle (SYNE-113) | pilotage HTTP :5181 non intrusif (run piloté == ininterrompu) | `dotnet test --filter "ControlServerWireTests"` |
| Jalons T0–T5 (SYNE-122) | T0 50/1000 sans crash + état valide déterministe ; T1 50/2000 croyances divergentes ; T2 traits → décisions différentes (situation identique) ; T3 info locale ; T4 reproductibilité benchmark ; T5 suite ≥ 160 tests | `dotnet test --filter "MilestoneT0T5Tests"` |
| Saisons (SYNE-072) | cycle déterministe (`At` : spring 0..359, summer 360..719, ...), initialSeason respectée, longueur 1 ; facteurs spring/summer/autumn/winter par ressource, invariants purs ; `ApplyLifecycle` factorisé (régénération 120/105/110/100, dégradation ≥ 0) ; traçage au tick exact (Run(10), longueur 4 → 2 changements, autumn) + drain ; désactivé ⇒ aucun événement ; déterminisme bit-à-bit (FNV ResourceLog) ; snapshot `season`/`seasonIndex` (summer/1) ; sérialiseur (autumn/2) ; événement `world.season_changed` typé {previous, current} ; validateur défauts + 6 branches invalides ; Console end-to-end (au tick du basculement, traversant l'émetteur, désactivé ⇒ silence) ; engineVersion 0.9.0 — `SeasonTests`, `ObservabilitySeasonTests` | `dotnet test --filter "SeasonTests\|ObservabilitySeasonTests"` |
| Territoires (SYNE-073) | layout/ordre de pose (`ApplyConfiguredLayout`), `AddTerritory` bornes/id unique, bord inclus (`distance ≤ radius`) ; Entered puis Left (ordre), accumulation + drain (`ClearTerritoryChanges`) ; désactivé ⇒ aucun suivi ; déterminisme bit-à-bit (FNV MembershipLog, 2 répliques même seed) ; snapshot `territories[]` (members triés, membre par ordre croissant) + vide si désactivé (`--disable territories`, actif par défaut depuis REV-73) ; sérialiseur JSON (`world.territory_membership_changed` {kind}) ; événement typé (agentId/targetId/value) ; validateur défauts + 6 branches invalides ; Console end-to-end (3 entités dans une zone géante au tick 1 → 3 `entered` drainés + snapshot `territories[]` traversant l'émetteur, désactivé ⇒ silence) ; engineVersion 0.10.0, checksums dorés inchangés (désactivé par défaut) — `TerritoryTests`, `ObservabilityTerritoryTests` | `dotnet test --filter "TerritoryTests\|ObservabilityTerritoryTests"` |

## 7. Convention d'écriture

- Test unitaire = comportement observable d'un sous-système avec données explicites (pas de mock hasardeux).
- Chaque test de décision fournit le `DecisionRecord` attendu (SYNE-030 à 033 : `MindState.LastDecisionRecord`).
- Les tests qui dépendent du hasard utilisent une **seed fixe** ; le tirage de conflit de priorités est **déterministe sans PRNG** (hash SplitMix64, `PriorityConflictResolver`).

---

## Points restés ouverts dans ce document
- Répartition numérique exacte des tests (par système) à établir lors de l'implémentation.
- Les tests d'un ancien client de rendu ont disparu avec lui, retirés le
  12 décembre 2026 ; ils n'ont jamais fait partie de la suite SYNE. Les tests de l'adaptateur
  V2 (`PrismObservationMapperTests`, `PrismCoupledRunnerTests`) appartiennent à
  la suite SYNE. La suite de `syne-mock` a disparu avec le module (12 décembre
  2026) : elle validait les contrats simulés du mock, jamais l'équivalence de ses
  algorithmes avec SYNE.
| Livres (SYNE-121) | Coût d’écriture débité, tick poinçonné, lecteurs distincts, mutation tracée, désactivation par défaut, snapshot et reprise, événements console `world.book_written`/`world.book_read` — `SimulationLoopTests`, `ObservabilityTerritoryTests` | `dotnet test --filter "FullyQualifiedName~Books"` |
