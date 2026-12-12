# REV-62 — Retrait de `syne-mock` : audit, suppression, preuves

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Décision du propriétaire** : `syne-mock` est supprimé du produit. Audit avant suppression, puis retrait complet.
**Portée** : module `syne-mock/`, Launcher, installateur, ECHOS, scripts, CI, documentation vivante, site.

---

## 1. La question posée, et la réponse

> PRISM actuel dépend-il de `syne-mock` ? — **Non.**

Preuves, avant toute suppression :

| Contrôle | Résultat |
|---|---|
| `git grep -F "syne-mock" -- prism` | **0 occurrence** (code, tests, contenu, docs) |
| Références de projet dans `prism/*.csproj` et `prism/Prism.sln` | aucune |
| Configurations, packs de contenu, scripts de PRISM | aucune |
| `dotnet build prism/Prism.sln -c Release` sans le dossier | **0 erreur** |
| `dotnet test prism/Prism.sln -c Release` sans le dossier | **588/588** |

La seule mention hors du dossier lui-même était `scripts/benchmark-windows.py` : un harnais de mesure qui lançait le mock comme source de ticks. Ce n'est pas une dépendance du produit mais un outil de mesure, retiré avec le module (§4).

La croyance du propriétaire est donc exacte sur PRISM, et exacte sur les liens vivants : Launcher et installateur.

## 2. Ce qui remplace le développement de PRISM sans SYNE

`syne-mock` simulait le moteur d'agents pour développer PRISM sans SYNE. Le remplaçant existe déjà et est décrit dans `docs/prism/TESTING.md` § 8, renommé par cette pièce **« Développer PRISM sans SYNE : les bots »** :

- **`prism/Prism.Bots`** — quatre bots pilotant le host par son API de contrôle, sans SYNE et sans ECHOS. C'est le double de développement réel : 24 tests verts, dont le parcours complet host + bots.
- **Les doubles de test de PRISM** — hosts en mémoire, contenu minimal, `Prism.Host.Tests` (99 cas) et `Prism.Core.Tests` (268 cas).
- **Le SYNE réel** — `Simulation.Console` en `--prism-agents/--prism-ticks`, quand la question est le couplage et non la charge.

Aucun de ces trois moyens n'existait sous la forme « émulateur de contrats » : le mock ajoutait un serveur WebSocket conforme aux contrats SYNE. Ce rôle précis n'a pas de remplaçant, et c'est la perte assumée ci-dessous.

## 3. Ce qui est perdu, et assumé

1. **Les tests Node du module** : 53 cas (51 verts, 2 ignorés au 15/11/2026). Ils testaient le mock, pas le produit.
2. **Le trajet mock → ECHOS** : `echos/echos/tests/test_syne_mock_integration.py`, conditionné par `LIVEX_MOCK_E2E=1`, vérifiait l'ordre des trames d'ingestion depuis un émetteur contrôlé.
3. **Le harnais de parité** `scripts/parity-mock-syne-world.js` et sa mesure de référence (4 900 cases identiques, 11 bloquées, 0 divergence, 15/10/2026).
4. **La ligne de benchmark « émission de ticks du mock »** (~313 t/s à 100 agents).
5. **Le runtime Node embarqué dans l'installateur** pour ce seul composant.

Couverture conservée après retrait : l'ingestion PRISM → ECHOS reste couverte par `test_prism_stream.py`, `test_ws_client.py`, `test_batch_ingestion.py` et `test_ingestion_states_contract.py` ; le contrat SYNE par `test_syne_echos_integration.py` (`LIVEX_SYNE_E2E=1`) et les 879 tests SYNE.

## 4. Ce que couvrait le job CI `syne_mock`

Trois jobs et une détection de changements :

| Job | Ce qu'il couvrait | Après retrait |
|---|---|---|
| `syne-mock-node` | lint + `npm test` du module (contrats, serveur, clients) | supprimé, le module n'existe plus |
| `syne-mock-echos-integration` | ingestion WebSocket mock → ECHOS, ordre des trames | supprimé ; couvert par les tests d'ingestion ECHOS ci-dessus |
| `syne-mock-node-windows` | les mêmes tests sous `windows-latest` | supprimé avec le module |

`docs/prism/TESTING.md:171` disait « ne sert plus » à propos du mock. Vérification : la phrase **disait vrai** pour PRISM (aucun test PRISM ne l'utilisait). Elle est désormais au passé et datée : module retiré le 12 décembre 2026, remplaçant `Prism.Bots`.

## 5. Ce qui a été retiré — inventaire

### Launcher

- `Launcher.Domain/OrchestrationService.cs` : `syne-mock` hors des composants connus, règle d'exclusivité « SYNE réel et émulé », variable `usesMockEngine`, branche `StubsAllowed` du mock, complétion des dépendances qui sautait `syne`. Profil **Développement** = `["syne", "echos"]` (vrai moteur).
- `Launcher.App/Composition/OrchestrationFacade.cs` : `KnownComponents` sans le mock, `ResolvePilotableEngineId` limité à `syne`, bascule `syne` ↔ `syne-mock` de `StartComponentAsync` supprimée, libellés de rôle, de sous-titre, de technologie et de description sans variante émulée.
- `Launcher.App/Views/MainWindow.axaml` : **sélecteur « Moteur SYNE »** (`SyneEngineModes` / `SelectedSyneEngineMode` / `CanChooseSyneEngineMode`) et son texte d'exclusivité supprimés.
- `Launcher.Presentation/ViewModel/MainWindowViewModel.cs` : modes `Réel`/`Émulé`, forçage de l'émulateur en mode Développement, identifiant `syne-mock` des cartes et du profil, regroupement de lignes, libellés `SYNE — émulation` / `SYNE (émulé)`.
- `Launcher.App/Views/ConsoleWindowHost.cs` : titre de console « SYNE (émulé) ».
- Tests Avalonia et domaine : `DomainRuleTests` (test du mock remplacé par « Développement démarre le moteur réel et ECHOS », test d'exclusivité supprimé), `ProfileSelectionTests`, `ReportProvenanceTests` (3 cas mock → 1 cas réel), `CampaignEndToEndTests`.
- Documentation Launcher : `COMPONENTS`, `INTEGRATION_CONTRACT`, `ISSUES`, `PACKAGING`, `USER_INTERFACE`, `CHANGELOG` (entrée datée), `ROADMAP-V1`, `V1-CAPABILITY-MATRIX`, `launcher/README.md`, `launcher/contracts/INTEGRATION-CONTRACT-v1.md`.

### Installateur

- `installer/build/components.json` : entrée `syne-mock` (manifeste, exécutables `src/cli.js`, `installRoot`). Neuf composants restants, tous des chemins existants — vérifié entrée par entrée.
- `installer/Setup.Core/Simulation/DemoWorld.cs` : composant de démonstration et actif `syne-mock-0.2.0.zip`.
- `installer/Setup.Tests.Unit/DistributionTests.cs` : assertion de présence du composant.
- Documentation : `ARCHITECTURE`, `COMPONENTS` (dix → neuf composants), `GUIDE-UTILISATEUR`, `README`, `RELEASE_AND_UPDATE`, `ROADMAP`, `SPECIFICATION`, ADR-001/003/006/008/010 et `adr/README.md` avec ligne de révision datée.

### Module et outillage

- `syne-mock/` supprimé (29 fichiers suivis), `scripts/parity-mock-syne-world.js`, `echos/echos/tests/test_syne_mock_integration.py`.
- CI : jobs `syne-mock-node`, `syne-mock-echos-integration`, `syne-mock-node-windows`, sortie `syne_mock` de la détection de changements, `syne-mock` retiré de la boucle de manifestes.
- Scripts : staging `syne-mock` de `scripts/release/build-release.sh` et `.ps1`, deux entrées de `scripts/release/check_versions.py`, jeton `syne-mock` du compteur de `scripts/check_docs.py`, composant et option `mock` de `scripts/benchmark-windows.py`.
- Documentation et site vivants : racine (`README`, `NOTICE`, `SECURITY`, `SUPPORT`, `THIRD-PARTY-NOTICES`, `VERSIONING`, `CITATION.cff`, `CONTRIBUTING`, `CHANGELOG`), `docs/` transverses et gouvernance, `docs/syne`, `docs/echos`, `docs/prism`, `docs/presentation`, site FR/EN et `llms.txt`.
- Laissé volontairement : rapports datés de `docs/reviews/`, monographie, archives datées, actualités du site, entrées de CHANGELOG de versions passées, et `docs/governance/ROADMAP.md` § 8 (le plan de retrait lui-même).

## 6. Preuves

Reconstruction et suites, sans le dossier `syne-mock` :

| Suite | Résultat |
|---|---|
| `dotnet build` PRISM / SYNE / Launcher / Installer (`-c Release`) | 0 erreur, 0 avertissement |
| PRISM | **588/588** (Contracts 25, Architecture 9, Core 268, Viewer 100, Content 63, Bots 24, Host 99) |
| SYNE | **879/879** (Core 643, Console 236) |
| Launcher | **255 cas** : Unit 192, Integration 20, E2E 43 (39 réussis, 4 ignorés d'environnement) — 0 échec |
| Installateur | **120 cas** : Unit 73, Integration 7, App 34, E2E 6 — 0 échec |
| Préflight installateur `Setup.App -- --check` | `PREFLIGHT_OK`, `manifest: 8 composants`, aucune entrée morte |
| `livex-launcher --check` | 8 contrôles rendus, 3 composants détectés, aucun `syne-mock` ; « moteur absent » attendu sur un poste sans publication SYNE |
| `python scripts/check_docs.py` | **code 0**, `Aucun écart bloquant. 251 dette(s)` (base 255 : quatre dettes mortes parties avec le module) |
| `git grep -F "syne-mock"` | plus aucune mention vivante : il ne reste que l'histoire datée (rapports, archives, actualités, CHANGELOG) et le plan de retrait |

Les deux modes restants du Launcher n'ont pas été lancés à la main sur ce poste (SYNE n'y est pas publié) : ils sont couverts par les 43 tests E2E et les 100 tests du viewer PRISM.

## 7. Ce qui reste d'Unreal — pour la liste du propriétaire, non ouvert ici

- **Aucune source Unreal dans le dépôt** : `prism/LDK/` et `prism/LDK_Package/` sont absents ; ils ne vivent que dans `stash@{0}` (`wip ldk`, branche `release/1.0.0`).
- **~96 fichiers nomment PRISM-LDK ou `.uplugin`** : docs 46, site 24, installateur 10, launcher 4, scripts 3, `github_issues` 2, racine 6. Environ **130 fichiers** nomment Unreal.
- **Traces vivantes dans le produit** : entrée `prism-ldk` de `installer/build/components.json` (licence `LicenseRef-EpicGames`), entrée `prism-ldk` du monde de démonstration, lecture du `.uplugin` par `scripts/release/check_versions.py`, entrées `external-inputs.json`.
- **Plan de retrait déjà écrit** : `docs/governance/ROADMAP.md` § 8, lots S2 à S6, décision D3.

## 8. État du dépôt

- Branche `review/projet-v2`, commit de la pièce poussé, arbre propre, aucun processus laissé en vie, aucune PR ouverte.
