# REV-46 — Traces des plans, du planner et des engagements (11 décembre 2026)

Axe « observabilité totale » : lire dans un run ce que le planificateur a construit, ce qu'il a
retenu et pourquoi, et dans quels engagements l'agent s'est engagé — sans relire le code.

Contrat d'observabilité **0.7.0 → 0.8.0** (extension additive MINOR). Le contrat SYNE↔PRISM
**ne bouge pas** : aucun message, aucun champ, aucune version de ce contrat n'est touché.

## 1. Ce qui est tracé

| Où | Forme exacte | Contenu |
| :-- | :-- | :-- |
| `decision_made.value.plan` | objet, `null` sans plan | le plan **retenu** à ce tick : `{key, target, stepIndex, stepCount, steps: [{kind, label, state}]}` |
| événement `plan_changed` | 1/tick au plus, seulement quand le plan change | `{type, tick, agentId, action, cause, value: {kind, key, target, stepIndex, stepCount, steps[], reason}}` — `kind` ∈ `adopted`, `stepped`, `completed`, `replanned` |
| événement `production_engagement` | 1/agent et par tick tant que l'engagement est ouvert (mode couplé) | `{goal, stepIndex, stepCount, step, commandId, issuedTick, retryAtTick, lastReason}` — `failures` **retiré** (voir §7) |
| `agents[].commitments[]` | snapshot, sous drapeau existant | `{toEntityId, requestType, status, createdTick, expiryTick, resolvedTick}` — **`resolvedTick` est nouveau** |

`state` d'une étape : `done` avant l'indice courant, `current` à l'indice, `pending` après.

### Formes réelles, relevées sur un run couplé (40 ticks, 20 agents, graine 7)

```json
{"type": "decision_made", "tick": 0, "agentId": "1", "...": "...",
 "value": {"plan": {"key": "Idle@-", "target": null, "stepIndex": 0, "stepCount": 1,
                    "steps": [{"kind": "Idle", "label": "Idle", "state": "current"}]}}}

{"type": "plan_changed", "tick": 0, "agentId": "1", "action": "Idle", "cause": null,
 "value": {"key": "Idle@-", "target": null, "stepIndex": 0, "stepCount": 1,
           "steps": [{"kind": "Idle", "label": "Idle", "state": "current"}],
           "kind": "adopted", "reason": null}}

{"type": "production_engagement", "tick": 0, "agentId": "9", "action": "gather:log:1",
 "cause": "source_not_found",
 "value": {"goal": "stone_pickaxe", "stepIndex": 0, "stepCount": 10, "step": "gather:log:1",
           "commandId": null, "issuedTick": 0, "retryAtTick": 31,
           "lastReason": "source_not_found"}}
```

*(Relevé du 11 décembre, avant la décision du propriétaire : la trame portait alors
`"failures": 1`. Le champ est retiré depuis — voir §7.)*

Comptage sur ce run : **800/800** `decision_made` portent `plan` (20 agents × 40 ticks),
**38** `plan_changed` (uniquement les changements), **690** `production_engagement`.

## 2. Ce qui est écarté, et pourquoi

| Élément | Décision | Raison |
| :-- | :-- | :-- |
| Cache de plans : `Hits`, `Misses`, `Evictions`, `Invalidations` (`PlanCache`) | **non émis** | compteurs, donc agrégats — direction REV-50 |
| `PlanReplans`, `StepsCompleted`, `Failures` (`CognitionPipeline`) | **non émis** | compteurs internes ; la même information se recalcule sur `plan_changed` |
| `CompletedRuns`, `AbandonedRuns`, `GathersCompleted`, `CraftsCompleted`, `StationMissingRefusals`, `StaleFailures`, `GatherMiss*` (`PrismProductionExecutive`) | **non émis** | compteurs de bilan, déjà lus par le résumé console ; pas un état d'engagement |
| Contenu de la cache de plans (plans en réserve) | **non émis** | ce n'est pas un plan retenu ; l'émettre serait un instantané de structure interne sans consommateur |
| Motifs d'abandon propres à l'observabilité | **non créés** | `reason` reprend le motif existant de l'issue d'action (`macro_stalled`, `source_not_found`, `station_missing`, `path_not_found`, …) — un seul vocabulaire |
| Ce qui a été écarté à la décision | **déjà émis** | `decision_made.value.rejected` et `decision_made.value.evidence` existent depuis le lot 0.16.0 ; rien n'est dupliqué |
| Internes de la macro de l'hôte (plan de macro, `macro_step_deferred`) | **non dupliqués** | l'hôte les publie déjà dans le rapport de couplage ; `production_engagement` porte l'état côté SYNE |

## 3. Empreintes

| Empreinte | Avant | Après | Mouvement |
| :-- | :-- | :-- | :-- |
| Empreinte couplée (500 ticks, graine 7, 100 agents, `full.json`) | `a9726c172c197cf7` | `a9726c172c197cf7` | **aucun** |
| Compteurs du run | `log` 85, `stone` 2, fabrications 170, chaînes 0, (a) 7, (b) 6 | identiques | aucun |
| Contrat SYNE↔PRISM | — | — | non touché |

Le run de contrôle de 40 ticks (20 agents) a une **autre** empreinte (`8f093e3e202fc937`) : autres
paramètres, pas une comparaison. La comparaison qui compte est celle du profil de référence, et
elle est identique.

Aucune empreinte n'a bougé : rien de ce correctif n'entre dans une trajectoire (lecture d'état,
sérialisation, un champ ajouté à l'état mental sous forme de trace transitoire, remis à zéro à
chaque tick).

## 4. Où vit le code

| Fichier | Rôle |
| :-- | :-- |
| `syne/Simulation.Core/Cognition/Planner.cs` | `PlanTraceKind`, `PlanTrace` (le fait brut : plan, indice, cause) |
| `syne/Simulation.Core/Cognition/MindState.cs` | `LastPlanTrace` — trace du tick courant, remise à zéro comme `DeliberatedThisTick` |
| `syne/Simulation.Core/Cognition/CognitionPipeline.Planning.cs` | pose la trace aux quatre moments : adopté, étape franchie, terminé, replanifié |
| `syne/Simulation.Core/Observability/EventSensor.Cognition.cs` | `PlanJson` (forme unique) et `PlanChanged` |
| `syne/Simulation.Core/Observability/AgentSnapshot.cs`, `ObservabilitySerializer.cs` | `resolvedTick` |
| `syne/Simulation.Console/Integration/PrismProductionExecutive.cs` | `ProductionEngagementObservation`, `ObserveEngagements` (lecture seule), `IssuedTick`, `LastReason` |
| `syne/Simulation.Console/Observability/ObservabilityTickEmitter.cs` | `AttachProductionEngagements`, émissions `plan_changed` et `production_engagement` |

## 5. Protocoles réutilisés

- **REV-43 / REV-56** : `production_engagement` est exactement la trace que REV-56 demande (« ce que
  fait l'agent entre le dispatch et l'abandon ») — `issuedTick`, `commandId`, `retryAtTick`,
  `lastReason`. Aucun second outil à écrire.
- **E3 — Hiérarchies** et les protocoles de mesure ne lisent rien de cette zone ; rien n'est cassé.
- **ECHOS** ignore les champs et types inconnus (pydantic par défaut) : les nouvelles trames ne
  cassent pas l'ingestion. Elles ne sont pas encore modélisées côté ECHOS.

## 6. Décisions prises ce soir (pilote de nuit)

1. Le plan courant va dans **`decision_made`**, message qui existe déjà par entité et par tick —
   pas de nouveau message périodique.
2. Les transitions vont dans **`plan_changed`**, émis **seulement quand le plan change** : 38
   événements pour 800 ticks-agent sur le run de contrôle.
3. L'état des étapes est **calculé** à l'émission depuis `stepIndex`, pas stocké : un seul état de
   vérité, aucune divergence possible.
4. Un plan absent vaut **`null`**, jamais `{}` : « pas de plan » ne doit pas se confondre avec
   « plan vide ».
5. L'issue d'un engagement communicationnel reste **`status`** (`Pending`/`Fulfilled`/`Broken`/
   `Expired`) ; seul `resolvedTick` est ajouté. Aucun vocabulaire parallèle.
6. `production_engagement` est émis en **mode couplé uniquement** : l'exécutif de production vit
   dans la console de couplage, pas dans la boucle. Branchement par `AttachProductionEngagements`,
   en lecture seule.
7. *`failures` reste dans la trace d'engagement* — décision **renversée** par le propriétaire le
   11 décembre 2026 : le champ est retiré (§7).
8. Version d'observabilité **0.8.0** (MINOR, additif). Pas de bump du moteur : aucune règle ne
   change.

## 7. Réponses du propriétaire (11 décembre 2026) — appliquées

1. **`production_engagement.failures` : retiré.** C'est un compteur recalculable ; `lastReason` et
   les trames d'événement suffisent à compter les échecs à la lecture. Le champ est retiré de
   l'observation et de la trame ; l'exécutif garde son compte interne pour borner les essais.
2. **`plan_changed` : reste sur changement seulement.** Une trame par étape sans changement serait
   du volume sans information ; les durées se recalculent à partir de l'adoption et du
   franchissement d'étape. Aucun changement de code.
3. **Modélisation ECHOS : ni l'un ni l'autre pour l'instant.** ECHOS est mis de côté pour la V2 et
   sera refondu en V3 ; les trames restent lues par le launcher et les rapports. Le modèle ECHOS
   s'écrira quand la refonte s'ouvrira. Aucun changement de code.
