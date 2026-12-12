# REV-80 — Tenir la soif

**Date** : 12 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents,
graines 7 (deux passes identiques), 11 et 23 · **Verdict** : **la soif n'est pas tenue sur la graine
de référence (7)** ; elle est tenue sur les graines 11 et 23.

Le mécanisme demandé est en place et il produit des boissons : **1 077 décisions `Drink` sur la
graine 11 et 841 sur la graine 23**, avec une soif qui redescend. Sur la graine 7, **aucune croyance
d'eau n'apparaît en 2 000 ticks** : zéro décision `Drink`, soif critique du tick 143 à la fin.

On ne passe pas à `Trade`. Le verrou n'est plus la décision : c'est l'exposition de l'eau dans ce
monde-là.

---

## 1. Ce qui a changé (quatre corrections, toutes réversibles)

| # | Correction | Quantité nommée | Pourquoi | Revenir en arrière |
| :-- | :-- | :-- | :-- | :-- |
| A | **La recherche d'eau balaie la région** | 4 points par région crue (quarts et trois quarts, 8 blocs d'écart) | viser le centre du chunk ne garantit pas de voir une mare de rayon 2 | `CognitionPipeline.Desires.TryKnownWaterRegion` : revenir au point unique |
| A′ | **Un point atteint n'est plus visé** | tolérance = rayon d'interaction (2 blocs) ; mémoire bornée à 64 points, transitoire | « une mare qu'on n'a pas encore vue ne doit pas être crue connue » | idem ; supprimer `MindState.SearchedPoints` |
| B | **Un refus `source_not_found` retire la croyance dans tous les cas** | aucune constante (règle) | la restriction REV-43 « seulement sur la case d'approche » laissait revenir l'agent sur une pile vidée | `Simulation.Console/Program.cs` : remettre la condition `onApproachCell` |
| C | **Les piles de départ suivent les sites d'apparition** | aire recentrée sur la moyenne des sites (même largeur et hauteur) ; 80 piles × 8 galettes inchangées | le monde déplace les agents (mares, relief) ; la réserve doit suivre | `InitialGroundResourceGenerator.Generate` : ne pas passer `spawnSites` |
| D | **Manger ce qu'on porte est un fait certain** | — (`AtFoodSource` vrai si l'inventaire porte de la nourriture) | `Eat` n'avait aucune confiance épistémique hors gisement et perdait toujours contre `SeekFood` : sac plein, l'agent réclamait encore à manger sur des piles qu'il ne pouvait plus prendre | `Knowledge.Build.cs` : retirer le test d'inventaire (3 lignes) |

Aucune règle de comportement n'a été ajoutée pour l'arbitrage faim/soif. Aucun test n'a été supprimé
ni affaibli ; aucune section n'est désactivée. D sort de la demande stricte, mais c'est la cause
mesurée du plus gros blocage : sans D, le run consomme ses 2 000 ticks à buter sur
`capacity_reached` (918 refus) et ne peut rien apprendre sur l'eau.

---

## 2. Mesures

### 2.1 Graine 7, deux passes identiques

Empreinte couplée : **`204c572236adbe09`** (passe `rev80e`) et **`204c572236adbe09`** (passe
`rev80k`) — identiques, mêmes compteurs.

| Grandeur | REV-79 (`rev79d`) | REV-80 graine 7 (`rev80k`) |
| :-- | --: | --: |
| Consommations (`item_consumed`) | 30 | **102** |
| Décisions `Drink` | 0 | **0** |
| Décisions `Eat` | 414 | 948 |
| Consommations par tranche de 250 ticks | — | 28, 34, 18, 10, 5, 4, 3, 0 |
| Soif minimale après t = 250 | 100 | **100** |
| Faim minimale (pire agent) | 100 | 29 |
| `source_not_found` | 76 | 30 (refus durables 17) |
| `path_interrupted` | 10 | 7 |
| `action_already_active` | 12 | 2 |
| `capacity_reached` | — | **0** (918 avant D) |
| `path_budget_exceeded` | — | 48 |
| Décisions `SeekWater` / `SeekFood` | 2 279 / 17 292 | 5 649 / 4 434 |
| Gisements buvables | 262 | 262 |

Par agent (graine 7, convention SYNE : 0 = besoin satisfait, 100 = critique) :

| Agent | Faim max | Soif max | Premier tick faim = 100 | Premier tick soif = 100 |
| :-- | --: | --: | --: | --: |
| 1 | 100 | 100 | 200 | 143 |
| 2 | 100 | 100 | 380 | 143 |
| 3 | 100 | 100 | 320 | 143 |
| 4 | 100 | 100 | 920 | 143 |
| 5 | 100 | 100 | 1 160 | 143 |
| 6 | 100 | 100 | 680 | 143 |
| 7 | 100 | 100 | 1 760 | 143 |
| 8 | 100 | 100 | 680 | 143 |
| 9 | 100 | 100 | 680 | 143 |
| 10 | 100 | 100 | 680 | 143 |
| 11 | 100 | 100 | 380 | 143 |
| 12 | 100 | 100 | 680 | 143 |

La faim redescend (minimum 29) : des agents mangent. La soif ne redescend **jamais**.

### 2.2 Graines 11 et 23

| | Graine 7 (`rev80k`) | Graine 11 (`rev80l`) | Graine 23 (`rev80m`) |
| :-- | :-- | :-- | :-- |
| Empreinte couplée | `204c572236adbe09` | `da41dcc2d81f8c0b` | `728069441fe57287` |
| Décisions `Drink` | **0** | **1 077** | **841** |
| Consommations | 102 | 172 | 223 |
| Soif minimale par tranche (250 → 1 750) | 100, 100, 100, 100, 100, 100, 100 | 20,1 / 34,5 / 41,5 / 49,8 / 35,2 / 42,1 / 41,5 | 30,2 / 38,2 / 31,2 / 43,1 / 31,5 / 36,3 / 60,1 |
| Soif critique (100) tenue ? | oui, jusqu'à la fin | non, elle redescend | non, elle redescend |
| `source_not_found` | 30 | 54 | 62 |
| `path_interrupted` | 7 | 3 | — |
| `action_already_active` | 2 | — | 3 |
| `capacity_reached` | 0 | 98 | 832 |
| Gisements buvables | 262 | 342 | 1 054 |
| Décisions `SeekWater` / `SeekFood` | 5 649 / 4 434 | 4 562 / 9 618 | 6 316 / 9 031 |

Sur les graines 11 et 23, la soif monte à 100 (comme sur 7, dès le tick 143 pour la plupart des
agents), puis **redescend** : 30 points par `Drink`, et 841 à 1 077 décisions `Drink` l'expliquent.
La soif n'est donc pas seulement « moins haute » : elle est **tenue**, avec des creux à 20–60.

Ce n'est pas un coup de chance : les trois graines ont été lancées avec le même binaire et le même
pack ; la seule variable est le monde.

---

## 3. Cause mesurée de l'échec sur la graine 7

**Aucune croyance d'eau n'existe, à aucun tick, pour aucun agent.** Vérifié en parcourant les
12 × 2 000 instantanés du run `rev80k` : zéro sujet `node-resource-water-*`.

La chaîne se coupe donc **avant** la délibération :

1. sans croyance d'eau, `AtWaterSource` est faux à chaque tick → `Drink` n'a pas de cible → 0 décision ;
2. `SeekWater` ne peut pas viser un gisement : il ne lui reste que le balayage de région ;
3. le balayage tourne (5 649 décisions), mais un déplacement ne crée pas une croyance — seule une
   **observation** d'un bloc buvable la crée ;
4. la soif monte de 0,7 point par tick : à 143 ticks les douze agents sont à 100, et rien ne les en
   fait redescendre.

Le journal annonce `1 134 gisement(s) dont 262 buvable(s)` pour la graine 7, contre **342** (graine
11) et **1 054** (graine 23). Le même code, sur les mêmes 2 000 ticks, produit 0 boisson là où le
monde expose 262 sources et 841 à 1 077 boissons là où il en expose 342 à 1 054.

Hypothèse la plus probable, à vérifier au prochain tour (elle n'est pas prouvée ici) : sur la graine
7, les rives proches du départ descendent de **plus d'un niveau**, alors que `PrismResourceSites`
exige `|feetZ − block.Z| ≤ 1` pour retenir une case d'approche ; et les mares de ce monde ne
fournissent aucune case d'approche. La graine 7 est donc le monde où l'eau existe et n'est **pas
atteignable au sens du contrat** : 262 sources, toutes de rive haute.

Deux vérifications à faire, dans cet ordre :

1. compter les gisements buvables à moins de 40 blocs du départ, par graine ; si la graine 7 n'en a
   aucun, la cause est l'exposition, pas la cognition ;
2. si des gisements existent à portée, vérifier que le bloc perçu est bien la clé de `_byBlock`
   (égalité stricte X, Y, Z avec le bloc source dans `TryDescribe`).

---

## 4. Ce que la formule ne peut pas faire (défaut de capacité, pas de règle)

- **Manger ce qu'on porte n'était pas représenté.** `Eat` n'obtenait sa confiance épistémique que sur
  la case d'un gisement (`AtFoodSource`). Sac plein, faim à 96, l'agent préférait `SeekFood`
  (confiance 0,78) et se cassait les dents 918 fois sur `capacity_reached`. Corrigé par D : la
  formule peut maintenant préférer manger, parce que le fait est **certain** et non cru. Effet mesuré
  sur les trois graines : `capacity_reached` 918 → 0 sur la graine 7, faim minimale 29.
- **La recherche d'eau ne peut pas gagner contre une source connue de nourriture.** À besoin égal
  (60 × 0,6 = 36 de bénéfice pour les deux), `SeekFood` dispose d'une cible crue (confiance 0,7 à
  0,8 → facteur ≈ 1,7) et `SeekWater` d'une croyance neutre (facteur 1). Ce n'est pas un défaut de la
  formule : c'est la conséquence honnête d'un agent qui ne sait pas où est l'eau. Le corriger par une
  priorité de la soif serait la règle de comportement interdite. Sur les graines 11 et 23, dès que
  la croyance d'eau existe, `Drink` gagne 841 à 1 077 fois sans qu'aucune règle ne le prescrive.

---

## 5. Ce qui reste ouvert

- **L'exposition de l'eau, graine 7** (§3). C'est le seul verrou entre l'état actuel et une soif
  tenue sur la graine de référence. Il est localisé : `PrismResourceSites` (règle d'adjacence de la
  rive) ou la génération des mares, pas la cognition.
- `SeekWater` reste en deçà de `SeekFood` en nombre de décisions sur la graine 7 (5 649 contre
  4 434 au total, mais 0 aboutissement) : normal tant qu'aucune eau n'est crue.
- `capacity_reached` réapparaît sur la graine 23 (832) : la quantité demandée par une acquisition
  dépasse encore la place libre (le compteur de place libre lit le nombre de types portés, pas la
  quantité). Non corrigé, non masqué.
- 4 871 à 9 304 commandes « non réémises » : beaucoup de tenues d'intention (holdover) qui ne
  produisent pas d'ordre. À examiner quand `Drink` sera tenu sur toutes les graines.

---

## 6. Réversibilité

- A et A′ : deux fonctions (`TryKnownWaterRegion`, `SearchDestination`) et un champ de `MindState`.
  `SearchedPoints` n'est pas persisté : le retirer ne casse aucun format.
- B : une condition retirée (`onApproachCell`) dans `Simulation.Console/Program.cs`. La remettre
  restaure REV-43.
- C : `spawnSites` est un paramètre optionnel ; ne pas le passer restaure le placement absolu.
  `world.ponds` reste la clé qui fait exister les mares.
- D : trois lignes dans `Knowledge.Build.cs` ; les retirer restaure exactement le comportement REV-79.
- `engineVersion` 0.24.0 → **0.25.0** : le comportement change (A, A′, B, D) et C change le monde du
  pack. `stateChecksum` et `--disable salience` inchangés.

---

## 7. Vérifications

| Vérification | Résultat |
| :-- | :-- |
| `dotnet build syne/Syne.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet build prism/Prism.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet test syne/Syne.sln -c Release` | 633 + 247 tests, 0 échec |
| `dotnet test prism/Prism.sln -c Release` | 25 + 9 + 273 + 104 + 66 + 24 tests, 0 échec |
| `python scripts/release/check_versions.py` | sortie 0 |
| `python scripts/check_docs.py` | sortie 0 |

Empreintes dorées ré-épinglées après C (les bots croisent d'autres piles ; causes et anciennes
valeurs citées dans les tests) : `DeterministicCampaignTests` (9 valeurs), `R1CampaignTests`
(`9caa1ae9ceb79bb8`, ancienne `666dc12481831f5d`). `WorldV2FingerprintTests` **inchangé** : les piles
de départ ne sont pas dans le `WorldHash`.

## 8. Fichiers touchés

- `syne/Simulation.Core/Cognition/MindState.cs` — `SearchedPoints`, `SearchedPoint`.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Desires.cs` — balayage de région, point atteint.
- `syne/Simulation.Core/Cognition/Knowledge.Build.cs` — D (fait certain).
- `syne/Simulation.Console/Program.cs` — B (discrédit systématique).
- `prism/Prism.Core/World/InitialGroundResourceGenerator.cs`, `WorldGenerator.cs` — C.
- `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs`, `R1CampaignTests.cs` — empreintes.
- Documentation : `docs/syne/COGNITIVE_ARCHITECTURE.md`, `docs/syne/CHANGELOG.md`,
  `docs/prism/WORLD_GENERATION.md`, `docs/prism/CONTENT_SPEC.md`, `docs/prism/CHANGELOG.md`,
  `docs/syne/API_CONTRACTS.md` ; versions : `syne/Directory.Build.props`, `syne/component.json`,
  `syne/Simulation.Core/Observability/ObservabilityContract.cs`.
