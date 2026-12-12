# REV-58 — Publier l'action et la cible d'un agent dans l'observation

**Date** : 12 décembre 2026.
**Nature** : tentative de loi du monde, **mesurée puis retirée**. Aucun code gardé, aucun seuil, aucun
contenu de pack.
**Périmètre** : 500 ticks couplés, pack `minimal`, graine 7, 100 agents, `configs/simulation/full.json`.
**Empreinte de référence** : `72518191ed201e19` (inchangée après retrait, vérifiée le 12 décembre 2026).

---

## 1. Résumé

La donnée manquait bien : PRISM sait ce que fait un agent, SYNE ne reçoit que sa position. Le chemin
naturel existe et une seule source suffit. Mais **la pièce ne tient pas son propre critère** : dès que
l'action entre dans l'entrée d'agent de l'observation, PRISM publie un `Changed` de plus pour un agent
qui ne bouge pas, et SYNE réapplique chaque observation d'entité à sa croyance — confiance et âge
changent, et les trajectoires avec. L'empreinte est passée de `72518191ed201e19` à `6cc161b0b9914bc8`
alors que le champ publié **n'est lu par personne**. Le code a été retiré, l'empreinte est revenue
exactement à sa valeur, et la décision revient au propriétaire (§7).

## 2. Où l'information est produite

Elle existe déjà, à deux endroits, et sous aucun autre nom :

| Ce que fait l'agent | Source unique | Preuve |
| :-- | :-- | :-- |
| Une action différée en vol (minage 80 ticks, fabrication, échange) | `CommandDispatchPhase._pending` : `PendingAction(CommandId, Kind, AgentId, StartedTick, ResolveTick, Payload)` | `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` |
| Un déplacement en cours | `AgentLifecycleSystem._moveOrders` : `MoveOrderState(CommandId, Target, Start, Steps, NextStep)` | `prism/Prism.Core/World/AgentLifecycleSystem.cs` |
| Les conflits de case (métriques seulement) | `ConflictTraces` : « kept for the metrics only » | `prism/Prism.Host/Ticking/ConflictTraces.cs` |

Rien ne duplique cet état : `_pending` est la table que la résolution consomme, `_moveOrders` celle que
`AdvanceMoveOrders` fait avancer. La donnée publiée est une **lecture** de ces deux tables, jamais une
copie : `ReadEngagement(agentId)` lit `_pending`, `EngagementFor(agentId)` lit l'ordre de déplacement si
aucune action différée n'est en vol. Aucun état nouveau n'est créé.

Cibles lues dans les charges utiles existantes : `target` (case) pour `Miner`/`Recolter`, `station`
(case) pour `Fabriquer` à établi, `recipientAgentId` (agent) pour `Echanger`.

## 3. Comment l'information circulerait

Le chemin normal, sans champ parallèle :

```
CommandDispatchPhase._pending ──┐
                                ├─> AgentLifecycleSystem.EngagementFor(agentId)
AgentLifecycleSystem._moveOrders┘            │
                                             ▼
                    PerceptionEntry(Kind=Agent, …, Engagement = AgentEngagement(Action, Target?, TargetAgentId))
                                             │  (égalité de l'entrée : un changement d'action seule = `Changed`)
                                             ▼
                    ObservationEnvelope.changes  →  PrismObservationMapper  →  Observation("entity")
                                             │        attributs : action, targetX/Y/Z, targetAgentId
                                             ▼
                    SYNE CognitionPipeline.ApplyExternalObservations
```

Le contrat : `engagement` est un champ **facultatif** de l'entrée, omis du JSON quand il est nul (une
entrée de bloc ne paie rien), déclaré au schéma `observation-envelope`, et la version du protocole
passait de `1.0.0` à `1.1.0` en une seule passe (champ additif, un lecteur 1.0.0 ignore ce qu'il ne
connaît pas).

## 4. La mesure

Trois variantes, même run, même graine, builds Release :

| Variante | Contenu | Empreinte | Conflits | Remplacements |
| :-- | :-- | :-- | --: | --: |
| Référence | sans le champ | `72518191ed201e19` | 1 269 | 6 |
| A | champ dans l'entrée + mapping SYNE + version 1.1.0 | `6cc161b0b9914bc8` (×2) | 1 844 | 14 |
| B | champ seul, SYNE inchangé (mapping retiré) | `6cc161b0b9914bc8` | 1 844 | 14 |
| C | champ seul + règle « une position déjà crue n'est pas rafraîchie » | `1b0b1ce054110cb2` (×2) | 1 288 | 9 |

La production est identique dans les quatre cas : `log` 85, `stone` 13, fabrications 170, refus de
récolte (a) 7 / (b) 6, chaînes 0. Ce sont les **trajectoires** qui diffèrent : le write-back de C compte
`Socialize=26180` contre `26899` en référence, et les cibles écartées passent de 56 à 44.

### La trame réelle

Sonde temporaire (retirée) : une enveloppe d'observation sérialisée par le chemin normal, au tick 5,
observateur 93, trois agents distincts avec une action et une cible :

```
agent 89 | action Aller | target {x=237, y=227, z=32} | targetAgentId 0
agent 95 | action Miner | target {x=221, y=241, z=31} | targetAgentId 0
agent 97 | action Aller | target {x=218, y=242, z=31} | targetAgentId 0
```

Entrée brute telle qu'elle part sur le fil (`protocolVersion 1.1.0`) :

```json
{"change":1,"entry":{"kind":2,"x":220,"y":240,"z":31,"id":95,"materialId":0,"state":0,
 "itemTypeId":0,"quantity":0,"tagMask":0,"siteId":null,"workRequired":0,
 "engagement":{"action":"Miner","target":{"x":221,"y":241,"z":31},"targetAgentId":0}}}
```

La donnée est bien formée, fraîche, et nommée dans le vocabulaire du projet : un agent (95), une action
(`Miner`), une cible (la case `221,241,31`). Le problème n'est pas la donnée : c'est ce que son flux fait
à la cognition qui la reçoit.

Deux enseignements que la mesure sépare :

- **A = B** : le mapping SYNE (les attributs `action`, `targetX/Y/Z`) n'est pour rien dans le
  déplacement de l'empreinte. Le champ est inerte ; c'est le **flux** qui a changé.
- **C ≠ référence** : la règle de déduplication n'est pas neutre non plus. Elle frappe aussi des
  réobservations légitimes (même case, déplacement intra-case), donc elle change le comportement au
  lieu de le laisser intact.

## 5. Pourquoi l'empreinte bouge

L'entrée d'agent participe au diff de perception (`CollectChanges` compare l'entrée entière). Un agent
qui mine reste immobile 80 ticks : sa position ne change pas, mais son action si. L'entrée diffère donc,
et PRISM publie un `Changed` qui n'existait pas avant. SYNE applique **chaque** observation d'entité à
sa croyance de position (`Beliefs.ApplyObservation`), qui rafraîchit confiance et âge. Le choix de cible
en dépend, les décisions suivent, et le monde change — sans qu'aucune règle de comportement n'ait été
écrite.

Autrement dit : **le canal d'observation n'est pas un fil passif, c'est une entrée de la cognition.** Le
monde ne peut pas dire « cet agent mine ce bloc » plus souvent sans que ses voisins révisent leurs
croyances plus souvent.

## 6. Ce qui a été retiré

Retirés, arbre propre, aucun code « au cas où » :

- `prism/Prism.Core/Perception/PerceptionSystem.cs` : `AgentEngagement`, champ `Engagement` de
  `PerceptionEntry`, source d'engagement passée à `Observe`.
- `prism/Prism.Core/World/AgentLifecycleSystem.cs` : `DeferredEngagement`, `EngagementFor`.
- `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` : `ReadEngagement`, `TryReadCell`.
- `prism/Prism.Host/Hosting/PrismHostRuntime.cs` : le câblage.
- `prism/Prism.Contracts/ProtocolVersion.cs` : retour à `1.0.0` (pas de champ, pas de version).
- `syne/Simulation.Console/Integration/PrismObservationMapper.cs` : le mapping des attributs.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs` : la règle de déduplication.

Run de vérification après retrait : `72518191ed201e19`, `stone` 13, `log` 85, conflits 1 269,
remplacements 6 — l'état exact d'avant la pièce.

## 7. La décision qui revient au propriétaire

Trois chemins, aucun ne se prend dans cette pièce :

1. **Publier et accepter le changement** : le champ reste, l'empreinte est re-épinglée à
   `6cc161b0b9914bc8`, et on assume que le monde bouge (croyances plus fraîches, cibles un peu
   différentes). Coût : un pin qui change, et la fin de la règle « cette pièce ne change aucune
   décision ».
2. **Changer la règle de fraîcheur volontairement** : décider qu'une observation qui répète une
   position déjà crue ne rafraîchit pas la croyance. Mesuré non neutre tel quel (`1b0b1ce054110cb2`) :
   c'est une **règle de comportement**, pas une loi du monde, et elle demande sa propre mesure et son
   propre re-épinglage.
3. **Publier seulement sur les entrées déjà émises** (champ hors du diff) : inertie par construction,
   mais la donnée est périmée — un agent qui mine 80 ticks sur place n'est jamais republié. Donnée morte,
   refusée.

## 8. La question du propriétaire, à trancher

**L'agent doit-il un jour s'appuyer sur cette donnée pour renoncer à un bloc ?** C'est une capacité
offerte, pas une règle : la décision reste la sienne. Mais il faut savoir si on va jusque-là — parce que
la réponse change la pièce : tant que la donnée n'est que publiée, elle doit rester inerte et l'empreinte
ne doit pas bouger ; dès qu'un agent s'en sert pour renoncer, le comportement change, l'empreinte est
re-épinglée, et il faut mesurer ce que le renoncement coûte et rapporte.

## 9. Fichiers et commandes

- Rapport : ce fichier. Constat amont : `docs/reviews/CONSTAT-COORDINATION-2026-12-12.md`.
- Run de référence (identique aux pièces précédentes) :

```
export LIVEX_SESSION_TOKEN=devtoken
dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll --control-port 8143 \
  --work-dir ".../work" --instance-id rev58 --log-dir ".../logs"
dotnet syne/Simulation.Console/bin/Release/net10.0/Simulation.Console.dll \
  --prism-url http://127.0.0.1:8143 --prism-agents 100 --prism-ticks 500 --prism-seed 7 \
  --prism-content-hash 603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1 \
  --prism-content-dir "D:/LIVEX/prism/content/minimal" \
  --config "D:/LIVEX/configs/simulation/full.json" --headless
```

- Traces **temporaires**, supprimées après relevé : `prism/build/rev58a` … `rev58j`.
- Sonde de trame : `LIVEX_OBS_PROBE=<fichier>` (temporaire, retirée avec le code) écrivait l'enveloppe
  sérialisée de la première observation voyant trois agents distincts avec une action.
