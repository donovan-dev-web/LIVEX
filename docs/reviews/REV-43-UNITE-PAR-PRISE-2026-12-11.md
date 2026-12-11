# REV-43 — Une unité par prise (11 décembre 2026)

Une étape de récolte ne demande plus la quantité entière : elle demande **une unité**, et se
répète jusqu'à ce que la quantité demandée soit atteinte. Le pack, la physique et le contrat
SYNE↔PRISM n'ont pas bougé.

**Résultat : la première récolte de pierre terminée existe** (deux unités, chez deux agents).
**La chaîne complète n'est pas atteinte** : aucun agent ne porte deux pierres. Cause mesurée
au §4.

## 1. Ce qui a été changé

Dans `syne/Simulation.Console/Integration/PrismProductionExecutive.cs` :

| Élément | Avant | Après |
| :-- | :-- | :-- |
| Quantité envoyée à une prise | `step.Quantity - carried` (2 pour la pierre) | **1**, toujours |
| Fin d'une étape de récolte | la commande réussit → l'étape avance | l'étape avance quand **la quantité demandée est atteinte** (`StepGathered >= step.Quantity`) |
| Compteur `GathersCompleted` | étapes réussies | **unités prélevées** |

La reprise livrée au tour précédent est intacte : c'est PRISM qui, à la prise suivante, choisit
une autre source perçue qui produit l'objet demandé. Le plan n'a plus à supposer qu'une prise
ramène tout.

Si la quantité est atteinte, l'étape se termine et le plan avance. Si plus aucune source n'est
perçue, `source_not_found` reste — et c'est correct.

## 2. Mesure, avant → après

Profil `minimal`, graine 7, 100 agents, 500 ticks.

| Grandeur | Avant | Après |
| :-- | --: | --: |
| Prélèvements `log` | 85 | 85 |
| Prélèvements `stone` | **0** | **2** |
| Fabrications | 170 | 170 |
| Chaînes complètes | 0 | **0** |
| Refus (a) hors case d'approche | 7 | 7 |
| Refus (b) sur place sans perception | 14 | 14 |
| Refus `source_not_found` | 21 | 21 |
| Abandons de plan | 0 | 0 |

Gisements : 757, dont 48 minéraux et 709 de bois — inchangés, le monde n'a pas bougé.

Lecture honnête : le monde est identique au tour précédent (mêmes deux blocs minés, mêmes deux
agents portant une pierre). Ce qui change, c'est que **le plan sait désormais qu'une prise
rapporte une unité** : les deux prises sont comptées comme terminées (`stone: 2`), au lieu
d'être rejetées parce que l'étape en attendait deux.

## 3. Déterminisme

| Exécution | Empreinte couplée | `log` | `stone` | Fabrications | Chaînes | (a) | (b) |
| :-- | :-- | --: | --: | --: | --: | --: | --: |
| A | `a9726c172c197cf7` | 85 | 2 | 170 | 0 | 7 | 14 |
| B | `a9726c172c197cf7` | 85 | 2 | 170 | 0 | 7 | 14 |

**Aucune empreinte n'a bougé.** C'est attendu et c'est vérifié :

| Empreinte | Valeur | Mouvement |
| :-- | :-- | :-- |
| `contentHash` pack minimal | `603EBB24…B16EE9E1` | aucune (pack non touché) |
| Monde v2, graines 12345 / 424242 / 999 | `4944269235643745336` / `610198352612439893` / `4159988830176041141` | aucun (monde non touché) |
| Neuf campagnes dorées | valeurs du second passage du 11 décembre | aucun (code PRISM non touché) |
| Empreinte couplée | `a9726c172c197cf7` | aucune — même monde, même état |

Le code PRISM n'a pas été modifié dans ce tour : seules les suites SYNE ont changé de
comportement. Que l'empreinte couplée ne bouge pas confirme aussi que l'état du monde final est
le même : le correctif change la **comptabilisation et l'enchaînement du plan**, pas ce que le
monde devient.

## 4. Pourquoi la chaîne ne se termine pas

| Fait | Valeur |
| :-- | --: |
| Agents qui atteignent l'étape 3 (récolte de pierre) | 26 |
| Unités de pierre prélevées | 2 |
| Agents portant une pierre | 2 |
| Agents portant deux pierres | **0** |

Cause mesurée : les blocs d'un affleurement sont **isolés à pas de 2**. L'agent prend le bloc
voisin de sa case d'approche, puis le bloc suivant est à deux cases. PRISM ne trouve alors
aucune source **à portée immédiate** autour de son indice et rend `source_not_found`. Le plan
réarme bien la prospection, mais l'indice reste le même affleurement : sa case d'approche ne
donne plus rien, et l'agent tourne en rond sans avancer d'un bloc.

Autrement dit : la prise unitaire fonctionne, mais rien ne fait **marcher l'agent jusqu'au bloc
suivant du même affleurement**. C'est le prochain correctif, et il appartient au plan ou au
choix de source — pas au monde, qui ne doit plus bouger.

## 5. État

- Suites : PRISM **576/576**, SYNE **871/871**.
- Branche `review/projet-v2`, aucune PR, aucun merge.
- Aucun processus laissé en cours.
