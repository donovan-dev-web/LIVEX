# REV-91 — Portée de consommation : ramener SYNE au contact du monde

- **Date** : 13 décembre 2026
- **Branche** : `review/projet-v2` (dépôt `D:\LIVEX`)
- **Décision appliquée** : A (Donovan) — PRISM ne bouge pas, c'est SYNE qui s'aligne sur la règle du monde.
- **Version** : `engineVersion` 0.29.1 → **0.29.2**.
- **PRISM** : aucun changement de code, de contrat ni de réglage.

## 1. Le défaut, tel qu'il était

`KnowledgeBuilder` décidait « je suis au contact d'une source » avec `distance(self, node) <= InteractionRadius`
(`InteractionRadius = 2.0`, distance euclidienne). Le monde, lui, n'accepte `Consommer` que dans le cube
3×3×3 autour des pieds (`BlockActionSystem.IsAdjacent`, Chebyshev ≤ 1, `|dz| <= 1`). Deux définitions
différentes du même mot : SYNE se croyait au contact là où PRISM refusait (`not_adjacent`), et la marche
visait un point qui n'était pas la case où l'on se tient.

Mesuré sur les traces REV-90 (avant) : **208 commandes d'eau refusées `not_adjacent`** sur les trois graines
(52 sur la 23, 86 sur la 31, 70 sur la 7), pour 611 consommations d'eau réussies.

## 2. Ce qui a changé, et rien de plus

Deux endroits, ceux que la décision désignait :

1. **La croyance** (`KnowledgeBuilder.IsAtContact`, `Knowledge.Build`) : le rayon disparaît. L'agent est au
   contact d'un gisement quand il se tient sur la **case de contact** de ce gisement — la rive praticable que
   `PrismResourceSites` retient pour la marche, seule case dont les pieds sont à un niveau du bloc et que le
   cube 3×3×3 accepte. `AtWaterSource` / `AtFoodSource` et le repli mémoire utilisent cette règle.
2. **Le point de contact de la marche** (`PrismResourceSites`) : le point publié d'un gisement est cette case,
   et `Planner`, `ActionExecutor`, `CognitionPipeline` franchissent une poursuite de gisement au contact.
   Les autres destinations (points de recherche, pairs) gardent `InteractionRadius` : ce n'est pas une portée
   de perception et on n'y touche pas.

Aucun autre changement : pas de perception, pas de `Consommer` côté PRISM, pas de génération, pas de contrat.

### Pourquoi la case, et pas le cube projeté

Une première implémentation a suivi la lettre du cube : point publié = bloc source, croyance = Chebyshev ≤ 1
dans le plan (la projection horizontale du cube). Elle a été mesurée, puis écartée, pour une raison prouvée :

- graine 31, agent 1, refus à `syne:72:1:Consommer` : pieds lus à **(11, 5, z = 57)** ; l'eau adjacente en XY
  est à **(11, 6, z = 26)** — **31 niveaux plus bas** ;
- graine 31, agent 4, refus aux ticks 74/104/134 : pieds à (11,5,57), (6,5,57), (7,5,57) ; même eau à z = 26 ;
- graine 23, agent 12, refus au tick 678 : pieds (250,160) z = 57, eau voisine (249,160,26), |dz| = 31.

La projection horizontale du cube continue donc de mentir dès qu'il y a une falaise : elle croit au contact
depuis le haut du plateau. **La seule case que le monde garantit est la case de contact**, et c'est elle que
la croyance retient. Conséquence assumée : SYNE ne consomme pas depuis les autres cases du cube (il ne les
connaît pas) ; il ne demande jamais une consommation que le monde refusera.

## 3. Le trou de représentation : SYNE ne connaît pas le niveau

**Constat à part entière, non corrigé ici.**

- La `Position` de SYNE est en **2D** (`x`, `y`), alors que PRISM est en 2,5D : les blocs ont un `z`, et
  l'adjacence de consommation est un cube 3×3×3. Le `z` du bloc source et le `z` des pieds existent dans le
  monde, pas dans la cognition.
- Conséquence : **toute croyance de « au contact » qui se projette horizontalement peut mentir**. Ce n'est pas
  un défaut de seuil (2 blocs au lieu de 1) : c'est un défaut de dimension. Sur la 31, les agents 1 et 4
  étaient à 31 niveaux au-dessus de l'eau, horizontalement adjacents, et le monde avait raison de refuser.
- La règle retenue (la case de contact) est la seule que le monde garantit **sans** le niveau : la case est
  choisie par `PrismResourceSites` avec `|feetZ - block.Z| <= 1`, donc y être suffit.
- **Ce trou mérite un constat séparé** (proposé : REV-92, « SYNE est en 2D, PRISM en 2,5D »), pour trois
  raisons : (a) il ne concerne pas que la consommation — toute croyance spatiale (contact, portée, visée,
  distance) peut être fausse verticalement ; (b) il se corrige au niveau du modèle (porter le niveau des
  pieds et des blocs dans l'entité et la croyance), pas par un seuil ; (c) il change le format interne des
  faits (`node` : `x,y` aujourd'hui), donc les souvenirs et les messages — un travail de représentation, pas
  un correctif. **Il n'est pas corrigé ici** : hors périmètre de REV-91.

## 4. Mesure

Protocole : deux passes identiques par graine (23, 31), une passe témoin (7), 2 000 ticks, même binaire que
le run ; empreintes `stateChecksum` comparées ; accusés lus dans les événements PRISM et rattachés à la
décision qui a émis la commande (une commande `Consommer` d'eau vient d'une décision `Drink`, une commande de
nourriture d'une décision `Eat` ; une commande d'eau tombée sur une décision `SeekWater` au tick suivant est
comptée comme eau).

La lecture des trames PRISM (`prism-read`) a été partielle sur plusieurs passes : `timeout, frames=1993` ou
`frames=3990`, gzip terminé en queue. Les mesures ne dépendent pas de ces trames — elles viennent du journal
de décisions de SYNE et du flux d'événements PRISM (`dec.jsonl`, `ev.jsonl`) — mais les positions citées au
§ 2 viennent, elles, du flux complet d'une passe antérieure (d97a) et restent valables.

### Empreintes

| Graine | Avant | Après | Paires |
| :-- | :-- | :-- | :-- |
| 23 | `3d94c3aaad1cd71c` | `815cdc200721b11b` | d98a = d98b |
| 31 | `10a27b644221deff` | `db06b7dacf4d2dbd` | d98c = d98d |
| 7 | `87b72f250099ee34` | `d4f3aa7fecc0c6fd` | d98e (témoin) |

Identité des paires : même empreinte d'état. Les journaux de décisions sont tronqués en queue sur trois
passes (d98a : 12 enregistrements du tick 1999 ; d98c : 1 ; d98d : 8). Sur les enregistrements communs
(23 988 pour la 23, 23 992 pour la 31), **zéro action divergente** : ce sont des fins d'écriture, pas des
divergences de comportement.

### Graine 23 (12 agents)

| Agent | `Drink` av → ap | `SeekFood`+`SecureFood` av → ap | cmd `ObtenirObjet` av → ap | cmd `Consommer` eau av → ap | faim/soif t250 av → ap | faim/soif fin av → ap |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| 1 | 0 → 0 | 3 → 3 | 0 → 0 | 0 (0/0) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |
| 2 | 434 → 107 | 1088 → 327 | 0 → 0 | 45 (41/4) → 10 (10/0) | 100 / 55 → 100 / 55 | 100 / 59 → 100 / 69 |
| 3 | 406 → 213 | 590 → 29 | 7 → 6 | 69 (39/30) → 46 (43/3) | 35 / 55 → 35 / 55 | 100 / 100 → 39 / 58 |
| 4 | 238 → 195 | 228 → 662 | 7 → 123 | 29 (21/8) → 31 (29/2) | 35 / 55 → 35 / 55 | 100 / 100 → 100 / 100 |
| 5 | 0 → 0 | 0 → 0 | 0 → 0 | 0 (0/0) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |
| 6 | 387 → 223 | 128 → 62 | 9 → 11 | 34 (24/10) → 30 (29/1) | 65 / 100 → 65 / 100 | 100 / 100 → 100 / 100 |
| 7 | 272 → 249 | 169 → 585 | 6 → 23 | 29 (28/1) → 27 (26/1) | 35 / 85 → 35 / 85 | 45 / 70 → 38 / 56 |
| 8 | 243 → 339 | 676 → 352 | 13 → 15 | 36 (33/3) → 41 (41/0) | 65 / 55 → 35 / 55 | 37 / 54 → 44 / 55 |
| 9 | 0 → 0 | 0 → 0 | 0 → 0 | 0 (0/0) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |
| 10 | 416 → 134 | 87 → 173 | 7 → 11 | 45 (38/7) → 16 (15/1) | 35 / 55 → 35 / 55 | 100 / 98 → 100 / 100 |
| 11 | 182 → 123 | 312 → 38 | 10 → 11 | 27 (23/4) → 17 (17/0) | 65 / 85 → 65 / 85 | 100 / 100 → 75 / 76 |
| 12 | 138 → 0 | 73 → 29 | 2 → 1 | 6 (0/6) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |

Totaux 23 : `Drink` **2 716 → 1 583**, commandes d'eau **236 → 131**, dont `ok` **184 → 125** et
`not_adjacent` **52 → 6** ; `Consommer` de nourriture 129 → 170 (toutes `ok`) ; `SeekFood`+`SecureFood`
3 354 → 2 260 ; `ObtenirObjet` 61 → 201 ; somme des soifs en fin de run 1 081 → 1 014.

### Graine 31 (12 agents)

| Agent | `Drink` av → ap | `SeekFood`+`SecureFood` av → ap | cmd `ObtenirObjet` av → ap | cmd `Consommer` eau av → ap | faim/soif t250 av → ap | faim/soif fin av → ap |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| 1 | 28 → 0 | 0 → 0 | 0 → 0 | 1 (0/1) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |
| 2 | 43 → 32 | 133 → 117 | 2 → 9 | 5 (4/1) → 7 (7/0) | 100 / 100 → 100 / 85 | 100 / 100 → 100 / 100 |
| 3 | 494 → 239 | 138 → 153 | 14 → 18 | 44 (33/11) → 28 (28/0) | 65 / 75 → 35 / 55 | 54 / 100 → 100 / 100 |
| 4 | 80 → 0 | 2 → 0 | 0 → 0 | 3 (0/3) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |
| 5 | 23 → 50 | 11 → 10 | 2 → 2 | 12 (11/1) → 7 (7/0) | 35 / 25 → 65 / 85 | 100 / 100 → 100 / 100 |
| 6 | 280 → 104 | 28 → 21 | 2 → 6 | 11 (1/10) → 10 (10/0) | 95 / 100 → 65 / 100 | 100 / 100 → 100 / 100 |
| 7 | 465 → 180 | 59 → 12 | 11 → 3 | 45 (37/8) → 21 (21/0) | 65 / 76 → 65 / 65 | 100 / 100 → 100 / 100 |
| 8 | 162 → 62 | 534 → 35 | 242 → 11 | 19 (17/2) → 13 (13/0) | 65 / 76 → 65 / 71 | 74 / 100 → 100 / 77 |
| 9 | 114 → 7 | 23 → 10 | 3 → 2 | 15 (10/5) → 4 (4/0) | 35 / 55 → 65 / 55 | 100 / 100 → 100 / 100 |
| 10 | 579 → 384 | 202 → 140 | 11 → 16 | 48 (29/19) → 40 (40/0) | 35 / 36 → 35 / 55 | 100 / 73 → 31 / 57 |
| 11 | 341 → 183 | 266 → 224 | 120 → 111 | 33 (15/18) → 22 (22/0) | 35 / 100 → 35 / 100 | 52 / 53 → 66 / 80 |
| 12 | 289 → 308 | 281 → 198 | 6 → 31 | 21 (14/7) → 41 (41/0) | 100 / 100 → 65 / 100 | 100 / 100 → 31 / 58 |

Totaux 31 : `Drink` **2 898 → 1 549**, commandes d'eau **257 → 193**, dont `ok` **171 → 193** et
`not_adjacent` **86 → 0** ; `Consommer` de nourriture 151 → 178 ; `SeekFood`+`SecureFood` 1 677 → 920 ;
`ObtenirObjet` 413 → 209 ; somme des soifs en fin de run 1 126 → 1 072.

### Graine 7 (témoin, 12 agents, une passe)

| Agent | `Drink` av → ap | `SeekFood`+`SecureFood` av → ap | cmd `ObtenirObjet` av → ap | cmd `Consommer` eau av → ap | faim/soif t250 av → ap | faim/soif fin av → ap |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| 1 | 0 → 0 | 28 → 28 | 0 → 0 | 0 (0/0) → 0 (0/0) | 100 / 100 → 100 / 100 | 100 / 100 → 100 / 100 |
| 2 | 83 → 2 | 83 → 252 | 11 → 15 | 14 (9/5) → 5 (5/0) | 65 / 100 → 65 / 100 | 70 / 77 → 100 / 100 |
| 3 | 169 → 102 | 127 → 52 | 15 → 10 | 12 (7/5) → 12 (12/0) | 65 / 100 → 65 / 100 | 64 / 100 → 100 / 100 |
| 4 | 401 → 140 | 47 → 75 | 7 → 12 | 59 (44/15) → 26 (26/0) | 35 / 52 → 35 / 52 | 39 / 37 → 100 / 100 |
| 5 | 51 → 143 | 982 → 282 | 461 → 17 | 6 (5/1) → 18 (18/0) | 65 / 50 → 35 / 55 | 100 / 100 → 100 / 100 |
| 6 | 498 → 289 | 478 → 311 | 11 → 22 | 35 (29/6) → 42 (42/0) | 35 / 79 → 35 / 55 | 48 / 65 → 54 / 48 |
| 7 | 297 → 326 | 518 → 137 | 10 → 18 | 25 (21/4) → 39 (39/0) | 65 / 85 → 35 / 25 | 100 / 100 → 30 / 48 |
| 8 | 440 → 344 | 372 → 206 | 16 → 121 | 37 (25/12) → 32 (32/0) | 65 / 55 → 65 / 55 | 100 / 100 → 100 / 65 |
| 9 | 416 → 27 | 168 → 27 | 18 → 2 | 25 (15/10) → 7 (7/0) | 95 / 100 → 35 / 55 | 74 / 100 → 100 / 100 |
| 10 | 396 → 144 | 616 → 187 | 12 → 29 | 45 (42/3) → 21 (21/0) | 35 / 55 → 35 / 55 | 100 / 78 → 72 / 100 |
| 11 | 184 → 60 | 301 → 10 | 5 → 1 | 20 (17/3) → 6 (6/0) | 65 / 76 → 35 / 85 | 93 / 100 → 100 / 100 |
| 12 | 557 → 178 | 106 → 364 | 12 → 197 | 48 (42/6) → 38 (38/0) | 65 / 70 → 35 / 25 | 64 / 65 → 100 / 100 |

Totaux 7 : `Drink` **3 492 → 1 755**, commandes d'eau **326 → 246**, dont `ok` **256 → 246** et
`not_adjacent` **70 → 0** ; `ObtenirObjet` 578 → 444 et `source_not_found` **494 → 44** ; somme des soifs
en fin de run 1 022 → 1 061.

## 5. Réponses explicites : qui change de régime, et comment

- **Agent 12, graine 23 — non, son régime de soif ne change pas.** Avant, il n'avait **aucune** consommation
  d'eau réussie : ses 13 `ok` que REV-90 comptait sous `Consommer` étaient des `Eat` (nourriture). Après :
  0 décision `Drink`, 0 commande d'eau, soif 100/100 au tick 250 et en fin de run, comme avant. Ce qui
  change est le régime de **commande** : 138 décisions `Drink` et 6 commandes refusées disparaissent, parce
  qu'il n'est jamais sur la case de contact de son eau. Il ne boit pas davantage parce que cette eau est
  à z = 26 alors que ses pieds sont à z = 57 (§ 3).
- **Agents 1 et 4, graine 31 — non.** Avant : 28 et 80 décisions `Drink`, 1 et 3 commandes, **toutes**
  `not_adjacent`, zéro consommation réussie, soif 100/100. Après : 0 `Drink`, 0 commande, soif 100/100. Ils
  ne buvaient pas ; ils cessent de demander. Même cause : pieds z = 57, eau z = 26.
- **Agent 5, graine 7 — oui.** Avant : 51 décisions `Drink`, 6 commandes d'eau (5 `ok`, 1 `not_adjacent`),
  461 commandes `ObtenirObjet` avec 461 `source_not_found`, `SeekFood` 982, soif 50 au tick 250, 100 en fin.
  Après : 143 `Drink`, 18 commandes d'eau **toutes `ok`**, `ObtenirObjet` 461 → 17 (source_not_found
  461 → 9), `SeekFood` 982 → 282, soif 55 au tick 250, 100 en fin. La boucle `ObtenirObjet/source_not_found`
  ne s'emballe plus : l'agent va au contact, boit, puis repart manger.

## 6. Hors périmètre, non corrigé

Rappelés ici avec leurs chiffres, pour qu'on ne les croie pas réglés par REV-91 :

- **Poche sans eau de la graine 23** : les agents 1, 5 et 9 ne boivent pas (0 `Drink`, 0 commande d'eau,
  soif 100 en fin de run), avant comme après. C'est la génération, pas la portée.
- **Poche sans nourriture (REV-89)** : inchangée ; les agents sans gisement de nourriture à portée gardent
  leur régime (`SeekFood` haut, faim élevée en fin de run).
- **Boucle `ObtenirObjet` / `source_not_found`, agent 5 graine 7** : elle s'effondre (461 → 17 commandes),
  mais c'est un effet mesuré de la portée, pas une correction de la boucle. La cause de la boucle reste
  ouverte, comme en REV-89/REV-90.
- **Résidu `not_adjacent` de la graine 23 (6)** : la règle en supprime 46 sur 52, mais 6 restent. Constat,
  pas correction. Piste : le niveau de la case de contact est lu à la construction du monde
  (`PrismResourceSites.Build`), et les pieds réels peuvent en différer à l'arrivée ; il faudrait confronter
  ces 6 refus aux positions réelles pour trancher.

## 7. Coûts et risques

- **Coût** : une croyance plus étroite que le cube — SYNE ne consomme pas depuis les cases du cube autres que
  la case de contact. Mesuré : 184 → 125 consommations d'eau réussies sur la 23 (−32 %), 171 → 193 sur la 31
  (+13 %), 256 → 246 sur la 7 (−4 %) ; les refus tombent de 208 à 6, tous sur la 23. Les sommes de soif en
  fin de run ne se dégradent pas (23 : 1 081 → 1 014 ; 31 : 1 126 → 1 072).
- **Risque** : un gisement sans case de contact praticable reste invisible à la consommation (comme avant :
  il n'est pas un nœud). Rien de nouveau.
- **Non vérifié** : les graines hors 7/23/31.

## 8. Vérifications

- **Build** : `dotnet build syne/Syne.sln -c Release` — 0 erreur, 0 avertissement.
- **Suite SYNE** (hors run, port 5180 libre) : `dotnet test syne/Syne.sln -c Release` — **633 + 248 = 881**
  tests, 0 échec, rc = 0. Un test a dû suivre la règle :
  `PlannerTests.APursuitIsSatisfiedOnlyWithinInteractionReach` affirmait qu'une poursuite de gisement est
  franchie à une case de distance (l'ancien rayon) ; il devient `APursuitIsSatisfiedOnlyOnTheContactCell` et
  vérifie le contraire (case de contact = franchie, case voisine = non). C'est le test de la logique changée,
  pas un affaiblissement : le cas « voisin » est désormais explicitement refusé.
- **Suite PRISM** : `dotnet test prism/Prism.sln -c Release` — **9 + 25 + 273 + 104 + 66 + 99 + 24 = 600**
  tests, 0 échec, rc = 0. **Aucune empreinte dorée de bot n'a bougé** : `Prism.Bots.Tests` (24 tests) passe
  sans ré-épinglage, ce qui confirme que PRISM n'a pas changé.
- **Documentation** : `python scripts/check_docs.py` — 0 écart bloquant (252 dettes signalées, hors pages
  normatives) ; `python scripts/release/check_versions.py` — rc = 0 (`engineVersion` 0.29.2 cohérent entre
  `syne/Directory.Build.props`, `syne/component.json` et le CHANGELOG).

## 9. Ce qu'il reste à décider

1. **REV-92 proposé** : porter le niveau dans la cognition (SYNE en 2D, PRISM en 2,5D), § 3.
2. **Résidu `not_adjacent` de la graine 23 (6)** : instruire avec les positions réelles, § 6.
3. Les poches de génération (eau, graine 23 ; nourriture, REV-89) restent des sujets de génération.
