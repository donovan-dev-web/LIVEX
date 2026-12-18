# LAUNCHER — Orchestrateur de la pile LIVEX

**Composant** : LIVEX (Launcher)
**Statut** : [RELEASE V1 DISPONIBLE — SESSION PRISM V2 OPÉRATIONNELLE (MODES HÔTE/VIEWER)]
**Version cible** : 0.1.0
**Dernière mise à jour** : 18 décembre 2026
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

SYNE est le moteur de simulation, ECHOS analyse ses sorties, et PRISM est
l'autorité du monde physique, dont le viewer assure le rendu. PRISM est un moteur
distinct, relié à la cognition SYNE par un contrat versionné. Le host PRISM possède un manifeste que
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
- **PRISM** — host .NET headless et viewer de rendu ; raccordement de session et
  de packaging suivi par LAUNCHER-200 à 202.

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
| `USER_INTERFACE.md` | **Référence de la cible** (18 décembre 2026) — architecture, vues, règles, charte conservée |
| `DECISIONS-INTERFACE-2026-12-18.md` | Décisions validées par Donovan le 18/12/2026 et lots 0 à 9 |
| `maquettes/livex-launcher.html` | Prototype historique de l'ancienne structure (neuf écrans) ; repère de charte uniquement |

L'interface se lit dans `USER_INTERFACE.md` : ce qu'elle permet, ses vues et sa charte.
Le code actuel implémente encore l'ancienne structure ; le §12 de `USER_INTERFACE.md`
donne l'état de réalisation et le lot correspondant.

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
| `USER_INTERFACE.md` | Design fonctionnel, vues, principes, charte, accessibilité, état de réalisation |
| `DECISIONS-INTERFACE-2026-12-18.md` | Décisions d'interface validées et manques moteur |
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
