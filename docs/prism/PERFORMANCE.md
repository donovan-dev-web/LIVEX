# PERFORMANCE — Mesures et budgets de PRISM

**Composant** : PRISM
**Statut** : [MESURES DATÉES — VALEURS NON ARRÊTÉES]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`SIMULATION_LOOP.md`](SIMULATION_LOOP.md), [`../syne/PERFORMANCE.md`](../syne/PERFORMANCE.md)
**Source Monographie** : Annexe I.3

---

## 1. Comment lire cette page

Chaque chiffre porte trois choses : sa **date**, son **périmètre** (agents, durée, machine) et son **rapport**. Un chiffre sans ces trois éléments n'est pas une mesure, c'est un ordre de grandeur.

Les valeurs de référence ne sont pas arrêtées ici. Elles le seront après la clôture de la revue technique, dans [`../governance/CHIFFRES-CANONIQUES.md`](../governance/CHIFFRES-CANONIQUES.md). Tant que cette page cite une mesure sans rapport, elle renvoie au rapport.

## 2. Budgets cibles

| Périmètre | Budget | Origine |
| :-- | :-- | :-- |
| 100 agents | ≈ 50 ms/tick | `docs/prism/ROADMAP.md`, jalon G1 |
| 1 000 agents | ≈ 250 ms/tick | `docs/prism/ROADMAP.md`, jalon G1 |
| Phase `ApplyWrites` à 1 000 agents | ≤ 90 ms/tick | critère mesuré par L6, `docs/prism/L6-REPORT.md` |

Ces budgets sont des cibles. Les mesures ci-dessous montrent l'écart, elles ne le corrigent pas.

## 3. Mesures datées

| Date | Périmètre | Mesure | Source |
| :-- | :-- | :-- | :-- |
| 15 novembre 2026 | 100 agents | 431,5 ms/tick ; `ApplyWrites` 404,7 ms | `docs/prism/ROADMAP.md:4` |
| 15 novembre 2026 | 1 000 agents | 850 ms/tick | `docs/prism/ROADMAP.md:4` |
| 29 novembre 2026 | 1 000 agents, même machine | 1 116 ms/tick, dont perception 278 ms, macros 225 ms, pathfinding 202 ms | `docs/prism/ROADMAP.md:4` |
| 29 novembre 2026 | 100 agents × 25 ticks | 552,2 ms → 649,3 ms avec le champ de distance par classe | `CHANGELOG.md`, lot L6 |
| 29 novembre 2026 | 1 000 agents × 8 ticks | 1 116,0 ms → 1 077,6 ms avec le champ de distance par classe ; `ApplyWrites` 202,4 → 200,0 ms | `CHANGELOG.md`, lot L6 |
| 29 novembre 2026 | Champ de distance par classe | ≈ 36 ms par classe | `docs/prism/L6-REPORT.md` |
| 14 novembre 2026 | R3, 100 agents, couplage SYNE | empreinte `855fdc2e1387e8d3`, coût propre à SYNE 30,5 ms/tick | `docs/prism/G5-R3-REPORT.md` |

La campagne R3 et ses empreintes sont décrites dans [`G5-R3-PROCEDURE.md`](G5-R3-PROCEDURE.md) et [`G5-R3-REPORT.md`](G5-R3-REPORT.md).

## 4. Où va le temps

| Poste | Ce qui le produit | Fichier |
| :-- | :-- | :-- |
| `ApplyWrites` | Application des écritures de monde en fin de tick | `prism/Prism.Host/Ticking/ApplyWorldWritesTickPhase.cs` |
| Perception | Lecture des colonnes et diff par agent | `prism/Prism.Core/Perception/PerceptionSystem.cs` |
| Macros | Avancement des macro-actions | `prism/Prism.Host/Ticking/MacroActionTickPhase.cs` |
| Pathfinding | A* cellulaire, cache par région | `prism/Prism.Core/World/MovementGraph.cs` |
| Sérialisation | Écriture des observations typées sans DOM | `prism/Prism.Contracts/ContractMessages.cs` |

Le profilage de tick s'active par le paramètre `RuntimeTickProfiling` du runtime (`prism/Prism.Host/Hosting/PrismHostRuntime.cs`) et écrit une ligne par tick sur la sortie d'erreur.

## 5. Leviers mesurés ou mesurables

| Levier | État | Référence |
| :-- | :-- | :-- |
| Pagination des réponses de tick (plafond 8 Mio) | Livré | `prism/Prism.Contracts/TickPaging.cs:17`, `docs/prism/adr/ADR-014-plafond-reponse-tick-pagination.md` |
| Trace typée sans construction de DOM | Livré | `prism/Prism.Contracts/ContractMessages.cs` |
| Cache de colonnes partagé entre agents | Livré | `prism/Prism.Core/Perception/PerceptionSystem.cs` |
| Champ de distance par classe | Mesuré, non retenu | `docs/prism/L6-REPORT.md`, ADR-015 `[Superseded]` |
| Perception incrémentale | Non livré | `docs/prism/ISSUES.md` |
| Parallélisme à commit ordonné | Non livré, écarté à ce stade | `docs/prism/ROADMAP.md`, ph9 |

## 6. Ce qui n'est pas mesuré

- Le coût mémoire du host à 1 000 agents pendant une campagne longue.
- Le coût du rendu du viewer, hors captures ponctuelles.
- Le coût du transport réseau séparé du coût du tick.
- La tenue de la cadence à 1 000 agents sur une machine de référence figée.

Ces points restent ouverts. Une page qui les donnerait sans rapport serait fausse.
