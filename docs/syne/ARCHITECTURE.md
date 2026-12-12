# ARCHITECTURE.md

**Composant** : SYNE
**Statut** : [STABLE]
**Dernière mise à jour** : 4 novembre 2026
**Dépend de** : `VISION.md`, `../COMMUNICATION.md`
**Source Monographie** : §3.2–3.5, §7.1 (monorepo), §7.3 (diagrammes, matrice de dépendances)

---

## 1. Vue d'ensemble — rôle actuel

SYNE est le moteur .NET de simulation autonome et de cognition. Dans la pile
V1, il détient l'état du monde et diffuse ses snapshots aux consommateurs.
Dans le couplage PRISM V2, PRISM détient l'état physique ; SYNE reçoit ses
observations, les applique aux croyances et produit des décisions. Cette boucle
est implémentée et reproductible (R2, 5 000 ticks), et l'extraction des
systèmes physiques hors de SYNE est achevée. Le plugin Unreal PRISM-LDK
appartenait au chemin V1 ; il a été retiré du projet le 12 décembre 2026.

```mermaid
flowchart TB
    subgraph SYNE["SYNE — moteur .NET"]
        RT[Runtime / Scheduler]
        WORLD[World]
        AGENTS[Agents]
        COG[Cognition]
        ACT[Actions]
        INTER[Interaction]
        SPATIAL[Spatial — grille]
        NAV[Nav — pathfinding]
        RT --> WORLD
        RT --> AGENTS
        RT --> COG
        RT --> ACT
        RT --> INTER
        RT --> SPATIAL
        RT --> NAV
    end
    SYNE -->|"WebSocket observabilité"| WS[(world_initialized / snapshot / events)]
    PRISM["PRISM V2 — monde .NET autoritaire"]
    ECHOS["ECHOS — consommateur"]
    PRISM -->|"observations / événements"| COG
    COG -->|"intentions / commandes"| PRISM
    WS --> PRISM
    WS --> ECHOS
    PRISM -->|"HTTP contrôle"| SYNE
```

Le chemin WebSocket/HTTP décrit ci-dessus reste celui de SYNE autonome et de
l'intégration V1. Le nouveau transport de tick et son port de lecture sont
définis par le contrat PRISM V2 et ses manifestes ; le couplage `--prism-url`
est reproductible sur 5 000 ticks (R2) et à 100 agents (R3).

Les ports par défaut sont 5180 (WebSocket) et 5181 (HTTP), sur l'interface
locale `127.0.0.1`. Les options du serveur permettent de les configurer : ce
sont des valeurs par défaut, pas des numéros à coder en dur chez les
consommateurs.

## 2. Sous-systèmes (Monographie §7.3.1)

| Sous-système | Rôle |
| :-- | :-- |
| **World** | Espace 2D (dimensions configurables), ressources, obstacles |
| **Agents** | Cycle de vie des entités (naissance, vie, dissolution) |
| **Cognition** | BDI : boucle cognitive de chaque entité |
| **Actions** | Répartition des actions possibles (déclaratives) |
| **Interaction** | Interactions inter-entités (social, combat, commerce) |
| **Spatial** | Grille spatiale uniforme (perception/communication O(quasi-linéaire)) |
| **Nav** | Pathfinding 2D autour des obstacles |

## 3. Runtime / Scheduler

- Exécute les sous-systèmes à des fréquences différentes selon leur coût (élevée/moyenne/adaptative/faible) — Monographie §3.4.
- **LOD décisionnel** (multi-échelle) : `decisionFrequency = 1 / 2^LOD` ; zone 0 (≤100) tous les ticks, zone 1 (100-200) tous les 2, zone 2 (200-400) tous les 4 (Monographie §3.4.3).
- Budget de tick (1000 entités, 100 ms) : Perception 20 ms, Mémoire/Croyances 15 ms, Besoins/Objectifs 10 ms, Utilité 20 ms, Communication 15 ms, Actions/Mouvement 15 ms, Événements 5 ms — Monographie §7.4.3.

## 4. Couche applicative (organisation code)

```text
syne/
├── global.json                   # SDK .NET 10.0.400 (pinné, rollForward latestFeature)
├── Syne.sln                      # solution du composant
├── Simulation.Core/              # bibliothèque principale
│   ├── Configuration/            # options Annexe H, loader JSON, validation, flags CLI (ADR-012)
│   ├── Prng/                     # xoshiro256** + splitmix64 (ADR-006, `System.Random` interdit)
│   ├── World/                    # monde 2D continu, grille spatiale uniforme (SYNE-003)
│   ├── Entities/                 # entité, traits [0,2], paramétrage + fabrique déterministe (SYNE-004)
│   └── Loop/                     # boucle minimale : 1 tick = 1 min, maxTicks, temps simulé (SYNE-002)
├── Simulation.Console/           # exécutable (mode serveur WebSocket/HTTP / CLI batch) — ADR-002
└── Simulation.Core.Tests/        # tests unitaires xUnit (vecteurs PRNG & fabrique épinglés)
```

`Simulation.Console` prend en charge l'exécution CLI/batch ainsi que les
interfaces de contrôle HTTP et d'observabilité WebSocket (`--serve` et
`--observe`). Le serveur HTTP de contrôle peut aussi diffuser les trames
d'observabilité du run. Les détails des options et des contrats actuels sont
décrits dans `CONFIGURATION.md` et `API_CONTRACTS.md`.

## 5. Interfaces externes

| Interface | Transport | Détail |
| :-- | :-- | :-- |
| Sortie temps réel | WebSocket (5180 par défaut) | `world_initialized`, snapshots globaux et événements (JSON camelCase) |
| Contrôle | HTTP REST (5181 par défaut) | Préparation du monde et commandes de cycle de vie |
| Persistance | JSON (V1) / SQLite (V2) | schéma Annexe G |

Les ports sont configurables et le bind par défaut est local (`127.0.0.1`).
En V1, PRISM consommait ces interfaces via le plugin Unreal PRISM-LDK
(`PrismLdk`), retiré le 12 décembre 2026 ; le contrôle et le rendu ne portaient pas
la logique de simulation. En V2, un
client distinct échange avec le host PRISM et applique ses observations à la
cognition SYNE. Voir `API_CONTRACTS.md` et `PERSISTENCE.md` pour les contrats
SYNE autonomes ; le contrat V2 est défini dans la documentation PRISM.

## 6. Dépendances

- Aucune dépendance graphique.
- `.NET` SDK 10.0.400 (pinné sur `global.json`, band `latestFeature`) — Monographie §7.1, [HÉRITÉ].
- Aucune utilisation de `System.Random` (interdite — §3.6.3) : PRNG **xoshiro256\*\*** + **splitmix64** (ADR-006, ADR-012).

## 7. Ancien mock d'intégration du plugin (retiré)

Le répertoire `syne-mock/` contenait un serveur Node.js qui simulait certains
contrats et flux pour développer/tester PRISM-LDK (`PrismLdk`) sans démarrer
SYNE. Il a été retiré le 12 décembre 2026 : il n'était ni le moteur réel ni une
référence d'équivalence algorithmique, et aucun projet de PRISM actuel ne
l'importait. Seuls les contrats documentés et implémentés par le moteur .NET
font autorité pour les règles et résultats de simulation.

## 8. Budget temps & fréquences (repère)

| Fréquence | Sous-systèmes |
| :-- | :-- |
| Élevée | Mouvement, collisions, contraintes immédiates |
| Moyenne | Besoins, perception locale, environnement |
| Adaptative | Délibération, planification |
| Faible | Analyse, agrégations, statistiques |

(Principes d'architecture, pas valeurs figées — Monographie §3.4.2.)

---

## 9. Décisions structurantes et périmètre

| Décision | Contenu | Référence |
| :-- | :-- | :-- |
| Découpage | Deux projets : `Simulation.Core` (moteur) et `Simulation.Console` (exécutable), construits séparément | §4 de ce document |
| Rôle | Simuler des entités autonomes, leurs décisions et leurs interactions | §1 de ce document |
| Ce que SYNE ne fait pas | Aucun rendu 3D (PRISM), aucune analyse ni rapport (ECHOS), aucune installation ni cycle de vie (Launcher) | §5 de ce document |
| Interface de contrôle | HTTP `:5181`, transport `:5180` | §5 de ce document |
| Configuration | Hors du code : le pack de contenu et les paramètres du moteur | §5 de ce document |

## Points restés ouverts dans ce document
- La distribution multi-fréquence exacte du scheduler sera affinée lors de l'implémentation (jalon SYNE-2 : boucle minimale).
- Conteneurisation (`Dockerfile` SYNE) : **retirée du périmètre LIVEX** (08/10/2026, arbitrage A1) — plus aucun Docker dans le projet.
