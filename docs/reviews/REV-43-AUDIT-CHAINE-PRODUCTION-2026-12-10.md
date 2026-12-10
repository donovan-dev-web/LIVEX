# REV-43 — Audit de la chaîne de production

Date : 10 décembre 2026
Mode : lecture seule. Aucun code modifié, aucun test lancé, aucune empreinte touchée.

## Ce qui est mesuré, et ce qui ne l'est pas

Contexte mesuré (REV-40, REV-48, et run de 500 ticks du 10 décembre 2026) :

| Fait | Valeur |
| :-- | :-- |
| Décisions `Produce` | 13 022 sur 500 ticks couplés |
| Commandes émises au total | 3 714 |
| `action_started` | 5 299 |
| `action_completed` | 2 843 |
| `macro_step_completed` | 366 |
| `action_failed:source_not_found` | 127 |
| Refus durables | `path_not_found` 14, `source_not_found` 76 |
| Chaînes de production terminées | **0** |
| Abandons de plan comptés | **0** |
| Gisements exposés à SYNE | 744, dont 0 buvable |
| Profil `configs/simulation/full.json` | `production.enabled = true`, `actions.inventory.enabled = true`, `plans.enabled = true` |

Le profil complet active donc bien la production et l'inventaire. La surcouche E6 (`e6-economy-*`) les éteint, elle : ce n'est pas le même objet.

Ce qui n'a pas été mesuré : le nombre de gisements par famille (eau, bois, minéral). Le run n'imprime que le total et le compte buvable. Voir §9.

## 1. Désir (BDI) — branché et alimenté

- `Simulation.Core/Cognition/CognitionPipeline.Messages.cs:252-265` : quand `ProductionDesires.Evaluate(mind, entityId, production)` rend une proposition, une intention `DesireKind.Produce` est ajoutée avec `ProductionGoal` comme état.
- `ProductionDesires.Evaluate` (`Cognition/CognitionPipeline.Desires.cs:70-73`) lit `mind.ProductionGoal`, posé par `CognitionPipeline.cs:128-131` depuis `agents.desires.production.goals`.
- Preuve d'alimentation : 13 022 décisions `Produce` en 500 ticks.

Aucune coupure.

## 2. Objectif — branché et alimenté

`ProductionDesires.Target(produce.Goal, self)` place l'identifiant d'objet dans `GoalTarget.Label`. `Program.cs:875` lit `decision.Target.Label` et le passe comme objectif à l'exécutif.

Aucune coupure. Si le libellé manquait, `Program.cs:876` saute la décision sans trace ; ce n'est pas le cas ici.

## 3. Recette — branché et alimenté

- `PrismContentRecipes.Load` lit `recipes/*.json` du pack (`Syne/Simulation.Console/Integration/PrismContentRecipes.cs`).
- `ProductionPlanner.Build` déplie l'arbre et insère les `PlaceStep` de station (`Cognition/ProductionPlanner.cs:186-200`).

Le pack minimal porte toute la chaîne de `stone_pickaxe` (`prism/content/minimal/recipes/base.json`) :

| Recette | Entrées | Station |
| :-- | :-- | :-- |
| `craft_stone_pickaxe` | tag `handle` 1, tag `stone_head` 1 | `workbench` |
| `craft_stone_head` (`make_stone_head`) | `stone` 2 | aucune |
| `make_handle` | `plank` 2 | aucune |
| `make_plank` | `log` 1 | aucune |
| `craft_workbench` | `plank` 4 | aucune |

Aucune coupure, mais une fragilité déclarée : `ReadIngredients` lit un `tag` comme un nom d'objet. Cela ne tient que tant que le tag porte le nom de l'objet, ce qui est vrai dans le pack minimal et faux dès qu'un tag couvre plusieurs objets.

## 4. Inventaire — branché, alimentation non prouvée

- `carriedByKey` est rempli à `Program.cs:1030` depuis l'enveloppe d'observation (`self.inventory`).
- `CarriedKeys` alimente `ProductionPlanner.Build` (budget et saut des prélèvements déjà couverts) et `ProductionExecutive.TryNext`.

Si `self.inventory` manque, `emptyCarried` sert de repli : un prélèvement réussi serait alors replanifié indéfiniment. Aucune preuve que ce soit le cas ici — le compteur manque (§9).

## 5. Ressource réellement présente dans le pack — présente, mais exposée seulement en surface

- Le pack déclare les blocs : `materials/base.json` `{ "id": "stone", "tags": ["stone"], "drops": [{ "item": "stone" }] }` et `iron_ore`.
- `PrismContentMaterials.LoadDropItemKinds` donne `stone → ResourceKind.Mineral` (tag `stone`).
- `PrismResourceSites.Build` (`Integration/PrismResourceSites.cs:107-133`) n'accepte un bloc que s'il existe une case où se tenir **à la même hauteur** (`grid.TryFeetZ(x, y) == block.Z`).

Conséquence : un bloc enterré ne produit aucun gisement. Seule la pierre affleurante en produit un.

## 6. Action (`Produce`) — la coupure est ici, en trois endroits

**6a. Le prélèvement part sans indice.**
`PrismProductionCommandMapper.Map`, cas `GatherProductionCommand` : payload `{ item, quantity }`, sans `hint` ni `hintRadius`. Côté hôte, `MacroActionCommandHandler` compile les sources **perçues au moment du dispatch** (`MacroPerceptionCompiler.Compile` → `lifecycle.GetPerceivedEntries`). Si aucun bloc de pierre n'est perçu, `MacroActionSystem.StartObtainObject` rend `source_not_found` (`MacroActionSystem.cs:248`).

**6b. La prospection vise l'altitude zéro.**
`Program.cs:735`, `TryMapSearchCommand` : `new { target = new { x = approach.X, y = approach.Y, z = 0 } }`. L'altitude de la case d'approche est connue (`PrismBlockPosition approach`) et n'est pas transmise. PRISM ne lit que x/y pour le chemin (`StartMoveOrder`), donc l'agent arrive dans la bonne colonne mais à la surface. Pour une pierre enterrée, il ne la perçoit pas et 6a échoue de nouveau.

**6c. La station n'atteint jamais le craft.**
`Program.cs:926-931` : un `CraftProductionCommand` avec station exige `stationCells[agentId]`. Si la case est inconnue, `continue` — aucune commande n'est émise, sans trace. `stationCells` n'est rempli qu'après une pose (`Poser`) réussie et attribuée.

## 7. Consommation (fabrication) — branchée, jamais atteinte

`FabriquerMacro` → `MacroActionCommandHandler` → `_macros.StartCraft(..., station, stationPerceived)`. Les entrées doivent être dans l'inventaire de l'hôte. Aucun `input_missing` n'apparaît dans les compteurs : la chaîne n'arrive pas jusque-là.

## 8. Trace émise — branchée, mais le compteur d'abandon ment

`pendingProduction` associe chaque commande à son étape ; `PrismProductionCommandMapper.IsCompletion` distingue l'accusé de dispatch de la fin réelle. La trace `[prod]` existe sous `PRISM_DEBUG_PRODUCTION=1`.

Défaut : `MarkFailed` ne compte un abandon que si le `commandId` correspond encore à la commande en vol. Avec 76 refus durables et 0 abandon compté, une partie des abandons n'est pas attribuée.

## 9. Où le flux s'arrête, maillon par maillon

| Maillon | Branché | Alimenté | Point d'arrêt |
| :-- | :-- | :-- | :-- |
| Désir BDI | oui | oui | — |
| Objectif | oui | oui | — |
| Recette | oui | oui | fragilité tag = objet |
| Inventaire | oui | non prouvé | manque un compteur par agent |
| Ressource dans le pack | oui | oui | seulement affleurante (`PrismResourceSites.Build`) |
| `ObtenirObjet` | oui | non | `source_not_found` (`MacroActionSystem.cs:248`) |
| Prospection | oui | non | `z = 0` forcé (`Program.cs:735`) |
| `FabriquerMacro` + station | oui | jamais | `Program.cs:928`, `stationCells` vide |
| Consommation | oui | jamais | — |
| Trace | oui | partielle | abandons non attribués |

**Plusieurs maillons cassent en même temps, et ils sont chaînés** : 6b empêche 6a de réussir, 6a empêche le prélèvement, le prélèvement empêche la fabrication, et 6c empêche même la commande de partir. Corriger un seul maillon ne suffit pas.

## 10. La racine supposée (SYNE sans géométrie ni exécution) — vérifiée, et corrigée

La supposition était que SYNE-220 étape 3c a retiré à SYNE sa géométrie et son exécution locale. Vérification :

- L'exécution est bien dans PRISM : aucune commande de production n'est exécutée côté SYNE. **Confirmé.**
- La géométrie n'a pas disparu : SYNE lit l'instantané de monde de PRISM (`ReadPrismWorldGridAsync`, ADR-013) et en dérive `resourceSites` et `PrismWorldGrid`. **Infirmé.**

Le vrai défaut est le **contrat entre les deux** : SYNE transmet une intention (objet, quantité) et garde la position pour lui dans un cas (prospection à z zéro), ou l'omet complètement dans l'autre (prélèvement sans indice). PRISM, lui, ne sait choisir que parmi ce que l'agent perçoit. Aucun des deux ne porte l'information qui relie les deux : « cette source, à cette hauteur, est celle que je veux ».

## 11. Ce qu'il faut pour fermer REV-43

Par ordre de coût croissant :

1. Porter l'altitude réelle dans la commande de prospection (`Program.cs:735`) — une ligne, aucune décision nouvelle.
2. Ajouter `hint` + `hintRadius` au `GatherProductionCommand`, comme le fait déjà `PrismDecisionCommandMapper` pour `SeekFood`.
3. Compter les gisements par famille au démarrage, et compter les abandons même quand le `commandId` a changé.

Le point 2 est le seul qui débloque la chaîne : sans indice, le prélèvement ne peut viser qu'une source déjà perçue, donc jamais une pierre enterrée.

Ce tour ne corrige rien. Les trois points sont ajoutés au ticket REV-43.
