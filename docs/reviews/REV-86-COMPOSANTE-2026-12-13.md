# REV-86 — Une cible hors de la composante n'est plus une impasse

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents.

**Deux passes identiques, graine 23** : `d90a` et `d90b`, `syne_exit=0`, empreinte
`3d94c3aaad1cd71c` pour les deux, port fermé après chacune. **Graine 31 : non jouée** (voir §6).

## 1. Ce que le correctif change

REV-85 avait mesuré la cause : 312 refus `path_budget_exceeded` sur 33 cibles praticables mais
**hors de la composante connexe** de l'agent (composante 6 000 cases, budget médian 3 840, budget
du monde déjà suffisant et `NotFound`).

Le correctif est une **loi du monde**, dans PRISM, pas une consigne donnée à SYNE. Quand une
commande `Aller` échoue, l'hôte :

1. relance la recherche au budget du monde (`Width × Height`) — si la cible est atteignable et que
   seul le budget proportionnel manquait, la marche part vers la cible demandée ;
2. sinon, parcourt la composante de l'agent exactement (Dijkstra sans heuristique, `FindNearestReachable`)
   et retient la case atteignable de distance de Chebyshev minimale à la cible ; à égalité, l'ordre
   canonique (y puis x) tranche ;
3. pose la marche vers cette case, et l'ordre publié porte la case retenue.

L'agent ne reçoit aucune règle : il évalue, pèse et choisit comme avant. Le monde honore seulement
la marche qu'il a demandée, jusqu'où il le peut.

| Fichier | Changement |
| :-- | :-- |
| `prism/Prism.Core/Navigation/Pathfinding.cs` | `FindNearestReachable` : Dijkstra borné sur la composante, meilleure case par distance de Chebyshev puis ordre canonique |
| `prism/Prism.Core/World/AgentLifecycleSystem.cs` | `StartMoveOrder` : second essai au budget du monde, puis repli sur la case la plus proche |
| `prism/Prism.Core.Tests/MoveOrderTests.cs` | le test de cible inatteignable attend désormais l'ordre vers la case la plus proche ; `agent_not_found` et `target_out_of_bounds` restent refusés |
| `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs` | trois empreintes du bot `random` ré-épinglées (anciennes valeurs citées en commentaire) |
| `docs/prism/API_CONTRACTS.md` | le paragraphe d'`Aller` dit la règle ; aucun code d'erreur ne disparaît du contrat |
| `prism/component.json`, `prism/viewer.component.json` | 2.0.0-preview.1 → **2.0.0-preview.2** |
| version SYNE (5 fichiers) | engineVersion 0.28.1 → **0.29.0** (le comportement du run couplé change) |

Le contrat ne bouge pas de forme : mêmes commandes, mêmes champs, mêmes codes d'échec. Ce qui change
est la valeur de `target` dans l'accusé de réception d'un `Aller` dont la cible était hors
composante : elle porte la case retenue.

`PathDiagnostics` reste inerte sans `PRISM_DEBUG_PATH=1`.

## 2. Graine 23 : avant et après, deux passes

| Mesure | REV-85 (`d89a`, 312 refus) | REV-86 `d90a` | REV-86 `d90b` |
| :-- | --: | --: | --: |
| `path_budget_exceeded` | 312 | **0** | **0** |
| `target_out_of_bounds` | 0 | 0 | 0 |
| Repas | 325 | **381** | 381 |
| `Drink` (somme des tranches) | 2 133 | **2 716** | 2 716 |
| Marches `stepCount = 0` | 0 | 0 | 0 |
| Empreinte | `d1abf98f25ea3393` | `3d94c3aaad1cd71c` | `3d94c3aaad1cd71c` |
| Agents à 100 de faim et de soif | 1, 2, 5, 9 | **1, 5, 9** | **1, 5, 9** |

### Par tranche (`d90a`)

| Tranche | `Drink` | Repas | Faim min | Soif min | `path_budget_exceeded` | marches `stepCount=0` |
| :-- | --: | --: | --: | --: | --: | --: |
| 0–249 | 96 | 46 | 0,0 | 0,0 | 0 | 0 |
| 250–499 | 377 | 69 | 20,0 | 17,9 | 0 | 0 |
| 500–749 | 512 | 65 | 20,0 | 20,0 | 0 | 0 |
| 750–999 | 551 | 46 | 24,0 | 20,0 | 0 | 0 |
| 1 000–1 249 | 279 | 32 | 29,0 | 36,0 | 0 | 0 |
| 1 250–1 499 | 305 | 44 | 27,5 | 30,8 | 0 | 0 |
| 1 500–1 749 | 361 | 44 | 27,5 | 29,1 | 0 | 0 |
| 1 750–1 999 | 235 | 35 | 34,0 | 42,5 | 0 | 0 |

### Par agent (`d90a`)

| Agent | Faim min | Soif min | Repas | Marches | `path_budget_exceeded` |
| :-- | --: | --: | --: | --: | --: |
| 1 | 100,0 | 100,0 | 0 | 22 | 0 |
| 2 | 100,0 | 35,3 | 41 | 191 | 0 |
| 3 | 20,0 | 17,9 | 53 | 106 | 0 |
| 4 | 33,0 | 33,4 | 32 | 39 | 0 |
| 5 | 100,0 | 100,0 | 0 | 20 | 0 |
| 6 | 27,0 | 29,0 | 43 | 41 | 0 |
| 7 | 27,5 | 29,1 | 55 | 62 | 0 |
| 8 | 26,0 | 33,4 | 52 | 36 | 0 |
| 9 | 100,0 | 100,0 | 0 | 14 | 0 |
| 10 | 29,0 | 31,4 | 57 | 59 | 0 |
| 11 | 44,5 | 41,7 | 35 | 37 | 0 |
| 12 | 38,0 | 100,0 | 13 | 29 | 0 |

**Gain démontré** : les 312 refus disparaissent, les repas montent de 17 %, `Drink` de 27 %, et
l'agent 2 passe de 24 à 191 marches puis se nourrit 41 fois au lieu de 2. Les empreintes dorées ont
été ré-épinglées **après** cette mesure, pas avant.

**La survie n'est pas tenue.** Les agents 1, 5 et 9 restent à 100 de faim et de soif, avec 14 à 22
marches seulement : ils bougent maintenant (la marche est honorée) mais ne trouvent pas de quoi
manger ni boire. L'agent 12 reste à 100 de soif.

## 3. Graine 31

Passe `d90c` : `syne_exit=0`, empreinte `10a27b644221deff`, **0** refus `path_budget_exceeded`,
**324** repas, **0** marche nulle. La seconde passe `d90d` tournait encore à la clôture du tour :
c'est le seul élément qui manque pour la paire identique.

| Agent | Faim min | Soif min | Repas | Marches | `path_budget_exceeded` |
| :-- | --: | --: | --: | --: | --: |
| 1 | 100,0 | 100,0 | 0 | 26 | 0 |
| 2 | 70,0 | 70,0 | 5 | 40 | 0 |
| 3 | 20,0 | 25,4 | 64 | 52 | 0 |
| 4 | 100,0 | 100,0 | 0 | 20 | 0 |
| 5 | 22,5 | 25,0 | 20 | 28 | 0 |
| 6 | 55,0 | 70,0 | 9 | 16 | 0 |
| 7 | 26,5 | 27,5 | 66 | 71 | 0 |
| 8 | 29,5 | 29,7 | 35 | 33 | 0 |
| 9 | 35,0 | 39,4 | 19 | 36 | 0 |
| 10 | 20,0 | 20,1 | 47 | 44 | 0 |
| 11 | 20,0 | 20,6 | 39 | 41 | 0 |
| 12 | 52,5 | 36,0 | 20 | 30 | 0 |

Comme sur la 23 : plus aucun refus de budget, et deux agents (1 et 4) restent à 100 de faim et de
soif sans jamais manger.

## 4. L'arrêt de l'hôte pendant `prepare` (REV-84)

Vérifié : aucun plantage écrit, aucune entrée d'erreur applicative, `host.log` s'arrête au milieu
d'une requête, la connexion est fermée côté hôte. Rien n'établit la cause (mémoire, arrêt du
lanceur, port). La relance automatique du banc reste en place ; les six passes de REV-85 et REV-86
depuis n'ont plus connu cet arrêt. Je laisse donc la mitigation, sans conclure.

## 5. Ce qui demande une décision de Donovan

- **Ré-épinglage des trois empreintes dorées** du bot `random` (graines 1, 2, 3). Le gain est mesuré
  (refus 312 → 0, repas +56), mais c'est son domaine : les anciennes valeurs sont citées à côté des
  nouvelles.
- **La survie reste non tenue** après le correctif : agents 1, 5, 9 et 12 à 100. La prochaine
  question n'est plus le chemin, c'est ce que ces agents perçoivent autour d'eux — une composante
  de 6 000 cases sans eau ni nourriture à portée.
- Le second essai au budget du monde, exécuté à chaque `Aller` refusé, coûte une recherche dans la
  composante. Il n'apparaît qu'en cas d'échec, donc son coût de tick reste marginal — mais il
  faudra le mesurer si un run à 1 000 agents le déclenche souvent.

## 6. Réversibilité

Retirer le repli rend le refus `path_not_found` ; retirer le second essai rend le budget
proportionnel sec. Les deux tiennent sur trois points d'appel et n'ajoutent aucune règle d'agent.
