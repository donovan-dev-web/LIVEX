# REV-85 — Les cibles de recherche sont inatteignables

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents.
Graine 23, deux passes. Graine 31 : **non jouée** (voir §6).

**Deux passes identiques** : `d89a` et `d89b`, `syne_exit=0` toutes les deux, empreinte
`d1abf98f25ea3393` toutes les deux, port fermé après chacune. Le banc tient désormais un run entier,
deux fois de suite.

**Verdict : la cible n'est pas atteignable, et ce n'est pas le budget.** Sur 33 cibles distinctes
tracées à la graine 23, **0** est atteignable au budget du monde entier, **33** ne le sont pas, et
**33 sur 33** sont des cases où l'on peut se tenir. La recherche explore sa composante entière
(6 000 nœuds) et n'y trouve pas la cible. Élargir le budget ne changerait rien : le budget du monde
entier est déjà 65 536 nœuds, dix fois la composante.

---

## 1. Le banc : ce qui a été corrigé, et ce qui reste

| Défaut | État |
| :-- | :-- |
| `kill $!` ne tue pas le serveur sous Git Bash (le serveur est un enfant du lanceur) : un résidu gardait 5391, l'hôte suivant mourait au `bind`, la sonde répondait via le résidu | corrigé en REV-84 : libération du port avant, vérification que l'écouteur porte le `--work-dir` du run, arrêt par PID de port |
| Deuxième passe de REV-84 : l'hôte s'est arrêté **pendant** `prepare` (connexion fermée, aucune exception écrite dans `host.log`, aucune entrée de plantage) | **cause non prouvée** ; mitigation : relance automatique du run (3 essais) et arrêt propre vérifié (`port_apres=000`) |

| Deux passes de la graine 23 | `d89a` et `d89b` : `syne_exit=0`, empreinte `d1abf98f25ea3393` pour les deux, 33 cibles tracées dans les deux, `port_apres=000` |

La trace de diagnostic (voir §2) rend chaque refus coûteux — une recherche au budget du monde par
cible neuve — donc un run dure plus longtemps ; ce n'est pas une panne.

## 2. La trace au refus, et ce qu'elle montre

Ajout de `prism/Prism.Core/Navigation/PathDiagnostics.cs`, **inerte** sans `PRISM_DEBUG_PATH=1` :
au refus `path_budget_exceeded`, elle rejoue la même recherche au budget du monde (`Width × Height`)
et écrit une ligne CSV :

`agent, startX, startY, targetX, targetY, distance, budget, expanded, fullStatus, fullExpanded, fullPathLength, targetFeetZ`

- `budget` : ce que la recherche refusée avait le droit de développer (`1024 + 256 × distance`) ;
- `expanded` : ce qu'elle a effectivement développé ;
- `fullStatus` / `fullExpanded` : l'issue au budget du monde, et le nombre de nœuds qu'elle a
  réellement fallu ;
- `targetFeetZ` : `-1` si la cible n'est pas une case où l'on peut se tenir.

### Graine 23, passes `d89a` et `d89b` (empreinte `d1abf98f25ea3393`, identique)

| Résultat | Valeur |
| :-- | --: |
| Refus `path_budget_exceeded` sur le run | 312 |
| Cibles distinctes tracées (agent + cible) | 33 (33 aussi dans `d89b`) |
| Cibles **atteignables** au budget du monde | **0** |
| Cibles **inatteignables** | **33** |
| Cibles où l'on peut se tenir | **33 / 33** |
| Nœuds développés par la recherche complète | 6 000 (constante) |
| Distance de Chebyshev médiane à la cible | 11 (max 29) |
| Budget médian de la recherche refusée | 3 840 |

| Agent | Refus tracés | Atteignables | Inatteignables | Cible non tenable | Distance méd. | Budget méd. |
| :-- | --: | --: | --: | --: | --: | --: |
| 1 | 7 | 0 | 7 | 0 | 12 | 4 096 |
| 2 | 5 | 0 | 5 | 0 | 6 | 2 560 |
| 5 | 4 | 0 | 4 | 0 | 11 | 3 840 |
| 9 | 4 | 0 | 4 | 0 | 11 | 3 840 |
| 10 | 1 | 0 | 1 | 0 | 29 | 8 448 |
| 11 | 1 | 0 | 1 | 0 | 7 | 2 816 |
| 12 | 11 | 0 | 11 | 0 | 11 | 3 840 |

Les 312 refus portent sur 33 cibles distinctes : **la même cible est redemandée environ dix fois**,
une commande neuve à chaque décision (toutes les 30 décisions). Ce n'est pas un rejeu de cache, c'est
la même intention qui revient.

### Ce que le chiffre tranche

La recherche refusée développe **exactement** son budget (3 840 pour 3 840). La recherche au budget
du monde s'arrête au bout de **6 000** nœuds, avec `NotFound` : elle a épuisé tout ce qui est
atteignable depuis la case de départ, et la cible n'y est pas. Autrement dit, la composante connexe
de l'agent fait 6 000 cases (9 % du monde de 65 536) et la cible est **hors de cette composante**.

- Ce n'est pas « le plafond est court » : 6 000 < 65 536, le budget du monde ne manquait pas.
- Ce n'est pas « la cible est dans un mur ou dans l'eau » : 33 cibles sur 33 sont des cases
  praticables (`targetFeetZ` valide).
- C'est « la cible est de l'autre côté d'une barrière » : praticable, proche (11 cases en médiane),
  et séparée de l'agent par le relief.

## 3. Nature des cibles, et où elles tombent

Sur les 33 cibles tracées de la graine 23 :

| Où tombe la cible | Nombre |
| :-- | --: |
| Dans un bloc solide | 0 |
| Dans l'eau (case non praticable) | 0 |
| Praticable et atteignable | 0 |
| **Praticable mais hors de la composante de l'agent** | **33** |

La cible de recherche est un point à huit cases dans une direction tirée (`SearchDestination`, pas
d'angle tiré du PRNG). Le défaut n'est donc pas la direction : c'est que le monde pose ce point
**de l'autre côté du relief** sans le dire. L'agent demande une marche vers une case qu'il ne peut
pas joindre, indéfiniment, et meurt de faim sur place.

## 4. Correctif : aucun dans ce tour

La règle de méthode de ce tour est explicite : aucune modification de comportement ne s'épingle sans
preuve de gain. La mesure donne la **cause** (composante séparée), pas encore le **gain** d'un
correctif : celui-ci demande sa propre paire de passes, et le temps du tour s'est consommé dans la
trace (quatre tentatives de lancement perdues, dont deux arrêts de chaîne par mon propre outil de
nettoyage).

Le correctif est pourtant simple et il est une **loi du monde**, pas une consigne donnée à l'agent :

> Quand une commande `Aller` vise une case **hors de la composante** de l'agent, le monde ne peut
> pas l'honorer. Il doit alors offrir une cible praticable de la même composante — la plus proche de
> la cible demandée — au lieu de refuser indéfiniment.

Deux façons de l'implémenter, à trancher sur mesure :

1. `StartMoveOrder` : si A* rend `NotFound` alors que la recherche au budget du monde a épuisé sa
   composante, prendre le nœud exploré le plus proche de la cible (ordre canonique pour les
   égalités) et poser la marche là. Déterministe, aucun nœud supplémentaire si la recherche
   complète est déjà faite.
2. Poser le point de recherche sur une case **praticable et joignable** : cela demande à SYNE une
   connaissance du relief qu'il n'a pas (il ne connaît que la perception), donc c'est la voie 1 qui
   respecte la séparation PRISM/SYNE.

## 5. Effet du correctif de bord de REV-84, remesuré

Graine 23, passe `d89a` :

| Mesure | REV-83 (`a4c293faf80aaf8f`) | REV-85 (`d1abf98f25ea3393`) |
| :-- | --: | --: |
| `target_out_of_bounds` | 35 (agent 12) | **0** |
| Repas | 318 | 325 |
| `Drink` | 2 133 | 2 133 |
| Faim minimale par tranche | 20 / 20 / 24 / 29 / 27,5 / 27,5 / 34 | 20 / 20 / 24 / 29 / 27,5 / 27,5 / 34 |
| Soif minimale par tranche | 17,9–38,9 | 17,9–38,9 |
| `path_budget_exceeded` | 287 | 312 |
| Marches `stepCount = 0` | 0 | **0** |

Le correctif de bord tient : plus aucun refus `target_out_of_bounds`. Il ne déplace pas les repas ni
les besoins ; les refus de budget montent un peu (287 → 312) parce que l'agent 12 demande désormais
une marche praticable au lieu d'une case hors du monde.

| Tranche | `Drink` | Repas | Faim min | Soif min | `path_budget_exceeded` | marches `stepCount=0` |
| :-- | --: | --: | --: | --: | --: | --: |
| 0–249 | 94 | 46 | 0,0 | 0,0 | 38 | 0 |
| 250–499 | 315 | 63 | 20,0 | 17,9 | 45 | 0 |
| 500–749 | 326 | 65 | 20,0 | 20,0 | 44 | 0 |
| 750–999 | 372 | 40 | 24,0 | 20,0 | 33 | 0 |
| 1 000–1 249 | 120 | 20 | 29,0 | 36,0 | 38 | 0 |
| 1 250–1 499 | 185 | 19 | 27,5 | 35,1 | 33 | 0 |
| 1 500–1 749 | 361 | 31 | 27,5 | 29,1 | 40 | 0 |
| 1 750–1 999 | 360 | 41 | 34,0 | 38,9 | 41 | 0 |

| Agent | Faim min | Soif min | Repas | Marches | `path_budget_exceeded` |
| :-- | --: | --: | --: | --: | --: |
| 1 | 100,0 | 100,0 | 0 | 2 | 70 |
| 2 | 100,0 | 100,0 | 2 | 24 | 63 |
| 5 | 100,0 | 100,0 | 0 | 1 | 69 |
| 9 | 100,0 | 100,0 | 0 | 0 | 22 |
| 12 | 39,0 | 100,0 | 13 | 10 | 68 |

**La survie n'est pas tenue** : agents 1, 2, 5 et 9 à 100 de faim et de soif, agent 12 à 100 de soif.

## 6. Graine 31

Non jouée : la chaîne était prête (`d89c`, `d89d`) et le temps du tour s'est épuisé avant elle.
Les quatre passes prévues (23 ×2, 31 ×2) n'ont pas tenu ; la 23 a été jouée deux fois, identiques.

## 7. Réversibilité

`PathDiagnostics` est inerte sans `PRISM_DEBUG_PATH=1` : le retirer ne change rien au monde. Le
correctif de bord de REV-84 est déjà réversible par ses deux `Math.Clamp`. Aucun comportement
d'agent n'a été modifié dans ce tour.
