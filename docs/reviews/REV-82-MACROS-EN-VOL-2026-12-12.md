# REV-82 — Macros en vol (paralysie de la graine 7)

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents,
graines 7 (deux passes identiques), 11 et 23.

**Verdict** : le figement mesuré en REV-81 **n'existe plus**. La **soif est tenue sur les trois
graines** de bout en bout. La **faim est tenue sur 7 et 11**, mais **pas sur la 23** : elle sature à
100 sur les deux dernières tranches. Reste un défaut de mécanique : des marches vers la case où
l'agent se tient déjà, réémises toutes les 30 ticks.

---

## 1. Comptage des macros ouvertes (graine 7, `rev81e`)

Définition : une commande est **ouverte** entre son départ réel (`action_started` portant la cible et
`stepCount`) et sa clôture (`action_completed` avec `result.completed == true`) ou son échec
(`action_failed`). L'accusé de réception (`accepted`, un tick plus tard) ne rouvre pas la commande.

| tick | agent 2 | agent 3 | agent 4 | agent 5 | agent 6 | agent 7 | agent 9 | agent 10 |
| :-- | --: | --: | --: | --: | --: | --: | --: | --: |
| 250 | 2 | 4 | 7 | 10 | 4 | 3 | 3 | 7 |
| 900 | 2 | 2 | **13** | **27** | 3 | 6 | 3 | 7 |
| 1 000 | 2 | 2 | **13** | **27** | 3 | 6 | 3 | 7 |
| 1 100 | 2 | 2 | **13** | **27** | 3 | 6 | 3 | 8 |
| 1 999 | 2 | 2 | **13** | **27** | 3 | 6 | 3 | 7 |

Le compte ne monte plus après t = 900 : il **ne redescend pas non plus**. Les marches ouvertes sont
des `Aller` qui ne reçoivent **aucune issue** : agent 5, 40 départs pour 16 clôtures (24 jamais
closes) ; agent 4, 47 pour 38. Les autres agents ferment presque tout (agent 2 : 73 pour 71).

## 2. L'étape qui ne progresse pas, et pourquoi

Deux faits mesurés dans les événements bruts.

**a) Des marches de longueur zéro, réémises toutes les 30 ticks** (agent 2, `rev82e`) :

```
t=295 action_started   syne:295:2:Aller  target={51,33,35} stepCount=0 accepted=true
t=296 action_completed syne:295:2:Aller  completed=true stepsRemaining=0
t=296 action_started   syne:295:2:Aller  accepted=true completed=false     (accusé de réception)
t=325 action_started   syne:325:2:Aller  target={51,33,35} stepCount=0 accepted=true
```

La cible est la case où l'agent se tient déjà (`stepCount = 0`). La marche se termine au tick
suivant, sans déplacement, et le pont la réémet 30 ticks plus tard (`PrismCommandRefreshTicks`) avec
un nouveau `commandId`. Ce n'est ni une commande jamais accusée, ni un résultat sans clôture : c'est
un **résultat sans progrès**.

**b) Des marches qui ne reçoivent jamais d'issue** (agent 5, `rev81e`) : 24 `Aller` sur 40 restent
ouvertes à la fin. Elles occupent le pont, qui les réémet toutes les 30 ticks, et l'agent reste
immobile à sa case (agent 2 de REV-81 : `(51.5, 33.5)` aux ticks 900 à 1 750, intention `Socialize`).

Sur la graine 7 de REV-81, ces deux boucles occupaient tout le budget de décision : `Drink` n'était
jamais choisi (0 décision) et la soif saturait à 100 dès la tranche 1 000–1 249.

## 3. La correction (mécanique, pas de comportement)

Une seule marche en vol par agent, libérée par une **issue** :

- `pendingMove[agent] = (commandId, tick)` à l'émission d'un `Aller` ;
- aucun autre `Aller` n'est émis tant qu'elle est en vol ;
- l'entrée est libérée par `action_completed` avec `result.completed` vrai, ou par `action_failed`
  — **jamais** par l'accusé de réception (`started`), qui arrive au tick suivant et laissait repartir
  la réémission ;
- soupape de cycle de vie : passé **600 ticks** sans issue, la marche est réputée perdue
  (`MoveOrderTimeoutTicks`). Ce n'est pas une règle de comportement : c'est la borne qui empêche un
  agent d'être immobilisé par une commande que l'hôte a oubliée.

Effet mesuré sur les marches ouvertes (graine 7) : agent 5 **27 → 3**, agent 4 **13 → 1**, agent 2
**2 → 0**. Sur `rev82e`, agent 2 a 72 départs pour 72 clôtures.

## 4. Mesures — graine 7, 2 000 ticks, deux passes identiques

Empreinte couplée : **`11c26d0385060842`** (`rev82e`) et **`11c26d0385060842`** (`rev82f`).

| Grandeur | REV-81 (`rev81e`) | REV-82 (`rev82e`) |
| :-- | --: | --: |
| Décisions `Drink` | 967 | **2 091** |
| Consommations | 165 | **306** |
| `action_completed` | 657 | **965** |
| `macro_step_completed` | 49 | **100** |
| Commandes émises | 876 | 1 105 |
| Commandes non réémises | 6 752 | **2 846** |
| `not_adjacent` | 13 | 45 |
| `source_not_found` | 39 | 31 |
| Soif minimale par tranche | 20,6 / 35,5 / 50,1 / 52,3 / **100** / **100** / **100** | 20,2 / 20,4 / 20,6 / **3,0** / 20,4 / 27,8 / 20,0 |
| Faim minimale par tranche | 20 / 20 / 33 / 80 / **100** | 20 partout |

La soif ne sature plus jamais ; la faim non plus. La soif descend même à 3,0 dans la tranche
750–999 (boire tardif), puis remonte : la régulation fonctionne.

### Détail par tranche de 250 ticks (graine 7, `rev82e`)

| Tranche | `Drink` | Consommations | Soif min | Faim min |
| :-- | --: | --: | --: | --: |
| 0–249 | 393 | 55 | 20,2 | 20 |
| 250–499 | 519 | 82 | 20,4 | 20 |
| 500–749 | 269 | 47 | 20,6 | 20 |
| 750–999 | 290 | 45 | 3,0 | 20 |
| 1 000–1 249 | 260 | 41 | 20,4 | 20 |
| 1 250–1 499 | 85 | 16 | 27,8 | 20 |
| 1 500–1 749 | 86 | 7 | 20,0 | 20 |
| 1 750–1 999 | 189 | 13 | 20,0 | 20 |

### Graines 11 et 23

| | Graine 11 (`rev82i`) | Graine 23 (`rev82j`) |
| :-- | :-- | :-- |
| Empreinte couplée | `ac6949c456e54308` | `2556247dad4355a9` |
| Décisions `Drink` | 1 546 | 1 308 |
| Consommations | 180 | 221 |
| `not_adjacent` | 46 | 44 |
| Soif minimale par tranche | 20,1 / 20,0 / 54,0 / 20,6 / 45,0 / 54,7 / 61,7 | 17,9 / 20,0 / 20,0 / 52,0 / 70 / 35,0 / 35,1 |
| Faim minimale par tranche | 20 / 20 / 30 / 27 / 37 / 55 / 54 | 20 / 20 / 24 / 70 / 70 / **100** / **100** |

Aucune des deux graines ne régresse sur la soif. Sur la **23**, la faim sature à partir de
t ≈ 1 500 : 4 puis 2 consommations par tranche, `path_budget_exceeded` 187, `source_not_found` 45.
C'est le point ouvert principal (§6).

## 5. `not_adjacent` : conséquence, pas cause

45 refus sur la graine 7, 46 sur la 11, 44 sur la 23. Un refus `not_adjacent` ne retire **aucune**
croyance (seul `source_not_found` le fait) et ne bloque aucune émission : la commande échoue, l'agent
redécide au tick suivant. Il ne fabrique donc pas de paralysie et n'est **pas corrigé** ici. Son taux
suit le nombre de boissons : plus on boit, plus on tente de boire depuis une case non adjacente.

## 6. Ce qui reste ouvert

- **Faim de la graine 23.** Elle sature à 100 sur les deux dernières tranches (4 puis 2
  consommations). Compteurs du run : `path_budget_exceeded` 187, `source_not_found` 45,
  `action_started` 554 pour 23 928 décisions. À instruire comme la paralysie de REV-81 : compter les
  macros ouvertes par agent sur cette graine et nommer l'étape qui ne progresse pas.
- **Marches de longueur zéro.** Le pont ne peut plus empiler 27 commandes, mais la boucle `Aller`
  vers la case courante reste : `stepCount = 0`, clôture immédiate, réémission à 30 ticks (1 105
  commandes, 2 846 non réémises). La prochaine étape est de ne pas émettre une marche dont la cible
  est la case de l'agent : il faut pour cela que le pont connaisse la case courante, qui est dans
  `self.position` de la trame d'observation.
- `path_budget_exceeded` : 127 sur la graine 7, 187 sur la 23. Sans effet sur la soif mesurée.

## 7. Réversibilité

- `pendingMove` et `MoveOrderTimeoutTicks` : deux ajouts, une condition d'émission. Les retirer
  restaure exactement REV-81 (empreinte `d3fc4baf0cc94177`).
- `engineVersion` 0.26.0 → **0.27.0**. `stateChecksum` et `--disable salience` inchangés.

## 8. Vérifications

| Vérification | Résultat |
| :-- | :-- |
| `dotnet build syne/Syne.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet build prism/Prism.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet test syne/Syne.sln -c Release` | 633 + 248 tests, 0 échec |
| `dotnet test prism/Prism.sln -c Release` | 9 + 25 + 273 + 104 + 66 + 24 + 99 tests, 0 échec |
| `python scripts/release/check_versions.py` | sortie 0 |
| `python scripts/check_docs.py` | sortie 0 |

## 9. Fichiers touchés

- `syne/Simulation.Console/Program.cs` — `pendingMove`, libération sur issue, soupape 600 ticks.
- `docs/prism/AGENT_INTERFACE.md` §5.2 — une seule marche en vol, mesurée.
- `docs/syne/CHANGELOG.md`, `docs/prism/CHANGELOG.md`, `docs/syne/API_CONTRACTS.md`,
  `syne/Directory.Build.props`, `syne/component.json`,
  `syne/Simulation.Core/Observability/ObservabilityContract.cs` — version et récit.
