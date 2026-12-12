# REV-64 — Retrait complet de PRISM Unreal et de PRISM-LDK

**Date** : 12 décembre 2026
**Composant** : LIVEX (installateur, scripts de release, Launcher, notices, documentation, site)
**Décision du propriétaire** : « Unreal on supprime. »
**Guide suivi** : `docs/governance/ROADMAP.md` § 8, lots S2 à S6.
**Statut** : [VÉRIFIÉ — code lu, suites et préflight exécutés ; site non compilé]

---

## 1. Ce que dit le § 8, et ce qui a été fait autrement

Le plan des lots S2 (manifestes, scripts, Launcher), S3 (un module PRISM), S5 (notices) et S6 (documentation, site) a été suivi. Quatre écarts, tous assumés :

| Point du § 8 | Ce qui a été fait | Pourquoi |
| :-- | :-- | :-- |
| **D2** : `stash@{0}` « wip ldk » supprimé au lot S2 | **Le stash est conservé** ; son contenu est consigné au § 3 | Consigne du propriétaire : le sort du stash lui appartient |
| **S6** : suppression des chapitres de monographie `07-prism/01-projet-unreal.md` et `02-plugin-ldk.md` | **Conservés tels quels** | Règle du propriétaire : la monographie est une trace historique datée ; on ne réécrit pas l'histoire |
| **S2** : « la branche `external` de `check_assets.py` » retirée | **Le fichier est supprimé**, avec `external-inputs.json` | Leur seul objet était de vérifier les archives externes ; aucun lecteur ne reste, et un fichier vide sans lecteur est un résidu |
| **S4** : profils `core` et `full` vérifiés par installation | **Non rejoué** : aucune installation sur machine propre dans cette pièce | Hors du temps de la pièce ; le préflight et les suites couvrent le manifeste, pas la recette machine |

Le `stash@{1}` n'est ni touché ni déplacé.

## 2. Installateur : ce qui est retiré

**Deux composants retirés de `installer/build/components.json`** :

| Identifiant | Version | Nature | Licence |
| :-- | :-- | :-- | :-- |
| `prism` | 1.0.0 | PRISM V1 (application Unreal), archive externe Windows/Linux | `LicenseRef-EpicGames` |
| `prism-ldk` | 1.1.0 | plugin PRISM-LDK (Unreal), archive externe | `LicenseRef-EpicGames` |

**Sept composants restent** : `launcher`, `syne`, `echos`, `prism-host`, `prism-viewer`, `prism-content`, `resources`.

Avec eux disparaissent : `installer/build/external-inputs.json` (3 entrées, 983,6 Mo), `scripts/release/package_prism.py`, `scripts/release/check_assets.py`, la lecture `.uplugin` de `check_versions.py`, la branche `external` de `build_distribution.py` (remplacée par un refus explicite), le staging et le téléversement d'actifs externes de `build-release.sh` et `build-release.ps1`, l'entrée `prism-ldk` du monde de démonstration, et les cas spéciaux `prism-ldk` de `InstallerEngine`, `MaintenancePlanner` et `UninstallPlanner`.

**Côté Launcher** : la carte `prism` (Unreal — PRISM-LDK), la posture pilotée (`StartEnginePrismAsync`, `EnginePosture.Piloted`, `--observe-port`), le profil `Immersion` et son verrou, `PrismRequirements` et les textes « votre projet Unreal » disparaissent. `prism-host`, `prism-viewer`, `prism-content` et le sélecteur `PrismModes` (Hôte / Viewer) restent.

**Deux cas de test retirés** (plan de maintenance LDK, plan d'installation LDK) et trois cas réécrits : l'installateur passe de **120 à 118** cas.

**Aucune entrée ne pointe un fichier absent** : sur les 7 composants, trois déclarent un manifeste (`syne`, `echos`, `prism-host`) et les trois fichiers existent ; `resources` pointe `installer/build/assets`, présent ; `launcher`, `prism-viewer` et `prism-content` ne déclarent aucun fichier.

## 3. Le sort du `stash@{0}`

**Le stash n'a pas été supprimé, ni nettoyé, ni réécrit.** `git stash list` donne :

```text
stash@{0}: On release/1.0.0: wip ldk
stash@{1}: On replace-main-with-develop: !!GitHub_Desktop<replace-main-with-develop>
```

Son contenu fait **23 fichiers**, tous du LDK, rien d'autre :

| Chemin | Fichiers |
| :-- | :-- |
| `prism/LDK/Config/DefaultGame.ini` | 1 |
| `prism/LDK/Plugins/PrismLdk/` (`.uplugin`, contenu, icône) | 9 |
| `prism/LDK_Package/PrismLdk/` (contenu, icône, source C++, spec de test) | 13 |

`stash@{1}` est intact. Le propriétaire tranche.

## 4. Compte final des mentions

Comptes sur les fichiers suivis par git, après le retrait :

| Motif | Fichiers | Traces historiques | Pages vivantes |
| :-- | :-- | :-- | :-- |
| `Unreal` | **146** | 63 (reviews, monographie, archives, ADR, articles datés du site, CHANGELOG, rapport de performance du 29/10) | 83, chacune avec une phrase de retrait datée du 12 décembre 2026 |
| `PRISM-LDK` / `PrismLdk` / `LDK` | **128** | 53 | 75, même règle |
| `Epic Games` / `LicenseRef-EpicGames` | **9** | 2 (reviews) | 7, toutes en phrase de retrait (CHANGELOG, NOTICE, `THIRD-PARTY-NOTICES.md`, ROADMAP, COMPONENTS, README installateur, FAQ) |

**Résidus connus, listés et non cachés** :

1. `docs/launcher/maquettes/livex-launcher.html` — la carte PRISM de la maquette V1 dit encore « Rendering & Interaction (Unreal Engine) ». Maquette de design, non touchée.
2. `docs/assets/icons/prism-unreal-splash.svg` — l'icône reste : le dossier `docs/assets/` est protégé par le propriétaire.
3. `launcher/ROADMAP-V1.md` et `launcher/V1-CAPABILITY-MATRIX.md` — documents V1 conservés comme histoire, y compris leur tableau Unreal.
4. `docs/monographie/07-prism/01-projet-unreal.md`, `02-plugin-ldk.md` et les annexes — histoire, conservées sans bandeau (le § 8 prévoyait leur suppression ; la règle du propriétaire l'emporte).
5. `docs/installer/adr/ADR-010-…md` — cite le fichier supprimé `installer/build/external-inputs.json`. ADR historique, non réécrit : c'est la source des **2 dettes** du garde-fou (voir § 5).
6. `.agentsroom/memory/features/*.md` — mémoire locale d'agent, non suivie par git, cite `PrismLdk` ; hors dépôt.
7. `scripts/release/build_distribution.py` et `installer/Setup.Tests.Unit/DistributionTests.cs` — ne nomment PRISM-LDK que dans un commentaire de retrait daté.

## 5. Comptes des suites et contrôles

| Contrôle | Commande | Résultat |
| :-- | :-- | :-- |
| Build installateur | `dotnet build installer/Setup.sln -c Release` | 0 erreur, 0 avertissement |
| Suite installateur | `dotnet test installer/Setup.sln -c Release` | **118 réussis**, 0 échec (Unit 71, Integration 7, App 34, E2E 6) |
| Préflight installateur | `dotnet run --project installer/Setup.App -c Release -- --check` | `PREFLIGHT_OK`, `manifest: 7 composants` |
| Suite PRISM | `dotnet test prism/Prism.sln -c Release` | **588 réussis**, 0 échec (Contracts 25, Architecture 9, Core 268, Viewer 100, Content 63, Bots 24, Host 99) |
| Suite SYNE | `dotnet test syne/Syne.sln -c Release` | **879 réussis**, 0 échec (Core 643, Console 236) |
| Suite Launcher | `dotnet test launcher/Launcher.sln -c Release` | **238 réussis**, 0 échec (Unit 182, Integration 20, E2E 36 dont 4 ignorés d'environnement) |
| Tests des scripts de release | `echos/.venv/Scripts/python.exe -m pytest scripts/release/tests -q` | **3 réussis**, 0 échec |
| Versions | `python scripts/release/check_versions.py` | code 0, aucune ligne `.uplugin`, aucune entrée externe |
| Garde-fou doc | `python scripts/check_docs.py` | code 0, « Aucun écart bloquant. **252 dette(s)** » (251 avant ; +2 pour l'ADR-010, −1 lien mort ailleurs) |

## 6. Suppressions de fichiers

- **`github_issues/`** (10 fichiers, 44 Ko) : supprimé **dans un commit séparé**. Seule référence : le comptage de `docs/governance/ROADMAP.md` § 8.1, corrigé le même jour (« dossier retiré le 12 décembre 2026 »).
- **`echos/data/benchmarks/`** (265 Mo, non suivi par git) : supprimé. **Aucun script, test ni page vivante ne le lit** : `scripts/benchmark-windows.py` y **écrit** par défaut et recrée le dossier à la première exécution (`args.out.parent.mkdir`). Comme le dossier est ignoré par git, la suppression ne produit aucun commit.

## 7. Ce qui reste à trancher par le propriétaire

1. **`stash@{0}` « wip ldk »** : conservé, 23 fichiers consignés au § 3.
2. **Le composant fictif `prism` du monde de démonstration** : il reste, décrit comme « couche de représentation 3D », sans Unreal, sans archive, et sert le scénario `PrismAbsent` de l'assistant. Le retirer supprimerait ce scénario et son contrôle dans l'interface de démonstration : décision laissée au propriétaire.
3. **Maquette HTML et icône de `docs/assets/`** : deux traces graphiques de la V1 (résidus 1 et 2 du § 4).
4. **Monographie** : conserver les chapitres V1 sans bandeau (état actuel), ou y ajouter une note de retrait datée.
5. **Site** : 35 fichiers modifiés, un champ `notice` ajouté au schéma de contenu pour les articles datés. **Le site n'a pas été compilé** (`site/node_modules` absent) : le rendu du bandeau n'est pas vérifié.
6. **Recette d'installation `core` et `full` sur machine propre** (lot S4) : non rejouée dans cette pièce.
7. **Archives PRISM V1 et LDK déjà publiées sur GitHub** : action manuelle de Donovan, hors dépôt (§ 8.5).
