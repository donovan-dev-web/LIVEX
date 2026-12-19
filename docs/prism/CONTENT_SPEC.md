# CONTENT_SPEC — Document de contenu : formats de données, contenu minimal, calibrage

**Composant** : PRISM
**Statut** : [SPÉCIFICATION V2 — COMPILATEUR PRISM-021 ET PACK MINIMAL PRISM-022 IMPLÉMENTÉS ; EXTENSIONS DE PACK EN ATTENTE]
**Dernière mise à jour** : 2 novembre 2026
**Dépend de** : [`DATA_MODEL.md`](DATA_MODEL.md), [`SYSTEMS_SPEC.md`](SYSTEMS_SPEC.md), `../NAMING_CONVENTIONS.md`
**Source Monographie** : —

---

## 1. Principe

> Ajouter un matériau, une recette ou une culture se fait **par de la donnée, pas en modifiant le moteur.**

Le contenu est un **pack** : un dossier de fichiers JSON validés par schéma, compilé au chargement en tables d'index stables. Le **hachage du pack** (`contentHash`) entre dans la reproductibilité d'un run (avec seed, configuration et versions).

**Convention de nommage.** Conformément à `NAMING_CONVENTIONS.md`, les **identifiants et clés** sont en **anglais** (`stone_pickaxe`, `durationTicks`) ; les libellés affichés vivent dans des champs `displayName` par langue (`fr`, `en`).

## 2. Organisation d'un pack

```text
content/
├── pack.json          # id, version, schemaVersion, dépendances de packs, description
├── tags.json          # registre des tags (nom, description, hiérarchie facultative)
├── materials/*.json   # fiches de blocs
├── items/*.json       # fiches d'objets
├── recipes/*.json     # recettes
├── templates/*.json   # gabarits de structures et d'arbres
├── growth/*.json      # règles d'évolution (cultures)
├── effects/*.json     # effets d'objets sur les besoins (valeurs transmises à SYNE)
└── params.json        # paramètres de calibrage du pack (§7)
```

Règles de validation : unicité des `id`, références résolues (objets, tags, stations, gabarits), **graphe de recettes acyclique en matière créée** (sauf cycles déclarés *de régénération* : graine → culture → graine), tags déclarés, unités valides. Un pack invalide empêche le démarrage avec une erreur structurée listant **toutes** les violations.

## 3. Fiches

### 3.1 Matériau (bloc)

```json
{
  "id": "iron_ore",
  "displayName": { "fr": "Minerai de fer", "en": "Iron ore" },
  "solid": true,
  "hardness": 12,
  "minToolTier": 1,
  "tags": ["ore", "mineral"],
  "drops": [{ "item": "iron_ore_chunk", "qty": 1 }],
  "perceivable": true
}
```

Culture (bloc avec évolution) :

```json
{
  "id": "wheat_crop",
  "solid": false,
  "tags": ["crop", "edible_source"],
  "requires": { "below": "farmland", "waterWithin": 4 },
  "growth": "wheat_growth",
  "drops": [
    { "item": "wheat", "qty": [2, 3], "whenState": 3 },
    { "item": "wheat_seed", "qty": [1, 2], "whenState": 3 }
  ]
}
```

`qty` accepte un entier ou une plage inclusive `[min, max]`. `chancePermille` (défaut 1 000) et `whenState` (facultatif) définissent respectivement une probabilité de drop et son état requis. Le validateur refuse les plages inversées/non positives, les probabilités hors `[0, 1000]` et les états négatifs.

Les matériaux de sol peuvent déclarer `"tillable": true` (matériau solide). Un matériau avec croissance peut déclarer `"seedItem": "wheat_seed"` pour lier explicitement sa graine à `Planter`; les drops filtrés par `whenState` définissent la récolte. La houe requise pour labourer est l'objet portant le tag `hoe` (y compris un tag enfant).

Les tags acceptent les champs facultatifs `description` et `parent`. Un parent doit être déclaré dans le pack et la hiérarchie ne peut pas contenir de cycle.

### 3.2 Objet

```json
{
  "id": "stone_pickaxe",
  "displayName": { "fr": "Pioche de pierre", "en": "Stone pickaxe" },
  "tags": ["tool", "pickaxe"],
  "maxStack": 1,
  "toolTier": 1,
  "durability": 60,
  "weight": 3
}
```

Objet consommable : `effects: "eat_flatbread"` pointant vers `effects/*.json` (`{"hunger": -300, "energyRecovery": 20}`, valeurs en entiers ; les valeurs sont transmises à SYNE qui les applique à ses besoins), `shelfLifeTicks`.
`ShelfLifeTicks` est un budget de fraîcheur en ticks, appliqué **à la création** de la pile : minage, récolte et artisanat créent `freshnessPermilleTicks = shelfLifeTicks × 1000` avec le tick de création, et la fusion (`TryAdd`, `TryExchange`, `TryAddStacks`, dépôt au sol) n'unit que des piles de fraîcheur et de tick de création identiques. Les piles fraîches vieillissent par les phases de balayage (inventaires et conteneurs) au taux `container.decayPermillePerTick`, divisé dans un volume de grenier. Une valeur absente ou nulle rend la pile impérissable.
Pour être consommable, l'objet porte aussi le tag `edible`. La consommation retire une unité et enregistre `consume` au ledger ; les effets configurés sont transmis dans l'événement `item_consumed`.

Une matière portant le tag `drinkable` peut déclarer le même champ `effects` (par exemple `water` → `drink_water`, avec `{"thirst": -300}`). Boire à une source ne modifie pas le bloc : ces sources sont infinies dans le modèle actuel. Le champ n'est compilé comme source de boisson que pour les matériaux `drinkable`.

Les outils déclarent `durability` (points d'usure maximaux) et `usePerAction` (points retirés à chaque action réussie, défaut `1`). Un objet avec une durabilité positive doit avoir `maxStack: 1`.

Un objet plaçable peut déclarer `places: "<materialId>"`. Le compilateur vérifie que le matériau existe et le runtime n'autorise la pose que pour le matériau associé à l'objet.
Un objet portant le tag `container` crée un inventaire de conteneur lorsqu'il est posé par le host (24 emplacements par défaut). Le contenu d'un conteneur non vide doit être retiré avant de pouvoir miner son bloc.

### 3.3 Recette

```json
{
  "id": "stone_pickaxe",
  "inputs": [{ "tag": "handle", "qty": 1 }, { "tag": "stone_head", "qty": 1 }],
  "outputs": [{ "item": "stone_pickaxe", "qty": 1 }],
  "station": "workbench",
  "tool": null,
  "durationTicks": 20,
  "minMastery": 0,
  "masteryCategory": "craft",
  "byProducts": []
}
```

Une entrée peut viser un **objet** (`item`) ou un **tag** (`tag`) : la recette accepte tout objet qui porte le tag, par ordre d'identifiant (déterministe) à moins que l'agent précise le choix. Les agents raisonnent sur les tags.

### 3.4 Gabarit de structure

```json
{
  "id": "shelter_3x3",
  "displayName": { "fr": "Abri 3 × 3", "en": "3×3 shelter" },
  "size": [3, 3, 3],
  "blocks": [ { "at": [0,0,0], "block": "planks" }, "…" ],
  "materials": [{ "item": "plank", "qty": 24 }, { "item": "log", "qty": 4 }],
  "workTicks": 120,
  "placement": { "flatGround": true, "clearVolume": true },
  "effect": { "type": "shelter", "volume": [[0,0,0],[2,2,2]], "fatigueRecoveryBonusPermille": 500 },
  "integrityThresholdPermille": 800
}
```

Les deux coins de `effect.volume` sont des offsets entiers inclusifs dans le
volume du gabarit ; leur ordre est sans importance. Le compilateur rejette tout
volume qui sort de `size`. L'intégrité vaut le ratio permille des blocs du
gabarit encore présents ; les effets sont actifs sur un chantier achevé lorsque
ce ratio atteint `integrityThresholdPermille`. Les gabarits d'arbres du
générateur sont des gabarits sans effet ni matériaux.

### 3.5 Règle de croissance

```json
{
  "id": "wheat_growth",
  "stages": 4,
  "stageTicks": 150,
  "jitterTicks": 25,
  "seasonFactorsPermille": { "spring": 1200, "summer": 1000, "autumn": 800, "winter": 0 },
  "witherAfterTicks": 600
}
```

## 4. Les cinq chaînes de production (contenu de départ)

| Chaîne | Étapes | Ce qui crée un coût ou un délai |
| :-- | :-- | :-- |
| **Outils** | Bûche (main) → planche → manche ; pierre (main, lente) → tête de pierre ; établi ; pioche de pierre ; minerai de fer (palier 1) + charbon → four → lingot → pioche de fer (palier 2) | Plusieurs matériaux, une station fixe, durabilité limitée |
| **Agriculture** | Graine → sol labouré (houe) → eau proche → croissance (3 transitions) → récolte → graines | Délai de plusieurs centaines de ticks, entretien, risque de flétrissement |
| **Eau** | Boire à la source → seau en bois → transport → puits (gabarit) → proximité d'eau pour l'irrigation | Distance, capacité, construction |
| **Transformation** | Blé cru → galette cuite au four avec combustible | Combustible, station ; gain de valeur nutritive et de durée de conservation |
| **Stockage** | Coffre, grenier | Capacité limitée, objets périssables qui perdent de la valeur |

### 4.1 Paliers d'outils

Trois paliers : **0** les mains, **1** bois et pierre, **2** fer. Chaque bloc minable exige un `minToolTier`. Graphe de dépendances amorçable **à mains nues** :

```mermaid
flowchart TD
    A[bûche : main] --> B[planche]
    B --> C[manche]
    B --> W[établi]
    S[pierre : main, lente] --> H[tête de pierre]
    C & H -->|établi| P1[pioche de pierre : palier 1]
    S -->|établi| F[four]
    P1 --> I[minerai de fer : palier 1]
    K[charbon : main] --> L
    I --> L[lingot de fer : four + combustible]
    L & C -->|établi| P2[pioche de fer : palier 2]
```

> **Correction du brouillon.** Le brouillon donnait « minerai de fer : palier 2 » comme exemple de fiche, tout en écrivant que le minerai de fer demande une pioche de pierre (palier 1). Ce document retient `minToolTier = 1` pour le minerai de fer ; le palier 2 est celui des outils *obtenus grâce* au fer. La pierre et le charbon de surface sont minables à mains nues (palier 0, lentement), sinon le graphe ne pourrait pas s'amorcer.

## 5. Contenu minimal (une quinzaine de types)

**Blocs (17, dont `air` et `bedrock` techniques)** : `air`, `bedrock`, `dirt`, `grass`, `stone`, `sand`, `water`, `log`, `leaves`, `iron_ore`, `coal_ore`, `farmland`, `wheat_crop`, `workbench`, `furnace`, `chest`, `planks`.

**Objets** : `log`, `plank`, `handle`, `stone`, `stone_head`, `coal`, `iron_ore_chunk`, `iron_ingot`, `wheat_seed`, `wheat`, `flatbread`, `wooden_bucket`, `water_bucket`, `stone_pickaxe`, `iron_pickaxe`, `stone_hoe` (+ objets-blocs `workbench`, `furnace`, `chest`).

**Gabarits** : `shelter_3x3`, `well`, `path_segment`, `granary`, `stair`, `bridge_segment`, `tree_oak_small`, `tree_oak_tall`.

**Tags** : `wood`, `stone`, `ore`, `fuel`, `edible`, `crop`, `tool`, `pickaxe`, `hoe`, `handle`, `stone_head`, `container`, `station`, `drinkable`, `walkable_path`.

Le tag `fuel` couvre `log`, `plank` et `coal` dans le pack v0 : une recette qui demande un combustible fonctionne avec chacun. La paille reste une extension de contenu.

**Origine des graines.** Miner `grass` donne une `wheat_seed` avec probabilité `chancePermille` (hasard à compteur sur `(position, tick)`) : le premier cycle agricole est amorçable sans bloc supplémentaire. Le pack minimal la fixe à **1 000 ‰** (une graine par bloc d'herbe miné) pour que la chaîne agricole soit déterministe, comme les filons de fer exposés garantis par les sites d'apparition.

### 5.1 Nourriture et eau du pack par défaut (REV-76, 12 décembre 2026)

Le pack `minimal` est celui que l'hôte PRISM compile **quand aucun `--content` n'est donné**
(`prism/Prism.Host/Program.cs`, résolution `content/minimal`). Il porte maintenant une réserve
de nourriture de départ, déclarée dans `prism/content/minimal/params.json` :

```json
{ "id": "default-flatbread", "item": "flatbread", "quantity": 8, "count": 417, "area": [16, 16, 224, 224] }
```

| Élément | Valeur | Rôle |
| :-- | :-- | :-- |
| Piles | 417 | réparties sur `[16, 16, 224, 224]` par le flux déterministe du champ, dans les composantes peuplées |
| Quantité par pile | 8 | 3 336 galettes au total |
| Fraîcheur | `shelfLifeTicks` 2 400 | tient les 2 000 ticks d'un run de référence |

**Pourquoi 3 336.** Décision de Donovan du 19 décembre 2026 : pour le run borné (100 agents,
2 000 ticks), le stock initial passe à ~3 333 galettes, soit 417 piles de 8 = 3 336. C'est un
**palliatif de court terme** : l'agriculture reste la voie de pérennité dans un run non borné,
et les taux de faim/soif restent 0,5 et 0,7 point/tick. Avec 100 agents × 2 000 ticks × 0,5 =
100 000 points de faim et 30 points par `Eat`, il faut ~3 333 consommations ; l'ancien stock de
640 galettes (80 piles) ne couvrait que le début du run et la faim atteignait 100 pour tous les
agents. Les piles ne sont posées que dans les composantes peuplées.

**L'eau n'est pas une pile d'objets.** Elle vient de la génération du monde (couche 5,
`seaLevelZ = 26`, bassins et lacs). Le pack minimal déclare `water` avec le tag `drinkable`
(`materials/base.json`) et l'effet `drink_water` (`effects/food.json`) ; un agent boit depuis la
rive, ses pieds étant **un niveau au-dessus** du bloc d'eau — la colonne d'herbe au niveau marin
partage sa face avec l'eau (`WORLD_GENERATION.md` §3.2). Le volume d'eau n'est pas consommé.

**Mares intérieures (`world.ponds`, REV-79).** Le pack minimal déclare :

```json
"ponds": { "spacingRegions": 2, "radius": 2 }
```

Une mare est posée au centre de chaque région dont les deux indices sont multiples du pas
(2 régions = 32 blocs, donc une mare au plus à ~23 blocs de tout point). Elle n'est creusée que
si le disque entier est en plaine ou forêt et sec : un bassin de deux blocs, rempli d'eau **en
surcharge** jusqu'au niveau du sol, et chaque cellule prend la zone `Shore` — les sites
d'apparition et les arbres l'évitent. L'eau en surcharge est visible dans l'instantané de monde
et dans le masque de région, comme celle de la mer : une colonne de surface en eau, essayée
d'abord, ne produisait aucun gisement visible (mesuré : 201 buvables, ceux de la mer).

Pourquoi cette loi de génération : la soif monte de 0,7 point/tick et un `Drink` rend 30 points
(lois de SYNE, `config/simulation.json` et `agents.actions.catalog.drink.thirstRecovery`), soit
une boisson toutes les 43 ticks. À une cellule par tick, le trajet utile est borné à une
vingtaine de cellules : une carte où l'eau n'existe qu'au bord rend la survie impossible, quel
que soit l'algorithme de décision. Les valeurs sont **réversibles** (section absente = pas de
mare, packs existants inchangés).

**Changer.** Éditer `initialResources` pour la nourriture, `effects/food.json` pour les valeurs,
ou la génération pour l'eau. La densité des ressources et la durée de run de référence sont des
décisions de Donovan : les valeurs ci-dessus sont les plus simples qui rendent le run borné
jouable, et elles sont **réversibles** (aucun code de SYNE ne les suppose).

### 5.2 Pack de l'expérience E1 — Colonies (REV-49, 18 décembre 2026)

Le pack `prism/content/e1-colonies/` (`livex_e1_colonies` `0.1.0`, scellé, `contentHash`
`3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90`) reprend le contenu de base
du pack minimal et ajoute les paramètres de monde de E1 :

- `world.ponds` : `spacingRegions: 4`, `radius: 2` — mares de 13 colonnes sur une grille de
  64 blocs, donc séparées de plus de 50 blocs ; 13 à 15 mares mesurées sur les graines 1101 et
  1201 à 1205 ;
- `initialResources` : 18 champs sur la carte entière `[0, 0, 256, 256]` (aire non recentrée
  sur le site d'apparition), 312 piles réparties : 128 piles de 8 galettes, 64 piles de 8 blés
  crus, bois, pierre, charbon, minerai de fer ;
- `updates` déclaré (`enabled: 1`, `randomTicksPerRegionPerTick: 3`,
  `grassSpreadChancePermille: 100`) avec `grass` et `dirt` (REV-04) ;
- aucun outil ni aucune graine dans les `initialResources` : les outils (`stone_hoe`,
  `stone_pickaxe`, `iron_pickaxe`, etc.) sont des objets du pack avec leurs recettes ; la graine
  `wheat_seed` vient du minage de `grass` (`chancePermille: 1000`) ;
- aucun champ de colonie, de chef ou de groupe.

La fiche et les limites (un seul site d'apparition PRISM, zones de territoire non portées par le
pack) vivent dans [`../experiments/E1-COLONIES.md`](../experiments/E1-COLONIES.md) §3.1 et §3.
Les packs existants et leurs `contentHash` ne changent pas ; les trois empreintes de monde du pack
minimal non plus.

## 6. Règles transversales

| Règle | Contenu | Voir |
| :-- | :-- | :-- |
| Conservation | Tout objet créé a une règle, tout objet détruit aussi | `SYSTEMS_SPEC.md` §1 |
| Capacité de transport | Inventaire borné (12 emplacements) | `DATA_MODEL.md` §5 |
| Durabilité des outils | L'usage consomme de la durabilité ; l'outil se refabrique | `SYSTEMS_SPEC.md` §2 |
| Péremption | Durée de vie en ticks, ralentie par le stockage | `SYSTEMS_SPEC.md` §3 |
| Maîtrise | Progression par catégorie d'action, gain de durée/rendement | `SYSTEMS_SPEC.md` §6 |

## 7. Paramètres de calibrage (inventaire)

Toutes les valeurs ci-dessous sont des **hypothèses de départ**. Elles vivent dans `params.json` (pack) et `CONFIGURATION.md` (profil).

Un pack peut également déclarer des piles d'objets initiales dans `params.json` :

```json
{
  "initialResources": [
    { "id": "food-west", "item": "wheat", "quantity": 1, "count": 128, "area": [8, 8, 96, 240] },
    { "id": "food-east", "item": "flatbread", "quantity": 1, "count": 96, "area": [152, 8, 96, 240] }
  ]
}
```

`area` est `[x, y, largeur, hauteur]` en colonnes, avec origine `(0,0)` au coin du monde.
`count` est le nombre de piles, `quantity` leur quantité (positive et au plus `maxStack`),
et chaque champ a un `id` unique et une référence d'objet existante. PRISM choisit sans
remplacement au sein du champ des positions de sol libres dans l'aire avec un flux déterministe
indépendant par `id` (des champs distincts peuvent occuper la même case); si le terrain ne
fournit pas assez de cases libres, la préparation échoue. La
fraîcheur initiale utilise `shelfLifeTicks` de l'objet et commence au tick zéro. Les piles
entrent dans l'état des objets au sol et dans le stock initial du ledger de conservation.
**La zone suit les agents (REV-80).** Quand la génération produit des sites d'apparition, l'aire
d'un champ est **recentrée** sur leur moyenne (même largeur et même hauteur, bornée au monde) : un
monde qui déplace les sites — mares, relief — déplace aussi la réserve de départ. Aucun tirage
nouveau n'est introduit : le flux par `id` et le nombre de piles ne changent pas. Les cases en eau
restent exclues, comme avant (override non-air à `surfaceZ + 1`).

La configuration appartient au `contentHash`; cette capacité ne constitue pas un profil
E1/E2 prêt à lancer et ne lance aucune campagne.

Un pack peut aussi déclarer des **perturbations exogènes planifiées**, appliquées une seule fois
au tick indiqué par la phase des mises à jour programmées :

```json
{
  "perturbations": [
    { "id": "drought", "tick": 10000, "mode": "clear", "area": [0, 0, 256, 256], "z": [0, 63], "material": "water" },
    { "id": "isolation-wall", "tick": 0, "mode": "fill", "area": [128, 0, 1, 256], "z": [0, 63], "material": "stone" },
    { "id": "corridor-opening", "tick": 5000, "mode": "clear", "area": [128, 96, 1, 64], "z": [0, 63], "material": "stone" }
  ]
}
```

`mode = fill` pose `material` sur toute l'aire et toute la plage `z` (inclusive); `mode = clear`
retire les surcharges de blocs de l'aire, filtrées par `material` quand il est fourni. `z` est
facultatif (par défaut toutes les altitudes). Chaque `id` est unique, `tick` est positif ou nul,
l'aire et la plage restent dans les bornes du monde, et un `material` inconnu fait échouer la
préparation. L'application est déterministe (ordre `(tick, id)`), émet un événement
`perturbation_applied` et ne touche pas au ledger de matière. Les blocs modifiés persistent dans
l'instantané et les checkpoints du monde; une perturbation déjà appliquée n'est pas rejouée.

| Paramètre | Défaut | Unité | Sensibilité attendue |
| :-- | :-- | :-- | :-- |
| `world.size` | 256 × 256 colonnes, altitude 0…63 | blocs | Densité d'agents |
| `world.regionSize` | 16 × 16 | colonnes | Partitionnement du monde |
| `perception.nearRadius` | 16 | blocs | Charge d'observation, mémoire spatiale |
| `perception.midRadiusChunks` | 3 | chunks | Découverte, exploration |
| `perception.maxObservedPerAgent` | 256 | entrées | Plafond du diff d'observation : plus bas = moins de bande passante, plus de perception manquante |
| `communication.radius` | 50 | blocs (côté SYNE) | Partage d'information |
| `agent.inventorySlots` | 12 | emplacements | Logistique |
| `agent.moveBudgetPerTick` | 1 000 | milli-blocs | Durée des trajets |
| `movement.pathSpeedupPermille` | 2 000 | ‰ | Coût divisé par deux sur les segments de chemin |
| `time.dayLengthTicks` | 480 | ticks | Cycle agricole |
| `time.seasonLengthDays` | 4 | jours | Pression saisonnière |
| `growth.wheat.stageTicks` | 150 ± 25 | ticks | Délai production |
| `growth.waterRadius` | 4 | blocs | Irrigation |
| `tools.stonePickaxe.durability` | 60 | usages | Demande d'outils |
| `tools.ironPickaxe.durability` | 200 | usages | idem |
| `mining.baseTicksPerHardness` | 10 | ticks | Durée des extractions |
| `food.rawWheat.nutrition` / `shelfLifeTicks` | 10 / 600 | pts / ticks | Valeur du stockage |
| `food.flatbread.nutrition` / `shelfLifeTicks` | 30 / 2 400 | pts / ticks | Valeur de la cuisson |
| `granary.decaySlowdownPermille` | 500 | ‰ | Valeur de la structure |
| `container.decayPermillePerTick` | 1 000 | ‰/tick | Péremption des conteneurs posés ; le grenier retranche son ralentissement |
| `mastery.gainPerActionPermille` | 5 | ‰ | Spécialisation |
| `mastery.maxSpeedupPermille` | 500 | ‰ | Division du travail |
| `updates.enabled` | 1 (implicite s'il est absent) | entier 0/1 | Déclaration de la capacité de mises à jour aléatoires |
| `updates.randomTicksPerRegionPerTick` | 3 | blocs | Coût de monde |
| `updates.grassSpreadChancePermille` | 100 (pack minimal) | ‰ par random tick valide | Propagation des surfaces d'herbe |
| `wear.structure.decayPerTickPermille` | 0 (désactivé) | ‰ | Entretien collectif |

Les trois clés `perception.*` sont compilées en `PerceptionSettings` par `PerceptionSettingsRuntimeCompiler` au moment du `Prepare` : une clé absente garde sa valeur par défaut, une valeur hors bornes (`nearRadius ≥ 64`, valeur négative, `maxObservedPerAgent ≤ 0`) est refusée avant le premier tick. Le pack minimal déclare exactement les valeurs par défaut, donc les empreintes de run ne changent pas quand le câblage est actif. De même, `container.decayPermillePerTick` et `granary.decaySlowdownPermille` sont compilés par `ContainerDecayRuntimeCompiler` (bornes 0–10 000 et 0–1 000), une clé absente gardant son défaut.

**Capacité de mises à jour aléatoires.** Un pack qui écrit `params.json` doit déclarer le groupe `updates`, jamais l'impliquer. `updates.enabled` est un **entier 0 ou 1** : toute autre valeur est refusée, et le message nomme `params.json:updates.enabled` (`true` et `"1"` sont refusés comme non entiers). Un `params.json` sans groupe `updates` compile encore, mais le host refuse de le démarrer avec le code `updates.required`, et le message nomme `params.json:updates.enabled`. Quand la clé `enabled` est absente dans un groupe `updates` présent, elle vaut 1 (comportement antérieur). Avec la capacité active (`enabled: 1` ou absent), le host refuse de démarrer si `updates.randomTicksPerRegionPerTick` manque, avec le code `updates.parameter_missing` et un message qui nomme la clé. `enabled: 1` est refusé avec le code `updates.materials_missing` quand le pack ne définit pas les matériaux `grass` et `dirt`, parce que la phase ne pourrait pas tourner. `enabled: 0` est accepté et coupe la phase. Depuis REV-39 (10 décembre 2026), les huit packs déclarent explicitement `enabled: 1` et la clé `updates.randomTicksPerRegionPerTick` : leur `contentHash` change, aucune trajectoire ne change.

## 8. Compatibilité et évolutions

- `schemaVersion` suit SemVer ; un pack déclare le schéma qu'il cible ; un hôte refuse un schéma inconnu.
- Toute modification d'un pack qui change un monde généré ou une règle change `contentHash` ; la comparaison de runs dans ECHOS exige des `contentHash` égaux, sauf déclaration d'expérience.
- Packs additionnels (post-V2) : dépendances de packs, signature.

## Points restés ouverts dans ce document

Les valeurs de §7 sont calibrées en phase P12. La liste du contenu minimal peut croître sans changer l'API.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 19 décembre 2026 | Pack minimal : `default-flatbread` passe de 80 à 417 piles de 8 (3 336 galettes) ; `contentHash` `0E29A101C51AAA5EC883CF6471D9E11C3C1FFEA29F2644902851912E41B56EE1` | Décision de Donovan : stock du run borné 100 agents × 2 000 ticks ; palliatif, l'agriculture reste la pérennité |
| 2 novembre 2026 | Pack minimal v0 compilé ; schéma des paramètres, hiérarchie des tags, versions/identifiants, recettes et drops validés | PRISM-021/022 |
| 2 novembre 2026 | Compilateur initial : manifest, tags, matériaux, objets, recettes, références, cycles et hash SHA-256 ; couverture restante explicitée | PRISM-021 |
| 10 décembre 2026 | `updates.enabled` entier 0/1 ; refus `updates.required` au démarrage sans groupe `updates` ; refus `updates.materials_missing` pour `enabled: 1` sans `grass`/`dirt` ; phase coupée par `enabled: 0` ; clé `randomTicksPerChunkPerTick` préfixée dans le tableau | REV-04, décisions V1 à V3 |
| 10 décembre 2026 | Clé renommée `updates.randomTicksPerRegionPerTick` et `enabled: 1` déclaré dans les huit packs ; nouveau `contentHash` par pack | REV-39, décisions V5/V6 de REV-04 |
| 18 décembre 2026 | Refus `updates.parameter_missing` quand la capacité est active sans `updates.randomTicksPerRegionPerTick` ; `enabled` absent dans un groupe `updates` présent vaut 1 (aligné sur `API_CONTRACTS-2.0.0.md` §3.3) | REV-04, T5 |
| 18 décembre 2026 | Pack `livex_e1_colonies` livré (§5.2) : mares de 64 blocs, nourriture et matériaux répartis sur la carte entière, outils par recettes, graines par l'herbe, `updates` déclaré ; `contentHash` `3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90`, autres packs inchangés | REV-49 (E1) |
| 1er novembre 2026 | Création | Refonte V2 |
