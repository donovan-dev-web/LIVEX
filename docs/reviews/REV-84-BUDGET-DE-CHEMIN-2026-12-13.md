# REV-84 — Le budget de chemin, mesuré

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents.
Graines mesurées : 7, 11, 23. Graine 31 : **non jouée** (voir §6).

**Verdict : la survie n'est pas tenue, et le budget de chemin n'est pas corrigé.** La mesure
montre autre chose que « le budget est trop court » : sur 71 cibles distinctes, l'agent 1 ne
termine **aucune** recherche, et **aucun** refus n'est `path_not_found`. La recherche visite tout
ce qu'elle peut atteindre et n'arrive jamais à la cible. Je n'ai pas la preuve qu'un budget plus
grand changerait ce résultat, donc je ne l'ai pas changé.

---

## 1. Le banc d'essai : ce qui n'allait pas, et la preuve

### La cause

Sous Git Bash, `dotnet prism-host.dll …` ne garde pas le PID que bash voit. Le serveur est un
**enfant** du lanceur. Le script de banc terminait donc chaque run par `kill $HOST`, qui tuait le
lanceur et laissait le serveur vivant, toujours à l'écoute sur 5391 et toujours en état `Ready`.

Trois conséquences, toutes observées :

1. L'hôte du run suivant ne peut pas se lier au port ; il meurt au démarrage (`Host.StartAsync`).
2. Le contrôle de santé `/health/live` répond quand même : c'est le **résidu** qui répond. Le banc
   croyait son hôte prêt.
3. SYNE parle alors au résidu : soit il est déjà préparé et `prepare` rend `409 invalid_state`
   (« Cannot prepare a host in state 'Ready' »), soit il s'arrête au moment de l'arrêt et SYNE
   tombe sur un port fermé (`exit 127`).

Mesure de la cause, sans hypothèse (`treeprobe`, 13 décembre 2026) :

| Observation | Valeur |
| :-- | :-- |
| PID vu par bash (`$!`) | 3014 |
| PID qui écoute 5391 | 22264 |
| Ligne de commande du PID qui écoute | `dotnet.exe … --work-dir …/d84b/work --instance-id d84b` |
| Après `kill $!` | `/health/live` = **200** (le serveur vit encore) |
| Après `Stop-Process` sur le PID qui écoute | `/health/live` = **000** |

### Le correctif du banc

`/tmp/livex-rev76/run-seed.sh` (outil de banc, hors dépôt) :

1. **Avant** : libère le port — lit le PID qui écoute, l'arrête, attend que `/health/live` ne
   réponde plus et que le port ne soit plus en écoute.
2. **Après le démarrage** : vérifie que la ligne de commande du PID qui écoute porte le
   `--work-dir` **unique** du run. C'est la seule preuve que l'hôte qui répond est le sien.
3. **À la fin** : arrête l'écouteur par son PID de port, plus jamais par `$!`, puis vérifie que le
   port est fermé (`port_apres=000`).

### La preuve

Deux passes d'affilée, sans échec de démarrage :

| Passe | Graine | `syne_exit` | `prepare` | Port après arrêt | Issue |
| :-- | --: | --: | :-- | :-- | :-- |
| `d86a` | 7 | **0** | `ready (tick -1)` | `000` | run complet, empreinte `392b50f2f54f1744` |
| `d86b` | 7 | 127 | `ready (tick -1)` | `000` | démarrage **sain** (l'écouteur est celui du run, `prepare` passe), puis l'hôte meurt en cours de run : `SocketException 10054`, « connexion fermée par l'hôte distant » |

Le démarrage est donc prouvé deux fois de suite. La seconde passe ne va pas au bout : l'hôte s'est
arrêté **pendant** le run, pas au démarrage. Ce n'est pas la course du §1.1 (le banc avait vérifié
son propre hôte et `prepare` a réussi) ; c'est un arrêt d'hôte en cours de route, à instruire — deux
runs simultanés écrivaient chacun 1,5 Go de captures et l'hôte a pu manquer de mémoire.

Un premier essai de ce correctif a lui-même échoué : la vérification comparait
`/tmp/livex-rev76/<run>/work` à une ligne de commande où Git Bash a déjà traduit le chemin en
`C:/Users/…/work`. Le banc refusait alors son propre hôte (`écouteur étranger`). La comparaison
porte maintenant sur `*/<run>/work`, forme que les deux écritures partagent.

## 2. La consommation du budget, en chiffres

### Ce qu'est le budget, dans le code

| Question | Réponse, dans le code |
| :-- | :-- |
| Budget par agent ou partagé ? | **Par recherche.** Chaque appel à `FindMovePath` passe son propre budget à A* ; aucun compteur commun, aucune consommation entre agents. |
| Proportionnel à la distance ? | Oui. `MoveSearchNodes` = `1024 + 256 × distance de Chebyshev`, plafonné au monde (`Width × Height`). |
| Se recharge-t-il ? | **Non, il n'y a rien à recharger** : un budget neuf est calculé à chaque recherche. C'est le *résultat* qui est mémorisé (`CachedPath`), pas le budget. |
| Que consomme le budget ? | Les **nœuds développés** par A*, pas les pas de l'agent. Un refus `path_budget_exceeded` ne dit pas « l'agent a trop marché », il dit « la recherche a visité son plafond de nœuds sans trouver la cible ». |
| Un chemin est-il recalculé à chaque décision ? | Oui quand la décision change de cible : chaque refus observé porte un `commandId` neuf (`syne:<tick>:<agent>:Aller`), donc une recherche neuve. Les 12 runs mesurés ne montrent **aucun rejeu** du même `commandId`. |

### Graine 23 (`rev83a`) — refus par tranche

| Tranche | Refus | Marches abouties | Pas marchés | Agents concernés |
| :-- | --: | --: | --: | --: |
| 0–249 | 38 | 80 | 2 658 | 6 |
| 250–499 | 45 | 51 | 885 | 6 |
| 500–749 | 44 | 46 | 818 | 6 |
| 750–999 | 32 | 40 | 346 | 4 |
| 1 000–1 249 | 27 | 24 | 165 | 3 |
| 1 250–1 499 | 24 | 32 | 346 | 3 |
| 1 500–1 749 | 32 | 29 | 326 | 4 |
| 1 750–1 999 | 34 | 33 | 392 | 4 |

| Agent | Refus | Cibles distinctes refusées | Rejeux | Premier refus | Dernier refus | Marches | Pas |
| :-- | --: | --: | --: | --: | --: | --: | --: |
| 1 | 70 | 70 | 0 | 79 | 1 992 | 2 | 12 |
| 2 | 63 | 63 | 0 | 138 | 1 994 | 24 | 182 |
| 5 | 69 | 69 | 0 | 6 | 1 980 | 1 | 8 |
| 9 | 22 | 22 | 0 | 72 | 654 | 0 | 0 |
| 12 | 32 | 32 | 0 | 72 | 938 | 2 | 11 |
| 10 | 5 | 5 | 0 | 249 | 540 | 33 | 390 |
| 11 | 15 | 15 | 0 | 1 565 | 1 985 | 25 | 477 |
| 3, 4, 6, 7, 8 | 0 | 0 | 0 | — | — | 36–62 | 324–1 591 |

Intentions refusées : `Aller` = 273, `prospect-*` = 3.

### Graine 7 (`d86a`)

| Tranche | Refus | Marches abouties | Pas marchés | Agents concernés |
| :-- | --: | --: | --: | --: |
| 0–249 | 11 | 79 | 1 801 | 1 |
| 250–499 | 14 | 50 | 602 | 2 |
| 500–749 | 19 | 56 | 959 | 2 |
| 750–999 | 17 | 49 | 859 | 2 |
| 1 000–1 249 | 16 | 34 | 559 | 2 |
| 1 250–1 499 | 17 | 28 | 379 | 2 |
| 1 500–1 749 | 17 | 31 | 520 | 2 |
| 1 750–1 999 | 16 | 42 | 621 | 2 |

Agent 1 : 71 refus, 71 cibles distinctes, **0 rejeu**, du tick 10 au tick 1 987, 2 marches et 12 pas.
Agent 5 : 56 refus du tick 315 au tick 1 975.

### Graine 11 (`rev83e`)

Agent 1 : 49 refus, 49 cibles distinctes, 0 rejeu, du tick 72 au tick 1 358. Tous les autres agents :
0 refus. Total 49 refus, tous `Aller`.

### Ce que ces chiffres disent

- Le budget n'est **pas** partagé et ne « s'épuise » pas dans le temps : il n'existe que le temps
  d'une recherche. Les refus ne s'accumulent donc pas — ils se répètent.
- Les refus se concentrent sur **quelques agents**, du début à la fin du run, alors que les autres
  marchent (1 591 pas pour l'agent 4). Un plafond global trop court frapperait tout le monde.
- Chaque refus est une **cible neuve**, et le même agent échoue 70 fois de suite. Un agent bloqué
  par un plafond trop court échouerait surtout sur les cibles **lointaines** ; ici il échoue aussi
  sur des cibles de prospection à 8 blocs (`search-*`).
- Aucun `path_not_found` durable (1 sur la graine 7, 0 sur la 11 et la 23) : les recherches ne
  concluent jamais « pas de route », elles s'arrêtent au plafond.

**Lecture retenue** : ce n'est pas « le budget est trop court ». C'est « la recherche explore un
espace atteignable qui ne contient pas la cible ». Augmenter `1024 + 256 × distance` déplacerait le
plafond sans changer la conclusion, et casserait deux empreintes dorées de bots (c'est exactement
ce qui est arrivé au troisième correctif de REV-83, retiré le même jour).

**Ce qu'il faut mesurer ensuite, avant tout correctif** : `PathfindingResult.ExpandedNodes` au
moment d'un refus, avec la distance de la cible. La valeur existe déjà dans le résultat d'A* ; il
suffit de la tracer. Deux cas se séparent alors :

- `ExpandedNodes` proche du plafond **et** une route existe → le plafond est trop court, on
  l'élargit avec une mesure avant/après.
- `ExpandedNodes` = plafond **et** aucune route → la cible est hors d'atteinte ; le défaut est
  ailleurs (une source perçue derrière une barrière), et c'est la perception ou la croyance qu'il
  faut instruire, pas le budget.

Je n'ai pas fait ce tracé dans ce tour : il demande une modification du code PRISM et une paire de
passes, et le temps restant ne le permettait pas sans risquer de livrer un correctif non mesuré.

## 3. Le correctif retenu : une cible de recherche au bord sortait du monde

Instruit, mesuré, corrigé — c'est le seul correctif de ce tour.

`Position.Clamp` borne une position continue à `[0, Width]`. La projection en case d'approche fait
`floor(x)`, donc une position à exactement 256 devient la case **256**, hors du monde `[0, 255]`.
PRISM refuse alors chaque `Aller` correspondant en `target_out_of_bounds`.

Calcul, graine 23, agent 12 : la cible de recherche est un point à 8 blocs dans une direction tirée,
`Position.Clamp` la ramène à 256, `WorldSpace.BlockOf(256) = 256`, et `StartMoveOrder` refuse
`(uint)target.X >= (uint)Width`. Le point reste « devant » (`distance > InteractionRadius`), donc il
est redemandé : ticks 957, 987, 1017, 1047 — toutes les 30 décisions.

C'est un **défaut de loi du monde** (la borne de la position continue n'est pas la borne de la
dernière case), pas une erreur de perception. Correctif : `MapApproachCell` borne la case à
`Width - 1` et `Height - 1`, lus dans l'instantané de monde. `engineVersion` 0.28.0 → **0.28.1**.

Effet mesuré : **non mesuré** (le correctif est postérieur aux runs de ce tour) ; ce qui est vérifié
est qu'il compile, que les tests passent, et que la trace du défaut est dans les données
(`target_out_of_bounds`, agent 12, graine 23, ticks 957 à 1047).

## 4. Tables finales, correctif compris

Les tables du §2 sont les tables de référence de ce tour. Elles portent la graine 7 avec le build
0.28.0. Le build 0.28.1 ne change que la borne de case : il ne peut pas modifier les refus
`path_budget_exceeded` de la graine 23 ni ceux de la 11.

## 5. Verdict de survie

**Non tenu.** Sur la graine 23, les agents 1, 2, 5 et 9 restent à 100 de faim et de soif avec 22 à
70 refus `path_budget_exceeded` chacun ; sur la graine 7, l'agent 1 (71 refus) et l'agent 5 (56
refus) ; sur la graine 11, l'agent 1 (49 refus). Je ne masque pas ce résultat et je ne passe pas à
`Trade`.

## 6. Ce qui reste ouvert

- **Tracer `ExpandedNodes` et la distance au refus** (PRISM, code de diagnostic) : c'est la mesure
  qui sépare « plafond trop court » de « cible inatteignable ». Sans elle, tout élargissement du
  budget est un pari.
- **Graine 31 : non jouée.** Les deux passes étaient enchaînées ; le temps du tour s'est épuisé
  dans la réparation du banc (trois tentatives, dont un faux positif du correctif lui-même).
- **Effet du correctif `target_out_of_bounds` non mesuré** : une paire de passes sur la graine 23
  doit montrer 0 refus de ce type.
- **Deux passes identiques après correctif** non faites : les deux passes du §1 valident le banc,
  pas le correctif.

## 7. Réversibilité

Le correctif de case est indépendant : retirer les deux `Math.Clamp` de `MapApproachCell` rend la
case 256 à nouveau possible, et le refus `target_out_of_bounds` revient. Aucune règle de
comportement n'a été ajoutée : la cognition vise toujours le même point, il est simplement projeté
dans le monde.
