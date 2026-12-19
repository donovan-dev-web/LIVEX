# CHANGELOG — PRISM (documentation V2)

**Composant** : PRISM
**Statut** : [STABLE]
**Dernière mise à jour** : 19 décembre 2026

Format : Keep a Changelog. Ce fichier retrace la **documentation** de PRISM V2.

## [Unreleased] — Documentation V2

### Changed — **recalage du scénario couplé G5 500 ticks (SYNE seul, PRISM inchangé ; REV-93 § 14)**

- Sur `22b2aed`, sans autre changement, deux mesures identiques donnent **`6f2bd59da5310f66`** (49 450 décisions dont 48 963 ciblées, 7 728 commandes, 39 chaînes `[chest, stone_hoe, wooden_bucket]`, 4 abandons, 207 fabrications, log 121 / stone 81, `source_not_found` durable 134, cibles écartées 106) contre `7a36720ea1a6fffe` avant (49 450 décisions, 7 715 commandes, 36 chaînes, 10 abandons, 193 fabrications, log 117 / stone 77). Aucun code PRISM ni configuration modifiés ; `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés.

### Fixed — **pas de prélèvement sauté sur une matière réservée par un pas suivant (SYNE seul, PRISM inchangé ; REV-93 § 14)**

- **Correctif** : `PrismProductionExecutive.RequiredGather` fait entrer dans le contrôle du saut d'étape `Gather` ce que les pas suivants du plan réservent déjà de la matière (entrées des fabrications à venir, moins leurs sorties du même objet et les prélèvements ultérieurs) ; une matière portée mais réservée par un pas suivant ne fait plus sauter le prélèvement. Test `TryNext_DoesNotSkipAGatherWhenCarriedItemIsReservedByALaterCraft` ajouté. Aucun changement de pondération, de seuil ou de comportement.
- **Mesures (deux passes identiques par run)** : `full.json` 500 ticks `input_missing` 143 → **0**, abandons 12 → **5**, chaînes 5 → **8**, fabrications 191 → **204**, log 93 / stone 97 ; run 2 000 ticks (5 objectifs) `input_missing` 0, abandons 41 → **4**, chaînes 58 → **66**, fabrications 306 → **352**, 35 plantations / 16 récoltes, log 164 / stone 172. Empreintes recalées : référence `6e19d36b3d81ddd1` → **`06dddb76c9f87980`**, run 2 000 `93ba7a4a4936772a` → **`7cbb1f95c2fbe7ba`** ; G5 500 ticks recalé au commit de recalage (`6f2bd59da5310f66`).
- **Tests** : SYNE **942/942** (Core 662, Console 280) ; PRISM non rejoué (code inchangé), 637/637 au relevé antérieur.

### Fixed — **agriculture débloquée et `criticalThirst` retiré (SYNE seul, PRISM inchangé ; REV-93 § 10)**

- **Correctifs** : `FeasibilityLaw.SurvivalHorizonTicks` pour les bénéfices différés, `BenefitDelayTicks["Cultivate"]` à 450 ticks, `AgriculturalDesires.CanAct` contre l'hystérésis sans houe ; `criticalThirst` câblé dans `InterruptionTrigger` mesuré négatif sur G5 500 (26 chaînes, 117 fabrications contre 36, 193) puis retiré (seuil, validation, branche, tests).
- **Mesures (2 000 ticks, `full.json` + 5 objectifs, graine 7, 100 agents)** : **20 plantations / 13 récoltes** contre 0 / 0, 58 chaînes contre 60, 306 fabrications contre 208, log 149 / stone 140 contre 119 / 192, `source_not_found` durable 394 contre 1 239 ; faim 90,7 / 81 à 100, soif 96,3 / 91 à 100 ; 1 009 refus `no_water` résiduels. Empreinte `7552dd605a815982` contre `2e8c6ee434bfe6a5`.
- **Recalage** : référence `full.json` 500 ticks `e35350ca9c15c84c` → **`6e19d36b3d81ddd1`** (18 → 5 chaînes), G5 500 `438af576bdc2d5cc` → **`7a36720ea1a6fffe`** (38 → 36 chaînes), run 2 000 `2e8c6ee434bfe6a5` → **`7552dd605a815982`** (deux mesures identiques pour les 500, trois pour le 2 000). `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés.
- **Tests** : SYNE **941/941** (Core 662, Console 279) ; PRISM non rejoué (code inchangé), 637/637 au relevé antérieur.

### Fixed — **correctif du recul de production du 19 décembre 2026 : soif retirée de `BodyNeeds.IsCriticalFor` (REV-93 § 9)**

- **Cause et correctif (SYNE seul, PRISM inchangé)** : la soif dans `BodyNeeds.IsCriticalFor` donnait le bonus critique global (+10 à tout désir) à presque tous les agents ; `Rest` (46,84) passait devant `Produce` (46,75). La soif est retirée de `IsCriticalFor` ; test `Urgency_ThirstAlone_DoesNotTriggerCriticalBonus` ajouté.
- **Mesures (2 000 ticks, `full.json` + 5 objectifs, graine 7, 100 agents)** : 60 chaînes contre 28, 208 fabrications contre 120, log 119 / stone 192 contre 90 / 81, `furnace`, `stone_hoe` et `stone_pickaxe` sortis ; `source_not_found` 1 332 (durable 1 239) contre 1 467 (1 374). Empreinte `2e8c6ee434bfe6a5` contre `8c26d9460dcd12ee`.
- **Recalage** : référence `full.json` `87c239645d919abd` → **`e35350ca9c15c84c`**, G5 `a1ab393458283fb7` → **`438af576bdc2d5cc`**, run 2 000 `8c26d9460dcd12ee` → **`2e8c6ee434bfe6a5`** (deux mesures identiques pour chacun). `contentHash`, empreintes de monde, neuf dorées, R1 et fixtures inchangés.
- **Tests** : SYNE **937/937** (Core 658, Console 279) ; PRISM non rejoué (code inchangé), 637/637 au relevé antérieur.

### Fixed — **passe technique du 19 décembre 2026 : production PRISM, ressources initiales filtrées, pack minimal et empreintes recalées**

- **Production PRISM** : la cible est validée avant d'armer la macro ; une case d'approche est choisie et la cible est réservée ; les sites minés sont rafraîchis ou retirés ; le cooldown s'applique à tous les refus de source (`source_not_found`, `not_perceived`, `not_adjacent`) — `MacroActionSystem`, `AgentLifecycleSystem`, `MacroPerceptionCompiler`, `MacroActionCommandHandler`, `MacroActionTickPhase`. Côté SYNE, `PrismResourceSites` ajoute `Remove`/`RemoveByApproach` et un cooldown sur tous les refus de collecte.
- **Survie** : `Consommer` est retiré de `lastCommands` ; `pendingConsumption` n'est appliqué que sur `IsMacroFinished` (et nettoyé sur `action_failed`) ; soif ajoutée à `BodyNeeds.IsCriticalFor` (`criticalThirst`, défaut 85) ; `EnergyCost`/`EnergyRecovery` appliqués dans `ApplyExternalConsumption`.
- **Pack minimal et génération** : `prism/content/minimal/params.json` passe à **417 piles de 8 galettes = 3 336 unités** ; `InitialGroundResourceGenerator` filtre les ressources initiales sur les composantes peuplées (`MovementRules`) ; `WorldGenerator` et `PrismHostRuntime` suivent pour la génération et la restauration ; furnace gardé à 8 pierres.
- **Recalage** : `contentHash` `4C73929B…9DDB6` → **`0E29A101C51AAA5EC883CF6471D9E11C3C1FFEA29F2644902851912E41B56EE1`** ; trois empreintes de monde recalées, neuf dorées, R1 `4e3e534497ef5f5c`, référence `full.json` `87c239645d919abd` (deux mesures identiques), G5 `a1ab393458283fb7`, run complet 2 000 ticks `8c26d9460dcd12ee`. Détail : `DETERMINISM.md` table du 19 décembre et `TESTING.md` §3.3.
- **Mesures** : run complet 2 000 ticks, 0 décès, 100/100 esprits ; croyances 805 405 → 110 985, expirées 0 (contre 444 477 au tick 499), checkpoints ~59 Mo (contre 186,6–264,7 Mo), décision 125,0 → 72,2 ms/tick, coût propre SYNE 178,8 → 108,4 ms/tick ; **production en recul** (28 chaînes contre 41, `source_not_found` 1 467 contre 338) et faim/soif encore hautes (60/100 à faim 100, 88/100 à soif 100 au tick 1999) : écarts ouverts, détail dans `../reviews/REV-93-GRAINE-2026-12-13.md` § 8.
- **Tests Release** : PRISM **637/637** (Core 276, Content 85, Host 104, Viewer 113, Contracts 25, Architecture 10, Bots 24) ; SYNE **936/936** (Core 657, Console 279).

### Fixed — **commande du run couplé de référence et empreinte `full.json` recalée (18 décembre 2026)**

- **Documentation seule, aucun code, test ni pack.** `TESTING.md` §3.3 et `DETERMINISM.md` §4
  nomment la commande exacte du run couplé de référence (scénario `full.json`, `prism-host` +
  `Simulation.Console.dll`, pack minimal `contentHash`
  `4C73929B3CD15459F935F36ACEC4A89531C38B8CD4BA1B810291CF2A9299DDB6`, graine 7, 100 agents,
  500 ticks, sans `--production`, deux exécutions identiques) et recalent l'empreinte documentée
  à **`9f92a3a5bf692e39`** (arbre courant, REV-145 compris ; 49 450 décisions, 9 470 commandes).
  L'autre scénario couplé G5 (config par défaut, sans partage, `--production
  stone_pickaxe,chest,wooden_bucket,stone_hoe,furnace`) est nommé avec son empreinte
  **`3b9be7371b73c000`**, inchangée par REV-145. Les mentions de l'ancienne valeur sont retirées
  de `CHANGELOG.md`, `DETERMINISM.md`, `TESTING.md` et `ISSUES.md`.

### Added — **pack PRISM de l'expérience E1 — Colonies (REV-49, 18 décembre 2026)**

- **Nouveau pack `prism/content/e1-colonies/`** (`livex_e1_colonies` `0.1.0`, scellé,
  `contentHash` `3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90`) : contenu de
  base du pack minimal et ressources distribuées — mares de 13 colonnes sur une grille de
  64 blocs (`world.ponds` `spacingRegions: 4`, `radius: 2`), 312 piles de nourriture et de
  matériaux réparties sur la carte entière (`initialResources`, 18 champs `[0, 0, 256, 256]`),
  `updates` déclaré avec `grass` et `dirt` (REV-04). Outils (`stone_hoe`, `stone_pickaxe`,
  `iron_pickaxe`) par leurs recettes, jamais dans les piles initiales ; `wheat_seed` obtenue par
  le minage de l'herbe (`chancePermille: 1000`), aucune graine initiale ; aucun champ de colonie,
  de chef ou de groupe.
- **Preuves** : `Prism.Content.Tests/E1ColoniesPackTests` (5 tests : validité et règles du
  monde, outils et graines, loi de survie du 13 décembre sur les graines de campagne 1101 et
  1201 à 1205, au moins six zones d'eau séparées de plus de 50 blocs avec nourriture et herbe
  à 64 pas de marche, scellement du hash) ; `WorldComponentResourceLawTests` couvre désormais
  neuf packs sur la graine 23. Les huit packs existants et leurs `contentHash` ne bougent pas,
  ni les trois empreintes de monde du pack minimal.
- Détail et limites : [`CONTENT_SPEC.md`](CONTENT_SPEC.md) §5.2,
  [`../experiments/E1-COLONIES.md`](../experiments/E1-COLONIES.md) §3.1.

### Fixed — **eau garantie répartie à 64 pas et nourriture à portée d'eau (REV-142 suite, REV-144, 18 décembre 2026)**

- **Loi du monde répartie dans toute la composante.** Dans `ComponentResourceGuarantee`,
  la mare garantie d'une composante sans eau est posée au **centre de graphe** au sens du nombre
  de pas de marche (colonne qui minimise la distance maximale à toutes les cases praticables,
  ordre canonique à égalité, hors point d'articulation, avec case d'approche à portée de boisson).
  Si la composante dépasse 64 pas de marche depuis ce point, des mares d'une colonne sont posées
  de proche en proche sur la case la plus éloignée des approches existantes, jusqu'à ce que toute
  la composante soit à 64 pas de marche au plus d'une approche garantie. La pile garantie d'une
  composante sans nourriture est posée à 64 pas de marche au plus d'une approche d'eau garantie
  (ou de l'eau existante) ; rien n'est ajouté si la composante a déjà de la nourriture.
  Déterministe (ordre canonique, files FIFO, aucun tirage).
- **Mesure graine 23, pack minimal, mesa.** La composante 0 passe d'une mare `(0,0)` à **8 mares
  garanties** `(0,123)`, `(0,247)`, `(10,0)`, `(123,250)`, `(131,0)`, `(247,255)`, `(250,127)`,
  `(255,0)` ; distance maximale à une approche 63 pas ; distances minimales de a1 / a5 / a9 / a12
  à une approche 8 / 30 / 48 / 18 pas (0 / 92 / 172 / 480 avant) ; 4 piles de nourriture
  inchangées. Les neuf packs ont 0 défaut sur la graine 23.
- **Empreintes.** Aucun `contentHash` modifié ; les trois empreintes de monde du pack minimal
  sont recalées une fois (anciennes valeurs citées dans le test et `DETERMINISM.md`) : graine
  12345 `1 609 441 484 941 450 332` → **`6 687 859 431 950 343 370`** ; graine 424242
  `16 542 610 147 175 108 735` → **`3 793 211 542 493 685 483`** ; graine 999
  `14 775 798 478 994 139 528` → **`15 843 328 827 675 763 657`**. Empreintes de bots : deux bougent
  parce que les nouveaux mares de bordure entrent dans la perception 2D de leurs agents —
  `DeterministicCampaignTests` `random` graine 2 `46f6b6d83296b737` → **`76daccc187271d6f`**
  (site d'apparition `(8,229)` proche de la mare `(0,247)`) et R1 réduite `9caa1ae9ceb79bb8` →
  **`fc292f0405b7b5bf`** (agent outils à `(247,131)`, voit `(250,127)` à 5 blocs) ; les huit
  autres dorées (random graines 1 et 3, trois `greedy`, trois `planner`) et l'audit de matière
  restent inchangés. Empreinte couplée de référence (scénario `full.json`, graine 7, 100 agents, 500 ticks, deux
  exécutions identiques ; valeur de l'arbre courant avec REV-145 comprise) : `c6b35eeb37ee0a71`
  → **`9f92a3a5bf692e39`** (scénario G5 de REV-145 : `3b9be7371b73c000`, inchangé). Tests :
  `WorldComponentResourceLawTests` gagne quatre cas limites plus la loi sur les neuf packs.
  Détail : [`WORLD_GENERATION.md`](WORLD_GENERATION.md) §3.3.

### Fixed — **une eau et une nourriture dans chaque composante de marche (REV-142, 18 décembre 2026)**

- **Loi du 13 décembre tenue à la génération.** `ComponentResourceGuarantee` (appelée par
  `WorldGenerator.Generate` après les piles initiales) étiquette les composantes de marche avec la
  règle de pas du monde, pose une mare d'une colonne (hors point d'articulation, avec case
  d'approche à portée de boisson) dans toute composante sans eau buvable, et une pile d'un objet
  comestible dans toute composante sans nourriture. La couronne de bordure (6 000 cases) et les
  petites composantes, peuplables par un client mais hors mares et hors sites d'apparition, ne
  violent plus la loi. Aucun paramètre de pack ni `contentHash` modifié ; trois empreintes de
  monde recalées. Détail : [`WORLD_GENERATION.md`](WORLD_GENERATION.md) §3.3.

### Added — **la berge est un contact (REV-89, 13 décembre 2026)**

- **Loi du monde, pas consigne d'agent.** Quand la cible d'une marche n'est pas atteignable — une
  case d'eau, où l'on ne se tient jamais —, l'hôte pose d'abord la démarche sur une case
  **adjacente** à la cible (cube 3×3×3, écart de niveau ≤ 1) qui soit atteignable, dans l'ordre
  canonique (y puis x) ; à défaut seulement, il retient la case atteignable la plus proche (REV-86).
  L'ordre publié porte la case retenue.
- **Aucun changement de contrat.** `Consommer` accepte déjà un bloc buvable dans le cube 3×3×3
  autour des pieds : un agent posé sur la berge boit depuis ce contact, sans nouvelle commande ni
  nouveau champ. La perception d'une eau non atteignable n'est pas censurée.
- **Mesure** : deux passes identiques sur la graine 23 (`3d94c3aaad1cd71c`) et sur la graine 31
  (`10a27b644221deff`) — **mêmes empreintes que REV-86 et REV-87** : le couplage SYNE ne vise jamais
  une case d'eau, la loi reste offerte et non exercée. Les bots, eux, la rencontrent : empreintes
  dorées `random` des seeds 1 et 3 ré-épinglées. Voir `docs/reviews/REV-89-BERGE-CONTACT-2026-12-13.md`.

### Fixed — **une cible hors de la composante n'est plus une impasse (REV-86, 13 décembre 2026)**

- **Loi du monde, pas consigne d'agent.** Quand une commande `Aller` vise une case que l'agent ne
  peut pas joindre — elle est hors de sa composante connexe —, l'hôte cherche d'abord la cible au
  budget du monde, puis, si elle n'y est pas, pose la marche sur la case atteignable la plus proche
  (distance de Chebyshev, ordre canonique pour les égalités). L'ordre publié porte la case retenue.
  Mesuré sur la graine 23 : `path_budget_exceeded` 312 → **0**, repas 325 → **381**, `Drink`
  2 133 → **2 716** ; trois empreintes dorées du bot `random` ré-épinglées après ce gain mesuré.
  Rapport : `docs/reviews/REV-86-COMPOSANTE-2026-12-13.md`.

### Added
- **Des mares intérieures, et un masque de région déchiffrable (REV-79, 12 décembre 2026)** : le pack minimal déclare `world.ponds` (`spacingRegions: 2`, `radius: 2`) — une mare tous les 32 blocs dans les zones entièrement plaine ou forêt, bassin de deux blocs rempli d'eau **en surcharge** jusqu'au niveau du sol, chaque cellule en zone `Shore` (donc ni site d'apparition ni arbre dedans). Motif : la soif monte de 0,7 point par tick et un `Drink` rend 30 points (lois de SYNE), soit une boisson toutes les 43 ticks ; à une cellule par tick cela borne le trajet utile à une vingtaine de cellules, et une carte où l'eau n'existe qu'au bord rend la survie impossible. `WorldGenerationResult.PondBlocksPlaced` compte les blocs d'eau posés. La correspondance **tag → bit** du masque de région est publiée par `Prism.Core.Perception.RegionTagMask` (bit = identifiant de registre = index du nom trié par ordinal ; `drinkable` = bit 2 pour le pack minimal), utilisée par `PerceptionRuleRuntimeCompiler` et documentée dans `AGENT_INTERFACE.md` §5.3. Le monde du pack change : empreintes dorées V2 et des bots ré-épinglées (valeurs et causes dans les tests), et le `contentHash` du pack passe de `2E117BAC…DFB7C` à `4C73929B…99DDB6`. Contrat d'agent inchangé ; `CONTENT_SPEC.md` §5.1 et `AGENT_INTERFACE.md` §5.4 à jour.

### Fixed
- **Une recherche de nourriture se parcourt, et pas de marche vers sa propre case (REV-83, 13 décembre 2026)** : côté pont, une cible de type `point` devient un `Aller` (une direction à parcourir) et non un `ObtenirObjet` (un prélèvement sans source, refusé `source_not_found`) ; un `Aller` dont la cible est la case courante de l'agent n'est plus émis. Graine 23 : faim minimale 20 à 34 au lieu de 100, consommations 221 → 318, marches à `stepCount = 0` 107 → 0. Contrat inchangé, `AGENT_INTERFACE.md` §5.2 précisé.
- **Une seule marche en vol par agent (REV-82, 12 décembre 2026)** : côté pont, `Aller` reste en vol jusqu'à son issue et n'est pas réémis pendant ce temps. La réémission toutes les 30 ticks créait une nouvelle commande qui remplaçait l'ordre de déplacement avant son avance — agent immobile, `Aller` jamais clos, faim et soif saturées (graine 7 : agent 5, 27 marches ouvertes à la fin, 40 départs pour 16 clôtures). Après correctif : 3 marches ouvertes au plus par agent, `Drink` 967 → 2 091. Contrat inchangé, `AGENT_INTERFACE.md` §5.2 précisé.
- **Une prise d'objet au sol se borne à la place libre (REV-81, 12 décembre 2026)** : `ObtenirObjet` demandait la quantité nominale (12 objets) et refusait **tout** quand la place manquait, même s'il restait de quoi ranger une partie : 832 `capacity_reached` sur la graine 23, alors que les agents portaient un sac partiellement plein. `AgentInventory.FreeSpace` compte maintenant la place libre en **objets** (piles entamées du même objet + emplacements vides × `maxStack`), `TakeGroundItem` prélève `min(demande, place libre, pile)` et publie la quantité réellement prise (`quantityAcquired`). `capacity_reached` ne reste que pour une place libre nulle. Empreintes dorées et audits de matière inchangés. Documenté dans `AGENT_INTERFACE.md` §5.2.
- **Les piles de départ suivent les sites d'apparition (REV-80, 12 décembre 2026)** : `initialResources` est posé **après** la sélection des sites (couche 7), et l'aire de chaque champ est **recentrée** sur la moyenne des sites d'apparition (même largeur et hauteur, bornée au monde). Un monde qui déplace les agents — mares, relief — déplace la réserve avec eux. Aucun tirage nouveau : le flux par `id`, le nombre de piles et la quantité ne changent pas ; les cases en eau restent exclues. Le champ reste réversible (section absente = pas de pile). Empreintes dorées des bots ré-épinglées (les bots croisent d'autres piles ; valeurs et causes dans les tests), `WorldHash` et empreintes V2 **inchangés**. Documenté dans `WORLD_GENERATION.md` (couche 8) et `CONTENT_SPEC.md` §7.
- **Un seul ordre déplace le corps, et `Aller` différé n'est plus relancé (REV-77, 12 décembre 2026)** : `AgentLifecycleCommandHandler.ResolveDeferred` répondait en ré-exécutant `Execute`, donc `StartMoveOrder` recalculait l'A\* et **remplaçait** l'ordre à chaque tick (même `commandId`, 27 puis 25 pas restants, `action_started` répété). Il répond `Scheduled`. Une macro-action réussie **prend le corps** : `AgentLifecycleSystem.TryCancelMoveOrder` expose la marche en vol (commande, destination, pas restants) et `MacroActionCommandHandler` l'annule en publiant `action_failed` raison `superseded` — `path_interrupted` venait de deux systèmes qui écrivaient la même position (ordre lancé t=72, cassé t=73 le tick d'un pas de macro). Contrat documenté dans `AGENT_INTERFACE.md` §5.2. Mesure couplée, 2 000 ticks : `path_interrupted` 29 → 10, `action_already_active` 27 → 12, 46 `superseded` explicites. **Empreintes dorées ré-épinglées** (bots `random` seed 1/2/3, `greedy` seed 1, campagne R1, monde V2) : le pack minimal porte `initialResources` depuis REV-76 et `Aller` ne se relance plus ; valeurs re-mesurées sur deux passes identiques, anciennes valeurs citées dans les tests.
- **Une prise d'objet au sol concurrente ne tue plus l'hôte (REV-76, 12 décembre 2026)** : le contrôle préalable de `TakeGroundItem` lit la pile, puis applique la prise ; entre les deux, un autre agent peut avoir prélevé la même pile. Le cas rendait `InvalidOperationException: Ground-item pickup changed after successful preflight` et un **HTTP 500** en pleine boucle (`/data/tick`), mesuré au tick 614 d'un run couplé de 2 000 ticks dès que le pack par défaut a mis de la nourriture au sol. La course rend maintenant un refus attribué (`item_missing`) et un échec d'inventaire rend la pile au sol (`capacity_reached`), sans perdre de matière. Aucune règle de jeu nouvelle : c'est le comportement que le même contrôle promet déjà en cas de quantité insuffisante.

### Added
- **Le pack par défaut porte de la nourriture (REV-76, 12 décembre 2026)** : `content/minimal/params.json` déclare `initialResources` — `default-flatbread`, `flatbread` × 8, 80 piles sur `[16, 16, 224, 224]` (640 galettes, couche 8 de `WORLD_GENERATION.md`). `contentHash` du pack `603EBB24…B16EE9E1` → `2E117BAC5DFA56A5DB420B4491EADEC30CE083111F9CBF190E51C26EF43DFB7C`. L'eau reste celle de la génération (tag `drinkable`, effet `drink_water`) ; valeurs par défaut et réversibles, détaillées dans `CONTENT_SPEC.md` §5.1 et `MANUAL_RUN.md` §5.1.
- **PRISM-147 — l'outil de la dernière action réussie entre dans l'état de soi (12 décembre 2026)** : `self.lastToolUse` porte `{toolItemTypeId, tick}` — l'outil qu'un agent a **réellement employé** lors de sa dernière action réussie, et le tick de cette action. L'identifiant est un `itemTypeId` du même registre que `inventory[]`, aucune nomenclature nouvelle. **L'élément entier est omis tant qu'aucune action réussie n'a pris d'outil** : jamais un zéro, jamais un objet vide, jamais une valeur inventée. Une seule définition du succès, celle du dispatch : `CommandExecutionResult.Succeeded` **et non différé** — une action seulement planifiée n'a encore rien fait. Rien n'est écrit sur l'usage de la clé : c'est une capacité offerte, pas une règle. Contrat porté en **`1.2.0`** (fil, document, `$id` des cinq schémas, `tick-request` compris) ; `lastToolUse` est aussi dans le schéma d'observation et dans le checkpoint de l'agent (v4). 6 tests ajoutés.
- **PRISM-144 — le fil et le contrat disent la même version (12 décembre 2026)** : `ProtocolVersion.Current` vaut `1.1.0`, valeur annoncée par chaque enveloppe et déclarée en vigueur par `API_CONTRACTS.md` (en-tête, §8 et historique), `API_CONTRACTS-2.0.0.md` et le `$id` du schéma. La mineure ne couvre que des ajouts additifs : `engagement` sur l'entrée d'agent (REV-58), puis `onPath`, `night`, `masteries` dans `self`. Un client `1.0.0` reste accepté (même MAJOR) et reçoit ces clés en plus, qu'il ignore ; seule une MAJOR différente est refusée en `protocol_unsupported`. Un test fige la parité (`ProtocolContractTests.CurrentVersionMatchesTheContractAndAnOlderMinorStaysAccepted`).
- **PRISM-145 — huit clés d'état de soi sur neuf émises (12 décembre 2026)** : l'hôte publie `onPath` (ordre de déplacement en cours), `night` (`CalendarSnapshot.IsNight`, longueur de jour du pack) et `masteries` (`[{category, permille}]`, `[]` quand l'agent n'en a aucune) en plus de `position`, `inventory`, `sheltered`, `shelterSiteId` et `fatigueRecoveryBonusPermille`. Lecture à la source, une passe par tick sur les maîtrises, aucune copie par observation. **L'outil en main n'est pas émis** : le noyau n'a pas d'état « outil tenu » (il choisit le meilleur outil porté au moment de l'action) ; publier la clé demanderait de trancher une règle de choix — dette consignée, pas contournée. Schéma, `API_CONTRACTS.md` et `API_CONTRACTS-2.0.0.md` à jour ; 3 tests ajoutés.
- Spécification complète de PRISM V2 (monde voxel autoritaire) : vision, architecture, répartition des responsabilités, modèle de données, génération, boucle de simulation, contenu, systèmes, interface agent, contrat SYNE↔PRISM, déterminisme, persistance, configuration, performance, rendu, tests, packaging.
- ADR-004 à ADR-010 ; registre de questions ouvertes (Q-01 à Q-12).
- Feuille de route de bout en bout et backlog (`ROADMAP.md`, `ISSUES.md`).

### Changed
- **Lot L6 — PRISM-143 mesuré et retiré comme levier de G1 (29 novembre 2026)** : le champ de distance par classe est construit sur le **graphe de mouvement** (8 voisins, arêtes réelles : montée 1, descente 3, sans coupe de coin), avec tampon réutilisé, mémo `CanStandAt` partagé entre constructions et rafraîchissement au plus une fois par classe et par tick ; la descente côté macro ne vaut que pour une cible qui est une source de la classe, et l'approche finale reste un A* vers la case exacte (la cible choisie par SYNE n'est jamais remplacée). Nouveau mode `PRISM_DISTANCE_FIELDS=movement` (`1` = rejet seul, défaut `off`, coût nul). 11 tests ajoutés (`DistanceFieldTests` 4, `DistanceFieldGuidanceTests` 7), PRISM **528 → 539**. **Mesure** : champ complet ≈ 36 ms par classe (31–42 ms mémo chaud, 171 ms froid) ; 100 agents × 25 ticks 552,2 → 649,3 ms (erreur-type 27,7 %) ; 1 000 agents × 8 ticks 1 116,0 → 1 077,6 ms (erreur-type 10,1 %), `ApplyWrites` 202,4 → 200,0 ms. Le critère `ApplyWrites` ≤ 90 ms n'est pas atteint : ADR-015 passe en `[Superseded]`, G1 reste ouverte et le goulot mesuré se déplace (perception 278 ms, macros 225 ms, pathfinding 202 ms sur 1 116 ms). Rapport daté : [`L6-REPORT.md`](L6-REPORT.md).
- **Empreintes de monde `WorldGenVersion 2` épinglées — G2 franchie (29 novembre 2026, lot L5)** : `WorldV2FingerprintTests` (3 tests) génère le monde du **pack minimal livré** (256 × 256 × 64) via `WorldGenerationConfigCompiler` puis `WorldGenerator.Generate`, et fige les empreintes `4997822281498007506` (`0x455bd4e2ab3897d2`, graine 12345), `8232604890241212821` (`0x724016878af8a195`, 424242) et `15669372783538311224` (`0xd974cb86d7f99038`, 999). Chaque graine est rejouée deux fois (empreinte, sites d'apparition, minerai, eau, arbres identiques) et la jouabilité est prouvée par `Attempt = 0` avec un site d'apparition dès la première tentative. Les empreintes `WorldGenVersion 1` synthétiques de `DeterministicCoreTests` ne sont pas déplacées. Suites PRISM **528/528** (Architecture 8, Core 242, Contracts 23, Content 51 → **54**, Viewer 100, Bots 23, Host 78). Rapport : [`G2-REPORT.md`](G2-REPORT.md). La comparaison Windows/Linux reste portée par la matrice CI `prism-dotnet`, qui rejoue ces valeurs sous les deux systèmes ; aucune mesure Linux locale n'est revendiquée.
- **Run gaté et piloté par le viewer (15 novembre 2026)** : l'hôte gagne `--prepare` (monde prêt, tick `-1`, aucun pas) ; SYNE gagne `--prism-standby` (cognition construite avant d'ouvrir sa readiness, ticks suspendus jusqu'à l'état `running`) et tolère une pause de l'hôte (`409` → attente puis reprise). Le viewer expose `POST /control/play|pause|stop|quit`, relaie `play` en `start` ou `resume` selon l'état de l'hôte et relaie les autres commandes telles quelles ; la fermeture demandée par HTTP est traitée sur le fil de rendu, ce qui supprime le crash GLFW au quit. Le Launcher propose les modes **Hôte** (hôte seul, horloge locale) et **Viewer** (hôte préparé → SYNE en attente → viewer en dernier) et n'ouvre plus de console pour le viewer. Vérifié en réel : pile prête tick `-1`, Play → 338, Pause → 343 stable, reprise → 499, Stop → `stopped` 503, Quit → HTTP 202 et code de sortie 0.
- **Chaîne Launcher → hôte → viewer → SYNE (15 novembre 2026)** : le viewer devient un composant orchestrable (endpoint `control` HTTP avec `/health/ready`, `/info`, `POST /control/shutdown` ; `consumes.readStream` déclaré au format objet ; `requires: ["prism-host"]`) et le Launcher lance la chaîne (`prism-host` → `prism-viewer` → `syne`) — le profil UI `immersion-v2` a depuis été remplacé par les modes **Hôte**/**Viewer** (voir l'entrée suivante). L'hôte accepte `--autostart`, `--content`, `--seed` et `--ticks-per-second` : il compile et prépare son pack, résout le pack installé via `LIVEX_INSTALL_ROOT`, et peut animer le monde sans pilote. L'instantané de pré-démarrage est publié au tick `0` au lieu de `-1`, sinon le contrat du flux refusait l'enveloppe (HUD : `THE READ-STREAM ENVELOPE TICK MUST BE NON-NEGATIVE`). SYNE, lancé par le Launcher, expose santé et arrêt en mode couplé (`--control-port` ne détourne plus le run vers la supervision) et tolère un hôte déjà `running` (`409` = reprise du pilotage). Le viewer réessaie sa connexion (20 tentatives, 500 ms) avec un client neuf quand l'hôte prépare encore son monde : lancé sans attente après lui, il se branche dès que `/data/read` répond (`tmp/prism-captures/launch-order2.png`, monde `256×256`). Vérifié à l'écran avec les binaires publiés : `TICK 373 / AGENTS 8`, hôte de 86 à 390 ticks en 6 s (`tmp/prism-captures/chain-agents.png`) ; Viewer 100/100, Host 78/78, Launcher 181/181.
- **Runbook de lancement manuel et hash de pack (15 novembre 2026)** : `docs/prism/MANUAL_RUN.md` réunit les commandes complètes (aperçu, embarqué, hôte + viewer `--connect`, run couplé SYNE, ports, arrêt) et l'état réel du Launcher. Ajouts : `Prism.Host --content-hash <dir>` imprime le hash exigé par `/control/prepare` (vérifié : le pack `minimal` donne `4001351F…5DF4F`) ; `publish_prism_v2.py` dépose les assets en `prism-viewer/bin/assets/`, à côté de l'exécutable, et supprime l'ancien `<composant>/assets`. Constat documenté : l'hôte ne s'anime que sur `POST /data/tick` (ou à la cadence de `--ticks-per-second`) ; le viewer ne modifie jamais le monde et se contente de relayer les commandes de contrôle (voir « Run gaté et piloté par le viewer »). Vérifié à l'écran : viewer publié en `MODE: LIVE CLIENT`, `STATUS: CONNECTED`, récepteur du snapshot et des assets publiés (`tmp/prism-captures/live-connect.png`).
- **Assets du viewer câblés (15 novembre 2026)** : `ViewerAssets.Load` lit `assets/` (ou `--assets <dir>`) au démarrage et remplace chaque élément indépendamment, avec repli procédural et avertissement en cas de fichier absent ou invalide. Ajouts : décodeur PNG interne `ViewerPng` (8 bits RGB/RGBA, non entrelacé, filtres 0–4, CRC vérifié), `ViewerTextureAtlas.Load` (atlas carré 4 × 4, tuiles 4–128 px), `ViewerAssets.LoadTerrainPalette`, `ViewerAgentPalette` (couleurs des trois états) et `ViewerHudFont` (police 5 × 7 validée, glyphe `?` de repli). `AgentVisualMeshBuilder` et `ViewerHudMeshBuilder` reçoivent désormais palette et police ; `publish_prism_v2.py` dépose `prism/assets/` en `prism-viewer/bin/assets/` (à côté du binaire). Le jeu d'assets du dépôt (`textures/viewer-atlas.png` 256 × 256, `config/terrain-palette.json`, `config/agent-palette.json`, `fonts/hud-5x7.json`) est chargé sans avertissement et vérifié à l'écran (`tmp/prism-captures/assets-final.png`) ; l'avance des glyphes du HUD suit désormais `font.GlyphWidth` au lieu d'une largeur de 5 codée en dur. Aucune dépendance ajoutée. Viewer **100/100** (6 nouveaux tests : décodage PNG, repli dossier absent, surcharge atlas/palettes/police, fichiers invalides).
- **Passe de vérification P11 sur fenêtre réelle (15 novembre 2026)** : les surcharges solides (arbres, minerais, blocs posés) sont désormais rendues en volumes avec culling par face, l'eau reste la seule matière qui relève la surface, et un `region_delta` réconcilie les overrides de la région — un bloc miné disparaît donc de la vue au lieu de rester affiché. Le viewer gagne un module de capture PNG autonome (`--screenshot <fichier>`, `--screenshot-frames`, `F12`) et une caméra souris (glisser gauche = orbite, droit/milieu = déplacement, molette = zoom). Deux défauts révélés par les captures sont corrigés : `uCutEnabled` était envoyé avec la surcharge entière alors que l'uniforme est `float` (la vue en coupe restait inactive), et l'arrêt du host embarqué laissait échapper une `OperationCanceledException`. Captures produites : aperçu, coupe à `z=18` et mode embarqué, plus une sonde B8 (non retenue comme relevé). Les blocs enterrés ne sont plus dessinés dans la vue normale (la coque n'a pas de volume intérieur : ils flottaient devant les parois) et apparaissent uniquement en coupe, avec reconstruction des régions au basculement. Viewer **100/100** (22 nouveaux tests sur la P11) ; les suites Host, Architecture, Core, Content, Contracts et Bots sont inchangées.
- **P10 — ECHOS branché sur PRISM (15 novembre 2026)** : le manifeste
  `prism/component.json` déclare `type: immersion`, `contributesTo: ["immersion"]`
  et la capacité `renderCadence` ; `PrismRequirements` ne renvoie plus aucune
  cause et le mode Immersion n'est plus verrouillé côté manifeste
  (LAUNCHER-200). Côté ECHOS, `POST /ingest/prism` est l'appelant de production
  de l'ingestion (reprise après coupure idempotente, schéma SQLite v9),
  `PrismResourceMetrics` et `PrismCooperationMetrics` projettent
  stocks/production/usure et les quatre indicateurs avec provenance à trois
  états, et `GET /api/prism/compare` nomme le premier tick de divergence par
  `contentHash` et `seed`. Suites ECHOS : **419 réussis, 14 ignorés**
  (couverture 91,14 %).
- **Relevé du 29 novembre 2026** : suite PRISM **528/528** après le lot L5 (`WorldV2FingerprintTests`, Content 51 → 54, autres suites inchangées) ; ces chiffres remplacent le relevé du 15 novembre, conservé ci-dessous pour son périmètre.
- **Relevé du 15 novembre 2026** : suite PRISM **525/525** (Architecture 8, Contracts 23, **Viewer 100**, Core 242, Content 51, Bots 23, Host 78) ; total projet **2 157 réussis, 20 ignorés** (PRISM, SYNE, ECHOS, Launcher, Installateur, `syne-mock`). La passe de vérification du 15/11 a réexécuté **Viewer 100/100** (dont 6 tests de chargement d'assets) ; **Host 78/78** et **Architecture 8/8** proviennent de la passe P11 précédente, et les suites Core, Content, Contracts et Bots sont inchangées. Les compteurs 423/444/477/503 des documents antérieurs sont remplacés par ce relevé daté.
- **Passe de cohérence documentaire du 15 novembre 2026** : R3 est décrite comme produite et reproductible ; la mesure B9 est relue en erreur-type (total 5,15 %, ApplyWrites 5,49 %, perception 14,78 % non concluante) ; les identifiants ECHOS V2 sont cités sous `ECHOS-120…123` / `ECHOS-130` ; les liens vers [`../governance/IMPLEMENTATION-PLAN-2026-11-15.md`](../governance/IMPLEMENTATION-PLAN-2026-11-15.md) sont désormais valides.
- **Monde généré** : la côte est nivelée (`ShoreBand = 0`) et le générateur passe à `WorldGenVersion 2`. Les empreintes dorées de **campagne** restent épinglées en `WorldGenVersion 1` (elles mesurent une trajectoire, pas la génération) ; depuis le 29 novembre 2026, le **hash de monde v2** du pack minimal est publié et épinglé sur trois graines (G2 franchie, voir l'entrée du haut).
- **P11 — Visualiseur complet livré (15 novembre 2026)** : atlas procédural RGBA généré au démarrage avec UV de sommet, entités live interpolées et marqueur d'action, chantiers rendus en fantômes au prorata du travail, objets au sol colorés par fraîcheur, suivi caméra relié au flux, vue en coupe, inspecteur live, sept calques (`1`–`7`), modes `--connect` / `--embedded` / `--replay` avec `--record` et rejeu à cadence contrôlée, interventions journalisées (`--interventions`, kinds `Poser`/`Retirer` du contrat gelé, `/control/intervention` côté host), test d'indépendance du rendu, manifeste `prism/viewer.component.json` et harnais B8 (`--benchmark-frames`). Le viewer passe de 62 à **78 tests**, tous verts ; aucun relevé B8 ni validation graphique Windows/Linux n'a été exécuté (validation différée).
- **Backlog** : les tickets de benchmark synthétique `PRISM-039/046/057`, le pathfinding hiérarchique non câblé `PRISM-053` et `MOCK-200` sont retirés ou réorientés ; `PRISM-103` est couverte par l'acceptation de boisson (`WellDrinkingAcceptanceTests`) et fermée ; `PRISM-140/141/143` et le viewer `PRISM-110–116/118` sont renvoyés à leurs lots du plan d'implémentation (L6 pour la performance, L9 pour le viewer) plutôt que traités dans la passe documentaire. Les tickets d'intégration ECHOS V2 passent de `ECHOS-100…103` à `ECHOS-120…123` pour ne pas collisionner avec les tickets de packaging déjà livrés.
- Alignement de la documentation P0–P11 sur le code : matrice contractuelle PRISM-078, quatre bots dont `idle`, cycle jour/nuit et client de lecture du viewer, support Linux, manifeste Launcher `prism-host`.
- Porte G5 franchie le 14 novembre 2026 : R3 (100 agents × 5 000 ticks) produite et reproductible (empreinte `855fdc2e1387e8d3`, deux passes identiques), coût propre à SYNE 30,5 ms/tick sous le budget de 50 ms. Rapport de porte [`G5-R3-REPORT.md`](G5-R3-REPORT.md) mis à jour en conséquence ; statuts des portes dans [`ROADMAP.md`](ROADMAP.md) et [`ISSUES.md`](ISSUES.md) mis à jour (G5 franchie, G1/G2/G6 restent ouvertes).
- ADR-002 et ADR-003 passent à `[Superseded]` (au moment de la fusion de la V2).
- Le contrat PRISM cesse d'être une consommation de `syne/API_CONTRACTS.md` 0.5.0.

### Removed
- **Deux entrées d'installation ne sont plus produites ni distribuées** : le retrait porte sur les manifestes, les scripts, les notices et la documentation.
