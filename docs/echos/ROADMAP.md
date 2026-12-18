# ROADMAP.md

**Composant** : ECHOS
**Statut** : [ROADMAP EN COURS — ANALYSE V1 DISPONIBLE ; INGESTION ET ANALYSE PRISM V2 LIVRÉES]
**Dernière mise à jour** : 4 novembre 2026
**Dépend de** : `../ROADMAP.md` (racine), `../syne/ROADMAP.md`
**Source Monographie** : §9.6, §7.9 (adapté), §4.2 (architecture)

---

## 1. Principes

- Road map **en ordre, sans dates** (décision utilisateur).
- ECHOS **consomme les contrats SYNE** définis en phase 2 : il dépend des `API_CONTRACTS.md` SYNE et du schéma SQLite (Annexe G).

## 2. Les phases (ordre)

| # | Intitulé | Contenu |
| :-- | :-- | :-- |
| 0 | Fondation & stack | Choix FastAPI + SQLite/Parquet, structure monorepo `echos`, outillage (pytest, CI). *(L'interface React/Vite et le shell Electron prévus à ce jalon ont été retirés — ADR-007, 05/10/2026.)* |
| 1 | Ingestion & stockage | Consommateur WebSocket :5180, agrégation incrémentale, SQLite + Parquet (stockage d'analyse séparé) — **LIVRÉ (ECHOS-010 → 013, jalon U1)** |
| 2 | Moteurs de métriques | Implémentation des 7 moteurs (`METRICS_SPEC.md`), golden files, tests unitaires — **LIVRÉ (ECHOS-020 → 027, jalon U2)** |
| 3 | Indicateurs d'émergence | Score composite, auto-détection des phénomènes, complexité, indice d'imprévisibilité — **LIVRÉ (ECHOS-030 → 033, jalon U3)** |
| 4 | API REST | Endpoints (`API_REST.md`), sous-échantillonnage, cache de séries, parallélisation O(n²) — **LIVRÉ (ECHOS-040 → 045, jalon U4)** : endpoints operatifs, métriques calculées à l'ingestion, `?every=N` + cache de séries (invalidation par version), export JSON/CSV reproductible, couverture API ≥ 80 % |
| 5 | Logging & instrumentation | 3 niveaux (structuré/traces/texte), profilage, console de débogage, export CSV/JSON — **LIVRÉ (ECHOS-050 → 052, jalon U5)** : package `echos/instrumentation` (JSONL déterministe + tag `SSE-V2`), traces `decision_traces` (schéma v3) accessibles via `/api/runs/{id}/decisions`, profilage bit-à-bit des 8 moteurs (budgets V0.1 en garde-fou CI) ; console de débogage hors périmètre ECHOS (spécif. monographie, console SYNE) |
| 6 | Analyse causale | Reconstruction des chaînes causales depuis `decision_traces`, outillage de navigation — **LIVRÉ (ECHOS-060 → 063, jalon ph6, issues #215 → #218)** : ADR-002 [Accepted] (calcul hors ligne), `causal.build_chain` (7 couches), cycle/récurrence + profondeur bornée, `CausalCache` invalidé sur version, endpoint `GET /api/runs/{id}/causal-chains/{agentId}` |
| 7 | Comparaison expérimentale | `/api/compare`, métriques de reproductibilité, format d'export - **LIVRÉ (ECHOS-070 → 072, jalon ph7, U7)** : `GET /api/compare` (`is_reproducible` seed×version×SHA-256, `ReproducibilityScore = 1 − (CognitiveDiff+SocialDiff)/2`, L2 normalisées sur croyances/confiance — `echos/analysis/reproducibility.py`), exports `json`/`csv` (séries alignées `tick,engine,metric,run_a_value,run_b_value,diff`), 11 tests (`test_compare.py`), couverture 97,97 % |
| 8 | Interface intégrée | Écrans d'observation — **RETRAIT côté ECHOS (ADR-007, 05/10/2026)** : l'interface React/Vite a été supprimée ; la présentation est portée par les fenêtres natives du Launcher (consoles de logs, fenêtre d'analyse) |
| 9 | Tests & couverture | **LIVRÉ pour la voie ECHOS V1** : suite pytest, goldens et intégration SYNE→ECHOS selon les relevés datés des rapports d'acceptation. L'ingestion du flux PRISM V2 n'est pas couverte par cette validation historique : elle l'est désormais par les suites P10 (`test_prism_ingestion.py`, `test_prism_metrics.py`, `test_prism_compare.py`). |
| 10 | Shell Electron | **RETRAIT (ADR-007, 05/10/2026)** : le packaging `.deb`/`.exe` livré (backend PyInstaller + interface FastAPI, CI matrice sur tag `echos-v*`) a été **supprimé** — ECHOS n'a plus d'interface ni de shell de bureau. Voir `../launcher/adr/ADR-007-consoles-et-fenetre-analyse-natives.md` |
| 11 | Flux de lecture PRISM V2 | **LIVRÉ (P10, ECHOS-120…123)** : ingestion de production (`POST /ingest/prism`) par lots bornés et reprenable après coupure (schéma SQLite v9, séquences déjà stockées ignorées, identité `seed`/`contentHash` vérifiée) ; rejeu analytique (`POST /api/runs/{id}/prism-analysis`) des stocks/production/usure et des quatre indicateurs (coopération, spécialisation, infrastructures, inégalité de stocks) avec provenance à trois états ; comparaison de runs (`GET /api/prism/compare`) par `contentHash`, `seed` et premier tick de divergence. Les métriques PRISM restent hors du registre SYNE : aucune métrique V1 n'est reconstituée. |

### État de l’acceptation d’ingestion

La phase d’acceptation d’octobre 2026 a verrouillé par tests contractuels les quatre états de données (zéro mesuré, non mesuré, absent selon la cadence, trou de tick) sur batch et streaming, avec provenance alignée. Au relevé du 17 octobre : 11 tests contractuels dédiés; 372 réussis et 14 ignorés en exécution par défaut; la voie SYNE réel a donné 385 réussis, 1 ignoré, et la voie mock 373 réussis, 13 ignorés. Ces chiffres sont un résultat historique, pas une promesse de la suite courante. Voir le [rapport d’acceptation pérenne](../governance/realignment/ECHOS-ACCEPTANCE-2026-10.md); les contrats et tests maintenus sont dans ce composant.

## 2 bis. Refonte V3 — décision du 10 décembre 2026

**Toute la partie analyse ECHOS est mise de côté pour la V2.** Une refonte complète d'ECHOS est
prévue en V3. La V2 recentre la priorité sur les capacités SYNE↔PRISM et sur l'activation de tous
les modules ensemble.

Raison : les métriques manquantes ne sont pas des détails d'implémentation. Une partie de ce que
les protocoles E1 à E7 demandent — colonie, influence, transmission, alliance — n'existe pas dans
l'analyse actuelle, et l'ajouter moteur par moteur sur une base qui va être remplacée coûterait
plus cher qu'une refonte unique.

Ce qui est différé : l'inférence de colonies (REV-50, volet colonies) et la métrique d'influence (REV-53) ne sont
plus des bloquants. Les seuils des protocoles E1 et E3 restent provisoires jusqu'à la V3.

Ce que la V2 doit continuer d'émettre, pour que la V3 puisse analyser :

| À émettre | Métrique V3 visée |
| :-- | :-- |
| Position et trajectoire par agent et par tick | colonies (proximité R = 20, composante ≥ 5 agents, stabilité ≥ 1 000 ticks), réorganisation |
| Trace de décision : tick, agent, `DesireKind`, cible, issue | influence (suivi de décision, Gini d'influence, profondeur) |
| Événements sociaux : émission, réception, portée, changement de confiance | coopération, groupes, alliances |
| Inventaire et chaîne de production, étape et issue | économie, spécialisation, inégalité de stocks |
| Règlements d'échange et transferts | commerce, confiance |
| Perturbation appliquée avec son tick et sa nature | résilience, retour à la normale |
| Identité du run : graine, `contentHash`, version du moteur, tick de départ | comparaison, reproductibilité |

Aucun de ces flux ne demande un calcul nouveau pendant la V2 : il suffit de ne pas les retirer et
de ne pas les rendre silencieux. Un flux retiré pendant la V2 rend la V3 aveugle sur la question
qu'il portait.

**Point V3 — flux continu lourd.** Depuis le lot 3 (18 décembre 2026), un run continu exporte
`data/stream.jsonl` au fil de l'eau et produit un `.livexp` à l'arrêt propre. Mesure réelle
(2 agents, pack minimal) : 407 lignes pour 69 ticks, 17 466 736 octets, soit environ 250 Ko par
tick, sans rotation ni plafond de taille. Projection arithmétique non mesurée : à 200 ticks,
environ 50 Mo ; au-delà de 10 000 ticks, plusieurs Go, et une archive lourde. À traiter avec la
refonte complète du flux de données et de l'ingestion ECHOS : rotation ou plafond du flux, format
plus compact. Aucun correctif en V2.

## 3. Jalons de validation

| Jalon | Critère |
| :-- | :-- |
| J1 | Ingestion de 2 runs de démo → séries complètes en SQLite (déterministes et alignées sur SYNE) |
| J2 | 7 moteurs calculés sur fixtures = golden files (18+ tests du prototype porte-unitaire reconduits) |
| J3 | Indice d'émergence dans [0,1] et stable entre runs identiques — **LIVRÉ (preuve `test_j3_determinism.py`, moteur `EmergenceIndicators`)** |
| J4 | Comparaison seed=12345, sociabilité 0.2 vs 0.8 → divergence mesurable et reproductible |
| J5 | API REST couverte par tests, ≥ 80 % — **LIVRÉ (preuve `test_api_routes.py` + `test_sqlite_store.py`/`test_pipeline.py` étendus, couverture totale 98,2 %)** ; étendue U5 : traces de décision exposées et profilage couvert (preuve `test_instrumentation.py`, 181 tests) |

## 4. Dépendances externes

- SYNE : WebSocket :5180 (snapshot/event), HTTP :5181 (contrôle), schéma SQLite Annexe G. Version moteur : **0.32.0** sur la branche V2 (release V1 : **0.17.0**, calibration B1, ADR-016).
- PRISM V2 : ECHOS ingère séparément le flux de lecture du host et le rejoue en métriques propres à PRISM (jamais en métriques SYNE inventées) ; l'orchestration supervisée de la pile reste portée par le Launcher. ECHOS n'est pas l'interface graphique de PRISM.

## 5. Limites assumées (cf. `LIMITATIONS.md`)

- Volumétrie → sous-échantillonnage.
- Calculs O(n²) → parallélisation.
- Causalité → traces + reconstruction (pas de causalité magique).

---

## Points restés ouverts dans ce document
- Aucune date n'est posée. L'ordre ci-dessus est une proposition issue du Plan doc ; il sera ajusté selon l'avancement réel de SYNE (les jalons dépendent des contrats SYNE).
- ~~Le périmètre exact des écrans **web (React/Vite)**~~ : **closed par ADR-007 (05/10/2026)** — ECHOS n'a plus d'interface ; la présentation appartient au Launcher (consoles de logs, fenêtre d'analyse native).
