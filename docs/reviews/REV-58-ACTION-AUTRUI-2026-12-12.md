# REV-58 — Publier l'action et la cible d'un agent dans l'observation

**Date** : 12 décembre 2026.
**Nature** : **loi du monde livrée**. Aucun seuil, aucun contenu de pack, aucune règle de comportement.
**Périmètre** : 500 ticks couplés, pack `minimal`, graine 7, 100 agents, `configs/simulation/full.json`.
**Empreinte ré-épinglée une seule passe** : `72518191ed201e19` → **`6cc161b0b9914bc8`**.

---

## 1. Résumé

Le monde publie maintenant **ce que fait un agent** et **sur quoi**, à côté de sa position. La donnée
se lit à la source, sans copie : `CommandDispatchPhase._pending` pour l'action différée en vol, l'ordre
de déplacement pour un trajet. Le champ est facultatif, il ne pèse rien sur une entrée de bloc, et il
participe au diff : une entité qui mine sur place devient visible **même immobile**, ce qui était
impossible avant.

L'empreinte a bougé, et c'est assumé : les agents se voient 32 % de plus, émettent 11,5 % de commandes
de plus, et se disputent 575 cases de plus, tandis que la récolte ne bouge pas (85 bois, 13 pierres,
0 chaîne). Le propriétaire a tranché : voir ce qui se passe autour de soi est une loi du monde, pas un
réglage. **La règle de fraîcheur de SYNE n'est pas touchée.**

## 2. Où l'information est produite

Elle existait déjà, à deux endroits, sous aucun autre nom :

| Ce que fait l'agent | Source unique | Preuve |
| :-- | :-- | :-- |
| Une action différée en vol (minage 80 ticks, fabrication, échange) | `CommandDispatchPhase._pending` : `PendingAction(CommandId, Kind, AgentId, StartedTick, ResolveTick, Payload)` | `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` (`ReadEngagement`) |
| Un déplacement en cours | `AgentLifecycleSystem._moveOrders` : `MoveOrderState(CommandId, Target, Start, Steps, NextStep)` | `prism/Prism.Core/World/AgentLifecycleSystem.cs` (`EngagementFor`) |
| Les conflits de case (métriques seulement) | `ConflictTraces` : « kept for the metrics only » | `prism/Prism.Host/Ticking/ConflictTraces.cs` |

Rien ne duplique cet état : la donnée publiée est une **lecture**. L'action différée passe devant,
l'ordre de déplacement vient ensuite. Les cibles se lisent dans les charges utiles existantes :
`target` (case) pour `Miner`/`Recolter`, `station` (case) pour `Fabriquer` à établi, `recipientAgentId`
(agent) pour `Echanger`.

## 3. Comment l'information circule

```
CommandDispatchPhase._pending ──┐
                                ├─> AgentLifecycleSystem.EngagementFor(agentId)
AgentLifecycleSystem._moveOrders┘            │
                                             ▼
       PerceptionEntry(Kind=Agent, …, Engagement = AgentEngagement(Action, Target?, TargetAgentId))
                                             │  (égalité de l'entrée : un changement d'action seule = `Changed`)
                                             ▼
          ObservationEnvelope.changes → PrismObservationMapper → Observation("entity")
                                             │   attributs : action, targetX/Y/Z, targetAgentId
                                             ▼
                    SYNE CognitionPipeline.ApplyExternalObservations
```

Contrat : champ `engagement` facultatif, omis du JSON quand il est nul, déclaré dans
`docs/prism/API_CONTRACTS.md` et au schéma `observation-envelope` (`$id` 1.1.0). Version du protocole
`1.0.0` → `1.1.0`, une seule passe : champ additif, un lecteur 1.0.0 ignore ce qu'il ne connaît pas.

Exemple d'entrée réelle (tick 5, observateur 93) :

```json
{"change":1,"entry":{"kind":2,"x":220,"y":240,"z":31,"id":95,"materialId":0,"state":0,
 "itemTypeId":0,"quantity":0,"tagMask":0,"siteId":null,"workRequired":0,
 "engagement":{"action":"Miner","target":{"x":221,"y":241,"z":31},"targetAgentId":0}}}
```

Trois agents distincts dans la même trame : `Aller` vers `237,227,32` ; `Miner` vers `221,241,31` ;
`Aller` vers `218,242,31`.

## 4. Ré-épinglage unique

| | Valeur |
| :-- | :-- |
| Avant | `72518191ed201e19` |
| Après | **`6cc161b0b9914bc8`** |
| Raison | l'entrée d'agent participe au diff de perception : un agent immobile qui change d'action est publié, SYNE réapplique la croyance d'entité, et le monde diverge dès la première action publiée |
| Déterminisme | **trois exécutions identiques** `6cc161b0b9914bc8` (deux avec le champ seul, une avec le code final sans sonde), `/metrics` identiques (`prism_cell_conflicts_total` 1 844, `prism_overwritten_pending_actions_total` 14) |

Contrôle de causalité : la même build, l'engagement neutralisé (`LIVEX_NO_ENGAGEMENT=1`, sonde
temporaire, retirée), redonne exactement `72518191ed201e19` et les métriques d'avant (1 269 / 6).
L'écart vient donc du champ publié, et de rien d'autre.

## 5. Effet mesuré sur le run de référence

| Mesure | Avant `72518191ed201e19` | Après `6cc161b0b9914bc8` |
| :-- | --: | --: |
| `stone` prélevée | 13 | **13** |
| `log` prélevé | 85 | **85** |
| chaînes terminées | 0 | **0** |
| abandons de chaîne | 0 | **0** |
| macros expirées | 0 | **0** |
| refus de récolte (a) hors case / (b) sans perception | 7 / 6 | **7 / 6** |
| `prism_cell_conflicts_total` | 1 269 | **1 844** (+575) |
| `prism_overwritten_pending_actions_total` | 6 | **14** |
| décisions du write-back | 49 450 | **49 450** |
| commandes émises | 3 916 | **4 366** (+450) |
| `Socialize` / `Produce` / `Explore` | 26 955 / 12 905 / 9 590 | **26 899 / 12 890 / 9 661** |
| `path_not_found` durables | 35 | **52** |
| observations d'entité, total 500 ticks | 169 074 | **223 718** (+32,4 %) |
| observations d'entité par tick observé (moyenne) | 342,3 | **448,3** |
| dont portant un engagement | 0 | **206 093 (92,1 %)** |
| maximum par tick | 942 | **2 128** |

Les observations d'entité sont comptées par sonde temporaire (`LIVEX_ENTITY_PROBE`, retirée) sur les
500 ticks, tous observateurs confondus ; 499 ticks en portent (avant : 494).

## 6. Ce que le canal d'observation est devenu

C'est une **propriété du système**, écrite aussi dans `docs/prism/DETERMINISM.md` : le canal
d'observation est une **entrée de la cognition**, pas un fil passif. Une observation fraîche réapplique
une croyance d'entité (confiance, âge), donc une entité qui fait quelque chose devient visible même
immobile, et les agents qui la voient révisent ce qu'ils croient d'elle. C'est la loi du monde demandée :
voir ce qui se passe autour de soi.

**La règle de fraîcheur n'a pas été touchée.** La changer pour amortir l'effet aurait été une règle de
comportement ; elle est refusée. L'effet mesuré est écrit tel quel (§5) : plus d'observations, plus de
commandes, plus de conflits de case, récolte inchangée.

## 7. Question du propriétaire, à trancher

**L'agent doit-il un jour s'appuyer sur cette donnée pour renoncer à un bloc ?** C'est une capacité
offerte, pas une règle : la décision reste la sienne. Aujourd'hui la donnée est publiée et lue dans
l'observation, sans qu'aucune décision ne s'en serve explicitement. Dès qu'un agent s'en servira pour
renoncer, le comportement changera de nouveau et demandera sa propre mesure et son propre re-épinglage.

## 8. Fichiers et commandes

- Code : `prism/Prism.Core/Perception/PerceptionSystem.cs` (`AgentEngagement`, champ `Engagement`),
  `prism/Prism.Core/World/AgentLifecycleSystem.cs` (`EngagementFor`),
  `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` (`ReadEngagement`),
  `prism/Prism.Host/Hosting/PrismHostRuntime.cs` (câblage),
  `prism/Prism.Contracts/ProtocolVersion.cs` (1.1.0),
  `syne/Simulation.Console/Integration/PrismObservationMapper.cs` (attributs `action`, `target*`).
- Contrat : `docs/prism/API_CONTRACTS.md`, `docs/prism/schemas/observation-envelope.schema.json`.
- Run de référence :

```
export LIVEX_SESSION_TOKEN=devtoken
dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll --control-port 8143 \
  --work-dir ".../work" --instance-id rev59 --log-dir ".../logs"
dotnet syne/Simulation.Console/bin/Release/net10.0/Simulation.Console.dll \
  --prism-url http://127.0.0.1:8143 --prism-agents 100 --prism-ticks 500 --prism-seed 7 \
  --prism-content-hash 603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1 \
  --prism-content-dir "D:/LIVEX/prism/content/minimal" \
  --config "D:/LIVEX/configs/simulation/full.json" --headless
```

- Traces **temporaires**, supprimées après relevé : `prism/build/rev59a` … `rev59c`,
  `prism/build/rev59before`.
