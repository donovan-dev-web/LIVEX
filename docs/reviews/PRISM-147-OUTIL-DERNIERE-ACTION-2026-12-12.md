# PRISM-147 — L'outil de la dernière action réussie

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2` — aucune PR
**Contrat** : `1.2.0` (fil, document, schémas) — addition seule sur la `1.1.0`
**Base de mesure** : 500 ticks, pack `minimal`, graine 7, 100 agents (même base que REV-61)

---

## 1. Ce qui est publié, au nom exact

Dans l'état de soi de l'enveloppe d'observation :

```json
"self": {
  "position": { … }, "inventory": [ … ], "sheltered": false,
  "onPath": true, "night": false, "masteries": [],
  "lastToolUse": { "toolItemTypeId": 12, "tick": 340 }
}
```

- Élément : **`lastToolUse`**.
- Champs : **`toolItemTypeId`** (`ushort`, l'identifiant d'objet du registre des items — le même que
  `inventory[].itemTypeId` et que `kind` des commandes, donc **aucune nomenclature nouvelle**) et
  **`tick`** (le tick de l'action, `long`).
- Rien d'autre : pas d'historique, pas de compteur, pas de durée, pas d'agrégat, pas de nom d'action.

## 2. Où il est émis

Chaîne complète, du fait au fil :

| Étage | Fichier | Ce qu'il fait |
| :-- | :-- | :-- |
| 1. L'outil réellement pris | `prism/Prism.Core/Actions/BlockActionSystem.cs`, `CraftingSystem.cs`, `CropActionSystem.cs` | les trois résultats d'action portent `ToolItemTypeId` : le meilleur outil porté pour `Miner`, l'outil de la recette pour `Fabriquer`, la houe pour `Labourer`. `null` quand l'action n'a pris aucun outil (mains nues, `Poser`, `Recolter`, `Planter`, transferts, `Aller`, `Incarner`) |
| 2. Le résultat de commande | `prism/Prism.Host/Ticking/WorldCommandHandler.cs` | `CommandExecutionResult.ToolItemTypeId`, hors charge utile — un client `1.1.0` n'en voit rien |
| 3. Le jugement unique | `prism/Prism.Host/Ticking/CommandDispatchPhase.cs` → `RecordToolUse` | `Succeeded` **et** non `Deferred` **et** un outil nommé → un appel. Deux chemins seulement : l'exécution directe et la résolution de l'action différée |
| 4. L'état de l'agent | `prism/Prism.Core/World/AgentLifecycleSystem.cs` → `RecordSuccessfulToolUse`, `AgentBody.LastToolUse` | retient le fait ; il entre dans le **checkpoint v4** |
| 5. Le fil | `prism/Prism.Core/Perception/PerceptionSystem.cs` → `SelfObservation.LastToolUse` | `Observe` le reçoit par `AgentLifecycleSystem.ObserveAgents`, `JsonIgnore(WhenWritingNull)` |

Le câblage est posé à un seul endroit : `prism/Prism.Host/Hosting/PrismHostRuntime.cs` passe
`onToolUse: agentLifecycleSystem.RecordSuccessfulToolUse` au dispatch.

## 3. Le mot « réussie » a une définition, et une seule

`CommandExecutionResult.Succeeded == true` **et** `Deferred == false`. C'est le seul endroit du code
qui juge une commande, et `RecordToolUse` s'y branche — il ne rejuge rien, il ne relit pas la
commande pour deviner. Trois conséquences, toutes testées :

- un **refus** ne publie rien (ni `tool_tier_insufficient`, ni `not_perceived`, ni `agent_busy`) ;
- une action **planifiée** (`Miner` à durée, `Fabriquer` à établi…) ne publie rien **au dispatch** :
  elle publie au tick de sa **résolution**, quand l'effet a réellement eu lieu ;
- une action **à mains nues** réussit sans outil, donc ne publie aucun outil.

## 4. Quand aucune action n'a réussi : l'élément est omis

Il n'y a **jamais** de zéro conventionnel, jamais d'objet vide, jamais de valeur inventée :
`lastToolUse` est absent du JSON tant qu'une action réussie n'a pas employé un outil. C'est une
**seconde** omission dans `self`, avec un sens différent de celle de `masteries` :

| Absence | Ce qu'elle veut dire |
| :-- | :-- |
| `masteries` absent | l'hôte tourne **sans** système de maîtrise : « non publié » |
| `lastToolUse` absent | aucune action réussie n'a encore **pris** d'outil : « rien à dire encore » |

Le fait ne se périme pas tout seul : un tick qui passe ne change ni l'outil ni son tick, et une
réussite plus récente remplace la précédente — il n'y a pas d'historique
(`PerceptionSystemTests.LastToolUseIsOmittedUntilAToolActionSucceedsAndThenPublished`).

## 5. Où il est consommé côté SYNE — et pourquoi pas

**Trois gestes sur quatre sont faits. Le quatrième ne l'est pas, et voici pourquoi.**

SYNE lit aujourd'hui trois éléments de `self` dans `PrismObservationMapper` / `Program.cs`, et
chacun alimente une décision : `position` (déplacement), `inventory` (manger, recettes),
`sheltered` (abri). Ce n'est pas le cas des clés ajoutées le 12 décembre : `onPath`, `night` et
`masteries` ne sont lus par **aucune** ligne de `syne/`. Le nouveau fait est dans la même situation,
et pire pour l'usage : SYNE décide **ce qu'il envoie**, donc il sait déjà ce qu'il a demandé. Ce qui
lui manque est un **accusé** (« ma commande a-t-elle abouti ? »), et cet accusé existe déjà :
`PrismCoupledRunner` attribue les événements `action_completed` / `action_failed` à la commande
envoyée (`AttributeFailures`). Écrire un quatrième consommateur qui range `lastToolUse` dans un
dictionnaire lu par personne aurait produit de l'état mort — exactement ce que
`MODIFIER-LE-CODE.md` appelle une clé morte. Le geste est donc **refusé, pas simulé** : rien n'est
ajouté côté SYNE pour l'instant, et aucune règle n'est écrite nulle part.

Ce qu'il faudrait pour le consommer utilement, et qui n'est **pas** demandé ici : une attribution
(nom d'action ou `commandId`), c'est-à-dire plus que « une action, son outil, son tick ».

## 6. Contrat et schémas

- `ProtocolVersion.Current = 1.2.0` (`prism/Prism.Contracts/ProtocolVersion.cs:16`), en-tête et
  historique de `API_CONTRACTS.md`, `CONTRAT-VERSIONS.md` (nouvelle ligne `1.2.0`, `1.1.0` requalifiée
  en remplacée), `CHIFFRES-CANONIQUES.md`, `MODIFIER-LE-CODE.md` (neuf éléments d'état de soi).
- `$id` des **cinq** schémas porté à `1.2.0` dans le même passage.
- **Le défaut de la fusion est corrigé** : `docs/prism/schemas/tick-request.schema.json` portait
  `1.0.0` quand les quatre autres disaient `1.1.0`. Rien ne lisait cette valeur : `git grep -F
  "tick-request.schema.json"` ne rend que le fichier lui-même (son `$id`) et aucune ligne de code,
  de script, de CI ou de test. Seule `tick-result.schema.json` le cite, par un `$ref` de fichier
  voisin, insensible au numéro.
- `lastToolUse` est décrit dans `observation-envelope.schema.json` (objet à deux champs requis,
  `additionalProperties: false`, absent de la liste `required` de `self`).

## 7. Empreinte couplée : elle n'a pas changé

**`c6b35eeb37ee0a71`** — deux exécutions complètes (500 ticks, `minimal`, graine 7, 100 agents),
identiques entre elles **et** identiques à l'empreinte d'avant ce changement
(`REV-61` : `c6b35eeb37ee0a71`). Compteurs identiques : 50 000 observations positionnées, 15 196
déplacements, 100/100 esprits, 4 350 commandes, prélèvements `log` 85 / `stone` 13, fabrications 170.

C'est le résultat attendu, et il faut le dire clairement : **la prédiction « l'empreinte va changer »
est fausse pour cette pièce.** L'empreinte couplée mesure une trajectoire (positions, besoins,
décisions) ; l'élément ajouté est un fait que personne ne lit, donc aucune décision ne bouge. La
même chose s'était produite pour la croyance d'autrui de REV-60. Une empreinte qui aurait bougé
aurait signalé un changement de comportement qui n'existe pas.

Limite de la mesure, dite telle quelle : le run de 500 ticks n'est pas instrumenté pour **compter**
les apparitions de `lastToolUse`. L'émission est prouvée autrement, bout en bout et sur le vrai
câblage : `Prism.Host.Tests/ToolChainHostTests` mine un bloc avec une pioche réellement fabriquée et
lit, dans la trame d'observation du tick de résolution, `self.lastToolUse.toolItemTypeId` égal à
l'identifiant de `stone_pickaxe` et `tick` égal à ce tick.

## 8. La question : un agent peut-il savoir qu'une action a réussi sans son propre code ?

**Non, pas celle-là.** Voici ce que l'observation seule permet et ne permet pas :

- **Ce qu'elle affirme** : « un outil a servi, à tel tick ». C'est un fait daté, vérifiable sans
  rien connaître d'autre.
- **Ce qu'elle n'affirme pas** : *quelle* action, *quelle* commande, ni si l'action était la sienne.
  L'élément ne porte ni nom d'action ni `commandId` — c'est la consigne : « une action, son outil,
  son tick. Rien de plus ». Sans ce lien, un lecteur ne peut pas attribuer le fait à une décision.
- **Ce qu'elle tait** : une action réussie **sans outil** (marcher, manger, déposer) ne publie rien
  du tout. Donc « une action a réussi » n'est pas même observable en général : seulement « une action
  **outillée** a réussi ».
- **Ce qui reste dans le code de l'agent** : la corrélation entre son tick de commande et ce tick-là,
  donc la réponse à « est-ce **ma** récolte ? ». Cette corrélation est du bookkeeping, pas de
  l'observation.

Réponse courte : l'observation donne **l'existence et la date d'un usage d'outil**, pas
**l'attribution d'un succès**. Un agent qui veut savoir que *son* action a réussi doit encore le
tenir lui-même — ce que SYNE fait déjà par les événements `action_completed` / `action_failed`.

## 9. Tests

**PRISM 582 → 588** (Architecture 9, Contracts 25, Core 268, Viewer 100, Content 63, Bots 24,
Host 99), tous verts, sans qu'aucune valeur épinglée soit retouchée.

| Test | Ce qu'il fixe |
| :-- | :-- |
| `PerceptionSystemTests.LastToolUseIsOmittedUntilAToolActionSucceedsAndThenPublished` | omission avant, publication après, persistance dans le temps, remplacement par une réussite plus récente, forme JSON exacte |
| `PerceptionSystemTests.LastToolUseSurvivesACheckpoint` | le fait survit à `CaptureState` / `RestoreState` |
| `LastToolUseDispatchTests.SuccessfulToolActionPublishesItsToolAndTick` | succès immédiat → un appel, avec agent, outil et tick |
| `LastToolUseDispatchTests.RefusedActionPublishesNothing` | refus → rien |
| `LastToolUseDispatchTests.ScheduledActionPublishesOnlyWhenItResolves` | action planifiée → rien au dispatch |
| `LastToolUseDispatchTests.SuccessfulActionWithoutAToolPublishesNothing` | succès sans outil → rien |
| `BlockActionSystemTests` (2 assertions ajoutées) | le noyau nomme l'outil pris, et n'en nomme aucun à mains nues |
| `ToolChainHostTests` (assertions ajoutées) | émission bout en bout, sur le vrai runtime, au tick de résolution |
| `MoveOrderTests.RestoreRefusesAnOlderCheckpointVersion` (renommé) | une v3 est refusée : le checkpoint passe en v4 |
| `ProtocolContractTests` | `Current` vaut `1.2.0` |

Garde-fou documentaire : `Aucun écart bloquant. 255 dette(s) signalée(s) hors pages normatives.`
(code 0, niveau inchangé). Suite SYNE : voir le compte du rapport de poussée — aucune ligne de
`syne/` n'est touchée par cette pièce.

## 10. Ce qui n'est pas fait, et pourquoi

- **Le consommateur SYNE** (§ 5) : sans attribution, il n'aurait aucune décision à alimenter.
- **L'historique, le compteur, la durée, l'agrégat** : hors demande, et hors du sens de la pièce.
- **L'outil en main** : toujours non publié, et la phrase du contrat qui le dit reste vraie ;
  `lastToolUse` est un fait passé, pas un état présent. La doc distingue maintenant explicitement
  les deux pour qu'on ne lise pas l'un comme l'autre.
