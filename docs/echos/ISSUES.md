# ISSUES.md

**Composant** : ECHOS
**Statut** : [STABLE]
**Dernière mise à jour** : 15 novembre 2026
**Dépend de** : `ISSUES.md` (racine, conventions), `KANBAN.md` (governance), `ROADMAP.md` ECHOS
**Source Monographie** : Annexe K (feuille de route V2), §4.10.3 (règle d'or), §9.6.4 (issues ADR)

---

## 1. Objectif

Ce document est le **backlog complet des issues du composant ECHOS**, conçu pour être la **source unique de création des cartes du tableau Kanban** (`../governance/KANBAN.md`). Il couvre la réalisation **de A à Z** d'ECHOS : consommation des contrats SYNE, ingestion, les 7 moteurs de métriques, indicateurs d'émergence, API REST, logging, analyse causale, comparaison expérimentale et tests.

> **Périmètre mis à jour (5 octobre 2026, ADR-007)** : les issues d'**interface
> Écrans** (React/Vite) et de **shell Electron** ne font plus partie du composant
> ECHOS — elles sont **retirées**, et les cartes livrées ci-dessous sont conservées
> comme historique. La présentation appartient désormais au Launcher (consoles de
> logs, fenêtre d'analyse) et se suit dans `../launcher/ISSUES.md`.

Chaque issue est **prête à être copiée** dans un système d'issues (GitHub/GitLab) avec son **titre**, son **label**, son **milestone**, sa **priorité**, ses **dépendances** et son **critère d'acceptation** — conformément aux règles de `../governance/ISSUES.md` (types, cycle de vie) et aux colonnes du Kanban.

## 2. Règle d'application (cohérence avec SYNE)

ECHOS **observe et analyse** ; il ne **modifie pas** le phénomène mesuré (Monographie §4.10.3 — règle d'or : *« l'instrument d'observation ne doit pas transformer le phénomène étudié »*). En conséquence :

- Toute issue ECHOS qui lit l'état SYNE via WebSocket :5180 / HTTP :5181 doit rester **non intrusive** : aucune écriture dans le monde observé.
- Les contrats de transport sont **hérités** de SYNE (`API_CONTRACTS.md` SYNE, `COMMUNICATION_PROTOCOL.md` §2.4) : ECHOS se cale dessus, il ne les redéfinit pas.
- La **persistance d'analyse** (SQLite + Parquet) est **séparée** de la persistance de référence SYNE (Annexe L).

---

## 3. Backlog — réalisation A → Z d'ECHOS

Chaque sous-section = un milestone (aligné sur `ROADMAP.md` ECHOS, jalons J1–J5). Colonnes : ID · Titre · Labels · Priorité · Dépend de · Critère d'acceptation.

### Milestone ph0 (echos) — Fondation & stack

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-001 | Décision applicative ECHOS (ADR-001 ECHOS) : FastAPI + React/Vite web local | `type/governance`, `component/echos`, `type/docs` | P0 | ADR-001 ECHOS, `VISION.md`, Monographie §4.2.1 | ADR-001 accepté : stack = FastAPI (PAS Django) + React/TypeScript web local servie par FastAPI (V0.1) ; **shell Electron conservé, implémentation différée à un horizon ultérieur** (post-V0.1) ; divergence vs Monographie documentée dans `ARCHITECTURE.md` ECHOS |
| ECHOS-002 | Structure monorepo `echos` (API, analyse, moteurs, UI, tests) | `type/feature`, `component/echos` | P0 | ECHOS-001 | Monorepo découpé ; chaque sous-composant buildable et testable séparément |
| ECHOS-003 | Outillage CI/tests (pytest, couverture, golden files) | `type/test`, `component/echos` | P0 | ECHOS-002, `TESTING.md` ECHOS | Pipeline pytest vert ; couverture instrumentée ; golden files versionnés |
| ECHOS-004 | Contrats d'ingestion hérités (WebSocket 5180 / HTTP 5181 SYNE) | `type/feature`, `component/echos`, `component/syne` | P0 | `../syne/API_CONTRACTS.md`, `COMMUNICATION_PROTOCOL.md` §2.4 (SYNE) | Client WebSocket 5180 + contrôle HTTP 5181 opérationnels ; déterminisme de réception |

### Milestone ph1 (echos) — Ingestion & stockage

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-010 | Consommateur WebSocket 5180 (snapshot + événements) — **LIVRÉ (issue #367, PR E1, U1)** | `type/feature`, `component/echos`, `component/syne` | P0 | ECHOS-004, ADR-001 ECHOS | Consommation des `snapshot`/`event` ; tick aligné sur la boucle SYNE — ✓ `aligned_ticks`/`TickSegment` (1 snapshot + événements par tick, refus des désalignements), modèles alignés sur l'émetteur V0.1, tests serveur WebSocket réel in-process, smoke E2E SYNE→ECHOS documenté |
| ECHOS-011 | Agrégation incrémentale (séries temporelles) — **LIVRÉ (issue #368, PR E2, U1)** | `type/feature`, `component/echos` | P0 | ECHOS-010 | Agrégation par tick sans perte ; sous-échantillonnage paramétrable — ✓ `TickRecord.from_segment`/`summarize` (1 résumé par tick, `sample_every`), `downsample(records, every)` en lecture, réductions déterministes testées |
| ECHOS-012 | Schéma SQLite d'analyse (Annexe G / Annexe L ECHOS) — **LIVRÉ (issue #369, PR E2, U1)** | `type/persistance`, `component/echos` | P0 | ECHOS-010, `ARCHITECTURE.md` ECHOS §3 | Schéma stable ; tables d'analyse distinctes des tables SYNE — ✓ `AnalyticsStore` SQLite (tables `runs`/`tick_summaries`/`events_log` + `_meta`), `SCHEMA_VERSION`, FK activées, dump du schéma versionné et testé |
| ECHOS-013 | Série Parquet (séries lourdes) — **LIVRÉ (issue #370, PR E2, U1)** | `type/persistance`, `component/echos` | P1 | ECHOS-012 | Séries lourdes en Parquet ; jointure SQLite↔Parquet cohérente — ✓ `agent_rows`/`write_agent_series`/`read_agent_series` (pyarrow snappy), `coherence_errors` sur la clé `(run_id, tick)` jointe à `tick_summaries` |

### Milestone ph2 (echos) — Moteurs de métriques (7 moteurs)

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-020 | Moteur 1 — CognitiveDiversityMetrics (diversité cognitive) — **LIVRÉ (issue #371, PR ECHOS, U2)** | `type/feature`, `component/echos` | P0 | ECHOS-011, `METRICS_SPEC.md` §2 | 8 métriques (§2) calculées → croyances/objectifs/intentions — ✓ entropie de Shannon (faits), désaccord majoritaire, variance de confiance, convergence des objectifs, expression des traits |
| ECHOS-021 | Moteur 2 — InformationPropagationMetrics (propagation) — **LIVRÉ (issue #372, PR ECHOS, U2)** | `type/feature`, `component/echos` | P0 | ECHOS-011, `METRICS_SPEC.md` §3 | 5 métriques : volume, diffusion, dégradation, sauts, centralité — ✓ événements `message_sent` (ADR-004), diffusion 80 %, perte 10 %/saut |
| ECHOS-022 | Moteur 3 — SocialComplexityMetrics (complexité sociale) — **LIVRÉ (issue #373, PR ECHOS, U2)** | `type/feature`, `component/echos` | P0 | ECHOS-011, `METRICS_SPEC.md` §4 | 7 métriques : confiance, variance, densité, clustering, centralité, communautés — ✓ graphe de confiance, communautés par **propagation d'étiquettes déterministe** (§4, écart Louvain documenté) |
| ECHOS-023 | Moteur 4 — GoalConvergenceMetrics (convergence objectifs) — **LIVRÉ (issue #374, PR ECHOS, U2)** | `type/feature`, `component/echos` | P1 | ECHOS-011, `METRICS_SPEC.md` §5 | Alignement/divergence des objectifs ; entropie de distribution — ✓ alignement global, entropie, potentiel de coopération Σp², `GoalTypeCounts` |
| ECHOS-024 | Moteur 5 — FeedbackLoopDetector (boucles de rétroaction) — **LIVRÉ (issue #375, PR ECHOS, U2)** | `type/feature`, `component/echos` | P1 | ECHOS-011, `METRICS_SPEC.md` §6 | Cycles action→conséquence→décision détectés (fenêtre 100 ticks + fréquence > 2) — ✓ heuristique fenêtre glissante `history` (défaut 100 ticks), seuil > 2, facteur d'amplification, boucles critiques > 1,5× |
| ECHOS-025 | Moteur 6 — ResourceSustainabilityMetrics (durabilité ressources) — **LIVRÉ (issue #376, PR ECHOS, U2)** | `type/feature`, `component/echos` | P2 | ECHOS-011, `METRICS_SPEC.md` §7 | Surexploitation / épuisement / régénération mesurés — ✓ ratio dispo/consommation (`resource_consumed`), `CriticalityPoints` < 20 %, `RecoveryTime` sur historique |
| ECHOS-026 | Moteur 7 — GroupDynamicsMetrics (dynamique de groupes) — **LIVRÉ (issue #377, PR ECHOS, U2)** | `type/feature`, `component/echos` | P2 | ECHOS-011, `METRICS_SPEC.md` §8 | Formation/dissolution de groupes ; stabilité des coalitions — ✓ communautés du graphe de confiance, `group_formed`/`group_dissolved`, taux par 1000 ticks |
| ECHOS-027 | Golden files des 7 moteurs (jalon J2) — **LIVRÉ (issue #378, PR ECHOS, U2)** | `type/test`, `component/echos` | P0 | ECHOS-020→026, `METRICS_SPEC.md` | Scores bit-à-bit identiques entre runs à seed égale ; golden files 18+ tests — ✓ `fixtures/snapshot_analysis.json` + `golden/analysis_golden.json`, `test_j2_determinism.py` (rejeu bit-à-bit de 2 runs, dernier tick == golden), **115 tests**, couverture 98,2 % |

### Milestone ph3 (echos) — Indicateurs d'émergence

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-030 | Indice d'émergence composite [0,1] — **LIVRÉ (issue #379, PR ECHOS, U3)** | `type/feature`, `component/echos` | P0 | ECHOS-027, `EMERGENCE_INDICATORS.md` | Score dans [0,1] ; stable entre runs identiques (jalon J3) — ✓ moteur `EmergenceIndicators` (`emergence.py`) : `EmergenceScore` pondéré (0.15/0.15/0.10/0.15/0.20/0.25, Σ=1.0) clampé [0,1], `DiffusionSpeed_Norm = clamp(1 − InformationDiffusionSpeed/100, 0, 1)`, valeur de référence **0.7585336** ; **preuve J3** `test_j3_determinism.py` (rejeu bit-à-bit + bornes) |
| ECHOS-031 | Auto-détection de phénomènes émergents — **LIVRÉ (issue #380, PR ECHOS, U3)** | `type/feature`, `component/echos` | P1 | ECHOS-030, `EMERGENCE_INDICATORS.md` | Détection automatique ; trace des signaux déclencheurs — ✓ `DetectedPhenomena` : 5 phénomènes (CommunityFormation, FeedbackLoops, CollectiveCoordination, InformationBottleneck, OrganizationalDynamics) avec **trace des signaux déclencheurs** `[{metric, value, threshold}]` ; seuils strictes (> 2 / > 5 / > 0.7 / > 0.3 / > 5 ET > 0.1) ; ordre d'émission stable |
| ECHOS-032 | Mesures d'émergence vs règle d'or §4.10.3 — **LIVRÉ (issue #381, PR ECHOS, U3)** | `type/obs`, `component/echos` | P1 | ECHOS-030, Monographie §4.10.3 | Les scores ne sont jamais présentés comme preuve d'intelligence ; disclaimer documenté — ✓ constante `DISCLAIMER` (invariant émise par le moteur, « jamais une preuve de l'existence d'une intelligence ou d'une société »), testée ; alignement `LIMITATIONS.md` §3 |
| ECHOS-033 | Indicateurs de complexité & d'imprévisibilité — **LIVRÉ (issue #382, PR ECHOS, U3)** | `type/feature`, `component/echos` | P2 | ECHOS-030, `EMERGENCE_INDICATORS.md` | Complexité + imprévisibilité mesurées ; non régression — ✓ `SystemComplexity = (BeliefDiversity + GoalDiversity + InformationDiffusionSpeed)/3` ; **`UnpredictabilityIndex = LoopStrength × DecisionDiversity`** (décision documentée : `DecisionVariability` n'existe pas dans les moteurs — résolue [OUVERTE] via `DecisionDiversity`, `EMERGENCE_INDICATORS.md` §5) ; non-régression 7 moteurs (série 120 → 146) |

### Milestone ph4 (echos) — API REST

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-040 | API REST de base (FastAPI, port 5000) — **LIVRÉ (issue #383, PR ECHOS, U4)** | `type/feature`, `component/echos` | P0 | ECHOS-012, `API_REST.md` ECHOS | Endpoints `/api/runs`, `/api/runs/{id}` opérationnels — ✓ `GET /api/runs` (liste + bornes de ticks) et `GET /api/runs/{id}` (métriques complètes latest + phénomènes) ; 404 run inconnu, 503 sans base (`ECHOS_ANALYTICS_DB`) |
| ECHOS-041 | Métriques & export (`/metrics`, `/export`) — **LIVRÉ (issue #384, PR ECHOS, U4)** | `type/feature`, `component/echos` | P0 | ECHOS-040, ECHOS-012, `API_REST.md` | Métriques JSON/CSV ; export reproductible — ✓ séries `/metrics` (filtres `engine`/`metric`, `?every=N`, `latest`), `/export` JSON trié + CSV RFC 4180, **export = f(store) seul** (aucun horodatage → deux appels identiques) |
| ECHOS-042 | Croyances & relations observées (`/beliefs`, `/relationships`) — **LIVRÉ (issue #385, PR ECHOS, U4)** | `type/feature`, `component/echos`, `component/syne` | P1 | ECHOS-040 | Accès lecture des croyances/confiance par entité, sans intrusion — ✓ `/beliefs/{agentId}` et `/relationships/{agentId}` sur le contexte `agents` du tick le plus récent ; lecture seule (règle d'or), 404 entité inconnue |
| ECHOS-043 | Groupes & phénomènes émergents exposés — **LIVRÉ (issue #386, PR ECHOS, U4)** | `type/feature`, `component/echos` | P1 | ECHOS-040, ECHOS-031 | Groupes actifs + phénomènes détectés via API — ✓ contexte `groups` (communautés par étiquettes, membres + taille) et `phenomena` (`DetectedPhenomena` + `Disclaimer`) écrits à l'ingestion puis exposés |
| ECHOS-044 | Sous-échantillonnage & cache de séries — **LIVRÉ (issue #387, PR ECHOS, U4)** | `type/perf`, `component/echos` | P1 | ECHOS-041, `PERFORMANCE.md` ECHOS | Séries longues servies sans mémoire explosive ; cache validé — ✓ `?every=N` index-based ; `SeriesCache` LRU borné (256) thread-safe, invalidé par `AnalyticsStore.ingest_version` (testé : réutilisation puis recalcul après écriture) |
| ECHOS-045 | Couverture API ≥ 80 % (jalon J5) — **LIVRÉ (issue #388, PR ECHOS, U4)** | `type/test`, `component/echos` | P0 | ECHOS-040→044, `TESTING.md` ECHOS | 80 %+ des endpoints testés ; golden files maintenus — ✓ `test_api_routes.py` (15 tests : contrat complet, 404/422/400/503) + store v2 + pipeline étendus ; couverture totale **98,2 %**, exports reproductibles testés (J5) |

### Milestone ph5 (echos) — Logging & instrumentation

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-050 | Logging structuré (JSON) des métriques — **LIVRÉ (issue #389, PR ECHOS, U5)** | `type/feature`, `component/echos` | P0 | ECHOS-011, `LOGGING_INSTRUMENTATION.md` ECHOS | Événements structurés (3 niveaux : structuré/traces/texte) — ✓ package `echos/instrumentation` (ECHOS ph5) : `EchosLogger` JSONL déterministe (`sort_keys`, compact) `logs/structured-<run>.jsonl` + `profilage-<run>.jsonl` + `decision-traces-<run>.jsonl`, logs texte taggés `[SSE-V2]` (`ECHOS_LOG_DIR`), contextes `profiling` par tick ; journalisation branchée au pipeline (`consume(logger=...)`) |
| ECHOS-051 | Trace des décisions SYNE consommées — **LIVRÉ (issue #390, PR ECHOS, U5)** | `type/obs`, `component/echos`, `component/syne` | P1 | ECHOS-050, `../syne/COGNITIVE_ARCHITECTURE.md` §3.4.10 | Traces `decision_traces` disponibles pour analyse causale — ✓ table `decision_traces` (schéma v3) + `build_decision_trace` (fusion BDI : `chosen_action`/`utility`/`deliberated`/`interrupted`/`cause`/`beliefs_count`/`goals_count`/`memory_count`/`needs`) ingérées depuis les événements `decision_made` ; endpoint `GET /api/runs/{run_id}/decisions` (tri `(tick, agent_id)`, reproductible) ; `ConsumeResult.decision_traces_written` |
| ECHOS-052 | Profilage des moteurs — **LIVRÉ (issue #391, PR ECHOS, U5)** | `type/perf`, `component/echos` | P1 | ECHOS-027, `LOGGING_INSTRUMENTATION.md` | Coût par moteur tracé ; budgets respectés (§performance) — ✓ `ProfileMarkers` (8 moteurs), `compute_all_profiled` bit-à-bit identique à `compute_all` (déterminisme ECHOS-027) ; contexte `profiling` + JSONL ; budgets V0.1 calibrés en garde-fou CI (cibles issues de la fixture, pas des sims réelles) |

### Milestone ph6 (echos) — Analyse causale

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-060 | Décision calcul causal (ADR-002 ECHOS) : hors ligne sur traces — **LIVRÉ (issue #215, PR ECHOS, U6)** | `type/governance`, `component/echos`, `type/docs` | P0 | ADR-002 ECHOS, `CAUSAL_ANALYSIS.md` | ADR-002 accepté : calcul déterministe hors ligne (PAS temps réel) — ✓ `adr/ADR-002-mode-calcul-causal.md` **[Accepted]** ; `causal.build_chain` lit `decision_traces`/`events_log`/contexte — aucun calcul sur le flux temps réel |
| ECHOS-061 | Reconstruction de chaînes causales — **LIVRÉ (issue #216, PR ECHOS, U6)** | `type/feature`, `component/echos` | P1 | ECHOS-060, ECHOS-051, `CAUSAL_ANALYSIS.md` | Chaîne Action←Intention←Objectif←Besoin←Croyance←Mémoire←Perception reconstruite — ✓ `echos/analysis/causal.py::build_chain` (7 couches, 1 nœud/couche, multiples agrégés dans `detail`, couche vide → `—`) ; `tick` optionnel (dernière décision) ; endpoint `GET /api/runs/{id}/causal-chains/{agentId}` ; déterminisme + troncature signalée |
| ECHOS-062 | Détection de boucles causales (cycles) — **LIVRÉ (issue #217, PR ECHOS, U6)** | `type/feature`, `component/echos` | P2 | ECHOS-061, `CAUSAL_ANALYSIS.md` §4.5.3 | Cycles marqués ; profondeur d'affichage limitée — ✓ récurrence de l'action aux ticks précédents (`cycles[].ticks`), duplicat intra-chaîne arrêté au seuil du retour ; `depth` borné [1, `max_depth`=12] (défaut 7), `truncated` signalé |
| ECHOS-063 | Cache & invalidation des analyses causales — **LIVRÉ (issue #218, PR ECHOS, U6)** | `type/perf`, `component/echos` | P2 | ECHOS-061 | Cache des résultats ; invalidation après re-run (déterminisme) — ✓ `CausalCache` LRU borné (256, thread-safe) invalidé sur `AnalyticsStore.ingest_version` — un re-run du même run re-analyse (réponse reproductible) |

### Milestone ph7 (echos) — Comparaison expérimentale

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-070 | Comparaison de runs (`/api/compare`) — **LIVRÉ (PR ECHOS, U7)** | `type/feature`, `component/echos` | P1 | ECHOS-041, `EXPERIMENT_COMPARISON.md` | Comparaison bit-à-bit / seed différente reproductible — ✓ `GET /api/compare?run_a=&run_b=` : `is_reproducible` (même seed ∩ même version ∩ empreinte SHA-256 du contenu canonique) + `bit_identical` ; divergence de seed détectée (déterminisme SYNE : runs de seed différente non reproductibles) |
| ECHOS-071 | Métriques de reproductibilité — **LIVRÉ (PR ECHOS, U7)** | `type/feature`, `component/echos` | P1 | ECHOS-070, `METRICS_SPEC.md` | Méta-métriques stables entre runs (déterminisme ECHOS) — ✓ `ReproducibilityScore` = `1.0 − (CognitiveDiff + SocialDiff)/2`, `CognitiveDiff`/`SocialDiff` = L2 normalisées sur croyances/confiance (functions pures, clés triées) ; `test_compare.py` (stabilité entre appels, distributions comparables entre populations) |
| ECHOS-072 | Format d'export comparatif (CSV/JSON) — **LIVRÉ (PR ECHOS, U7)** | `type/feature`, `component/echos` | P2 | ECHOS-070 | Export uniforme pour analyse hors ligne — ✓ `format=csv` (`tick,engine,metric,run_a,run_b,diff` alignés) et `format=json` (métadonnées + distances + séries) ; 11 tests `test_compare.py` |

### Milestone ph8 (echos) — Interface intégrée (Écrans web) — **RETRAITÉ (ADR-007, 05/10/2026)**

> Ce qui suit est **historique** : `echos-ui` (React/Vite) a été supprimé — voir
> la note de périmètre en §1 et le milestone ph10 ci-dessous.

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-080 | Interface web locale React/Vite (V0.1) — **LIVRÉ (PR UI, U7)** | `type/feature`, `component/echos` | P0 | ADR-001 ECHOS | Interface servie par FastAPI (dev Vite, build statique) ; communique avec l'API locale — ✓ `echos-ui` (les 6 Écrans A→F, React + Vite + TypeScript), proxy `/api` + `/health`, build `tsc -b` ; run sélectionnable, pilier live WS :5180 ; shell Electron conservé à l'horizon ultérieur (post-V0.1) |
| ECHOS-081 | Vue métriques temps réel (WebSocket 5180) — **LIVRÉ (PR UI, U7)** | `type/obs`, `component/echos` | P0 | ECHOS-080, ECHOS-011 | Métriques à jour en continu, sans figer l'exécution SYNE — ✓ Écran A (KPICards `latest` + timeline `?every=`) et Écran D onglet Métriques (8 moteurs) ; état SYNE/tick via WS :5180 (sous-échantillonnage `?every=N` à la lecture) |
| ECHOS-082 | Vue croyances & confiance — **LIVRÉ (PR UI, U7)** | `type/feat`, `component/echos` | P1 | ECHOS-080, ECHOS-042 | Croyances de l'entité + confiance inter-entités visualisées — ✓ `AgentInspector` (`/beliefs/{agentId}`, `/relationships/{agentId}`) sur Écrans B/C |
| ECHOS-083 | Vue réseaux sociaux (graphe) — **LIVRÉ (PR UI, U7)** | `type/feature`, `component/echos` | P1 | ECHOS-080, ECHOS-022 | Graphe de confiance mis à jour ; communautés affichées (propagation d'étiquettes déterministe, METRICS_SPEC.md §4) — ✓ Écran C, graphe force-directed (`echarts`), sondage 2 s, sélection → inspecteur |
| ECHOS-084 | Vue calibration / budget — **LIVRÉ (PR UI, U7)** | `type/feature`, `component/echos` | P1 | ECHOS-080 | Calibration des valeurs ECHOS paramétrable via interface — ✓ Écran E (calibration + budget, relais ECHOS→SYNE :5181) |
| ECHOS-085 | Contrôle du moteur depuis Écrans — **LIVRÉ côté UI (PR UI, U7) — finalisation U8** | `type/feature`, `component/echos`, `component/syne` | P2 | ECHOS-080, HTTP :5181 SYNE | Pilotage non intrusif via HTTP :5181 (démarrage/arrêt, éviter d'écrire dans le monde) — ✓ Écran E, `controlClient` relayé ECHOS→SYNE :5181 (start/pause/resume/reset), jamais en direct ; ✓ cible SYNE-113 livrée (jalon U8) — serveur de contrôle :5181 (`--serve`), interop vérifiée contre le vrai `ControlClient` (start/pause/resume/reset + status) |

### Milestone ph9 (echos) — Tests & couverture

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-090 | Suite de tests ECHOS — **LIVRÉ (U8)** | `type/test`, `component/echos` | P0 | ECHOS-045, ECHOS-027 | ✓ Tests unitaires/API/golden ; couverture mesurée ≥ 80 % (96,01 % sur la suite U8). |
| ECHOS-091 | Intégration SYNE↔ECHOS V1 — **LIVRÉ au niveau contrat (U8)** | `type/test`, `component/echos`, `component/syne` | P1 | ECHOS-090 | ✓ Test CI lance le SYNE réel, ingère ses snapshots/événements WebSocket, persiste et vérifie les API/rapport de calibration. Cette validation historique ne couvre pas l'ingestion du flux PRISM V2 ; celle-ci est suivie séparément par ECHOS-120. |
| ECHOS-092 | Non-régression des indicateurs — **LIVRÉ (U8)** | `type/test`, `component/echos` | P0 | ECHOS-030 | ✓ Baselines V0.1 et goldens vérifiés par les tests de métriques et API ; score inchangé sur données de référence. |

### Milestone ph10 (echos) — Shell de bureau (Electron) — **RETRAITÉ (ADR-007, 05/10/2026)**

> Ce qui suit est **historique** : `echos-desktop`, `echos-ui` et le workflow
> `echos-desktop.yml` ont été supprimés le 5 octobre 2026.

| ID | Titre | Labels | Prio | Dépend de | Critère d'acceptation |
| :-- | :-- | :-- | :-- | :-- | :-- |
| ECHOS-100 | Shell Electron — processus principal — **LIVRÉ** | `type/feature`, `component/echos` | P0 | ECHOS-080, ECHOS-045 | ✓ `echos-desktop/electron/main.js` : port local libre, backend Python lancé en enfant, attente de `/health`, fenêtre ouverte sur l'origine locale, arrêt du backend à la fermeture, `contextIsolation`/`sandbox` actifs. |
| ECHOS-101 | Interface servie par FastAPI (repli SPA) — **LIVRÉ** | `type/feature`, `component/echos` | P0 | ECHOS-100 | ✓ `create_app(ui_dist=…)` + `echos/server.py` (`echos-serve`) : build `echos-ui/dist` monté à la racine avec repli `index.html` (routeur React), routes `/api/*` prioritaires ; mêmes origine, sans CORS. |
| ECHOS-102 | Empaquetage PyInstaller du backend (*onedir*) — **LIVRÉ** | `type/build`, `component/echos` | P0 | ECHOS-101 | ✓ `echos-desktop/backend/echos-server.spec` + `scripts/build-backend.mjs` : binaire `echos-server` autonome (uvicorn/websockets/pyarrow collectés), smoke test `/health` en CI. |
| ECHOS-103 | Packaging `.deb`/`.exe` (electron-builder) + CI — **LIVRÉ** | `type/build`, `component/echos` | P0 | ECHOS-102 | ✓ `electron-builder.yml` (deb + NSIS), `extraResources` backend+UI, workflow `echos-desktop.yml` matrice `ubuntu`/`windows`, artefacts attachés sur tag `echos-v*` (`ADR-003`). |
| ECHOS-120 | **Ingestion de production du flux de lecture PRISM** — **LIVRÉ (P10)** | `type/feature`, `component/echos` | P0 | contrat PRISM 1.0.0 | ✓ `POST /ingest/prism` branche `ingest_prism_run` sur un flux `/data/read` réel (plus seulement les tests) : `PrismRunIngestor` écrit par lots bornés, `append_prism_read_envelopes` valide la continuité contre la base, ignore les séquences déjà stockées (reprise après coupure idempotente) et vérifie l'identité du run (`seed`, `contentHash`, propriétaire). Schéma SQLite **v9**. Un run PRISM produit donc en base les enveloppes validées, indexées par `runId`, `sequence` et `contentHash`, restituées par `GET /api/runs/{id}/prism-stream`. Preuves : `test_prism_ingestion.py` (lot + reprise, rejeu idempotent, trou refusé sans snapshot, identité refusée, borne `max_envelopes`, API). |
| ECHOS-121 | **Refonte du moteur 6 sur les données PRISM** (stocks, production, usure) — **LIVRÉ (P10)** | `type/feature`, `component/echos` | P0 | ECHOS-120 | ✓ Moteur `PrismResourceMetrics` (`analysis/prism_projection.py`) alimenté par l'enveloppe `metrics` et les inventaires d'entités : stocks par agent/conteneur/sol et leurs parts, matière créée/détruite par `ruleId`, bilan net, matière détruite par usure, structures, réservations, effets actifs, échecs. Aucune réserve globale SYNE V1 n'est réutilisée ; l'usure reste **non mesurée** tant qu'aucune règle d'usure n'est comptabilisée (un 0 mesuré affirmerait « aucune usure »). Preuves : `test_prism_metrics.py` (valeurs exactes, usure non mesurée, absence d'enveloppe). |
| ECHOS-122 | **Indicateurs** : coopération, spécialisation, infrastructures, inégalité de stocks — **LIVRÉ (P10)** | `type/feature`, `component/echos` | P0 | ECHOS-120, ECHOS-121 | ✓ Moteur `PrismCooperationMetrics` sur `AgentEntitySnapshot.Inventory`, `item_transferred`, contributions de chantier et `metrics.structures`, sans modification du contrat : `CooperationIndex`, `SpecializationIndex`, `InfrastructureIndex`, `StockInequalityIndex` (+ `TransferEvents`, `TransferVolume`, `ContributionEvents`, `ActiveStructureEffects`, `AgentStockSample`). `GET /api/runs/{id}/prism-indicators` expose valeurs, provenance à trois états (`measured` / `observed_zero` / `absent`) et incertitude de couverture (`AgentStockSample`, `StructureCount`). Preuves : `test_prism_metrics.py` (un cas par indicateur, provenance absente vs zéro observé, rejeu complet) et rejeu idempotent. |
| ECHOS-123 | **Comparaison de runs** avec `contentHash` et premier tick de divergence — **LIVRÉ (P10)** | `type/feature`, `component/echos` | P1 | ECHOS-120 | ✓ `GET /api/prism/compare?run_a=&run_b=` (`analysis/prism_compare.py`) compare les flux conservés par `contentHash`, `seed`, nombre d'enveloppes et **premier tick de divergence**, en nommant le champ (`sequence`, `tick`, `kind`, `payload` ou `missing_envelope`). Un run sans flux PRISM est refusé (404) au lieu de produire un faux « identique ». Preuves : `test_prism_compare.py` (identiques → divergence nulle, contenu/tick/type/longueur divergents, surface HTTP). |
| ECHOS-130 | **Pipeline d'ablation** (profils, ≥ 5 graines, statistiques) — **reporté après l'implémentation complète** | `type/experiment`, `component/echos` | P2 | ECHOS-122, PRISM-101 | Profils d'ablation rejoués sur ≥ 5 graines et 10 000 ticks ; tableaux et tests statistiques archivés |

> **Intégration PRISM V2 (15 novembre 2026).** Les tickets `ECHOS-120…123` et `ECHOS-130` sont la reprise sous identifiants propres des tickets V2 autrefois notés `ECHOS-100…103` / `ECHOS-110` dans la documentation PRISM, qui collisionnaient avec le packaging bureau ci-dessus. Depuis le lot **P10**, l'ingestion PRISM a un appelant de production (`POST /ingest/prism`), les moteurs `PrismResourceMetrics` / `PrismCooperationMetrics` projettent les enveloppes conservées, et la comparaison de runs est exposée. `ECHOS-130` (ablations) reste **reporté après l'implémentation complète** : il suppose des profils et la pile entière orchestrée.

## 4. Règles de suivi (Kanban)

- Toute carte `ECHOS-*` doit avoir **exactement 1 milestone** (`milestone/echos-ph0`…`ph9`, `milestone/v0.1`, `milestone/v1`) et **≥ 1 label de type** (`type/*`).
- Chaque carte porte la colonne Kanban correspondante à son état (Backlog → Todo → In Progress → In Review → Done, `KANBAN.md` §2).
- Une carte ne passe en **In Review** qu'avec une PR référençant l'issue (`Closes #ECHOS-*`).
- Une carte ne passe en **Done** qu'avec **golden files verts** (déterminisme) et couverture respectée.
- Une carte `status/blocked` doit référencer le blocage (ADR, décision `[OUVERT]`, donnée manquante).
- **Conformité** : toute carte doit tracer sa **décision** d'origine quand elle existe — une valeur non tranchée reste `[OUVERTE]` et calibrée plus tard, jamais figée par accident (Monographie §9.6.4).

---

## 5. Maintenance de ce document

- Document régénéré/actualisé à chaque **jalon** atteint (`ROADMAP.md` ECHOS §3) et à chaque décision tranchée.
- Les IDs `ECHOS-###` sont **stables** : aucune réindexation rétroactive ; un ID consommé est conservé (trace), jamais réutilisé.

---

## Points restés ouverts dans ce document

- ~~Le périmètre exact des **écrans web (React/Vite)**~~ : **closed par ADR-007 (05/10/2026)** — l'interface a été retirée du composant ECHOS ; la présentation appartient au Launcher (§ROADMAP ECHOS ph8/ph10, LIMITATIONS).
- Les **valeurs chiffrées** (seuils d'émergence, fenêtres, budgets moteur) sont calibrées après les premiers runs valides — cartes de calibration positionnées en fin de cycle, conformément à la règle §9.6.4 (déterminisme bit-à-bit conservé).
