# REV-67 — Le préflight valide le manifeste livré

**Date** : 12 décembre 2026
**Composant** : installateur (`Setup.Core`, `Setup.App`, `Setup.Tests.Unit`), manifeste `installer/build/components.json`
**Décision du propriétaire** : « le préflight doit cesser de valider un monde fictif » ; un `PREFLIGHT_OK` sur une liste inventée ne prouve rien.
**Statut** : [VÉRIFIÉ — préflight normal `PREFLIGHT_OK` (code 0), préflight sur version cassée `PREFLIGHT_FAIL` (code 2), toutes les suites repassées]

---

## 1. Le monde de démonstration s'aligne sur les sept entrées réelles

`DemoWorld.CreateComponents` ne construit plus sa propre liste : il lit le manifeste livré et n'invente plus que la charge utile (tailles et empreintes fictives, aucun fichier lu). Les identifiants, versions, dépendances, libellés, licences et racines d'installation viennent du manifeste.

| Composant | Version | Obligatoire | `requires` | Racine |
| :-- | :-- | :-- | :-- | :-- |
| `launcher` | 0.1.0 | oui | — | `components/launcher` |
| `syne` | 0.19.0 | oui | — | `components/syne` |
| `echos` | 0.1.0 | oui | `syne` | `components/echos` |
| `prism-host` | 2.0.0-preview.1 | non | `prism-content` | `components/prism-host` |
| `prism-viewer` | 2.0.0-preview.1 | non | `prism-host` | `components/prism-viewer` |
| `prism-content` | 0.1.0 | non | — | `components/prism-content` |
| `resources` | 1.0.0 | oui | — | `resources` |

**Ce qui a disparu** : les entrées `contracts` et `docs`. Ni l'une ni l'autre n'est un composant livré — `contracts` est un dossier de schémas créé par l'installateur, `docs` n'existe que dans l'ancien monde fictif. PRISM est désormais présent, en trois pièces, comme le produit le livre.

**Sélection par défaut** : les quatre obligatoires (`launcher`, `syne`, `echos`, `resources`). Les trois pièces PRISM restent proposées, décochées.

## 2. La source lue par le préflight

`installer/build/components.json` est **embarqué** dans `Setup.Core` (ressource `LIVEX.components.json`, déclarée dans `Setup.Core.csproj`). Une seule copie existe dans le dépôt ; l'assembly la porte.

Nouveau fichier `installer/Setup.Core/Distribution/ShippedManifest.cs` :

- `ShippedManifest.Load()` lit la ressource embarquée et rend les sept entrées typées (`ShippedComponent`).
- `ShippedManifest.Parse(json)` lit un JSON quelconque — c'est le point d'entrée des tests.
- `ShippedManifest.Validate(root)` contrôle : version du produit, identifiants uniques, version et racine présentes, licence et libellés présents, `requires` qui pointent vers un composant déclaré, pas de dépendance obligatoire vers un facultatif. Quand `root` est fourni, chaque composant qui déclare un `manifest` est **recoupé** avec ce fichier : identifiant et version doivent concorder.

`Program.RunCheck` : sans `distribution.json`, il n'appelle plus `InstallerEngine.Preflight` sur `DemoWorld` — il appelle `RunShippedManifestCheck()`, qui charge le manifeste livré, cherche la racine du dépôt en remontant depuis l'exécutable, valide, et rend `PREFLIGHT_OK` (0) ou `PREFLIGHT_FAIL` (2). La ligne « (monde fictif : aucun contrôle réel n'a été effectué) » est supprimée : elle n'a plus d'objet.

`--demo` reste ce qu'il est : le monde de démonstration de l'assistant. Il ne sert plus à la validation. Le message d'erreur du mode non interactif renvoie maintenant vers `--check` seul.

Avec un vrai `distribution.json`, le chemin est inchangé : `InstallerEngine.Preflight` sur le manifeste de distribution, `Simulated: false`.

## 3. Aucune valeur inventée

- Les sept versions sont celles du manifeste, et le manifeste est recoupé avec les manifestes de composant du dépôt : `syne/component.json`, `echos/component.json`, `prism/component.json`, `prism/viewer.component.json`.
- **Un défaut trouvé et corrigé** : `prism-viewer` n'avait aucun champ `manifest` dans `components.json`, donc sa version n'était recoupée avec rien. Le champ `"manifest": "prism/viewer.component.json"` est ajouté — le fichier existe et `publish_prism_v2.py` le publie. Le préflight recoupe désormais **4** manifestes au lieu de 3.
- Une version absente est un défaut déclaré (`version absente pour <id>`), pas une valeur complétée au jugé. Idem pour une racine, une licence ou un libellé manquant.
- `check_versions.py` reste le contrôle des sources (code 0) : `syne/component.json` 0.19.0, `echos/component.json` 0.1.0, `echos/__init__.py` 0.1.0, `launcher/Directory.Build.props` 0.1.0, `CITATION.cff` 1.0.0.

## 4. Sortie normale

```text
$ dotnet run --project installer/Setup.App -c Release -- --check
[Pass] manifest: 7 composants (produit 1.0.0)
[Pass] component-manifests: 4 manifeste(s) recoupé(s) avec le dépôt
PREFLIGHT_OK
$ echo $?
0
```

## 5. Sortie cassée — la preuve que le contrôle contrôle

Une seule valeur changée dans `installer/build/components.json` : `syne` passe de `0.19.0` à `0.19.1`, sans toucher `syne/component.json`. Reconstruction, puis :

```text
$ dotnet run --project installer/Setup.App -c Release -- --check
[Fail] manifest: syne : version 0.19.1 au manifeste, 0.19.0 dans syne/component.json
PREFLIGHT_FAIL
$ echo $?
2
```

Le manifeste restauré, la sortie redevient `PREFLIGHT_OK` avec le code 0. Le contrôle échoue donc bien quand le manifeste ment, et il nomme le composant, les deux versions et le fichier fautif.

## 6. Tests ajoutés

Six tests dans `installer/Setup.Tests.Unit/ShippedManifestTests.cs` :

| Test | Ce qu'il fixe |
| :-- | :-- |
| `Le_Manifeste_Livre_Declare_Les_Sept_Composants` | les sept identifiants, dans l'ordre, et la version produit 1.0.0 |
| `Les_Versions_Du_Manifeste_Concordent_Avec_Les_Composants` | `Validate(root)` ne rend aucun écart |
| `Les_Dependances_Declarees_Sont_Celles_Du_Produit` | `echos → syne`, `prism-host → prism-content`, `prism-viewer → prism-host` |
| `Une_Version_Incoherente_Fait_Echouer_La_Validation` | `syne` à 0.19.1 est signalé, avec les deux versions |
| `Une_Dependance_Absente_Fait_Echouer_La_Validation` | `prism-absent` est signalé |
| `Le_Monde_De_Demonstration_Reprend_Les_Sept_Entrees` | le monde de démonstration suit le manifeste (ids, versions, `requires`, obligatoires) |

Cinq tests existants sont réécrits parce que `docs` et `contracts` n'existent plus : `DistributionTests` (obligatoires et facultatifs réels, sélection par défaut), `PlanningTests` (ajout et retrait d'un facultatif sur `prism-content`), `InstallerEngineTests` (composant indisponible sur `prism-content`), `UnattendedResponsesTests` (liste de composants).

Installateur : **115 → 121** tests (70 → 76 unitaires, 7 intégration, 32 application, 6 bout en bout).

## 7. Contrôles

| Contrôle | Résultat |
| :-- | :-- |
| PRISM (`prism/Prism.sln`) | 579 réussis, 0 échec (25 + 268 + 100 + 63 + 24 + 99) |
| SYNE (`syne/Syne.sln`) | 879 réussis, 0 échec (643 + 236) |
| Launcher (`launcher/Launcher.sln`) | 238 réussis, 4 ignorés, 0 échec (20 + 36 + 182) |
| Installateur (`installer/Setup.sln`) | 121 réussis, 0 échec (76 + 7 + 32 + 6) |
| `check_versions.py` | code 0 |
| `scripts/check_docs.py` | code 0, aucun écart bloquant, 250 dettes |
| Site (`cd site && npm run build`) | code 0, 88 URL dans le sitemap |

## 8. Ce qui reste ouvert

- **La charge utile n'est pas vérifiée depuis la source.** Le manifeste du dépôt ne décrit pas de fichiers : il n'y a pas encore de `files[]` à contrôler avant la fabrication de la distribution. Le préflight valide donc les entrées, les versions et les dépendances, pas les octets. Avec un `distribution.json`, `InstallerEngine.Preflight` reprend le contrôle complet, `payload` compris.
- **Les correspondances `docs` et `contracts` subsistent** dans `InstallerEngine` et les planificateurs (dossier d'installation d'un composant). Elles ne servent plus à aucune entrée du manifeste ; les retirer est un nettoyage séparé, sans effet sur ce contrôle.
- **`--check` ne remplace pas `check_versions.py`** : le premier valide le manifeste et les manifestes de composant, le second les sources de version (props, `__init__.py`, `CITATION.cff`). Les deux restent nécessaires.
