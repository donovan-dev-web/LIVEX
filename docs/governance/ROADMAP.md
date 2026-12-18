# ROADMAP.md

> **Fait foi ailleurs.** Cette page décrit ; elle ne fixe pas les valeurs. [compteurs de tests](./CHIFFRES-CANONIQUES.md) · [version du contrat SYNE↔PRISM](../prism/CONTRAT-VERSIONS.md) · [statut des portes](./PORTES-G0-G8.md) · [empreintes et leur historique](../prism/DETERMINISM.md).

**Composant** : LIVEX (général) 
**Statut** : [ROADMAP TRANSVERSE — SOCLE V1 LIVRÉ ; PRISM V2 P2–P11 LIVRÉES, G2 FRANCHIE LE 29 NOVEMBRE 2026 ; G6 OUVERTE (PREUVE DE SESSION AUTOMATISÉE `REV-65` DU 12 DÉCEMBRE 2026, RECETTE MACHINE PROPRE À FAIRE)]
**Dernière mise à jour** : 18 décembre 2026
**Dépend de** : `../presentation/VISION.md`, `../../VERSIONING.md` 
**Source Monographie** : Annexe J (feuille de route V2 détaillée), Partie 9 (Conclusions) 

**Règle de branche et de revue (prérequis dur)** : toutes les phases restantes font partie de la revue de consolidation et restent sur la branche `review/projet-v2`. La branche ne se pousse pas, et **PR vers develop uniquement après clôture de la revue de consolidation** : aucune PR vers `develop` n'est ouverte, ni même préparée, avant cette clôture.

---

## 1. Principe

La road map LIVEX est exprimée **en ordre, sans dates** : les phases s'enchaînent de manière obligatoire, mais leur calendrier dépend de la disponibilité et des validations intermédiaires. C'est la méthode retenue (décision utilisateur) pour préserver la rigueur scientifique du projet sans s'enfermer dans un planning irréaliste.

## 2. Phases cadres du projet

| Phase | Intitulé | Objectif | Sortie |
| :-- | :-- | :-- | :-- |
| **0** | Socle & gouvernance | Réseau, dépôt, conventions, pipeline | `LICENSE`, `../../VERSIONING.md`, `GITFLOW.md`, `../CI_CD.md`, gouvernance, templates |
| **1** | Cadrage général | Vision, architecture, contrats, glossaire | Documents racine (`../ARCHITECTURE.md`, `../COMMUNICATION.md`, ...) |
| **2** | Moteur (SYNE) | Cœur du monde simulé | `../syne/*` |
| **3** | Observation (ECHOS) | Analyse et pilotage | `../echos/*` |
| **4** | Présentation du monde | Réception des contrats de simulation et rendu du monde | Consommateur des flux SYNE ; remplacé par la phase 6 |
| **5** | Consolidation | Cohérence des contrats, FAQ, contribution | Relecture croisée, `../presentation/FAQ.md`, `../../CONTRIBUTING.md`, checklist finale |
| **6** | Refonte et intégration PRISM V2 | Monde 2,5D autoritaire, host .NET, chaînes de contenu, contrat SYNE↔PRISM et ingestion ECHOS | `../prism/ROADMAP.md` ; validation et release restent ouvertes |

## 3. Alignement sur la feuille de route V2 (Annexe J)

La Monographie fournit une feuille de route V2 en 24 semaines (13 phases). Elle sert de **référence technique** pour le contenu des jalons, mais sa temporalité est indicative. Équivalence indicative :

| Phase Monographie (J.1) | Contenu | État LIVEX |
| :-- | :-- | :-- |
| 0 | Architecture & documentation | Contenu couvert par les **phases 0-1** |
| 1 | BDI + Perception | **Phase 2** (SYNE) — boucle 10/15 étapes |
| 2 | Mémoire + Croyances | Phase 2 |
| 3 | Décision + Utilité | Phase 2 |
| 4 | Actions | Phase 2 |
| 5 | Communication | Phase 2 |
| 6 | Groupes | Phase 2 |
| 7 | Ressources + Environnement | Phase 2 |
| 8 | Observabilité | Phase 2 (anti-triche, validations) |
| 9 | Performance & Scalabilité | Phase 2 (PERFORMANCE.md) |
| 10 | Tests & Couverture | Phase 2 (TESTING.md) |
| 11 | Analyzer V2 (7 moteurs) | **Phase 3** (ECHOS) |
| 12 | CI/CD & Déploiement | **Phase 0** (pipeline) + **Phase 5** (consolidation) |

## 4. Jalons de validation (Monographie J.2, adapté)

1. **T0 — Y3** : 50 entités, 1000 ticks, pas de crash.
2. **T1** : 50 entités, 2000 ticks, croyances divergentes (deux entités avec expériences différentes → croyances différentes).
3. **T2** : traits différents → décisions différentes (courage=0 vs courage=2 sur situation identique).
4. **T3** : information locale (message n'est reçu que dans le rayon).
5. **T4** : benchmarks — objectifs de ticks/s (cf. `../syne/PERFORMANCE.md`).
6. **T5** : 160+ tests, couverture ≥ 80%.
7. ~~**T6** : `docker compose up` démarre en < 30 s.~~ **Retiré du périmètre LIVEX (08/10/2026)** : plus de Docker dans le projet — l'installation et l'orchestration sont portées par le Launcher (artefacts natifs, `--check`), arbitrage de cadrage.

## 5. Long terme (vision)

Travaux de V2 encore ouverts :
- Achever l'autorité du monde physique : l'extraction est faite côté SYNE ; restent la performance de l'hôte (G1, non bloquante) et, après elle seulement, le run R4 à 1 000 agents.
- ~~Réaliser la reprise couplée SYNE/PRISM et le run R2 de 5 000 ticks reproductible.~~ **Fait** : R2 (50 agents × 5 000 ticks) est reproductible (`0bf833f4bcfc1e5e` × 3 hôtes) et la reprise couplée est bit-identique.
- Raccorder l'ingestion du flux PRISM au cycle de run ECHOS et écrire les quatre indicateurs V2 (`ECHOS-120` à `ECHOS-123`).
- Achever le mode viewer live, les validations interplateformes, les calibrages et le packaging V2 (calibrages reportés après l'implémentation).
- Mode joueur-habitant (incarner une entité).

Ces pistes sont documentées dans les ROADMAP de chaque composant ; elles ne sont pas datées.

## 6. Backlog unifié SYNE + ECHOS (jalons croisés)

Section de **backlog consolidé** qui référence les issues des deux composants déjà réalisés et aligne la validation croisée (`../syne/ISSUES.md`, `../echos/ISSUES.md`). Elle sert de **base unique** pour la création des issues GitHub et du Kanban LIVEX (cf. `ISSUES.md`, `KANBAN.md`).

| Jalon unifié | Couvre (SYNE) | Couvre (ECHOS) | Issues de référence | Critère de validation croisée |
| :-- | :-- | :-- | :-- | :-- |
| **U0** — Socle & gouvernance | ph0 (`SYNE-001…006`) | ph0 (`ECHOS-001…005`) | `../syne/ISSUES.md` ph0, `../echos/ISSUES.md` ph0 | Architecture + ADR (SYNE ADR-001/002, ECHOS ADR-001/002) ; pipeline CI vert |
| **U1** — Boucle & perception | ph1 (`SYNE-010…015`) | ph1 (`ECHOS-010…016`) | ph1 SYNE, ph1 ECHOS | Boucle 10/15 étapes SYNE ; ingestion WebSocket ECHOS ; golden : T0/T1 |
| **U2** — Mémoire & croyances | ph2 (`SYNE-020…022`) | ph2 (`ECHOS-020…027`) | ph2 SYNE, ph2 ECHOS | Révision des croyances ; 7 moteurs de métriques ECHOS ; golden files |
| **U3** — Décision & utilité | ph3 (`SYNE-030…033`) | ph3 (`ECHOS-030…033`) | ph3 SYNE, ph3 ECHOS | Délibération BDI ; indice d'émergence [0,1] ; T2 trait→décision |
| **U4** — Actions & communication | ph4–5 (`SYNE-040…054`) | ph4 (`ECHOS-040…045`) | ph4±ph5 SYNE, ph4 ECHOS | Périmètre des actions ; API REST ECHOS ≥ 80 % ; T3 information locale |
| **U5** — Groupes | ph6 (`SYNE-060…063`) | ph5 (`ECHOS-050…054`) | ph6 SYNE, ph5 ECHOS | Groupes BDI ; logging & instrumentation ; jalons J2/J3 |
| **U6** — Observabilité & fidélités | ph8 (`SYNE-080…082`) + ph7b (`SYNE-074…077`) | ph6 (`ECHOS-060…063`) | ph8+ph7b SYNE, ph6 ECHOS | Événements typés ; analyse causale ; 4 fidélités monographie (mortalité, naissance consentie fidèle, décision collective → objectifs, cheminement A* déterministe) |
| **U7** — Performance & comparaison | ph9–10 (`SYNE-090…102`) | ph7 (`ECHOS-070…072`) | **Implémentation avancée — validation produit partielle** — budgets et benchmarks du moteur présents ; ECHOS `/api/compare`, reproductibilité et exports présents. La cadence contrôlée, le backpressure, le lag et le parcours UI ne sont pas encore des preuves de release. | Budgets tick ; comparaison de runs (seed 12345) ; T4 benchmarks ; mesure pipeline à ajouter |
| **U8** — Tests & persistance (V0.1 → V1) | ph7 (`SYNE-070…073`) + ph11 (`SYNE-110…113`) + `SYNE-120…122` + `SYNE-130…131` | ph9 (`ECHOS-090…092`) — ph8 (Écrans web) retiré par ADR-007 | **Implémentation avancée — non accepté comme jalon transverse** — persistance, contrôle :5181 et intégration réelle multi-ticks présents ; la stabilité long-run, la reprise worker et le parcours UI complet restent à prouver. | Persistance bit-à-bit, contrôle, intégration SYNE→ECHOS, métriques REST ; test long-run et preuve de fraîcheur à ajouter |

### Intégration PRISM V2 (état au 18 décembre 2026)

- PRISM V2 est une solution .NET qui porte l'état du monde physique : hôte `2.0.0-preview.3`, contrat SYNE↔PRISM `1.2.0` ([`CONTRAT-VERSIONS.md`](../prism/CONTRAT-VERSIONS.md)), chaînes d'actions et bots implémentés, viewer livré (P11). Comptes de tests : [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3.
- SYNE et PRISM échangent des commandes et observations dans une boucle couplée ; l'adaptateur, l'application des observations aux croyances et le write-back sont livrés. **R2 est franchie** (50 agents × 5 000 ticks, `0bf833f4bcfc1e5e` × 3 hôtes, reprise couplée bit-identique) et **G5 est franchie** (R3, 100 agents × 5 000 ticks, `855fdc2e1387e8d3`).
- ECHOS ingère le flux PRISM en production (`POST /ingest/prism`, schéma SQLite v9) et rejoue l'analyse (`POST /api/runs/{id}/prism-analysis`) ; l'analyse est reportée à une refonte V3 (décision du 10 décembre 2026).
- `syne-mock` a été retiré le 12 décembre 2026 ; `Prism.Bots` sert aux campagnes V2 et ne remplace pas la validation couplée contre SYNE.
- **G6 reste ouverte** : la preuve de session automatisée `REV-65` du 12 décembre 2026 est datée ; la recette d'installation sur machine propre reste à faire ([`PORTES-G0-G8.md`](PORTES-G0-G8.md)).

## 7. Dette de conformité de distribution

| Tâche | Portée | Critère de clôture |
| :-- | :-- | :-- |
| **Notices des dépendances transitives** | Installeur Launcher, paquets NuGet / PyPI / npm | Générer les notices de licence de l'ensemble des dépendances transitives (et non des seules dépendances directes listées dans `THIRD-PARTY-NOTICES.md`), les joindre à chaque artefact distribué et vérifier leur présence dans l'installeur avant toute publication binaire. |

## 8. Phase de nettoyage — `syne-mock` retiré, un seul module PRISM

**Objectif** : retirer du projet l'ensemble que le propriétaire ne veut plus maintenir — `syne-mock` — et ramener l'interface du Launcher à **un module PRISM**, piloté par un mode de démarrage : headless par défaut, ou avec viewer. Cette phase prépare et exécute le retrait ; elle passe **avant** la mise à jour du site (section 9).

**Décisions du propriétaire (9 décembre 2026, ses mots)** : « le mock n'est plus utile » ; le Launcher ne pilote qu'un mode de démarrage et non une fusion d'exécutables ; le profil `full` est « SYNE + ECHOS + PRISM (host + viewer) + Launcher » ; « le module s'appelle PRISM ». L'ordre est fixé : nettoyage d'abord, correction du site en dernier (D1, 8.3).

**Prérequis** : validation des tâches en cours et clôture de la revue de consolidation de la V2. Les cinq arbitrages sont tranchés (8.3) ; l'exécution reste organisée par lots (8.2) et vérifiée par remesure (S8 de la section 9 n'est pas ouverte avant). Cette phase fait partie de la revue de consolidation : elle reste sur la branche `review/projet-v2`, sans push de la branche et sans PR vers `develop` — **PR vers develop uniquement après clôture de la revue de consolidation**.

### 8.1 Inventaire factuel (relevé du 9 décembre 2026)

| Ensemble | Volume dans le dépôt | Tests concernés | Chaîne de livraison |
| :-- | :-- | :-- | :-- |
| **`syne-mock`** | 29 fichiers dans `syne-mock/` ; 141 fichiers le mentionnent (116 hors du dossier) : docs 65, site 18, launcher 13, scripts 5, installer 3, ECHOS 1, CI 1, fichiers racine 8 | 53 cas npm (51 verts, 2 ignorés au 15/11/2026) ; 1 test ECHOS `test_syne_mock_integration.py`, ignoré sans `LIVEX_MOCK_E2E=1` ; 8 cas Launcher ; 1 cas installateur | 3 jobs CI (`syne-mock-node`, `syne-mock-echos-integration`, `syne-mock-node-windows`), détection de changements, staging `build-release.sh`/`.ps1`, `check_versions.py`, entrée `components.json` |
| **Archives externes** | `external-inputs.json` (3 entrées, 983,6 Mo), `package_prism.py`, `check_assets.py`, branche `external` de `build_distribution.py`, staging correspondant dans `build-release.sh` et `.ps1` | Aucun test dédié ; un cas de refus ajouté | Les scripts de release, qui ne doivent plus produire ni téléverser d'actif externe |
| **Entrées PRISM dans le Launcher** | `OrchestrationFacade` décrit `prism-host`, `prism-viewer` et le pack `prism-content` déclaré à l'installateur. L'écran PRISM possède déjà un sélecteur `PrismModes = ["Hôte", "Viewer"]` ; une carte `prism` y figure encore et disparaît (D3) | 10 cas porteurs de ces entrées, dans 5 fichiers Launcher | Textes de la carte `prism` dans `MainWindow.axaml` et `MainWindowViewModel.cs` |
| **Notices et licence** | `NOTICE` et `THIRD-PARTY-NOTICES.md` portent `syne-mock` dans le périmètre GPL | Aucun test | Le périmètre GPL des deux fichiers |
| **Documentation et site** | 18 fichiers du site mentionnent `syne-mock`, dont 5 articles dédiés (`syne-mock-parite-et-tests-clients` et les articles d'architecture qui le décrivent) ; monographie : 15 fichiers | Aucun test | `site/public/llms.txt`, `site/src/data/claims.ts`, `site/src/data/monograph.ts` |

**Ce que le nettoyage ne change pas** (décision D3) : les deux composants PRISM V2 — `prism-host` et `prism-viewer` —, le schéma de manifeste `1` et le format des paquets `.livexp`. Seules l'entrée `prism` de la V1 et l'entrée `syne-mock` disparaissent, avec les modes de démarrage qu'elles portaient.

Les chiffres ci-dessus sont des comptes de fichiers et de cas, pas une mesure d'exécution : les suites n'ont pas été rejouées pour cet inventaire. Les comptes de tests courants ne sont plus recopiés ici : la source unique est [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3. Le retrait de `syne-mock` en a retiré les 53 cas npm.

### 8.2 Lots de travail

Les lots de cette section suivent la convention `S1`, `S2`… déjà employée ; toute référence doit préciser la section. Chaque lot indique ce qui disparaît, ce qui migre, les tests à supprimer ou remplacer, et son critère d'acceptation.

#### S1 — Retrait de `syne-mock`

- **Disparaît** : le dossier `syne-mock/` (29 fichiers), son `component.json`, son entrée `installer/build/components.json`, le staging de `build-release.sh` et `build-release.ps1`, les deux lectures de version de `check_versions.py`, les 3 jobs CI et la détection de changements associée, le mode « Émulé » de SYNE dans l'interface et les libellés « mock » de `OrchestrationFacade`, les 65 fichiers de documentation et 18 fichiers de site qui le présentent comme un composant livré.
- **Migre** : les 8 cas Launcher qui s'appuient sur le mock passent aux stubs SYNE déjà présents dans la solution (matrice `launcher/V1-CAPABILITY-MATRIX.md`, ligne « Launcher + stubs ») ; le test ECHOS `test_syne_mock_integration.py` est supprimé, son objet étant couvert par `test_prism_stream_wiring.py` et `test_prism_ingestion.py` ; l'article `syne-mock-parite-et-tests-clients` devient un article historique daté ou disparaît.
- **Tests** : 53 cas npm supprimés ; 1 cas ECHOS supprimé ; 8 cas Launcher réécrits ; 1 cas installateur retiré.
- **État (12 décembre 2026) : exécuté.** Le dossier et ses fichiers, l'entrée `installer/build/components.json`, le staging de `build-release.sh` et `build-release.ps1`, les deux lectures de `check_versions.py`, les 3 jobs CI et la sortie `syne_mock` sont retirés. Le Launcher perd le sélecteur de moteur : `SyneEngineModes`, `SelectedSyneEngineMode`, les libellés « mock » et la règle d'exclusivité SYNE réel/émulé disparaissent, le profil Développement démarre `syne` + `echos`, et `Prism.Bots` reste le remplaçant du développement de PRISM sans SYNE. Les cas Launcher et installateur qui s'appuyaient sur le mock sont réécrits ou retirés.
- **Critère** : plus aucune occurrence active de `syne-mock` hors documents historiques datés ; CI à 12 jobs ; suites Launcher, ECHOS et installateur vertes sans les cas retirés ; `livex-launcher --check` ne détecte plus le composant ; l'installateur ne propose plus le module ; total projet redaté dans `LIVEX-CURRENT-STATUS.md`.

#### S2 — Retrait des archives externes

- **Disparaît** : `external-inputs.json` et ses trois entrées, `package_prism.py`, `check_assets.py`, la branche `external` de `build_distribution.py`, ainsi que le staging et le téléversement d'actifs externes de `build-release.sh` et `build-release.ps1`.
- **Migre** : `build_distribution.py` refuse désormais un composant `external` au lieu de le traiter ; `check_versions.py` ne lit plus que des sources du dépôt ; la distribution ne contient que des composants construits depuis le dépôt.
- **Tests** : un cas de refus ajouté à `test_build_distribution.py` ; le test de distribution PRISM V2 n'accepte plus d'entrée externe.
- **Critère** : aucun manifeste ni script ne déclare d'actif externe ; un manifeste qui en déclare un est refusé avec un code non nul ; les suites des scripts de release et de l'installateur sont vertes.

#### S3 — Un module PRISM, deux composants, deux modes de démarrage

- **Disparaît** : la carte `prism` de l'écran PRISM, la posture pilotée et les textes qui décrivent « trois modules PRISM ». Disparaissent aussi les libellés qui présentent le viewer comme un module distinct dans la navigation.
- **Reste, sans fusion** (D3) : `prism-host` et `prism-viewer` restent **deux composants distincts**, avec deux manifestes, deux exécutables et deux entrées d'installation. Le module porte le nom **PRISM** ; `prism-host` reste un identifiant valide et aucun alias n'est introduit.
- **Migre** : le Launcher ne pilote qu'un **mode de démarrage**, choisi par le sélecteur déjà présent (`PrismModes`) : « Headless » est le mode par défaut et lance `prism-host` seul, pour les simulations ; « Viewer » lance `prism-host` puis `prism-viewer`, qui ajoute le rendu visuel, avec les boutons Play/Pause/Stop/Quitter et le verrou de l'écran Expériences. L'écran ne montre qu'une entrée PRISM ; les deux composants restent visibles dans l'état de la pile. La configuration de lancement ne change pas l'identité du module ni celle des composants.
- **Tests** : adapter `PrismIntegrationEndToEndTests` (3 cas), `ReportProvenanceTests` (4 cas), `ProfileSelectionTests` (1 cas), `DomainRuleTests` (2 cas) ; ajouter deux cas : le mode par défaut démarre `prism-host` seul, et le mode Viewer ajoute `prism-viewer` à la même pile.
- **Critère** : une seule entrée PRISM dans l'interface, avec un mode par défaut headless ; les deux composants `prism-host` et `prism-viewer` conservent leurs manifestes et leurs exécutables ; aucun alias d'identifiant ; aucun troisième module PRISM ; le verrou de l'écran Expériences et la reprise par checkpoint restent valides.

#### S4 — Manifestes, profils d'installation et chaîne de release

- **Disparaît** : les entrées de composants citées en S1, la lecture du numéro de version des plugins, le staging du mock et la branche externe de `build_distribution.py`.
- **Migre** : le profil `core` garde sa structure actuelle — socle Launcher + SYNE + ECHOS, modules PRISM V2 facultatifs à la demande — sans mock (D4). Le profil `full` devient « Launcher + SYNE + ECHOS + PRISM (host + viewer) » embarqués (D4) ; le pack `prism-content`, requis par l'hôte, suit l'hôte. `build_distribution.py` ne liste plus que des entrées internes ; `publish_prism_v2.py` conserve ses trois artefacts (`prism-host`, `prism-viewer`, `prism-content`).
- **Tests** : `DistributionTests` (1 cas mock), `PlanningTests` (1), `InstallerEngineTests` (1), `AppSessionTests` (1) mis à jour ; contrôle de non-régression sur l'installation `core` et sur l'installation `full`.
- **Critère** : `core` et `full` décrits sans mock ; `full` installe le Launcher, SYNE, ECHOS et PRISM (host + viewer) hors ligne ; `core` reste identique dans sa structure, avec les modules PRISM V2 à la demande ; `livex-launcher --check` signale exactement les composants restants, avec leurs versions ; l'installateur ne contient plus d'actif externe.

#### S5 — Notices et licence

- **Disparaît** : la mention `syne-mock` du périmètre GPL de `NOTICE` et de `THIRD-PARTY-NOTICES.md`, et la section qui la décrit.
- **Migre** : le périmètre GPL ne liste que le code restant ; la dépendance Silk.NET du viewer reste déclarée. Les notices sont corrigées **ici et une seule fois** : la phase site (section 9) vient après et ne les retouche que pour les chiffres (D1).
- **Tests** : aucun test de code ; vérification par revue des textes et par build du site.
- **Critère** : `NOTICE` et `THIRD-PARTY-NOTICES.md` ne citent plus de composant retiré ; les dépendances des composants restants (Avalonia, Silk.NET, CPython, wheels) restent toutes déclarées.

#### S6 — Documentation et site (retraits de contenu)

- **Disparaît** : les documents de `docs/` qui présentent `syne-mock` comme composant actif (65 fichiers), et les 18 fichiers du site qui le nomment, dont les articles dédiés.
- **Migre** : `README`, `CONTRIBUTING`, `CITATION.cff`, `CHANGELOG`, `VERSIONING`, `SECURITY` et `SUPPORT` perdent leurs mentions du composant retiré ; `llms.txt`, `claims.ts` et `monograph.ts` sont alignés ; `docs/installer/COMPONENTS.md`, `docs/launcher/COMPONENTS.md` et `USER_INTERFACE.md` décrivent un module PRISM et deux modes de démarrage.
- **Tests** : aucun test de code ; vérification par build du site et par recherche d'occurrences résiduelles.
- **Critère** : aucune page active ne présente `syne-mock` comme un composant du projet ; `llms.txt` décrit un module PRISM headless ou avec viewer ; build du site sans erreur. Les pages du site touchées ici ne sont plus modifiées par la section 9, sauf pour leurs chiffres.

#### S7 — Analyse UI/UX du Launcher (rapport, pas refonte)

- **Livrable** : un rapport daté `docs/launcher/ANALYSE-UI-UX-<date>.md` qui décrit les parcours (démarrage, session PRISM headless et avec viewer, campagne, analyse, arrêt), les neuf écrans de navigation et les quatre modes, les incohérences (terminologie, états, verrous, doublons), et des propositions classées par valeur et coût. Aucune modification d'interface dans ce lot.
- **Disparaît** : aucune fonction ; le rapport absorbe les incohérences déjà connues (écran Expériences verrouillé par le mode PRISM, double saisie de cadence, libellés « Hôte/Viewer » contre « mode de démarrage »).
- **Migre** : les constats deviennent des tickets après validation du propriétaire ; l'analyse éclaire le lot S3.
- **Tests** : aucun ; chaque constat cite l'écran, la preuve et la date.
- **Critère** : rapport daté et relu, avec une liste de propositions priorisée ; aucune ligne d'interface modifiée par ce lot. L'analyse est **lancée avant l'implémentation de S3**.
- **État au 18 décembre 2026** : rapport déposé dans `docs/reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md` (22 constats, 8 priorités). La refonte validée par Donovan le 18/12/2026 remplace la cible « un module PRISM, deux modes de démarrage » de S3 par une action unique « Nouveau run » et deux déroulements réglés dans le plan (`docs/launcher/USER_INTERFACE.md`, `docs/launcher/DECISIONS-INTERFACE-2026-12-18.md`). Lots 1 à 9 ouverts.

### 8.3 Décisions prises (9 décembre 2026)

| Réf. | Décision | Conséquence sur la phase |
| :-- | :-- | :-- |
| **D1** | **Ordre** : le nettoyage passe avant la mise à jour du site. La correction du site ne se fait qu'une fois tout le reste validé. | La présente section 8 précède la section 9, qui devient la dernière étape du document. Les notices sont corrigées ici, une seule fois. |
| **D2** | **Archives externes** : plus aucun composant distribué hors du dépôt. | Le ZIP public ne contient que des composants construits depuis le dépôt ; un manifeste qui déclare un composant externe est refusé par `build_distribution.py`. Aucune suppression de données hors du dépôt. |
| **D3** | **Deux composants, deux modes** : `prism-host` et `prism-viewer` restent deux composants différents ; pas de fusion en un seul exécutable, pas d'alias d'identifiant. Le Launcher pilote un mode de démarrage : headless (`prism-host` seul, mode par défaut pour les simulations) ou avec viewer (`prism-viewer` en plus pour le rendu). | Conséquence : le format des paquets `.livexp` et le schéma de manifeste `1` ne changent pas ; les paquets V2 qui déclarent `prism-host` et `prism-viewer` restent lisibles et rejouables. Les paquets qui déclarent un composant retiré (`prism`, `syne-mock`) ne sont plus exécutables et doivent être refusés explicitement, avec la cause affichée. |
| **D4** | **Profils d'installation** : `full` = Launcher + SYNE + ECHOS + PRISM (host + viewer) embarqués. `core` reste décrit exactement comme aujourd'hui, en cohérence avec le retrait. | `core` conserve sa structure : socle Launcher + SYNE + ECHOS, modules PRISM V2 à la demande. `full` n'embarque plus de mock. **Confirmé** : le pack `prism-content`, requis par `prism-host`, reste avec l'hôte dans `full`. |
| **D5** | **Nom du module** : le module s'appelle **PRISM**. | Les deux configurations de lancement ne changent pas son identité. Les manifestes, l'installateur et le site parlent de « PRISM » ; `prism-host` reste l'identifiant du composant hôte. |

### 8.4 Ordre d'exécution

1. **S7** (rapport UI/UX, sans modification) lancé avant S3.
2. **S1** : retrait de `syne-mock`, avec ses tests — **fait le 12 décembre 2026**.
3. **S2** : retrait des archives externes — **fait le 12 décembre 2026**.
4. **S3** : un module PRISM, deux composants, deux modes de démarrage (D3, D5), selon le rapport S7.
5. **S4** : manifestes, profils `core` et `full`, chaîne de release (D4).
6. **S5** puis **S6** : notices, licence, documentation et contenu du site, en un seul passage.
7. **Vérification finale** : suites complètes remesurées et datées, CI à 12 jobs, installations `core` et `full` sur machine propre, build du site.
8. La section 9 (site) ne s'ouvre qu'après cette vérification.

### 8.5 Règle d'exécution

Cette phase est une **phase de décision et de documentation** tant que son exécution n'est pas ouverte : aucun fichier de code, aucun test, aucun manifeste et aucune page du site ne sont modifiés par la seule inscription de cette section. Les retraits se font par lots, avec les suites du composant concerné rejouées et datées après chaque lot. Aucun total de tests n'est recalculé à la main : il est remesuré. Aucun lot ne pousse `review/projet-v2` ni n'ouvre de PR : **PR vers develop uniquement après clôture de la revue de consolidation**.

---

## 9. Phase de réveil — mise à jour du site publié (dernière étape)

**Objectif** : remettre le site publié (https://donovan-dev-web.github.io/LIVEX/) en accord avec le dépôt réel, en publiant des chiffres datés et sourcés, et vérifier qu'aucun chiffre du site ne contredit un chiffre du dépôt.

**Prérequis** : **toutes les autres tâches validées, y compris la phase de nettoyage (section 8)**. Cette phase est la **dernière** du document : aucune correction du site n'est appliquée avant la validation de tout ce qui précède, et une correction de page ne se fait qu'une fois. Elle fait aussi partie de la revue de consolidation : elle reste sur la branche `review/projet-v2`, sans push de la branche et sans PR vers `develop` — **PR vers develop uniquement après clôture de la revue de consolidation**.

**Décisions de cette phase** : aucune n'est prise maintenant. Les détails se tranchent **à l'ouverture de la phase**, une fois les phases précédentes réalisées.

**Points ouverts de cette phase** (à trancher à l'ouverture, pas avant) :

- le fichier de statut canonique à lier seul (lot S2) ;
- la version anglaise du site : articles phares traduits, ou renvoi au FR assumé partout (lot S6, REV-28).

**Relevé de référence** : 25 corrections page par page, avec les valeurs de référence mesurées le 9 décembre 2026 — [LIVEX — corrections du site publié](../reviews/CORRECTIONS-SITE-2026-12-09.md).

| Lot | Portée | Corrections | État |
| :-- | :-- | :-- | :-- |
| **S1 — Accueil** | bandeau de chiffres, bloc statistiques, légende de la figure 1 | 1–3 | À faire |
| **S2 — État du projet** | branche et commit, table des tests, portes G2/G6, run CI, fichier de statut canonique, fichiers suivis | 4–9 | À faire |
| **S3 — Résultats** | total et mention d'échec, table par composant, couverture datée, run CI, affirmations vérifiées | 10–14 | À faire |
| **S4 — Feuille de route** | socle P0–P11, portes Launcher G2/G6, tests Launcher | 15–17 | À faire |
| **S5 — Journal** | entrée de revue datée, titres en note de version, doublons d'articles, engagement sans date | 18–21 | À faire |
| **S6 — Version anglaise** | décider : articles phares traduits et revus, ou renvoi au FR assumé partout (accueil EN, `llms.txt`) | 22 | À faire |
| **S7 — Cohérence globale** | compteurs issus d'un seul fichier de données du site, date du relevé à côté de chaque compteur, passe de cohérence finale | 23–25 | À faire |
| **S8 — Mesures avant publication** | suites complètes après correction du test de version (SYNE, PRISM, ECHOS, Launcher, installateur), build et vérification du site | mesures | À faire |

Chaque lot renvoie au relevé détaillé, qui nomme la page, la phrase fautive et la valeur à publier. L'échelle d'états de la revue d'alignement reste valable : une correction appliquée sur le site n'est pas une preuve de comportement du moteur.

**Règle de publication** : aucun chiffre publié sans date ni source interne. L'échec reproductible du 9 décembre 2026 est soit corrigé avant publication, soit publié comme « 1 échec connu » avec sa cause. Le fichier de statut canonique est choisi au lot S2 et lié seul. Les lots S1 à S8 s'appliquent **après** la section 8 : le contenu de `syne-mock` est déjà retiré des pages, et cette phase ne corrige que les chiffres, les dates et les pages restantes.

**Périmètre** : cette phase ne touche que le site publié et ses données. Elle ne modifie pas les moteurs, ni les ROADMAP de composant, ni les portes G1/G2/G5.

---

## 10. G6 — constats de recette

**Origine** : recette d'installation sur machine neuve (G6) jouée par le propriétaire ; le paquet s'installe et le Launcher s'ouvre, mais G6 échoue. Les huit constats ci-dessous sont ceux du propriétaire, dans son ordre, sans ajout ni retrait. Une cause trouvée par un audit est citée par renvoi, jamais recopiée.

**Rapport de référence** : [AUDIT — fidélité du viewer PRISM](../reviews/AUDIT-VIEWER-PRISM-2026-12-12.md), commit `8115652`. Il établit les causes de G6-03, G6-05 et G6-06.

**Gravités employées** : *bloquant* — la recette ne peut pas passer ; *majeur* — la recette passe mais le produit est faux à l'usage ; *modéré* — gêne sans fausser le résultat ; *à ouvrir* — lot de travail, pas un défaut isolé.

| Id | Constat | Gravité | État | Renvoi |
| :-- | :-- | :-- | :-- | :-- |
| **G6-01** | PRISM rangé dans les modules optionnels alors que l'hôte est obligatoire ; seul le viewer est optionnel. Le pack de contenu doit venir par défaut avec le viewer, sans lui le viewer ne montre rien. | Majeur | Corrigé le 12 décembre 2026 | §10.1, `installer/build/components.json` |
| **G6-02** | Le démarrage du Launcher laisse une fenêtre d'invite de commande visible à l'écran. | Majeur | Corrigé le 12 décembre 2026 | §10.1, `launcher/Launcher.App` |
| **G6-03** | Simulation en mode viewer à 12 agents : agents immobiles, allers-retours. | Majeur | Corrigé le 12 décembre 2026, côté configuration ; reste ouvert côté décision SYNE | ›§10.1, audit axes 3 et 4 |
| **G6-04** | Deux cartes PRISM sur l'écran d'accueil au lieu d'une seule avec sélecteur host / host+viewer. Correction déjà demandée, non faite. | Majeur | Corrigé le 12 décembre 2026 | §10.1, lot S3 |
| **G6-05** | Viewer incomplet : pas d'eau, terrain non mis à jour après minage ou dépôt de blocs. | Bloquant | Corrigé le 12 décembre 2026 | ›§10.1, audit axes 1 et 2 |
| **G6-06** | À l'arrêt d'une simulation, tout plante et le Launcher se ferme. | Bloquant | Corrigé le 12 décembre 2026 | §10.1, `ViewerControlServer`, `OrchestrationFacade` |
| **G6-07** | Le viewer n'a pas d'icône dans la barre des tâches alors que l'icône existe dans le dépôt. | Modéré | Corrigé le 12 décembre 2026 | §10.1, `Prism.Viewer.csproj` |
| **G6-08** | Une passe d'audit UI/UX et design pour un vrai produit V2. | Qualifié le 18/12/2026 | Audit livré et spécification réécrite ; reste ouvert au code (lots 4 à 9) | Lot S7 (§8.2) ; rapport : `docs/reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md` ; cible : `docs/launcher/USER_INTERFACE.md` |
| **G6-09** | Parcours utilisateur et problème de fond du Launcher. | Qualifié le 18/12/2026 | Parcours cible validé par Donovan le 18/12/2026 ; reste ouvert au code (lots 1 à 9) | §10.2 ; `docs/launcher/DECISIONS-INTERFACE-2026-12-18.md` |

**Détail des corrections** : [rapport de correction G6](../reviews/REV-71-RECETTE-G6-CORRECTIONS-2026-12-12.md).

### 10.2 G6-09 — Parcours utilisateur et problème de fond du Launcher

**Origine** : demande du propriétaire après la lecture des constats de recette. Ce sujet s'étudie
comme une **phase à part, après l'audit UI/UX (G6-08 / lot S7)**, et ne se traite pas maintenant :
l'audit UI/UX corrigera peut-être déjà une partie des défauts de parcours.

**Questions à instruire, sans réponse décidée d'avance :**

- ce que l'utilisateur fait au lancement, et ce que l'application lui propose à ce moment-là ;
- ce que la configuration par défaut implique réellement pour lui (profil, population, graine,
  pack, mode de démarrage) ;
- la cohérence entre la carte PRISM de l'accueil, le sélecteur *Hôte* / *Hôte + viewer* de
  l'écran PRISM, et ce qui se passe une fois la pile lancée.

**Gravité** : à qualifier en début de phase. **État** : qualifié le 18 décembre 2026. Les trois questions
ont leur réponse dans `docs/launcher/USER_INTERFACE.md` et `docs/launcher/DECISIONS-INTERFACE-2026-12-18.md`
(validé par Donovan le 18/12/2026) : une seule action « Nouveau run », un plan de run avec déroulement
borné ou continu, une Bibliothèque, une fiche Run, un tiroir Panneau Système et une barre de pile.
Aucune ligne de code n'est modifiée par le lot 0 ; la refonte est découpée en lots 1 à 9.

### 10.1 Ce que la correction a changé, et ce qu'elle n'a pas changé

- **G6-01** : `prism-host` devient `mandatory`, `prism-content` devient une dépendance livrée avec l'hôte (`requires` sur l'hôte, sélectionnée avec lui), `prism-viewer` reste `optional` et exige l'hôte et le pack.
- **G6-02** : le Launcher est construit en application fenêtrée ; aucun processus de la pile n'ouvre de console.
- **G6-03** : le mode viewer lit la population, la graine et le pack de l'expérience ; il n'y a plus de valeur codée en dur. L'origine des trajectoires (placement au coin, oscillation de cible) reste un sujet SYNE, décrit dans le rapport.
- **G6-04** : une seule carte PRISM, avec un sélecteur *Hôte* / *Hôte + viewer*.
- **G6-05** : la session live applique `region_delta` ; la palette et l'atlas viennent des identifiants réels du pack publiés dans l'instantané.
- **G6-06** : l'arrêt est coopératif et borné ; la mort d'un composant ne ferme plus les autres ni le Launcher.
- **G6-07** : icône d'application et de fenêtre déclarée dans le projet viewer et dans les manifestes.

---

## Points restés ouverts dans ce document

- Pas de dates : aucune jalon daté ne sera fixé avant consolidation des phase 2-4.
- L'ordre des phases Monographie V2 est conservé tel quel ; si une priorité émerge pendant la documentation (ex. un sous-système à détailler en premier), la route sera mise à jour explicitement.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 19 octobre 2026 | Création | Documentation de la roadmap projet LIVEX |
| 21 octobre 2026 | Mise à jour | Alignment with new specification base |
| 9 décembre 2026 | Ajout de la phase de réveil du site publié (section 8, devenue section 9) | Relevé du 9 décembre 2026 comparant le site publié au dépôt ([relevé](../reviews/CORRECTIONS-SITE-2026-12-09.md)) ; travail différé après clôture de la revue de consolidation V2 |
| 9 décembre 2026 | Ajout de la phase de nettoyage (section 9, devenue section 8) | Décisions du propriétaire du 9 décembre 2026 et inventaire factuel du même jour (§8.1) |
| 9 décembre 2026 | Décisions D1 à D5 et inversion des phases : nettoyage (§8) avant site (§9, dernière étape) | Arbitrages du propriétaire du 9 décembre 2026 : ordre des phases, `stash@{0}` abandonné, deux composants PRISM conservés (host et viewer), profil `full` défini, module nommé PRISM |
| 12 décembre 2026 | Ajout de la section 10 « G6 — constats de recette » (G6-01 à G6-08) | Les huit constats du propriétaire après la recette G6 sur machine neuve ; aucun point omis, chacun avec identifiant, gravité, état et renvoi |
| 12 décembre 2026 | Ajout de G6-09 « Parcours utilisateur et problème de fond du Launcher » (§10 et §10.2) | Demande du propriétaire : étudier ce sujet comme une phase à part, après l'audit UI/UX (G6-08 / lot S7), et non maintenant |
| 18 décembre 2026 | **Alignement documentaire (REV-11)** : G6 renvoie à la preuve `REV-65`, l'état d'intégration PRISM V2 est mis au 18 décembre 2026, les comptes de tests renvoient à `CHIFFRES-CANONIQUES.md` | Preuve de session automatisée du 12 décembre 2026 ; source unique des comptes |
