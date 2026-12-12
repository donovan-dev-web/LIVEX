# REV-81 — Graine 7 et comptage du portage

**Date** : 12–13 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents,
graines 7 (deux passes identiques), 11 et 23 · **Verdict** : **la soif n'est pas tenue sur les trois
graines.** Elle est tenue sur 11 et 23 de bout en bout ; sur la graine 7 elle est tenue de t ≈ 143 à
t ≈ 1 000, puis perdue (soif minimale 100 sur les trois dernières tranches) parce que les agents se
figent, pas parce que l'eau manque.

On ne passe pas à `Trade`. Aucune conclusion n'est masquée : §5 donne la cause mesurée de la perte
sur la graine 7, et ce qui reste à ouvrir.

---

## 1. Vérification 1 — l'hypothèse de REV-80 est confirmée, le monde était en défaut

Instrumentation temporaire (retirée depuis) dans `BuildResourceSites`, graine 7 :

```
DIAG eau : blocs=4957 voisinPraticable=1320 |dz|<=1=713 sansVoisin=3637
           histogramme=0:61,1:652,2:395,3:5,31:85,32:80,33:37,34:5
```

Lecture : 4 957 blocs d'eau, 1 320 ont un voisin praticable, **713 sont à ±1 niveau** d'un voisin —
donc 713 devraient être des gisements buvables. Le journal n'en annonçait que **262**.

Cause : `PrismResourceSites.Build` parcourt les blocs dans l'ordre (Y, X, Z) et **réclamait la
colonne avant de savoir si le bloc aboutit**. Une colonne d'eau porte plusieurs blocs, et le premier
dans cet ordre est le plus **profond** : `|feetZ − block.Z| ≈ 32` (les 207 blocs de l'histogramme
31–34), aucune case d'approche, colonne brûlée. La surface — seule buvable depuis la rive — ne
pouvait plus revendiquer sa propre colonne.

C'est bien le monde qui était en défaut, pas l'agent : une ressource déclarée buvable par le pack
n'était pas publiée. Correction du côté de la publication, sans tolérance de pente nouvelle :

- une colonne n'est réclamée que par le **premier bloc qui aboutit** à une case d'approche
  (`PrismResourceSites.Build`) ;
- un bloc sous 30 niveaux de berge reste hors d'atteinte : la règle d'adjacence ±1 n'a pas changé.

**Effet mesuré** : gisements buvables graine 7 **262 → 652** (total 1 134 → 1 696). Aucune autre
règle de la construction des gisements n'a bougé (bois inchangé à 701 ; le minéral passe de 171 à
343 par la même cause, une colonne de minerai présentant aussi son bloc le plus profond d'abord).

Test de non-régression : `PrismResourceSitesTests.Build_ClaimsAWaterColumnForItsReachableBlockEvenWhenDeeperBlocksComeFirst`.

**Conséquence sur le run** : la graine 7 passe de **0 à 967 décisions `Drink`** (1 146 dans le
compte du write-back) et la soif redescend de 100 à **20,6** au lieu de rester à 100.

## 2. Vérification 2 — la place libre se compte en objets

`AgentInventory.FreeSpace(itemTypeId, maxStackSize)` est désormais **la seule définition** de la
place libre : place restante des piles du même objet + emplacements vides × `maxStack`, en objets.
`CanAdd` l'appelle ; `TakeGroundItem` prélève `min(demande, place libre, pile)` :

- avant : `ObtenirObjet` demandait la quantité nominale (12 objets) ; si 12 ne rentraient pas, **tout**
  était refusé — 832 `capacity_reached` sur la graine 23 ;
- après : la prise se borne à ce qui rentre et publie la quantité réellement prise
  (`quantityAcquired`) ; `capacity_reached` ne reste que pour une place libre nulle.

**Effet mesuré** : `capacity_reached` **832 → 0** (graine 23), **98 → 0** (graine 11), 0 sur la
graine 7. Aucune consommation perdue (elles montent, §3) et aucun dépassement d'inventaire : le
contrôle `not_adjacent`/`item_missing` et la vérification `TryAddStacks` restent en place, et le
checkpoint d'inventaire refuse toujours un état incohérent.

## 3. Mesures — 2 000 ticks, 12 agents

| | Graine 7 | Graine 11 | Graine 23 |
| :-- | :-- | :-- | :-- |
| Empreinte couplée | `d3fc4baf0cc94177` (×2) | `88eebf6ebe87abf7` | `dba0cc93a22e1bd5` |
| Gisements buvables | 262 → **652** | 342 → **768** | 1 054 → **1 377** |
| Décisions `Drink` | 0 → **967** | 1 077 → **3 339** | 841 → **1 526** |
| Consommations (`item_consumed`) | 102 → 165 | 172 → **316** | 223 → **273** |
| `capacity_reached` | 0 | 98 → **0** | 832 → **0** |
| `source_not_found` | 30 → 39 | 54 | 62 → 43 |
| `not_adjacent` | — | 24 → 83 | 19 → 39 |
| `path_budget_exceeded` | 48 → 130 | 73 | 124 → 225 |

### Débits par tranche de 250 ticks (décisions `Drink` / consommations)

| Tranche | Graine 7 (`Drink` / consom.) | Graine 11 (`Drink` / consom.) | Graine 23 (`Drink` / consom.) |
| :-- | :-- | :-- | :-- |
| 0–249 | 248 / 62 | 602 / 44 | 167 / 48 |
| 250–499 | 372 / 59 | 719 / 46 | 399 / 66 |
| 500–749 | 286 / 35 | 574 / 48 | 370 / 68 |
| 750–999 | 60 / 8 | 340 / 53 | 266 / 44 |
| 1 000–1 249 | 1 / 1 | 341 / 43 | 149 / 24 |
| 1 250–1 499 | 0 / 0 | 397 / 43 | 94 / 10 |
| 1 500–1 749 | 0 / 0 | 326 / 32 | 74 / 11 |
| 1 750–1 999 | 0 / 0 | 40 / 7 | 7 / 2 |

### Soif et faim minimales par tranche (0 = satisfait, 100 = critique)

| Tranche | Graine 7 faim / soif | Graine 11 faim / soif | Graine 23 faim / soif |
| :-- | :-- | :-- | :-- |
| 0–249 | 20 / **20,6** | 20 / 20,2 | 20 / 20,2 |
| 250–499 | 20 / **35,5** | 26,5 / 33,4 | 20 / 20,0 |
| 500–749 | 33 / **50,1** | 27 / 20,6 | 23,5 / 21,5 |
| 750–999 | 80 / **52,3** | 20 / 20,0 | 22 / 24,3 |
| 1 000–1 249 | 100 / **100** | 20 / 20,0 | 37,5 / 36,0 |
| 1 250–1 499 | 100 / **100** | 23,5 / 26,0 | 42,5 / 36,2 |
| 1 500–1 749 | 100 / **100** | 32 / 30,2 | 94,5 / 35,8 |
| 1 750–1 999 | 100 / **100** | — | — |

Graine 7 : la soif redescend de 100 à 20,6 puis remonte et sature à 100 à partir de t ≈ 1 150 ; les
décisions `Drink` s'arrêtent à la tranche 1 000–1 249 (1 décision) et la faim sature aussi.

## 4. Ce qui est acquis

- Une source buvable déclarée par le pack est **publiée** dès qu'un bloc de sa colonne est atteignable
  depuis une case praticable : la graine 7 boit (967 décisions `Drink`, 0 avant), et ses agents
  ramènent leur soif à 20,6.
- Les graines 11 et 23 **ne régressent pas** : `Drink` ×3,1 et ×1,8, consommations ×1,8 et ×1,2,
  soif tenue de bout en bout (minima 20 à 36), `capacity_reached` à zéro.
- Le comptage de la place libre est unique et en objets ; la quantité publiée est la quantité prise.

## 5. Ce qui reste ouvert

**Graine 7, seconde moitié : ce n'est pas un problème d'eau.** Trois mesures concordent.

1. **Les croyances d'eau ne disparaissent pas** : on en trouve dans les 250 instantanés de chaque
   tranche, jusqu'à la fin (48 750 occurrences par tranche à partir de t = 1 000). La publication
   fonctionne de bout en bout.
2. **Les décisions se figent** à partir de t ≈ 1 000. Par tranche de 250 ticks, à partir de
   t = 1 000, exactement : 1 250 `SeekFood`, 1 250 `Socialize`, 500 `SeekWater` — et **aucune**
   décision `Eat`, `Drink`, `Produce`, `Idle`, `Take`, `Rest`. Le motif est strictement répété.
3. **Aucune commande n'est exécutée** : 0 consommation par tranche à partir de t = 1 000, et
   876 commandes émises en tout pour 23 928 décisions.

La signature (`action_started` 980 mais `macro_step_completed` 49, puis plus rien) dit ce qui se
passe : des **macros restent en vol** et ne rendent jamais la main. L'agent continue de délibérer
chaque tick (les décisions sont enregistrées) mais le pont ne peut plus émettre, une macro étant déjà
en cours ; la faim et la soif saturent ensemble, sans lien avec l'eau.

À vérifier au prochain tour, dans cet ordre :

1. compter, par agent, les macros ouvertes et l'âge de la plus ancienne (issue `action_completed`
   avec `result.completed == true` jamais reçue) ;
2. identifier l'étape qui ne progresse pas (`macro_step_completed` 49 contre 980 `action_started`) :
   marche interrompue, source non atteinte, ou pas suivant jamais planifié.
3. seulement ensuite rouvrir la question de l'eau sur la graine 7 : à t < 1 000, elle est tenue
   (soif 20,6 à 52,3, 967 décisions `Drink`).

**`not_adjacent`** monte avec le nombre de boissons (83 sur la graine 11, 39 sur la 23) : l'agent
vise un bloc buvable qu'il ne peut pas atteindre depuis sa case. C'est un refus honnête, mais il
coûte une croyance (`source_not_found` vaut 54 sur la graine 11). À mesurer séparément.

## 6. Réversibilité

- Publication des gisements : la réclamation de colonne est passée de « avant le test d'approche » à
  « après ». Remettre `claimedColumns.Add` dans le `if` initial restaure 262 gisements buvables.
- Portage : `TakeGroundItem` borné + `FreeSpace` (nouvelle méthode, `CanAdd` l'appelle). Revenir à
  `CanAdd(quantity)` et au refus en bloc restaure les 832 `capacity_reached`.
- `engineVersion` 0.25.0 → **0.26.0** : le comportement change (publication des sites, quantité
  prélevée). `stateChecksum` et `--disable salience` inchangés.

## 7. Vérifications

| Vérification | Résultat |
| :-- | :-- |
| `dotnet build syne/Syne.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet build prism/Prism.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet test syne/Syne.sln -c Release` | 633 + 248 tests, 0 échec |
| `dotnet test prism/Prism.sln -c Release` | 25 + 9 + 273 + 104 + 66 + 24 + 99 tests, 0 échec |
| `python scripts/release/check_versions.py` | sortie 0 |
| `python scripts/check_docs.py` | sortie 0 |

Aucune empreinte dorée n'a bougé : le monde du pack et les campagnes de bots ne lisent ni la
publication des gisements de SYNE ni le chemin de prise au sol.

## 8. Fichiers touchés

- `syne/Simulation.Console/Integration/PrismResourceSites.cs` — réclamation après le test d'approche.
- `syne/Simulation.Console.Tests/PrismResourceSitesTests.cs` — test de non-régression.
- `prism/Prism.Core/World/AgentBody.cs` — `FreeSpace`, `CanAdd` qui l'appelle.
- `prism/Prism.Core/World/AgentLifecycleSystem.cs` — prise bornée, `takenQuantity`.
- `prism/Prism.Host/Ticking/MacroActionTickPhase.cs` — `quantityAcquired` réel.
- Documentation : `docs/prism/WORLD_GENERATION.md`, `docs/prism/AGENT_INTERFACE.md`,
  `docs/syne/CHANGELOG.md`, `docs/prism/CHANGELOG.md`, `docs/syne/API_CONTRACTS.md` ;
  versions : `syne/Directory.Build.props`, `syne/component.json`,
  `syne/Simulation.Core/Observability/ObservabilityContract.cs`.
