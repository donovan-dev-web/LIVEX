# REV-90 — Pourquoi ces agents ne boivent jamais

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · `engineVersion` 0.29.1 (inchangé :
aucun code touché). Mesure seule.

**Ce que la trace dit, en deux phrases.** Sur la graine 23, les agents 1, 5 et 9 **ne demandent
jamais** `Consommer` (0 commande) : ils planifient bien `SeekWater → Drink`, mais l'eau la plus
proche est **hors de leur composante** (case atteignable à 9 et 11 cases de l'eau, REV-88/89), donc
la marche n'aboutit jamais et le second pas du plan ne s'ouvre pas. Sur la graine 31, les agents 1 et
4 **demandent** au contraire `Consommer` (1 et 3 commandes) et PRISM les refuse avec
`not_adjacent` : SYNE croit être « à portée » à 2 blocs (`InteractionRadius = 2.0`), PRISM n'accepte
que le cube 3×3×3 autour des pieds.

**Les deux hypothèses sont donc vraies, sur deux graines différentes** — et aucune des deux n'est
une boucle figée : tous les agents décident à chaque tick.

---

## 1. Où la mesure est prise

Trois traces, toutes sur des runs de REV-89 (état inchangé, `engineVersion` 0.29.1) :

| Run | Graine | `stateChecksum` | Rôle |
| :-- | :--: | :-- | :-- |
| d93a | 23 | `3d94c3aaad1cd71c` | agents 1, 5, 9, 12 |
| d93c | 31 | `10a27b644221deff` | agents 1, 4 |
| d94a | 7 | voir §5 | témoin, agent qui boit |

Source des faits : `stream.jsonl.gz` (un `decision_made` par agent et par tick, avec utilité, cible,
âge et confiance de la cible, concurrents rejetés, plan) et `prism-read.jsonl.gz` (les accusés
`action_started` / `action_completed` / `action_failed` par commande). Aucun instrument ajouté :
les deux flux existaient déjà.

## 2. Graine 23 — ils ne demandent pas

### 2.1 Décisions, toutes catégories (2 000 ticks)

| Agent | Décisions au total | `SeekWater` | `Drink` | `Eat` | Autres |
| :-- | --: | --: | --: | --: | :-- |
| **1** | 2 000 | **1 919** | **0** | 0 | Produce 63, Idle 9, Socialize 6, SeekFood 3 |
| **5** | 1 999 | **1 915** | **0** | 0 | Produce 67, Socialize 12, Idle 5 |
| **9** | 1 999 | **842** | **0** | 0 | Socialize 1 085, Produce 71, Idle 1 |
| **12** | 1 999 | 1 572 | 138 | 153 | SeekFood 63, Produce 44, SecureFood 10, Take 10, Idle 9 |
| 2 (témoin) | 2 000 | 280 | **434** | 0 | SeekFood 1 088, Socialize 114, Produce 64, Idle 20 |
| 6 (témoin) | 1 999 | 430 | **387** | 817 | Explore 169, SeekFood 118, Produce 64, SecureFood 10, Idle 4 |

La boucle n'est pas figée : chaque agent décide **une fois par tick** — 2 000 décisions en
2 000 ticks. Ce qui est figé, c'est le choix : 96 % des décisions de l'agent 1 et 5 sont
`SeekWater`, 42 % pour l'agent 9.

### 2.2 Commandes et accusés

| Agent | `Aller` ok | `Aller` `path_not_found` | Commandes `Consommer` | Accusés `Consommer` |
| :-- | --: | --: | --: | :-- |
| **1** | 62 | **13** | **0** | aucun |
| **5** | 53 | **17** | **0** | aucun |
| **9** | 27 | **8** | **0** | aucun |
| **12** | 81 | 11 | 19 | `ok` 13, `not_adjacent` 6 |
| 2 | 569 | 1 | 45 | `ok` 41, `not_adjacent` 4 |
| 6 | 119 | 0 | 53 | `ok` 43, `not_adjacent` 10 |

`source_not_found` n'apparaît jamais pour une consommation : ce code ne concerne que
`ObtenirObjet`. Aucun autre code n'apparaît.

### 2.3 Ce que SYNE croyait, et ce qu'il planifiait

L'agent 1 décide, au tick 72 : `SeekWater`, cible `resource-water-50`, **type `node`**, âge 54,
confiance 0,9484, utilité 40,43, plan à **deux pas** :

```
[SeekWater (current, node:resource-water-50), Drink (pending, node:resource-water-50)]
```

Le premier pas s'exécute (un `Aller` vers le nœud), le second ne s'ouvre jamais. Au tick 1033, même
thirst 100, même plan, cible `resource-water-100` (âge 447, confiance 0,0114) ; utilité 72,36. Au
tick 1992, cible `resource-water-100` (âge 11, confiance 0,49), utilité 85,11.

À l'instant où la soif est haute (tick 250), les quatre agents sont à `faim 100, soif 100`,
intention `SeekWater`, action `Idle`. Leurs croyances sont des **nœuds d'eau perçus**, encore
confiants à 0,35–0,39 après décroissance, par exemple pour l'agent 1 :

```
node-resource-water-100  state  18.50,17.50,1  confiance 0,388
node-resource-water-35   state  16.50,13.50,1  confiance 0,351
```

Soit 662 croyances pour l'agent 1, 1 079 pour l'agent 5, 1 851 pour l'agent 9 — aucun d'eux n'est à
court d'information : ils connaissent l'eau, à 10 à 12 cases.

### 2.4 Pourquoi `Consommer` n'est jamais calculé

`DesireFactory.ResolveTerminal` ne transforme `SeekWater` en `Drink` que si la connaissance dit
`AtWaterSource` (`DesireFactory.cs`, `bool atSource = food ? known.AtFoodSource : known.AtWaterSource;`).
`KnowledgeBuilder.Build` pose `atWater = distance <= interactionRadius && amount > 0`
(`Knowledge.Build.cs`), la distance étant celle du **point** du nœud. Et la confiance épistémique d'un
`Drink` vaut `AtWaterSource ? 1.0 : null` (`Knowledge.cs`).

Conséquence mesurée : **il n'y a pas d'utilité de `Consommer` à comparer**. Le candidat n'existe pas.
Ce qui le fait perdre n'est pas un terme de la formule, c'est la porte d'entrée : `AtWaterSource`
reste faux, parce que la case atteignable la plus proche de l'eau est à **9 cases** (agent 1), **11
cases** (agent 5), **9 cases** (agent 9) — REV-88, refait sur d93a :

| Agent | Eau la plus proche | Case atteignable | Écart | Adjacente ? |
| :-- | :-- | :-- | --: | :--: |
| 1 | (16,14) | (7,5) | 9 | non |
| 5 | (16,78) | (5,67) | 11 | non |
| 9 | (14,208) | (5,199) | 9 | non |
| 12 | (241,207) | (250,198) | 9 | non |
| 2 | (14,48) | (13,47) | 1 | **oui** |
| 3 | (107,72) | (106,71) | 1 | **oui** |
| 6 | (48,114) | (47,114) | 1 | **oui** |
| 8 | (111,145) | (110,145) | 1 | **oui** |

**La ligne qui tranche** : les quatre agents qui n'ont pas de case atteignable adjacente à l'eau
(écart 9, 11, 9, 9) sont exactement les quatre qui restent à 100 de soif ; les huit dont la berge
atteignable est adjacente (écart 1) boivent. Ce n'est pas la croyance qui manque, ni la décision :
c'est le contact avec l'eau qui est hors de la composante.

Les 13 `path_not_found` de l'agent 1 sont la trace de cette impasse : la loi de la berge (REV-89)
pose l'agent sur la case atteignable la plus proche, mais cette case n'est pas adjacente à l'eau ; la
marche suivante vers le même nœud repart de cette case, la résolution rend la même case et l'hôte
refuse l'ordre (départ = arrivée).

## 3. Graine 31 — ils demandent, et sont refusés

| Agent | Décisions au total | `SeekWater` | `Drink` | Commandes `Consommer` | Accusés |
| :-- | --: | --: | --: | --: | :-- |
| **1** | 2 000 | 1 218 | **28** | **1** | `not_adjacent` 1, **aucun `ok`** |
| **4** | 1 999 | 215 | **80** | **3** | `not_adjacent` 3, **aucun `ok`** |
| 3 (témoin) | 2 000 | 550 | 494 | 100 | `ok` 77, `not_adjacent` 23 |

L'agent 1 décide `Drink` au tick 72 avec un plan à **un seul pas** — le plan saute la marche, preuve
qu'il se croit sur place :

```
{"tick":72,"act":"Drink","u":47.93,"target":"resource-water-1","type":"node","age":72,"conf":0.9314,
 "plan":[{"kind":"Drink","label":"node:resource-water-1","state":"current"}],
 "cause":"hunger=36,thirst=50,4,fatigue=21,6"}
```

Et PRISM répond `not_adjacent`. Au tick 99, même chose, utilité 69,48. À l'instant du tick 250, les
deux agents sont encore `faim 100, soif 100`, intention `SeekWater`.

**La cause est un écart de définition de « à portée »** :

- SYNE : `atWater = self.DistanceTo(node) <= InteractionRadius`, et `InteractionRadius = 2.0`
  (`ResourceSettings.cs:44`) — distance euclidienne à un **point**, 2 blocs.
- PRISM : `DrinkFromSource` accepte un bloc buvable dans le **cube 3×3×3** autour des pieds
  (`BlockActionSystem.IsAdjacent`, Chebyshev ≤ 1, écart de niveau ≤ 1).

Un bloc à 1,5–2,0 blocs du point du nœud satisfait SYNE et échoue chez PRISM. C'est ce que disent
les 1 et 3 `not_adjacent` — et **0** `ok`.

## 4. Comparaison des deux graines

| | Graine 23 | Graine 31 |
| :-- | :-- | :-- |
| Décisions `Drink` des agents sans soif tenue | **0** | **28 et 80** |
| Commandes `Consommer` | **0** | 1 et 3 |
| Accusés | aucun | `not_adjacent` 1 et 3, aucun `ok` |
| Cause | eau hors composante (écart 9 à 11) | croyance « à portée » à 2 blocs, contrat à 1 |

Les deux graines montrent deux barrières différentes, dans cet ordre : d'abord la **géographie**
(contact hors composante), ensuite le **seuil de portée** (2 blocs contre 1). Corriger la seconde ne
change rien sur la graine 23 : là, l'agent ne peut pas même approcher.

## 5. Témoin graine 7 — même mesure, deux agents, deux résultats

Run d94a, graine 7, mêmes conditions de mesure.

| Agent | Décisions au total | `SeekWater` | `Drink` | Commandes `Consommer` | Accusés | État au tick 250 |
| :-- | --: | --: | --: | --: | :-- | :-- |
| **1** | 1 999 | **1 899** | **0** | **0** | aucun | faim **100**, soif **100**, intention `SeekWater` |
| **5** | 1 999 | 678 | **51** | 14 | `ok` **13**, `not_adjacent` 1 | faim 65, soif **50,5**, intention `Drink` |
| 2 | 1 999 | 279 | 83 | 32 | `ok` 27, `not_adjacent` 5 | faim 65, soif 100 |

L'écart est net et se lit dans les mêmes colonnes : l'agent 1 de la graine 7 a le profil exact des
agents 1, 5 et 9 de la graine 23 — 1 899 `SeekWater`, zéro `Drink`, zéro `Consommer`, 100 et 100.
L'agent 5 de la même graine, dans le même monde et au même tick, décide 51 fois `Drink`, envoie 14
commandes, en réussit 13, et sa soif est à 50,5.

La différence n'est donc ni le monde, ni la mesure, ni l'envie de boire : c'est la **rencontre** avec
l'eau. Deux agents, une graine, deux régimes — celui qui atteint la berge boit, celui qui ne
l'atteint pas boucle sur `SeekWater` avec une croyance d'eau à 0,35–0,95 de confiance.

À noter, hors périmètre : l'agent 5 de la graine 7 accumule 461 `ObtenirObjet/source_not_found` —
une autre boucle, sur la nourriture, qui mérite sa propre trace.

## 6. Ce qui n'a pas été corrigé, et pourquoi

Rien n'a été touché dans ce tour. Aucun défaut de mécanique pure n'est démontré : la croyance
`AtWaterSource` **est** relue (elle décide du plan et de l'utilité), et la géographie de la graine 23
n'est pas un bug de code. Le désaccord 2,0 contre 1,0 est un **choix de contrat** entre deux
composants, pas une valeur oubliée : le corriger d'un côté ou de l'autre change le comportement, et
la règle du tour interdit d'imposer une règle à SYNE sans décision. C'est la question posée en fin
de rapport.

## 7. Vérifications

- Aucun code modifié : `engineVersion` reste 0.29.1, PRISM 2.0.0-preview.3.
- Suites complètes PRISM et SYNE lancées hors run (port 5180 libre).
- `check_versions.py` et `check_docs.py` à 0.
