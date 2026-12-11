# REV-43 — Affleurement de pierre et indice par objet (11 décembre 2026)

Deux changements, une seule passe de recalage. La pierre existe maintenant dans le monde, elle
est nommée, perçue et **minée** — mais aucun prélèvement de pierre ne se termine en 500 ticks.
Le but « au moins un prélèvement réussi » n'est pas atteint ; le blocage restant est décrit au
§5 avec sa mesure.

## 1. Ce qui a été changé

### 1.1 Pack : affleurement de pierre par zone d'apparition

| Élément | Choix |
| :-- | :-- |
| Déclaration | `params.json`, section `world.stoneOutcrops` : `{ "radius": 12, "minimumDistance": 3 }` |
| Emprise | carré de 5 × 5 cases autour d'un centre, à **3 blocs au moins** de la zone d'apparition |
| Blocs | **neuf blocs `stone` isolés**, à pas de 2 dans le carré, posés **en surcharge** à l'altitude des pieds |
| Sol exigé | les 25 cases du carré plates, en herbe, sans aucune surcharge aux deux cases occupées ou dominées |
| Eau, arbres, minerais | inchangés ; l'affleurement refuse de s'installer sur une case déjà occupée |
| Physique | inchangée : aucun réglage de mouvement, d'adjacence ou de perception n'a été touché |

Pourquoi neuf blocs isolés : la règle des gisements exige une colonne voisine dont les pieds
sont à l'altitude du bloc, et la règle de récolte exige une case libre de côté au même niveau.
Un bloc isolé remplit les deux et ressemble à une veine de minerai exposée — la géométrie que
la sonde du 11 décembre voyait 59 fois sur 59. Une plaque pleine a été essayée d'abord : ses
blocs de bord sont entourés de pierre sur trois côtés, et la récolte rendait `not_perceived`
(23 refus, un seul bloc miné). Une plaque de deux couches a été essayée ensuite : même résultat.
Les deux essais sont dans l'historique de la branche, pas dans le code livré.

Code : `prism/Prism.Core/World/StoneOutcropGenerator.cs`, appelé par `WorldGenerator` après la
sélection des zones d'apparition, et lu par `WorldGenerationConfigCompiler`. La spécification
de contenu accepte les deux clés (`ContentPackCompiler`).

### 1.2 SYNE : indice par objet, pas par famille

`PrismResourceSites` porte désormais les **produits** de chaque gisement (`Site.DropItems`), lus
dans le pack par `PrismContentMaterials.LoadDropItems`. `TryNearestForItem(item, …)` choisit le
gisement le plus proche **qui produit l'objet demandé**, avec repli sur la famille si aucun ne le
produit. `HintFor` et la prospection l'utilisent.

Effet mesuré : une demande de `stone` ne part plus vers une veine de charbon ou de fer. La sonde
du tour précédent montrait `coal_ore` 51 fois et `iron_ore` 34 fois à côté des cases d'approche ;
le tour suivant montre `stone` à côté, dans la vue, avec 25 sources de pierre perçues.

Aucun changement du contrat SYNE↔PRISM : même commande, même charge utile.

## 2. Empreintes : ancienne et nouvelle valeur

| Objet | Ancienne valeur (10 décembre) | Nouvelle valeur (11 décembre) |
| :-- | :-- | :-- |
| `contentHash` pack minimal | `4001351FC64C28AE03E83289960963684096ECFBAB926FA024FAF4CC57A5DF4F` | `50A19489B9561B5CBA800B18E402E17AA51A1406F9EC7F84FF00E3F41EC7DABC` |
| Monde v2, graine 12345 | `5736469057491437186` | `16480838098421679178` |
| Monde v2, graine 424242 | `8854212592826731653` | `5077735054680084717` |
| Monde v2, graine 999 | `12819276740778726720` | `242037002370478099` |
| Dorée g1 random | `d0f42a077f07c242` | `45feb3a52e671d3d` |
| Dorée g1 greedy | `172e14bab11e7e7e` | `07e969d10ef39b57` |
| Dorée g1 planner | `ffde28674bbc6174` | `ded32fb5921715d9` |
| Dorée g2 random | `bec4160225be9ba4` | `4d1a06500c08e514` |
| Dorée g2 greedy | `6896049703c9b10a` | `b05368e2d80cc52e` |
| Dorée g2 planner | `9ec59c6e8875c763` | `1a97a5ad921b5421` |
| Dorée g3 random | `91b7301c26fe0e2f` | `07fbbbe4e6c93f87` |
| Dorée g3 greedy | `0181f2dc0e0c3dc5` | `8b1941833423a638` |
| Dorée g3 planner | `779321ec07449a5f` | `d52cb29b82602fa4` |
| R1 réduite | `72c779a3ac97530e` | **inchangée** |

Cause : le pack change d'identité (`contentHash`), et neuf blocs de pierre neufs apparaissent
dans chaque monde. Les bots les voient, donc leurs trajectoires changent. R1 ne bouge pas : sa
campagne réduite n'atteint pas la zone d'apparition.

Consigné dans `docs/prism/DETERMINISM.md` (journal) et `docs/prism/TESTING.md` (§3 et journal).

## 3. Déterminisme

| Exécution | Empreinte couplée | Ticks | `log` | `stone` | Fabrications | (a) | (b) |
| :-- | :-- | --: | --: | --: | --: | --: | --: |
| A | `19358963bc141b58` | 500/500 | 80 | 0 | 160 | 7 | 10 |
| B | `19358963bc141b58` | 500/500 | 80 | 0 | 160 | 7 | 10 |

Deux runs consécutifs, même empreinte, mêmes compteurs.

## 4. Mesure avant / après

Profil `minimal`, graine 7, 100 agents, 500 ticks.

| Grandeur | Avant (10 déc.) | Après (11 déc.) |
| :-- | --: | --: |
| Gisements exposés | 744 | 753 |
| dont minéraux | 35 | **44** |
| dont bois | 709 | 709 |
| dont eau | 0 | 0 |
| Prélèvements `log` | 84 | 80 |
| Prélèvements `stone` | 0 | **0** |
| Fabrications | 167 | 160 |
| Chaînes complètes | 0 | 0 |
| Refus (a) hors case d'approche | 7 | 7 |
| Refus (b) sur place sans perception | **87** | **10** |
| Abandons de plan | 1 | 1 |
| Empreinte couplée | `86a368e6dcd3b128` | `19358963bc141b58` |

Les refus « sur place sans perception » tombent de 87 à 10 : la pierre est désormais perçue là
où l'agent se tient. C'était la cause mesurée la veille.

## 5. Ce qui bloque encore

La pierre est **minée** : au tick 499, un agent porte **1 pierre** dans son inventaire (relevé du
checkpoint `world.sqlite`). Mais aucun prélèvement ne se **termine** :

| Issue des commandes de récolte | Nombre |
| :-- | --: |
| `OK` (bois) | 80 |
| `OK` (pierre) | **0** |
| `KO not_perceived` | 27 |
| `KO source_not_found` | 17 |

Deux causes, mesurées :

1. **Neuf blocs pour cent agents.** Chaque bloc donne une pierre, et l'étape du plan en demande
   deux. Les agents se disputent les mêmes neuf blocs : le premier les mine, les autres voient
   leur cible disparaître (`not_perceived`), et le plan repart.
2. **La macro abandonne au lieu de reprendre.** Quand le bloc visé est pris, la macro rend
   `not_perceived` et SYNE réarme l'étape ; elle ne choisit pas un autre bloc perçu. Le
   prélèvement de deux pierres n'aboutit donc pas, même quand une pierre a été obtenue.

Ce n'est ni la physique, ni la perception, ni l'indice : c'est la **quantité** de pierre posée et
la **reprise** de la macro.

## 6. Ce qu'il faudrait faire ensuite (proposition, non appliquée)

1. **Plus de pierre par zone d'apparition** : passer l'emprise à 7 × 7 avec le même pas de 2
   (16 blocs) ou poser plusieurs affleurements par zone. Coût : une valeur dans `params.json` et
   une constante ; empreintes de monde et dorées à recaler une fois de plus.
2. **Reprise de la macro** : quand la source visée disparaît, choisir une autre source perçue au
   lieu de rendre `not_perceived`. Coût : PRISM, `MacroActionSystem`. Risque d'empreintes : moyen.

La première est un réglage de pack ; la seconde est un correctif de comportement. Les deux
demandent l'accord du propriétaire.

## 7. État

- Suites : PRISM **576/576**, SYNE **871/871**.
- Aucune PR, aucun merge ; branche `review/projet-v2`.
- La sonde `LIVEX_STONE_PROBE` reste dans le dépôt, inerte sans la variable.
