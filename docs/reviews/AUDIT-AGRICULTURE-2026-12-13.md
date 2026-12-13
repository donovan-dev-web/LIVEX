# Audit agriculture — ce qui est réellement là (lecture seule)

**Date** : 13 décembre 2026
**Branche** : `review/projet-v2` (dernier commit lu : `7bc36df`, 13 décembre 2026, 08:07)
**Objet** : déterminer si l'agriculture est implémentée, déclenchée, spécifiée ou absente, alors
qu'aucune mesure de la V2 ne montre de culture et que la nourriture n'apparaît que sous forme de
piles de `flatbread` posées à la génération
**Statut** : [CONSTAT — aucun build, aucun run, aucune suite de tests lancés ; rapport non commité]

---

## 0. Méthode et limites

Lecture de sources, de tests, de documentation et d'historique git (`git log`, `git log -S`,
`git show`). Aucun `dotnet build`, aucun run, aucune suite de tests : un autre chantier (REV-91)
occupe le dépôt et le port 5180. Les affirmations ci-dessous sont donc des **lectures de code**, pas
des mesures d'exécution. Là où la mesure de Donovan (80 piles, 640 unités sur la graine 23) est
citée, elle est confrontée au contenu déclaré, pas rejouée.

L'arbre de travail contient déjà des modifications d'un autre chantier (REV-91) : ce rapport ne les
touche pas. Seul fichier ajouté par cet audit : celui-ci, **non commité**.

---

## 1. Réponse courte

L'agriculture **existe entièrement dans PRISM** : sol labouré, graine, plante à quatre stades sur
ticks, sensibilité saisonnière, flétrissement, récolte qui rend une pile mangeable, commandes
`Labourer` / `Planter` / `Recolter`, macro-action `Cultiver`, événements `crop_ripe` /
`crop_withered`, tests d'acceptation, et une chaîne jouée par les **bots planificateurs de PRISM**
(G4, 9 novembre 2026).

Elle **n'existe pas dans SYNE** : aucun désir, aucune action, aucune croyance, aucune commande. La
chaîne SYNE ne produit littéralement jamais les mots `Cultiver`, `Planter`, `Recolter` ou
`Labourer` (zéro occurrence dans `syne/**/*.cs`). Le contrat le dit lui-même :
« Restent à câbler : `FabriquerMacro`/`Cultiver` […] Aucune décision SYNE ne les produit
aujourd'hui — ce sont les désirs correspondants qui manquent, pas le vocabulaire PRISM. »
(`docs/prism/AGENT_INTERFACE.md:87-90`).

Le travail dont Donovan se souvient est réel, mais il est **dans PRISM, pas dans la cognition** :
le `PlannerBot` de `prism/Prism.Bots` construit un plan de culture et envoie `Cultiver`
(`prism/Prism.Bots/PlannerBot.cs:22-23`, `:623`, `:919`). C'est le planificateur d'un banc d'essai,
pas le planificateur BDI de SYNE.

---

## 2. PRISM — tout y est, à l'échelle du bloc et du tick

### 2.1 Contenu (données du pack minimal)

| Élément | Preuve |
| :-- | :-- |
| Sol cultivable `farmland` | `prism/content/minimal/materials/base.json:13` — solide, `tags: ["walkable_path"]`, sans drop |
| Plante `wheat_crop` | `prism/content/minimal/materials/base.json:14` — `tags: ["crop"]`, `growth: "wheat_growth"`, `requires: { below: "farmland", waterWithin: 4 }`, `seedItem: "wheat_seed"`, drops `wheat` 2–3 et `wheat_seed` 1–2 **seulement à `whenState: 3`** (maturité) |
| Graine et blé | `prism/content/minimal/items/base.json:10-11` — `wheat_seed` (tag `crop`), `wheat` (`crop`, `edible`, effet `eat_wheat`, `shelfLifeTicks: 600`) |
| Galette | `prism/content/minimal/items/base.json:12` — `flatbread`, `edible`, `shelfLifeTicks: 2400` |
| Règle de croissance | `prism/content/minimal/growth/wheat_growth.json` — 4 stades, 150 ticks par stade, gigue 25, facteurs saisonniers printemps 1200 / été 1000 / automne 800 / hiver 0, flétrissement après 600 ticks |
| Paramètres de croissance | `prism/content/minimal/params.json:12` — `"growth": { "wheat": { "stageTicks": 150, "jitterTicks": 25 }, "waterRadius": 4 }` |
| Houe | `prism/content/minimal/recipes/base.json` — `craft_stone_hoe` (manche + tête de pierre, établi) |

Il y a donc bien **bloc de sol cultivable, plante qui pousse sur des ticks, état de croissance
(`BlockOverride.State`), et récolte qui rend une pile mangeable** (`wheat` est `edible`).

### 2.2 Moteur (PRISM.Core)

| Mécanisme | Preuve |
| :-- | :-- |
| Règle de croissance typée | `prism/Prism.Core/Time/CropGrowthSystem.cs:5` (`CropGrowthRule`) : stades, ticks, gigue, flétrissement, facteurs par saison, `Validate()` |
| Semer | `prism/Prism.Core/Time/CropGrowthSystem.cs:65` (`Plant`) : exige terre labourée **sous** la case et eau à `WaterRadius`, sinon `crop.invalid_soil` / `crop.water_required` / `crop.block_occupied` |
| Reprise et progression | `CropGrowthSystem.cs:107` (`ResumeGrowingCrops`), `:148` (`ProcessDueEvents`), `:304` (`HasGrowingConditions`), `:348-351` (noms d'événements `crop.grow.<id>` / `crop.wither.<id>`) |
| Labourer | `prism/Prism.Core/Actions/CropActionSystem.cs:110` (`Till`) : sol `tillable`, houe exigée si déclarée, `tool_missing` sinon, usure de l'outil |
| Planter | `CropActionSystem.cs:165` (`Plant`) : graine liée au contenu (`seed_not_plantable`), graine consommée, ledger `plant` |
| Récolter | `CropActionSystem.cs:232` (`Harvest`) : refus `not_ripe` avant le dernier stade, drops déterministes filtrés par état, `capacity_reached`, bloc retiré, ledger `harvest:<material>` |
| Règles compilées | `prism/Prism.Content/CropActionRuleRuntimeCompiler.cs`, `prism/Prism.Content/GrowthRuleRuntimeCompiler.cs` |

### 2.3 Hôte (dispatch et phase de tick)

| Point | Preuve |
| :-- | :-- |
| Commandes acceptées | `prism/Prism.Host/Ticking/WorldActionCommandHandler.cs:105-112` (`Labourer`, `Planter`, `Recolter` dans la liste dispatchée), `:167-168` et `:297-298` (exécution, avec ou sans report) |
| Macro-action `Cultiver` | `prism/Prism.Host/Ticking/MacroActionCommandHandler.cs:35` et `:111` |
| Étapes de macro | `prism/Prism.Host/Ticking/MacroActionTickPhase.cs:547` (`Harvest` → `Recolter`), `:552` (`Plant` → `Planter`) |
| Phase de croissance branchée | `prism/Prism.Host/Hosting/PrismHostRuntime.cs:1562-1567` — `CropGrowthTickPhase` reçoit les règles de croissance du pack à la phase `ScheduledUpdates` |
| Choix de la source par la macro | `prism/Prism.Core/Actions/MacroActionSystem.cs:448` — `MacroSourceKind.Crop => MacroStepKind.Harvest` (une macro d'obtention sait récolter une culture mûre) |
| Événements | `crop_ripe` / `crop_withered` émis par `prism/Prism.Host/Ticking/CropGrowthTickPhase.cs:54` |

**Conséquence** : la machinerie tourne à chaque tick, mais elle ne fait rien tant qu'aucune commande
`Planter` n'a posé une culture. Rien dans `prism/Prism.Content` ni `prism/Prism.Host` ne nomme
`wheat_crop` (hors tests, viewer et clés de registre) : **aucune culture n'est posée à la
génération du monde**.

### 2.4 Tests et preuve d'acceptation

| Test | Objet |
| :-- | :-- |
| `prism/Prism.Core.Tests/CropGrowthSystemTests.cs` | croissance, saisons, flétrissement |
| `prism/Prism.Core.Tests/CropActionSystemTests.cs` | labour, plantation, récolte, refus |
| `prism/Prism.Content.Tests/CropChainAcceptanceTests.cs` | chaîne complète sur le pack minimal, dont réensemencement avec une graine récoltée (`:131`) |
| `prism/Prism.Content.Tests/ShorelineAgricultureAcceptanceTests.cs` | le terrain généré offre une rive où le blé mûrit réellement ; le commentaire dit que, sans elle, « every `Cultiver` ended in `crop.water_required` » (`:9-15`) |
| `prism/Prism.Bots.Tests/R1CampaignTests.cs:49` | note que le pack porte `initialResources` (80 piles) depuis REV-76/REV-77 |

La chaîne est **prouvée** : `docs/prism/G4-R1-REPORT.md:15` (5/5 chaînes, audit vert), `:24`
(`R1Campaign` instancie cinq `PlannerBot`), `:29` (agent 2 « agriculture », objectif `wheat × 3`,
12 étapes), `:52` (`cropRipeEvents` 4) et `:59` (chaîne achevée, 4 cultures mûres) ;

```text
Le bot agriculture termine : 12 étapes, 4 cultures mûres (graine 1, 5 agents × 2 500 ticks).
```

La porte G4 est reprise dans `docs/governance/LIVEX-CURRENT-STATUS.md:50` et
`docs/prism/ROADMAP.md:4`. **Mais elle est franchie par des bots, pas par des agents SYNE** :
`G4-R1-REPORT.md:24` dit que `R1Campaign` instancie cinq `PlannerBot` ; aucun agent SYNE n'y joue.

### 2.5 Ce que la génération met réellement au monde

`prism/content/minimal/params.json:23-24` :

```json
"initialResources": [
  { "id": "default-flatbread", "item": "flatbread", "quantity": 8, "count": 80, "area": [16, 16, 224, 224] }
]
```

C'est exactement la mesure de Donovan : **80 piles de 8 galettes = 640 unités**. La documentation le
confirme (`docs/prism/CONTENT_SPEC.md:199-224`, § 5.1) et explique pourquoi : « Sans cette réserve,
le désir `SecureFood` n'avait aucune cible et la faim montait à 100 sans jamais redescendre
(REV-74). » La nourriture de départ est donc un **stock posé**, pas une production.

---

## 3. SYNE — ni désir, ni action, ni croyance agricole

### 3.1 Les désirs

`syne/Simulation.Core/Cognition/DesireFactory.cs:30-79` énumère `DesireKind` :
`Idle, SeekFood, SeekWater, Rest, Flee, Socialize, Explore, Eat, Drink, Take, Give, Trade, Attack,
Defend, SecureFood, Produce`.

Aucun `Farm`, `Cultivate`, `Sow`, `Harvest`, `Plant`, `Grow`. `SecureFood` (14) est un désir
instrumental de **prélèvement** de nourriture connue ; `Produce` (15) poursuit un **objet à
fabriquer** à partir du graphe de recettes. Ni l'un ni l'autre ne parle de sol, de graine ou de
saison.

### 3.2 Le planificateur

`syne/Simulation.Core/Cognition/ProductionPlanner.cs` déplie un objectif en recettes puis en
prélèvements :

- `:48` `GatherStep` — « Prélever une matière première (macro-action d'acquisition de l'hôte) » ;
- `:89` — « Une entrée qu'aucune recette ne produit devient un prélèvement » ;
  `:237-244` — le code ajoute ou fusionne ce `GatherStep`.

Une entrée `wheat` deviendrait donc un prélèvement (`ObtenirObjet{ type: wheat }`). Ce n'est pas de
l'agriculture : la macro peut récolter une culture **si elle existe déjà** (`MacroActionSystem.cs:448`),
mais aucune étape ne sème. Le graphe de recettes ne contient d'ailleurs aucune recette qui produise
`wheat` ni `wheat_seed` (`prism/content/minimal/recipes/base.json` : seule `bake_flatbread` consomme
du blé).

### 3.3 L'exécutif et le pont de commandes

`syne/Simulation.Console/Integration/PrismDecisionCommandMapper.cs:119-155` énumère ce que SYNE sait
traduire (traduction effective aux lignes 130, 211, 232 et 265) :

| Décision SYNE | Commande PRISM |
| :-- | :-- |
| `Eat` | `Consommer { item }` |
| `SeekFood`, `SecureFood` | `ObtenirObjet { tag: "edible", quantity, hint, hintRadius }` |
| `Drink` | `Consommer { target }` |
| `SeekWater`, `Explore`, `Socialize`, `Flee` | `Aller` |

Rien d'autre. Recherche textuelle sur tout `syne/` (code C#) : **0 occurrence** de `Cultiver`,
`Planter`, `Recolter`, `Labourer`. Aucune action n'est « produite mais jamais déclenchée » côté
SYNE : le vocabulaire n'y est pas.

### 3.4 La configuration par défaut

`syne/Simulation.Core/Configuration/ProductionSettings.cs:43-51` : production active par défaut,
`Goals = ["stone_pickaxe"]`. Les campagnes couplées listent `stone_pickaxe, chest, wooden_bucket,
stone_hoe, furnace` (`docs/reviews/REV-76-PACK-PAR-DEFAUT-EAU-NOURRITURE-2026-12-12.md` § 3). La
houe est fabriquée ; elle n'est jamais utilisée pour labourer, faute de désir qui la demande.

### 3.5 Documentation SYNE

`docs/syne/CHANGELOG.md`, `docs/syne/COGNITIVE_ARCHITECTURE.md` : aucune entrée agriculture. Le
`DesireKind` documenté s'arrête à `Produce`. Le contrat d'interface le reconnaît explicitement
(`docs/prism/AGENT_INTERFACE.md:210`) : « Les chaînes non encore couvertes sont listées au §5
(`FabriquerMacro`/`Cultiver`, chantiers, `Transferer`) : ce sont les désirs SYNE qui manquent, pas le
transport. »

---

## 4. Le contrat et l'ADR

### 4.1 `docs/prism/API_CONTRACTS.md`

L'agriculture est **spécifiée, normative, et livrée** côté PRISM :

- `:93` — `Planter` / `Recolter` : paramètres, durée 1 tick, codes d'échec (`soil_unsuitable`,
  `cell_occupied`, `not_ripe`, `no_water`, `item_missing`, `seed_not_plantable`, `capacity_reached`,
  `crop_not_found`, …) ;
- `:105` — macro-actions : `Cultiver{ parcel }` est dispatchée par l'hôte comme séquence
  multi-ticks ;
- `:131-132` — événements `crop_ripe` et `crop_withered`.

Ce n'est donc ni une idée ni une mention : c'est un contrat gelé. Le contrat ne dit pas qui émet ;
il dit ce que l'hôte accepte. L'ADR correspondant n'est pas un ADR « agriculture » : la décision
cognitive est `docs/syne/adr/ADR-019-planificateur-chainage-arriere-borne.md` (planificateur à
chaînage arrière borné), citée par `AGENT_INTERFACE.md:47-55`. Elle tranche la **forme** du
planificateur, pas l'existence d'un désir agricole.

### 4.2 Ce que le contrat ne promet pas

Aucun champ de contrat ne publie l'état d'une culture à SYNE (pas de `crop_state`, pas de parcelle
dans l'observation d'agent). `crop_ripe` / `crop_withered` sont des événements globaux, pas des
entrées de perception par agent. Une cognition qui voudrait semer devrait donc d'abord croire
quelque chose sur une parcelle — ce que rien ne fournit aujourd'hui.

---

## 5. Documentation et roadmap — où l'agriculture est annoncée, et où elle est reportée

| Lieu | Texte exact | Date |
| :-- | :-- | :-- |
| `docs/prism/CONTENT_SPEC.md:159` | « **Agriculture** \| Graine → sol labouré (houe) → eau proche → croissance (3 transitions) → récolte → graines \| Délai de plusieurs centaines de ticks, entretien, risque de flétrissement » — l'une des « cinq chaînes de production » de départ | sans date de mesure, document de contenu |
| `docs/prism/CONTENT_SPEC.md:196` | « Miner `grass` donne une `wheat_seed` avec probabilité `chancePermille` […] Le pack minimal la fixe à **1 000 ‰** […] pour que la chaîne agricole soit déterministe » | idem |
| `docs/prism/CONTENT_SPEC.md:199-224` | § 5.1 « Nourriture et eau du pack par défaut (REV-76) » : 80 piles × 8 galettes, « Sans cette réserve, le désir `SecureFood` n'avait aucune cible » | 12 décembre 2026 |
| `docs/prism/ROADMAP.md:126` | P4 : « croissance du blé et flétrissement » | document daté du 29 novembre 2026 |
| `docs/prism/ROADMAP.md:30` | P6 : « macro-actions d'obtention/fabrication/culture […] `Labourer`, `Planter`, `Recolter` sont raccordées au dispatch du tick » | idem |
| `docs/prism/ROADMAP.md:32` | P8 : « Les chaînes agriculture et cuisson sont jouées sur le pack minimal (`CropChainAcceptanceTests`, `CookingChainAcceptanceTests`, PRISM-095/097 livrées via R1) : labour à la houe, croissance printanière, récolte et réensemencement » | idem |
| `docs/prism/TESTING.md:141` | « V4 \| **Agriculture effective** \| ≥ 1 récolte complète par saison ; ≥ 50 % de la nourriture consommée issue de production » | seuil, non daté dans le tableau |
| `docs/prism/ISSUES.md:107` | PRISM-095 « Implémentée — chaîne Agriculture » ; « Démonstration de bot couverte par R1 (`PlannerBot`, chaîne agriculture terminée dans le run 5 × 2 500, G4) » | 9 novembre 2026 |
| `docs/prism/AGENT_INTERFACE.md:87-90` | « Restent à câbler : `FabriquerMacro`/`Cultiver` […] Aucune décision SYNE ne les produit aujourd'hui » | dernière mise à jour du document : 15 novembre 2026 |
| `docs/governance/LIVEX-CURRENT-STATUS.md:50` | « G4 franchie le 9 novembre 2026 : run 5 agents × 2 500 ticks graine 1 → **5/5 chaînes** (outils, agriculture, eau, cuisson, stockage) […] `cropRipeEvents` 4 » — la même phrase rattache ailleurs les chaînes aux agents SYNE | 15 novembre 2026 |
| `docs/governance/PRISM-CHECKUP-2026-11-15.md:189` | « **seules 2 chaînes sur 5** se terminent à 100 agents (`chest`, `wooden_bucket`, 25 au total). Les seuils V3 […] et V4 (≥ 1 récolte par saison) **ne peuvent pas être atteints dans cet état** » | 15 novembre 2026 |
| `docs/monographie/edition-2/16-le-monde-en-production.md:39-47` | § 16.4 « L'agriculture et le temps du monde » : quatre stades, 150 ticks, facteurs saisonniers, flétrissement à 600 ticks, « Semer trop tard dans une saison fait pousser la culture pendant l'hiver, où le facteur est nul, ce qui revient à perdre la graine et le travail » | édition 2, décembre 2026 |
| `docs/monographie/edition-2/13-prism-v2-le-monde-autoritaire.md:45` | « les cultures poussent par stades dont la durée et la sensibilité saisonnière sont déclarées dans le pack de contenu […] Semer trop tard ne donne rien, récolter trop tôt ne donne presque rien » | idem |
| `CHANGELOG.md:119` | « Ajout de six brouillons de journal consacrés à la refonte PRISM V2, au monde voxel, à la perception locale, aux chaînes de fabrication, à l'agriculture et aux chantiers. » — section `[Unreleased]` (`CHANGELOG.md:10`) | non daté (avant la 1.0.0 du 30 octobre 2026) |
| `VERSIONING.md` | **aucune** occurrence d'`agriculture`, `culture`, `crop` ou `wheat` | — |

**Lecture.** L'agriculture est annoncée comme une des cinq chaînes de départ, prouvée par des bots,
décrite dans la monographie comme un mécanisme du monde — et, dans le même corpus, le seuil V4 qui
la mesure est déclaré **inatteignable** au 15 novembre 2026. Aucun document ne la « reporte »
explicitement ; aucun ne dit non plus qu'elle est absente de la cognition. C'est la lacune
documentaire principale : `LIVEX-CURRENT-STATUS.md:49-50` laisse entendre que « les agents SYNE
accomplissent les chaînes sans plan scripté » (vrai pour outils, eau, cuisson, stockage, houe) et
cite G4 « 5/5 chaînes » dans la même cellule, ce qui se lit comme si l'agriculture était du lot.

---

## 6. Historique git — le travail avec « le planificateur »

### 6.1 Les commits

| Commit | Date | Ce qu'il fait |
| :-- | :-- | :-- |
| `4e3c79e` « feat (PRISM): V2 Implementation P1 -> P6 » | 2026-11-02 | **Crée l'agriculture PRISM** : `CropGrowthSystem.cs` (361 lignes), `CropActionSystem.cs` (398), `CropGrowthSystemTests.cs`, `CropActionSystemTests.cs`, `CropActionRuleRuntimeCompiler.cs` + tests, `prism/content/minimal/growth/wheat_growth.json` |
| `51f34ae` « feat (PRISM): P6→P8 occupation, résolution différée et effets de structure » | 2026-11-03 | **Branche la croissance au tick** : `CropGrowthTickPhase.cs` (119 lignes) |
| `677f5e1` « Feat refonte prism v2 (#619) », `692f2a3` « chore(prism): synchroniser la documentation et le code P0-P11 » | 2026-11-04 / 2026-11-03 | Reprennent les mêmes fichiers dans la refonte documentée |
| `52e4fa2` « feat(prism): livrer les échanges, les perturbations et les packs E2…E7 » | 2026-12-10 | Duplique `wheat_growth.json` dans sept packs d'expérience (E2, E5, E6…) : l'agriculture devient un élément de contenu des protocoles |
| `6d0268f` « feat(prism): refonte PRISM V2 — phases P8 à P11, adaptateurs SYNE et site vitrine » | 2026-12-05 | **`PlannerBot.cs` +907 lignes** — c'est le commit qui porte le planificateur de culture du bot et la phrase « Restent à câbler : `FabriquerMacro`/`Cultiver` » |
| `42e5e51` « Agent host session … baseline checkpoint » | 2026-12-05 | Réimporte l'ensemble (dont `CropChainAcceptanceTests.cs`, `MultiBlockHarvestAcceptanceTests.cs`) : point de reprise, pas un ajout de conception |

Recherches `git log -S` : `CropGrowthSystem` et `wheat_crop` n'apparaissent que dans des commits
**d'ajout** (et des checkpoints de session). Aucun commit ne les supprime. `git log -S"agriculture"`
ne montre que de la documentation (monographie, site, synthèse) et des commits de refonte.

### 6.2 Ce que l'historique ne permet pas de dater proprement

L'historique de cette branche est **partiellement écrasé** : la refonte P8–P11 est datée du
5 décembre 2026 alors que les rapports qu'elle contient décrivent des portes du 9 novembre 2026, et
des commits « Agent host session … baseline checkpoint » (5 décembre 2026) réimportent des fichiers
plus anciens. Les dates de commit ne sont donc **pas une chronologie fiable** ; les dates des
rapports (`G4-R1-REPORT.md`, `TESTING.md`) le sont davantage.

### 6.3 Ce que Donovan se rappelle, précisément

Le travail « avec le planificateur » existe, et il est localisé :

- `prism/Prism.Bots/PlannerBot.cs:22-23` :
  « Sow, wait for ripeness and harvest a crop, through the `Cultiver` macro-action. »
  (`CultivateStep(ushort SeedItemId, ushort HarvestItemId, int Quantity)` est à la ligne 23)
- `PlannerBot.cs:623` : l'étape de culture émet `BotCommand.Cultivate(...)` ;
  `PlannerBot.cs:919` : le plan ajoute un `CultivateStep` ;
- `prism/Prism.Bots/BotCommand.cs:42-50` (`Harvest` → `Recolter`, `Plant` → `Planter`) et `:103`
  (`Cultiver`) ;
- `prism/Prism.Bots/BotContentMap.cs:116-133` : « The seed that grows the crop producing
  `itemTypeId` […] this is what turns "obtain three wheat" into "sow wheat and wait". »

C'est un planificateur **de bot de campagne**, avec son propre constructeur de plan. Il n'est pas
dans la boucle cognitive de SYNE et ne s'exécute que sous `prism-bots --r1` (`G4-R1-REPORT.md:24`).
Le travail n'a **jamais été retiré, ni laissé en sommeil côté PRISM** : il est complet et testé. Il
n'a **jamais été branché côté SYNE** : le pont BDI ne connaît ni la graine, ni la parcelle, ni la
houe comme usage.

---

## 7. Réconciliation avec les mesures de la V2

| Fait mesuré | Explication par le code |
| :-- | :-- |
| Nourriture = 80 piles de `flatbread`, 640 unités, graine 23 | `prism/content/minimal/params.json:23-24`, champ `default-flatbread` recentré sur les sites d'apparition (REV-80). C'est la seule source de nourriture déclarée au départ |
| Aucun agent ne sème | SYNE n'émet jamais `Planter` ni `Cultiver` (0 occurrence dans `syne/`) ; la boucle ne produit que `Aller`, `Consommer`, `ObtenirObjet{tag:edible}`, `FabriquerMacro`, `Poser` |
| Aucune culture ne pousse | la `CropGrowthTickPhase` est branchée (`PrismHostRuntime.cs:1562`) mais n'a aucune culture à faire pousser ; la génération n'en pose pas |
| Aucune récolte de blé | la récolte n'arrive qu'après une plantation (`CropActionSystem.cs:232`) ; la macro `ObtenirObjet{type:wheat}` ne trouverait aucune source de blé au sol |
| Les bots de campagne récoltent, eux | `PlannerBot` sème et attend ; G4 mesure `cropRipeEvents` 4 sur la graine 1, pas sur la graine 23 |

Le constat est donc cohérent : **le monde sait faire pousser du blé ; la cognition ne demande jamais
de le semer.** Donovan a raison sur l'existence du travail ; les mesures V2 ont raison sur son
absence d'effet.

---

## 8. Conclusion

**L'agriculture est (b) implémentée mais jamais déclenchée** — avec une précision qui compte :
elle est **implémentée et utilisée dans PRISM par le banc de bots** (G4, 5/5 chaînes, 4 cultures
mûres), et **jamais déclenchée dans le produit**, parce que SYNE ne possède ni le désir, ni
l'action, ni la croyance qui produiraient `Cultiver`.

Formulation stricte par composant :

- **PRISM** : (a) implémentée et utilisée — par `PlannerBot`, dans le harnais de campagne.
- **SYNE** : (d) absente — aucun désir, aucune action, aucun mot dans le code ; le contrat la
  spécifie (c) pour l'hôte, et `AGENT_INTERFACE.md:87-90` la nomme comme non câblée.
- **Produit couplé** : (b) — présente, testée, jamais déclenchée par la cognition.

---

## 9. Options, avec leur coût (aucune n'est choisie ici)

| Option | Contenu | Coût | Risque |
| :-- | :-- | :-- | :-- |
| **A. Câbler un désir agricole dans SYNE** | Nouveau `DesireKind` (cultiver), croyance de parcelle (sol + eau + état), étapes de plan (labour → semis → attente → récolte), mapping vers `Labourer`/`Planter`/`Recolter` ou `Cultiver`, perception de l'état de croissance, tests de déterminisme et d'acceptation couplée | **Élevé** : touche le cœur cognitif (ADR-019, `DesireFactory`, `ProductionPlanner`, pont de commandes, contrat d'observation), plusieurs jours à semaines, re-pin d'empreintes, mise à jour de la monographie et du statut | Replanification instable, attente de croissance incompatible avec les horizons de run, faim qui régresse |
| **B. Garder l'agriculture au banc de bots et le dire** | Corriger les textes qui laissent croire que SYNE joue la chaîne : `LIVEX-CURRENT-STATUS.md:49-50`, `ROADMAP.md:32`, monographie ch. 16 ; marquer V4 comme non atteignable et non mesurée ; documenter le bot comme la seule preuve | **Faible** : quelques paragraphes, aucun code | Le produit reste sans agriculture ; l'écart entre la promesse éditoriale et la démonstration devient explicite |
| **C. Semer des cultures sauvages à la génération** | Poser des `wheat_crop` mûres ou en croissance près des berges, comme les piles de galettes ; les agents les récolteraient par `ObtenirObjet{type:wheat}` sans jamais semer | **Moyen** : génération de monde, ledger de conservation, empreintes de monde, tests d'acceptation ; ne satisfait pas V4 (« production ») et ne teste pas le labour | Fait passer une récolte pour de l'agriculture ; nouvelle dépendance à l'eau et à la saison dans la génération |
| **D. Ne rien faire avant le calibrage P12** | Laisser la chaîne au banc de bots ; traiter l'agriculture avec le calibrage et la validation expérimentale (`ROADMAP.md:155-157`) | **Faible à court terme**, différé | Le sujet revient à chaque lecture des mesures ; la documentation continue de surestimer la cognition |

---

## 10. Ce que je n'ai pas vérifié

- Aucun build, aucun run, aucune suite de tests : les tests d'agriculture sont **lus**, pas
  exécutés. Leur statut vert est celui des rapports cités, pas une observation du jour.
- La mesure « 80 piles, 640 unités, graine 23 » n'est pas rejouée ; elle est confrontée au contenu
  déclaré (`params.json:23-24`), qui donne le même compte par construction.
- L'état exact de l'arbre de travail au moment de la lecture inclut les modifications REV-91 ; ce
  rapport ne les commente pas et ne les modifie pas.
- L'historique git de la branche est partiellement écrasé ; les dates de commit ne sont pas une
  chronologie fiable (voir § 6.2).

---

## 11. État du livrable

`docs/reviews/AUDIT-AGRICULTURE-2026-12-13.md` est écrit dans l'arbre de travail et **non commité**.
La décision de commit est laissée à Donovan. Aucun fichier de code, de contenu ou de documentation
existante n'a été modifié.
