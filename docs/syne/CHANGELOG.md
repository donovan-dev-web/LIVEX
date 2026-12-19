### Changed — **recalage du scénario G5 500 ticks après le correctif du saut de prélèvement (REV-93 § 14)** — engineVersion inchangé

- Sur `22b2aed`, sans autre changement, deux mesures identiques donnent **`6f2bd59da5310f66`** (49 450 décisions dont 48 963 ciblées, 7 728 commandes, 39 chaînes `[chest, stone_hoe, wooden_bucket]`, 4 abandons, 207 fabrications, log 121 / stone 81, `source_not_found` durable 134, cibles écartées 106) contre `7a36720ea1a6fffe` avant (49 450 décisions, 7 715 commandes, 36 chaînes, 10 abandons, 193 fabrications, log 117 / stone 77). Aucun code ni configuration modifiés ; `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés.

### Fixed — **pas de prélèvement sauté sur une matière réservée par un pas suivant (REV-93 § 14)** — engineVersion inchangé

- Le contrôle de saut d'une étape `Gather` compare désormais la quantité portée à ce que l'étape et les pas suivants réservent déjà (`PrismProductionExecutive.RequiredGather` : entrées des fabrications à venir, moins leurs sorties du même objet et les prélèvements ultérieurs du même objet). Un agent qui porte 1 pierre pour une fabrication qui en demande 2 ne saute plus `Gather stone 1` : la fabrication ne repart plus en `input_missing`. Aucune pondération, aucun seuil, aucune règle de comportement ; les mécanismes de l'étape 2 et le verrouillage du but ne sont pas touchés. Test ajouté : `TryNext_DoesNotSkipAGatherWhenCarriedItemIsReservedByALaterCraft`.
- **Mesures (deux passes identiques par run)** : `full.json` 500 ticks `input_missing` 143 → **0**, abandons 12 → **5**, chaînes 5 → **8** (`stone_hoe`), fabrications 191 → **204**, log 93 / stone 97 ; empreinte `6e19d36b3d81ddd1` → **`06dddb76c9f87980`** (49 450 décisions, 7 809 commandes). Run 2 000 ticks (5 objectifs) : `input_missing` 0, abandons 41 → **4**, chaînes 58 → **66** (`chest`, `stone_hoe`, `wooden_bucket`), fabrications 306 → **352**, 35 plantations / 16 récoltes, log 164 / stone 172 ; empreinte `93ba7a4a4936772a` → **`7cbb1f95c2fbe7ba`** (199 450 décisions, 53 744 commandes). G5 500 ticks recalé au commit de recalage (`6f2bd59da5310f66`). `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés ; PRISM non modifié.
- **Tests** : SYNE **942/942** (Core 662, Console 280) ; `ScaleTargetsTests.FiveHundredEntities_StayAboveRegressionFloor` passe en série complète ; `scripts/check_docs.py` code 0.

### Added — **tests des mécanismes des expériences E5, E7, E6 et tentative E2 (REV-147, 18 décembre 2026)**

- Tests `ExperimentPerturbationTests` et `ExperimentEconomyTests` dans `Simulation.Console.Tests`, sur les packs réels (`Prism.Host` ajouté en référence de test ; PRISM, ECHOS, Launcher et packs inchangés) : E5 sécheresse unique au tick 10 000 (2 688 blocs d'eau avant, `blocksChanged = 2688`, 0 après, reprise du checkpoint au tick 10 000 sans rejeu, 10 001 ticks en 12,99 s) ; E7 mur tick 0 `fill` 16 384 blocs et corridor tick 5 000 `clear` 4 096 blocs, 12 288 blocs restants, 2 événements exactement, perception et occlusion non touchées (5 002 ticks en 7,24 s) ; E6 surcouche 0.6 / 0.8 / seuil 45, une seule surcouche E6, abondant ×4 par objet (432 unités / 800 poids contre 2 000 de capacité cumulée, 160 piles / 432 unités générées à la graine 1601 contre 40 / 108) ; E2 tentative comportementale : `Trade` évalué 29 fois, jamais retenu, 0 offre, 0 règlement, blocage d'arbitrage consigné dans `docs/experiments/E2-COMMERCE.md` §11. Aucun code de production SYNE modifié ; aucune campagne. Tests Release SYNE : Core 656/656, Console 279/279.

### Changed — **le récit mémorisé du terrain porte son libellé (REV-99, 13 décembre 2026)** — engineVersion 0.32.0

- Le contenu mémorisé d'une observation de terrain est désormais `type|entité|x.xx|y.yy|conf|libellé`,
  **pour tous les types** et pas seulement l'agriculture. Sans le libellé, un souvenir de parcelle ne
  portait ni libellé ni niveau `z` et `FillFromMemory` ne pouvait pas le reconstruire — alors qu'il
  reconstruit déjà le repère, la nourriture et l'eau. Effet mesuré (600 ticks, graine 23) : délibérations
  sans croyance agricole 267 → 0 (agent 1), 284 → 4 (agent 5). Le champ est **ajouté en fin** : un récit
  antérieur (cinq champs) reste lisible, il n'est simplement pas reconstruit. L'empreinte de perception
  épinglée est recalée (`0x67b8fcc909665b19` → `0xc541fa8de3bd75fb`) ; la version du format suit au
  §3 de `VERSIONING.md`. Coût de mémoire et de traces : non mesuré.

### Added — **la graine devient atteignable : le désir agricole a une entrée (REV-93, 13 décembre 2026)** — engineVersion 0.31.0

- REV-92 avait câblé `Cultivate` et mesuré **0 décision** : aucun agent ne porte de graine, et rien ne
  demandait d'en obtenir. La graine est maintenant un **moyen** de la même intention : quand l'agent ne
  porte pas de graine mais **croit** un bloc dont le pack déclare un produit de graine (fait
  `seed-<x>-<y>-<z>`, lu par `PrismContentMaterials.LoadSeedSources`), la cible de `Cultivate` est ce bloc
  et le pont émet `ObtenirObjet { item: "wheat_seed", hint }`. La macro est exécutée par l'hôte ; une fois
  la graine en main, la cible redevient la parcelle et le pont émet `Cultiver{ parcel }`. Toujours aucune
  règle de comportement : le désir concourt dans la même formule d'utilité et peut perdre. Rapport :
  `docs/reviews/REV-93-GRAINE-2026-12-13.md`. PRISM inchangé.

### Added — **l'agriculture entre dans SYNE : désir `Cultivate` et commande `Cultiver` (REV-92, 13 décembre 2026)** — engineVersion 0.30.0

- Le monde savait tout faire (sol labourrable, blé à quatre stades, récolte mangeable, macro `Cultiver`) ;
  la cognition ne demandait jamais rien. Un désir **instrumental** `Cultivate` est ajouté : il naît de
  deux faits, **une graine portée** (`wheat_seed`, inventaire observé) et **une parcelle crue** (sol
  labourrable perçu, publié par `PrismObservationMapper` comme fait `parcel-<x>-<y>-<z>`), et il est
  évalué par la formule d'utilité comme les autres — bénéfice de faim, coût de déplacement, risque de
  flétrissement. Aucune règle « si faim > X alors planter » : la faim est un besoin, la terre et la
  graine sont des connaissances. Le pont traduit la cible en `Cultiver{ parcel }` ; l'hôte laboure, sème,
  attend et récolte, et choisit la graine portée. Mesure et rapport :
  `docs/reviews/REV-92-AGRICULTURE-SYNE-2026-12-13.md`. PRISM inchangé.

### Fixed — **une cible de recherche hors composante devient une marche vers la case la plus proche (REV-86, 13 décembre 2026)** — engineVersion 0.29.0

- Le pont ne change pas : l'agent évalue, pèse et choisit comme avant. C'est l'hôte qui honore un
  `Aller` impossible en visant la case atteignable la plus proche de la cible demandée. Effet mesuré
  sur la graine 23 : `path_budget_exceeded` 312 → 0, repas 325 → 381, `Drink` 2 133 → 2 716, la
  survie reste non tenue (agents 1, 5 et 9 à 100). Rapport :
  `docs/reviews/REV-86-COMPOSANTE-2026-12-13.md`.

# CHANGELOG — SYNE

**Composant** : SYNE
**Statut** : [DRAFT]
**Dernière mise à jour** : 19 décembre 2026
**Dépend de** : `../../VERSIONING.md`

Format : [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versionnement : SemVer (`syne-vX.Y.Z`).

## [Unreleased]

### Changed — **loi « manger exige de la nourriture » : un agent ne mange que s'il retire une galette (REV-93 § 17)** — engineVersion inchangé

- **Correctif** : `PrismConsumptionGate` impose deux conditions. `Program.cs:2200` n'enregistre la consommation en attente que pour une commande `Consommer` (`command.Kind == "Consommer"` et désir `Eat`/`Drink`) ; un `Eat` sans aliment porté traduit en `ObtenirObjet` n'entre plus dans `pendingConsumption`. `Program.cs:2485` exige un `item_consumed` réel lié au `commandId`, et `Program.cs:2504` n'appelle `ApplyExternalConsumption` pour un `Eat` que s'il est présent ; `Drink` garde son chemin. Aucune décision, aucun seuil, aucune pondération, aucune condition de planification ou de faisabilité modifiés ; `Aller:macro_in_flight` sur `SeekWater` et PRISM inchangés.
- **Sonde** : `LIVEX_CONSUMPTION_PROBE` (lecture seule) ne compte plus aucune application sans `item_consumed` : `full.json` 500 **1 170 applications, 1 170 repas réels, 841 sous 50, 0 sans `item_consumed`** ; run 2 000 **2 638 applications, 2 638 repas réels, 1 609 sous 50, 0 sans `item_consumed`** (contre 2 506 repas réels et 287 applications indues au § 16). Journaux de sonde identiques sur deux passes (`cmp` 0).
- **Mesures (deux passes identiques par scénario)** : `full.json` 500 `06dddb76c9f87980` → **`3779779060bdff5f`** (49 450 décisions, 7 922 commandes, 9 chaînes `[stone_hoe]`, 5 abandons, 204 fabrications, log 96 / stone 95, `source_not_found` durable 336 ; faim/soif t499 65,32/25 et 93,19/81). Run 2 000 `7cbb1f95c2fbe7ba` → **`a4549cd9be8ca3c0`** (199 450 décisions dont 191 212 ciblées, 52 247 commandes, 66 chaînes `[chest, stone_hoe, stone_pickaxe, wooden_bucket]`, 7 abandons, 351 fabrications, 32 plantations / 17 récoltes, log 164 / stone 174, `source_not_found` durable 891, `item_consumed` 4 119 ; faim moyenne 63,80 / 79,30 / 81,03 / 87,71 et soif 92,68 / 93,23 / 97,97 / 95,39 aux ticks 499/999/1 499/1 999, à 100 : faim 22/53/62/79, soif 84/86/96/89). Garde franchie : 66 chaînes contre 66 (perte 0) et faim moyenne t1 999 87,71 contre 90,68 (-2,97). Refus nommés principaux : `ObtenirObjet:action_already_active` 8 967, `Cultiver:action_already_active` 2 167, `Planter:no_water` 1 320, `Cultiver:no_water` 1 320, `ObtenirObjet:source_not_found` 939, `Aller:macro_in_flight` 221, `Cultiver:not_adjacent` 106, `Labourer:not_adjacent` 105, `Cultiver:not_perceived` 62, `Cultiver:macro_stalled` 30, `Cultiver:invalid_payload` 3.
- **Mesures et vérifications** : `contentHash`, PRISM et graine 23 (1 pile de garantie en composante 0) inchangés ; G5 500 non remesuré ; test ciblé `PrismConsumptionGateTests` (non-enregistrement d'un `Eat` en `ObtenirObjet`, exigence d'`item_consumed`) ; tests SYNE Release **952/952** (Core 662, Console 290) ; `scripts/check_docs.py` code 0. Reste à trancher : recalage éventuel du G5 500, même garde pour `Drink`, et lecture de la baisse de soif en fin de run. Rapport : `docs/reviews/REV-93-GRAINE-2026-12-13.md` § 17.

### Changed — **sonde de consommation en lecture seule (REV-93 § 16)** — engineVersion inchangé

- **Constat** : sur le run 2 000 ticks (`7cbb1f95c2fbe7ba`), la sonde compte 2 793 applications de faim : 2 506 repas réels (`Consommer Eat`, `item_consumed=1`, dont 1 606 sous 50) et 287 applications `ObtenirObjet` sans `item_consumed` (173 baisses réelles dont 149 sous 50, 37 doubles baisses avec un `Consommer` réel, 114 applications nulles sur une faim déjà à 0). Les 287 ne retirent aucune galette : 136 gardent l'inventaire stable, 151 partagent leur tick avec un `Consommer` réel qui, lui, retire la galette ; aucun cas ne baisse sans `Consommer`. Ce ne sont donc pas des repas mal journalisés mais une récupération de faim indue : `Program.cs:2202` enregistre toute décision `Eat` dans `pendingConsumption` sans vérifier `command.Kind == "Consommer"`, et `Program.cs:2505` solde cette attente sur `action_completed` d'un `ObtenirObjet` émis par `PrismDecisionCommandMapper.cs:314` ; `CognitionPipeline.Coupled.cs:132` appelle alors `RecoverHunger` (30), que `BodyNeeds.cs:158` clampe à 0. Voie locale `ActionExecutor.cs:175` non observée dans le run couplé.
- **Sonde** : `ConsumptionProbe` (`LIVEX_CONSUMPTION_PROBE=<fichier>`), lecture seule, sans aucun effet drapeau absent ; écrit une ligne `DROP` par application (tick, agent, chemin, action, décision, état, cible, commande, événement, `item_consumed`, faim avant/après, galettes avant/après) et un `SUMMARY` qui compte les deux voies séparément. Points d'accroche : `Program.cs:1345/1791/2202/2485/2767`, `CognitionPipeline.Coupled.cs:128-140`, `NeedsProbe`. Aucune décision, aucun seuil, aucune pondération, aucune condition de planification modifiés ; PRISM inchangé.
- **Empreintes** : deux passes identiques par run, journaux de sonde identiques (`cmp` 0) : `full.json` 500 `06dddb76c9f87980` (1 261 applications dont 1 160 repas et 101 `ObtenirObjet`), run 2 000 `7cbb1f95c2fbe7ba` (199 450 décisions, 53 744 commandes, 66 chaînes, 4 abandons, 352 fabrications). Moyennes de faim/soif inchangées (faim 60,35 / 81,92 / 88,48 / 90,68 ; soif 88,28 / 97,07 / 98,29 / 99,74 aux ticks 499/999/1 499/1 999). Mesure corrigée : **2 506 repas réels dont 1 606 sous 50** (au lieu de 2 793 / 1 869 avec les 287). Le correctif comportemental n'est pas appliqué (il déplacerait les empreintes) : arbitrage Donovan demandé. Tests SYNE Release **942/942** (Core 662, Console 280) ; `scripts/check_docs.py` code 0. Rapport : `docs/reviews/REV-93-GRAINE-2026-12-13.md` § 16.

### Changed — **agriculture débloquée (faisabilité, houe) et retrait de `criticalThirst` (REV-93 § 10)** — engineVersion inchangé

- **Constat** : 7 425 évaluations `Cultivate` barrées par `HorizonTicks` (max 141,857 contre un délai déclaré de 150–177 ticks), puis 40 refus `Cultiver:tool_missing` par hystérésis de `Cultivate` après acquisition de la graine sans houe ; 1 009 refus `Planter:no_water` restent ouverts.
- **Correctifs** : `FeasibilityLaw.SurvivalHorizonTicks` (énergie restante / `MoveEnergyCost`, utilisé seulement pour les bénéfices différés) ; `BenefitDelayTicks["Cultivate"]` 150 → **450** ; `AgriculturalDesires.CanAct` filtre `hysteresisReference`, `BuildGoal`, `ActiveGoals` et l'intention conservée. `criticalThirst` câblé dans `InterruptionTrigger` mesuré négatif (G5 500 : 26 chaînes [chest, wooden_bucket], 117 fabrications contre 36 / 193) puis retiré : seuil configurable, validation, branche soif et tests supprimés ; `BodyNeeds.CriticalThirst` (90) reste pour `IsCritical`/`BirthSystem`.
- **Mesures (2 000 ticks, `full.json` + 5 objectifs, graine 7, 100 agents)** : **20 plantations / 13 récoltes** contre 0 / 0, 58 chaînes contre 60, 41 abandons contre 12, log 149 / stone 140 contre 119 / 192, 306 fabrications contre 208, `source_not_found` durable 394 contre 1 239, cibles écartées 347 contre 1 144, décisions ciblées 195 538 [SeekFood 60 320, Produce 49 348, SeekWater 28 619, Cultivate 28 163, Socialize 18 103], faim 90,7 / 81 à 100 contre 87,3 / 78, soif 96,3 / 91 contre 98,3 / 93.
- **Empreintes et tests** : référence `full.json` 500 ticks `e35350ca9c15c84c` → **`6e19d36b3d81ddd1`** (18 → 5 chaînes, 243 → 191 fabrications) ; G5 500 `438af576bdc2d5cc` → **`7a36720ea1a6fffe`** (38 → 36 chaînes, 153 → 193 fabrications) ; run 2 000 `2e8c6ee434bfe6a5` → **`7552dd605a815982`** (trois mesures identiques). `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés. Tests SYNE Release **941/941** (Core 662, Console 279 ; +4 tests) ; PRISM non rejoué, code inchangé.

### Fixed — **recul de production du 19 décembre corrigé : la soif ne déclenche plus le bonus critique global (REV-93 § 9)** — engineVersion inchangé

- **Cause unique** : `BodyNeeds.IsCriticalFor` retenait `Thirst > criticalThirst` (défaut 85) ; presque tous les agents étaient donc critiques en permanence, et `UrgencyEvaluator.UrgencyOf` ajoute +10 à **tout** désir quand `IsCriticalFor(actions.Interruption)` est vrai. `Rest` passait à 46,84 contre `Produce` non aligné à 46,75 ; `SeekFood` et `Socialize` passaient devant. `InterruptionTrigger` ne traite ni la soif ni `Drink` : le seuil n'agissait que par ce bonus global. PRISM n'est pas la cause (37 récoltes de production en `source_not_found`, `perceived=0` partout sauf 1 log).
- **Correctif** : `IsCriticalFor` ne retient plus que l'énergie et la faim (`Energy < CriticalEnergy || Hunger > CriticalHunger`). `criticalThirst` reste déclaré et validé ; commentaire XML ajouté. Test `Urgency_ThirstAlone_DoesNotTriggerCriticalBonus` dans `UtilityEvaluatorTests` (SeekWater à soif 80 contre 95 : écart < 4). Variante rejetée : borner le bonus critique au désir porteur (31 chaînes, 135 fabrications à 500 ticks, insuffisant face à 37 / 161 par retrait de la soif).
- **Mesures (2 000 ticks, `full.json` + 5 objectifs, graine 7, 100 agents)** : 60 chaînes contre 28 [chest, furnace, stone_hoe, stone_pickaxe, wooden_bucket contre chest, wooden_bucket], 12 abandons contre 4, prélèvements log 119 / stone 192 contre 90 / 81, fabrications 208 contre 120 ; `source_not_found` 1 332 (durable 1 239) contre 1 467 (1 374), cibles écartées 1 144 contre 1 259, commandes 58 536 contre 46 196, `item_consumed` 4 331 contre 4 803 ; décisions ciblées 174 059 [SeekFood 79 918, Produce 37 211, SeekWater 21 292, Rest 19 506, Socialize 19 041] contre 143 843 [SeekFood 65 177, Rest 55 241, Socialize 30 081, SeekWater 23 380, Produce 13 134]. Empreinte `2e8c6ee434bfe6a5` contre `8c26d9460dcd12ee`.
- **Survie** : la faim et la soif montent après le correctif (faim 100 : 78 agents, soif 100 : 93 au tick 1999 contre 60 / 88) ; point ouvert, pas un acquis. Agriculture, budget de 50 ms et instrumentation des échanges non touchés.
- **Empreintes et tests** : référence `full.json` `87c239645d919abd` → **`e35350ca9c15c84c`** (49 450 décisions, 7 032 commandes, 18 chaînes, 243 fabrications) ; G5 `a1ab393458283fb7` → **`438af576bdc2d5cc`** (49 450 décisions, 7 367 commandes, 38 chaînes, 153 fabrications) ; run 2 000 `8c26d9460dcd12ee` → **`2e8c6ee434bfe6a5`**. `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés. Tests SYNE Release **937/937** (Core 658, Console 279) ; PRISM non rejoué, code inchangé.

### Changed — **passe technique du 19 décembre 2026 : croyances purgées (voie 1), production et survie corrigées, stock initial de 3 336 galettes** — engineVersion inchangé

- **Croyances (voie 1 acceptée)** : `Belief.Tick` purge les croyances expirées ; leur disparition change la réobservation (`ApplyObservation`/`ApplyEvidence` n'utilisent plus une expirée comme prior), donc l'empreinte G5 passe de `3b9be7371b73c000` à **`a1ab393458283fb7`** et les fixtures sont recalées. Run complet 2 000 ticks : croyances 805 405 → **110 985** au tick 1999 (112 431 dès le tick 499), expirées 444 477 → **0**, `radius` 53 010 → **0**, checkpoints 264,7 → **59,19 Mo** ; décision 125,0 → **72,2 ms/tick**, application 53,8 → **36,2 ms/tick**, coût propre 178,8 → **108,4 ms/tick** (−39,4 %).
- **Production (pont SYNE + PRISM)** : validation de cible avant armement, case d'approche et réservation, rafraîchissement/retrait des sites minés, cooldown sur tous les refus de source ; `PrismResourceSites.Remove`/`RemoveByApproach` et cooldown sur tous les refus de collecte. `Consommer` est retiré de `lastCommands` ; `pendingConsumption` n'est appliqué que sur `IsMacroFinished` et nettoyé sur `action_failed`.
- **Survie** : `criticalThirst` (défaut 85, constante 90) entre dans `BodyNeeds.IsCriticalFor` ; `EnergyCost` puis `EnergyRecovery` entrent dans `ApplyExternalConsumption` (`eat` 0,2/2,0, `drink` 0,2/1,0). Taux de faim/soif inchangés (0,5 / 0,7).
- **Pack minimal (PRISM)** : 417 piles × 8 = **3 336 galettes** (3 344 au ledger avec la garantie de 8 unités) ; `InitialGroundResourceGenerator` filtre les ressources initiales sur les composantes peuplées ; furnace gardé à 8 pierres. L'agriculture reste la voie de pérennité hors run borné.
- **Mesure et écarts** : 0 décès, 100/100 esprits sur 2 000 ticks ; 2 640 galettes et 2 163 boissons consommées (4 803 `item_consumed`), mais faim 100 pour 60 agents et soif 100 pour 88 agents au tick 1999 ; **production en recul** (28 chaînes contre 41, `source_not_found` 1 467 contre 338, 0 outil/workbench/furnace) ; énergie figée à 100 malgré le correctif. Détail : `docs/reviews/REV-93-GRAINE-2026-12-13.md` § 8.
- **Recalage et tests** : `contentHash` minimal `0E29A101C51AAA5EC883CF6471D9E11C3C1FFEA29F2644902851912E41B56EE1` ; empreintes de monde, neuf dorées, R1 `4e3e534497ef5f5c`, référence `full.json` `87c239645d919abd` (deux mesures identiques), G5 `a1ab393458283fb7`, run 2 000 ticks `8c26d9460dcd12ee`. Tests Release : SYNE **936/936** (Core 657, Console 279) ; PRISM **637/637**.

### Added — **option de permutation des places d'apparition et surcouches E1–E7 prêtes (REV-146, 18 décembre 2026)** — engineVersion inchangé

- `world.shuffleSpawnAssignment` (faux par défaut) permute les places d'apparition sélectionnées
  par `PrismWorldGrid.PlanSpawns` entre agents, par Fisher-Yates xoshiro256** initialisé avec la
  graine de campagne (`--seed`/`random.seed`, ou graine restaurée), distincte de `--prism-seed`
  (graine fixe du monde). Sans l'option, le plan canonique et l'affectation restent inchangés.
  Activée dans les huit surcouches E1 à E7. `ResolveCoupledOptions` expose aussi `CampaignSeed`.
- Surcouches : `groups.coPresenceTrust` (6.0 / 0.08 / 0.5) dans les deux bras E1 et E3 ; E2 active
  explicitement `agents.actions.plans` et `inventory` (REV-51) ; audit : seules les ablations
  déclarées éteignent une capacité. Mesures sur packs réels : E1 graine 1101 → 100 agents sur
  16/16 secteurs 64 × 64 (63 940 cases valides) ; E7 graine 1701, mur `x = 128` simulé → 52
  gauche / 48 droite / 0 sur `x = 128` pour les graines 7201 à 7205. Confiance E1 : franchissement
  de `trustThreshold = 0.3` au tick 5 (0.3276), plafond 0.5. Tests Release : Core 656/656,
  Console 275/275 (Console référence désormais `Prism.Content`, PRISM inchangé).

### Changed — **les croyances de gisement hors composante ne sont plus créées (REV-145, 18 décembre 2026)** — engineVersion inchangé

- **Le filtre est à l'écriture, pas dans `Reachable`.** Une observation `node` dont la case n'est pas
  dans la composante de marche de l'agent (`PrismWalkableMap`, déjà branché dans `Program.cs` via
  `Reachability`) ne crée plus de croyance et n'est plus partagée ; `Reachable` et les autres types
  d'observation restent tels quels. Le souvenir d'observation reste écrit : la mémoire est bornée et
  relit ses gisements à travers `Reachable` dans `FillFromMemory` ; l'écarter aussi déplacerait les
  évictions de capacité et changerait l'empreinte. Run G5 (graine 7, 100 agents, 500 ticks, pack
  minimal, config par défaut sans partage, 5 objectifs) : 31 223 sujets nœuds observés, 8 771
  croyances hors composante non créées (eau 153, nourriture 9, autres 8 609), 22 452 créées ;
  empreinte couplée `3b9be7371b73c000` avant et après, décisions identiques. Le scénario `full.json`
  (partage des faits observés actif, 1 objectif) passe de `f6ce180d393d4fac` à `9f92a3a5bf692e39`
  (deux mesures identiques) : les observations hors composante ne sont plus partagées. Tests `PrismComponentBeliefFilterTests` (3) ; suites SYNE
  Release Core 647/647, Console 269/269. Rapport : `docs/reviews/REV-93-GRAINE-2026-12-13.md`. PRISM
  et le pack inchangés.

### Changed — **`engineVersion` 0.29.2 (REV-91)** — la portée de consommation est une case, pas un rayon

- **La croyance « au contact » est celle du monde.** `AtWaterSource` / `AtFoodSource` ne comparent
  plus une distance à un rayon (`InteractionRadius = 2.0`, distance euclidienne au point du nœud) :
  elles exigent que l'agent se tienne sur la **case de contact** du gisement — la rive praticable que
  le monde a retenue, seule case dont les pieds sont à un niveau du bloc et que le cube 3×3×3 de
  `Consommer` accepte. Le point publié reste cette case, et la marche la vise : contact et
  déplacement parlent du même lieu. SYNE ne connaît pas le niveau, donc il ne se croit pas au
  contact depuis les autres cases du cube ; il ne demande jamais une consommation que le monde
  refusera. Portée : `Planner`, `ActionExecutor` et `CognitionPipeline` franchissent une poursuite de
  gisement au contact, les autres destinations gardent le rayon d'interaction (points de recherche,
  pairs). Ne touche pas la portée de perception ni le contrat PRISM. Mesure et rapport :
  `docs/reviews/REV-91-PORTEE-CONSOMMATION-2026-12-13.md`.

### Changed — **`engineVersion` 0.29.1 (REV-89)**

- PRISM applique la loi de la berge : viser une case d'eau inatteignable mène à sa berge, d'où la
  consommation est permise. Aucun changement de contrat côté SYNE ; les runs couplés gardent leurs
  empreintes (`3d94c3aaad1cd71c` sur la 23, `10a27b644221deff` sur la 31).

### Added — **eau par région et cycle de vie d'acquisition (REV-79, 12 décembre 2026)** — engineVersion 0.24.0

- **La recherche d'eau vise une région crue.** PRISM publie la correspondance tag → bit du masque de
  région (`Prism.Core.Perception.RegionTagMask` : bit = identifiant de registre = index du nom trié
  par ordinal ; `drinkable` = bit 2 pour le pack minimal). SYNE lit `tags.json` et
  `world.regionSize`, et `TryKnownWaterRegion` rend la destination : le chunk cru le plus proche qui
  porte le bit, à la place d'une direction tirée au hasard. Le chunk où l'agent se tient est écarté
  (s'il le porte, il balaie la région sur place). Journal : `tag buvable = masque 0x4, région de 16
  blocs`.
- **Le monde met l'eau à portée** : `world.ponds` (`spacingRegions: 2`, `radius: 2`) dans le pack
  minimal — une mare tous les 32 blocs, bassin de deux blocs rempli d'eau en surcharge comme la mer,
  en zone `Shore`. Distance du site d'apparition à l'eau, graine 7 : 17-120 → **10,6 blocs** ; 201 →
  **262** gisements buvables. `WorldGenerationResult.PondBlocksPlaced` compte les blocs posés.
- **Le débit d'acquisition est un cycle de vie** : une macro est finie sur `action_failed` ou sur
  `action_completed` avec `result.completed` (pas sur l'accusé de réception `result.started`) ; son
  empreinte de dédoublonnage est alors effacée, donc la reprise sur la même pile est immédiate.
  `SecureFood` demande la capacité de portage (12), `SeekFood` un objet.
- **Run couplé, graine 7, 2 000 ticks, deux runs identiques** : empreinte `14d25e8931002ac4`,
  765 commandes, `action_already_active` 20 → 2, `path_interrupted` 3, 0 `Trade`.
- **Ce qui ne passe pas, écrit sans lissage** : **30 consommations** (76 en REV-78) et **zéro
  décision `Drink`** sur 2 000 ticks malgré 262 sources buvables et le masque décodé ; faim et soif
  à 100 pour les douze agents après t≈1 000. Causes mesurées : la destination de région vise le
  centre du chunk (une mare de rayon 2 ne se voit pas forcément de là), `SeekFood` écrase
  `SeekWater` (17 292 contre 2 279 décisions), et `source_not_found` monte à 76 (pile vidée non
  dédiscréditée hors case d'approche). Rapport : `docs/reviews/REV-79-EAU-ACCES-ET-DEBIT-2026-12-12.md`.

### Fixed — **une cible de recherche au bord sortait du monde (REV-84, 13 décembre 2026)** — engineVersion 0.28.1

- **La case visée s'arrête à `Width - 1`, la position continue à `Width`.** `Position.Clamp` borne
  une position à `[0, Width]` ; la projection en case faisait donc `floor(256,0) = 256`, hors du
  monde. PRISM refusait chaque `Aller` correspondant en `target_out_of_bounds` (graine 23, agent 12 :
  ticks 957, 987, 1017, 1047) et la cible, toujours « devant », était redemandée sans fin. Le pont
  borne maintenant la case à la dernière case du monde (largeur et hauteur lues dans l'instantané).
  Défaut de **loi du monde**, pas de perception. Rapport :
  `docs/reviews/REV-84-BUDGET-DE-CHEMIN-2026-12-13.md`.

### Fixed — **faim de la graine 23 et marche vers sa propre case (REV-83, 13 décembre 2026)** — engineVersion 0.28.0

- **Une recherche se parcourt, elle ne se prélève pas.** Le pont traduisait tout désir `SeekFood`
  en `ObtenirObjet`, y compris quand la cible était un **point de recherche** (`search-SeekFood`,
  8 blocs dans une direction tirée) : l'hôte cherchait un objet là où l'agent n'avait rien perçu et
  refusait `source_not_found`. L'agent restait immobile et redécidait la même chose toutes les 30
  ticks (graine 23 : 250 décisions `SeekFood` par tranche, 0 marche, 0 repas, faim à 100 dès
  t ≈ 1 500). Une cible `node` reste une acquisition ; une cible `point` devient une marche
  (`Aller`), et la pile est visée une fois perçue.
- **Aucune marche vers la case où l'agent se tient déjà.** Le pont lit `selfFeet` dans
  l'observation et n'émet plus d'ordre `Aller` dont la cible est cette case : l'agent est déjà
  arrivé. Mesuré graine 23 : 107 marches à `stepCount = 0` sur 289 → **0 sur 335**.
- **Effet mesuré, graine 23, 2 000 ticks** : consommations 221 → 318, `Drink` 1 308 → 2 133,
  faim minimale 20 à 34 sur toutes les tranches (elle saturait à 100), soif 17,9 à 38,9.
  `path_budget_exceeded` monte de 187 à 273 : les agents marchent au lieu de rester sur place.
  Une empreinte de refus nouvelle, `target_out_of_bounds` (35, agent 12), reste à instruire.

### Fixed — **macros en vol (REV-82, 12 décembre 2026)** — engineVersion 0.27.0

- **Une seule marche en vol par agent.** Le pont réémettait `Aller` toutes les 30 ticks (fenêtre de
  dédoublonnage) avec un nouveau `commandId` ; l'hôte acceptait la nouvelle commande et l'ordre de
  déplacement était remplacé avant d'avancer. Sur la graine 7, l'agent 2 est resté à la case
  (51, 33) du tick 900 à la fin, et l'agent 5 gardait 27 `Aller` ouverts (40 départs, 16 clôtures).
  L'agent ne bougeait plus, donc ne buvait plus et ne mangeait plus. La marche en vol est
  maintenant suivie par agent et libérée par une **issue** portant son `commandId`
  (`action_completed` avec `completed` vrai, ou `action_failed`) — jamais par l'accusé de réception,
  qui arrive au tick suivant. Une soupape de 600 ticks libère une marche dont l'hôte ne publie
  aucune issue. Maximum mesuré après correctif : 3 marches ouvertes par agent.
- **Effet mesuré, graine 7, 2 000 ticks** : empreinte `11c26d0385060842` (deux passes identiques),
  décisions `Drink` 967 → **2 091**, consommations 165 → **306**, commandes non réémises
  6 752 → 2 846, et la soif ne sature plus jamais (minima 20,0 / 20,2 / 20,4 / 20,6 / 3,0 / 20,4 /
  27,8 / 20,0 par tranche de 250 ticks). La faim reste à 20.
- **Graines 11 et 23, 2 000 ticks** : `ac6949c456e54308` et `2556247dad4355a9`. La soif est tenue
  sur les trois graines (minima 17,9 à 70). La faim est tenue sur 7 et 11, mais **pas sur la 23** :
  elle sature à 100 sur les deux dernières tranches (4 puis 2 consommations). Point ouvert.
- `not_adjacent` (45 sur la graine 7, 46 sur la 11, 44 sur la 23) est une **conséquence** de ce
  cycle, pas une cause : il ne retire aucune croyance et ne bloque aucune émission. Il n'est pas
  corrigé.

### Fixed — **graine 7 et portage (REV-81, 12 décembre 2026)** — engineVersion 0.26.0

- **Les sources buvables sont publiées par le premier bloc atteignable de la colonne.** Les
  gisements sont construits dans l'ordre (Y, X, Z) : une colonne d'eau présentait son bloc **le plus
  profond** en premier, dont aucun voisin n'est praticable ; réclamer la colonne sur ce bloc la
  brûlait, et la surface — seule buvable depuis la rive — ne pouvait plus revendiquer. Mesure graine
  7 : 4 957 blocs d'eau, 1 320 avec un voisin praticable, 713 à ±1 niveau, **262 gisements buvables
  au lieu de 652**. Aucune tolérance de pente n'est ajoutée.
- **La quantité prélevée est bornée à la place libre, en objets.** `AgentInventory.FreeSpace` est la
  seule définition de la place libre (piles entamées du même objet + emplacements vides × `maxStack`) ;
  `TakeGroundItem` prélève `min(demande, place libre, pile)` au lieu de refuser en bloc. Les 832
  `capacity_reached` de la graine 23 tombent à 0 sans dépasser l'inventaire.
- **Runs couplés, 2 000 ticks.** Graine 7 : `d3fc4baf0cc94177` deux fois, **1 146 décisions `Drink`**
  (0 avant), 165 consommations, 652 buvables. Graine 11 : `88eebf6ebe87abf7`, 3 683 `Drink`,
  316 consommations. Graine 23 : `dba0cc93a22e1bd5`, 1 789 `Drink`, 273 consommations. Rapport :
  `docs/reviews/REV-81-GRAINE-7-ET-PORTAGE-2026-12-12.md`.

### Added — **tenir la soif (REV-80, 12 décembre 2026)** — engineVersion 0.25.0

- **La recherche d'eau produit une croyance.** Une région crue porteuse d'eau est balayée par
  **quatre points** (quarts et trois quarts, 8 blocs d'écart) et non par son centre : une mare de
  rayon 2 n'est pas forcément visible du centre du chunk. Un point **effectivement atteint** entre
  dans `MindState.SearchedPoints` (64 maximum, transitoire) et n'est plus visé.
- **Un refus `source_not_found` retire la croyance dans tous les cas** (renverse la restriction
  REV-43 « seulement sur la case d'approche ») : l'hôte dit qu'il ne perçoit aucune source autour de
  l'indice. Mesure graine 7 : `source_not_found` 54 → 30, refus durables 44 → 17.
- **Manger ce qu'on porte est un fait certain.** `AtFoodSource` est vrai dès que l'inventaire porte
  de la nourriture, donc `Eat` obtient la confiance pleine et ne perd plus contre `SeekFood`. C'était
  le blocage principal du run : 918 refus `capacity_reached`, 35 consommations, faim et soif à 100.
  Après : 0 refus, 102 consommations, faim minimale ≈ 30, soif **toujours** à 100 (voir rapport).
- **Runs couplés, 2 000 ticks, trois graines.** Graine 7 : empreinte `204c572236adbe09` (deux passes
  identiques), **0 décision `Drink`**, soif critique du tick 143 à la fin, aucune croyance d'eau.
  Graines 11 et 23 : `da41dcc2d81f8c0b` et `728069441fe57287`, **1 077 et 841 décisions `Drink`**, soif
  ramenée à 20–60. La soif est donc **tenue là où le monde expose des sources accessibles** (342 et
  1 054 gisements buvables) et ne l'est pas sur la graine 7 (262 gisements, tous de rive haute).
  Rapport : `docs/reviews/REV-80-TENIR-LA-SOIF-2026-12-12.md`. Tout est réversible (§6 du rapport).

### Added — **recherche motivée et survie (REV-78, 12 décembre 2026)** — engineVersion 0.23.0

- **Un besoin sans source connue produit une recherche.** La poursuite reste candidate et le
  pipeline l'ancre sur un **point de prospection** (libellé `search-<besoin>`, `TargetType =
  "point"`) : un pas de 8 blocs (le rayon d'acquisition de l'hôte ; un pas plus long demandait un
  A* refusé par le budget de nœuds), direction déterministe tirée de (identité, tick, besoin)
  par `SplitMix64`, aucun tirage du PRNG. Le point est conservé tant qu'il est devant, remplacé à
  l'arrivée, abandonné si le monde refuse la destination (`path_not_found`). Sa valeur suit la
  formule existante : bénéfice du besoin, confiance épistémique neutre — aucune constante de
  survie ajoutée.
- **Une intention sans exécution n'est pas candidate** : `Socialize`, `Give`, `Trade`, `Flee` sans
  pair cru, `SecureFood` sans source. Un agent affamé ne peut plus gagner avec `Socialize@-`, qui
  ne produit aucune commande (mesuré : 1 000 ticks immobile, faim 100).
- **Un plan n'a d'étape terminale que sur un gisement** : planifier « boire un point » produisait
  des `Consommer` sur une case vide, refusés `not_perceived` (133 refus, zéro eau bue).
- **Le stock porté lit l'inventaire observé** (`Inventory.Observe`) : un agent couplé mange enfin
  ce qu'il ramasse. Mesuré avant : 51 refus `capacity_reached`, 14 consommations.
- **Repère d'exploration** : le gisement cru le plus **ancien**, plus le plus lointain (biais qui
  poussait vers le bord de la carte).
- **Run couplé, graine 7, 2 000 ticks, pile complète** : empreinte `13cdc996004f4510` (deux runs),
  913 commandes, 76 `item_consumed` réparties sur les **dix** tranches de 200 ticks (REV-77 : 34,
  arrêt au tick ~1 200), `path_interrupted` 7, `action_already_active` 20, 0 `Trade`.
- **Ce qui reste** : la soif n'est pas tenue (100 pour les 12 agents dès t=143, aucune décision
  `Drink`) — l'eau est publiée (201 gisements) mais à 17-120 blocs, la perception vaut 16 blocs,
  et la recherche est aveugle ; la faim n'est tenue que pour l'agent 6 (76 repas pour ≈ 400
  nécessaires). Le masque de tags des régions, déjà stocké, n'est pas encore décodé. Rapport :
  `docs/reviews/REV-78-SURVIE-EAU-ET-RECHERCHE-2026-12-12.md`.

### Fixed — **suivi de chemin et cycle de vie d'action en mode couplé (REV-77, 12 décembre 2026)** — engineVersion 0.22.0

- **Un seul ordre déplace le corps.** En couplé, deux systèmes écrivaient la position :
  l'ordre `Aller` et la macro-action. Une macro réussie annule désormais la marche en vol
  (`AgentLifecycleSystem.TryCancelMoveOrder`) et publie `action_failed` raison `superseded`.
  Mesure : `path_interrupted` 29 → 10 sur 2 000 ticks.
- **`Aller` différé n'est plus ré-exécuté.** `ResolveDeferred` rendait la main en ré-exécutant
  `Execute` : `StartMoveOrder` recalculait l'A\* et remplaçait l'ordre à chaque tick (même
  `commandId`, 27 puis 25 pas restants, `action_started` répété). Il rend `Scheduled`.
- **Une commande de chaque `kind` en vol.** Le dédoublonnage était indexé par agent : une
  décision d'un autre `kind` écrasait l'entrée et `ObtenirObjet` était réémis pendant son vol
  (27 `action_already_active` → 12). La clé est `(AgentId, Kind)`, et une macro en vol bloque
  sa réémission.
- **Une poursuite de besoin a une destination.** `SeekFood`/`SeekWater`/`SecureFood` sans cible
  croyue ne sont plus générés ni retenus comme objectifs actifs (agent 6 : 1 000 décisions
  `SeekFood` sans cible, immobile, faim 100). `Explore` reste permise sans cible.
- **Révision négative justifiée.** `source_not_found` retire la croyance du gisement
  (`BeliefSet.Discard`, `CognitionPipeline.DiscardNodeBelief`) **seulement si l'agent était sur
  la case d'approche** — sinon c'est le déplacement qui a échoué (REV-43).
- **Run couplé, graine 7, 2 000 ticks, pile complète** : empreinte `67f053b724306cd0` (deux runs
  identiques), 1 413 déplacements, 424 `action_started` / 413 `action_completed`, 46
  `superseded`, 34 `item_consumed` réparties jusqu'au tick ~1 200 (REV-76 : 28, arrêt au 506),
  84 étapes `Take`, 0 `Trade`.
- **Empreintes locales inchangées** : `stateChecksum` `0x9b1846106418c88b` (×2), `--disable
  salience` `0x76d81287deaade07`, perception `0x1154163047aa036c`. Le bump MINOR est celui d'une
  altération volontaire de trajectoire couplée.
- **Ce qui reste** : la survie n'est pas tenue (soif 100 dès le tick 143, faim 100 pour 7 agents
  dès 200). Causes : aucune croyance d'eau (0/12 au spawn) et aucune prospection quand un besoin
  n'a pas de source connue (`Explore` ignore la faim ; `InterruptionTrigger` exige la marge
  d'utilité). Défaut de décision, distinct du chemin. Rapport :
  `docs/reviews/REV-77-SUIVI-DE-CHEMIN-2026-12-12.md`.

### Added — **survie par défaut en mode couplé (REV-76, 12 décembre 2026)** — engineVersion 0.21.0

- **La satisfaction d'une consommation exécutée par PRISM s'applique enfin.** En couplé, SYNE ne
  passe pas par `ActionExecutor` : `Consommer` est exécuté par PRISM et le `item_consumed` publié
  n'était lu par personne. `CognitionPipeline.ApplyExternalConsumption` applique la valeur du
  **catalogue** (30 points par `Eat`/`Drink`) sur `action_completed`, et rien sur `action_failed`.
  Mesure avant : 2 000 ticks, faim et soif de 12 agents à 100 partout, `Eat` décidé 1 391 fois.
  Après : 28 consommations confirmées (19 `flatbread`, 9 eaux), faim de l'agent 6 à 49,5 et soif
  à 50,2 au tick 399.
- **L'indice d'acquisition porte le niveau des pieds de la case crue.** `MapApproachCell`
  envoyait `z=0` ; l'hôte compare l'indice en Manhattan **3D** (`IsWithinHint`), donc toute
  acquisition de nourriture partait en `source_not_found` (mesuré : 35 refus sur 38,
  `hint=127,136,0` pour un agent à `z=37`). Après : `hint=127,136,38`, `dist=18`, `result=ok`.
- **Une rive un niveau au-dessus de l'eau est un gisement buvable.** `PrismResourceSites`
  exigeait l'égalité stricte du niveau des pieds et du bloc, alors que l'eau est sous la berge et
  que la consommation accepte un cube 3×3×3 : aucune eau naturelle n'était buvable (diagnostic :
  1 081 gisements dont **0** buvable avant, **201** après). La règle suit maintenant
  `BlockActionSystem.IsAdjacent` (±1 niveau), test ajouté.
- **Aucune décision de survie dans SYNE, aucune vitesse de faim/soif touchée** : la nourriture
  vient d'`initialResources` du pack PRISM, l'eau de la génération de monde (PRISM).
- **Run de référence couplé, graine 7, 2 000 ticks, pile complète** : 2 000/2 000 ticks,
  empreinte `c81d8526a8a8bb78`, 298 `plan_changed`, 878 `message_sent` (679 à 0 saut, 178 à 1,
  21 à 2), 366 reçus, 1 groupe formé (tick 180, membres 3,4,5,8) et dissous (tick 190), 19 978
  `production_engagement`, 407 commandes émises, 28 `item_consumed`. Les intentions portent
  `Eat=921`, `Drink=100`, `SecureFood=585` et `Take=202` (étapes de plan `SecureFood→Take`).
- **Empreintes locales inchangées** : perception `0x1154163047aa036c`, `stateChecksum`
  100 agents × 200 ticks `0x9b1846106418c88b` (deux runs), `--disable salience`
  `0x76d81287deaade07` — les quatre points corrigés ne sont lus que par le chemin couplé.
  Le bump MINOR est celui d'une **altération volontaire de trajectoire couplée**, pas locale.
- Rapport : `docs/reviews/REV-76-PACK-PAR-DEFAUT-EAU-NOURRITURE-2026-12-12.md`.

### Removed — **trois sections sans fonction retirées (REV-75, 12 décembre 2026)** — contrat d'observabilité 0.10.0

- **`world.events` retiré.** Aucun consommateur, aucun type d'événement de monde. Le **message**
  d'observabilité `world.events` (journal du monde, REV-47) reste : c'est un type de trame, pas
  cette clé.
- **`world.obstacles` et `world.obstacleLayout[]` retirés.** La géométrie appartient à PRISM
  (SYNE-220 étape 3c). Partent avec eux : `StaticObstacleSettings`, `Obstacle`,
  `EnvironmentChange`, `AddObstacle`/`ReplaceObstacles`/`PlaceConstruction`/`RemoveConstruction`,
  la boucle de validation du layout, les trames `world.construction_placed`/`world.construction_removed`
  et `world_delta`, les clés de snapshot `obstacles[]` et `worldChanges[]`. Le descripteur
  `world_initialized.obstacles[]` (contrat SYNE↔PRISM 1.1) reste, toujours vide : PRISM est la
  seule autorité.
- **`world.books` retiré, écriture et lecture.** Aucun run n'écrivait ni ne lisait : l'API
  `WriteBook`/`ReadBook` n'avait aucun appelant hors tests. Partent avec elle : `Book`,
  `BookChange`, `BookSettings`, `BookRecipeParser`, `agents.knowledge.learnFromBooks`, la
  persistance des livres, le champ snapshot `books[]` et les événements `world.book_written`/
  `world.book_read`. La connaissance par recettes reste dans `agents.knowledge`. Écrire un livre
  redeviendra une **action choisie** (désir + action + contrepartie de lecture) : conception à
  part, hors de ce lot.
- **Aucune trajectoire ne change** : ces capacités n'étaient jamais actives. Empreinte de
  perception `0x1154163047aa036c` et `stateChecksum` CLI 100 agents × 200 ticks
  `0x9b1846106418c88b` restent valides (deux runs identiques), avec `--disable salience`
  `0x76d81287deaade07`. Contrat d'observabilité `0.9.0 → 0.10.0` (retraits) ; engineVersion
  reste `0.20.0`. Le schéma de persistance reste `5` : un fichier antérieur qui porte `books`
  ou `obstacles` se lit encore, une liste absente vaut une liste vide.
- Suites SYNE **877/877** (631 Core, 246 Console ; 19 tests retirés avec leur code). Rapport :
  `docs/reviews/REV-75-RETRAIT-TROIS-SECTIONS-2026-12-12.md`.

### Changed — **la pile complète par défaut (REV-73, 12 décembre 2026)** — engineVersion 0.20.0

- **Onze sections allumées** : `agents.knowledge` (deux recettes de référence), `agents.planner`,
  `agents.actions.plans`, `agents.actions.inventory`, `agents.actions.salience`,
  `agents.actions.commitments`, `agents.desires.instrumental`, `world.seasons`,
  `world.territories`, `groups.coPresenceTrust`, `communication.relayEnabled`. La règle du
  projet s'applique partout : la référence est la pile complète, un drapeau ne fait que retirer.
- **`--disable <sections>`** : douze valeurs, répétable, refus explicite d'une valeur inconnue.
  `--disable inventory` retire aussi les désirs instrumentaux (stock sans contenant refusé).
  `--no-production` reste l'alias de `--disable production`.
- **`--simulation reference` fait ce qu'il annonce** : il applique `SimulationProfiles.Reference()`
  comme base explicite, puis `--config` surcouche. Profil égal aux défauts (ADR-016) : aucune
  trajectoire ne change.
- **Trois sections restent éteintes, faute de fonction** : `world.events` (aucun consommateur),
  `world.obstacles` (géométrie PRISM depuis SYNE-220 étape 3c), `world.books` (API sans appelant).
- **Défauts corrigés** : l'affinité de groupe ne compte plus la connaissance innée (elle rendait
  « part commune » vrai pour toute paire) ; le désir de production exige un exécutif de production
  (couplé PRISM) et non un simple graphe de recettes ; les trois gardes de coquille du validateur
  qui refusaient un contenu sur une section éteinte sont retirés (ils interdisaient l'ablation).
- **Empreintes recalées** : perception `0x61d66ce1d9143f2d` → `0x1154163047aa036c` ;
  `stateChecksum` CLI 100 agents × 200 ticks `0x9b1846106418c88b` (deux runs identiques) ;
  avec `--disable salience`, `0x76d81287deaade07`. Déterminisme bit à bit conservé.
- Suites SYNE **896/896** (647 Core, 249 Console). Rapport :
  `docs/reviews/REV-73-PILE-COMPLETE-PAR-DEFAUT-2026-12-12.md`.

### Removed — **retraits du contrat d'observabilité 0.7.0 (11 décembre 2026)**

- `readCount` dans `books[]` et `memberCount` dans `territories[]` : ils valaient `readers.Count` et `members.Count`, recalculables par le lecteur. Aucun autre champ n'est retiré. Doc : `docs/syne/API_CONTRACTS.md` §2.1.

### Added — **négociation bilatérale SYNE↔PRISM (5 décembre 2026)**

- `Trade` émet une offre ciblée à partir d'un surplus observé (au moins 2 unités,
  1 proposée) et d'un besoin faim/soif déclenché. Le destinataire accepte
  uniquement si l'objet reçu lui est utile et s'il peut fournir une unité
  excédentaire répondant au besoin demandé; les refus sont explicites.
- L'acceptation porte les identifiants de l'offre et des deux agents; SYNE valide
  la provenance et les stocks observés avant d'émettre `Echanger`. PRISM garde
  l'autorité sur la disponibilité réelle et valide atomiquement les deux
  inventaires. Aucun prix, monnaie ni objectif économique n'est programmé.
- Offres en attente, identifiants anti-rejeu et règlements acceptés non achevés
  sont persistés dans le snapshot cognitif. Un résultat PRISM explicite clôt le
  règlement; une reprise réutilise le même identifiant de commande.
- Activation couplée par `agents.actions.plans.enabled` +
  `agents.actions.inventory.enabled`; classification d'items via les tags
  `edible`/`drinkable` du pack PRISM. Moteur porté à 0.19.0, schéma snapshot
  inchangé (champ additif absent quand vide).

### Added — **boucle de refus du write-back (suite de l'étape 3b, 6 novembre 2026)**

- **`PrismCommandFailureMemory`** : mémoire des refus **durables** de PRISM. `path_not_found` et `source_not_found` écartent la consigne exacte (agent + nature + payload) pendant 300 ticks ; `not_adjacent` (transitoire) et `invalid_payload` (défaut de notre write-back) restent retentés, car les masquer cacherait le problème au lieu de le montrer.
- **Attribution des refus** : `PrismCoupledRunner` rapproche le `commandId` d'un `action_failed` de la commande émise au même tick et publie `(agent, nature, payload, raison, tick)`. Sans cela, SYNE savait qu'une commande avait échoué mais pas laquelle, donc ne pouvait rien en faire.
- **Journal** : la ligne de write-back publie désormais `refus durables : <raison>=<n> ; cibles écartées <m>, <k> commande(s) non réémise(s)`.
- Mesure sur le scénario couplé (6 agents × 600 ticks, pack minimal) : **`path_not_found` 12 → 2**, **260 réémissions évitées**, 76 commandes émises au lieu de 86, **empreinte couplée inchangée** (`9d52ab535453d277`), 86 actions abouties identiques.
- Tests : 4 `PrismCommandFailureMemoryTests` (fenêtre de réessai, refus transitoires ignorés, isolation par agent et par cible, comptage/description) + 1 `PrismCoupledRunnerTests` (attribution d'un refus à sa consigne). Suites : **Console 188/188, Core 703/703**.

### Added — **write-back élargi : `ObtenirObjet` et `Consommer { item }` (étape 3b de SYNE-220, 6 novembre 2026)**

- **`PrismItemCatalog`** : lit `items/*.json` du pack de contenu PRISM et expose les identifiants **comestibles** (`edible`) et **buvables** (`drinkable`), indexés par la règle `StableIdRegistry` (tri ordinal puis indexation, comme les matériaux). Sans pack lisible : catalogue vide, comportement inchangé.
- **`ObtenirObjet` pour la faim** : `SeekFood`/`SecureFood` deviennent une **acquisition** (PRISM cherche autour de l'indice, rejoint, prélève) au lieu d'un `Aller` vers une source que SYNE ne pouvait pas faire aboutir. Payload `{ tag: "edible", quantity: 1, hint, hintRadius: 8 }` ; `Aller` reste le repli quand le contenu n'est pas lisible.
- **`Consommer { item }` pour manger** : l'inventaire observé (`self.inventory[].itemTypeId`) est lu par `PrismObservationMapper.ToCarriedItemIds`, croisé au catalogue, et `Eat` consomme le **plus petit identifiant comestible porté** (choix déterministe). Sans objet comestible porté, la décision reste intraduisible.
- **Objets comestibles au sol nommés** : un `GroundItem` reconnu comestible devient une cible `resource-food-<id>` — la seule forme que `Knowledge.KindFromLabel` sait relire ; sans ce nom, la faim n'avait aucune cible en mode couplé.
- **`PrismCommandVocabulary`** : le pont reçoit catalogue + objets portés ; sans vocabulaire il se comporte exactement comme avant (les tests de non-régression le verrouillent).
- Tests : 4 `PrismItemCatalogTests`, 6 `PrismDecisionCommandMapperTests` (acquisition, repli, manger, refus sans objet comestible, boire inchangé), 3 `PrismObservationMapperTests` (inventaire porté, cible nourriture nommée). Suites : **Console 183/183, Core 703/703**.
- Run couplé réel (6 agents × 600 ticks, pack minimal) : empreinte `9d52ab535453d277`, 86 commandes, **0 `invalid_payload`**, 12 `path_not_found` (`Explore`). Limite constatée : le monde minimal n'expose ni eau ni nourriture au sol, donc les désirs de faim/soif n'émettent encore rien — vocabulaire prêt, contenu manquant.

### Changed — **snapshot scindé : cognition seule (étape 3a de SYNE-220, 6 novembre 2026)**

- **`SimulationSnapshot.World` est optionnel** : un snapshot peut désormais décrire un état **cognitif seul**, sans monde. `SimulationSnapshotCodec.Capture` (run local) est inchangé ; `CaptureCognition(loop, contentHash?)` produit la variante cognitive, avec une `worldReference { width, height, cellSize, contentHash? }` à la place du monde — dimensions et cellule attendues, empreinte de contenu PRISM quand l'hôte la fournit.
- **Le snapshot couplé n'embarque plus le monde** : `CoupledCheckpointStore.Save` écrit `CaptureCognition`. Le monde appartient à PRISM et vit dans son checkpoint ; en persister une copie laissait croire qu'une reprise locale était possible, et c'est cette copie qui aurait pu écraser l'état autoritaire.
- **Refus explicites plutôt qu'une reprise vide** : `SimulationSnapshotRestorer.Restore` lève sur un snapshot sans monde (le chemin couplé passe par `RestoreCognition`, qui ne touche pas au monde) ; `SqlitePersistenceStore` refuse d'écrire les tables relationnelles (`agents`, `resources`, `metrics`) d'un monde absent.
- **Neutralité locale vérifiée** : le JSON d'un snapshot complet reste identique (absence déclarée par `WhenWritingNull`, pas de `worldReference`), la persistance et la reprise locales passent par les mêmes chemins qu'avant. Tests : 6 Core (`CognitionOnlySnapshotTests`) et 1 Console (snapshot couplé sans `world`) ; **Core 703/703, Console 170/170**.

### Documentation — **P9 : SYNE-226 (6 novembre 2026)**

- `DATA_MODEL.md` : **§5.1 mémoire spatiale par chunk** (masque de tags cumulatif, confiance révisée, décroissance/oubli, capacité bornée, persistance additive) et **croyances durables** (fait observé ≠ savoir, drapeau `durable`, sujets réservés `recipe-`/`book:`/`site-`/`structure-`) ; désirs instrumentaux ajoutés en §7.
- `SYSTEMS_SPEC.md` : tableau des sous-systèmes complété (monde externe `IWorld`/`PrismWorldAdapter`, cognition avancée), **autorité du monde PRISM** en §3, note datée en §4 sur le **modèle localisé devenu celui de la référence** (A0-2), nouvelle **§11 Cognition P9** (savoir, mémoire spatiale, planificateur, désirs instrumentaux) et chantiers restants dans les points ouverts.
- `DETERMINISM.md` : jalon **P9** — empreinte couplée (`CoupledFingerprint`, FNV-1a sur bits, ordre canonique), point de reprise couplé (écriture atomique, refus explicite sur tick/hash/empreinte), neutralité additive des ajouts, planificateur et désirs instrumentaux sans PRNG ; deux tests ajoutés au tableau de vérification.
- `PERSISTENCE.md` : **§4.1 ajouts P9 au snapshot** (mémoire spatiale, croyance durable, inventaire) et **§4.2 point de reprise couplé** (SYNE-225) ; restait ouvert à cette date le retrait des tables du monde (étape 3 de SYNE-220 — **3a livrée**, voir §4.3 et l'entrée « snapshot scindé » ci-dessus), **depuis livré avec l'étape 3c**.
- `CONFIGURATION.md` (§6.14 planificateur + ADR-019, §6.15 désirs instrumentaux) et `API_CONTRACTS.md` (valeur additive `SecureFood`) étaient déjà à jour.

### Added — **désirs instrumentaux et sécurité alimentaire (SYNE-222, 6 novembre 2026)**

- **`DesireKind.SecureFood`** (instrumental) : l'agent qui n'est **pas encore affamé** mais dont la faim *projetée* à l'horizon d'anticipation atteindra son seuil, et dont la réserve de nourriture est sous le niveau visé, forme un désir de **stock** — `SecureFood` (aller vers la source de nourriture **crue**, poursuite) puis `Take` dans le plan (`Planner.Build`), la consommation restant `Eat`. Désactivé par défaut : aucun candidat n'est produit tant que `agents.desires.instrumental.enabled` est faux, la trajectoire de référence reste bit-à-bit identique.
- **Section `agents.desires.instrumental`** : `enabled` (faux), `anticipateTicks` (240, classe A — période divisée par `dt`), `reserveTarget` (3). Validée (`anticipateTicks` ≥ 1, `reserveTarget` ≥ 1) et **refusée sans inventaire actif** : un stock sans contenant n'a pas de sens.
- **Bénéfice tiré du manque de réserve**, pas de la faim (`60 × (reserveTarget − stock) / reserveTarget`) : la formule d'utilité est inchangée, le bonus est fourni à la délibération comme celui des engagements (D5). Le désir est proposé **seulement** si l'agent sait où trouver de la nourriture (cible crue) ; sinon `Explore` prospecte. Il s'efface dès que la faim franchit son seuil.
- **Le stock devient utile** : `Take` privilégie la nourriture quand la réserve est sous le niveau visé (même si la soif domine), `Eat`/`Drink` sont jugés viables avec la **réserve portée** et le sont aussi à l'exécution hors de portée d'un gisement (`Inventory.TryConsume`) ; `SeekFood`/`SeekWater` se résolvent en `Eat`/`Drink` dès que l'agent porte de quoi satisfaire le besoin. Toutes ces voies sont conditionnées par `agents.actions.inventory.enabled` (faux par défaut).
- **Couplage** : `SecureFood` est mappé en `Aller` par `PrismDecisionCommandMapper` (poursuite vers la source) ; `Take` reste hors vocabulaire PRISM.
- Tests : 18 Core (`InstrumentalDesiresTests`), dont un test de **boucle** qui vérifie que le désir entre dans la délibération avant le seuil de faim, et les cas de non-régression (sans stock, manger hors gisement reste refusé). Suites : **Console 169/169, Core 696/697** (seul le plancher de débit à 1 000 entités échoue sous charge parallèle et repasse seul).

### Changed — **profil `prism` retiré, un seul profil de référence (6 novembre 2026)**

- **`SimulationProfiles.Prism()`/`PrismJson()`/`PrismId` supprimés**, `configs/simulation/prism.json` supprimé, `--simulation` n'accepte plus que `reference` (défaut inchangé). Le profil datait d'une géométrie propre à SYNE : sa géométrie (256 × 256, cellule 16) est désormais **lue** dans l'instantané PRISM (ADR-013), son décor en cinq disques n'était jamais injecté en mode couplé, et sa cadence (6 TPS, 5 s/tick) n'était qu'une calibration SYNE qui ralentissait les désirs (`Idle` à 57 %). L'échelle temporelle reste un levier ordinaire (`simulation.simulatedSecondsPerTick`, surcouche `--config`).
- **Mode couplé** : `ResolveOptions(cli)` (profil de référence) puis écrasement des dimensions par l'instantané PRISM — aucune constante de monde ne subsiste côté SYNE.
- **Tests réécrits plutôt que supprimés** quand l'invariant restait utile : `Adr017PrismBatchTests` → `Adr017TemporalBatchTests` (surcouche 24 TPS / 5 s), `PrismObstaclePlacementTests` → `ObstaclePlacementTests` (layout déclaré par le test), parité mock↔moteur sur les défauts (`scripts/parity-mock-syne-world.js`), `ReferenceProfileParityTests` sans cas prism. Suites : **Console 169/169, Core 679/679**, Launcher 174/174, `syne-mock` 51/0.

### Fixed

- **`groups[]` du snapshot n'émettait pas les distances que le contrat 0.5.0 annonce** : `ObservabilitySerializer.GroupsJson` omettait `maxBondDistance` / `meanBondDistance` (seul `group_formed` les portait), alors que la documentation les déclarait publiées dans `groups[]`. Les deux clés sont désormais émises, arrondies à 4 décimales, avec `null` quand la paire n'a pas été mesurée — jamais `0.0`. Verrouillé par `AdrGroupObserverTests` (JSON publié + absence ≠ zéro).
- **`configs/simulation/prism.json` ne rejouait pas `SimulationProfiles.Prism()`** : layout d'obstacles `15/5/120/90/80` au lieu de `150/150/150/60/8`, et dérives de besoins restées à l'ancienne calibration (`0,0002`/`0,0005`) au lieu de `0,003`/`0,002`. Même monde annoncé, décisions et décor différents — `scripts/parity-mock-syne-world.js` échouait (203 cases bloquées côté moteur contre 108 côté mock). Fichier réaligné et verrouillé par `ReferenceProfileParityTests.PrismJsonFile_ReplaysExactlyThePrismProfile`. *(Obsolète depuis le 6 novembre 2026 : le profil `prism` et son fichier sont retirés — voir « profil `prism` retiré » ci-dessus.)*

### Changed — **arbitrage A0-3 « groupes : observateur seul » (engineVersion 0.17.0)**

Mise en œuvre de l’arbitrage **A0-3** (17/10/2026), qui remplace partiellement **ADR-018 D3** — voir l’amendement dans l’ADR. Le conflit A0-3 / D3 (BL-33) a été tranché en faveur de A0-3 : exécution intégrale, suppression complète des mécanismes d’injection. Le rapport versionné des arbitrages et résultats figure dans [`docs/governance/realignment/SYNE-REALIGNMENT-0.17.0.md`](../governance/realignment/SYNE-REALIGNMENT-0.17.0.md).

- **Décision collective exposée, jamais injectée** : `GroupSystem.PropagateObjectives`,
  `GroupObjective` / `MindState.CollectiveObjective` et le bonus
  `collectiveAlignBonus` sont **supprimés** — l'objectif d'un groupe ne modifie
  plus aucun terme de l'utilité individuelle. La décision collective reste calculée
  (quorum, leader émergent) et **exposée** : état du groupe + `LastDecisions`,
  snapshot d'état, snapshot d'observabilité (`groups[].decision`/`consensus`) et
  événement `group_decision`.
- **Liaison sans clause de proximité, distances instrumentées** :
  `groups.proximityRequired` et `groups.proximityRadius` sont **supprimés** —
  la confiance décroissante (0,9/tick sans interaction) éteint de lui-même un lien
  distant. La distance des paires liées est **mesurée et exposée** :
  `Group.MaxBondDistance` / `MeanBondDistance` (max/moyenne par groupe,
  `null` = **non mesuré**, jamais zéro), portés par le snapshot d'état
  (`groups[].maxBondDistance`/`meanBondDistance`), le snapshot d'observabilité et
  l'événement `group_formed`.
- **schemaVersion 4 → 5** : retrait de `collectiveObjective` dans `minds[]`,
  ajout additif des distances dans `groups[]`. Contrat d'observabilité
  **0.4.0 → 0.5.0** (champs additifs uniquement).
- **Tests** : `AdrGroupObserverTests` (gates A0-3 : exposition snapshot/événement,
  round-trip de persistance des distances, garde de non-réintroduction des
  mécanismes d'injection, absence ≠ zéro) ; `CausalOrderInvarianceTests`
  (**invariance à l'ordre d'insertion** — A0-1/BL-34 : deux runs même graine et
  même configuration à ordre d'insertion inversé produisent la même empreinte
  d'état complète aux ticks 10/30/60, contrôle de divergence par graine).
- **Mesuré le 17/10** : les checksums dorés **n'ont pas bougé** (aucun
  ré-épinglage nécessaire) — sur les runs épinglés aucune décision collective
  n'était adoptée et toutes les paires liées étaient déjà proches : les
  mécanismes supprimés y étaient inertes. Suite complète : **855 tests verts**
  (596 Core + 91 Console + 168 Launcher), 0 échec.

### Changed — **réalignement de la cognition active (engineVersion 0.16.0)**

Mise en œuvre des arbitrages consignés en **ADR-018**. **Altération volontaire de trajectoire** : les checksums dorés sont ré-épinglés dans ce commit, avec leurs causes. Le rapport versionné du réalignement SYNE 0.17.0 est conservé dans [`docs/governance/realignment/SYNE-REALIGNMENT-0.17.0.md`](../governance/realignment/SYNE-REALIGNMENT-0.17.0.md).

- **Chaîne épistémique active (S-02/S-05/S-07/D-05/B-05)** : les candidats et leur
  évaluation consomment la **connaissance active** de l'agent — croyances de
  gisement et de pair, repli **mémoire rappelée** (`KnowledgeBuilder`), cible
  concrète (`GoalTarget` : objet, position observée, âge, confiance) — plus jamais
  les collections globales du monde.
- **Objectif falsifiable (S-06/B-01/B-02)** : `Goal` porte une cible ; un objectif
  de poursuite est **abandonné** si la cible n'est plus crue et **accompli** à
  l'arrivée (l'hystérésis anti-oscillation ne compare plus l'action terminale au
  <i>même</i> objectif sous sa forme « poursuite » — un agent campait sinon sur la
  source sans jamais consommer).
- **Fenêtre causale fermée (S-15/S-31/D-11/B-06)** : `TickCommitBuffer` diffère
  déplacements et effets inter-entités au commit de fin de tick ; exception
  déclarée et bornée pour le prélèvement d'un gisement.
- **Ressources localisées (S-17/D-10/B-03/B-04)** : `World/ResourceNode.cs`,
  placement partagé avec la description du monde publiée à PRISM (aucun tirage du
  PRNG), agrégat publié = somme des gisements ; le modèle global reste un mode
  déclaré (`resources.localized = false`).
- **Croyances alignées sur le chapitre XI (S-08/S-09)** : `BeliefSet.ApplyObservation`
  applique `UpdateStrength`/`MaxChangePerSnap`, `ConflictPenalty` redevient
  effectif pour un sujet mobile, et l'ensemble garde **une croyance courante par
  (sujet, prédicat)** (fin de la croissance par position observée). Le chemin
  historique `ApplyEvidence` suit la même règle de conflit : la valeur
  contradictoire remplace la croyance courante après pénalité du prior, qui sert
  de `prior` à la révision (la pénalité n'est plus appliquée à une croyance
  aussitôt écartée).
- **Sémantique des confiances (S-04/S-10/D-07/B-09)** : `UtilityScore.Confidence`
  devient la confiance **épistémique** de la cible, le taux de succès observé est
  exposé séparément (EMA sur les issues d'action, plus sur « a vu quelque chose »),
  et la confiance relationnelle est établie/renforcée par la réception elle-même.
- **Messages → croyances (S-11/S-21/D-13)** : un message compris alimente une
  croyance nommée et un souvenir (provenance, confiance dégradée) ; l'émission de
  partage reste une **loi assumée** (ADR-018).
- **Besoins fermés (S-13/D-14/B-08/B-12)** : `Socialize`/`Explore` satisfont leur
  besoin à l'arrivée ; dérives social/curiosité rétablies (0,003 / 0,002) puisque
  l'exutoire existe ; dérive de sûreté dirigée vers l'**insécurité**.
- **Traces et identité (S-26/S-27/S-28/D-03/D-17/D-18/B-10)** : `DecisionRecord`
  étendu (état, cible, preuves, candidats rejetés, résultat), **utilité nullable**
  (absence ≠ zéro), `RunIdentity` (hash canonique de configuration + hash d'état
  complet) enregistré dans le snapshot, `MeanMs` mesuré **par tick**.
- **Fuites fermées (S-20/B-11)** : les primitives inter-entités (Give/Trade/Attack)
  choisissent une cible **crue**, filtrée par rayon perceptuel et ligne de vue.
- **Coût par observation (perception à densité)** : le récit canonique d'une
  observation n'est formaté **qu'à l'écriture effective** en mémoire (la
  déduplication par croyance écarte la plupart des réobservations d'un voisinage
  stable) et la source `perception-<id>` est calculée une fois par entité et par
  tick. Phase de perception à 1 000 entités : ≈ 24 ms → ≈ 14–18 ms par tick ;
  meilleur de 5 essais × 40 ticks : 19,6 → 25,3 t/s. Plancher anti-régression du
  CI (20 t/s) conservé, vérifié sur la suite complète. Aucun changement
  d'empreinte ni de croyance (la source est comparée par valeur ; les checksums
  dorés restent ceux ré-épinglés ci-dessus).
- **Tests** : nouveaux cas de gate (`LocalizedResourceActionTests`,
  `CognitionKnowledgeTests`, `CausalWindowTests`, `TransmissionChainTests`,
  `RunIdentityTests`) ; les fixtures du modèle **global** déclarent
  `resources.localized = false` (elles vérifient une mécanique, pas le modèle par
  défaut) ; scénario T0–T5 « traits ⇒ décisions différentes » rendu isolant
  (physiologie inerte) pour mesurer réellement l'effet du trait.

### Added
- **`--simulation prism` — parcours Launcher de bout en bout (complément ADR-017)** : `--simulation` accepte `prism` en plus de `reference` (`SimulationProfiles.IsKnownSimulationId`, usage et messages mis à jour) ; `Program.ResolveOptions` applique le profil prism **sous** `--config` (priorité §5 : défauts → profil → surcouche → flags CLI) et le mode supervisé prépare avec la **configuration résolue complète** (sinon `--simulation prism` perdait son profil au `prepare`, qui rejouait le seul fichier de surcouche sur le profil de référence). `reference`/aucun scénario n'injecte rien : comportement historique bit-à-bit intact. Tests : `CliSimulationProfileTests` (4) + `Adr017PrismBatchTests` (3, dont un batch supervisé réel avec les arguments exacts du Launcher — `world_initialized` 1.1 et snapshots vérifiés).
- **ADR-017 — échelle temporelle configurable (spec PRISM « Profil gameplay », contrat 0.4.0)** : clé `simulation.simulatedSecondsPerTick` (défaut 60, `[1, 3600]`) + clé informative `world.metersPerUnit` (> 0) ; `SimulationClock` instanciée (`SimulationLoop.Clock`) remplace la constante statique `TicksPerSimulationMinute` ; `TemporalScale` applique les facteurs `dt = simulatedSecondsPerTick / 60` **une fois au démarrage** (classe A : besoins, moveEnergy/rest gains, régénérations/dégradation, mémoire, croyances `^dt`, confiance `^dt`, saisons ; classes B/C inchangées ; court-circuit `dt == 1` bit-exact) ; restauration bit-à-bit via `CognitionPipeline.EffectiveOptions`. Profil **`prism`** (`SimulationProfiles.Prism()` + `../../configs/simulation/prism.json` : 2 240 × 2 240, cellule 32, 6 TPS, 5 s/tick). Contrats additifs : snapshot + `simulatedTimeSeconds`, `world_initialized` description 1.1 (+ `simulatedSecondsPerTick`/`metersPerUnit`), status + `simulatedSecondsPerTick`, version observabilité **0.4.0**. Tests : `Adr017TemporalScaleTests` (25 : neutralité dt=1, équivalence 12 ticks à dt=1/12 par quantité A, validation, horloge, critères n°4-6), `Adr017TemporalContractTests` (4). Docs : **ADR-017**, ADR-005 précisée (« paramétrable » n'était que documentaire), `TICK_QUANTITIES.md` (inventaire PR 0 A/B/C), CONFIGURATION.md §6.12, API_CONTRACTS.md §2/§3. **Non-régression : goldens dorés inchangés (543 tests Core verts).**
### Added
- **Jalon ADR cognitifs (engineVersion 0.14.0)** : implémentation des 5 ADR acceptés le
  30/09/2026, tous portés par des drapeaux **désactivés par défaut** — la trajectoire du
  scénario de référence et les checksums dorés restent inchangés (pin contractuel
  0x46769cfb11c8b3a7 conservé, `DeterminismRegressionTests` vert) :
  - **D7 — Primitives d'actions** : 5 primitives atomiques ajoutées EN QUEUE de
    `DesireKind` (`Take`/`Give`/`Trade`/`Attack`/`Defend`, valeurs 9-13 — l'ordre
    historique 0-8 ne change jamais, départage déterministe préservé). `Take` transfère
    réserve → inventaire sous capacité ; `Give` (don) et `Trade` (échange fixe
    1 Food ↔ 1 Water) opèrent entre entités avec interaction sociale positive
    réciproque ; `Attack` inflige `5 × aggressivité` de dégât d'énergie (§3.15.4)
    et dégrade la sécurité de la cible (déclenche `Flee` existant) ; `Defend` réduit
    de moitié le dégât subi pendant le tick. Toutes échouent en `Blocked` sans effet
    partiel (atomicité). `Attack` n'est **jamais généré** par la délibération en V0.1
    (doctrine de progressivité §9.6.3 point 13 — réintroduction catalogale D3 temps 1).
  - **D8 — Inventaire** : structure `Inventory` (une entrée par type de ressource,
    capacité de poids `capaciteWeight` = 20, slots différés en V2 — alternative 3 de
    l'ADR) ; opérations tout-ou-rien 0 PRNG ; exposé dans le snapshot agent (champ
    additif `inventory`, émis sous drapeau) et persisté bit-à-bit (DTO additif,
    `SchemaVersion` 4 conservé, hash inchangé quand désactivé).
  - **D3 — Means-End Reasoning** : bibliothèque de plans (`PlanLibrary`) — pour un
    objectif de faim/soif, candidats `Take` (constitution de stock, modulée par le
    trait `greed` ≥ 1.0 et la capacité restante) et `Trade` (pair connu avec confiance
    > 0.5) ajoutés à la délibération ; la formule d'utilité est **inchangée** (elle
    reçoit plus de candidats). `Steal` non implémenté (arbitrage ETHICS_AND_SCOPE
    requis par l'ADR) ; `Buy` couvert par l'échange fixe.
  - **D5 — Engagements communicationnels** : structure `Commitment` (cycle Pending →
    Fulfilled/Broken/Expired, `expiryTicks` = 100) créé chez le demandeur à la
    réception d'une `Response` positive ; les entités très sociables (facteur ≥ 1.0)
    répondent aux `Request` comprises (production réelle de `Request`/`Response` —
    la file n'est plus consommée comme simple trace) ; un engagement actif ajoute un
    objectif candidat d'aide dont le bénéfice dérive de la confiance envers le
    demandeur (40 × confiance, `benefitOverride` — la formule d'utilité reste
    inchangée) ; `TrustLevel += commitmentBonus` si tenu, `−= commitmentPenalty`
    (0.15) si rompu/expiré — **une promesse rompue n'est plus sans effet** et reste
    distincte du mensonge factuel (`liePenalty`). Version minimale : un seul type
    d'engagement, pas de propagation sociale de la rupture (ADR §2).
  - **D2 — Politique de reconsidération** : étape 3bis « Contrôle de Saillance » —
    entre deux délibérations planifiées, l'intention est poursuivie sauf saillance
    (besoin franchi depuis la dernière délibération, pondération configurable) ou
    condition critique (reconsidération forcée = SEUIL_MAX, généralisation des 4
    conditions de §3.15.6) ou filet de sécurité périodique (`forcedReconsiderationTicks`
    = 50). O(k) sur les deltas des étapes 1-3, aucune reconsidération partielle.
    Fonctionne sur les signaux internes (l'ADR « Perception des Événements » dont
    elle dépendait a été rejeté le même jour).
- **Contrat d'observabilité 0.2.1 → 0.3.0** : champs snapshot additifs
  `agents[].inventory` et `agents[].commitments`, émis **seulement sous drapeaux**
  (sortie bit-à-bit identique sinon) — rétro-compatibles à la lecture.
- **13 tests** (`AdrCognitivePrimitivesTests`, `AdrDeterminismNeutralTests`) : atomicité
  des primitives, capacity-bound de l'inventaire, échange bidirectionnel atomique,
  dégât/défense, inertie des drapeaux éteints, reproductibilité drapeaux allumés.

### Fixed
- Normalisation des journaux de checksum en LF pour garantir les mêmes baselines sur Windows et Linux ; fermeture des pools SQLite avant suppression des bases temporaires dans les tests Windows.

### Added
- **Jalon U8 — Livres (SYNE-121, engineVersion 0.11.0)** : `world.books` désactivé par défaut, écriture explicite avec coût énergétique configurable débité à l’auteur, lectures distinctes et bénéfice de principe tracé ; événements `world.book_written`/`world.book_read`, snapshot `books[]` et reprise persistée. Le bénéfice cognitif est différé au futur moteur mémoire (hors U8) et les valeurs provisoires sont tracées dans ADR-014 (SYNE-120).
- **Jalon SYNE ph11c — Cycle des ressources (SYNE-070, jalon U8)** :
  - **`4ᵉ TYPE MINÉRAL`** : `ResourceKind.Mineral` (défaut `resources.mineral.initial = 0`),
    initialisé via `ResourceSettings` (enum-driven), exposé dans l'observabilité (`resources[]`
    — 4 types, API_CONTRACTS §2.1) et persisté (SQLite `resources`/`resource_snapshots`,
    `WriteResources`).
  - **`RÉGÉNÉRATION & DÉGRADATION PÉRIODIQUE`** : `ResourceStocks.ApplyLifecycle(tick, settings)`
    appliquée en **fin de tick** par `SimulationLoop.AdvanceOneTick` (ordre causal strict
    DETERMINISM.md §5, mesurée sous `TickPhase.EventsGroupsPopulation`) — régénération
    `+ regenerationRate` par tick, dégradation à chaque `degradationTick` de
    `− regenerationRate × degradationTick` (clamp ≥ 0 ; inerte sans taux) ; **0 tirage PRNG**.
  - **`VALIDATION`** : bornes `resources.{food,water,wood,mineral}.{initial,regenerationRate,
    degradationTick}` dans `SimulationOptionsValidator` (CONFIGURATION.md §6/6.7).
  - **`DÉTERMINISME & VERSION`** : `engineVersion` **0.6.0 → 0.7.0** ; checksum doré de perception
    et baseline ph10 **inchangés** (l'altération porte sur les réserves, pas sur la cognition du
    scénario de référence) — ré-épinglés pour pin contractuel (DETERMINISM.md §7).
  - Tests : `ResourceStocksTests` (+5 : minéral, régénération bornée, dégradation périodique,
    non-négativité, déterminisme du cycle) + `SimulationOptionsValidatorTests` (+1) +
    `PersistenceTests` (+1 : 4 réserves dont mineral persistées, régénération restaurée) ;
    assertions existantes `CognitionPipelineTests`/`ObservabilitySensorTests` adaptées aux
    bornes de régénération.
  - **Suite totale : 342 tests** (327 Core + 15 Console).
- **Jalon SYNE ph11d — Constructions (SYNE-071, jalon U8)** :
  - **`MODÈLE & CONFIGURATION`** : `world.obstacles` réactivé (défaut `false`,
    CONFIGURATION.md §6.8) — flag vivant + **layout initial** `world.obstacleLayout[]`
    (`StaticObstacleSettings {id, x, y, radius}`) ; carte `Obstacle` (disque) inchangée ;
    `WorldSettings` enrichi (enum-driven), défauts de layout = liste vide.
  - **`MUTATION DYNAMIQUE`** : `World.AddObstacle` validé (position bornée au monde,
    id unique, révision `ObstacleRevision` incrémentée) ; **constructions tracées** :
    `PlaceConstruction` / `RemoveConstruction` enregistrent un `EnvironmentChange`
    (`Added`/`Removed`) consommé par l'observabilité — AddObstacle reste **non tracé**
    (init/restauration de config) ; `ClearEnvironmentChanges()` pour le drain.
    `ApplyConfiguredLayout` → posé au build des mondes Console (CLI + serveur de contrôle).
  - **`GRILLE A* DYNAMIQUE`** : `AStarPathfinder.Refresh()` re-rasterise la grille
    (`_rasterizedRevision` vs `World.ObstacleRevision`) et purge le cache LRU ;
    no-op déterministe quand rien n'a changé ; câblé en tête de
    `MoveTowardDeterministicTarget` (ActionExecutor).
  - **`OBSERVABILITÉ`** : événements d'environnement **`world.construction_placed`** /
    **`world.construction_removed`** (value `{id, x, y, radius}`, `targetId`) drainés par
    `ObservabilityTickEmitter` après les boucles entités ; snapshot embarque
    **`obstacles[]`** (`{id, x, y, radius}`, ordre d'insertion — API_CONTRACTS §2.1) ;
    `engineVersion` **0.7.0 → 0.8.0**. Checksums dorés **inchangés** (scénario de référence
    sans modification d'environnement en cours de run → Refresh no-op ; 0 tirage PRNG).
  - **`VALIDATION`** : `world.obstacleLayout[]` borné (`id` non vide, `radius` > 0, `x`/`y`
    dans le monde) et rejeté si `world.obstacles` est `false`.
  - Tests : `WorldTests` (+8 : bornes, id unique, trace/révision, drain), A*
    (+4 : purge cache, re-routage après pose, no-op, re-liberation après retrait),
    `ConfigLoaderTests` (+2 : défauts + layout JSON), `SimulationOptionsValidatorTests`
    (+3 : layout valide/appel-flag/bornes), `ObservabilitySensorTests` (+3 : obstacles
    snapshot + contrats construction_placed/removed, champ obstacles additif),
    `ObservabilityConstructionTests` (+2, Console : pose/retrait drainés + déterminisme
    non-altéré). Anciennes assertions adaptées (engineVersion 0.8.0).
  - Suite totale : **362 tests** (345 Core + 17 Console).
- **Jalon U8 — Validation moteur T0–T5 (SYNE-122)** :
  - **`MilestoneT0T5Tests`** (8 tests) verrouille les jalons transverses de validation
    (ROADMAP.md §3, ROADMAP §7) :
    - **T0** — 50 entités / 1000 ticks : aucun crash, état valide (ids uniques, positions
      dans le monde, énergie ∈ [0, 100], non-NaN) et **déterminisme à l'échelle**
      (empreinte bit-à-bit des positions identique à seed égale).
    - **T1** — 50 entités / 2000 ticks : les **croyances divergent** (&gt; 1 carte de
      croyances distincte parmi les entités — expériences différentes ⇒ croyances
      différentes, décision n°14).
    - **T2** — traits différents ⇒ décisions différentes en situation **strictement
      identique** : même seed, même monde, même position, mêmes autres traits ; seule la
      curiosité (plage [0,0] vs [2,2]) change — la première divergence de décision est
      **portée par Explore** (modificateur de personnalité 0.5 vs 2.5).
    - **T3** — information locale : deux entités hors de portée ne se connaissent jamais
      (aucune croyance croisée), deux entités proches apprennent mutuellement leur position.
    - **T4** — reproductibilité du benchmark à l'échelle du jalon (débits objectifs =
      `ScaleTargetsTests` + CLI `--benchmark`, PERFORMANCE.md §9).
    - **T5** — la suite dépasse la barre du jalon (&gt; 160 tests, vérifié par réflexion
      sur l'assembly de test ; couverture mesurée **94,01 %**, ≥ 80 %).
  - **Carte purement test** : aucun changement moteur — **engineVersion inchangé (0.8.0)**,
    **0 tirage PRNG ajouté** ; checksums dorés (perception `0x27fad50065d8c4a4`, baseline
    ph10 `0x072a488aa18c05eb`) non rejoués.
  - Suite totale : **370 tests** (353 Core + 17 Console).
- **Jalon U8 — Saisons (SYNE-072)** :
  - **`CONFIGURATION`** : `world.seasons` passe d'un booléen **mort** (jamais consommé) à un
    **objet** actif (CONFIGURATION.md §6.9) — `enabled` (défaut `false`), `seasonLengthTicks`
    (360), `initialSeason` (spring), `cycle[]` = 4 définitions × facteurs par resource
    (`SeasonFactor` Food/Water/Wood/Mineral ; V0.1 : spring ×1, summer eau ×1.2, autumn
    bois ×1.2 + nourriture ×1.1, winter nourriture ×0.8 eau ×0.9 — valeurs héritées provisoires (ADR-014),
    décision n°4).
  - **`MODÈLE`** : `Season` (enum) + statique `Seasons` (`Name`/`TryParse`/`Count`) ;
    saison courante = **fonction pure du tick** `(initialSeasonIndex + tick /
    seasonLengthTicks) mod 4` — **0 tirage PRNG** (DETERMINISM.md §3) ; `SeasonDefinition`
    configurable, `SeasonChange {Previous, Current}` tracé par le monde.
  - **`RÉGÉNÉRATION`** : `ResourceStocks.ApplyLifecycle(tick, settings, seasonFactors?)` —
    les facteurs multiplient régénération et dégradation périodique (SYNE-070) en **fin de
    tick** (fauche causale SYNE-070, clamp ≥ 0), facteurs neutres si saisons désactivées.
  - **`OBSERVABILITÉ`** : événement du monde **`world.season_changed`** (`targetId` = saison
    courante, `value = {previous, current}` — API_CONTRACTS §2.2) drainé par
    `ObservabilityTickEmitter` au **tick exact** du basculement, avant le snapshot ;
    snapshot embarque **`season`**/**`seasonIndex`** (**additifs**, §2.1) ;
    `engineVersion` **0.8.0 → 0.9.0**.
  - **`VALIDATION`** : `seasonLengthTicks` &gt; 0, `initialSeason` valide, `cycle` = les 4
    saisons exactement une fois, facteurs ≥ 0.
  - Tests : `SeasonTests` (+16, Core : marche `At` (cycle/types/longueur 1), facteurs par
    saison/resource, pureté/déterminisme, `ApplyLifecycle` factorisé + dégradation bornée,
    traçage au tick exact, drain, désactivé ⇒ aucun événement, déterminisme bit-à-bit
    (FNV `ResourceLog`), snapshot `season`/`seasonIndex`, sérialiseur, événement typé,
    validateur défauts + 6 branches invalides) + `ObservabilitySeasonTests` (+3, Console :
    émission au tick du basculement, snapshot traversant l'émetteur, désactivé ⇒ silence) ;
    `ConfigLoaderTests` adapté (objet vs booléen) ; anciennes assertions adaptées
    (engineVersion 0.9.0). Checksums dorés **inchangés** (saisons désactivées par défaut
    ⇒ scénario de référence intact ; 0 tirage PRNG).
  - Suite totale : **389 tests** (369 Core + 20 Console).
- **Jalon U8 — Territoires (SYNE-073)** :
  - **`CONFIGURATION`** : `world.territories` = bloc `{enabled, zones[]}` (CONFIGURATION.md
    §6.10) — zones « points de survie » = disques `{id, centerX, centerY, radius}` (défaut 20,
    décision n°21) ; `enabled` défaut `false` ; layout posé à l'init (`ApplyConfiguredLayout`).
  - **`MODÈLE`** : `Territory {Id, Center, Radius}` porté par le monde (ordre de pose stable) ;
    l'appartenance d'une entité à une zone = **function pure des positions** (`distance ≤
    radius`, bord inclus) — **0 tirage PRNG** (DETERMINISM.md §3) ; `TrackTerritoryMembership`
    recalcule en **fin de tick** (même fenêtre causale fermée que saisons/constructions).
  - **`OBSERVABILITÉ`** : bascules tracées `TerritoryMembershipChange {Kind, Zone, EntityId}`
    (par zone telle que posée, identifiant croissant, **sorties avant entrées**), accumulées
    (`LastTerritoryChanges`/`MembersOfTerritory`) et **drainées** en événement du monde
    **`world.territory_membership_changed`** (`agentId` = entité, `targetId` = zone, `value =
    {kind}` — API_CONTRACTS §2.2) ; snapshot embarque **`territories[]`** `{id, x, y, radius,
    memberCount, members[]}` (**additif**, sérialisé seulement si suivi actif, §2.1) ;
    `engineVersion` **0.9.0 → 0.10.0**.
  - **`VALIDATION`** : `zones` rejetée si `world.territories.enabled` est `false` ; par zone :
    `id` non vide et unique, `radius` &gt; 0, `centerX`/`centerY` dans le monde.
  - Tests : `TerritoryTests` (+16, Core : layout/ordre de pose, `AddTerritory` bornes/id, bord
    inclus, Entered puis Left (ordre), accumulation + drain, désactivé ⇒ aucun suivi,
    déterminisme bit-à-bit (FNV `MembershipLog`), snapshot territoires + vide si désactivé,
    sérialiseur JSON, événement typé, validateur défauts + 6 branches invalides) +
    `ObservabilityTerritoryTests` (+2, Console : événements émis + snapshot `territories[]`
    traversant l'émetteur, désactivé ⇒ silence). Checksums dorés **inchangés** (suivi
    désactivé par défaut ⇒ scénario de référence intact ; 0 tirage PRNG).
  - Suite totale : **407 tests** (385 Core + 22 Console).
- **Jalon SYNE ph11 — Persistance & Contrôle (SYNE-110 → SYNE-113, jalon U8)** :
  - **`MODÈLE & REPRISE BIT-À-BIT` (SYNE-110/111/112, PR2 PR SYNE)** : persistance SQLite
    **11 tables** (`PRAGMA user_version=2`) — `SqlitePersistenceStore` : sauvegarde atomique de l'état
    complet (monde, entités, croyances/mémoire/relations, RNG 4×64) sur hooks `autoSaveEveryNTicks`
    (défaut 1000) / `maxBackups` (défaut 5) branchés sur `SimulationLoop.AdvanceOneTick` (rotation
    implémentée) ; reprise exacte post-crash au dernier `tick_states` ; snapshot JSON déterministe
    à côté (`SimulationSnapshotCodec`) ; **`PersistenceTests`** (5).
  - **`SERVEUR DE CONTRÔLE HTTP :5181` (SYNE-113, PR3 PR SYNE)** : contrôle **non intrusif** du
    moteur — `Simulation.Console/Control` : `ControlServer` (`HttpListener` BCL, zéro dépendance
    ADR-002/003, option CLI `--serve` + `--serve-port` défaut 5181, contrat API_CONTRACTS §3) +
    `SimulationController` (machine à états `idle→running⇋paused→finished`, boucle `RunLoopAsync`
    avec gate `ManualResetEventSlim` + `CancellationToken` par run, **0 tirage PRNG ajouté** ⇒
    trajectoire bit-à-bit identique au run ininterrompu) ; routes `POST /api/control/start {seed?, config?}`
    / `pause` / `resume` / `reset {seed?, runId?}` + `GET /api/control/status` (réponses
    `{ok, action, runId, state, tick, aliveCount, seed}`) ; finalise **ECHOS-085** (interop vérifiée
    contre le vrai `ControlClient` ECHOS) ; **`ControlServerWireTests`** (6).
  - **Suite totale : 335 tests** (320 Core + 15 Console) → **342** (327 Core + 15 Console) après le cycle des ressources (SYNE-070, bloc ph11c ci-dessus).
- **Jalon SYNE ph10 — Tests & Couverture (SYNE-100 → SYNE-102, jalon ph10, U7)** :
  - **`SUITE UNITAIRE & COUVERTURE` (SYNE-100)** : couverture lignes mesurée **96,19 %** (≥ 80 % requis ;
    Coverlet XPlat) — les deux fichiers sous le seuil passent à **100 %** : `SimulationOptionsValidator.cs`
    (278/278) via **`Ph10ValidationCoverageTests`** (27 tests / 35 exécutions — toutes les branches de
    validation : monde, sauvegarde, débits, perception, communication, besoins, croyances, catalogue
    d'actions, merge, mortalité, A*, options nulles) et `ExternalEvent.cs` (314/314) via
    **`ObservabilitySensorTests`** étendu (`message_sent` contrat de livraison, `message_received`
    contrat de réception, `agent_died` {cause, species}, `agent_spawned` parentage,
    `action_completed` réserves).
  - **`TESTS D'INTÉGRATION BOUCLE COMPLÈTE` (SYNE-101)** : **`ObservabilityChainedLoopTests`** —
    150 ticks chaînés observés **sans perte** : 1 snapshot + 1 `tick_summary` par tick, ticks contigus
    1..N (aucun trou ni doublon), toutes les trames JSON valides, 6 sous-systèmes engagés
    (`decision_made`, `action_completed`, `message_sent`/`message_received`…) + au moins un événement
    social/population ; invariant cross-check : les agents `agent_died` n'apparaissent dans aucun
    snapshot post-mortem.
  - **`NON-RÉGRESSION DÉTERMINISME` (SYNE-102)** : **`Ph10DeterminismBaselineTests`** — journal
    d'état **complet** (population, envois, groupes, naissances, décès, puis id/position/énergie/
    besoins/intention/mémoire/confiance par entité) en partie canonique — bit-à-bit identique pour
    seeds {12345, 7, 999}, divergent pour seed différent ; **nouvelle baseline épinglée
    `0x072a488aa18c05eb`** (25 ent., 200 ticks, seed 12345) documentée DETERMINISM.md §7. Golden de
    perception **`0x27fad50065d8c4a4` inchangé**, `engineVersion` reste **0.6.0** (aucune altération
    de trajectoire — tests seuls).
  - Tests : +45 (279 → **324** : **315 Core** + **9 Console**). Seuils annexe J.1 largement dépassés
    (160+ requis).
- **Jalon SYNE ph9 — Performance & Scalabilité (SYNE-090 → SYNE-093, jalon ph9, U7)** :
  - **`BUDGETS PAR TICK` (SYNE-090)** : `TickBudgetCollector` (opt-in, `SimulationLoop.Budgets`) — mesure
    du temps par sous-système (perception, mémoire/croyances, besoins/objectifs, décision/utilité,
    actions/mouvement, communication, événements/groupe/population — PERFORMANCE.md §3) + total tick ;
    part de computation = Σ phases / tick **≥ 30 %** (PERFORMANCE.md §9). Aucun coût sur le chemin
    nominal (collecteur nul par défaut), **aucun tirage PRNG** — checksum doré inchangé
    **0x27fad50065d8c4a4** même sous instrumentation.
  - **`Cibles 50/500/1000` (SYNE-091)** : mode CLI **`--benchmark`** (`--benchmark-ticks`,
    `--benchmark-populations`) — 50/500/1000 entités × seeds {12345, 999, 7} × 300 ticks :
    **≥ 2720 / ≥ 1187 / ≥ 505 t/s** mesurés (cibles 30/20/10 largement dépassées, machine de
    référence PERFORMANCE.md §9) + table des budgets par sous-système ; tests CI `ScaleTargetsTests`
    (planchers anti-régression × ~7, convention PERFORMANCE.md §9).
  - **`GRILLE SPATIALE + POOLING` (SYNE-092)** : `ObjectPool<T>` (Rent/Return, vidage au retour,
    compteurs) appliqué au buffer de tri des candidats de perception (`PerceptionSystem.SortBuffers`) —
    réduction de la charge GC sans toucher la trajectoire ; grille spatiale déjà en production
    (`SpatialGrid`, perception O(fenêtre 3×3), SYNE-012).
  - **`DÉTERMINISME PERFORMANCE` (SYNE-093)** : checksum d'état FNV-1a (id;x;y;énergie) reproductible
    bit-à-bit à seed égale — tests d'échelle (500 entités) + `TickBudgetTests` (collecte n'altère pas
    la trajectoire, golden épinglé) + checksums affichés par `--benchmark`.
  - Tests : +12 (261 → **273** Core ; total **279** avec 6 Console). Aucune altération contractuelle —
    `engineVersion` reste **0.6.0**, checksum doré **0x27fad50065d8c4a4**.
- **Jalon SYNE ph6 — Groupes & Naissance (SYNE-060 → SYNE-063, issues #29–#32, milestone ph6)** :
  - **`GROUPES` (élément de réseau social, SYNE-060/061)** : `GroupSystem` (propriété `Cognition.Groups`).
    Cohésion = min trust réciproque × affinité (1 + `sharedBeliefBonus` + `goalAlignmentBonus`),
    lien = confiance ≥ `trustThreshold` **et** affinité > 1 (décisions n°23/24) ; composantes
    union-find (racine = id min), révision LOD déterministe (`reviewIntervalTicks` = 10),
    cycle de vie par correspondance exacte des membres (turnover ⇒ dissolution + refonte),
    leader émergent = somme de confiance entrante max (tie-break id min), décisions collectives
    pondérées par la confiance au leader (quorum `consensusThreshold` = 0.5).
  - **`NAISSANCE` (fusion consentie, SYNE-062)** : `BirthSystem` — passe `reproduction.intervalTicks`
    = 100, consentement = min trust réciproque ≥ `consentTrustThreshold` 0.6 (décision n°17),
    première paire qualifiante en ordre d'id (mère = moindre), enfant au point médian clampé
    (id = max+1), `MindState.Born` → mémoire + buts + `Born` ; `NewbornMinds` fusionnées dans le
    pipeline **après** la révision des groupes (ordre causal).
  - **`HERITAGE` (mécanismes fins, SYNE-063)** : `FuseTraits(a, b, settings, seed)` — parent
    exprimant sous dominance ∈ [0, 1], mutation déterministe `SplitMix64(newTraitId, seed, tick)`
    (+ clamps [0, 2]) ; `InheritMemory(double? salienceThreshold = null)` → défaut
    `agents.inheritance.salienceThreshold` (0.01).
  - **`Observabilité (additif, contrat 0.5.0 → engineVersion 0.5.0)`** : événements
    `group_formed`/`group_dissolved`/`group_decision` (bilan de vie `lifetime`/`success`,
    turnover `membersOut`/`membersIn`) et `agent_spawned` ({childId, motherId, fatherId, species, x, y});
    snapshot `groups[]` (`WorldSnapshot.GroupSnapshot`, camelCase).
  - **`Calibration`** : `communication.transmissionRange` défaut 20 → **55** (bornes [1, 70]
    indépendantes de la perception) — le scénario défaut forme un tapis de confiance.
  - Tests : +32 (210 → **242**), dont `GroupSystemTests` (9), `BirthSystemTests` (7),
    `GroupBirthDeterminismTests` (3), mécanismes fins d'héritage (7), validations de config (3),
    observabilité (3). Document `SOCIAL_NETWORK.md` créé ; checksum doré re-épinglé **0x864e72f57e1fe0d0**.
- **Jalon SYNE ph7b — Fidélités V0.1 (SYNE-074 → SYNE-077, jalon ph7b, U6, engineVersion 0.6.0)** :
  - **`MORTALITÉ` (SYNE-074)** : `DeathSystem` — entité à énergie ≤ seuil fatal (défaut 0, `life.deathEnabled`)
    meurt ; corps retiré du monde (`World.RemoveEntity`, `SpatialGrid.Remove`), esprit purgé de la
    cognition et des groupes (`GroupSystem.PurgeDeceased`) **après** boucles entités, communication et
    naissances (ordre causal, DETERMINISM §5) ; événement `agent_died` ({cause, species}).
  - **`NAISSANCE CONSENTIE FIDÈLE` (SYNE-075)** : `BirthSystem.Qualifies` — distance ≤ `mergeRange` 40,
    ligne de vue claire (`LineOfSight.IsClear`), énergie ≥ `mergeMinimumEnergy` 30 chacune, aucun besoin
    critique (seuil `CriticalEnergy`) ; 4 tests fidélité (trop loin / LOS masquée / énergie épuisée /
    état critique) + test pipeline (gates neutralisés, naissance observée).
  - **`DÉCISION COLLECTIVE → OBJECTIFS` (SYNE-076)** : `GroupObjective {groupId, kind, consensus,
    leaderTrust, adoptedTick, expiresTick}` propagé à chaque révision (`GroupSystem.PropagateObjectives`,
    TTL = `reviewIntervalTicks`, confiance au leader, leader auto-aligné à 1.0) ; bonus d'alignement
    `CollectiveAlignBonus` 1.2 appliqué dans `UtilityEvaluator.Evaluate`/`ApplyActionSwitchMargin`
    (alignement = consensus × confiance au leader).
  - **`CHEMINEMENT A* DÉTERMINISTE` (SYNE-077)** : `AStarPathfinder` — grille rasterisée (`PathfindingSettings`,
    `CellSize` 10, disques + marge demi-cellule → cellules bloquées), voisinage ordonné, tie-break
    (f, g, x, y), heuristique octile, expansion plafonnée (`MaxExpansionCells` 4096), repli « sur place » ;
    `PathCache` LRU (`CacheCapacity` 256) ; intégré dans `ActionExecutor` quand le pas direct est bloqué ;
    aucune consommation PRNG. Tests : `AStarPathfinderTests` (8) + `ActionExecutorTests` (+2).
  - `engineVersion` → **0.6.0** ; checksum doré ré-épinglé (inchangé) **0x27fad50065d8c4a4** ;
    tests : **261 Core + 6 Console**, couverture ≥ 80 %.
- Documentation technique V0.1 complète du composant (VISION, ARCHITECTURE, DATA_MODEL, SIMULATION_LOOP, COGNITIVE_ARCHITECTURE, SYSTEMS_SPEC, COMMUNICATION_PROTOCOL, PERSISTENCE, DETERMINISM, CONFIGURATION, API_CONTRACTS, PERFORMANCE, TESTING, ROADMAP).
- Formalisation des ADR-001, ADR-002, ADR-005 à ADR-011 (Annexe F de la Monographie).
- **Socle U0 (SYNE-1)** : solution `Syne.sln`, bibliothèque `Simulation.Core` (configuration Annexe H, loader JSON générique, validation, flags CLI), `Simulation.Console` (conf résolue + sonde PRNG), tests xUnit (28). PRNG déterministe **xoshiro256\*\*** + **splitmix64** (vecteurs épinglés), `global.json` SDK 10.0.400. ADR-012 (config JSON + CLI).
- **Noyau U0 (SYNE-2)** : boucle minimale (1 tick = 1 min simulée, `maxTicks` respecté, tête/queue affichées), monde continu 500×500 non-toroidal (positions clampées), **grille spatiale uniforme** (requêtes par rayon déterministes, cellule configurable), entités typées (identité séquentielle, espèce, position, traits **8 traits [0, 2]** hérités d'un **paramétrage** plages de traits), fabrique déterministe épinglée (référence indépendante), tests xUnit (62).
- **Jalon SYNE ph1 — BDI + Perception (SYNE-010 à SYNE-015, issues #7–#12)** :
  - **Perception (SYNE-011/012)** : rayon par défaut **50** (décision n°6), confiance `1 − (d/r)×0.3` clampée [0.7, 1.0], perception **étagée** (`id % 4`), **ligne de vue** obstacle cercle (ADR-013), obstacles observés (id FNV-1a), requête `QueryCircle` bornée (fenêtre 3×3) avec **micro-benchmark CI** (< 10 ms/requête).
  - **Mémoire (SYNE-013)** : salience exponentielle (decay 0.01/0.005/0.002), seuil d'oubli 0.01, capacité 1000 avec **éviction du moins saillant**, rappel ordonné (StoredAt puis Sequence).
  - **Croyances (SYNE-014)** : faits `(subject, predicate, value)`, révision (alignement +0.2 / moyenne / **conflit** −0.1 avec création), plafond par snap, expiration (plafond 0.4) et décroissance `timeDecayPerTick`.
  - **BDI + utilité (SYNE-010)** : pipeline 10/15 étapes branché dans la boucle (perception → mémoire → croyances → besoins → désirs → délibération → intention → action), utilité `U = (benefit − cost − risk) × confidence × personalityModifier + urgency`, mouvements déterministes sans consommation PRNG.
  - **Déterminisme (SYNE-015)** : `DeterminismRegressionTests` — hash FNV-1a **épinglé** de la trajectoire perception+décision, égalité bit-à-bit entre 2 runs identiques, divergence entre seeds.
  - Tests : +60 (62 → **122**). ADR-013 (ligne de vue en V1).

### Added
- **Observabilité (SYNE-080, issue #37, milestone ph8)** : émetteur WebSocket **BCL minimal**
  (HttpListener + `AcceptWebSocketAsync`, zéro dépendance) dans `Simulation.Console` activé par
  `--observe` (`--observe-port`, défaut 5180, bind `127.0.0.1`). Contrat API_CONTRACTS §2 :
  **1 snapshot/tick** (version, runId `run-<seed>`, tick, simulatedTimeMinutes, aliveCount,
  agents[{id, species, position{x,y}, energy, hunger, thirst, fatigue, currentAction}], resources[])
  + **1 `tick_summary`/tick** + **1 `decision_made`/entité/tick** ({intention, utility}) en **JSON
  camelCase déterministe**. Aucun tirage PRNG ajouté (déterminisme préservé). Diffusion à tous les
  consommateurs connectés. Tests : `ObservabilitySensorTests` (Core, format/épinglage camelCase) +
  **`Simulation.Console.Tests`** (tests de fil WebSocket réels, 2). Suite : **129 tests**.
- **Jalon SYNE ph2 — Mémoire intergénérationnelle + Croyances + Confiance (SYNE-020 → SYNE-022, issues #13/#14/#15, milestone ph2)** :
  - **Confiance inter-entités (SYNE-021)** : `Relationships` (Interact +bonus, ObserveDeception −sanction, Tick décroissance ×`TrustDecayFactorPerTick`, défaut **0.9** — COMMUNICATION_PROTOCOL §3), confiance initiale 0.5, bonus de vérité 0.05, sanction de mensonge 0.2 ; `MindState.Trust` intégré au pipeline (Tick décroissance à chaque step).
  - **Mémoire intergénérationnelle (SYNE-020)** : `Inheritance.FuseTraits` (moyenne), `InheritMemory` (union, seuil de salience, ré-horodatage `birthTick`), `InheritBeliefs` (union, confiance max sur fait identique, source « héritage », expiration restampée) ; naissance par fusion consentie `MindState.Born(options, parentA, parentB, birthTick)` (décision n°16, COGNITIVE_ARCHITECTURE §6.6).
  - **Éviction mémoire (SYNE-022)** : `Memory.AllEntries` ; stress test — capacité 1000 **jamais dépassée** (catégories mixtes, éviction du moins saillant).
  - **Observabilité étendue (additif, contrat V0.1 inchangé)** : `AgentSnapshot.From(entity, mind, currentTick)` émet `traits`, `beliefs` (±confiance), `goals` (kind/age), `trust` (peerId/level), `memoryCount` (camelCase) — consommé par les 7 moteurs ECHOS au jalon U2 ECHOS.
  - Tests : +17 (129 → **146**). Build Release 0 warning / 0 erreur.

### Added
- **Jalon SYNE ph4 — Actions (SYNE-040 → SYNE-043, issues #20/#21/#22/#23, milestone ph4, engineVersion 0.3.0)** :
  - **Sous-système d'actions déclaratif (SYNE-040)** : nouveau `Simulation.Core/Actions` — `ActionCatalog` (définitions issues de `agents.actions.catalog`, ordre stable de l'enum, viabilité contre les réserves), `ActionExecutor` (**une action atomique par entité par tick**, itération par identifiant croissant, aucun tirage PRNG), `ActionResult`/`ActionOutcome` (Executed/Blocked + deltas d'effets). Les effets (coûts énergie, récupérations, consommation de réserve) proviennent du catalogue déclaratif (CONFIGURATION §6.2).
  - **Déplacement + obstacles (SYNE-041)** : cible pseudo-aléatoire déterministe par (id, tick, désir) via finaliseur SplitMix64 (reproductible, 0 PRNG), **pas borné par la vitesse**, clamp aux limites du monde, **jamais de pas dans un obstacle** (rejet → sur place) ; coût par défaut = `actions.moveEnergyCost` pour les actions de déplacement.
  - **Besoins déclenchés ≥ 50 + réserves (SYNE-042)** : seuils par défaut **50/50/70** (`needs.hungerTriggerThreshold`/`thirstTriggerThreshold`/`fatigueTriggerThreshold`, décision n°4) ; nouvelles actions terminales **Eat/Drink** (`DesireKind.Eat = 7`, `Drink = 8`, append) résolues depuis SeekFood/SeekWater quand la réserve est disponible ; **réserves globales** `ResourceStocks` (`Food` 100 / `Water` 1000 / `Wood` 50, régénération décision n°4), consommées par Eat/Drink et exposées `SimulationLoop.Resources` ; « instruire » reporté (jalon ph7, ROADMAP).
  - **Déclencheur d'interruption centralisé (SYNE-043)** : `InterruptionTrigger` — unique point « action en cours interrompue ? » (faim critique > 85 → Eat si réserve, sinon SeekFood ; énergie < 10 → Rest), évalué à tout tick hors délibération, utilité + marge `utilityExcessMargin`, aucune consommation PRNG.
  - **Observabilité (additif, contrat V0.1 compatible)** : événement **`action_completed`** (1/entité/tick — action, `outcome`, deltas, réserve consommée) ; snapshot ajoute **`resources`** peuplées (type/quantity, DATA_MODEL §8) ; `engineVersion` → **0.3.0**.
  - **Config** : `SimulationOptionsValidator` chemins corrigés (`agents.actions.deliberation.*`/`interruption.*`, défaut ph3) + validation `needs.*TriggerThreshold` et catalogue complet.
  - **Déterminisme** : checksum de trajectoire **recalculé** (0xe8d69e462fc22df7 → **0xdfbc9a6c4a1d8122**, DETERMINISM.md §6) ; contrat « 0 tirage PRNG » préservé.
  - Tests : +30 (166 → **197**, dont 3 `Simulation.Console.Tests`). Build Release 0 warning / 0 erreur.

### Added
- **Jalon SYNE ph5 — Communication (SYNE-050 → SYNE-054, issues #24/#25/#26/#27/#28, milestone ph5, engineVersion 0.4.0)** :
  - **Sous-système de communication (SYNE-050)** : nouveau `Simulation.Core/Communication` — `Message` (enum `MessageType` des 7 types, id `ulong` **SplitMix64 déterministe** — 0 PRNG global, `Relayed()` applique `hops+1` et `confidence × hopConfidenceDecay`), `CommunicationState` (file sortante bornée, file entrante bornée, `SentThisTick` partagé envois+relais, ensemble `RelaySeen` anti-boucle), `CommunicationSystem.Step` (**une passe par tick** : *diffusion* par identifiant croissant puis *relais*, `PERFORMANCE.md` — `batchCommunication`). Pulsation « Information » émise par toute entité sociable (`sociability ≥ 0.5`) percevant une entité vivante (`perceived-{id}#{x},{y}`) — partage public.
  - **Publicité + interception (SYNE-051)** : toute entité dans la portée (`transmissionRange`, **20 u. héritée — décision n°7**) et en **ligne de vue** (`LineOfSight.IsClear`) reçoit, **quelle que soit la cible** (décision n°8) ; réception capée `maxReceivesPerTick` (une réception écartée ne coûte rien).
  - **Coûts hérités configurables (SYNE-052)** : décision n°9 — envoi **0.5 + p×0.1**, réception **0.2 + p×0.05** (`sendEnergyCost`/`sendEnergyPayloadFactor`/`receiveEnergyCost`/`receiveEnergyPayloadFactor`), appliqués via `BodyNeeds.ExertEnergy`.
  - **Protocole de confiance (SYNE-053)** : décision n°10 — relais **× 0.9/hop** (`hopConfidenceDecay`), borné `maxHops` (défaut 2, câble public), `SenderId` d'origine préservé ; confiance effective = confiance du message × confiance du récepteur envers l'émetteur (`Relationships.TrustWith`, inconnue 0.0) + marquage `Interact` ; incompréhension (5 %) par tirage déterministe `SplitMix64(receiverId, messageId)`.
  - **Observabilité (additif, contrat V0.1 compatible)** : événements **`message_sent`**/**`message_received`** (`EventSensor`, `ObservabilityContract` 0.4.0) diffusés par `ObservabilityTickEmitter` après les boucles entités ; `engineVersion` → **0.4.0**.
  - **Config** : clés `communication.*` (transmissionRange, relayEnabled, maxHops, coûts, facteurs, hopConfidenceDecay) + validation (`SimulationOptionsValidator`, CONFIGURATION §6.3).
  - **Déterminisme** : checksum de trajectoire **recalculé** (0xdfbc9a6c4a1d8122 → **0x6aa2b2d87b32a8a5**, DETERMINISM.md §6) ; contrat « 0 tirage PRNG » préservé (id + incompréhension via SplitMix64 stable).
  - Tests : +13 (197 → **210**, dont 3 `Simulation.Console.Tests` ; `CommunicationSystemTests` : portée/LOS, interception, coûts n°9, confiance récepteur, caps, relais × 0.9/hop + maxHops, déterminisme). Build Release 0 warning / 0 erreur.

### Added
- **Jalon SYNE ph3 — Décision + Utilité (SYNE-030 → SYNE-033, issues #16/#17/#18/#19, milestone ph3, engineVersion 0.2.0)** :
  - **Formule d'utilité complète (SYNE-030)** : `U = (benefit − cost − risk) × confidence × personalityModifier + urgency` ; **bonus d'alignement ×1.2** (`deliberation.alignBonus`) quand l'action rejoint l'objectif courant ; seuils critiques **configurables** faim > 85 / énergie < 10 (`interruption.criticalHunger`/`criticalEnergy`, COGNITIVE_ARCHITECTURE §6) ; **hystérésis anti-oscillation** `actionSwitchMargin` (défaut 0.05, `ApplyActionSwitchMargin`) — ne changer d'action que si elle surpasse l'action courante de la marge.
  - **Sélecteur d'action + fréquence de délibération (SYNE-031)** : sélection déterministe par utilité maximale ; **fréquence configurable** (`deliberation.intervalTicks`, défaut 10 — décision n°14, LOD « 1 tick tous les 10 ») avec **holdover** de l'intention entre deux délibérations, décalée par entité (lissage de charge) ; **trace `DecisionRecord`** complète (tick, entité, scores par action, délibéré/interrompu — COGNITIVE_ARCHITECTURE §7).
  - **Interruptions d'actions (SYNE-032)** : `TryInterrupt` — besoin critique dont l'utilité surpasse de > `utilityExcessMargin` (10) l'action en cours reprend la main, y compris entre deux délibérations (décision n°15) ; décision interrompue tracée.
  - **Conflits de priorités (SYNE-033)** : `PriorityConflictResolver` — candidats à moins de `conflictTieMargin` (0.5) du maximum → **résolution probabiliste `p = drive × confidence / Σ`**, tirage **SplitMix64 déterministe sans PRNG** (décision n°22, aucun arbitraire d'ancienneté ; à force nulle, ordre du catalogue stable).
  - **Observabilité (additif, contrat V0.1 compatible)** : `decision_made` ajoute `deliberated`/`interrupted` (bool) par tick ; snapshot ajoute `engineVersion` (déterminsime : `0.2.0`, épinglé).
  - **Déterminisme** : checksum de trajectoire **recalculé** (0xab56603aedd578af → 0xe8d69e462fc22df7, DETERMINISM.md §6) — délibération à fréquence + interruptions altèrent volontairement la trajectoire ; contrat « 0 tirage PRNG » préservé.
  - Tests : +20 (146 → **166**, dont 2 `Simulation.Console.Tests`). Build Release 0 warning / 0 erreur.

### Changed
- ARCHITECTURE.md : §4 (couche applicative réelle, Dockerfile reporté) et §6 (PRNG défini) mis à jour.
- (SYNE-2) ARCHITECTURE.md : §4 précise la couche implémentée (mondes, entités, grille, boucle).
- (SYNE ph1) DATA_MODEL, COGNITIVE_ARCHITECTURE, SYSTEMS_SPEC : rayon défaut 50, ligne de vue V1 (ADR-013), obstacles cercle V0.1.
- (SYNE ph1) CONFIGURATION : clés perception/mémoire/croyances/actions/dérives de besoins alignées sur l'implémentation.
- (SYNE ph1) DETERMINISM : contrat « pipeline = 0 tirage PRNG », tests de régression.
- (SYNE ph1) PERFORMANCE : méthodologie micro-benchmark grille (SYNE-012).
- (SYNE ph1) TESTING : périmètre 122 tests, commandes par filtre.

### Deprecated
- (aucun)

## [0.0.0] — à venir

Version initiale (prototype V1/V2 de la Monographie référencé comme [HÉRITÉ]).

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 17 septembre 2026 | Création | Documentation V0.1 |
| 21 septembre 2026 | Socle U0 : solution, config, PRNG, ADR-012 | SYNE-001 / SYNE-005 / SYNE-006 |
| 21 septembre 2026 | Noyau U0 : boucle, monde + grille, entités + traits | SYNE-002 / SYNE-003 / SYNE-004 |
| 21 septembre 2026 | Jalon SYNE ph1 : BDI + Perception | SYNE-010 → SYNE-015 |
| 21 septembre 2026 | Jalon SYNE ph2 : Mémoire intergénérationnelle + Croyances + Confiance | SYNE-020 → SYNE-022 |
| 21 septembre 2026 | Jalon SYNE ph3 : Décision + Utilité (engineVersion 0.2.0) | SYNE-030 → SYNE-033 |
| 22 septembre 2026 | Jalon SYNE ph4 : Actions déclaratives + réserves (engineVersion 0.3.0) | SYNE-040 → SYNE-043 |