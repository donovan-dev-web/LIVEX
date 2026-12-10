# REV-43 — Correctif de la chaîne de production

Date : 10 décembre 2026
Profil `configs/simulation/full.json`, pack `minimal`, graine 7, 100 agents, 500 ticks couplés.

## Corrections appliquées

| # | Correction | Emplacement |
| :-- | :-- | :-- |
| a | La prospection transmet l'altitude réelle de la case d'approche (elle forçait `z = 0`) | `syne/Simulation.Console/Program.cs`, `TryMapSearchCommand` |
| b | `GatherProductionCommand` porte `hint` + `hintRadius` (8 blocs), rempli depuis le gisement connu le plus proche | `PrismProductionCommandMapper.cs`, `PrismProductionExecutive.cs`, `Program.cs` |
| c | Compteurs : gisements par famille au démarrage, refus non attribués, refus `station_missing` | `PrismResourceSites.CountOf`, `PrismProductionExecutive`, bilan de run |
| — | Maillon 6c : plus de suppression muette. Un craft à station sans case posée rend `station_missing`, tracé et compté, avec la station attendue | `Program.cs:926-940`, `PrismProductionExecutive.NoteStationMissing` |
| — | L'exécutif n'émet plus une récolte quand l'agent est hors du rayon d'indice : il arme le trajet et attend l'arrivée | `PrismProductionExecutive.TryNext` |
| — | Borne A* de déplacement portée de `64 × distance` à `256 × distance` : 64 refusait des routes qui aboutissaient (474 `path_budget_exceeded` en 500 ticks) | `prism/Prism.Core/World/AgentLifecycleSystem.MoveSearchNodes` |

## Mesure de bout en bout

| Grandeur | Avant | Après |
| :-- | --: | --: |
| Gisements exposés | 744 (familles inconnues) | 744 : **0 eau, 35 minéraux, 709 bois** |
| `source_not_found` | 127 | 94 |
| `path_budget_exceeded` | 635 | 178 |
| Prélèvements réussis | 0 tracé | **84** |
| Fabrications réussies | 0 tracé | **167** (planche, établi) |
| Refus `station_missing` | supprimés en silence | **0** (plus aucune suppression muette) |
| Refus non attribués | invisibles | 0 |
| Chaînes terminées | 0 | **0** |
| Abandons | 0 | 1 |

Progression du plan par étape, sur 500 ticks : étape 0 (prélèvement) 122 fois, étape 1 (planche) 84, étape 2 (établi) 83, étape 3 (prélèvement de pierre) 85 fois.

## Où la chaîne s'arrête encore

À **l'étape 3, le prélèvement de pierre**. Les agents récoltent le bois, fabriquent la planche et l'établi, puis échouent sur la pierre : 94 `source_not_found` et 26 `not_perceived`, 178 `path_budget_exceeded` et 29 `path_not_found`.

Deux causes restent, dans cet ordre :

1. **35 gisements minéraux pour 100 agents**, et seulement de la pierre affleurante : `PrismResourceSites.Build` ignore un bloc enterré, donc la ressource réellement présente dans le pack n'est atteignable qu'aux rares endroits où elle touche la surface.
2. **L'arrivée ne suffit pas toujours** : un agent qui atteint la case d'approche rend encore `source_not_found`, donc soit il n'arrive pas (borne A*), soit le bloc n'est pas dans son volume de perception à cet instant.

## Empreintes

Aucune empreinte épinglée n'a bougé. Les neuf empreintes de campagne dorée sont vertes (PRISM 576/576) : la borne A* à 256 nœuds par bloc ne change aucune trajectoire de bot. La borne de REV-42, à 64, avait déplacé trois empreintes `random` ; celle-ci ne déplace rien.

Les empreintes de run couplé, non épinglées dans le dépôt, valent `86a368e6dcd3b128` pour cette configuration.

## Déterminisme

Deux exécutions consécutives, même graine, même profil, même pack, même hôte :

| Exécution | Empreinte | Ticks | Chaînes | Abandons |
| :-- | :-- | --: | --: | --: |
| A | `86a368e6dcd3b128` | 500/500 | 0 | 1 |
| B | `86a368e6dcd3b128` | 500/500 | 0 | 1 |

## Suites

| Suite | Résultat |
| :-- | --: |
| PRISM | 576/576 |
| SYNE | 871/871 (Core 636, Console 235) |
