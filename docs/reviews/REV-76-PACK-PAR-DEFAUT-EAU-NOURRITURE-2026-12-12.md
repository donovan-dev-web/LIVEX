# REV-76 — Pack par défaut : eau et nourriture, preuve par run couplé

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Objet** : le contenu de monde par défaut contient de l'eau buvable et de la nourriture ; preuve
par un run couplé réel (graine 7, 2 000 ticks, pile complète) que les agents boivent, mangent,
forment `SecureFood` et exercent `Take`/`Trade`
**Statut** : [FAIT — 28 consommations confirmées, 77 prises au sol, `SecureFood` formé, `Trade`
non exercé ; deux défauts de couplage et un crash d'hôte corrigés ; survie non tenue au-delà du
tick 506, cause tracée, hors périmètre]
**Amont** : [REV-74](REV-74-VERIFICATION-PILE-COMPLETE-2026-12-12.md) (pile complète, 0 `Take`,
0 `SecureFood`), [REV-75](REV-75-RETRAIT-TROIS-SECTIONS-2026-12-12.md)

---

## 1. Constat, avant toute modification

Tout est lu à la source, aucun drapeau de désactivation dans le run.

| Fait | Preuve |
| :-- | :-- |
| Le pack par défaut n'a **aucune nourriture au sol** | `prism/content/minimal/params.json` : pas de clé `initialResources`. Le compilateur de paramètres n'en invente pas. |
| `water` est déclarée buvable | `prism/content/minimal/materials/base.json` : entrée `water`, tag `drinkable` ; `prism/content/minimal/effects/food.json` : `drink_water`, `thirst −300` |
| Les objets comestibles existent | `items` : `wheat` et `flatbread` tagués `edible` ; `eat_flatbread`, `hunger −300`, `energyRecovery 20` |
| **Aucune eau n'était buvable en pratique** | diagnostic SYNE avant correctif : `1 081 gisement(s) dont 0 buvable(s)`. `PrismResourceSites` exigeait `feetZ == block.Z`, alors que la rive est un niveau au-dessus de l'eau |
| **Aucune acquisition de nourriture ne pouvait aboutir** | sonde `LIVEX_STONE_PROBE`, tick 3 : `tag:edible hint=127,136,0 dist=52 result=source_not_found`. `MapApproachCell` envoyait `z=0` ; l'hôte compare l'indice en Manhattan **3D** (`MacroActionSystem.IsWithinHint`) |
| **La faim ne redescendait jamais** | run `runA` (2 000 ticks, contenu seul) : 1 391 décisions `Eat`, faim et soif à 100 chez les 12 agents ; `item_consumed` n'était lu par personne (`CognitionPipeline.StepCoupled` n'applique aucune satisfaction) |

Le constat tient donc en une phrase : le pack ne donnait aucune cible `SecureFood`, l'eau déclarée
n'était atteignable par aucune rive, l'indice d'acquisition était faux en 3D, et la satisfaction
d'une consommation exécutée par PRISM n'était appliquée par aucun chemin SYNE.

---

## 2. Corrections

**Contenu (PRISM, propriétaire du monde)** — `prism/content/minimal/params.json` :

```json
{ "id": "default-flatbread", "item": "flatbread", "quantity": 8, "count": 80, "area": [16, 16, 224, 224] }
```

640 galettes réparties par le flux déterministe de la couche 8, `shelfLifeTicks` 2 400. Aucune
décision de survie n'entre dans SYNE ; aucune vitesse de faim ou de soif n'est touchée. L'eau reste
la mer et les lacs de la génération, avec le tag et l'effet déjà déclarés. `contentHash` du pack :
`603EBB24…B16EE9E1` → `2E117BAC5DFA56A5DB420B4491EADEC30CE083111F9CBF190E51C26EF43DFB7C`.

**Couplage (SYNE)** — trois défauts, chacun nécessaire à la preuve :

1. `syne/Simulation.Console/Integration/PrismResourceSites.cs` : accepter un voisin dont les pieds
   sont à **±1 niveau** du bloc, la règle de `BlockActionSystem.IsAdjacent` (cube 3×3×3) et de
   `ConsumptionSystem.DrinkFromSource`. Test ajouté : `Build_AcceptsARiverBankOneLevelAboveTheWater`.
   Diagnostic après : `1 081 gisement(s) dont 201 buvable(s)`.
2. `syne/Simulation.Console/Program.cs` : `MapApproachCell` porte le **niveau des pieds** de la
   colonne visée (`PrismWorldGrid.TryFeetZ`), plus `z=0`. Sonde après :
   `hint=127,136,38 dist=18 result=ok`.
3. `CognitionPipeline.ApplyExternalConsumption` + suivi `pendingConsumption` dans `Program.cs` : la
   satisfaction du **catalogue SYNE** (30 points par `Eat`/`Drink`) s'applique quand PRISM publie
   `action_completed` pour le `Consommer` émis ; une commande refusée ne rend rien.

**Hôte (PRISM)** — un crash réel trouvé par ce lot : `AgentLifecycleSystem.TakeGroundItem`
levait `InvalidOperationException: Ground-item pickup changed after successful preflight` quand
deux agents prélevaient la même pile dans le même tick, ce que la nourriture au sol rend courant.
Mesuré : `HTTP 500` sur `/data/tick` au **tick 614** du premier run de 2 000 ticks. La course rend
maintenant `item_missing` (refus attribué à la commande) ; un échec d'inventaire rend la pile au
sol (`capacity_reached`). Le run complet passe ensuite (2 000/2 000).

---

## 3. Preuve par run réel

| Élément | Valeur |
| :-- | :-- |
| Hôte PRISM | `prism/content/minimal`, graine 7, 256 × 256, `--headless`, hash `2E117BAC…DFB7C` |
| SYNE | 12 agents, **2 000 ticks**, graine 7, `--prism-ticks-per-second 0`, production `stone_pickaxe,chest,wooden_bucket,stone_hoe,furnace` |
| Drapeaux de désactivation | **aucun** |
| Version moteur | `0.21.0`, contrat d'observabilité `0.10.0` |
| Runs | A et B identiques (déterminisme) ; C de 600 ticks pour la comparaison REV-74 |
| Flux capturés | observabilité SYNE `ws://127.0.0.1:5180/` (2 000 snapshots) et lecture PRISM `ws://127.0.0.1:5392/data/read` (2 000 `tick_result`) |

### 3.1 Ils boivent et ils mangent

**28 `item_consumed` confirmés par PRISM**, tous entre les ticks 100 et 506 :

| Agent | Objet | Source | Effet | Nombre |
| :-- | :-- | :-- | :-- | --: |
| 5 | `flatbread` (item 2) | `item` | `hunger −300`, `energyRecovery 20` | 1 |
| 6 | `flatbread` | `item` | idem | 7 |
| 8 | `flatbread` | `item` | idem | 3 |
| 9 | `flatbread` | `item` | idem | 3 |
| 10 | `flatbread` | `item` | idem | 2 |
| 11 | `flatbread` | `item` | idem | 3 |
| 6 | `water` (matériau 14) | `source` | `thirst −300` | 9 |

La faim et la soif **redescendent** : au tick 506, minimum sur les 12 agents `hunger 43`,
`thirst 35,1` (tick 400 : `50` / `50,9`). Preuve que la satisfaction est appliquée : elle baisse au
tick où PRISM confirme, pas à l'émission.

### 3.2 Ils forment `SecureFood` et prennent au sol

- Intentions du run : `SecureFood = 585`, `Take = 202`, `Eat = 921`, `Drink = 100`.
- Plans adoptés dès le tick 3 : `SecureFood@node:resource-food-51` →
  `[SecureFood (current), Take (pending)]` (agent 7) ; mêmes plans pour les agents 2 à 12.
- **77 étapes `Take` exécutées** par les macros PRISM (`macro_step_completed`, `quantityAcquired 1`),
  par exemple tick 10 : agents 5 et 6, `{step: "Take", quantityAcquired: 1}`. Les 19 `flatbread`
  consommés ensuite prouvent que la prise a bien rempli l'inventaire.
- Aucun `Trade` : voir §4.

### 3.3 Le run va au bout

`SYNE — boucle couplée terminée : 2000/2000 ticks OK`, `syne_exit=0`, **zéro HTTP 500** dans
`host.log`. Empreinte couplée **`c81d8526a8a8bb78`** (run A) et **`c81d8526a8a8bb78`** (run B) :
même graine, même contenu, même horizon → même état final, compteurs identiques.

---

## 4. `Trade` : zéro, et pourquoi

`Trade` n'est pas exercé. Le run émet **145 `Request` et 43 `Response`** (600 ticks) / **706 et 172**
(2 000 ticks) — de la communication, pas du troc. Aucune commande `Echanger` n'est partie vers PRISM
(les kinds réellement émis sont `Aller`, `Consommer`, `ObtenirObjet`, `FabriquerMacro`, `Incarner`,
plus les macros de prospection). Cause lue dans le code, pas supposée : le désir `Trade` n'est
produit que par `CognitionPipeline.Exchanges` quand un besoin est déclenché **et** qu'une offre
reçue porte un objet qui le satisfait (`offeredProfile.SatisfiesHunger/SatisfiesThirst`) ; aucune
offre de ce type n'a été émise pendant les fenêtres où la faim dominait, et la négociation
d'échange (REV-19) reste donc sans objet. Rien n'a été bricolé pour la forcer : `SecureFood` et
`Take` sortent du contenu, `Trade` demande une offre utile qu'aucun agent n'a faite.

---

## 5. Coordination, comparaison avec REV-74

Les deux runs durent 600 ticks, mais **les listes d'objectifs de production diffèrent** (REV-74 :
défaut `stone_pickaxe` ; ici : cinq objectifs explicites) : la production et les trajectoires ne
sont donc pas comparables ligne à ligne. Le reste l'est.

| Métrique (600 ticks) | REV-74 (`0.20.0`) | REV-76 (`0.21.0`) |
| :-- | :-- | :-- |
| `plan_changed` | 425 | 292 (256 adoptés, 36 avancés) |
| `message_sent` / relayés / reçus | 257 / 143 / 268 | 188 / 50 (45 à 1 saut, 5 à 2) / 87 |
| `group_formed` | tick 130, membres 3,4,5, cohésion 33,02 | tick 180, membres 3,4,5,8, cohésion 7,41 |
| `group_dissolved` | tick 240 (durée 110) | tick 190 (durée 10) |
| `group_decision` | 11 | 1 (`Explore`, consensus 0,69) |
| `production_engagement` | 7 128 | 5 978 |
| fabrications PRISM | 22 | 13 |
| `Take` / `Trade` (désirs) | 0 / 0 | 202 / 0 ; **77 prises exécutées** |
| `SecureFood` | 0 | 585 |
| `item_consumed` | non mesuré | **28** |
| Faim/soif au tick 599 | 100 / 100 partout | agent 6 : 89,5 / 100 ; 11 agents : 100 |
| Empreinte couplée | `629b4be2c5b1e00b` | `fa86a9baa166ace1` |

**Coordination au run de 2 000 ticks** : 298 `plan_changed`, 878 `message_sent` (679 à 0 saut,
178 à 1, 21 à 2), 366 reçus, **112 engagements distincts créés** (9 322 observations agent-tick,
**tous `Pending`** au dernier tick — l'échéance de 100 ticks est postérieure à la dernière création),
1 groupe formé et dissous, 19 978 traces `production_engagement`, 407 commandes émises, 560
`action_completed`. On ne conclut pas à l'émergence : ces compteurs décrivent un run, pas une
propriété générale.

**Ce que la comparaison ne prouve pas** : ni une hausse de la coordination, ni une survie tenue. Le
groupe se forme plus tard et vit moins longtemps ; les messages baissent. Seule la chaîne de survie
change qualitativement (0 → 28 consommations, 0 → 77 prises, 0 → 585 intentions `SecureFood`).

---

## 6. Ce qui ne tient pas : la survie s'arrête au tick 506

Honnêteté du relevé : **après le tick 506, plus aucune consommation** ; au tick **620**, les 12
agents sont à `hunger 100`, `thirst 100`, et ils y restent jusqu'au tick 1 999. Le contenu n'est pas
en cause : les 1 081 gisements et 640 galettes sont toujours là. La trace dit autre chose :

- 23 928 décisions, mais **407 commandes seulement** : seuls les kinds traduisibles partent
  (`SeekFood` → `ObtenirObjet`, `Explore`/`SeekFood` → `Aller`, `Eat`/`Drink` → `Consommer`), et
  `Socialize` (11 547 décisions) n'a aucune commande ; 1 454 commandes identiques ne sont pas
  réémises avant la fenêtre de 30 ticks.
- Les ordres de marche sont interrompus : **29 `action_failed:path_interrupted`** avec un
  `stepsRemaining` encore élevé (par exemple tick 25, agent 9 : cible `100,71,35`, 90 pas restants),
  et 27 `action_already_active` ; les agents ne parcourent que 1 140 déplacements en 2 000 ticks.
- Résultat mesuré : une fois les 8 galettes de la pile initiale mangées, les agents n'atteignent
  plus les piles suivantes.

Ce défaut de **suivi de chemin et de réémission en mode couplé** est antérieur à ce lot (REV-74 :
22 fabrications, 0 prise, besoins à 100) et n'est pas un défaut de contenu. Il n'est pas corrigé
ici : le lot demandait le contenu et la preuve de la chaîne, pas la refonte du pathfinding. Suite à
ouvrir : `path_interrupted` sur ordre macro, et politique de réémission quand la cible reste loin.

---

## 7. Déterminisme et version

| Valeur | Avant (`0.20.0`) | Après (`0.21.0`) |
| :-- | :-- | :-- |
| Empreinte couplée 2 000 ticks, graine 7 | `5e1e5f8425934889` (contenu seul) | **`c81d8526a8a8bb78`** (A et B, identiques) |
| Empreinte de perception (25 entités, 200 ticks, graine 12345) | `0x1154163047aa036c` | `0x1154163047aa036c` (inchangée, test) |
| `stateChecksum` CLI 100 agents × 200 ticks, graine 12345 | `0x9b1846106418c88b` | `0x9b1846106418c88b` (deux dossiers distincts) |
| `stateChecksum` avec `--disable salience` | `0x76d81287deaade07` | `0x76d81287deaade07` |

Les quatre points corrigés ne sont lus que par le chemin couplé : les pins locaux ne bougent pas.
La trajectoire couplée, elle, change volontairement (consommation satisfaite, indice 3D, rives
buvables) → **`engineVersion` 0.20.0 → 0.21.0** (`syne/Directory.Build.props`, `syne/component.json`),
conformément à `VERSIONING.md` §2 (toute altération de trajectoire impose au moins MINOR). Aucun
autre pin n'est recalculé.

**Ablation** : `--disable salience` reste `0x76d81287deaade07`, identique à la référence — le
mécanisme de saillance n'est pas touché par ce lot.

---

## 8. Vérifications

| Contrôle | Résultat |
| :-- | :-- |
| Build SYNE Release | 0 avertissement, 0 erreur |
| Build PRISM Release | 0 avertissement, 0 erreur |
| Tests SYNE | **878/878** (631 Core, 247 Console), 0 échec |
| Tests PRISM | **505/505** (25 Contracts, 9 Architecture, 268 Core, 104 Viewer, 99 Host), 0 échec |
| `scripts/release/check_versions.py` | sortie 0 (`syne` 0.21.0) |
| `scripts/check_docs.py` | sortie 0, « Aucun écart bloquant », 251 dettes signalées |
| Run couplé 2 000 ticks | 2 000/2 000, exit 0, 0 HTTP 500 |

---

## 9. Décisions prises, et réversibles

Les décisions de Donovan (eau douce/salée, densité, durée de run) ne sont pas tranchées. Choix le
plus simple qui rend le run jouable, et il est réversible sans code :

| Choix | Valeur | Pourquoi | Revenir en arrière |
| :-- | :-- | :-- | :-- |
| Nourriture de départ | 80 piles × 8 `flatbread` (640) | 12 agents × 2 000 ticks × 0,5 point = 12 000 points ; 30 points par `Eat` → ~400 consommations, 60 % de marge | éditer ou retirer `initialResources` |
| Eau | génération existante, rive à ±1 niveau | aucune ressource nouvelle, aucune décision de survie dans SYNE | changer `water`/`effects` ou la génération |
| Horizon de référence | 2 000 ticks, graine 7 | demande du lot | changer `--prism-ticks` |

---

## 10. Fichiers touchés

- `prism/content/minimal/params.json` — `initialResources` (640 galettes).
- `prism/Prism.Core/World/AgentLifecycleSystem.cs` — prise concurrente : `item_missing`, pile rendue.
- `syne/Simulation.Console/Integration/PrismResourceSites.cs` — rive ±1 niveau.
- `syne/Simulation.Console.Tests/PrismResourceSitesTests.cs` — test de la rive.
- `syne/Simulation.Console/Program.cs` — `prismGrid`, `MapApproachCell` en 3D, `pendingConsumption`.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Coupled.cs` — `ApplyExternalConsumption`.
- `syne/Directory.Build.props`, `syne/component.json` — 0.21.0.
- `syne/Simulation.Core/Observability/ObservabilityContract.cs` — historique du bump.
- `docs/prism/CONTENT_SPEC.md` §5.1, `docs/prism/MANUAL_RUN.md` §5.1,
  `docs/prism/WORLD_GENERATION.md` couche 8, `docs/prism/CHANGELOG.md`.
- `docs/syne/CHANGELOG.md`, `docs/syne/API_CONTRACTS.md`, `docs/syne/COGNITIVE_ARCHITECTURE.md`.

## 11. Suite

1. `path_interrupted` en mode couplé : un ordre macro interrompu ne devrait pas laisser l'agent
   immobile pendant que sa faim monte ; tracer l'ordre remplacé et la cible.
2. `Trade` : la négociation existe, mais aucune offre utile n'est émise ; instrumenter les offres
   refusées avant de conclure quoi que ce soit sur l'échange.
3. La survie ne tient pas 2 000 ticks avec ce contenu : à rouvrir quand (1) est corrigé, sans
   toucher aux vitesses de faim/soif.

> **Suite traitée (REV-77, 12 décembre 2026)** : les points 1 et 3 sont corrigés à la racine —
> deux autorités de déplacement sur le même corps (`Aller` différé ré-exécuté, macro qui
> n'annule pas la marche), poursuite sans destination gardée comme objectif, `source_not_found`
> qui ne révisait pas la croyance. Voir `docs/reviews/REV-77-SUIVI-DE-CHEMIN-2026-12-12.md`.
> Le point 2 (`Trade`) n'est pas traité : il reste à instrumenter.
