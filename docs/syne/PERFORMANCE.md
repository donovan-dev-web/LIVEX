# PERFORMANCE — Coût du tick SYNE

**Composant** : SYNE
**Statut** : [BUDGETS ET MESURES DATÉES — VALEURS NON ARRÊTÉES]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`SIMULATION_LOOP.md`](SIMULATION_LOOP.md), [`../prism/PERFORMANCE.md`](../prism/PERFORMANCE.md)
**Source Monographie** : Annexe I.3

---

## 1. Règle de lecture

Un chiffre porte sa date, son périmètre et sa source. Les valeurs de référence seront arrêtées dans [`../governance/CHIFFRES-CANONIQUES.md`](../governance/CHIFFRES-CANONIQUES.md) après la clôture de la revue technique. Cette page ne les fixe pas.

## 2. Cinq leviers, et où ils vivent

| Levier | Ce qu'il fait | Fichier |
| :-- | :-- | :-- |
| Grille spatiale | Perception bornée aux cellules voisines | `syne/Simulation.Core/World/SpatialGrid.cs` |
| LOD décisionnel | Une entité distante délibère moins souvent | `syne/Simulation.Core/Cognition/CognitionPipeline.cs` |
| Perception étagée | Perception tournante par groupes de ticks | `syne/Simulation.Core/Cognition/CognitionPipeline.cs` |
| Communication en lot | Messages traités en une passe | `syne/Simulation.Core/Communication/CommunicationSystem.cs` |
| Cache de décisions | Pas de recalcul quand les objectifs ne changent pas | `syne/Simulation.Core/Cognition/CognitionPipeline.cs` |

## 3. Budget de tick à 1 000 entités

Budget total : 100 ms par tick.

| Sous-système | Budget |
| :-- | :-- |
| Perception | 20 ms |
| Mémoire et croyances | 15 ms |
| Besoins et objectifs | 10 ms |
| Utilité (décision) | 20 ms |
| Communication | 15 ms |
| Actions et mouvement | 15 ms |
| Événements | 5 ms |

Ces budgets sont une cible de conception. Ils ne sont pas une mesure.

## 4. Mesures datées

| Date | Périmètre | Mesure | Source |
| :-- | :-- | :-- | :-- |
| 14 novembre 2026 | R3, 100 agents, couplage PRISM | Coût propre à SYNE : 30,5 ms/tick | `docs/prism/G5-R3-REPORT.md`, rappelé dans `docs/governance/ROADMAP.md:4` |

Aucune autre mesure de SYNE seul n'est datée dans le dépôt. Les relevés de performance transverses vivent dans [`../governance/LIVEX-PERFORMANCE-2026-10.md`](../governance/LIVEX-PERFORMANCE-2026-10.md) et dans [`../prism/PERFORMANCE.md`](../prism/PERFORMANCE.md).

## 5. Ce qui n'est pas mesuré

- Le coût par sous-système à 1 000 agents sur une machine de référence figée.
- Le coût de la persistance SQLite par tick.
- Le coût du mode couplé à 1 000 agents.
- La mémoire du run sur une campagne longue.

Une valeur sans date ni périmètre ne doit pas être publiée ici.
