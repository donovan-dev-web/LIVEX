# Chiffres canoniques

**Objet** : point de vérité unique des valeurs publiées par LIVEX.
**Statut** : [À JOUR — RELEVÉ DU 19 DÉCEMBRE 2026 ; PERFORMANCES HORS DE CETTE PAGE]
**Dépend de** : [`../README.md`](../README.md), [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md), [`../LIRE-UNE-MESURE.md`](../LIRE-UNE-MESURE.md)

---

## 1. La règle

Une valeur publiée vit ici, et nulle part ailleurs. Chaque ligne donne quatre choses : la valeur, sa source, la commande qui la produit, et la date de lecture. Un chiffre recopié d'un autre document est un chiffre faux en attente.

Une valeur sans date n'est pas une valeur : c'est une rumeur.

## 2. Valeurs figées, lues à la source

Lecture du 18 décembre 2026 ; `contentHash` du pack minimal relu le 19 décembre 2026. Ces valeurs changent avec une version, pas avec une campagne.

| Élément | Valeur | Source | Commande de lecture | Lu le |
| :-- | :-- | :-- | :-- | :-- |
| Moteur SYNE | `0.32.0` | `syne/component.json` | `grep -m1 '"version"' syne/component.json` | 18 décembre 2026 |
| Contrat d'observabilité | `0.10.0` | `syne/Simulation.Core/Observability/ObservabilityContract.cs` (`Version`) | `grep -n 'const string Version' syne/Simulation.Core/Observability/ObservabilityContract.cs` | 18 décembre 2026 |
| Hôte PRISM V2 | `2.0.0-preview.3` | `prism/component.json` | `grep -m1 '"version"' prism/component.json` | 18 décembre 2026 |
| Contrat SYNE↔PRISM | fil `1.2.0`, document `1.2.0`, proposition `2.0.0` | `docs/prism/CONTRAT-VERSIONS.md` (seule autorité) | `grep -n 'Current' prism/Prism.Contracts/ProtocolVersion.cs` | 18 décembre 2026 |
| ECHOS | `0.1.0` | `echos/component.json` | `grep -m1 '"version"' echos/component.json` | 18 décembre 2026 |
| Launcher | `0.1.0` | `launcher/Directory.Build.props` | `grep -n '<Version>' launcher/Directory.Build.props` | 18 décembre 2026 |
| Schéma SQLite ECHOS | `v9` (code courant ; `v6` = donnée de la release V1) | `echos/echos/storage/sqlite.py` (`SCHEMA_VERSION`), `VERSIONING.md` §8 | `grep -n 'SCHEMA_VERSION' echos/echos/storage/sqlite.py` | 18 décembre 2026 |
| Format `run_id` | `run-<seed>-<12hex>` | `VERSIONING.md` §8 | `grep -n 'run_id' VERSIONING.md` | 12 décembre 2026 |
| `contentHash` du pack minimal | `0E29A101C51AAA5EC883CF6471D9E11C3C1FFEA29F2644902851912E41B56EE1` | outil `prism-host --content-hash` sur `prism/content/minimal` | `prism/Prism.Host/bin/Release/net10.0/prism-host.exe --content-hash prism/content/minimal` | 19 décembre 2026 |

Le `contentHash` change dès qu'un fichier du pack change ; il se relit avec la commande ci-dessus. Les valeurs antérieures sont datées dans [`../prism/DETERMINISM.md`](../prism/DETERMINISM.md) et dans les rapports de revue (par exemple `docs/reviews/REV-79-EAU-ACCES-ET-DEBIT-2026-12-12.md` pour le passage `2E117BAC…` → `4C73929B…`).

## 3. Comptes de tests

Source unique des comptes de tests. Aucune autre page n'écrit un nombre : elle renvoie ici.

Les valeurs ne sont pas arrêtées tant que la revue technique de décembre 2026 tourne. Cette page donne donc la dernière mesure connue, avec sa date et sa source, jamais un total recopié d'une page à l'autre.

| Suite | Commande | Dernière mesure connue | Date | Source |
| :-- | :-- | :-- | :-- | :-- |
| Total projet | les commandes ci-dessous, puis somme | non établi pour la revue en cours | — | ne pas présenter de total recopié |
| PRISM V2 | `dotnet test prism/Prism.sln -c Release` | 637 tests, 0 échec | 19 décembre 2026 | `docs/reviews/REV-93-GRAINE-2026-12-13.md` § 8.7 |
| SYNE | `dotnet test syne/Syne.sln -c Release` | 942 tests, 0 échec (Core 662, Console 280) | 19 décembre 2026 | `docs/reviews/REV-93-GRAINE-2026-12-13.md` § 14 |
| ECHOS | `pytest echos` | 419 réussis, 14 ignorés (433 cas), couverture 91,14 % | 15 novembre 2026 | `docs/echos/TESTING.md` |
| Launcher | `dotnet test launcher/Launcher.sln -c Release` | 182 tests unitaires et 36 tests d'intégration/bout en bout verts | 12 décembre 2026 | `docs/reviews/REV-71-RECETTE-G6-CORRECTIONS-2026-12-12.md` (un relevé antérieur du 15 novembre 2026 figure dans `docs/launcher/TESTING.md`) |
| Installateur | `dotnet test installer/Setup.sln -c Release` | 127 réussis | 12 décembre 2026 | `docs/reviews/REV-70-ECHOS-AUTONOME-2026-12-12.md` |

**À faire avant publication** : rejouer la commande de la ligne, écrire la valeur et la date. Une valeur plus ancienne que la revue en cours ne se présente jamais comme l'état courant.

Les documents datés qui portent déjà un compte — plans et relevés d'une journée précise — gardent leur chiffre comme fait daté, sans le présenter comme l'état courant.

## 4. Portes et relevés

Les numéros de porte et leurs preuves vivent dans [`PORTES-G0-G8.md`](PORTES-G0-G8.md). Les fichiers de relevé conservés vivent sous `prism/benchmarks/` et dans les rapports de porte du dossier `prism/` ; ils ne sont pas recopiés ici.

## 5. Ce qui n'est pas encore ici

Performance, empreintes d'historique et compteurs de monde : ils restent dans les relevés datés et attendent la clôture de la revue technique. Tant qu'ils manquent, aucune page ne doit publier une de ces valeurs à la main.

## Sources

`syne/component.json`, `syne/Simulation.Core/Observability/ObservabilityContract.cs`, `prism/component.json`, `echos/component.json`, `echos/echos/storage/sqlite.py`, `launcher/Directory.Build.props`, `VERSIONING.md`, `prism/content/minimal` (via `prism-host --content-hash`), `docs/echos/README.md`, et les solutions `prism/Prism.sln`, `syne/Syne.sln`, `launcher/Launcher.sln`, `installer/Setup.sln`.
