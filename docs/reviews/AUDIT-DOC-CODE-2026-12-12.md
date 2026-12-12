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
