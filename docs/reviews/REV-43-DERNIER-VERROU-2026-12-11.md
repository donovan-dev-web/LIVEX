# REV-43 — Dernier verrou : résultat négatif (11 décembre 2026)

**Je n'ai pas corrigé le dernier pas.** Le but « au moins une chaîne complète » n'est pas
atteint, et la correction demandée s'est révélée fausse : elle ne fait pas prendre plus de
pierre, elle en fait prendre moins. Le code livré au tour précédent est donc intact ; seuls la
mesure et le diagnostic sont nouveaux.

## 1. Ce que j'ai essayé

La correction évidente, côté plan : quand l'agent se tient sur la case d'approche du bloc qu'il
vient de prendre, lui donner comme indice et comme destination la **case d'approche du bloc
suivant du même affleurement** (les 16 blocs sont espacés de 2, ils ont chacun la leur).

Implémenté dans `PrismResourceSites.TryNearestForItem` (nouvel argument : écarter la case
occupée) et dans `TryMapSearchCommand` / `HintFor` de `Program.cs`. Deux variantes mesurées,
puis annulées.

## 2. Mesures des variantes (500 ticks, graine 7, 100 agents)

| Variante | `log` | `stone` | Fabrications | Chaînes | (a) | (b) | Empreinte |
| :-- | --: | --: | --: | --: | --: | --: | :-- |
| Livré (référence) | **85** | **2** | 170 | 0 | 7 | 14 | `a9726c172c197cf7` |
| Exclusion partout (indice + prospection) | 45 | **0** | 90 | 0 | 7 | 0 | `2ad3f33d37dcd0c5` |
| Exclusion pour l'affleurement seul | 85 | **0** | 170 | 0 | 7 | 14 | `ac831bc4c3848185` |

La deuxième ligne explique l'échec : écarter la case occupée pour **toutes** les matières fait
perdre la moitié du bois (85 → 45), parce que l'agent quitte l'arbre qui est à côté de lui.
Restreinte à l'affleurement, elle rend bien le bois (85) mais **supprime la pierre** : 2 → 0.

Pourquoi la pierre tombe à zéro : le refus n'arrive pas parce que l'agent reste au mauvais
endroit, mais parce que **sur la case d'approche de l'affleurement, l'hôte ne perçoit pas le
bloc**. C'est le compteur (b) : 14 refus « sur place, sans perception », identique dans les
deux configurations. Faire marcher l'agent vers le bloc suivant ne peut donc rien changer : la
prise est refusée là où il se tient déjà.

## 3. Le verrou, en un chiffre

| Fait | Valeur |
| :-- | --: |
| Agents qui atteignent l'étape de récolte de pierre | 26 |
| Refus (b) sur place, sans perception, à la case d'approche | **14** |
| Refus (a) hors case d'approche | 7 |
| Unités de pierre prélevées | 2 |
| Agents portant deux pierres | 0 |
| Chaînes complètes | 0 |

Le verrou n'est plus le plan : c'est **la perception du bloc d'affleurement depuis sa propre
case d'approche**. Quatorze fois, l'agent est exactement là où le gisement est décrit, et ne
voit rien. Les deux unités qui passent sont l'exception, pas la règle.

## 4. Ce que ça implique pour la suite

Trois pistes, dans l'ordre de coût. Aucune n'est plan-side, et c'est pour cela que je m'arrête
ici plutôt que d'en choisir une à ta place.

1. **Comprendre le refus (b)** : instrumenter ce que l'agent perçoit au tick du refus, case par
   case, et comparer à ce que la table des gisements décrit. C'est de la mesure, pas du
   correctif, et c'est le préalable à tout le reste.
2. **La case d'approche de l'affleurement** : `PrismResourceSites.Build` prend le premier
   voisin praticable (nord, ouest, est, sud) au même niveau. Si cette case est mal choisie pour
   un bloc en surcharge, la cible est nommable mais pas exploitable.
3. **Le contrat** : si la perception ne peut pas exposer un bloc de surcharge à l'altitude des
   pieds, il faut le dire dans le contrat SYNE↔PRISM. Ce serait une décision de propriétaire.

## 5. État

- Code : **inchangé depuis le commit `2904bac`**. Les deux variantes essayées sont annulées.
- Suites : PRISM **576/576**, SYNE **871/871**.
- Empreintes : `contentHash` `603EBB24…B16EE9E1`, monde `4944269235643745336` /
  `610198352612439893` / `4159988830176041141`, neuf dorées inchangées, empreinte couplée
  `a9726c172c197cf7` sur deux exécutions de 500 ticks. Rien n'a bougé.
- Branche `review/projet-v2`, aucune PR, aucun merge.
