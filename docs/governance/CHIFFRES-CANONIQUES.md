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
| Contrat SYNE↔PRISM | fil `1.2.0`, document `1.2.0`, proposition `2.0.0` | `docs/prism/CONTRAT-VERSIONS.md` (seule autorité) | `grep -n 'ProtocolVersion.Current' prism/Prism.Contracts/ProtocolVersion.cs` | 12 décembre 2026 |
| ECHOS | `0.1.0` | `echos/component.json` | `grep -m1 '"version"' echos/component.json` | 12 décembre 2026 |
| Launcher | `0.1.0` | `launcher/Directory.Build.props` | `grep -n '<Version>' launcher/Directory.Build.props` | 12 décembre 2026 |
| syne-mock | `0.1.0` | `syne-mock/package.json` | `grep -m1 '"version"' syne-mock/package.json` | 12 décembre 2026 |
| Schéma SQLite ECHOS | `v6`, donnée de la release V1 | `VERSIONING.md` §8 | `grep -n 'schéma SQLite' VERSIONING.md` | 12 décembre 2026 |
| Format `run_id` | `run-<seed>-<12hex>` | `VERSIONING.md` §8 | `grep -n 'run_id' VERSIONING.md` | 12 décembre 2026 |

## 3. Comptes de tests

Source unique des comptes de tests. Aucune autre page n'écrit un nombre : elle renvoie ici.

Les valeurs ne sont pas arrêtées tant que la revue technique de décembre 2026 tourne. Cette page donne donc la commande et la date du dernier relevé, jamais un total à recopier.

| Suite | Commande | Date du dernier relevé | État |
| :-- | :-- | :-- | :-- |
| Total projet | les commandes ci-dessous, puis somme | 29 novembre 2026 | à rejouer |
| PRISM V2 | `dotnet test prism/Prism.sln -c Release` | 29 novembre 2026 | à rejouer |
| SYNE | `dotnet test syne/Syne.sln -c Release` | 15 novembre 2026 | à rejouer |
| ECHOS | `pytest echos` | 15 novembre 2026 | à rejouer |
| Launcher | `dotnet test launcher/Launcher.sln -c Release` | 15 novembre 2026 | à rejouer |
| Installateur | `dotnet test installer/Setup.sln -c Release` | 15 novembre 2026 | à rejouer |

**À faire avant publication** : rejouer la commande de la ligne, écrire la valeur et la date. Une valeur plus ancienne que la revue en cours ne se présente jamais comme l'état courant.

Les documents datés qui portent déjà un compte — plans et relevés d'une journée précise — gardent leur chiffre comme fait daté, sans le présenter comme l'état courant.

## 4. Portes et relevés

Les numéros de porte et leurs preuves vivent dans [`PORTES-G0-G8.md`](PORTES-G0-G8.md). Les fichiers de relevé conservés vivent sous `prism/benchmarks/` et dans les rapports de porte du dossier `prism/` ; ils ne sont pas recopiés ici.

## 5. Ce qui n'est pas encore ici

Performance, empreintes et compteurs de monde : ils attendent la clôture de la revue technique. Tant qu'ils manquent, aucune page ne doit publier une de ces valeurs à la main.

## Sources

`syne/component.json`, `syne/Simulation.Core/Observability/ObservabilityContract.cs`, `prism/component.json`, `echos/component.json`, `launcher/Directory.Build.props`, `syne-mock/package.json`, `VERSIONING.md`, `docs/echos/README.md`, et les solutions `prism/Prism.sln`, `syne/Syne.sln`, `launcher/Launcher.sln`, `installer/Setup.sln`.
