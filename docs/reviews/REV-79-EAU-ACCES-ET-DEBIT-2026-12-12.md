# REV-79 — Accès à l'eau et débit d'acquisition

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Version moteur** : `0.24.0`
**Objet** : REV-78 avait trouvé la chaîne de l'eau (publication, perception, connaissance)
et laissé la survie non tenue : soif 100 pour les douze agents dès t=143 sans aucune
décision `Drink`, faim 100 pour onze agents. Ce lot devait ouvrir l'accès par la
connaissance de région puis par le monde, corriger le débit d'acquisition comme un
cycle de vie, et prouver le tout par un run couplé.

**Verdict : les deux corrections sont en place et mesurables, la survie n'est pas tenue.**
Aucune décision `Drink` sur 2 000 ticks malgré 262 sources buvables et un masque de
région décodé, et le débit de nourriture **régresse** (76 → 30 consommations, arrêt au
tick ~1 000). Le §7 donne la cause mesurée de chaque échec ; rien n'est lissé.

---

## 1. La soif d'abord : est-ce une loi voulue, et que borne-t-elle ?

Deux lois du monde, dans le code, pas des réglages :

| Loi | Valeur | Fichier |
| :-- | :-- | :-- |
| Montée de la soif | **0,7 point/tick** | `syne/Simulation.Core/Configuration/NeedsSettings.cs` |
| Récupération d'un `Drink` | **30 points** | `syne/Simulation.Core/Configuration/ActionCatalogSettings.cs` (`drink`), appliquée en couplé par `CognitionPipeline.ApplyExternalConsumption` |

Conséquences arithmétiques, sans marge :

- 100 points de soif en **143 ticks** — c'est exactement le tick observé (t=143).
- 30 points par boisson → il faut boire toutes les **43 ticks** (30 / 0,7).
- Un pas coûte 1 tick en cardinal (`agent.moveBudgetPerTick: 1000`, `movement.pathSpeedupPermille: 2000`
  sur un chemin) : le trajet **utile** est donc borné à une vingtaine de cellules, aller simple.

Avant ce lot, la génération garantissait seulement l'eau à **120 blocs** d'un site
d'apparition (`SpawnSiteSelector.MaximumResourceDistance`), et l'eau publiée était la mer
(**201** blocs buvables exposés, tous au bord). Une carte où l'eau n'existe qu'au bord rend
donc la survie **impossible**, quel que soit l'algorithme de décision : il faudrait environ
six fois plus de ticks entre deux boissons que le trajet n'en coûte. C'est un constat de
monde, pas un défaut de décision, et il est écrit ici plutôt que contourné.

## 2. La connaissance de région : le masque devient lisible

Le masque n'était pas seulement stocké sans être lu : la règle qui le décode n'était pas
publiée. Elle l'est maintenant.

- **Contrat PRISM** : `Prism.Core.Perception.RegionTagMask` (`BitFor`, `RegistryIdOf`,
  `MaskOf`). Le bit d'un tag est son **identifiant de registre**, c'est-à-dire l'index de son
  nom après tri ordinal (`StableIdRegistry`). `PerceptionRuleRuntimeCompiler` l'utilise ; la
  règle est testée (`RegionTagMaskContractTests`) et documentée (`AGENT_INTERFACE.md` §5.3).
  Pack minimal : les tags triés sont `container` (0), `crop` (1), `drinkable` (2) → masque
  **`0b100`**.
- **SYNE** : `PrismContentMaterials.LoadDrinkableTagMask` lit `tags.json` avec la même règle,
  `LoadWorldRegionSize` lit `world.regionSize` (16) et `SpatialMemorySettings` porte
  `WaterTagMask` + `RegionSizeCells`. Le journal du run le confirme :
  `SYNE — région : tag buvable = masque 0x4, région de 16 blocs, acquisition de 12 objet(s)`.
- **Décision** : `CognitionPipeline.Desires.TryKnownWaterRegion` rend la destination. Une
  recherche d'eau vise le **chunk cru le plus proche** qui porte le bit (à confiance égale,
  le plus sûr, puis l'ordre canonique des coordonnées), et non plus une direction tirée au
  hasard. Le chunk où l'agent se tient est écarté : s'il le porte, l'agent est *dans* la
  région et la balaie sur place (pas local de 8 blocs) au lieu d'en sortir.

## 3. Le monde : des mares là où les agents vivent

`prism/content/minimal/params.json` déclare :

```json
"ponds": { "spacingRegions": 2, "radius": 2 }
```

`PondGenerator` (nouveau, `prism/Prism.Core/World/PondGenerator.cs`) pose une mare au centre
de chaque région dont les deux indices sont multiples de 2 (une tous les 32 blocs, donc une à
moins de 23 blocs de tout point), et seulement si le disque entier est **plaine ou forêt** et
sec — ni falaise, ni plage, ni mare existante. Le bassin est creusé de deux blocs et rempli
d'eau **en surcharge** jusqu'au niveau du sol ; chaque cellule prend la zone `Shore`, donc les
sites d'apparition et les arbres l'évitent.

Deux faits mesurés pendant la mise au point, tous deux corrigés :

1. Une mare posée en **colonne de surface** (`SurfaceColumn` en eau) ne produisait **aucun
   gisement** : SYNE lit les sources dans les surcharges de l'instantané, comme pour la mer.
   Mesure : 201 buvables, ceux de la mer. La version en surcharge en produit 262.
2. Le monde change de graine d'apparition : les agents apparaissent désormais à **(105, 70, 35)**
   au lieu de (246, 150). C'est la conséquence directe des mares sur la sélection des sites, et
   c'est aussi ce qui déplace les piles de galettes (§7.2).

Vérification indépendante du monde (`PondBlocksPlaced`, contenu minimal, graines de référence) :

| Graine | Blocs d'eau de mare | Colonnes d'eau | `WorldHash` |
| :-- | --: | --: | :-- |
| 12 345 | 1 222 | 2 514 | 9 821 255 460 518 593 637 |
| 424 242 | 1 170 | 7 988 | 12 513 332 674 605 027 051 |
| 999 | 1 352 | 6 647 | 6 452 583 147 341 294 330 |
| 7 (run) | 1 482 | 2 675 | 12 684 829 798 039 157 855 |

Distance du site d'apparition à l'eau la plus proche, graine 7 : **10,6 blocs** (contre 17-120
avant, eau du bord seulement).

## 4. Le débit d'acquisition : le cycle de vie, pas la fenêtre

Ce qui bloquait réellement, mesuré sur REV-78 : **10 043 commandes « non réémises »**, et
**76 repas** là où il en faudrait ≈ 400.

Le dédoublonnage `(agent, kind)` comparait la charge utile et laissait 30 ticks
(`PrismCommandRefreshTicks`) avant de réémettre. C'était une **durée qui tenait lieu de cycle
de vie**. Le cycle corrigé :

1. **une seule acquisition en vol** par agent (inchangé : la réémettre pendant ce temps est
   refusée `action_already_active`) ;
2. **l'issue est un fait publié par l'hôte** : `action_failed`, ou `action_completed` dont
   `result.completed` vaut `true`. L'accusé de réception (`result.started`) **n'est pas** une
   fin — le prendre pour une fin relançait l'acquisition dans la même foulée (mesuré : 465
   `action_already_active`) ;
3. à la fin, l'empreinte de dédoublonnage `(agent, "ObtenirObjet")` est **effacée** : la
   commande est dépensée, la reprise sur la même pile est immédiate. La répétition est bornée
   par la fin de la macro et par la mémoire de refus, plus par une durée ;
4. **deux désirs, deux quantités** : `SecureFood` remplit la réserve (capacité de portage du
   pack, 12) ; `SeekFood` veut manger maintenant (1 objet). Demander douze objets à une faim
   faisait durer la macro des dizaines de ticks et la faisait interrompre (mesuré : 31 repas
   contre 76 avec un objet).

## 5. Preuve — run couplé réel

Graine 7, 2 000 ticks, pile complète, aucun drapeau. Deux runs identiques : `rev79d` et
`rev79e`.

- `syne_exit=0`, empreinte couplée **`14d25e8931002ac4`** sur les deux.
- 23 928 décisions dont 23 876 ciblées ; **765 commandes** ; 1 180 `action_started` ;
  425 `action_completed` ; 85 étapes de macro ; **30 `item_consumed`** (tous `source=item`).

### Consommation par tranche de 200 ticks

| Ticks | 0-199 | 200-399 | 400-599 | 600-799 | 800-999 | 1000-1199 | 1200-1399 | 1400-1599 | 1600-1799 | 1800-1999 |
| :-- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |
| `item_consumed` | 5 | 9 | 7 | 6 | 3 | 0 | 0 | 0 | 0 | 0 |

**Aucune consommation d'eau.** Décisions `Drink` : **0** sur les deux runs.

### Faim et soif par tranche (min et max sur les 12 agents)

| Ticks | faim min | faim max | soif min | soif max |
| :-- | --: | --: | --: | --: |
| 0-199 | 0 | 99,5 | 0 | 100 |
| 200-399 | 45 | 100 | 100 | 100 |
| 400-599 | 44,5 | 100 | 100 | 100 |
| 600-799 | 40 | 100 | 100 | 100 |
| 800-999 | 49,5 | 100 | 100 | 100 |
| 1000-1199 | 100 | 100 | 100 | 100 |
| 1200-1399 | 100 | 100 | 100 | 100 |
| 1400-1599 | 100 | 100 | 100 | 100 |
| 1600-1799 | 100 | 100 | 100 | 100 |
| 1800-1999 | 100 | 100 | 100 | 100 |

Détail par agent (ticks passés à 100 sur 1 800 ticks lus) — **aucun agent ne survit** :

| Agent | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| :-- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |
| Faim 100 | 1800 | 1800 | 1800 | 1800 | 1500 | 1080 | 1800 | 1620 | 1320 | 1800 | 1800 | 1680 |
| Soif 100 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 | 1857 |

Premier tick à faim 100 : t=200 pour sept agents, 260 à 380 pour les cinq autres. Premier
tick à soif 100 : **t=143** pour les douze.

### Compteurs d'échec et d'action

| Événement PRISM (2 000 ticks) | REV-78 | REV-79 |
| :-- | --: | --: |
| `item_consumed` | 76 | **30** |
| commandes émises | 913 | 765 |
| `action_started` / `action_completed` | 1 212 / 812 | 1 180 / 425 |
| `action_already_active` | 20 | 2 |
| `source_not_found` | 51 | 76 |
| `superseded` | 23 | 14 |
| `path_interrupted` | 7 | 3 |
| `path_budget_exceeded` | 5 | 5 |
| `path_not_found` | 6 | 6 |
| commandes « non réémises » | 10 043 | 16 999 |
| décisions `Drink` | 0 | **0** |
| `Trade` | 0 | **0** |

Aucun test supprimé, aucune valeur attendue affaiblie, aucune section désactivée.

## 6. Déterminisme

| Mesure | Avant | Après |
| :-- | :-- | :-- |
| Empreinte couplée (2 runs identiques) | `13cdc996004f4510` | `14d25e8931002ac4` ×2 |
| `stateChecksum` CLI | `0x9b1846106418c88b` | `0x9b1846106418c88b` (inchangé) |
| `--disable salience` | `0x76d81287deaade07` | `0x76d81287deaade07` (inchangé) |
| Empreinte de perception (scénario local) | `0x67b8fcc909665b19` | `0x67b8fcc909665b19` (inchangé) |
| Contenu minimal (`contentHash`) | `2E117BAC…DFB7C` | `4C73929B…99DDB6` |

Le `stateChecksum`, l'ablation `salience` et l'empreinte de perception ne bougent pas : le
scénario local ne lit ni le masque de région ni les mares. `engineVersion` 0.23.0 → **0.24.0**
(MINOR). Les empreintes dorées de PRISM sont ré-épinglées (3 empreintes de monde, 9 empreintes
de campagne réduite, 1 campagne R1) : le contenu et le monde changent par construction, valeurs
re-mesurées et causes citées dans les tests.

## 7. Ce qui échoue, et pourquoi — mesuré, pas supposé

### 7.1 Aucune décision `Drink` alors que 262 sources existent

`SeekWater` est bien choisi (**2 279** décisions) et le masque est actif (`0x4`). Mais la
chaîne région → croyance → `Drink` ne se referme pas : **aucune croyance d'eau n'est créée**,
donc `AtWaterSource` n'est jamais vrai et `Drink` n'est jamais candidat. Les deux maillons
possibles, à trancher au prochain lot :

- la destination de région vise le **centre** du chunk ; une mare de rayon 2 occupe 5 × 5
  cellules dans un chunk de 16 × 16, donc arriver au centre ne garantit pas d'être à moins de
  16 blocs d'eau visible — il faut balayer la région, ce que le pas local fait, mais rien ne
  prouve aujourd'hui que le balayage va au bon endroit (aucune trace de position par
  décision de recherche) ;
- `SeekWater` perd la plupart des délibérations face à `SeekFood` (17 292 décisions), qui ne
  produit qu'un repas par acquisition réussie.

### 7.2 Le débit de nourriture régresse (76 → 30) et s'arrête au tick ~1 000

`source_not_found` passe de 51 à 76 : la macro `ObtenirObjet` est lancée vers une pile crue
que l'agent ne perçoit pas à l'arrivée. `discard` de la croyance n'a lieu que si l'agent est
**sur** la case d'approche (règle REV-77, conservée), donc une pile vidée par un autre agent
reste une cible et se fait refuser en boucle. Les « non réémises » montent à 16 999 : la
même charge utile est réémise puis dédoublonnée sans fin.

Cause aggravante, mesurable : les mares ont déplacé les **sites d'apparition** (246, 150) →
(105, 70) et changé la zone de pose des 80 piles de galettes. Sur cette graine, les agents
apparaissent plus loin de la réserve et n'en atteignent qu'une partie avant t=1 000.

### 7.3 Ce que le lot ne fait pas

- Il ne baisse pas la montée de la soif et ne relève pas la récupération d'un `Drink` : ce
  sont des lois du monde, et le §1 montre que le problème est la distance, pas la valeur.
- Il ne force pas `Trade` : zéro décision, zéro offre dans le flux de lecture.

## 8. Ce qui reste à décider

1. **La recherche d'eau doit produire une croyance.** Il manque une trace de la position de
   l'agent à chaque point de recherche atteint, et un balayage explicite de la région crue
   (visiter les cellules du chunk) au lieu d'un point au centre. Sans cela, la connaissance
   de région reste une intention qui ne se convertit pas.
2. **Le débit de nourriture** : le cycle de vie est corrigé, mais `source_not_found` sur pile
   vidée n'est pas traité. La règle honnête est la même que REV-77 — retirer la croyance quand
   l'agent est sur la case d'approche — et elle ne s'applique pas quand la macro refuse avant
   d'y arriver. À trancher : refuser **avant** le déplacement (l'hôte ne perçoit rien) doit-il
   retirer la croyance aussi ?
3. **Le monde** : les mares déplacent les sites d'apparition et la réserve de galettes.
   Faut-il poser les piles **après** la sélection des sites (elles sont aujourd'hui générées
   dans le monde entier, indépendamment des agents) ?

## 9. Réversible

- `world.ponds` (`spacingRegions`, `radius`), absent = pas de mare, packs existants inchangés.
- La portée d'un pas de recherche (8 blocs) et la règle « le chunk où je suis, je le balaie ».
- Les deux quantités d'acquisition (`SeekFood` 1, `SecureFood` = capacité de portage).
- Le bit du tag buvable est lu au contenu ; sans pack, `WaterTagMask = 0` et la recherche
  redevient aveugle, comme avant.

## 10. Fichiers touchés

- `prism/Prism.Core/World/PondGenerator.cs` (nouveau), `WorldGenerator.cs`,
  `prism/Prism.Content/WorldGenerationConfigCompiler.cs`, `ContentPackCompiler.cs`,
  `PerceptionRuleRuntimeCompiler.cs`, `prism/Prism.Core/Perception/RegionTagMask.cs` (nouveau),
  `prism/content/minimal/params.json`.
- `prism/Prism.Core.Tests/PondGeneratorTests.cs` (nouveau),
  `prism/Prism.Content.Tests/RegionTagMaskContractTests.cs` (nouveau),
  `WorldV2FingerprintTests.cs`, `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs`,
  `R1CampaignTests.cs` — empreintes ré-épinglées avec cause.
- `syne/Simulation.Core/Configuration/SpatialMemorySettings.cs`,
  `syne/Simulation.Core/Cognition/CognitionPipeline.Desires.cs`,
  `syne/Simulation.Console/Integration/PrismContentMaterials.cs`,
  `PrismDecisionCommandMapper.cs`, `syne/Simulation.Console/Program.cs`.
- Docs : `docs/prism/AGENT_INTERFACE.md` §5.3/§5.4, `CONTENT_SPEC.md` §5.1,
  `docs/syne/COGNITIVE_ARCHITECTURE.md` §3.1/§4/§5, `API_CONTRACTS.md`, les deux CHANGELOGs.

## 11. Vérifications

| Vérification | Résultat |
| :-- | :-- |
| Build SYNE / PRISM | 0 avertissement, 0 erreur |
| Tests SYNE | 880 réussis (633 `Core` + 247 `Console`), 0 échec |
| Tests PRISM | 600 réussis (25 + 9 + 273 + 104 + 66 + 24 + 99), 0 échec |
| `scripts/release/check_versions.py` | sortie 0 |
| `scripts/check_docs.py` | sortie 0 |
| Run couplé 2 000 ticks ×2 | 2 000/2 000, empreinte identique |
