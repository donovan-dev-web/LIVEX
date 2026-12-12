# Audit documentation ↔ code — 12 décembre 2026

**Objet** : liste de corrections issues d'une vérification des documents transverses contre le code réel.
**Règle de cette passe** : constater, pas réécrire. Aucun document n'est modifié ici. Chaque écart porte sa preuve : chemin et ligne, ou commande.
**Ordre de lecture** : un dossier à la fois. Ce fichier couvre les transverses et `docs/ARCHITECTURE.md`. Les dossiers `prism/`, `syne/`, `echos/`, `launcher/`, `installer/`, `governance/`, `adr/` et `experiments/` viendront ensuite, chacun dans sa section.

**Verdicts** : `faux` (le code dit l'inverse), `périmé` (c'était vrai, plus maintenant), `incomplet` (vrai mais il manque l'essentiel), `ambigu` (deux lectures possibles), `confirmé`.

---

## 1. `docs/ARCHITECTURE.md`

| # | Ligne | Affirmation | Preuve dans le code | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| A1 | 13 | « les validations de release (viewer complet, intégration ECHOS/Launcher V2, empreinte de monde v2) restent ouvertes » | Le viewer est livré (P11), la session Launcher/ECHOS est livrée, et l'empreinte de monde est épinglée : `docs/prism/README.md`, `docs/prism/G2-REPORT.md`, `docs/governance/LIVEX-CURRENT-STATUS.md` | `périmé` |
| A2 | 139 | « Tests C# : xUnit + Moq » | `grep -rn "Moq" --include=*.csproj --include=*.props .` ne renvoie rien | `faux` |
| A3 | 161 | « `installer/` — Spécification seule, aucun code à ce jour » | `ls installer` : `Setup.App`, `Setup.Core`, `Setup.Tests.*`, `Setup.sln` | `faux` |
| A4 | 17 et 75 | Le diagramme dit « Contrat 1.0.0 cible », le texte dit « contrat gelé » | Même contrat, deux statuts : harmoniser | `ambigu` |
| A5 | 4 | Statut « RECETTE G6 ET PREUVES P11 RESTANTES » | G6 est bloquante, ce qui est exact, mais les preuves P11 ne sont plus « restantes » | `périmé` |

## 2. `docs/COMMUNICATION.md`

| # | Ligne | Affirmation | Preuve dans le code | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| C1 | 4-5 | Statut « intégration en cours », daté du 4 novembre | `launcher/` relaie les ordres à l'hôte, le viewer est livré | `périmé` |
| C2 | 37 | Flux de lecture : « viewer live encore à raccorder » | `prism/Prism.Host` expose le plan de contrôle ; le viewer relaie play/pause/stop (`docs/governance/LIVEX-CURRENT-STATUS.md`) | `faux` |
| C3 | 38 | Contrôle du run : « intégration en cours » | Manifeste PRISM reconnu, session pilotée (LAUNCHER-201/202) | `périmé` |
| C4 | 113 | « ECHOS peut aussi piloter le moteur depuis son interface » | ECHOS n'a plus d'interface (ADR-007) ; seul le Launcher présente les fenêtres | `faux` |
| C5 | 127-140 | Liste d'endpoints « principaux (prototype) » | `grep '@app.get("/api/' echos/echos/api/routes.py` donne aussi `calibration`, `prism-stream`, `prism-indicators`, `prism/compare`, `metrics/catalog`, `experiments/summary` | `incomplet` |

## 3. `docs/CI_CD.md`

| # | Ligne | Affirmation | Preuve dans le code | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| D1 | 4-5 | Statut `[STABLE]`, daté du 27 septembre | Le pipeline a changé depuis : jobs PRISM .NET, Launcher, Windows | `périmé` |
| D2 | 13 | « ECHOS (Python + React/TypeScript) », « PRISM (projet Unreal) » | L'interface ECHOS est retirée ; PRISM V2 est .NET et a son job de CI | `faux` |
| D3 | 18 | Les jobs ciblent `../syne/`, `../echos/`, `../prism/` | Les chemins réels sont `syne/`, `echos/`, `prism/` à la racine du dépôt | `ambigu` |
| D4 | 55 | « `dotnet test` (xUnit + Moq) » | Aucun paquet Moq dans le dépôt | `faux` |
| D5 | 58 | « Front (interface) : `npm ci` + Vitest/ESLint/Prettier » | Plus de front ; `npm ci` ne sert que `syne-mock` (`.github/workflows/ci.yml`) | `faux` |
| D6 | 39-64 | Table du pipeline | Jobs réels non décrits : `component-manifests`, `prism-dotnet`, `launcher-dotnet`, `syne-*` et `launcher-dotnet-windows` | `incomplet` |
| D7 | — | Aucune mention de l'installateur | `grep -n "installer" .github/workflows/ci.yml` ne renvoie rien, alors que `installer/Setup.Tests.*` existe | `incomplet` (trou réel) |

## 4. `docs/INSTALLATION.md`

| # | Ligne | Affirmation | Preuve dans le code | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| I1 | 118 | « Le fichier `../prism/LDK/LDK.uproject` fourni dans le dépôt » | `ls prism/LDK` : dossier absent ; le manifeste d'installation déclare PRISM V1 en composant externe | `faux` |
| I2 | 61, 106 | Le libellé du lien écrit `../prism/MANUAL_RUN.md` | La cible réelle est `docs/prism/MANUAL_RUN.md` ; le lien fonctionne, le texte affiché est faux | `ambigu` |
| I3 | 193 | `mkdir -p echos/data` puis base SQLite | Dossier créé à l'exécution, absent du dépôt : ce n'est pas un chemin mort | `confirmé` |

## 5. `docs/NAMING_CONVENTIONS.md`

| # | Ligne | Affirmation | Preuve dans le code | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| N1 | 50 | Contrat PRISM : `prism/TRANSPORT_API.md` | Fichier absent ; le contrat vit dans `docs/prism/API_CONTRACTS.md` (et la version 2.0.0 datée) | `faux` |
| N2 | 99 | Exemple de package Python : `echos/analysis/` | Chemin réel : `echos/echos/analysis/` | `faux` |
| N3 | 263 | Style C++/Unreal : hôte `../prism/LDK` | Dossier absent | `faux` |

## 6. `VERSIONING.md`

| # | Ligne | Affirmation | Preuve dans le code | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| V1 | 13, 18 | « chacun de ses trois composants (SYNE, ECHOS, PRISM) » | Le Launcher a sa propre version (`launcher/Directory.Build.props`), l'installateur aussi | `incomplet` |
| V2 | 80-81 | Tableau §8 : SYNE `0.17.0`, contrat `0.5.0` | Manifeste `syne/component.json` et constante du contrat : valeurs plus récentes. Le tableau se veut « release V1 », mais un lecteur y lit l'état courant | `ambigu` |

## 7. Ce qui est confirmé

Ces affirmations ont été vérifiées et tiennent. Elles ne demandent aucune correction.

| Affirmation | Preuve |
| :-- | :-- |
| SDK .NET pinné à la même version dans les deux `global.json` | `cat syne/global.json prism/global.json` |
| ECHOS expose son API sur son port documenté | `grep -n "ECHOS_PORT" echos/echos/server.py` |
| L'ingestion PRISM est branchée | `grep -n "ingest/prism" echos/echos/api/routes.py` |
| `PrismWorldAdapter` est la seule implémentation de `IWorld` | `grep -rn "class .*: IWorld" --include=*.cs syne prism` |
| ECHOS compte bien sept moteurs de métriques | `grep -rh "^ENGINE_NAME" echos/echos/analysis` |
| `syne-mock` démarre avec les valeurs documentées | `grep -n "agents\|maxTicks" syne-mock/src/config.js` |
| Les workflows cités existent | `ls .github/workflows` |
| La section `[Unreleased]` du changelog existe | `grep -n "Unreleased" CHANGELOG.md` |

## 8. Bilan du dossier

Un écart sur deux vient d'une **recopie qui a survécu à sa source**. Le cas le plus net : la CI décrit un front Vitest et un paquet Moq qui n'existent plus, alors que le pipeline réel a évolué sans que la page suive. Le second cas est l'inverse : un document nie ce qui existe, comme `ARCHITECTURE.md` qui déclare l'installateur sans code.

Ordre de correction proposé, du plus trompeur au plus cosmétique :

1. `ARCHITECTURE.md` A1, A3 et `COMMUNICATION.md` C2 à C4 : le lecteur y lit un état du projet qui n'est plus le sien.
2. `CI_CD.md` D2, D4 à D7 : la page décrit un pipeline qui n'existe pas, et tait un job manquant pour l'installateur.
3. `NAMING_CONVENTIONS.md` N1 à N3 : renvois vers des fichiers déplacés.
4. `VERSIONING.md` V1 et V2 : périmètre et lecture du tableau.
5. `INSTALLATION.md` I1 et I2 : texte de lien et hôte Unreal absent.

Les corrections se feront dans un lot séparé, avec une case par ligne de ce fichier.

---

## 9. Prochains dossiers

L'ordre retenu : `docs/prism/` (contrats et ADR d'abord), puis `docs/syne/`, `docs/echos/`, `docs/launcher/`, `docs/installer/`, `docs/governance/`, `docs/adr/`, `docs/experiments/`.

Chaque dossier ajoutera sa section à ce fichier, sans réécrire les précédentes.
---

# Dossier `docs/prism/` — 12 décembre 2026

Ordre suivi : contrats, puis specs, puis ADR. Les contrats sont lus **section par section** : ce que le contrat promet, où le code le tient, ce qui n'est pas tenu.

## 10. Contrat gelé 1.0.0 — `docs/prism/API_CONTRACTS.md`

Les quatre écarts de ce contrat sont les P1 à P4 du bilan ; ils sont repérés dans le tableau par leur §.

| § | Ligne | Ce que le contrat promet | Où le code le tient | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| 1 | 20-28 | Familles de messages, identifiants stables, commandes idempotentes, échec motivé | `prism/Prism.Contracts/CommandPayloadValidator.cs:10` ; fenêtre d'idempotence checkpointée | `confirmé` |
| 2.1 | 51-72 | Plafond de 8 Mio, pagination à curseur, `413` non paginable | `prism/Prism.Contracts/TickPaging.cs:17` (`MaximumTickResponseBytes = 8 * 1024 * 1024`) ; `Prism.Contracts.Tests/TickPagingContractTests.cs:112` | `confirmé` |
| 3 | 117 | `Miner`/`Fabriquer`/… occupent l'agent jusqu'à `busyUntilTick` | `prism/Prism.Core/Actions/ActionDurationTracker.cs:16` ; `CommandDispatchPhase.cs:15` | `confirmé` |
| 3 | 121 | Fraîcheur des inventaires d'agents : 1 000 ‰/tick | `prism/Prism.Host/Ticking/AgentLifecycleTickPhase.cs:10` (`freshnessDecayPermillePerTick = 1_000`) | `confirmé` |
| 3 | 109 | ACL de groupe stockée et **inerte** en 1.0.0 | `prism/Prism.Host/Ticking/AgentPerceptionTickPhase.cs:34` (`groupMembership: null`) | `confirmé` |
| **4** | **115-133** | Table des événements émis ; « les quatre événements réellement émis qui manquaient sont listés » (l. 178) | `macro_step_completed` est émis par le host (`prism/Prism.Host/Ticking/MacroActionTickPhase.cs:363`, `:708`), consommé par le viewer (`prism/Prism.Viewer/ViewerEntityStore.cs:176`), et **absent de la table** | `faux` |
| 4 | 128-131 | Six événements « réservés, non promis » | Aucune occurrence de `structure_completed`, `site_progress`, `block_changed_nearby`, `agent_status_changed`, `action_interrupted` hors tests | `confirmé` |
| **5.1** | **146** | « L'observation contient aussi l'état de soi : position, inventaire, outil en main, maîtrises, `status{ sheltered, onPath, night }` » — puis, même paragraphe : « l'outil en main, les maîtrises, `onPath` et `night` restent à raccorder » | Aucune occurrence de `onPath`, `night`, `heldTool` dans `prism/` : les quatre champs annoncés ne sont pas émis | `ambigu` |
| 5.2 | 158 | Positions de tous les agents, rayon de communication 50 | `syne/Simulation.Core/Configuration/CommunicationSettings.cs:41` (`TransmissionRange = 50`) | `confirmé` |
| **6** | **168** | « l'option `--connect` n'est pas encore exposée par son CLI » | `prism/Prism.Viewer/Program.cs:25` et `:311` : l'option existe, avec `--record` | `faux` |
| 7 | 170-172 | Plan de contrôle HTTP, routes de données, `/metrics` Prometheus | Routes réelles : `/control/prepare`, `/control/start`, `/control/pause`, `/control/resume`, `/control/stop`, `/control/checkpoint`, `/control/restore`, `/control/shutdown`, `/control/intervention`, `/control/status`, `/data/tick`, `/data/tick/result`, `/data/lockstep`, `/data/read`, `/metrics`, `/info`, `/health/*` | `confirmé` |
| 7 | 172 | « la compression du flux reste à implémenter » | Aucune occurrence de `gzip`/`Brotli`/`compression` dans `prism/Prism.Host` | `confirmé` |
| 8 | 174-186 | Matrice `CommandMatrixContractTests`, schémas JSON dans `schemas/` | Le test est dans `prism/Prism.Host.Tests/CommandMatrixContractTests.cs` ; `docs/prism/schemas/` contient trois schémas | `confirmé` |
| **9** | **189-197** | Tailles de départ « à confirmer par les benchmarks B2/B4 » | Les mesures existent : `docs/prism/PERFORMANCE.md`, `docs/prism/PERF-P9-PROFILE.md`, `docs/prism/G5-R3-REPORT.md` | `périmé` |

## 11. Contrat 2.0.0 en pré-release — `docs/prism/API_CONTRACTS-2.0.0.md`

| # | Ligne | Constat | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| P5 | 13 et 531 | Le §1 s'annonce « contrat **normatif** » ; le §15 dit « **La `2.0.0` n'est pas en vigueur** » | Les deux phrases sont dans le même document, sans renvoi de l'une à l'autre | `ambigu` |
| P6 | — | La mention « non en vigueur » est présente là où le contrat est **présenté** (`docs/prism/README.md:69`), mais absente là où il est **cité comme règle** | `docs/prism/DETERMINISM.md:58` (« règle : API_CONTRACTS-2.0.0.md §13 ») ; `docs/syne/CONFIGURATION.md:317` (« annonce 50 blocs, le code s'aligne ») | `incomplet` |
| — | 544-557 | Neuf conditions avant mise en vigueur | La condition C3 (rayon 50 par défaut) est déjà vraie dans le code : `CommunicationSettings.cs:41` ; `configs/simulation/reference.json` ne porte pas la clé, donc ne la contredit pas | `confirmé` (constat) |

Le contrat gelé reste la référence par défaut : les quatre rappels internes du 1.0.0 (l. 49, 109, 134, 178) renvoient bien à la `2.0.0` comme cible, jamais comme règle du fil.

## 12. Contrat d'observabilité 0.9.0 — `docs/syne/API_CONTRACTS.md`

Le code déclare `0.9.0` : `syne/Simulation.Core/Observability/ObservabilityContract.cs:63`. Le document, lui, s'arrête à `0.8.0`.

| # | Ligne | Constat | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| P7 | 5 | En-tête « Dernière mise à jour : 4 novembre 2026 », aucune mention de la version `0.9.0`. Les versions `0.6.0` et `0.7.0` ne sont pas non plus situées | `ObservabilityContract.cs:63` (`Version = "0.9.0"`) | `périmé` |
| P8 | — | Le message `world.events` (une trame par tick, REV-47) n'est décrit nulle part | `ObservabilityContract.cs:299` (`WorldEvents = "world.events"`) ; `ObservabilitySerializer.cs:317` (`WorldEventsMessage`) ; aucune occurrence dans `docs/syne/*.md` | `faux` |
| P9 | 190 | `conflict` figure dans la liste des types d'événements | Aucune occurrence de `"conflict"` dans `syne/` ni `echos/` | `faux` |
| P10 | 272 | `readCount` (livres) et `memberCount` (territoires) : retirés en `0.7.0` | Le texte ne les cite plus, mais **ne dit pas** qu'ils ont existé puis disparu : un consommateur qui les lit encore ne trouve aucune trace du retrait | `incomplet` |
| P11 | 137-158 | Exemple de snapshot : `version 0.2.0`, `engineVersion 0.11.0`, `runId: run-abc` | `runId` réel : `run-{seed}` (`ObservabilityContract.cs`, `RunIdFor`) ; l'exemple contredit le texte du même document | `périmé` |
| — | 186-273 | `plan_changed`, `production_engagement`, `world_delta`, absence de `failures`, `maxBondDistance` nullable | Conforme au code (`ProductionEngagement`, `WorldDelta`, `groups[]`) | `confirmé` |

Note de code, pas de document : le commentaire de `ProductionEngagement` (`ObservabilityContract.cs`, l. 226) annonce encore `failures` dans la charge utile, alors que la remarque du même fichier (l. 68) le déclare retiré en `0.9.0`. À corriger côté code.

## 13. Specs — `docs/prism/`

| # | Document | Affirmation | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- |
| P12 | `RENDERING_SPEC.md:89` | « Le branchement au flux WebSocket et l'affichage des calques dans la fenêtre restent à faire » | `prism/Prism.Viewer/ViewerReadStreamClient.cs` et `ViewerControlServer.cs` existent ; `Program.cs:311` accepte `--connect` | `périmé` |
| P13 | `PERSISTENCE.md:15` | « un fichier SQLite par run … avec compression de chunks par `Deflate`/`Brotli` de la BCL » | Aucune occurrence de `Deflate`/`Brotli` dans `prism/Prism.Host/Persistence` ; `WorldCheckpointStore.cs:187` écrit `user_version = 2` sans compression | `faux` |
| — | `SIMULATION_LOOP.md` | Douze phases de tick | `prism/Prism.Host/Ticking/WorldTickPhase.cs:5-16` : douze valeurs, `Output` en 12 | `confirmé` |

Specs non auditées dans cette passe, à traiter au prochain lot : `AGENT_INTERFACE.md`, `ARCHITECTURE.md`, `ASSETS.md`, `CONFIGURATION.md`, `CONTENT_SPEC.md`, `DATA_MODEL.md`, `DETERMINISM.md`, `PACKAGING.md`, `PERFORMANCE.md`, `RESPONSIBILITIES.md`, `SYSTEMS_SPEC.md`, `VISION.md`, `MANUAL_RUN.md`.
## 14. ADR — `docs/prism/adr/`

| # | ADR | Statut affiché | État réel | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| P14 | ADR-004 | `[Proposed]` | Décision en service : PRISM V2 porte le monde, refonte livrée P2–P11 | `docs/prism/README.md` (statut V2), `docs/prism/G2-REPORT.md` | `faux` |
| P15 | ADR-005 | `[Proposed]` | Stack Silk.NET en service | `prism/Prism.Viewer/Prism.Viewer.csproj:12-13` (`Silk.NET.GLFW`, `Silk.NET.Input` 2.22.0) | `faux` |
| P16 | ADR-007 | `[Proposed]` | RNG entier en service | `prism/Prism.Core/Determinism/Xoshiro256StarStar.cs` | `faux` |
| P17 | ADR-008 | `[Proposed]` | Contrat SYNE↔PRISM `1.0.0` gelé et implémenté | `docs/prism/API_CONTRACTS.md` (gel du 4 novembre) ; `CommandPayloadValidator.cs` | `faux` |
| P18 | ADR-009 | `[Proposed]` | Planification dans SYNE livrée | `syne/Simulation.Core/Cognition/CognitionPipeline.Planning.cs` | `faux` |
| P19 | ADR-010 | `[Proposed]` | Eau statique et gabarits en service | `prism/Prism.Content/ContentPackCompiler.cs` et compilateurs de règles | `faux` |
| — | ADR-015 | `[Superseded]` avec motif daté | Retrait motivé par une mesure, lien vers le rapport | `docs/prism/adr/ADR-015-champs-distance-bfs-par-classe.md:3` | `confirmé` — modèle à suivre |

Aucune contradiction de décision trouvée entre deux ADR acceptés dans cette passe. Le problème est de statut, pas de fond : six ADR « proposés » décrivent le code qui tourne.

## 15. Promesses de contrat non tenues — à trancher par le propriétaire

Ces points demandent une décision de conception. L'audit les signale, il ne les tranche pas.

1. **État de soi de l'observation** (§5.1 du contrat `1.0.0`) : `onPath`, `night`, outil en main et maîtrises sont annoncés puis dits « à raccorder ». Soit on les émet, soit on les retire du paragraphe.
2. **Compression du stockage** (`PERSISTENCE.md:15`) : le format promet `Deflate`/`Brotli`. Le code écrit du SQLite brut.
3. **`macro_stalled`** : le host l'émet comme motif d'`action_failed` (`MacroActionTickPhase.cs:129`), la `2.0.0` le documente comme ajout MINOR du 11 décembre, mais le contrat **gelé** `1.0.0` ne le liste pas. Le fil a donc changé sous une version gelée.
4. **`macro_step_completed`** : même question, côté événement.
5. **`conflict`** : type d'événement documenté et jamais émis.
6. **ACL de groupe** : stockée et inerte, documentée comme telle ; la décision D3 du contrat `2.0.0` la rendra effective.

## 16. Ce que le code émet sans contrat

| Source | Ce qui est émis | Où c'est émis | Où c'est documenté |
| :-- | :-- | :-- | :-- |
| PRISM | événement `macro_step_completed`, charge `{step, quantityAcquired}` | `MacroActionTickPhase.cs:363`, `:708` | nulle part |
| PRISM | motif d'échec `macro_stalled` | `MacroActionTickPhase.cs:129` | `API_CONTRACTS-2.0.0.md` seulement, pas la `1.0.0` |
| SYNE | message `world.events` (une trame par tick) | `ObservabilityContract.cs:299`, `ObservabilitySerializer.cs:317` | nulle part |
| SYNE | retrait de `readCount` et `memberCount` | `ObservabilityContract.cs:41-48` | retrait non consigné dans le document |

## 17. Constat hors périmètre : l'installateur n'a pas de job de CI

À consigner, pas à corriger ici. `.github/workflows/ci.yml` ne contient aucune occurrence de `installer` : ni build, ni tests, alors que `installer/Setup.Tests.*` existe et que `docs/CI_CD.md` ne mentionne pas ce trou.

Ligne de correction proposée, à appliquer par le propriétaire du pipeline :

```yaml
  installer-dotnet:
    name: Build & tests (installer .NET)
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          global-json-file: installer/global.json   # ou la version du socle
      - run: dotnet restore installer/Setup.sln
      - run: dotnet build installer/Setup.sln --no-restore --configuration Release --warnaserror
      - run: dotnet test installer/Setup.sln --no-build --configuration Release
```

La CI n'est pas modifiée dans ce lot.

## 18. Bilan du dossier PRISM

**19 écarts** : 11 `faux`, 4 `périmé`, 2 `incomplet`, 2 `ambigu`.

Le motif du dossier n'est plus la recopie : c'est le **statut qui n'a pas suivi le travail**. Six ADR sont marqués « proposés » et décrivent le code en service. Le contrat d'observabilité est daté de novembre et décrit `0.8.0` quand le code est en `0.9.0`. Deux documents disent qu'une chose manque : le `--connect` du viewer est livré, la compression ne l'est pas.

Le cas le plus grave reste celui demandé : **un champ promis que personne n'émet**. Ici, c'est l'état de soi de l'observation (§5.1), et un consommateur peut coder dessus.
---

## 19. Les treize documents PRISM restants — quatre questions et verdict de fichier

Critère appliqué : un développeur qui ne connaît pas LIVEX doit comprendre l'état réel, la vision, le fonctionnement, et savoir quoi modifier sans ouvrir le code. Une information ancienne qui pollue un document vivant doit partir ou passer derrière un bandeau.

Légende des colonnes : **Q1** état réel, **Q2** vision et objectifs, **Q3** fonctionnement sans le code, **Q4** quoi modifier, où et comment.

| Document | Q1 état réel | Q2 vision | Q3 fonctionnement | Q4 quoi modifier | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `AGENT_INTERFACE.md` (126 l.) | Oui : statut du 15 novembre, adaptation cognitive livrée, contrat 1.0.0 gelé | Non : aucun objectif, aucun renvoi | Oui : croyances, désirs, planification, macro-actions, groupes | Partiel : nomme `PrismObservationMapper` et `CognitionPipeline.ApplyExternalObservations`, sans chemin de fichier | **garder** — sa place est dans `docs/syne/`, il décrit SYNE |
| `ARCHITECTURE.md` (131 l.) | Oui, sauf le statut « P12/P13 à faire » alors que le ROADMAP les dit reportées | Oui : renvoie à `VISION.md` | Oui : arborescence des sept projets, flux host/viewer | Oui : une ligne par projet, rôle de chacun | **garder** — corriger le statut P12/P13 |
| `ASSETS.md` (371 l.) | Partiel : « ce qui existe, ce qui est à produire », mais 300 lignes de fiches de production | Non | Oui : chargement, repli procédural, formats | Oui : §5 donne le fichier de code et la constante à modifier | **réécrire** en inventaire du livré ; **archiver** les fiches de production |
| `CONFIGURATION.md` (71 l.) | Non : spécification du 2 novembre, clés qui n'existent pas | Non | Non : décrit des clés que le code ne lit pas | Trompeur : dit exactement quoi éditer, et ces clés ne sont lues nulle part | **réécrire** |
| `CONTENT_SPEC.md` (306 l.) | Oui : compilateur et pack minimal livrés | Non | Oui : organisation d'un pack, fiches, cinq chaînes | Oui : où poser les fichiers, ce que le compilateur valide | **garder** |
| `DATA_MODEL.md` (143 l.) | Partiel : modèle 2.5D décidé et décrit, sans statut de livraison | Non | Oui : bloc, régions, colonnes et surcharges, piles, agents | Oui : types et fichiers du noyau | **garder** |
| `DETERMINISM.md` (110 l.) | Oui : cinq piliers, empreintes, tests | Non | Oui : flux de hasard, empreintes, runs dorés | Oui : où ajouter un tirage et comment ne pas casser une empreinte | **garder** |
| `PACKAGING.md` (118 l.) | Oui : hôte, viewer et pack publiés, recette machine propre ouverte | Non | Oui : contenu d'un paquet, `component.json`, résolution par le Launcher | Oui : `prism/scripts/publish.sh`, `scripts/release/publish_prism_v2.py` | **garder** |
| `PERFORMANCE.md` (230 l.) | Non : budgets présentés comme cible, sans les mesures du 15 et du 29 novembre en tête | Non | Oui : budget par phase, techniques, mémoire, rendu | Partiel : dit quoi optimiser, pas où en est l'écart | **réécrire** — mettre les mesures et le verdict G1/L6 en tête |
| `RESPONSIBILITIES.md` (179 l.) | Oui : extraction datée, R3 bornée par le coût du tick | Non | Oui : tableau de répartition et « ce que PRISM ne fait jamais » | Oui : fichiers à retirer, plan par étapes | **garder** — corriger la phrase absolue du §4 |
| `SYSTEMS_SPEC.md` (112 l.) | Oui : ledger et socle des actions/conteneurs implémentés | Non | Oui : chaînes de production, structures, chantiers, coopération | Partiel : décrit les systèmes, nomme peu les fichiers | **garder** |
| `VISION.md` (82 l.) | Oui : statut P0–P11 daté | Oui : problème, objectifs, principes, périmètre, questions de recherche | Non, et ce n'est pas son rôle | Non, et ce n'est pas son rôle | **garder** — document de cadrage |
| `MANUAL_RUN.md` (214 l.) | Oui : vérifié le 15 novembre, commandes testées | Non, hors sujet | Oui : chaque commande et son effet | Oui : chemins, drapeaux, prérequis | **garder** — modèle du genre |

## 20. Écarts trouvés dans ces treize documents

| # | Document | Ligne | Constat | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| S1 | `ARCHITECTURE.md` | 3 | Statut « P12/P13 À FAIRE » | `ROADMAP.md:36` : « P12–P13 reportées après l'implémentation complète » | `ambigu` |
| S2 | `CONFIGURATION.md` | 21-38 | Clés `genMaxAttempts`, `borderWidth`, `structureWear`, `transferMaxDistance` : documentées, jamais lues | `grep -rn` sur `prism/` et `configs/` : aucune occurrence hors markdown | `faux` |
| S3 | `CONFIGURATION.md` | 38 | Ports `5182`, `5183`, `5184` | Aucune occurrence de ces nombres dans `prism/` ; `prism/component.json` ne déclare aucun numéro de port | `faux` |
| S4 | `RESPONSIBILITIES.md` | 50 | « `Simulation.Core` ne contient plus aucune classe de monde » | `ls syne/Simulation.Core/World` : `Obstacle.cs`, `Season.cs`, `Territory.cs`, `ResourceStocks.cs`, `SpatialGrid.cs`, `LineOfSight.cs` ; le paragraphe précise ensuite que `WorldSize`, `WorldDescription` et `Position` restent | `ambigu` |
| S5 | `ASSETS.md` | 13 | Cite la capture `tmp/prism-captures/assets-final.png` | Dossier absent du dépôt ; le document dit lui-même (l. 306) que `tmp/` n'est pas versionné : la preuve annoncée n'est pas consultable par un lecteur | `incomplet` |
| S6 | `PERFORMANCE.md` | 11-18 | Budgets 50 ms et 250 ms par tick, sans état mesuré | `ROADMAP.md:4` : 431,5 ms/tick à 100 agents et 850 ms à 1 000 agents le 15 novembre ; 1 116 ms à 1 000 agents le 29 novembre | `incomplet` |

## 21. Les six ADR « Proposed » : la preuve pour le propriétaire

Statut inchangé, comme demandé. Le propriétaire tranchera l'acceptation ; voici la trace.

| ADR | Décision | Fichier de code qui l'applique | Ligne ou repère |
| :-- | :-- | :-- | :-- |
| ADR-004 | PRISM devient autorité du monde ; SYNE ne porte plus que les agents | `prism/Prism.Host/Ticking/WorldTickPhase.cs` ; `prism/Prism.Core/World/MovementGraph.cs` | douze phases du tick monde, l. 3-16 ; graphe de déplacement 2.5D |
| ADR-005 | Stack .NET, Silk.NET, headless | `prism/Prism.Viewer/Prism.Viewer.csproj` | `Silk.NET.GLFW` et `Silk.NET.Input` 2.22.0, l. 12-13 |
| ADR-007 | Déterminisme entier, flux de hasard explicites | `prism/Prism.Core/Determinism/Xoshiro256StarStar.cs` | générateur entier, seule source de hasard du noyau |
| ADR-008 | Contrat SYNE↔PRISM par macro-actions | `prism/Prism.Contracts/ContractMessages.cs` ; `prism/Prism.Contracts/CommandPayloadValidator.cs` | enveloppes d'observation l. 50 ; validation des charges l. 10 |
| ADR-009 | Planification dans SYNE, savoir des recettes côté SYNE | `syne/Simulation.Core/Cognition/CognitionPipeline.Planning.cs` | planificateur SYNE, activé par `agents.planner` |
| ADR-010 | Eau statique, gabarits, conservation | `prism/Prism.Core/World/WaterBodyGenerator.cs` ; `prism/Prism.Content/ContentPackCompiler.cs` | génération d'eau ; compilation des gabarits |

ADR-015 montre le modèle inverse et il est correct : statut `[Superseded]`, motif daté, lien vers la mesure qui a retiré la décision.

## 22. À supprimer, à archiver

- **À supprimer** : aucun document entier dans cette liste. Chacun porte au moins une information juste et utile.
- **À archiver derrière un bandeau** : *annulé le 12 décembre 2026* — la règle R1 (§24) interdit les bandeaux d'historique dans la documentation vivante. La §3 « Fiches détaillées » et la §6 « Ordre de production conseillé » de `ASSETS.md` seront **supprimées** à la réécriture, avec une entrée au `CHANGELOG.md`.
- **À réécrire avant de garder** : `CONFIGURATION.md` (clés fantômes), `PERFORMANCE.md` (mesures absentes), `ASSETS.md` (inventaire du livré).

## 23. Bilan de cette seconde passe PRISM

**13 documents audités, 13 verdicts : 10 `garder`, 3 `réécrire` (dont un avec archivage partiel), 0 `supprimer`.**

**6 écarts** : 2 `faux`, 2 `incomplet`, 2 `ambigu`.

La réponse à Q4 est la plus faible du dossier. Trois documents seulement disent précisément quel fichier modifier : `ASSETS.md` §5, `PACKAGING.md` et `RESPONSIBILITIES.md`. Les autres nomment des classes sans chemin, ce qui oblige à chercher — exactement ce que le critère interdit.

Le cas `CONFIGURATION.md` est le plus dangereux : il est court, il a l'air opérationnel, il donne un bloc JSON à copier, et la moitié des clés ne sont lues par personne. Un développeur qui suit ce document configure dans le vide et croit le faire.
---

## 24. Deux règles de rédaction adoptées le 12 décembre 2026

**R1 — pas de bandeau d'historique dans la documentation vivante.** L'historique vit dans `CHANGELOG.md` et `VERSIONING.md`. Un élément dépassé se retire. Il ne reste que s'il explique une notion technique actuelle, et alors il l'explique sans se raconter comme un vestige. Les fichiers entièrement historiques vont en archive et un index d'archive les liste.

Conséquence sur `ASSETS.md` §3 « Fiches détaillées » et §6 « Ordre de production conseillé » : **pas de bandeau**. Ces deux sections seront supprimées au moment de la réécriture, avec une entrée au `CHANGELOG.md`. La phrase du §22 qui proposait un archivage est annulée par cette règle.

**R2 — un ADR « Proposed » que le code applique passe en « Accepted »**, et l'ADR cite le fichier et la ligne qui l'applique. Si la preuve ne montre qu'une partie de la décision, le statut ne change pas et l'audit le dit.

**R3 — chaque classe, fichier ou clé citée porte son chemin.** Cette règle vient de la question 4 : la plupart des documents nomment des classes sans dire où elles vivent. Elle s'applique à toute réécriture, et d'abord aux trois documents signalés (`CONFIGURATION`, `PERFORMANCE`, `ASSETS`).

## 25. Application de R2 aux six ADR PRISM

| ADR | Nouveau statut | Preuve citée dans l'ADR | Décision |
| :-- | :-- | :-- | :-- |
| ADR-004 | `[Accepted — géométrie précisée par ADR-011]` | `prism/Prism.Host/Ticking/WorldTickPhase.cs:3-16`, `prism/Prism.Core/World/MovementGraph.cs`, `DeterministicRandom.cs:5` | acceptée |
| ADR-005 | `[Accepted]` | `prism/Prism.Viewer/Prism.Viewer.csproj:12-13`, `prism/Prism.Host/Program.cs:64` | acceptée |
| ADR-007 | `[Accepted]` | `DeterministicRandom.cs:7` et `:34`, `RandomStreamNames.cs:5-13`, `Xoshiro256StarStar.cs` | acceptée |
| ADR-008 | `[Accepted]` | `ContractMessages.cs:50`, `IWorldHost.cs:3`, contrat `1.0.0` gelé | acceptée |
| ADR-009 | `[Accepted]` | `CognitionPipeline.Planning.cs`, `SimulationOptionsValidator.cs:606`, `KnowledgeSettings.cs:12` | acceptée, avec réserve écrite : variante « riche » partielle (livres lus, découverte par essai non livrée) |
| ADR-010 | `[Proposed]` inchangé | — | **partielle** : la conservation est en place (`prism/Prism.Core/Accounting/MatterLedger.cs:46-47`), les gabarits aussi, mais la propriété `infinite` d'une source d'eau n'existe nulle part : `grep -rn "infinite" prism/content prism/Prism.Content` ne renvoie rien. Le propriétaire tranche |

## 26. Dossier `docs/syne/` — les vingt documents

Légende : **Q1** état réel, **Q2** vision, **Q3** fonctionnement sans le code, **Q4** quoi modifier, où et comment.

| Document | Q1 | Q2 | Q3 | Q4 | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `README.md` (82 l.) | Oui : rôle, lancement, interfaces | Non | Oui : dépendances, interfaces, commandes | Oui : commande de lancement complète | **garder** |
| `ARCHITECTURE.md` (144 l.) | Partiel : pas de statut de livraison daté | Non | Oui : sous-systèmes, scheduler, LOD | Oui : §4 donne l'organisation du code par couche | **garder** |
| `API_CONTRACTS.md` (355 l.) | Non : décrit `0.8.0` quand le code est en `0.9.0` (voir §12) | Non | Oui : snapshot, événements, contrôle | Partiel : pas de chemin de fichier par champ | **réécrire** |
| `COGNITIVE_ARCHITECTURE.md` (107 l.) | Partiel | Non | Oui : BDI, pipeline, perception, mémoire | Oui : fichiers de cognition nommés | **garder** |
| `COMMUNICATION_PROTOCOL.md` (139 l.) | Partiel | Non | Oui : sept types, modèle, diffusion, relais | Oui : classes et réglages cités | **garder** |
| `CONFIGURATION.md` (580 l.) | Oui : clés réelles, validateur présent | Non | Oui : priorité, profils, effets | Oui : `SimulationOptionsValidator.cs`, `TrustSettings.cs`, `KnowledgeSettings.cs` | **garder** |
| `DATA_MODEL.md` (206 l.) | Oui | Non | Oui : monde, entité, observations | Oui : types et fichiers | **garder** |
| `DETERMINISM.md` (170 l.) | Oui : quatre piliers, PRNG, empreintes | Non | Oui : `xoshiro256**`, sérialisation RNG | Oui : où sont les flux et ce qui casse une empreinte | **garder** |
| `ISSUES.md` (215 l.) | Oui : backlog daté | Non | Non, et ce n'est pas son rôle | Non | **garder** comme registre de tickets |
| `PERFORMANCE.md` (202 l.) | Partiel : budget à 1 000 entités présenté sans mesure datée en tête | Non | Oui : quatre stratégies | Partiel | **réécrire** |
| `PERSISTENCE.md` (133 l.) | Oui : migration V1→V2, état RNG | Non | Oui : 11 tables vérifiées, reprise exacte | Oui : `CREATE TABLE` et fichiers cités | **garder** |
| `ROADMAP.md` (92 l.) | Oui : phases et jalons | Oui | Non | Non | **garder** |
| `SIMULATION_LOOP.md` (98 l.) | Partiel | Non | Oui : tick, quinze étapes, fréquences, LOD | Oui : ordre et fichiers de boucle | **garder** |
| `SOCIAL_NETWORK.md` (115 l.) | Oui | Non | Oui : cohésion, LOD, leader | Oui : classes de groupes | **garder** |
| `SYNTHESIS_SPECS.md` (125 l.) | Oui | Oui | Partiel : recoupe `ARCHITECTURE` et `SYSTEMS_SPEC` | Non | **fusionner** dans `ARCHITECTURE.md` — c'est une synthèse, pas une spec |
| `SYSTEMS_SPEC.md` (161 l.) | Oui | Non | Oui : monde, ressources, systèmes | Oui | **garder** |
| `TESTING.md` (93 l.) | Faux sur un point : « Moq — isolation des dépendances » | Non | Oui : périmètre par système, tests de déterminisme | Partiel | **réécrire** |
| `TICK_QUANTITIES.md` (111 l.) | Oui : classement A/B/C daté, statut `PROPOSITION` | Non | Oui : ce qui suit `dt` et ce qui reste en ticks | Oui | **garder** — le statut de proposition est honnête |
| `VISION.md` (59 l.) | Oui : rôle, principes, ambition | Oui | Non, et ce n'est pas son rôle | Non | **garder** — renvoie au cadrage |
| `CHANGELOG.md` (566 l.) | Oui | Non | Non | Non | **garder** — c'est le lieu de l'historique (R1) ; statut `[DRAFT]` à passer `[STABLE]` |

## 27. Écarts trouvés dans `docs/syne/`

| # | Document | Ligne | Constat | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| Y1 | `TESTING.md` | 18 | « Moq — isolation des dépendances » | `grep -rn "Moq\|NSubstitute" --include=*.csproj syne` : aucun paquet | `faux` |
| Y2 | `API_CONTRACTS.md` | 5 | Version `0.9.0` absente du document | `ObservabilityContract.cs:63` | `périmé` (déjà consigné §12) |
| Y3 | `SYNTHESIS_SPECS.md` | 11-125 | Reprend des décisions déjà portées par `ARCHITECTURE.md` et `SYSTEMS_SPEC.md` | Comparaison des sections 2 et 3 | `incomplet` (doublon) |
| Y4 | `PERFORMANCE.md` | 25 | Budget de tick sans mesure datée en tête | `ROADMAP.md:4` donne les mesures | `incomplet` |

## 28. ADR SYNE : statuts

**Aucun ADR SYNE n'est en « Proposed ».** Sur 17 ADR : 11 portent « Historique — décision acceptée à l'époque » (001, 002, 006 à 011, 013, 014), un porte « Historique — précisée par ADR-017 » (005) et cinq portent « Acceptée » (015 à 019). R2 ne change donc rien ici.

Ces ADR « Historique » restent leur propre trace : un ADR est un enregistrement de décision, pas un document vivant. R1 ne les vise pas. L'index d'archive demandé par R1 reste à créer ; il n'existe pas encore.

## 29. Bilan du dossier SYNE

**20 documents audités, 20 verdicts : 16 `garder`, 3 `réécrire` (`API_CONTRACTS`, `TESTING`, `PERFORMANCE`), 1 `fusionner` (`SYNTHESIS_SPECS`), 0 `supprimer`.**

**4 écarts** : 1 `faux`, 1 `périmé` (déjà consigné), 2 `incomplet`.

Le dossier SYNE est plus sain que PRISM : les chemins de fichiers sont souvent donnés, le validateur de configuration existe, et les ADR sont datés avec leurs motifs. Le défaut récurrent reste le même que dans PRISM : une même erreur de paquet (`Moq`) recopiée dans trois documents, et des mesures qui vivent dans le ROADMAP au lieu d'être en tête du document de performance.
---

# Dossiers `docs/echos/`, `docs/launcher/`, `docs/installer/` — 12 décembre 2026

Mêmes quatre questions, même verdict de fichier. Légende : **Q1** état réel, **Q2** vision, **Q3** fonctionnement sans le code, **Q4** quoi modifier, où et comment.

## 30. `docs/echos/` — vingt documents

Constante de tout le dossier : ECHOS est **mis de côté pour la V2** et sera refondu en V3 (décision du 10 décembre 2026). Un seul document le dit.

| Document | Q1 | Q2 | Q3 | Q4 | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `README.md` (68 l.) | Non : les badges annoncent « STABLE » et 419 tests, **sans dire que l'analyse est mise de côté** | Non | Oui : les sept moteurs, l'API | Partiel | **réécrire** — une phrase sur la mise de côté suffit |
| `VISION.md` (44 l.) | Non : décrit l'ambition sans la décision V3 | Oui | Non | Non | **garder** — ajouter le renvoi au ROADMAP |
| `ARCHITECTURE.md` (115 l.) | Partiel | Non | Oui : ingestion, analyse, API | Oui : modules Python nommés | **garder** |
| `ROADMAP.md` (93 l.) | **Oui** : §2 bis porte la décision V3 et ce que la V2 doit continuer d'émettre | Oui | Non | Non | **garder** — c'est la source de vérité de la décision |
| `API_REST.md` (637 l.) | Partiel | Non | Oui : chaque route et sa charge | Oui : `echos/echos/api/routes.py` | **garder** |
| `ANALYSIS_FOUNDATIONS.md` (3 529 l.) | Non : aucun statut de livraison par section | Partiel | Oui : fondements des sept moteurs | Partiel | **garder** — relecture profonde non faite |
| `METRICS_SPEC.md` (387 l.) | Oui | Non | Oui : formules et seuils | Oui | **garder** |
| `METRICS_DICTIONARY.md` (111 l.) | Oui | Non | Oui : chaque métrique et son sens | Oui | **garder** |
| `EMERGENCE_INDICATORS.md` (161 l.) | Oui | Non | Oui | Oui | **garder** |
| `CAUSAL_ANALYSIS.md` (84 l.) | Oui | Non | Oui : chaînes causales | Oui | **garder** |
| `LOGGING_INSTRUMENTATION.md` (155 l.) | Oui | Non | Oui : ce qui est journalisé | Oui | **garder** |
| `REFERENCE_SCENARIOS.md` (231 l.) | Oui | Non | Oui : scénarios et attendus | Oui | **garder** |
| `EXPERIMENT_COMPARISON.md` (55 l.) | Oui | Non | Oui | Non | **garder** |
| `BENCHMARKS.md` (91 l.) | Oui | Non | Oui | Non | **garder** |
| `LIMITATIONS.md` (31 l.) | Oui : ce qu'ECHOS ne fait pas | Non | Non | Non | **garder** — court et utile |
| `ECHOS_SYNTHESIS.md` (125 l.) | Partiel | Oui | Partiel : recoupe `ARCHITECTURE` | Non | **fusionner** dans `ARCHITECTURE.md` |
| `DYNAMIC_VIABILITY_INDEX.md` (1 349 l.) | Non : statut `[DRAFT]` dans un dossier `STABLE` | Oui | Oui : indice de viabilité | Partiel | **garder** — statut à clarifier par le propriétaire |
| `ISSUES.md` (175 l.) | Oui | Non | Non | Non | **garder** — registre de tickets |
| `TESTING.md` (390 l.) | Partiel : `[DRAFT]` alors que les tests tournent | Non | Oui : périmètre, comptes datés | Oui : fichiers de test | **garder** — statut à passer |
| `CHANGELOG.md` (398 l.) | Oui | Non | Non | Non | **garder** — lieu de l'historique |

## 31. `docs/launcher/` — dix-huit documents

| Document | Q1 | Q2 | Q3 | Q4 | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `README.md` (108 l.) | Partiel : « release V1 disponible, session PRISM V2 opérationnelle » mais ne cite pas `--batch` | Non | Oui | Partiel | **garder** |
| `ROADMAP.md` (290 l.) | Oui : échelle **L0 à L7**, relevé du 17-18/10, portes non fermées | Oui | Non | Non | **garder** |
| `ARCHITECTURE.md` (386 l.) | Partiel : `[DRAFT]` | Non | Oui : couches, composition | Oui : projets `Launcher.*` | **garder** |
| `INTEGRATION_CONTRACT.md` (454 l.) | Oui : §11, vérification au manifeste (L7) | Non | Oui : contrats par composant | Oui | **garder** |
| `COMPONENTS.md` (452 l.) | Oui | Non | Oui : rôles et dépendances | Oui | **garder** |
| `DATA_FLOW.md` (451 l.) | Oui | Non | Oui : flux de données | Oui | **garder** |
| `NETWORK.md` (652 l.) | Oui | Non | Oui : ports, réservation | Oui : `EnvironmentChecker.cs` | **garder** |
| `PACKAGE_FORMAT.md` (320 l.) | Oui | Non | Oui : format `.livexp` | Oui : `LivexPackageReader.cs` | **garder** |
| `PACKAGING.md` (256 l.) | Oui | Non | Oui : production des paquets | Oui | **garder** |
| `EXPERIMENTS.md` (393 l.) | Oui | Non | Oui : campagnes | Oui | **garder** |
| `OBSERVABILITY.md` (324 l.) | Oui | Non | Oui | Oui | **garder** |
| `USER_INTERFACE.md` (475 l.) | Oui : intentions, écarts connus | Oui | Oui : organisation générale | Partiel | **fusionner** avec `GUI.md` — deux documents pour une interface |
| `GUI.md` (502 l.) | Partiel | Non | Oui : grille, jetons, maquette | Partiel | **fusionner** dans `USER_INTERFACE.md` |
| `LAUNCHER_SYNTHESIS.md` (122 l.) | Oui | Oui | Partiel : recoupe `ARCHITECTURE` | Non | **fusionner** dans `ARCHITECTURE.md` |
| `VISION.md` (209 l.) | Oui | Oui | Non | Non | **garder** |
| `ISSUES.md` (291 l.) | Oui | Non | Non | Non | **garder** |
| `TESTING.md` (267 l.) | Oui | Non | Oui | Oui | **garder** |
| `CHANGELOG.md` (477 l.) | Oui | Non | Non | Non | **garder** |

## 32. `docs/installer/` — dix documents

| Document | Q1 | Q2 | Q3 | Q4 | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `README.md` (235 l.) | Oui : installateur 1.0.0 livré | Partiel | Oui | Oui | **garder** |
| `SPECIFICATION.md` (408 l.) | Oui : exigences de référence V1.0.0, `sudo` exclu, Linux glibc | Non | Oui | Oui : exigences numérotées | **garder** |
| `ARCHITECTURE.md` (653 l.) | Oui | Non | Oui : modules, flux d'installation | Oui | **garder** |
| `COMMANDES.md` (369 l.) | Oui : reflète l'implémentation vérifiée | Non | Oui : chaque commande | Oui | **garder** — modèle du dossier |
| `COMPONENTS.md` (285 l.) | **Non** : liste « Contrats » comme composant installé, absent du manifeste | Non | Oui | Oui | **réécrire** |
| `TESTING.md` (337 l.) | **Faux** : annonce des jobs CI Windows et Linux pour l'installateur | Non | Oui | Oui | **réécrire** |
| `GUIDE-UTILISATEUR.md` (311 l.) | Oui | Non | Oui : parcours utilisateur | Oui | **garder** |
| `RELEASE_AND_UPDATE.md` (323 l.) | Oui : V1.0.0 publiée | Non | Oui : procédure | Oui | **garder** |
| `ROADMAP.md` (245 l.) | Oui : V1.0.0 livrée, évolutions | Oui | Non | Non | **garder** |
| `Spécification fonctionnelle et technique de l’installateur.md` (733 l.) | Non : version 0.2, « technologie envisagée : Qt Installer Framework », remplacée | Partiel | Oui : parcours et composants de la v0.2 | Non : décrit une technologie abandonnée | **archiver** — remplacée par `SPECIFICATION.md`, aucun lien vers elle |

## 33. Écarts trouvés

| # | Document | Ligne | Constat | Preuve | Verdict |
| :-- | :-- | :-- | :-- | :-- | :-- |
| Z1 | `docs/echos/README.md` | 8-10 | Statut `[STABLE]` et badges sans la décision « analyse mise de côté pour la V2 » | Seul `ROADMAP.md:37-40` la porte ; aucun des quatre documents d'entrée ne la reprend | `incomplet` |
| Z2 | `docs/echos/DYNAMIC_VIABILITY_INDEX.md` | 4 | Statut `[DRAFT]` dans un dossier `[STABLE]` | Aucun autre document ne dit si l'indice est en service | `ambigu` |
| Z3 | `docs/launcher/*.md` | 4 | **Seize documents sur dix-huit** portent `[DRAFT]` alors que la version 0.1.0 est livrée dans la release V1 | `README.md:4` (release V1 disponible) ; `installer/build/components.json` (launcher 0.1.0) | `incomplet` |
| Z4 | `docs/launcher/README.md` | 6 | Le mode `--batch` existe dans le code et n'est décrit nulle part | `launcher/Launcher.App/Program.cs:6` (`--check`, `--batch`) | `incomplet` |
| Z5 | `docs/launcher/ROADMAP.md` vs `README.md` | 42 / 4 | « L4–L7 non fermées » d'un côté, « session PRISM V2 opérationnelle (modes hôte/viewer) » de l'autre | Les deux phrases sont justes isolément ; leur juxtaposition laisse croire que L7 est ouverte | `ambigu` |
| Z6 | `docs/installer/COMPONENTS.md` | 42 | « Contrats — schémas et protocoles » présenté comme composant | `installer/build/components.json` : dix entrées, aucune entrée `contrats` | `faux` |
| Z7 | `docs/installer/TESTING.md` | 57-58 | Jobs `windows-latest` et `ubuntu-latest` décrits pour l'installateur | `.github/workflows/ci.yml` ne contient aucune occurrence de `installer` | `faux` |
| Z8 | `docs/installer/Spécification fonctionnelle et technique de l’installateur.md` | 6, 67 | Spécification 0.2 qui retient « Qt Installer Framework » comme technologie | L'installateur livré est .NET (`installer/Setup.App`, `Setup.Core`) ; `SPECIFICATION.md:351` acte le remplacement par ADR-001 ; aucun document ne lie l'ancienne | `périmé` |

## 34. Affirmations recopiées fautives — tous les emplacements

Une erreur recopiée se corrige à la source. Voici les trois cas du dépôt, avec chaque occurrence.

**« xUnit + Moq » — le paquet Moq n'existe pas.** `grep -rn "Moq" docs` :

| Emplacement | Contexte |
| :-- | :-- |
| `docs/ARCHITECTURE.md:139` | tableau « Tests C# » |
| `docs/CI_CD.md:55` | tableau du pipeline |
| `docs/syne/TESTING.md:7` | ligne « Source Monographie » |
| `docs/syne/TESTING.md:18` | liste de la stack de tests |
| `docs/monographie/archive/LIVEX-Monographie_SnapV0-1.md:3751` | monographie archivée, livre figé : hors correction |

Quatre occurrences dans trois documents vivants. La correction se fait une fois, dans un lot unique, puis se propage.

**« Front Vitest / `npm ci` » — l'interface ECHOS n'existe plus (ADR-007).**

| Emplacement | Contexte |
| :-- | :-- |
| `docs/ARCHITECTURE.md:140` | tableau « Tests interface » |
| `docs/CI_CD.md:58` | tableau du pipeline, ligne « Front (interface) » |

**« le viewer live reste à raccorder » — il est livré.** `docs/COMMUNICATION.md:37`. Un seul emplacement vivant.

## 35. Bilan des trois dossiers

**48 documents audités.** ECHOS 20, Launcher 18, Installer 10.
**Verdicts** : 40 `garder`, 3 `réécrire` (`echos/README`, `installer/COMPONENTS`, `installer/TESTING`), 4 `fusionner` (`ECHOS_SYNTHESIS`, `LAUNCHER_SYNTHESIS`, `GUI`, `USER_INTERFACE`), 1 `archiver` (spécification 0.2 de l'installateur).

**8 écarts** : 2 `faux`, 3 `incomplet`, 2 `ambigu`, 1 `périmé`.

Quatre constats de fond :

1. **La décision V3 d'ECHOS vit dans un seul document.** Un lecteur qui ouvre `README.md`, comme tout le monde, lit « STABLE » et croit à un composant actif.
2. **Le Launcher se décrit en brouillon.** Seize documents sur dix-huit portent `[DRAFT]`, y compris `ARCHITECTURE` et `VISION`, alors que la version est livrée. Le statut ne dit plus l'état du travail.
3. **L'installateur se croit testé.** `TESTING.md` décrit une matrice CI qui n'existe pas, et c'est le seul composant sans job. La documentation d'un composant non vérifié est celle qui ment le plus longtemps.
4. **Une spécification morte vit encore dans le dossier.** `Spécification fonctionnelle et technique de l’installateur.md` retient Qt Installer Framework, que le code n'utilise pas et que `SPECIFICATION.md` déclare remplacé. Aucun lien ne mène à elle, et elle n'est pas archivée.
