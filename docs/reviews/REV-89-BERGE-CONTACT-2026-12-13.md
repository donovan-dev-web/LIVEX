# REV-89 — La berge est un contact

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · `engineVersion` 0.29.0 → **0.29.1**,
PRISM **2.0.0-preview.3**.

Décision de Donovan appliquée : **la berge est un contact**. Un agent qui vise une case d'eau qu'il
ne peut pas atteindre pose sa démarche sur une case **adjacente** atteignable à cette eau, et boit
depuis ce contact. C'est une loi du monde, pas une règle de comportement : on ouvre un accès, on ne
décide rien à la place de l'agent. La perception d'une eau non atteignable n'est pas censurée.

**Ce que la loi change, en une phrase** : dans le repli de `Aller`, l'hôte cherche d'abord une case
**adjacente** à la cible demandée (cube 3×3×3, écart de niveau ≤ 1) où l'on peut se tenir et qui soit
atteignable ; il y pose la démarche et l'ordre publié porte cette case. À défaut seulement, il retient
la case atteignable la plus proche de la cible, comme en REV-86.

**Ce que la loi ne change pas, en une phrase** : **aucun chiffre du run couplé SYNE**. Les deux
graines donnent exactement les empreintes de REV-86 et REV-87.

---

## 1. La loi dans PRISM

`AgentLifecycleSystem.TryResolveApproach` remplace l'appel direct à `FindNearestReachable` dans le
repli du budget du monde. L'ordre des essais :

1. les huit cases voisines de la cible, puis la cible à un niveau de pieds en dessous ou au-dessus,
   dans l'ordre canonique (y puis x) ; la première case où `CanStandAt` passe et où `FindPath` au
   budget rend `Found` est retenue ;
2. sinon `FindNearestReachable` (REV-86), inchangé.

Aucun changement de contrat n'a été nécessaire. `DrinkFromSource` accepte déjà un bloc buvable dans
le cube 3×3×3 autour des pieds (`BlockActionSystem.IsAdjacent`) : un agent posé sur la berge boit
depuis ce contact sans nouvelle commande et sans nouveau champ. L'accusé de `Aller` porte la case
retenue, comme avant.

Le commentaire de `docs/prism/API_CONTRACTS.md` sur `Aller` dit maintenant cette règle. Rien d'autre
du contrat ne bouge.

## 2. Deux passes par graine

| Graine | Passe | `syne_exit` | `stateChecksum` | Repas | `Drink` | Refus de budget | `target_out_of_bounds` | Marches `stepCount=0` |
| :-- | :-- | :--: | :-- | --: | --: | --: | --: | --: |
| 23 | d93a | 0 | `3d94c3aaad1cd71c` | 381 | 2 716 | 0 | 0 | 0 |
| 23 | d93b | 0 | `3d94c3aaad1cd71c` | 381 | 2 716 | 0 | 0 | 0 |
| 31 | d93c | 0 | `10a27b644221deff` | 324 | 2 900 | 0 | 0 | 0 |
| 31 | d93d | 0 | `10a27b644221deff` | 324 | 2 900 | 0 | 0 | 0 |

**Paire identique exigée : tenue sur les deux graines.** Les empreintes sont **les mêmes que REV-86
(23) et REV-87 (31)** : la loi n'a pas déplacé un seul tick du run couplé.

Comparaison avec REV-87, chiffre pour chiffre : 23 → 381 repas et 2 716 `Drink` (REV-87 : 381 et
2 716) ; 31 → 324 repas et 2 900 `Drink` (REV-87 : 324 et 2 900). Le relevé `Drink` par tranche est
identique, tranche par tranche :
96 / 377 / 512 / 551 / 279 / 235 (0–249, 250–499, 500–749, 750–999, 1 000–1 249, 1 250–1 499), puis
les tranches hautes de REV-87, sans écart.

### Pourquoi aucun écart : la loi n'est pas exercée par SYNE

La sonde de REV-88 montre que SYNE ne demande jamais une marche vers une case d'eau : il demande la
consommation sur un bloc déjà adjacent, ou une marche vers une case de berge. Le repli de composante
ne s'ouvre donc pas pour l'eau dans ce couplage. La loi est un accès **offert** qui reste inutilisé
par le client actuel — c'est cohérent avec une loi du monde : elle ne force personne.

Les empreintes dorées `random` des bots **changent** (seeds 1 et 3), parce que les bots, eux, visent
des cases inatteignables : seed 1 `21b9c067b923a507` → `59a11edb13888ffb`, seed 3
`8446494395c40b8a` → `d00749ea97f9a04b`. Seed 2 ne bouge pas. Anciennes valeurs citées en
commentaire dans le test, comme le veut la méthode.

## 3. La soif est-elle tenue ?

**Non, sur la graine 23 ni sur la graine 31 — et la loi ne change rien à cela.**

| Graine | Agent | Faim min | Soif min | Repas | Marches |
| :-- | :-- | --: | --: | --: | --: |
| 23 | **1** | **100.0** | **100.0** | 0 | 22 |
| 23 | 2 | 100.0 | 35.3 | 41 | 191 |
| 23 | 3 | 20.0 | 17.9 | 53 | 106 |
| 23 | 4 | 33.0 | 33.4 | 32 | 39 |
| 23 | **5** | **100.0** | **100.0** | 0 | 20 |
| 23 | 6 | 27.0 | 29.0 | 43 | 41 |
| 23 | 7 | 27.5 | 29.1 | 55 | 62 |
| 23 | 8 | 26.0 | 33.4 | 52 | 36 |
| 23 | **9** | **100.0** | **100.0** | 0 | 14 |
| 23 | 10 | 29.0 | 31.4 | 57 | 59 |
| 23 | 11 | 44.5 | 41.7 | 35 | 37 |
| 23 | **12** | 38.0 | **100.0** | 13 | 29 |
| 31 | **1** | **100.0** | **100.0** | 0 | 26 |
| 31 | 2 | 70.0 | 70.0 | 5 | 40 |
| 31 | 3 | 20.0 | 25.4 | 64 | 52 |
| 31 | **4** | **100.0** | **100.0** | 0 | 20 |
| 31 | 5 | 22.5 | 25.0 | 20 | 28 |
| 31 | 6 | 55.0 | 70.0 | 9 | 16 |
| 31 | 7 | 26.5 | 27.5 | 66 | 71 |
| 31 | 8 | 29.5 | 29.7 | 35 | 33 |
| 31 | 9 | 35.0 | 39.4 | 19 | 36 |
| 31 | 10 | 20.0 | 20.1 | 47 | 44 |
| 31 | 11 | 20.0 | 20.6 | 39 | 41 |
| 31 | 12 | 52.5 | 36.0 | 20 | 30 |

Quatre agents restent à 100 des deux jauges sur la 23 (1, 5, 9, 12 — 12 à 100 de soif seulement),
deux sur la 31 (1 et 4). Ces agents ne boivent **jamais** : ils ne font aucune consommation de source,
et la berge est pourtant à 1–2 cases (REV-88). La soif n'est donc pas tenue par la géographie mais par
ce que ces agents font : ils bouclent sur des marches sans jamais demander la consommation sur le bloc
d'eau voisin. La loi de la berge leur ouvre la démarche ; elle ne leur ouvre pas la commande.

## 4. Relevé de la nourriture par composante (tick 250, sans correction)

Pour chaque agent, la pile de nourriture au sol la plus proche, et si sa composante la contient.

| Graine | Agents sans **aucune** nourriture atteignable | Distance de la pile la plus proche | Nœuds de composante |
| :-- | :-- | --: | --: |
| 23 | **1, 5, 9, 12** | 36 à 45 | 6 000 (budget épuisé) |
| 31 | **aucun** (12/12 atteignables) | 1 à 43 | 1 à 1 182 |
| 7 | **1, 5** | 30 et 15 | 6 000 ; **56 145** |

Lecture :

- La poche sans nourriture n'est pas un accident d'une graine : elle revient sur la 23 (4 agents) et
  sur la 7 (2 agents), dont l'agent 5 les deux fois. Elle est absente de la 31.
- Elle n'est pas toujours une petite poche fermée : sur la 7, l'agent 5 explore 56 145 nœuds — une
  composante large — et n'y trouve **aucune** pile mangeable. Ce n'est donc pas seulement le relief
  qui coupe : la génération peut poser une grande région sans une seule pile.
- Corrélation avec la faim : les quatre agents sans nourriture de la 23 sont exactement ceux qui
  restent à 100 de faim ; sur la 7, 1 et 5 sont aussi les agents qui ne mangent pas.

**Piste écrite, non corrigée** : la génération pourrait garantir au moins une pile mangeable par
composante connexe peuplée, ou vérifier après génération qu'aucune composante habitée n'est sans
nourriture. C'est un sujet de génération, pas de navigation ; il demande sa propre revue.

## 5. Vérifications

- Build PRISM : 0 avertissement, 0 erreur.
- Suites PRISM : Architecture 9, Contracts 25, Core 273, Viewer 104, Content 66, Host 99, Bots 9.
  Suites SYNE : Simulation.Console 248, Simulation.Core 633. Toutes vertes.
- Empreintes dorées des bots ré-épinglées (seeds 1 et 3), anciennes valeurs citées en commentaire.
- `check_versions.py` et `check_docs.py` à 0.
- Les suites ont été lancées hors run (port 5180 libre).

## 6. Ce qui reste

1. **Les agents qui ne boivent jamais**, 1, 5, 9 et 12 sur la 23, 1 et 4 sur la 31 : la berge est à
   portée et ils ne demandent pas la consommation. Prochaine mesure : la trace des commandes `Consommer`
   de ces agents, pour voir s'ils la demandent et se la voient refuser, ou s'ils ne la demandent pas.
2. **La nourriture par composante** : garantir une pile mangeable par composante peuplée.
3. La loi de la berge reste à exercer par un client : aucun run couplé actuel ne vise une case d'eau.
