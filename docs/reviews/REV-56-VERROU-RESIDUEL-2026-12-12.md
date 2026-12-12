# REV-56 — Verrou résiduel de la pierre

**Date** : 12 décembre 2026.
**Nature** : diagnostic seul. Aucun comportement modifié, aucun seuil, aucun contenu de pack.
**Périmètre** : 500 ticks couplés, pack `minimal`, graine 7, 100 agents, `configs/simulation/full.json`.
**Empreinte de référence** : `72518191ed201e19` (voie A, quatre exécutions).

---

## 1. Résumé

La convergence n'est pas un hasard de tick : **neuf agents occupent la même case**, et tous choisissent
le **même bloc le plus proche**. PRISM ne réserve aucun bloc : le premier qui résout le prend, les
autres lisent `not_perceived` 80 ticks plus tard et recommencent.

Le coût des 10 abandons est **3 000 agent-ticks**, soit **6,0 % du run** (12,9 % avant la garde).
La pierre n'est pas mal répartie : 13 unités sur 12 agents, dont un agent avec **2 pierres**, et
**zéro pierre au sol**. Il reste 3 blocs dans la roche, sur 16.

Les 3 blocs non minés ont trois causes mesurées : deux tentatives perdues par une course `Aller`/macro
(bloc `(98,70)`), huit tentatives lancées trop tard pour résoudre avant le tick 500 (bloc `(102,72)`),
et un bloc jamais choisi car jamais le plus proche (bloc `(98,72)`).

La voie unique recommandée était de **fermer la course entre un `Aller` accepté et l'étape de macro
qui suit**. Elle a été implémentée, mesurée et **retirée** : le critère n'est pas atteint (§11).
La contention elle-même est le comportement attendu d'une ressource disputée ; il ne faut pas la
corriger par une réservation.

## 2. La convergence : pourquoi neuf agents visent le même bloc

### 2.1 Les faits

Les 26 dispatchs de pierre partent de 25 agents, tous à quelques cases de l'affleurement. La sonde
`LIVEX_STONE_PROBE` donne la position et l'indice de chaque dispatch :

| Groupe d'agents | Position | Indice envoyé par SYNE |
| :-- | :-- | :-- |
| 43, 47, 41, 37, 31, 39, 33, 45, 51 | `104.5, 71.5, 35` (**même case**) | `104,71,35` |
| 36, 59, 40, 34, 63 | `100.5, 71.5, 35` | `100,71,35` |
| 26, 17, 4, 10 | `104.5, 67.5, 35` | `104,67,35` |
| 16, 5, 18, 12, 30 | `98.5, 65.5, 35` | `98,65,35` |
| 23 | `101.5, 60.5, 35` | `100,65,35` |

Neuf agents partagent donc **une seule case** : `(104,71)`. Le partage de case est une propriété
acceptée du monde (décision Q-08, ADR-010) ; il ne s'agit pas d'une anomalie.

Les 26 dispatchs perçoivent **16 sources de pierre sur 16** (`perceived=16`). Le bloc n'est donc jamais
choisi par défaut de perception.

### 2.2 Le mécanisme, dans le code

1. **SYNE** choisit un gisement par `PrismResourceSites.TryNearestForItem` : la case d'approche la plus
   proche des pieds. Pour neuf agents dans la même case, elle est identique (`104,71,35`).
2. **PRISM** reçoit `ObtenirObjet { item, quantity, hint, hintRadius = 8 }`
   (`PrismProductionCommandMapper`). L'indice n'est **pas une préférence** : `MacroActionSystem`
   l'utilise seulement comme **filtre** (`IsWithinHint`, Manhattan ≤ 8), puis choisit la source
   **la plus proche de l'agent**, départagée par `Z`, puis `Y`, puis `X` (`TrySelectSource`).
3. Pour un agent en `(104,71)`, les blocs `(104,70)` et `(104,72)` sont à distance 1. Le départage par
   `Y` croissant donne **`(104,70,35)`** pour les neuf.
4. Aucune réservation n'existe : `CommandDispatchPhase` enregistre les revendications de case pour
   l'observabilité (`prism_cell_conflicts_total`), pas pour arbitrer (choix REV-03, option B).

### 2.3 Qui gagne, et pourquoi

Les neuf agents planifient le même bloc, mais chacun attend **80 ticks** (durée du minage). Le gagnant
est donc **le premier à avoir planifié** :

| Agent | Planification | Résolution | Résultat |
| :-- | --: | --: | :-- |
| 43 | 86 | 166 | **bloc pris** |
| 47 | 95 | 175 | `not_perceived` |
| 41 | 101 | 181 | `not_perceived` |
| 37 | 116 | 196 | `not_perceived` |
| 31 | 123 | 203 | `not_perceived` |
| 39 | 123 | 203 | `not_perceived` |
| 33 | 124 | 204 | `not_perceived` |
| 45 | 125 | 205 | `not_perceived` |
| 51 | 131 | 211 | `not_perceived` |

L'ordre de tick décide **qui** gagne (le premier à planifier), pas **quel bloc** est visé (la proximité).
Les deux questions sont distinctes ; les confondre ferait chercher la cause au mauvais endroit.

### 2.4 Réémission après refus : conséquence, pas cause

Après un `not_perceived`, `MacroActionSystem.CompleteCurrentStep` retire la source épuisée et la macro
choisit la **suivante la plus proche**. D'où les 79 planifications de `Miner` pour 16 blocs : 26
initiales et 53 reprises. La réémission ne crée pas la convergence ; elle en découle.

### 2.5 Voulu ou accidentel

- **Voulu** : le partage de case (Q-08, ADR-010) et l'absence d'arbitrage de bloc (REV-03, option B :
  « enregistrer les conflits, ne pas changer la trajectoire »).
- **Accidentel** : la convergence des cibles. Rien n'écrit « plusieurs agents peuvent viser le même
  bloc ». Elle résulte de deux règles de proximité indépendantes (SYNE : gisement le plus proche ;
  PRISM : source perçue la plus proche) et d'un indice trop large pour distinguer un bloc — rayon 8,
  alors que l'affleurement fait 7 × 7 cases.

## 3. Le vrai coût

| Poste | Mesure | Part du run (50 000 agent-ticks) |
| :-- | --: | --: |
| 10 abandons `macro_stalled` (300 ticks chacun) | **3 000 agent-ticks** | **6,0 %** |
| 53 minages refusés `not_perceived` (80 ticks chacun) | 4 240 agent-ticks | 8,5 % |
| 5 minages refusés `not_adjacent` (80 ticks chacun) | 400 agent-ticks | 0,8 % |
| 8 minages non résolus avant la fin (résolution due entre 503 et 542) | — | — |

Les deux premiers postes se **recouvrent** : les 53 refus sont à l'intérieur des macros qui finissent
par expirer. Il ne faut pas les additionner. Le coût net d'un abandon est la durée de vie de la macro,
300 ticks, dont 80 par tentative ratée.

Avant la voie A, 24 abandons coûtaient 6 469 agent-ticks (12,9 %). Le verrou résiduel coûte donc
**moins de la moitié**.

### 3.1 La ressource : rare ou mal répartie ?

État du monde au tick 499, lu dans le checkpoint final (`world.sqlite`, état `Lifecycle` et `world`) :

| Grandeur | Valeur |
| :-- | --: |
| Blocs de pierre posés par l'affleurement | **16** |
| Blocs minés | 13 |
| Blocs restants dans la roche | **3** : `(98,70,35)`, `(98,72,35)`, `(102,72,35)` |
| Pierre au sol à la fin (`groundItems`) | **0** |
| Unités de pierre portées | **13**, par **12 agents** |
| Agent portant 2 pierres | **agent 43** (dispatchs 86 et 168) |
| Candidats à la pierre | 26 dispatchs, 25 agents |

Réponse : **rare, pas mal répartie**. 16 blocs pour 25 agents, c'est 1,6 candidat par bloc : les
10 abandons sont la file d'attente d'une ressource disputée, pas une distribution défectueuse.
La pierre récoltée est entièrement portée ; rien ne pourrit au sol.
À noter : **un agent porte désormais 2 pierres**, ce qui suffit à `make_stone_head` ; la chaîne reste
à 0 terminée, donc le prochain obstacle de la chaîne est **après** la pierre (établi, manche),
pas la récolte.

## 4. Les 3 blocs non minés

Aucune de ces causes n'est devinée ; chacune vient de la trace ou de l'état final.

| Bloc | Tentatives | Cause mesurée |
| :-- | --: | :-- |
| `(98,70,35)` | 2 (agents 12 et 30, ticks 401 et 402) | **Course `Aller`/macro** : un `Aller` accepté au même tick, avant l'étape de macro, démarre un ordre de déplacement qui continue pendant les 80 ticks du minage. Résolution à 481 et 482 : `not_adjacent`. |
| `(102,72,35)` | 8 (agents 47, 41, 31, 39, 33, 45, 51, 4, ticks 423 à 462) | **Fin de run** : chaque minage se résout 80 ticks plus tard, donc entre 503 et 542. Le run s'arrête au tick 500. Non résolu, pas refusé. |
| `(98,72,35)` | **0** | **Jamais choisi** : perçu à chaque dispatch (`perceived=16`), mais jamais le plus proche. C'est le coin le plus éloigné de l'affleurement. Aucune tentative, donc aucune erreur de minage. |

Deux blocs sur trois sont donc explicables par la course `Aller`/macro et par l'horizon du run ; le
troisième par la règle « le plus proche ». **Aucun des trois n'est inatteignable** : rien dans la trace
ne montre un `path_not_found` sur ces cases.

## 5. Les 311 `Aller` refusés : aucune conséquence durable

La sonde `LIVEX_ALLER_PROBE` (nouvelle, inerte) écrit une ligne par `Aller` reçu : 3 622 lignes,
dont **311 refusées**, chez **24 agents** (2 à 23 refus par agent).

Contrôle par agent : après son **dernier** refus, chaque agent a soit un `Aller` **accepté**, soit une
étape de macro (déplacement ou planification), **sauf 8 agents dont le dernier refus tombe aux ticks
480 à 491** — soit moins de 30 ticks avant la fin du run, l'intervalle de réémission de SYNE
(`PrismCommandRefreshTicks = 30`). Aucun agent ne reste muet au-delà de la fin du run.

Le refus n'est pas mémorisé comme refus durable (`PrismCommandFailureMemory.IsDurableFailure` ignore
`macro_in_flight`), donc il n'écarte aucune cible. **Aucune régression silencieuse.**

## 6. La sonde ajoutée, et la preuve qu'elle est inerte

- `prism/Prism.Host/Ticking/AllerDispatchProbe.cs` (nouveau) : une ligne
  `A tick=.. agent=.. result=accepted|refused`, seulement si `LIVEX_ALLER_PROBE` donne un chemin.
- Un appel dans `CommandDispatchPhase.Execute`, sur les commandes `Aller` uniquement.

Elle ne lit aucun état, n'écrit aucun état et ne prend aucune décision. **Preuve** : le run avec la
sonde rend l'empreinte **`72518191ed201e19`**, identique au run sans elle (voie A), et le même fichier
`/metrics` (`prism_cell_conflicts_total 1269`, `prism_overwritten_pending_actions_total 6`).

## 7. Une seule voie proposée

**Voie unique : fermer la course entre un `Aller` accepté et l'étape de macro qui suit.**

*Justification par les chiffres.* Les 5 refus `not_adjacent` viennent tous des **6 remplacements
`Aller` → `Miner` du même tick** : l'`Aller` est accepté avant l'étape de macro, son ordre de
déplacement continue pendant les 80 ticks du minage, et l'agent n'est plus adjacent à la résolution.
Deux de ces 5 refus coûtent le bloc `(98,70)`, qui resterait sinon miné. C'est la même famille que la
voie A, mais la garde ne couvre que l'action différée, pas l'**ordre de déplacement déjà lancé**.

*Formulation.* Quand une étape de macro planifie une action différée, annuler l'ordre de déplacement
en cours de l'agent (`AgentLifecycleSystem.CancelMoveOrder`). Pas de nouvelle priorité, pas de file,
pas de seuil : une ligne au moment où la macro prend la main.

*Coût.* Environ 6 lignes dans `MacroActionTickPhase` (ou dans `Schedule`) plus un test. Une empreinte
couplée à ré-épingler une seule passe. L'`Aller` annulé est réémis par SYNE au bout de 30 ticks,
comme ceux que la garde refuse.

*Critère de succès.* Sur le run de référence : `not_adjacent` pierre **5 → 0**, `stone` **13 → 14**
(bloc `(98,70)` récupéré), `log` **85 inchangé**, `macro_stalled` **≤ 10**, `prism_overwritten_pending_actions_total`
inchangé (les 6 remplacements restent, ils ne coûtent plus rien), empreinte re-épinglée avec sa cause.

*Ce qu'il ne faut pas faire.* **Ne pas ajouter de réservation de bloc.** Une réservation changerait
qui gagne, pas combien : 16 blocs pour 25 agents, donc 7 agents resteraient sans pierre, et elle
ajouterait un état persistant et une règle de péremption pour gagner au mieux 3 unités. La contention
est le comportement attendu d'une ressource disputée ; c'est la course `Aller`/macro qui est un défaut.

## 8. Question qui appartient au propriétaire

**Contenu : 16 blocs pour 26 dispatchs (25 agents).** Le gain maximal de ce monde est 16 unités, et
13 sont atteintes. Augmenter l'affleurement, en poser un second, ou laisser la rareté : c'est une
décision de pack et de campagne, pas de code. Des trois blocs restants, deux seraient minés avec la
voie proposée et un horizon plus long ; le troisième demande une autre règle de choix.

## 9. Décisions prises ce soir

1. **Diagnostic seul** : aucun code de comportement, aucun seuil, aucun contenu. Une sonde inerte
   ajoutée et prouvée inerte.
2. **Lire l'état final dans le checkpoint** plutôt que d'instrumenter le monde : `world.sqlite` porte
   les blocs restants, la pierre au sol et les inventaires. Aucun code pour cela.
3. **Séparer convergence et gagnant** : la proximité explique la cible, l'ordre de planification
   explique le gagnant. Les mélanger aurait produit la mauvaise recommandation.
4. **Ne pas recommander de réservation** : le gain maximal est de 3 unités, le coût est un état
   persistant et une règle de péremption.

## 10. Fichiers et commandes

- Code : `prism/Prism.Host/Ticking/AllerDispatchProbe.cs` (nouveau, inerte),
  `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` (appel de la sonde).
- Traces **temporaires**, supprimées après relevé : `prism/build/rev56r1` (trace macro complète,
  `PRISM_DEBUG_MACRO=1`, sonde pierre, checkpoint final) et `prism/build/rev56r2` (sonde `Aller`).
- Run de référence :

```
export LIVEX_SESSION_TOKEN=devtoken
LIVEX_STONE_PROBE=".../stone.log" PRISM_DEBUG_MACRO=1 \
  dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll --control-port 8143 \
  --work-dir ".../work" --instance-id rev56r1 --log-dir ".../logs"

PRISM_DEBUG_PRODUCTION=1 \
  dotnet syne/Simulation.Console/bin/Release/net10.0/Simulation.Console.dll \
  --prism-url http://127.0.0.1:8143 --prism-agents 100 --prism-ticks 500 --prism-seed 7 \
  --prism-content-hash 603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1 \
  --prism-content-dir "D:/LIVEX/prism/content/minimal" \
  --config "D:/LIVEX/configs/simulation/full.json" --headless
```

- État final : `POST /control/checkpoint` avec la session, puis lecture de `work/world.sqlite`
  (`checkpoints.host_state` et `world_state`, JSON dont les phases sont en base64).

## 11. La loi du monde : implémentée, mesurée, retirée (12 décembre 2026)

### 11.1 Classification de la voie

- **Loi du monde** — un agent ne peut pas marcher et miner en même temps. Laisser un ordre de
déplacement survivre à l'engagement de l'agent est une incohérence du cadre, pas une préférence
qu'on lui impose.
- **Capacité offerte** — l'agent garde la décision de miner, de renoncer ou de partir ; le cadre
retire seulement l'ordre devenu contradictoire.
- **Règle de comportement refusée** — « préférer le minage au déplacement », « réserver le bloc le
plus proche », « renoncer si un autre est plus près » : aucune de ces règles n'est implémentée.

La voie n'était donc pas une règle de comportement mais une **loi de cohérence du monde**.

### 11.2 Le code et son test

Six lignes dans `prism/Prism.Host/Ticking/MacroActionTickPhase.cs`, branche `execution.Deferred` de
`InvokeActionHandler` : appel de `_lifecycle!.CancelMoveOrder(agentId)` (méthode existante), avec le
commentaire de la loi. Quatre lignes de commentaire, une d'appel, une d'accolade.

Test : `prism/Prism.Host.Tests/MacroStepCancelsMoveOrderTests.cs`. Il incarne un agent devant un
tronc à deux blocs, envoie dans le **même tick** un `Aller` à 6-16 cases et un `ObtenirObjet(log, 1)`
sur le bloc adjacent, puis exige deux choses : le log est acquis une fois (`quantityAcquired = 1`) et
l'ordre `a-move` **ne se termine jamais** (l'agent n'est jamais arrivé). Preuve que le test mord :
ligne commentée, 1 test, **1 échec** (l'ordre arrive et l'agent mine loin de son bloc) ; ligne
remise, **1 réussite**.

### 11.3 La mesure

Trois exécutions du run de référence (500 ticks, `minimal`, graine 7, 100 agents), dont deux
identiques et une avec la portée réduite au minage seul : **même monde**, empreinte
**`e5015daab2e36f82`**, métriques identiques.

| Critère | Avant (`72518191ed201e19`) | Après | Verdict |
| :-- | --: | --: | :-- |
| `not_adjacent` pierre | 5 | **0** | atteint |
| `stone` prélevée | 13 | **12** | **non atteint** (14 demandés) |
| `log` prélevé | 85 | 85 | atteint |
| abandons pierre | 10 | **11** | **non atteint** (≤ 10) |
| chaînes terminées | 0 | 0 | atteint |
| refus (a) hors case / (b) sans perception | 7 / 6 | 10 / 6 | — |
| `source_not_found` | 13 | 16 | — |
| `prism_cell_conflicts_total` | 1269 | 1519 | — |
| `prism_overwritten_pending_actions_total` | 6 | 13 | — |

Deux critères sur cinq manquent : la pierre **perd une unité** et une macro de plus dépasse son
budget. Le correctif ne se garde pas « au cas où » : il a été **retiré** (`git checkout` du fichier,
suppression du test). Un run de vérification après retrait redonne exactement l'état de référence :
`72518191ed201e19`, `stone` 13, `log` 85, refus (a) 7 / (b) 6, conflits 1269, remplacements 6.
Aucun re-épinglage : la valeur épinglée dans `docs/prism/DETERMINISM.md` reste `72518191ed201e19`,
parce qu'aucun code n'est gardé.

### 11.4 Pourquoi le critère n'est pas atteint

L'annulation est cohérente mais **locale** : elle supprime bien les 5 `not_adjacent` mesurés, et ne
convertit pas ce gain en unités. Hypothèse la plus simple, non tracée agent par agent : les 26
dispatchs de pierre se réordonnent (un agent qui ne part plus laisse le bloc à un autre, plus tard),
une unité change de main et une macro de plus franchit la limite des 300 ticks. La contrainte liante
du run est l'**occupation de 80 ticks** d'un bloc, pas le trajet ; retirer un trajet ne rend pas une
occupation.

Une variante plus étroite (annuler pour `Miner` seulement, pas pour les fabrications) a été mesurée :
**même empreinte, mêmes chiffres**. Le sur-ensemble n'était donc pas la cause.

Conséquence pour la suite : la cohérence du monde ne suffit pas à créer de la coordination. Ce qui
manque n'est pas la propreté du cadre mais l'**information sur autrui** (qui exploite quoi). C'est
l'objet du constat `docs/reviews/CONSTAT-COORDINATION-2026-12-12.md`.
