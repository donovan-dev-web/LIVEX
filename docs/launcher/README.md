# LAUNCHER — Orchestrateur de la pile LIVEX

**Composant** : LIVEX (Launcher)
**Statut** : [RELEASE V1 DISPONIBLE — SESSION PRISM V2 OPÉRATIONNELLE (MODES HÔTE/VIEWER)]
**Version cible** : 0.1.0
**Dernière mise à jour** : 15 novembre 2026
**Dépend de** : `../syne`, `../echos`, `../prism`, `../COMMUNICATION.md`, `../../VERSIONING.md`
**Source Monographie** : —

---

## Rôle et état actuel

Le LIVEX Launcher est la **couche d'orchestration** de LIVEX. La version
0.1.0 est livrée avec la release V1 ; elle pilote, surveille et archive les
travaux conduits avec SYNE et ECHOS dans un format de campagne commun.

Il ne contient **ni la logique de simulation, ni la logique d'analyse, ni la
logique de rendu**. Ces responsabilités appartiennent respectivement à SYNE, ECHOS
et PRISM. Le Launcher ne fait que les coordonner.

En V1, SYNE est le moteur unique ; ECHOS analyse ses sorties et PRISM, alors un
projet Unreal, les représentait. Ce projet et son plugin PRISM-LDK sont retirés
depuis le 12 décembre 2026. En V2, PRISM est un moteur physique distinct, relié à la
cognition SYNE par un contrat versionné. Le host PRISM possède un manifeste que
le Launcher reconnaît, et la session V2 se pilote dans les modes Hôte et Viewer
(Play, Pause, Stop). L'état daté de cette intégration est tenu dans le
[statut transversal](../governance/LIVEX-CURRENT-STATUS.md) ; les limites de
distribution restent celles de l'installateur.

Le Launcher est prévu comme un composant **de poids égal** à SYNE, ECHOS et PRISM
dans l'architecture de LIVEX : il possède son modèle de données, son format
d'échange et ses propres invariants. Il est **indépendant de tout composant** : sa
suppression ne doit rendre aucun autre composant inutilisable.

## Lancement prévu

```console
livex-launcher            # fenêtre native, ouverture de l'espace de travail
livex-launcher --check    # vérification de l'environnement, sans interface
livex-launcher --package <chemin.livexp>   # ouverture d'une campagne
```

La V0.1 cible Windows et Linux. Les détails d'installation et de premier
démarrage sont dans `PACKAGING.md`.

## Dépendances

- **.NET (C#)** — application native de bureau, architecture MVVM.
- **Avalonia** — rendu multi-plateforme, interface native et non web.
- **SYNE** — moteur, indispensable pour tout profil d'exécution.
- **ECHOS** — analyse, reproductibilité, calibration.
- **PRISM V1** — représentation Unreal de la release, **retirée le 12 décembre
  2026** avec son plugin PRISM-LDK ; c'est un repère historique, plus une
  dépendance.
- **PRISM V2** — host .NET headless ; raccordement de session et de packaging
  suivi par LAUNCHER-200 à 202.

Le Launcher ne dépend d'aucun autre composant pour fonctionner. Les composants
sont des participants, pas des dépendances.

## Interfaces

- `INTEGRATION_CONTRACT.md` — exigences d'intégration imposées aux composants.
- `PACKAGE_FORMAT.md` — format de paquet `.livexp`.
- `../COMMUNICATION.md` — transport inter-composants.
- `../../VERSIONING.md` — versionnage et compatibilité.

## Maquettes

| Fichier | Rôle |
| :-- | :-- |
| `maquettes/Interface futuriste du launcher LIVEX.png` | **Source de vérité** — 1536 × 1024 |
| `maquettes/livex-launcher.html` | Prototype interactif, référence de comportement |

L'interface se lit dans deux documents : `USER_INTERFACE.md` pour ce qu'elle
permet, `USER_INTERFACE.md` §6 pour ce à quoi elle ressemble et à quelle position.

## Documentation du composant

| Document | Rôle |
| :-- | :-- |
| `VISION.md` | Finalité, deux modes, principes, non-objectifs |
| `ARCHITECTURE.md` | Couches, frontières, découpage .NET, contrôle vs données |
| `COMPONENTS.md` | Modèle de composants, cycle de vie, états, **matrice des modes** |
| `INTEGRATION_CONTRACT.md` | Manifeste, CLI, codes de sortie, arrêt propre, endpoints, stubs |
| `PACKAGE_FORMAT.md` | Format de paquet `.livexp` — architecture complète |
| `DATA_FLOW.md` | Arborescence, **cartographie des flux (direct vs via le Launcher)**, schémas, volumétrie |
| `EXPERIMENTS.md` | Campagnes, runs, planification, échecs, reprise |
| `OBSERVABILITY.md` | **Six niveaux L0 à L5**, états, agrégation, catalogue de métriques, santé, journaux, alertes |
| `NETWORK.md` | **Cartographie des flux** (contrôle, données directes, restitution), **adaptateur de protocole**, plan contrôle/données, **espace d'adressage interne LIVEX**, topologies T0-T3, registre, Node Agent, Gateway (forme de sortie), sécurité |
| `USER_INTERFACE.md` | Design fonctionnel, navigation, principes, accessibilité |
| `USER_INTERFACE.md` §6 | **Spécification pixel** — grille, positions, couleurs, typographie |
| `PACKAGING.md` | Installation, premier démarrage, détection |
| `TESTING.md` | Stratégie, niveaux, matrice de tests |
| `ROADMAP.md` | Phases, jalons, portes de passage |
| `ISSUES.md` | Points ouverts du Launcher |
| `CHANGELOG.md` | Journal des modifications |
| `adr` | Décisions d'architecture du Launcher |

## Documents transverses

| Document | Rôle |
| :-- | :-- |
| `../ARCHITECTURE.md` | Architecture globale, responsabilités des composants |
| `../COMMUNICATION.md` | Transport inter-composants, ports, découverte |
| `../../VERSIONING.md` | Semver par composant, compatibilité |
| `../governance/ROADMAP.md` | Feuille de route du projet |
| `../presentation/VISION.md` | Vision d'ensemble de LIVEX |
| `../adr/` | Décisions d'architecture transverses |
