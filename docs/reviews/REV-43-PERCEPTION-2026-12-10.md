# REV-43 — Alignement de la règle de perception : mesuré, sans effet

Date : 10 décembre 2026
Décision du propriétaire : la physique du monde ne change pas (adjacence Manhattan ≤ 1, altitude
comprise) ; c'est la règle de perception qui s'aligne sur celle de `PrismResourceSites.Build`.

## 1. Ce qui a été changé

`PerceptionSystem.IsPossiblyExposed` exigeait une colonne voisine **strictement plus basse**
(`neighbour.SurfaceZ < coordinate.Z`). La comparaison passe à `<=` : une colonne au même niveau
peut porter une case libre à la hauteur du bloc.

Le reste de la chaîne est inchangé, et c'est le point important :

- `IsExposed` (le test réel) acceptait déjà « une case ouverte de côté, à la hauteur du bloc ».
- `PrismResourceSites.Build` nommait déjà un gisement sur ce même critère.

`IsPossiblyExposed` n'était donc qu'un pré-test bon marché devant `IsExposed`. Le corriger
n'ajoute aucun bloc perceptible : il n'en retire aucun non plus.

## 2. Mesure du coût PRISM par tick

Profil complet, pack `minimal`, graine 7, 100 agents, 500 ticks, `SYNE_COUPLED_PROFILE=2`.

| | Coût moyen de l'appel PRISM |
| :-- | --: |
| Avant | **88,9 ms/tick** |
| Après | **90,5 ms/tick** |

Écart de +1,8 %, dans le bruit de mesure entre deux exécutions. Le volume de blocs perceptibles
ne change pas, donc le coût ne bouge pas.

## 3. Effet sur la chaîne de production

Aucun. Les trois exécutions de contrôle rendent exactement les mêmes compteurs :

| Grandeur | Avant | Après |
| :-- | --: | --: |
| Gisements | 744 : 0 eau, **35 minéraux**, 709 bois | identique |
| Prélèvements `log` | 84 | 84 |
| Prélèvements `stone` | 0 | 0 |
| Fabrications | 167 | 167 |
| Chaînes complètes | 0 | 0 |
| Refus (a) hors case d'approche | 7 | 7 |
| Refus (b) sur place sans perception | 87 | 87 |
| Empreinte couplée | `86a368e6dcd3b128` | `86a368e6dcd3b128` |

## 4. Conséquence : la modification de pack n'a pas été appliquée

La consigne était de l'appliquer si les gisements minéraux restent trop rares. Ils le sont —
35 pour 100 agents, zéro prélèvement de pierre — mais la mesure de ce tour montre que **le
nombre de gisements n'est pas le facteur limitant** : les 35 gisements existants ne sont pas
exploités du tout, avec 87 refus du type (b). Ajouter un affleurement de 3 × 3 par zone
d'apparition ajouterait des gisements qui échoueraient de la même façon, et changerait le
`contentHash` et les trois empreintes de monde pour rien.

Je ne l'applique donc pas, et je le signale plutôt que d'exécuter une étape dont la mesure
contredit la prémisse.

## 5. Où en est réellement la cause (b)

Trois faits mesurés, à garder ensemble :

1. Le pré-test de perception n'était pas le filtre.
2. `IsExposed` accepte déjà la case latérale libre à la hauteur du bloc.
3. La récolte de bois réussit 84 fois, celle de pierre 0 fois, avec les mêmes commandes et le
   même exécutif.

Ce qui reste possible, et non départagé : soit `selfFeet` (la position que SYNE croit occuper)
décale le test (a)/(b), soit le bloc de pierre sort du volume de perception pour une autre
raison que l'exposition (visibilité par rayon, matériau non `perceivable` dans ce contexte,
ou entrée de perception remplacée avant le dispatch).

Départager demande une sonde **côté PRISM** : au moment du dispatch d'un `ObtenirObjet`, écrire
la position de l'agent, la case visée, le matériau présent, et si ce bloc figure dans
`GetPerceivedEntries`. C'est le prochain pas, et il est petit.

## 6. Empreintes

Aucune empreinte épinglée n'a bougé : PRISM 576/576, campagne dorée verte. Rien à consigner
dans `DETERMINISM.md`, `TESTING.md` ni `ISSUES.md`.

## 7. Déterminisme

Deux exécutions consécutives après la correction :

| Exécution | Empreinte | Ticks | `log` | `stone` | Fabrications | (a) | (b) |
| :-- | :-- | --: | --: | --: | --: | --: | --: |
| A | `86a368e6dcd3b128` | 500/500 | 84 | 0 | 167 | 7 | 87 |
| B | `86a368e6dcd3b128` | 500/500 | 84 | 0 | 167 | 7 | 87 |

## 8. Suites

| Suite | Résultat |
| :-- | --: |
| PRISM | 576/576 |
| SYNE | 871/871 (inchangé, code SYNE non touché ce tour) |
