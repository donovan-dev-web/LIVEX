# Chiffres canoniques

**Objet** : point de vérité unique des valeurs publiées par LIVEX.
**Statut** : [PARTIEL — LOT L4a ; PERFORMANCES ET EMPREINTES EN ATTENTE DE LA CLÔTURE DE LA REVUE]
**Dépend de** : [`../README.md`](../README.md), [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md), [`../LIRE-UNE-MESURE.md`](../LIRE-UNE-MESURE.md)

---

## 1. La règle

Une valeur publiée vit ici, et nulle part ailleurs. Chaque ligne donne quatre choses : la valeur, sa source, la commande qui la produit, et la date de lecture. Un chiffre recopié d'un autre document est un chiffre faux en attente.

Une valeur sans date n'est pas une valeur : c'est une rumeur.

## 2. Valeurs figées, lues à la source (lot L4a)

Lecture du 12 décembre 2026. Ces valeurs changent avec une version, pas avec une campagne.

| Élément | Valeur | Source | Commande de lecture | Lu le |
| :-- | :-- | :-- | :-- | :-- |
| Moteur SYNE | `0.19.0` | `syne/component.json` | `grep -m1 '"version"' syne/component.json` | 12 décembre 2026 |
| Contrat d'observabilité | `0.9.0` | `syne/Simulation.Core/Observability/ObservabilityContract.cs` (`Version`) | `grep -n 'const string Version' syne/Simulation.Core/Observability/ObservabilityContract.cs` | 12 décembre 2026 |
| Hôte PRISM V2 | `2.0.0-preview.1` | `prism/component.json` | `grep -m1 '"version"' prism/component.json` | 12 décembre 2026 |
| Contrat SYNE↔PRISM | `1.0.0` | `docs/prism/API_CONTRACTS-2.0.0.md` | `grep -n 'Version du contrat' docs/prism/API_CONTRACTS-2.0.0.md` | 12 décembre 2026 |
| ECHOS | `0.1.0` | `echos/component.json` | `grep -m1 '"version"' echos/component.json` | 12 décembre 2026 |
| Launcher | `0.1.0` | `launcher/Directory.Build.props` | `grep -n '<Version>' launcher/Directory.Build.props` | 12 décembre 2026 |
| syne-mock | `0.1.0` | `syne-mock/package.json` | `grep -m1 '"version"' syne-mock/package.json` | 12 décembre 2026 |
| Schéma SQLite ECHOS | `v6`, donnée de la release V1 | `VERSIONING.md` §8 | `grep -n 'schéma SQLite' VERSIONING.md` | 12 décembre 2026 |
| Format `run_id` | `run-<seed>-<12hex>` | `VERSIONING.md` §8 | `grep -n 'run_id' VERSIONING.md` | 12 décembre 2026 |

## 3. Comptes de tests du dernier relevé archivé

Ces comptes ne sont pas une photographie du jour : ce sont ceux du dernier relevé consigné dans [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md) § 2. La revue technique de décembre les déplace encore ; la ligne se met à jour avec sa date, ou ne se publie pas.

| Suite | Valeur du relevé | Source | Commande | Date du relevé |
| :-- | :-- | :-- | :-- | :-- |
| Total projet | 2 178 réussis, 16 ignorés | `LIVEX-CURRENT-STATUS.md` § 2 | `dotnet test` par solution, puis somme du tableau | 29 novembre 2026 |
| PRISM V2 | 539 | `LIVEX-CURRENT-STATUS.md` § 2 | `dotnet test prism/Prism.sln -c Release` | 29 novembre 2026 |
| SYNE | 813 | `LIVEX-CURRENT-STATUS.md` § 2 | `dotnet test syne/Simulation.sln -c Release` | 15 novembre 2026 |
| ECHOS | 419 réussis, 14 ignorés | `docs/echos/README.md` | `pytest echos` | 15 novembre 2026 |
| Launcher | 236 | `LIVEX-CURRENT-STATUS.md` § 2 | `dotnet test launcher/Launcher.sln -c Release` | 15 novembre 2026 |

**À faire avant publication** : rejouer la commande de la ligne, écrire la valeur et la date. Une valeur plus ancienne que la revue en cours ne se présente jamais comme l'état courant.

## 4. Portes et relevés

Les numéros de porte et leurs preuves vivent dans [`PORTES-G0-G8.md`](PORTES-G0-G8.md). Les fichiers de relevé conservés vivent sous `prism/benchmarks/` et dans les rapports de porte du dossier `prism/` ; ils ne sont pas recopiés ici.

## 5. Ce qui n'est pas encore ici

Performance, empreintes et compteurs de monde : ils attendent la clôture de la revue technique. Tant qu'ils manquent, aucune page ne doit publier une de ces valeurs à la main.

## Sources

`syne/component.json`, `syne/Simulation.Core/Observability/ObservabilityContract.cs`, `prism/component.json`, `echos/component.json`, `launcher/Directory.Build.props`, `syne-mock/package.json`, `VERSIONING.md`, `docs/governance/LIVEX-CURRENT-STATUS.md`, `docs/echos/README.md`.
