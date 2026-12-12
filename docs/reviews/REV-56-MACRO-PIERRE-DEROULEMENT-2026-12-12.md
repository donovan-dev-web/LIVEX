# REV-56 — Déroulement des macros de récolte de pierre

**Date** : 12 décembre 2026.
**Nature** : observation seule. Aucun comportement modifié, aucune constante touchée.
**Périmètre** : 500 ticks couplés, pack `minimal`, graine 7, 100 agents.
**Référence** : empreinte couplée `a9726c172c197cf7`, identique à REV-43 et REV-46.

---

## 1. Résumé

La macro de pierre n'échoue pas : elle est **délogée**. Sur 26 dispatchs de pierre, 24 voient leur
action différée `Miner` **remplacée par une commande `Aller` du même agent**, avant sa résolution.
L'action perdue n'est jamais résolue, la macro attend une réponse qui n'arrive plus, puis elle
expire à 300 ticks (`macro_stalled`).

La corrélation est complète :

| Cas | Nombre | Résultat |
| --- | --- | --- |
| `Miner` remplacé par `Aller` | 24 | 24 abandons à 300 ticks, 0 pierre |
| `Miner` non remplacé | 2 | 2 réussites, 2 pierres |

Aucune autre cause n'est nécessaire pour expliquer les 24 abandons.

## 2. Le run de référence

Reproduit deux fois (une avec les sondes existantes, une avec la sonde de remplacement ajoutée) :

- empreinte couplée **`a9726c172c197cf7`** dans les deux exécutions, identique au relevé REV-43 ;
- prélèvements `log:85;stone:2`, fabrications 170, refus (a) 7 / (b) 6, 100/100 esprits ;
- `prism_overwritten_pending_actions_total 24`, `prism_cell_conflicts_total 1437` ;
- `macro_step_deferred=307` (137 `Miner` + 170 `Fabriquer`), `macro_step_completed=294`.

Les deux fichiers `/metrics` sont identiques octet pour octet. La sonde ajoutée ne change rien
(section 6).

## 3. Le déroulement réel, tick par tick

### 3.1 Ce que fait la macro

`MacroActionTickPhase` demande les étapes au plan : `Move`, puis `Mine`, puis `Take`.
`Mine` est une **action différée** : `CommandDispatchPhase.Schedule` l'enregistre pour une échéance
future ; pour la pierre, la durée réelle est de **80 ticks**.

**Piège de lecture** : la trace `[macro-deferred-sched]` imprime `resolveTick=context.Tick + 1`.
C'est une valeur de trace littérale. L'échéance réelle vient du payload (`busyUntilTick`).

### 3.2 Agent 16 — réussite (dispatch 90)

```
tick  90  [macro]              next step Mine at { X = 98, Y = 66, Z = 35 }
tick  90  [macro-deferred-sched] scheduled Miner cmdId=macro:16:90:Miner
tick 170  [macro-deferred]      kind=Mine succeeded=True completed=True
tick 171  [prod]                OK GatherProductionCommand
```

80 ticks entre la planification et la résolution. Aucune commande concurrente n'est partie pendant
ces 80 ticks. La pierre est prélevée.

### 3.3 Agent 43 — réussite, puis échec sur le dispatch suivant

```
tick  86  scheduled Miner cmdId=macro:43:86:Miner
tick 166  kind=Mine succeeded=True completed=True
tick 167  [prod] OK GatherProductionCommand          → 1re pierre
tick 168  scheduled Miner cmdId=macro:43:168:Miner   → 2e dispatch
tick 171  macro:43:168:Miner remplacé par syne:171:43:Aller   (3 ticks plus tard)
tick 468  [prod] KO GatherProductionCommand reason=macro_stalled
```

Le même agent réussit quand rien ne le déloge, et échoue quand une commande le déloge. C'est le
cas le plus net : la seule variable qui change est le remplacement.

### 3.4 Agent 23 — le cas avec déplacement (dispatch 61)

```
tick  61  [macro]  next step Move at { X = 100, Y = 66, Z = 35 }  depuis 100,61,35
tick  61..68  [macro-walk] 7 ticks de marche, 1 case par tick (distance 6)
tick  69  [macro-deferred-sched] scheduled Miner cmdId=macro:23:69:Miner
tick 107  macro:23:69:Miner remplacé par syne:107:23:Aller      (38 ticks plus tard)
tick 361  [prod] KO GatherProductionCommand reason=macro_stalled
```

C'est le seul dispatch non accepté sur place : distance 6, 7 ticks de marche, puis `Mine` comme les
autres. Le déplacement n'explique rien : l'action différée part quand même, et elle est délogée
comme les 23 autres.

### 3.5 Les 24 cas

| agent | dispatch | distance | `Mine` | remplacé | par | abandon | attente |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 23 | 61 | 6 | 69 | 107 | `Aller` | 361 | 254 |
| 26 | 73 | 0 | 73 | 100 | `Aller` | 373 | 273 |
| 43 | 168 | 0 | 168 | 171 | `Aller` | 468 | 297 |
| 36 | 95 | 0 | 95 | 144 | `Aller` | 395 | 251 |
| 47 | 95 | 0 | 95 | 150 | `Aller` | 395 | 245 |
| 11 | 96 | 0 | 96 | 109 | `Aller` | 396 | 287 |
| 5 | 97 | 0 | 97 | 165 | `Aller` | 397 | 232 |
| 41 | 101 | 0 | 101 | 129 | `Aller` | 401 | 272 |
| 17 | 110 | 0 | 110 | 123 | `Aller` | 410 | 287 |
| 59 | 111 | 0 | 111 | 171 | `Aller` | 411 | 240 |
| 37 | 116 | 0 | 116 | 150 | `Aller` | 416 | 266 |
| 40 | 122 | 0 | 122 | 150 | `Aller` | 422 | 272 |
| 31 | 123 | 0 | 123 | 169 | `Aller` | 423 | 254 |
| 39 | 123 | 0 | 123 | 131 | `Aller` | 423 | 292 |
| 33 | 124 | 0 | 124 | 147 | `Aller` | 424 | 277 |
| 45 | 125 | 0 | 125 | 145 | `Aller` | 425 | 280 |
| 51 | 131 | 0 | 131 | 171 | `Aller` | 431 | 260 |
| 4 | 132 | 0 | 132 | 166 | `Aller` | 432 | 266 |
| 10 | 132 | 0 | 132 | 170 | `Aller` | 432 | 262 |
| 34 | 135 | 0 | 135 | 171 | `Aller` | 435 | 264 |
| 63 | 136 | 0 | 136 | 167 | `Aller` | 436 | 269 |
| 18 | 141 | 0 | 141 | 150 | `Aller` | 441 | 291 |
| 12 | 154 | 0 | 154 | 171 | `Aller` | 454 | 283 |
| 30 | 155 | 0 | 155 | 160 | `Aller` | 455 | 295 |

Lecture : **25 dispatchs sur 26 partent sur place** (distance 0), **24 sur 26 sont délogés**, et
**chaque délogement produit un abandon**.

## 4. La cause probable

### 4.1 Énoncé

Pendant qu'un `Miner` est en attente, le write-back de SYNE continue d'émettre les autres désirs de
l'agent. Une commande `Aller` vers la cible de ce désir part alors dans PRISM. `CommandDispatchPhase`
ne garde **qu'une action différée par agent** : la nouvelle entrée remplace la précédente, qui est
**jetée sans être résolue**. La macro attend une résolution qui n'arrivera jamais, puis expire à
300 ticks.

### 4.2 Où, dans le code

- `prism/Prism.Host/Ticking/CommandDispatchPhase.cs`, `Schedule` : `_pending` est un dictionnaire
  **par agent** ; en cas de doublon, `RecordOverwrittenPendingAction()` est appelé puis l'entrée est
  écrasée. L'ancienne action n'est ni résolue, ni signalée à la macro.
- `syne/Simulation.Console/Program.cs` : le write-back émet une commande par décision traduisible.
  La déduplication (`lastCommands`) compare la commande à la **dernière commande émise par SYNE pour
  cet agent**, ou la réémet après `PrismCommandRefreshTicks = 30` (ligne 42). Elle **ignore les
  commandes internes de PRISM** : `macro:<agent>:<tick>:Miner` n'a jamais été émise par SYNE, donc
  elle ne bloque rien.
- `syne/Simulation.Console/Integration/PrismDecisionCommandMapper.cs` : tout désir non `Produce`
  avec une cible devient `Aller` vers `target` (ligne 243). Les désirs `Produce` sortent plus tôt
  (`Program.cs`, branche `DesireKind.Produce`) et ne passent jamais par ce chemin.

### 4.3 Ce qui est exclu, avec preuve

- **La perception** : 26/26 dispatchs acceptés (`result=ok`), bloc perçu 26/26 (`view=1`,
  `perceived=16`).
- **Le déplacement** : 25 dispatchs sur 26 partent à distance 0. L'agent 23, seul à marcher
  (7 ticks), est délogé comme les autres.
- **La recherche de source (`prospect-`)** : les 24 remplacements portent tous l'identifiant
  `syne:<tick>:<agent>:Aller`, aucun `syne:<tick>:<agent>:prospect-<item>`. Ce n'est donc pas le
  repli de prospection qui déloge la macro.
- **Le désir `Produce`** : il ne peut pas produire d'`Aller` (branche dédiée, `continue`). Le
  remplacement vient d'un **autre désir** de l'agent.
- **La cadence de rafraîchissement seule** : le délai `Mine → Aller` a une médiane de 29,5 ticks
  (proche de 30), mais il va de **3 à 68 ticks**. Ce n'est donc pas seulement le rafraîchissement
  périodique : c'est aussi le **changement de cible** d'un autre désir, qui émet immédiatement.

### 4.4 Ce que la trace ne dit pas

La trace nomme la commande remplaçante, pas le **désir** qui l'a produite. `Socialize` et `Explore`
produisent tous deux un `Aller` : je ne peux pas dire lequel des deux a délogé chaque macro. Cette
information demanderait une sonde de plus.

## 5. Le gain si le verrou tombait

Mesuré sur les traces, sans simuler de monde corrigé : on compte ce que les 24 macros ont perdu.

| Grandeur | Aujourd'hui | Sans le remplacement | Écart |
| --- | --- | --- | --- |
| Unités de pierre prélevées | 2 | au plus 26 | **+24 (×13)** |
| Dispatchs de pierre aboutis | 2 / 26 | au plus 26 / 26 | +24 |
| Abandons `macro_stalled` (pierre) | 24 | 0 | −24 |
| Agents bloqués 300 ticks | 24 | 0 | −24 |
| Attente perdue, en agent-ticks | 6 469 | 0 | **−6 469** |
| Attente perdue, part du run | 12,9 % (sur 50 000 agent-ticks) | 0 | −12,9 pt |

Détail de l'attente par macro : médiane **270,5 ticks**, minimum 232, maximum 297. Le délai
`Mine → Aller` va de 3 à 68 ticks (médiane 29,5) : la macro perd en moyenne 30 ticks d'action plus
270 ticks d'attente inutile avant l'abandon.

**Réserve honnête** : « au plus 26 » et non « 26 ». Les 24 `Miner` délogés auraient dû se résoudre
au bout de 80 ticks ; les deux cas non délogés se sont bien résolus (agent 16 à +80, agent 43 à
+80). Rien dans les traces ne montre une autre cause qui les aurait arrêtés, mais je ne le prouve
pas sans exécuter un monde corrigé, ce que la consigne interdit.

**Le gain n'est pas une chaîne terminée.** La recette `make_stone_head` demande **2 pierres dans un
seul inventaire**, et `craft_stone_pickaxe` demande `handle` + `stone_head` à un établi. Les 2
pierres d'aujourd'hui sont portées par **deux agents différents** (agent 16 et agent 43), donc
aucun ne peut fabriquer la tête. Ouvrir le verrou rendrait 26 unités à 26 agents, ce qui ne suffit
pas, à soi seul, à faire tenir 2 pierres dans un même inventaire. Le verrou de la récolte et le
verrou de la chaîne sont deux choses distinctes : ce rapport mesure le premier.

## 6. La sonde ajoutée, et pourquoi elle ne change rien

Le compteur `prism_overwritten_pending_actions_total` dit **combien de fois** une action différée est
remplacée. Il ne dit pas **qui remplace qui**, et c'est exactement ce que REV-56 devait nommer.

J'ai donc ajouté une sonde de diagnostic, sur le modèle de `LIVEX_STONE_PROBE` déjà présent :

- `prism/Prism.Host/Ticking/PendingActionProbe.cs` (nouveau) : écrit une ligne
  `W tick=.. agent=.. replaced=.. replacedId=.. by=.. byId=..` ;
- un appel dans `CommandDispatchPhase.Schedule`, au moment du remplacement.

Elle est **inerte** : sans `LIVEX_PENDING_PROBE`, `Enabled` est faux et chaque appel rend
immédiatement. Elle n'écrit aucun état, ne lit aucun état, et ne prend aucune décision.

Vérification : le run avec la sonde et le run sans elle donnent la **même empreinte**
`a9726c172c197cf7`, les **mêmes compteurs** (`24` remplacements, `1437` conflits de case) et le
**même fichier `/metrics`** octet pour octet. Les deux suites passent.

## 7. Décisions prises cette nuit

1. **Sonder plutôt que deviner** : j'ai utilisé les sondes existantes, puis ajouté une seule sonde
   inerte pour nommer le remplaçant. Aucun harnais parallèle, aucun test spécial.
2. **Attribuer par `cmdId` du `Miner`, pas par agent** : l'agent 43 a deux dispatchs. Compter par
   agent attribuait son premier échec au second. La bonne clé est
   `macro:<agent>:<tick de planification>:Miner`, ce qui donne 24 et non 25.
3. **Deux exécutions de contrôle suffisent** : une avec les sondes existantes, une avec la sonde de
   remplacement. Empreinte identique dans les deux.
4. **Aucun correctif, aucune constante touchée.** La mesure nomme la cause ; le choix de la
   correction appartient au propriétaire (section 9).
5. **La sonde reste dans le code**, documentée et inerte, comme `LIVEX_STONE_PROBE`. Elle servira à
   vérifier la correction.

## 8. Limites du constat

- Le **désir** à l'origine de chaque `Aller` n'est pas tracé (section 4.4).
- Le comportement d'un agent qui **cumule deux dispatchs de pierre** n'est mesuré qu'une fois
  (agent 43), et il échoue au second.
- Le gain est un **plafond**, pas une prévision : je n'ai pas exécuté de monde corrigé.
- Le run ne dépasse pas 500 ticks : les 24 abandons tombent entre les ticks 361 et 468, donc la fin
  du run ne les tronque pas.

## 9. Suite proposée, sans code

Trois voies, par ordre de coût croissant. Aucune n'est implémentée.

**Voie A — une macro en vol n'est pas remplacée (la plus petite).**
`Schedule` refuse de remplacer une entrée pendante d'une macro, ou attend sa résolution.
*Coût* : quelques lignes dans `CommandDispatchPhase`.
*Risque* : l'`Aller` est perdu, donc un agent peut rester sourd à son autre désir pendant 80 ticks.
*Mesure à faire* : `log` et `stone`, plus le nombre de `macro_step_deferred` non résolus.

**Voie B — résoudre l'action délogée au lieu de la jeter (la plus fidèle).**
Le remplacement résout l'ancienne action à son échéance prévue, au lieu de l'oublier.
*Coût* : plus élevé, car il faut décider ce que « résoudre une action dont l'agent s'est détourné »
signifie (succès ? `action_failed` ? `cancelled` ?).
*Risque* : une pierre prélevée alors que l'agent est parti ailleurs — donc un comportement de monde
à trancher avant tout code.

**Voie C — arbitrer la priorité entre macro et write-back.**
Le write-back de SYNE consulte l'action en vol avant d'émettre.
*Coût* : le plus élevé, car il faut exposer l'état des macros de PRISM à SYNE (contrat).
*Risque* : touche le contrat SYNE↔PRISM, donc l'empreinte couplée. À éviter cette nuit.

**Recommandation** : commencer par la **voie A**, seule, avec la sonde `LIVEX_PENDING_PROBE` activée
avant et après. Critère d'acceptation : `stone` 2 → au moins 24, `log` 85 inchangé, abandons pierre
24 → 0. Si la voie A fait régresser le bois ou la perception, la retirer et documenter.

Ordre proposé : REV-56 (ce rapport, fait) → ticket suivant : voie A, une seule constante ou garde,
empreinte couplée re-épinglée avec sa cause.

## 10. Questions du propriétaire

1. **Priorité** : une macro en vol doit-elle avoir priorité sur les autres désirs de l'agent, ou
   seulement sur leurs commandes ?
2. **Action délogée** : doit-elle être rejouée au tick suivant, ou faut-il laisser la macro
   attendre la fin de l'`Aller` ? Les deux donnent des mondes différents.
3. **Traçabilité** : faut-il tracer le désir à l'origine de chaque commande écrite ? Aujourd'hui la
   trace nomme la commande, pas le désir, et c'est ce qui manque pour distinguer `Socialize`
   d'`Explore`.
4. **Portée** : la même garde doit-elle couvrir `Fabriquer` (aucun abandon observé cette fois,
   `Craft` 170/170 résolus) ou seulement `Miner` ?

## 11. Fichiers et commandes

- Traces **temporaires**, supprimées après le relevé : `prism/build/rev56c/` (`probe.log`,
  `pending.log`, `host.err`, `client.err`, `metrics.txt`), contrôle dans `prism/build/rev56b/`.
  Le dossier `prism/build/` est ignoré par Git ; les chiffres ci-dessus viennent de ces fichiers et
  les commandes ci-dessous les reproduisent.
- Scripts d'analyse **temporaires** : première lecture par agent, puis attribution par `cmdId` du
  `Miner` (`macro:<agent>:<tick de planification>:Miner`) pour ne pas compter deux fois l'agent 43.
- Run de référence :

```
LIVEX_SESSION_TOKEN=devtoken dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll \
  --control-port 8143 --work-dir "D:/LIVEX/prism/build/rev56c/work" \
  --instance-id rev56c --log-dir "D:/LIVEX/prism/build/rev56c/logs"

dotnet syne/Simulation.Console/bin/Release/net10.0/Simulation.Console.dll \
  --prism-url http://127.0.0.1:8143 --prism-agents 100 --prism-ticks 500 --prism-seed 7 \
  --prism-content-hash 603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1 \
  --prism-content-dir "D:/LIVEX/prism/content/minimal" \
  --config "D:/LIVEX/configs/simulation/full.json" --headless
```

Sondes : `LIVEX_STONE_PROBE` (dispatch et issue), `LIVEX_PENDING_PROBE` (remplacement),
`PRISM_DEBUG_MACRO=1` (étape par tick), `PRISM_DEBUG_PRODUCTION=1` (étape de plan SYNE).
