# REV-42 — Correctif du coût croissant du tick couplé

Date : 10 décembre 2026
Décision du propriétaire : écarter avant envoi les cibles non perçues, puis autoriser la
réécriture des empreintes de référence cassées.

Résultat : la borne de recherche par déplacement suffit. 500 ticks couplés terminent en 78,3 s.
La règle de perception a été implémentée, mesurée, puis retirée : elle ne tenait pas.

## 1. Ce qui a été mesuré avant le correctif

Run de référence, graine 7, 100 agents, profil `full.json`, pack `minimal`, 60 ticks :

| Ticks | Appel PRISM |
| :-- | --: |
| 0-9 | 291 ms/tick (le tick 0 porte `Prepare`) |
| 10-19 | 56 ms/tick |
| 20-29 | 16 ms/tick |
| 30-39 | 120 ms/tick |
| 40-49 | 1 118 ms/tick |
| 50-59 | 3 689 ms/tick |

Le corps de réponse baisse de 1 799 à 522 Ko/tick pendant que le temps monte : la croissance
n'est pas dans l'émission.

Profilage des écritures du monde : 147 écritures au-dessus de 50 ms entre les ticks 40 et 59,
toutes étiquetées `agent N Move`, 350-373 ms chacune. Compteurs de recherche : 18 recherches et
**1 024 254 nœuds** par tick, 18 échecs. Chaque recherche inaboutie explore le monde entier
(65 536 nœuds).

## 2. Premier correctif : cible non perçue (retiré)

Règle implémentée dans `AgentLifecycleCommandHandler.StartMove` : une cible non perçue rend
`not_perceived` sans commande.

Ce qui a été vu :

- La sonde posée dans `StartMoveOrder` a montré 12 cibles en échec, toutes
  `standable=True, perceived=False`. La règle était donc juste sur ces cas.
- Coût mesuré avec la règle seule : tick 50 = 2 397 ms, tick 100 = 3 733 ms, tick 140 = 3 097 ms.
  **Aucun gain** : les 9 écritures lentes restantes venaient des pas de macro-action
  (`MacroActionTickPhase`), pas des commandes `Aller`.
- La règle casse le contrat `AllerCommandWalksTheAgentUntilTheTargetCellIsReached` : la
  perception de l'agent est calculée pendant le tick, donc une commande reçue au même tick voit
  la perception du tick précédent. La commande est refusée alors que la cible est à trois blocs.
- Elle a produit 758 refus `not_perceived` sur 500 ticks, contre 16 avant.

Conclusion : le test de perception à la frontière de la commande est en avance d'un tick sur la
perception réelle. La règle est retirée. Le contrat `Aller` reste inchangé.

## 3. Second correctif : borne de recherche par déplacement

`AgentLifecycleSystem.MoveSearchNodes` : `1 024 + 64 × distance` nœuds, plafonné à
`Width × Height`. Appliqué aux trois recherches de déplacement (`TryMoveToward`,
`StartMoveOrder`, vérification de cache). Une exploration sans issue rend `path_budget_exceeded`
au lieu d'explorer le monde.

Motif du calibrage : une recherche qui aboutit consomme de l'ordre de la distance en nœuds ; une
recherche qui n'aboutit pas consomme le monde entier. 64 nœuds par bloc laisse six fois la marge
d'un chemin en terrain ouvert, et coupe tout ce qui part explorer le monde.

## 4. Mesure après correctif

Même graine, même profil, même pack, 500 ticks, code final :

| Tick | Appel PRISM |
| :-- | --: |
| 5 | 132,1 ms |
| 10 | 201,3 ms |
| 50 | 90,1 ms |
| 100 | 386,0 ms |
| 300 | 40,6 ms |
| 498 | 16,5 ms |

Par tranche de cinquante ticks : 131 / 130 / 199 / 218 / 197 / 78 / 41 / 32 / 11 / 58 ms/tick.
Le coût ne croît plus. Le maximum est au tick 100, pas à la fin.

**Le run de 500 ticks termine : 500/500 en 78,3 s.** Fin de run : 0 recherche de chemin,
0 nœud.

Comparaison : avant, 74 ticks en 295 s et 3,7 s/tick, soit plus de 30 minutes pour 500 ticks.

## 5. Empreintes réécrites

Trois empreintes dorées ont bougé, toutes sur le bot `random` :

| Cas | Avant | Après |
| :-- | :-- | :-- |
| graine 1, random | `af7f0e0ec8b3d7bb` | `d0f42a077f07c242` |
| graine 2, random | `e494c4ae2c5c18f1` | `bec4160225be9ba4` |
| graine 3, random | `0363d6027604a6bf` | `91b7301c26fe0e2f` |

Cause exacte : le bot `random` tire des cibles lointaines qu'il n'atteint jamais. Une exploration
sans issue s'arrête au budget au lieu d'explorer le monde, donc il renonce plus tôt et tire une
autre cible. `greedy` et `planner` suivent des plans courts, en deçà du budget, et ne bougent pas.

Les trois valeurs, leur cause et la mesure sont écrites dans `docs/prism/DETERMINISM.md`,
`docs/prism/TESTING.md` et `docs/prism/ISSUES.md`.

## 6. Déterminisme

Deux exécutions couplées identiques, graine 7, 500 ticks, code final :

| Exécution | Empreinte | Ticks | Décisions | Commandes |
| :-- | :-- | --: | --: | --: |
| A | `8e888796483be6ce` | 500/500 | 49 450 | 3 714 |
| B | `8e888796483be6ce` | 500/500 | 49 450 | 3 714 |

Même empreinte, mêmes compteurs. La deuxième exécution a tourné alors que la première venait de
finir : le résultat ne dépend pas du timing.

## 7. Suites

| Suite | Résultat |
| :-- | --: |
| PRISM | 576/576 |
| SYNE | 871/871 |
