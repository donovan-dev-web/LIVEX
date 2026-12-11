# REV-47 — `world.events` : journal du monde (11 décembre 2026)

But : un flux d'événements du monde horodaté au tick, en donnée brute, duquel on reconstitue ce
qui est arrivé sans lire le code.

Contrat d'observabilité **0.8.0 → 0.9.0** (extension additive MINOR). Le contrat SYNE↔PRISM
**ne bouge pas**.

## 1. Forme exacte d'une entrée

Un message `world.events` par tick, **seulement si le tick a produit au moins un fait du monde** :

```json
{"type": "world.events", "runId": "run-7", "tick": 0,
 "events": [
   {"type": "message_sent", "tick": 0, "agentId": "1", "action": "Information",
    "value": {"messageId": 7986975034493154255, "hops": 0, "confidence": 1, "payloadLength": 38}},
   {"type": "group_formed", "tick": 0, "agentId": "3", "value": {"groupId": 1, "size": 4, "...": "..."}}
 ]}
```

Règle de forme, sans exception :

- `type` = `world.events` ; `runId` porté **une fois** par le journal ; `tick` = tick du journal.
- chaque entrée de `events[]` est **l'objet exact** de la trame d'origine : même `type`, mêmes clés
  (`tick`, `agentId`, `targetId`, `action`, `cause`, `value`), mêmes valeurs. Un lecteur qui sait
  lire une trame sait lire une entrée.
- une entrée ne porte **aucun compteur, aucun total, aucune moyenne**. Pour compter, on compte à la
  lecture.
- ordre stable : faits du monde d'abord (`world_delta`), puis communication, groupes, naissances et
  morts, saisons, territoires, livres — dans l'ordre d'émission du tick.

## 2. Types d'événements réunis, et leur origine dans le code

Aucun émetteur n'est créé : **les onze familles qui existaient sont réunies telles quelles.**

| Type d'entrée | Émetteur d'origine | Fichier |
| :-- | :-- | :-- |
| `world_delta` | modifications d'environnement du tick | `ObservabilitySerializer.WorldDeltaEntry` (même charge utile que `WorldDeltaMessage`, sans `runId`) |
| `world.season_changed` | `EventSensor.SeasonChanged` | `Observability/EventSensor.World.cs` |
| `world.territory_membership_changed` | `EventSensor.TerritoryMembershipChanged` | idem |
| `world.book_written`, `world.book_read` | `EventSensor.BookWritten` / `BookRead` | idem |
| `world.construction_placed`, `world.construction_removed` | `EventSensor.ConstructionPlaced` / `ConstructionRemoved` | idem |
| `agent_spawned`, `agent_died` | `EventSensor.AgentSpawned` / `AgentDied` | `Observability/EventSensor.Population.cs` |
| `group_formed`, `group_dissolved`, `group_decision` | `EventSensor.GroupFormed` / `GroupDissolved` / `GroupDecision` | `Observability/EventSensor.Social.cs` |
| `message_sent`, `message_received` | `EventSensor.MessageSent` / `MessageReceived` | `Observability/EventSensor.Communication.cs` |

## 3. Type nouveau : aucun (et pourquoi)

Un **fait du monde sans émetteur** aurait justifié un type. L'audit n'en a trouvé aucun dans SYNE :

- **Réserve de ressource qui baisse** : déjà portée par `action_completed` (`reserve`,
  `reserveConsumed`) — information brute, pas besoin d'un second émetteur.
- **Obstacle posé ou retiré** : `world.construction_placed` / `world.construction_removed` et
  `world_delta`.
- **Croissance de culture, blocs, gisements** : ce sont des faits de l'hôte PRISM, publiés par ses
  propres messages ; SYNE ne les observe pas et n'a pas à les inventer.

Seul type ajouté : le **conteneur** `world.events`. Ce n'est pas un fait, c'est le journal — il ne
fait que réunir.

**Ce qui reste hors du journal, et pourquoi** : `decision_made`, `action_completed`,
`plan_changed`, `production_engagement` et `tick_summary`. Ce sont des traces **par agent et par
tick**, pas des faits du monde ; elles sont déjà émises à part, et les recopier doublerait le
volume sans rien apprendre. (Sur le relevé ci-dessous : 800 `decision_made` et 690
`production_engagement` pour 40 ticks — le journal en aurait fait 1 490 entrées de plus.)

## 4. Relevé réel (40 ticks, 20 agents, graine 7, `full.json`, mode couplé)

| Mesure | Valeur |
| :-- | :-- |
| trames `world.events` | **12** (28 ticks sans fait du monde : aucune trame vide) |
| entrées de journal | **256** : `message_received` 139, `message_sent` 111, `group_formed` 2, `group_decision` 2, `group_dissolved` 2 |
| autres trames du même run | `snapshot` 40, `tick_summary` 40, `decision_made` 800, `production_engagement` 690, `plan_changed` 38 |

Aucune naissance, mort, saison, bascule de territoire ni livre sur ces 40 ticks : rien d'autre
n'entre dans le journal, et c'est normal.

## 5. Coût en volume (honnête)

Le journal **duplique** les faits du monde du tick : une trame de plus, de la taille des faits de
ce tick. Sur un tick avec 20 messages, cela fait environ l'équivalent des 20 trames déjà émises.
Le coût est donc **proportionnel aux faits du monde**, il ne touche pas les traces par agent, et il
est nul sur un tick sans fait (aucune trame vide). Aucun gain de tick n'est promis ni mesuré.

Pour supprimer la duplication, il faudrait n'émettre **que** le journal et retirer les trames
individuelles — c'est un retrait de contrat, donc une décision qui appartient au propriétaire (§7).

## 6. Empreintes

| Empreinte | Avant | Après | Mouvement |
| :-- | :-- | :-- | :-- |
| Empreinte couplée (40 ticks, graine 7, 20 agents) | `8f093e3e202fc937` | `8f093e3e202fc937` | **aucun** |
| Empreinte couplée (500 ticks, graine 7, 100 agents) | `a9726c172c197cf7` | `a9726c172c197cf7` | **aucun** |

Rien ne change dans la trajectoire : le journal est une **copie de trames déjà construites**,
ajoutée après elles. Aucun état n'est lu plus tôt, aucun tirage PRNG, aucune décision.

## 7. Décisions prises ce soir, et questions qui appartiennent au propriétaire

Décisions :

1. `world.events` est un **message**, pas un type de fait : les entrées gardent leur type d'origine.
2. Une trame **par tick**, et **seulement** si le tick a au moins un fait — jamais de trame vide.
3. Le journal reprend **exactement** l'objet de la trame d'origine : une seule forme à connaître,
   aucune divergence possible entre la trame et l'entrée.
4. `runId` est porté **une fois** par le journal, pas dans chaque entrée.
5. Les traces par agent et par tick restent **hors** du journal (volume sans information).
6. Aucun nouveau type de fait : l'audit n'a trouvé aucun fait du monde sans émetteur.
7. L'ordre est celui de l'émission, et `world_delta` vient en tête : un lecteur qui rejoue le
   journal voit d'abord l'état du monde, puis ce qui s'y est passé.

Questions pour le propriétaire :

1. **Double émission** : garder la trame individuelle **et** l'entrée de journal (choix actuel,
   volume doublé pour les faits du monde), ou ne garder que le journal et retirer les trames
   individuelles (retrait de contrat, à décider) ?
2. **Périmètre** : faut-il un jour mettre aussi les traces par agent dans le journal, au prix du
   volume, pour n'avoir qu'un seul flux à lire ?
3. **ECHOS** : le journal est lu par le launcher et les rapports, comme les autres trames ; le
   modèle ECHOS s'écrira à la refonte V3, comme pour REV-46.
