# REV-87 — Où sont l'eau et la nourriture

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · **État** : `db05142` + ce rapport.

**Ce que la mesure dit : le monde ne manque ni d'eau ni de nourriture.** La graine 23 porte
**12 431 cases d'eau** (19 % du monde), 63 blocs de 32 cases sur 64 en contiennent, et **10 agents
sur 12 ont 13 cases d'eau à 8 cases de distance**. La nourriture est posée en **80 piles** de
`flatbread` (640 unités) réparties sur le monde ; 10 agents en ont entre 3 et 16 à moins de 40 cases.
Les agents qui meurent de soif ont donc de l'eau à 9 cases. Le défaut n'est pas la quantité, c'est
l'**accès** : la ressource proche est de l'autre côté de la barrière qui découpe la composante.

---

## 1. Graine 31 : les deux passes sont identiques

| Passe | `syne_exit` | Empreinte `stateChecksum` | Refus de budget | `target_out_of_bounds` | Repas | `Drink` | Marches `stepCount=0` |
| :-- | --: | :-- | --: | --: | --: | --: | --: |
| `d90c` | 0 | `10a27b644221deff` | 0 | 0 | 324 | 2 900 | 0 |
| `d90d` | 0 | `10a27b644221deff` | 0 | 0 | 324 | 2 900 | 0 |

Le déterminisme tient : même empreinte, mêmes repas, mêmes refus. Aucun défaut de déterminisme à
signaler.

### Faim et soif minimales par tranche (identiques sur les deux passes)

| Tranche | `Drink` | Repas | Faim min | Soif min |
| :-- | --: | --: | --: | --: |
| 0–249 | 459 | 45 | 0,0 | 0,0 |
| 250–499 | 589 | 58 | 22,5 | 25,0 |
| 500–749 | 213 | 45 | 26,5 | 23,4 |
| 750–999 | 310 | 40 | 20,0 | 20,1 |
| 1 000–1 249 | 438 | 45 | 20,0 | 20,2 |
| 1 250–1 499 | 426 | 33 | 23,5 | 25,4 |
| 1 500–1 749 | 245 | 28 | 30,0 | 27,5 |
| 1 750–1 999 | 220 | 30 | 20,0 | 20,6 |

Agents restant à 100 : **1 et 4** (100 de faim et 100 de soif, 26 et 20 marches).

## 2. Suites complètes sur l'état courant

| Suite | Résultat |
| :-- | :-- |
| SYNE `Simulation.Console.Tests` | **248 / 248** |
| SYNE `Simulation.Core.Tests` | **633 / 633** |
| PRISM `Core` | 273 / 273 |
| PRISM `Contracts` | 25 / 25 |
| PRISM `Architecture` | 9 / 9 |
| PRISM `Viewer` | 104 / 104 |
| PRISM `Content` | 66 / 66 |
| PRISM `Host` | 99 / 99 |
| PRISM `Bots` | 24 / 24 |
| `check_versions.py` / `check_docs.py` | 0 / 0 |

Une réserve de méthode : le premier passage a rendu **1 échec** sur
`LauncherBatchProcessTests.SupervisedService_Stop_OnlyAfterAuthenticatedShutdown`, avec le message
`Failed to listen on prefix 'http://127.0.0.1:5180/' because it conflicts with an existing
registration`. Ce n'est pas une régression : le banc de run occupait le port 5180 (observabilité
SYNE du run couplé). Une fois les runs arrêtés, la même suite passe à **248 / 248**. À retenir pour
la suite : ne pas lancer les suites pendant un run de banc.

## 3. La ressource autour des agents — chiffres

Graine 23 (`d90a`), monde initial, position finale des agents.

| Agent | Case finale | Eau à 8 | Eau à 20 | Eau à 40 | Eau la plus proche | Piles mangeables à 40 |
| :-- | :-- | --: | --: | --: | --: | --: |
| 1 | (5, 10) | 0 | 13 | 26 | **9** | 0 |
| 2 | (22, 87) | 12 | 13 | 76 | 6 | 3 |
| 3 | (152, 45) | 83 | 963 | 3 856 | 5 | 4 |
| 4 | (210, 124) | 119 | 590 | 2 344 | 2 | 4 |
| 5 | (5, 13) | 0 | 13 | 26 | **9** | 0 |
| 6 | (132, 214) | 0 | 22 | 726 | 10 | 10 |
| 7 | (82, 113) | 13 | 13 | 254 | 1 | 16 |
| 8 | (47, 110) | 13 | 13 | 117 | 1 | 9 |
| 9 | (37, 250) | 0 | 17 | 28 | **10** | 7 |
| 10 | (111, 237) | 13 | 13 | 86 | 1 | 5 |
| 11 | (43, 224) | 0 | 26 | 367 | 14 | 9 |
| 12 | (250, 62) | 0 | 13 | 147 | 16 | 10 |

- **Eau** : 12 431 cases (19 % du monde), 63 blocs de 32 sur 64 en portent, le plus gros en compte
  1 018. Aucun coin du monde n'est à sec.
- **Nourriture** : 80 piles de `flatbread`, 640 unités, semées de (34, 32) à (255, 248) — pas
  regroupées. Dix agents en ont à moins de 40 cases. Les agents 1 et 5 n'en ont aucune, et l'agent 9
  en a sept.
- **Un seul site d'apparition** (`spawnSites` = (244, 217)) pour 12 agents posés de (5, 10) à
  (250, 62) : les agents sont dispersés à l'incarnation, pas groupés autour du site.

### La comparaison avec la graine 7

Graine 7 (`rev83b`) : 2 675 cases d'eau (4 % du monde) — cinq fois moins — et les agents mangent
(399 repas). La graine 23 a cinq fois **plus** d'eau et meurt de soif. Le volume d'eau n'est donc pas
la variable.

### La cause probable, et le chiffre qui la tranche

Les agents affamés ont de l'eau à 9–10 cases et ne boivent pas. Depuis REV-86, une marche vers une
cible hors composante est honorée **jusqu'à la berge atteignable la plus proche** : l'agent arrive au
bord de la barrière, ne perçoit pas l'eau qui est derrière, et redemande. C'est cohérent avec tout ce
qu'on mesure : marches faites (14 à 26), aucune consommation, soif à 100.

Le chiffre qui trancherait, et qui manque : **pour chaque agent affamé, la case d'eau la plus proche
appartient-elle à sa composante ?** L'outil existe déjà — `PathDiagnostics` de REV-85 cherche au
budget du monde et dit `Found` ou `NotFound`. Il suffit de l'appeler avec la case d'eau en cible, une
fois par agent, et de lire la réponse. Si `NotFound` : l'eau est derrière la barrière, et le correctif
n'est pas la distribution mais la **perception** — l'agent doit pouvoir percevoir une ressource qu'il
ne peut pas atteindre, ou boire depuis la berge.

## 4. Correctif de distribution : non appliqué

La règle du tour est de ne pas épingler un comportement sans gain démontré, et il n'y a pas de
défaut de distribution à corriger : la génération place l'eau partout et la nourriture en 80 points.
Un correctif de distribution serait donc un correctif sans cause mesurée.

La piste, si le chiffre du §3 la confirme, n'est pas de la distribution mais de l'accès :

- soit le monde autorise de **boire depuis la rive adjacente** à une case d'eau non atteignable — loi
  du monde, aucune consigne à l'agent ;
- soit SYNE perçoit les ressources d'une case au-delà d'une barrière et le désir devient inutile —
  mais cela touche la perception, donc la question est à trancher avant.

## 5. Ce qui demande une décision de Donovan

- **Rien sur les empreintes dorées** ce tour-ci : aucune n'a bougé.
- **La survie reste non tenue** : agents 1 et 4 (graine 31), 1, 5 et 9 (graine 23) à 100 de faim et
  de soif, avec de l'eau à portée de marche.
- La question à trancher : doit-on pouvoir boire **depuis la rive** d'une case d'eau qu'on ne peut pas
  atteindre (loi du monde), ou considère-t-on qu'une eau non atteignable ne doit pas être perçue
  (perception) ?

## 6. Ce qui reste

- Mesurer la composante de la case d'eau la plus proche de chaque agent affamé (`PathDiagnostics`,
  cible = case d'eau), sur les graines 23 et 31.
- Puis seulement, appliquer le correctif d'accès, avec deux passes identiques.
- Ne pas lancer les suites pendant un run de banc : elles se disputent le port 5180.
