# WORLD_GENERATION — Génération du monde par seed

**Composant** : PRISM
**Statut** : [STABLE — GÉNÉRATION V2 LIVRÉE ; APPARITION, JOUABILITÉ ET MONDES DORÉS OUVERTS]
**Dernière mise à jour** : 18 décembre 2026
**Dépend de** : [`DATA_MODEL.md`](DATA_MODEL.md), [`DETERMINISM.md`](DETERMINISM.md), [`adr/ADR-007-determinisme-entier-flux-hasard.md`](adr/ADR-007-determinisme-entier-flux-hasard.md), [`adr/ADR-011-modele-25d.md`](adr/ADR-011-modele-25d.md)
**Source Monographie** : —

---

## 1. Principes

- Le monde est entièrement déterminé par `(runSeed, worldGenVersion, paramètres de génération, pack de contenu)`. Deux hôtes sur deux plateformes produisent la **même empreinte**.
- Génération **par couches**, chaque couche utilisant un **flux nommé** (`terrain`, `ores`, `forest`, `spawn`) : activer ou modifier une couche ne décale pas les autres.
- **Arithmétique entière ou virgule fixe 16.16** exclusivement (ADR-007). Un bruit flottant peut différer entre Windows et Linux et casserait le déterminisme.
- La génération est **de la donnée + un algorithme versionné** : `worldGenVersion` entre dans l'empreinte de reproductibilité ; toute modification qui change un monde incrémente cette version.

## 2. Primitives

| Primitive | Définition |
| :-- | :-- |
| `Hash(ix, iy, iz, stream)` | Mélange entier 64 bits (`Mix64`) → valeur signée sur 16 bits |
| Bruit de valeurs | Interpolation bilinéaire des hachages du treillis `(ix, iy)`, courbe de lissage polynomiale en virgule fixe |
| Octaves | Somme de `octaves` bruits de fréquences doublées, amplitudes divisées par `persistence` (entier, en permille) |
| Déformation de domaine | Décalage entier des coordonnées par un second bruit avant l'échantillonnage |

PRISM-030 fournit les primitives 2D en 16.16 et retourne un échantillon signé 16 bits. Les octaves utilisent un ratio d'amplitude entier en permille ; le domaine déformé utilise des flux dérivés dédiés `warpX`/`warpY`. Les vecteurs de bruit sont figés par tests.

PRISM-032 classe chaque colonne par bruit de terrain indépendant et altitude, puis stocke la zone dans une carte parallèle à la grille. Les profils de strates déterminent la matière de surface, les couches de sol, la pierre et le bedrock sans matérialiser toutes les cellules uniformes.

PRISM-033 échantillonne des filons via un bruit de valeurs 3D avec un flux propre par identifiant de minerai et des bornes de profondeur relatives à la surface. PRISM-034 remplit les colonnes dont le terrain est sous le niveau marin en blocs d'eau statiques, sans écraser les surcharges existantes. PRISM-035 utilise des candidats sur cellules avec gigue déterministe et les templates d'arbres fournis par le contenu ; les zones rocheuses et de rive ne reçoivent pas d'arbres.

Les valeurs nommées dans ce document ne sont pas des clés de configuration : elles sont calculées par
`prism/Prism.Content/WorldGenerationConfigCompiler.cs` à partir de `world.size`.

| Nom | Valeur | Où elle est calculée |
| :-- | :-- | :-- |
| `baseZ` | `verticalSize × 30 / 64`, soit 30 pour 64 blocs de haut | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:58` |
| Amplitude du relief | `verticalSize × 12 / 64` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:59` |
| `borderWidth` | `min(6, min(width, height) / 4)`, soit 6 par défaut | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:60` |
| `seaLevelZ` | `verticalSize × 26 / 64`, soit 26 | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:46` |
| Seuils de filons | profondeur 2 à `min(verticalSize / 2, 24)`, échelle 18, seuil 10 000 | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:40-43` |
| `spawnCandidates`, `spawnMinSpacing`, `lakeMinDepth` | valeurs par défaut des structures `SpawnSiteConfig` et du remplissage d'eau | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:48`, `prism/Prism.Core/World/WorldGenerator.cs` |

Les clés réellement lisibles dans un `params.json` sont dans [`CONFIGURATION.md`](CONFIGURATION.md) § 2 et § 3. Seul `world.stoneOutcrops` y est facultatif pour la génération.

## 3. Couches (dans l'ordre)

| # | Couche | Résultat | Paramètres principaux |
| :-- | :-- | :-- | :-- |
| 1 | **Relief** | Carte de hauteur par colonne `surfaceZ(x,y)` | `baseZ = 30`, amplitude ±12, 4 octaves, bordure |
| 2 | **Zones** | Une zone par colonne : *plaine*, *forêt*, *roche*, *bord d'eau* | Bruit basse fréquence + seuils ; la hauteur et la proximité d'eau influencent la zone |
| 3 | **Strates** | `bedrock` (z = 0), `stone` jusqu'à `surfaceZ − dirtDepth`, `dirt` (3–4 couches), couche de surface selon la zone (`grass`, `sand`, `stone` nu) | `dirtDepth`, `strataJitter` |
| 4 | **Filons** | `coal` et `iron_ore` en grappes par bruit 2D et profil de profondeur relatif ; expositions sur les flancs et les surfaces | `coalVeinThreshold`, `ironVeinThreshold`, plages de profondeur |
| 5 | **Eau** | Nappes : bassins sous `seaLevelZ = 26` remplis de `water` (bloc source statique) ; **lacs** dans les cuvettes par seuil local | `seaLevelZ`, `lakeMinDepth` |
| 6 | **Forêts** | Arbres (gabarits de `templates/trees`) placés en surcharges clairsemées sur une grille à gigue (cellule 5 × 5) avec densité par zone | `forestDensity` par zone, `treeSpacing` |
| 7 | **Sites d'apparition** | Cases de départ choisies en plaine, à portée d'eau, de bois et de roche | `spawnMinSpacing`, `spawnCandidates` |
| 8 | **Ressources initiales** | Piles d'objets configurées par `initialResources` dans `params.json`, placées sur des cases libres au sol des **composantes peuplées** (celles qui contiennent au moins un site d'apparition) | `id`, `item`, `quantity`, `count`, `area` |

La couche 8 est posée **après** la couche 7 : l'aire d'un champ est recentrée sur la moyenne des
sites d'apparition (même taille, bornée au monde), pour que la réserve suive les agents là où le
monde les place (REV-80). Depuis le 19 décembre 2026, les candidates sont aussi filtrées sur les
composantes de marche qui contiennent au moins un site d'apparition : une pile posée sur un
plateau isolé n'est atteignable par aucun agent (décision de Donovan). Elle utilise un flux dérivé de la seed et de l'identifiant unique du
champ, afin qu'un champ ajouté ne décale pas les placements des autres. Les positions et piles sont exposées
dans l'instantané du monde par PRISM et persistent dans les checkpoints. Elles sont incluses
dans le stock initial du ledger de conservation, et non comptées comme une production par
les agents. Le `WorldHash` historique porte sur le terrain et ses métadonnées; la provenance
des ressources initiales est déterminée par la seed, `contentHash` (qui comprend `params.json`)
et `worldGenVersion`.

**Publication des sources buvables (REV-81, 12 décembre 2026).** Un bloc n'est un gisement que
s'il a une **case d'approche** praticable dans le cube d'adjacence (±1 niveau). Une colonne d'eau
porte plusieurs blocs, et l'ordre canonique (Y, X, Z) présente le plus profond en premier : réclamer
la colonne sur ce bloc-là la brûlait, et la surface — seule buvable depuis la rive — ne pouvait plus
revendiquer. Une colonne est donc réclamée **par le premier bloc qui aboutit** à une case
d'approche, jamais par le premier bloc rencontré. Mesure graine 7 : 4 957 blocs d'eau, 1 320 avec un
voisin praticable, 713 à ±1 niveau, **262 gisements buvables avant, 652 après**. Aucune tolérance de
pente n'est ajoutée : un bloc sous 30 niveaux de berge reste hors d'atteinte.

**Pack par défaut (REV-76, 12 décembre 2026 ; stock recalé le 19 décembre 2026).** Le pack `minimal`
déclare un champ `initialResources` — `default-flatbread`, `flatbread` × 8, **417 piles** sur
`[16, 16, 224, 224]`, soit **3 336 galettes** (le multiple de 8 le plus proche des ~3 333
demandées). C'est la couche 8 ci-dessus, sans code nouveau. Ce stock est un palliatif du run
borné de 2 000 ticks ; l'agriculture reste la voie de pérennité d'un run non borné, et les taux
de faim/soif restent 0,5 et 0,7. L'eau reste celle de la couche 5 (tag `drinkable`, effet
`drink_water`) ; elle n'est pas une pile d'objets et son volume n'est pas consommé. Valeurs par
défaut, réversibles, détaillées dans [`CONTENT_SPEC.md`](CONTENT_SPEC.md) §5.1.

### 3.1 Bordure

Le monde est **borné** ; hors limites = solide. La bordure est une **falaise** : sur `borderWidth` (défaut 6) colonnes, la hauteur est portée à `maxZ − 8` et la surface remplacée par `stone`, de sorte qu'aucun agent ne tente de la franchir et que la limite soit lisible dans le visualiseur.

### 3.2 Zones et contenu garanti

| Zone | Rôle | Contenu typique |
| :-- | :-- | :-- |
| Plaine | Habitat et agriculture | `grass`, sol plat, un peu de bois |
| Forêt | Bois | Arbres denses, sol `grass`/`dirt` |
| Roche | Minéraux | `stone` affleurant, filons exposés par l'érosion (falaises) |
| Bord d'eau | Eau, sable | `sand` immergé, lacs, rives marchables |

Chaque zone doit rester **atteignable à pied** depuis les sites d'apparition (voir §4).

**Rive et herbe (A1, 8 novembre 2026).** Une colonne est classée *bord d'eau* quand sa surface est
**strictement sous** la ligne d'eau (`surfaceZ < seaLevelZ + shoreBand`, `shoreBand` = nombre de
rangées de plage **au-dessus** de l'eau, 0 par défaut). Conséquence : à `shoreBand = 0`, le sable
n'apparaît que sous l'eau, la colonne au niveau marin est de l'herbe et son bloc de surface partage
sa face avec le bloc d'eau de la colonne voisine — « l'herbe touche l'eau ». C'est ce qui rend
l'irrigation réelle (`wheat_crop.requires.waterWithin: 4`) sans élargir le rayon de croissance ;
la preuve d'acceptation est `Prism.Content.Tests/ShorelineAgricultureAcceptanceTests`, qui sème et
récolte du blé sur la côte générée. Toute modification de cette règle incrémente `worldGenVersion`
et recale les empreintes de mondes dorés dans la même passe.

### 3.3 Loi du 13 décembre — une eau et une nourriture par composante, eau répartie à 64 pas (REV-142, décision du 18 décembre 2026)

**Ce qui manquait.** Les mares (REV-79) ne sont posées que sur un disque sec en plaine ou forêt,
aux centres d'une grille de 32 cellules ; le sélecteur de sites d'apparition (couche 7) n'exige
l'eau, le bois, la pierre, le charbon, le fer et la terre labourable que pour ses propres sites,
tous en plaine. Or un client peut incarner un agent sur **n'importe quelle colonne praticable** de
l'instantané : SYNE répartit ses agents à pas régulier sur toutes les colonnes de surface dont
les deux blocs au-dessus sont libres. La **couronne de bordure** — 6 cellules de large, rocheuse,
haute, isolée du reste par la falaise — et les petites composantes n'étaient donc couvertes par
aucune des deux garanties. La première correction (REV-142) posait une seule mare sur la
première colonne libre en ordre canonique — `(0,0)` pour la mesa — et la nourriture sans lien avec
elle : mesuré en REV-144, sur la graine 23, les agents de la mesa ne s'approchaient jamais à 16
blocs de la mare (minima 92,0 / 172,1 / 280,9 blocs pour a5, a9, a12). La décision de Donovan du
18 décembre 2026 remplace ce placement par une loi de répartition, uniforme pour tous les packs :

1. **Eau garantie.** Dans toute composante sans eau buvable, le graphe de marche est construit avec
   la règle de pas du monde (`ComponentLabels` / `MovementGraph.CanStep`, coins compris). Le
   **centre de graphe** est la colonne qui minimise la distance de marche maximale (en nombre de
   pas) à toutes les cases praticables de la composante ; à égalité, l'ordre canonique décide. La
   première mare garantie est posée sur la meilleure colonne éligible (centre si elle est éligible,
   sinon colonne éligible de plus petite excentricité, toujours dans l'ordre canonique) : surface
   creusée de deux blocs, eau en surcharge aux deux blocs remontés, zone `Shore`, hors site
   d'apparition et hors pile, sans surcharge à partir de `surfaceZ − 1`, avec une case voisine à
   portée de boisson, et **jamais un point d'articulation** (retirer la case, coins compris, ne
   coupe pas la composante).
   Si la composante dépasse **64 pas de marche** depuis ce point, des mares garanties sont ajoutées
   de proche en proche : à chaque tour, la case praticable active la plus éloignée des cases
   d'approche des mares déjà posées (ordre canonique à égalité) qui est éligible et hors point
   d'articulation reçoit une mare, jusqu'à ce que toute la composante soit à **64 pas de marche au
   plus** d'une case d'approche d'une mare garantie. Chaque mare est une colonne d'eau d'une case
   (deux blocs d'eau) et ne retire jamais une case d'approche déjà retenue.
2. **Nourriture garantie.** Dans toute composante sans nourriture, la pile garantie est posée sur
   une case praticable libre de la même composante, à **64 pas de marche au plus** de la case
   d'approche d'une mare garantie (ou, si la composante avait déjà de l'eau, d'une case d'approche
   de cette eau). L'objet est le premier champ `initialResources` comestible par identifiant,
   sinon le premier objet comestible du pack (4 unités au plus). Rien n'est ajouté quand la
   composante a déjà de la nourriture.

Tout est déterministe : ordre canonique des colonnes (lignes puis colonnes), files FIFO, égalités
par indice canonique, aucun tirage, aucune horloge, aucun tri non stable. Le `contentHash` d'aucun
pack ne change (aucune clé de `params.json` touchée) ; les empreintes de monde changent par
construction et sont recalées dans la même passe — voir [`TESTING.md`](TESTING.md) §3.3 et
[`DETERMINISM.md`](DETERMINISM.md).

**Mesure graine 23, pack minimal, mesa (composante 0).** Avant garantie : 6 000 cases ; mare
unique de REV-142 en `(0,0)`, approche `(1,0)`. Après : 5 992 cases, **8 mares garanties** en
`(0,123)`, `(0,247)`, `(10,0)`, `(123,250)`, `(131,0)`, `(247,255)`, `(250,127)`, `(255,0)`,
23 cases d'approche, distance de marche maximale à une approche **63** (≤ 64). Distances de marche
minimales depuis les positions de départ des quatre agents de la mesa jusqu'à une approche d'eau
(avant, ancienne approche `(1,0)` → après) : a1 `(1,0)` 0 → **8**, a5 `(3,92)` 92 → **30**,
a9 `(5,172)` 172 → **48**, a12 `(255,236)` 480 → **18**.

**État au 19 décembre 2026 (commit `1c69ff9`).** Depuis le filtre des ressources initiales sur
les composantes peuplées (`InitialGroundResourceGenerator`), la mesa — composante 0 — ne porte
plus les 4 piles initiales qui s'y trouvaient au 18 décembre (`(252,170)`, `(254,74)`,
`(255,244)`, `(255,248)`) : la mesa n'a pas de site d'apparition, donc elle n'est pas une
composante peuplée. `ComponentResourceGuarantee` y pose alors **1 pile garantie** (premier
`initialResources` comestible, galette × 8), à 64 pas de marche au plus d'une approche d'eau ; le
ledger en tient compte (417 piles initiales de 8 = 3 336 unités, plus les 8 unités de la pile
garantie = 3 344). Les **8 mares garanties** de la mesa restent celles du 18 décembre. Les neuf
packs (huit existants + `e1-colonies`) ont **0 défaut** eau/nourriture sur la graine 23. Le test `Prism.Content.Tests/WorldComponentResourceLawTests`
vérifie la loi sur les neuf packs et ses cas limites (composante ≤ 64 pas, > 64 pas, sans eau avec
nourriture, sans nourriture avec eau, déterminisme bit à bit, eau garantie à nourriture garantie
≤ 64 pas).

## 4. Contrôles de jouabilité

Après génération, un contrôle déterministe vérifie :

1. Chaque site d'apparition atteint, par un chemin de longueur ≤ `maxResourceDistance` (hypothèse : 120 blocs), au moins un bloc de chaque catégorie *eau*, *bois*, *pierre*, *charbon*, *minerai de fer exposé*, *terre labourable*.
2. Aucune zone de départ n'est enclavée.
3. La quantité totale de chaque ressource de base dépasse un plancher paramétré.

En cas d'échec, la génération **réessaie avec une graine dérivée** (`attempt = 1…8`, `Mix64(seed, attempt)`), et l'index retenu est inscrit dans les métadonnées du monde (et donc dans l'empreinte). Au-delà de 8 échecs, le démarrage échoue avec une erreur structurée.

## 5. Sorties

- Monde (tableaux de chunks), `WorldMetadata{ worldGenVersion, attempt, zoneMap, spawnSites[], contentHash }`.
- Piles d'objets initiaux dans l'instantané des entités; elles sont distinctes des surcharges de blocs.
- **Empreinte du monde généré** (hachage ordonné des chunks) : référence de test (« mondes dorés », `TESTING.md` §3).

L'orchestrateur fournit le sélecteur d'apparition et les tentatives dérivées. `WorldGenerationResult` expose la seed initiale, l'index de tentative, les sites sélectionnés, le hash de contenu et une empreinte intégrant ces métadonnées. Les planchers globaux de ressources sont vérifiés avant la recherche (code motivé `world.resources.below_floor`) ; la matrice CI `prism-dotnet` exécute les suites sous Windows et Linux, mais aucune comparaison interplateforme d'empreintes n'est consignée à ce jour (mesures locales Windows uniquement ; PRISM-079 ouvert). Depuis le 29 novembre 2026, six empreintes de référence sont couvertes par tests : les trois graines synthétiques `WorldGenVersion 1` de `DeterministicCoreTests` et, pour le **pack minimal livré**, les trois graines `WorldGenVersion 2` épinglées par `WorldV2FingerprintTests` ([`G2-REPORT.md`](G2-REPORT.md)). Les valeurs courantes sont dans `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs:17-19` ; le recalage de décembre est consigné dans [`G2-RECALAGE-2026-12-12.md`](G2-RECALAGE-2026-12-12.md). **G2 est franchie** : l'empreinte v2 est publiée, datée et rejouée par la CI.

## 6. Performance attendue

Génération complète en moins de quelques secondes sur une machine de développement (4 M blocs) ; mesurée par le benchmark B6 (ISSUES `PRISM-0xx`). La génération est parallélisable **par région horizontale** pour les couches sans dépendance inter-régions (3, 4, 5) ; le relief, les zones et les forêts sont calculés par colonne depuis des échantillons purs.

## Points restés ouverts dans ce document

Les valeurs de bruit (fréquences, seuils) se fixent par itération visuelle dans le visualiseur de debug (phase P3). Elles ne changent jamais l'API.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 19 décembre 2026 | **Ressources initiales filtrées sur les composantes peuplées ; stock du pack minimal à 417 piles de 8 (3 336 galettes).** Les candidates sont restreintes aux composantes de marche contenant au moins un site d'apparition ; `contentHash` minimal `0E29A101…B56EE1`, empreintes de monde et de campagnes recalées. | Décision de Donovan : aucune pile sur un plateau isolé, palliatif du run borné (l'agriculture reste la pérennité) |
| 18 décembre 2026 | **Loi du 13 décembre, répartition décidée le 18 décembre (REV-142 suite, REV-144)** : `ComponentResourceGuarantee` pose la mare garantie au centre de graphe de la composante (distance de marche maximale minimale), puis une mare de plus toutes les fois qu'une partie dépasse 64 pas de marche d'une case d'approche, toujours hors point d'articulation et avec case d'approche à portée de boisson ; la nourriture garantie est posée à 64 pas de marche au plus d'une approche d'eau garantie (ou de l'eau existante). Graine 23, pack minimal, mesa : 1 → 8 mares garanties, distance maximale à une approche 63, a1/a5/a9/a12 à 8/30/48/18 pas d'une approche (0/92/172/480 avant) ; 4 piles inchangées. `contentHash` des neuf packs inchangé ; trois empreintes de monde recalées. | Décision de Donovan du 18 décembre 2026 (constat REV-144 : une mare unique au bord est ne sert pas une composante de 6 000 cases) |
| 18 décembre 2026 | **Loi du 13 décembre (REV-142)** : étape `ComponentResourceGuarantee` après les piles initiales — chaque composante de marche praticable reçoit au moins un accès à l'eau et une nourriture atteignables. Huit packs, graine 23 : composante de bordure 0 (6 000 cases) sans eau → 1 mare ; composantes sans nourriture → 1 pile. `contentHash` inchangé, trois empreintes de monde recalées. | Défaut de génération constaté en REV-141 (mesa sans eau) : les mares et les sites d'apparition ne couvraient pas la couronne de bordure ni les petites composantes où un client peut incarner un agent |
| 5 décembre 2026 | Ajout des ressources initiales configurables, déterministes, persistées et prises en compte par l'audit de conservation | Préparation technique des mondes E1/E2; aucune campagne exécutée |
| 3 novembre 2026 | Planchers globaux de ressources documentés comme vérifiés avant la recherche (`world.resources.below_floor`) | Audit de cohérence avec le code |
| 2 novembre 2026 | Bruit entier, relief, zones/strates, filons, nappes statiques et placement d'arbres implémentés ; apparition, jouabilité, mondes dorés et viewer restent à faire | PRISM-030/035 |
| 2 novembre 2026 | Sélecteur de sites et retries déterministes intégrés au pipeline ; trois empreintes dorées locales ajoutées | PRISM-036/037 (socle ; contrôles globaux et CI multiplateforme en attente) |
| 1er novembre 2026 | Création | Refonte V2 |
