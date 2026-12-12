# REV-60 — Faire entrer l'activité d'autrui dans la croyance

**Date** : 12 décembre 2026.
**Nature** : **capacité livrée**. Aucun changement de planner, de désir ou de priorité. Aucune règle
de comportement.
**Périmètre** : 500 ticks couplés, pack `minimal`, graine 7, 100 agents, `configs/simulation/full.json`.
**Empreinte** : **inchangée**, `6cc161b0b9914bc8` (REV-58), deux exécutions identiques. Aucun
re-épinglage.

---

## 1. Résumé

La donnée publiée par REV-58 circulait sans devenir un savoir durable : elle était appliquée comme une
observation d'entité, mais rien ne garantissait qu'un agent retienne **ce que fait un autre** et **depuis
quand il le sait**. C'est fait : chaque entité perçue porte maintenant, dans le même magasin de croyances
que sa position, un fait `activity` — l'action, sa cible et l'agent visé — avec la même formule de
révision, la même confiance et le même âge que les autres croyances.

**Le comportement du monde ne change pas** : l'empreinte est identique, la récolte est identique, et
aucun agent ne lit ce fait pour décider. C'est exactement ce qui était demandé : une capacité offerte,
pas une consigne.

## 2. La représentation choisie, et pourquoi

**Choix : le magasin de croyances existant (`BeliefSet`), sur le sujet `entity-<id>`, avec un nouveau
prédicat `activity`.**

| Raison | Détail |
| :-- | :-- |
| C'est déjà la représentation d'autrui | SYNE croit déjà la **position** d'un autre agent sous `entity-<id>` / prédicat `position` (`KnowledgeBuilder.EntityPositionPredicate`), utilisée pour choisir un pair (`CognitionKnowledge.Peer`). |
| Même sujet, même magasin | Une seule entrée courante par (sujet, prédicat) (`BeliefSet`), donc aucune seconde structure : pas de « mémoire sociale » parallèle, pas d'index à maintenir. |
| L'âge est déjà porté | `Belief.UpdatedTick` donne l'âge du savoir ; `Belief.ExpiryTick` donne l'échéance, réarmée à chaque confirmation (`Confirm`). Rien à inventer. |
| La révision est déjà écrite | `BeliefSet.ApplyObservation` applique la formule du chapitre XI (confiance, pénalité de conflit, plafond par snap). Une réobservation du même fait confirme, une valeur différente révise. |
| Le cycle de vie est déjà branché | Décroissance (`Tick`), expiration, persistance et restauration passent par le même chemin que les autres croyances. |

Valeur canonique : `action|x,y,z|agentVisé` (`-` et `0` quand l'action ne nomme pas de cible), construite
par `CognitionPipeline.CanonicalActivity`. Prédicat : `KnowledgeBuilder.AgentActivityPredicate` (`activity`).

**Ce qui n'a pas été touché** : `Planner`, `DesireFactory`, `UtilityEvaluator`, `PlanLibrary`,
`Knowledge.Build` (qui filtre par prédicat et ignore donc `activity`). Aucun agent ne reçoit l'ordre de
renoncer, d'éviter ou de négocier.

## 3. Où le savoir est écrit

`syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs`, branche `entity` de
`StoreObservation` : après la croyance de position, si l'observation porte `action`, un second fait est
appliqué au même sujet. La mémoire épisodique n'est pas modifiée : son récit canonique reste
`entity|id|x|y|conf` (`FormatContent`), et les pulsations de partage ne changent pas.

Test : `CoupledStepTests.EntityObservationRecordsWhatTheOtherAgentDoesWithItsAge` — le fait vaut
`Miner|221,241,31|0`, son âge passe de 1 à 7 sur réobservation, et il expire comme une croyance.

## 4. Effet mesuré

| Mesure | Avant (REV-58) | Après |
| :-- | --: | --: |
| empreinte couplée | `6cc161b0b9914bc8` | **`6cc161b0b9914bc8`** |
| `log` / `stone` prélevés | 85 / 13 | **85 / 13** |
| chaînes, abandons, macros expirées | 0 / 0 / 0 | **0 / 0 / 0** |
| refus de récolte (a) / (b) | 7 / 6 | **7 / 6** |
| `prism_cell_conflicts_total` | 1 844 | **1 844** |
| `prism_overwritten_pending_actions_total` | 14 | **14** |
| décisions, commandes émises | 49 450 / 4 366 | **49 450 / 4 366** |

**Le savoir est réellement présent** (sonde temporaire, retirée) : sur 9 546 décisions à cible de
gisement, les agents détiennent en moyenne **11,95** croyances d'activité (0 à 35).

**Qui voit quoi, et qui change de cible** :

| Question | Nombre |
| :-- | --: |
| agents ayant décidé au moins une fois sur un gisement | 100 |
| décisions où l'agent croyait un autre agent engagé **sur sa propre cible** | 2 334 (24,4 %) |
| agents ayant eu au moins une telle décision | **79** |
| agents ayant changé de cible juste après une telle observation | **64** |
| agents ayant vu un autre engagé sur leur cible et **n'ayant jamais changé** de cible ensuite | **15** |
| agents n'ayant **jamais changé** de cible de gisement | **7** |

Nuance de lecture, à ne pas dépasser : ces changements de cible sont **corrélés** à l'observation, pas
causés par elle. Une cible change aussi quand le gisement est épuisé, quand la macro se termine ou quand
le budget de décision tourne. Aucun code ne relie la croyance `activity` à un choix : le lien reste à
établir, et c'est la question du propriétaire (§6).

## 5. Déterminisme et suites

- Deux exécutions identiques `6cc161b0b9914bc8`, `/metrics` identiques (1 844 conflits, 14 remplacements).
- Run de contrôle sur le binaire final (sonde retirée) : `6cc161b0b9914bc8`, même récolte.
- Suites : **PRISM 577/577**, **SYNE 872/872** (637 Core, 235 Console), dont le test ajouté.
- Aucun re-épinglage : la croyance n'entre ni dans l'empreinte (positions et besoins), ni dans une
  décision.

## 6. Question du propriétaire

**L'agent doit-il un jour s'appuyer sur ce savoir pour renoncer à un bloc ?** La capacité est là, avec
son âge et sa confiance. Aujourd'hui elle ne sert à rien : personne ne lit `activity`. La suite est une
décision, pas un correctif — et elle changera le comportement, donc elle demandera sa mesure et son
re-épinglage.

## 7. Fichiers

- `syne/Simulation.Core/Cognition/Knowledge.cs` : prédicat `AgentActivityPredicate`.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs` : écriture du fait d'activité,
  `CanonicalActivity`.
- `syne/Simulation.Core.Tests/Simulation/CoupledStepTests.cs` : test de la croyance et de son âge.
- Rapport amont : `docs/reviews/REV-58-ACTION-AUTRUI-2026-12-12.md`.
