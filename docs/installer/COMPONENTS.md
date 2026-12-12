# Composants LIVEX installés

**Composant** : LIVEX (installateur)
**Statut** : [STABLE — RÉFÉRENCE V1.0.0]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`SPECIFICATION.md`](SPECIFICATION.md), [`COMMANDES.md`](COMMANDES.md)
**Source unique des identifiants** : `installer/build/components.json`

---

## 1. Objet

Ce document dit, pour chaque composant que l'installateur pose sur la machine : son identifiant, sa version, son caractère obligatoire, son dossier d'installation et son artefact.

Les identifiants et les versions ci-dessous **recopient** `installer/build/components.json`. En cas d'écart, le fichier fait foi et cette page est fausse.

## 2. Les sept composants

| Identifiant | Version | Statut | Dossier installé | Artefact |
| :-- | :-- | :-- | :-- | :-- |
| `launcher` | 0.1.0 | obligatoire | `core/launcher` | arbre publié du Launcher |
| `syne` | 0.19.0 | obligatoire | `components/syne` | `Simulation.Console.exe` / `Simulation.Console`, manifeste `syne/component.json` |
| `echos` | 0.1.0 | obligatoire, requiert `syne` | `components/echos` | `echos-launcher.cmd` / `echos-launcher`, manifeste `echos/component.json` |
| `prism-host` | 2.0.0-preview.1 | obligatoire, requiert `prism-content` | `components/prism-host` | `bin/prism-host.exe` / `bin/prism-host` |
| `prism-viewer` | 2.0.0-preview.1 | facultatif, requiert `prism-host` et `prism-content` | `components/prism-viewer` | `bin/Prism.Viewer.exe` / `bin/Prism.Viewer` |
| `prism-content` | 0.1.0 | obligatoire | `components/prism-content` | pack de contenu minimal |
| `resources` | 1.0.0 | obligatoire | `assets` | icônes et ressources partagées |

## 3. Dépendances entre composants

| Composant | Requiert | Effet sur l'installation |
| :-- | :-- | :-- |
| `echos` | `syne` | ECHOS n'est proposé que si SYNE est installé |
| `prism-host` | `prism-content` | Le host n'est proposé qu'avec son pack de contenu |
| `prism-viewer` | `prism-host`, `prism-content` | Le viewer n'est proposé qu'avec le host et son pack |
| `launcher`, `syne`, `prism-content`, `resources` | — | Aucune dépendance |

**PRISM est obligatoire à l'hôte.** `prism-host` et son pack `prism-content`
forment le socle PRISM : l'hôte porte l'état autoritaire du monde et le pack le
contenu qu'il compile. Seul `prism-viewer` est facultatif ; il requiert l'hôte et
le pack, et se sélectionne avec eux, jamais seul. Le pack n'est donc jamais
proposé sans l'hôte ni l'hôte sans le pack.

`installer/Setup.Core` vérifie ces dépendances avant de poser un composant. Le socle et les trois composants PRISM sont dans la charge utile des deux profils ; le profil `core` laisse la documentation hors ligne à la demande, le profil `full` l'embarque.

**ECHOS est autonome.** Son archive porte `runtime/` : l'interpréteur Python embarquable officiel (3.12.10, win-x64) et les dépendances de `requirements.txt` installées dans `runtime/Lib/site-packages/`. `echos-launcher.cmd` lance cet interpréteur, jamais un `python` de la machine, et le `.venv` de développement n'est pas livré. Le préflight vérifie la présence de l'interpréteur et des six dépendances dans l'archive ; un paquet sans `runtime/` est refusé avant toute écriture. Sous Linux, aucun interpréteur n'est encore embarqué : `python3` reste requis et le préflight le signale.

**Aucun composant n'est acquis hors du dépôt.** Les sept composants viennent de la distribution (profil `full`) ou sont construits depuis le dépôt ; aucun ne demande d'archive produite ailleurs. Un manifeste qui déclarerait une acquisition `external` fait échouer `scripts/release/build_distribution.py`.

## 4. Ce qui n'est pas un composant

**Contrats** (schémas et protocoles) est un ensemble de documents et de schémas JSON de `docs/`. Il n'a pas d'identifiant dans `installer/build/components.json` et l'installateur ne le pose pas. Il n'apparaît donc pas comme composant.

## 5. Où lire la vérité

| Question | Fichier |
| :-- | :-- |
| Quels composants, quelles versions, quels dossiers ? | `installer/build/components.json` |
| Quelle commande installe quoi ? | [`COMMANDES.md`](COMMANDES.md) |
| Que doit faire l'installateur, exigence par exigence ? | [`SPECIFICATION.md`](SPECIFICATION.md) |
| Comment les archives sont produites ? | [`RELEASE_AND_UPDATE.md`](RELEASE_AND_UPDATE.md), `scripts/release/` |
| Quel composant porte le rendu 3D ? | `prism-viewer`, client de lecture de l'hôte ; [`../prism/ARCHITECTURE.md`](../prism/ARCHITECTURE.md) |
