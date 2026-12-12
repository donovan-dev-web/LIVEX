# AUDIT — Le viewer montre-t-il ce que PRISM simule ?

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`, commit `f3a8dd8`
**Objet** : fidélité du viewer PRISM V2 au monde simulé et à la trace SYNE
**Statut** : [AUDIT EN LECTURE SEULE — aucun fichier de code, contrat ou manifeste modifié]
**Périmètre** : source de la branche. Les binaires installés sur la machine de Donovan n'ont pas été inspectés ; la capture G6 du dépôt, produite depuis cette source le 12 décembre, montre déjà les défauts décrits.

---

## Verdict

**Non. Le viewer ne montre pas fidèlement ce que PRISM simule.**

Deux défauts bloquants suffisent à l'expliquer :

1. **Le terrain ne se met jamais à jour pendant un run.** Le monde publie bien un `region_delta` à chaque tick où un bloc change, et le viewer le reçoit. Mais `ViewerLiveSession.Apply` n'a **aucun cas `region_delta`** : le message tombe dans `default`, rend `Ignored`, et `Program.ApplyEnvelope` sort avant d'atteindre sa branche `region_delta`. Le viewer ne réapplique le monde que sur un `world_snapshot`, publié à l'abonnement et presque jamais ensuite. Un bloc miné ou posé reste donc affiché tel qu'il était au branchement.
2. **Le viewer ne connaît pas les identifiants de matière du pack.** La palette du viewer est statique (`prism/assets/config/terrain-palette.json`, eau = 6), alors que le pack `minimal` numérote ses matières par ordre alphabétique (`StableIdRegistry`) : l'eau vaut **14**, l'herbe **7**, la pierre **13**, le sable **12**. Le viewer colore donc l'herbe en orange (id 7 = « minerai »), la pierre en couleur de zone, et **ne reconnaît pas l'eau**. L'eau est simulée et transmise (3 475 blocs d'id 14 dans l'instantané mesuré), mais elle est dessinée comme un sol solide de couleur de zone. Un four (id 6) est même pris pour de l'eau.

Le comportement des agents (immobilité, allers-retours) est, lui, **fidèlement transmis** : 156 `entity_snapshot` pour 160 ticks, positions qui changent réellement. Ce n'est pas le viewer qui perd la position. Ces trajectoires viennent d'en amont : un placement d'apparition au coin du monde pour l'agent 1, et des décisions SYNE que le flux ne permet pas d'expliquer (il ne publie ni désir, ni cible, ni raison).

---

## Méthode

| Ce qui a été fait | Comment |
| :-- | :-- |
| Lecture du code | Chaîne complète décision → monde → flux → viewer, avec fichier et ligne. |
| Reproduction | Hôte PRISM + SYNE **12 agents**, 160 ticks, graine **7**, pack `minimal`, cadence 20 t/s. Un client WebSocket a enregistré `/data/read` et mesuré les enveloppes, les matières et les positions par agent. |
| Preuve visuelle existante | Capture `docs/reviews/G6-session-2026-12-12/capture-01-tick-00215.png` (mode `LIVE CLIENT`, 256 × 256, 100 agents), inspectée. |
| Non fait | Aucune fenêtre GUI ouverte par l'audit ; pas de lancement du Launcher ; pas de trace cognitive SYNE (désirs, plans) ; pas d'inspection des binaires installés. |

**Paramètres exacts de la reproduction** :

```bash
# empreinte du pack
dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll --content-hash prism/content/minimal
# → 603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1

# hôte (terminal 1)
LIVEX_SESSION_TOKEN=audit12 PRISM_CHECKPOINT_ON_STOP=0 \
  dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll \
  --control-port 5391 --read-port 5392 \
  --work-dir <tmp>/work --log-dir <tmp>/logs \
  --instance-id audit12 --correlation-id audit12 --headless

# SYNE couplé (terminal 2), mêmes arguments que le mode viewer du Launcher
dotnet syne/Simulation.Console/bin/Release/net10.0/Simulation.Console.dll \
  --prism-url http://127.0.0.1:5391 --prism-agents 12 --prism-ticks 160 \
  --prism-seed 7 --prism-content-hash 603E...E9E1 \
  --prism-content-dir prism/content/minimal --prism-ticks-per-second 20 \
  --production stone_pickaxe,chest,wooden_bucket,stone_hoe,furnace

# client de lecture (terminal 3)
ws://127.0.0.1:5392/data/read
```

**Relevé** : 1 `world_snapshot` (tick 3, 256 × 256, **569 016 overrides**, 12 agents), 156 `entity_snapshot`, 156 `tick_result`, **12 `region_delta`**, 1 `checksum`, 1 `metrics`, 1 `run_stopped`. Aucune erreur, SYNE sort en code 0.

---

## Synthèse des quatre axes

| Axe | Simulé | Affiché | Écart | Gravité |
| :-- | :-- | :-- | :-- | :-- |
| 1. Eau | **Oui**, statique (ADR-010), 3 475 blocs d'id 14 dans l'instantané | **Non** : couleur de zone, pas d'eau identifiable, pas de transparence | Palette d'ids statique ≠ ids du pack ; eau opaque même avec le bon id | **Bloquant** |
| 2. Modifications du monde | **Oui**, 12 deltas en 160 ticks | **Non** : `region_delta` ignoré par la session live | Un cas manquant dans `ViewerLiveSession.Apply` | **Bloquant** |
| 3. Agents | Position et inventaire publiés chaque tick | Position fidèle ; 3 couleurs ; pas d'orientation, pas d'état SYNE, action souvent muette | Observations ignorées ; orientation absente du contrat | **Gênant** (bloquant si le but est de lire l'activité) |
| 4. Douze agents | **Valeur codée en dur** dans le Launcher | 12, toujours, quel que soit le profil | Le mode viewer ignore la population configurée | **Gênant à bloquant** selon l'usage |

---

## Axe 1 — L'eau

### Ce qui est simulé

**Oui.** Le modèle de l'ADR-010 existe et tourne.

- `prism/Prism.Core/World/WaterBodyGenerator.cs:5` remplit toute colonne sous le niveau de la mer avec un bloc d'eau, sans écoulement.
- `prism/Prism.Core/World/WorldGenerator.cs:97` appelle ce générateur à chaque génération.
- `prism/Prism.Content/WorldGenerationConfigCompiler.cs:46` fixe le niveau de la mer à `verticalSize * 26 / 64` (26 sur 64 dans le pack `minimal`).
- Mesure : l'instantané initial du run contient **3 475 overrides de matière 14** (`water`), sur 569 016 overrides. L'eau est donc bien dans le monde et dans le flux.

### Ce qui est publié

**Oui.** `PrismHostRuntime.CreateGeneratedWorldSnapshot` inclut `grid.EnumerateOverrides()` (`prism/Prism.Host/Hosting/PrismHostRuntime.cs:1076`), et `ViewerWorldFactory.CreateFromSnapshot` recopie ces overrides dans la grille du viewer (`prism/Prism.Viewer/ViewerWorldFactory.cs:70-72`). L'eau arrive donc au viewer.

### Ce qui est affiché

**Non, pas comme de l'eau.**

Le code du viewer *prévoit* de traiter l'eau comme une surface plate qui relève la colonne :

- `prism/Prism.Viewer/TerrainMeshBuilder.cs:418-447` : seule une surcharge dont `MaterialId == waterMaterialId` relève la surface visible ;
- `prism/Prism.Viewer/TerrainMeshBuilder.cs:295` : ces blocs sont exclus des volumes dessinés ;
- `prism/Prism.Viewer/TerrainMeshBuilder.cs:52` : ils reçoivent la couleur de l'eau ;
- `prism/Prism.Viewer/ViewerTextureAtlas.cs:90` : ils reçoivent la tuile d'eau.

Mais `waterMaterialId` vaut **6** (`prism/assets/config/terrain-palette.json:7`, chargé par `prism/Prism.Viewer/ViewerAssets.cs:337`), alors que le pack `minimal` attribue **14** à l'eau. `ContentRegistries` construit un `StableIdRegistry` (`prism/Prism.Core/Content/ContentRegistries.cs:12`) qui **trie les clés** (`prism/Prism.Core/Content/StableIdRegistry.cs:18`) et attribue l'identifiant par rang (`ContentPackCompiler.cs:76-86`). Pour les matières du pack `minimal` :

| Matière | Id réel du pack | Ce que le viewer croit avec cet id | Effet visible |
| :-- | --: | :-- | :-- |
| `air` | 0 | — | — |
| `bedrock` | 1 | herbe (tuile) / couleur de zone | roche de fond verte ou de zone |
| `chest` | 2 | sable | coffre couleur sable |
| `coal_ore` | 3 | pierre | charbon gris |
| `dirt` | 4 | sol | **correct** |
| `farmland` | 5 | roche de fond | terre agricole gris foncé |
| `furnace` | 6 | **eau** | **traité comme de l'eau** : surface levée, volume supprimé, couleur bleue |
| `grass` | 7 | **minerai** | **herbe orange** |
| `iron_ore` | 8 | arbre | fer brun |
| `leaves` | 9 | feuillage | **correct** |
| `log` | 10 | aucune | couleur de zone |
| `planks` | 11 | aucune | couleur de zone |
| `sand` | 12 | aucune | couleur de zone |
| `stone` | 13 | aucune | couleur de zone |
| `water` | 14 | aucune | **sol solide couleur de zone, jamais bleu** |
| `wheat_crop` | 15 | aucune | couleur de zone |
| `workbench` | 16 | aucune | couleur de zone |

C'est exactement ce que montre la capture G6 `capture-01-tick-00215.png` : le monde `LIVE CLIENT` est **orange** (l'herbe id 7 est colorée comme du minerai), le disque gris est une matière rendue avec la couleur de la pierre (palette id 3) alors que la pierre du pack est l'id 13, et **aucune surface bleue** n'apparaît. Le viewer ne ment pas sur la position des blocs ; il ment sur ce qu'ils sont.

### L'écart

- L'eau **est simulée** et **est transmise**.
- Elle **n'est pas rendue comme de l'eau** : elle est dessinée comme un volume solide de couleur de zone, parce que le viewer ne reconnaît pas son identifiant.
- Le défaut n'est pas propre à l'eau : **toutes les matières dont l'id diffère de la palette statique sont mal colorées**. C'est la cause commune des « éléments non visuels ».

### Seconde cause, indépendante

Même avec le bon identifiant, l'eau ne serait pas conforme à `docs/prism/RENDERING_SPEC.md:27` (« surface semi-transparente statique »). Le terrain est dessiné **opaque** : `uAlpha = 1` et blending désactivé (`prism/Prism.Viewer/Program.cs:1238-1256`). La transparence n'est activée que pour les objets au sol, les fantômes de chantier et la carte de chaleur (`Program.cs:1256-1263`). L'eau est fondue dans le même maillage que le terrain ; elle ne peut pas être semi-transparente sans un passage de rendu séparé.

### Gravité

**Bloquante pour une V2.** Le viewer affirme un monde qui n'est pas celui de PRISM : ni l'eau, ni les couleurs des matières ne correspondent. Donovan a raison de douter de la fidélité.

### Effort estimé

| Correction | Effort |
| :-- | :-- |
| Dériver la palette du pack (table matière id → clé dans l'instantané, puis palette par clé) | **1 à 2 jours** (touche le contrat de façon additive, le viewer et ses tests) |
| Rendre l'eau dans un passage séparé, avec transparence | **0,5 à 1 jour** |

---

## Axe 2 — Les modifications du monde

### La chaîne complète

| # | Maillon | Fichier et ligne | État |
| --: | :-- | :-- | :-- |
| 1 | L'agent décide, SYNE émet `Miner` / `Poser` | `syne/Simulation.Console/Integration/PrismDecisionCommandMapper.cs` ; dispatch hôte | Présent |
| 2 | PRISM mute le monde | `prism/Prism.Core/Actions/BlockActionSystem.cs:271` (minage → override air), `:388` (pose → override matière) | Présent |
| 3 | La région devient *dirty*, la révision monte | `prism/Prism.Core/World/WorldGrid.cs:226-245` | Présent |
| 4 | L'hôte publie `region_delta` en fin de tick | `prism/Prism.Host/Hosting/PrismHostRuntime.cs:615-635` | Présent |
| 5 | Le viewer reçoit et met en file | `prism/Prism.Viewer/ViewerStreamSource.cs:78-99` | Présent |
| 6 | Le viewer applique le delta | `prism/Prism.Viewer/ViewerReadStreamClient.cs:88-108` | **ROMPU** |
| 7 | Le terrain est remaillé et redessiné | `prism/Prism.Viewer/Program.cs:822` ; `IncrementalTerrainMesher` | Jamais atteint pour un delta |

### Le maillon qui manque

`ViewerLiveSession.Apply` traite `world_snapshot`, `entity_snapshot`, `tick_result` et `checksum`. **Il n'y a pas de cas `region_delta`** : le message tombe dans `default`, met à jour `LastSequence` et rend `ViewerApplyStatus.Ignored` (`prism/Prism.Viewer/ViewerReadStreamClient.cs:88-108`).

Dans `Program.ApplyEnvelope`, l'appelant sort immédiatement si le statut n'est pas `Applied` :

```csharp
var status = _session.Apply(envelope);
...
if (status != ViewerApplyStatus.Applied)
{
    return;
}
...
else if (envelope.Kind == "region_delta" && _worldFromHost)
{
    ... ViewerWorldFactory.ApplyDelta(_world, delta);
}
```

(`prism/Prism.Viewer/Program.cs:811-831`)

La branche `region_delta` existe, elle est correcte, et elle est **inatteignable**. C'est le maillon manquant : la réception fonctionne, l'application est morte.

### Fréquence réelle

Mesure sur 160 ticks : **12 `region_delta`**, aux ticks **34, 37, 38, 39, 40, 41, 42, 43, 69, 74, 126, 150**. L'hôte publie au plus **un delta par tick**, et seulement quand la révision du monde a changé ; chaque delta porte l'état complet des régions modifiées. Le viewer en applique **zéro**.

### Pourquoi les tests ne l'ont pas vu

`prism/Prism.Viewer.Tests/ViewerWorldDeltaTests.cs:70` teste `ViewerWorldFactory.ApplyDelta` **directement**. Aucun test ne fait passer un `region_delta` par `ViewerLiveSession.Apply`. Le chemin réel n'est donc pas couvert, alors que la fonction qui applique le delta, elle, est correcte.

### Défaut secondaire : le gel après une file saturée

Si la file du viewer dépasse 512 enveloppes, `ViewerLiveConnection` jette les plus anciennes (`prism/Prism.Viewer/ViewerStreamSource.cs:96-98`). La session constate un trou de séquence, passe en `AwaitingSnapshot`, et **ignore tout sauf un `world_snapshot`**. Or l'hôte n'en renvoie un que :
- à l'abonnement (`PrismHostRuntime.cs:1732`) ;
- si **sa** file d'abonné déborde (`PrismHostRuntime.cs:1757-1764`).

Le client continue de lire et vide la file de l'hôte ; celle-ci ne déborde donc pas. Après une saturation côté viewer, le viewer peut rester figé **indéfiniment**. Ce n'est pas la cause observée dans le run de 160 ticks (aucune saturation), mais c'est un risque réel sur une longue session ou un ralentissement de rendu.

### Gravité

**Bloquante.** C'est la promesse centrale d'un viewer de simulation : voir le monde changer quand les agents le changent.

### Effort estimé

| Correction | Effort |
| :-- | :-- |
| Ajouter le cas `region_delta` (retourner `Applied`, ou appliquer dans la session) + test de bout en bout | **2 à 4 heures** |
| Resynchroniser sur place après une file saturée (redemander un instantané) | **2 à 4 heures** |

---

## Axe 3 — La représentation des agents

### Ce que PRISM publie

| Donnée | Où | Le viewer la lit ? |
| :-- | :-- | :-- |
| Position, inventaire, profil du corps | `entity_snapshot` (`AgentEntitySnapshot`), à chaque tick où le cycle de vie change | **Oui** (position, inventaire) ; profil ignoré |
| Position, inventaire, `sheltered`, `onPath`, `night`, maîtrises, dernier outil | `tick_result.observations[].self` (`PerceptionSystem.cs:132-145`) | **Non** : les observations ne sont pas lues |
| Action et cible d'un agent perçu | `PerceptionEntry.Engagement` (`PerceptionSystem.cs:86,104`) | **Non** |
| `action_started`, `action_completed`, `action_failed`, `macro_step_completed` | `tick_result.events` | **Partiellement** : `macro_step_completed` alimente l'action, `action_started` est ignoré |
| Orientation (regard, direction) | **N'existe nulle part** dans le noyau, le contrat ou le viewer | Sans objet |

Mesure : sur 160 ticks, **134 `action_started`**, 99 `action_completed`, 11 `action_failed`, 33 `macro_step_deferred`, 37 `macro_step_completed` (6 `Move`, 13 `Mine`, 18 `Craft`).

### Ce que le viewer dessine

- La position, interpolée entre l'échantillon précédent et le courant (`ViewerEntityStore.SampleAgents`, `prism/Prism.Viewer/ViewerEntityStore.cs:228-244`).
- Trois couleurs seulement : inactif, chargé, en action (`prism/Prism.Viewer/AgentVisualMeshBuilder.cs:51-56`). Tous les agents partagent la même palette ; aucune couleur par identité.
- Un petit cube porté quand l'inventaire n'est pas vide.
- Un marqueur au-dessus de la tête quand `ActiveAction` n'est pas vide.
- L'inspecteur (`Tab`) : identifiant, position, inventaire, action active.

### Ce qui manque à l'affichage

1. **L'action est souvent muette.** `ActiveAction` n'est renseignée que par `macro_step_completed` et effacée par `action_completed`/`action_failed` (`ViewerEntityStore.cs:159-182`). Un `Aller` simple ne produit pas de `macro_step_completed` : un agent qui marche peut donc être dessiné exactement comme un agent immobile, sans marqueur. `action_started` est publié mais jamais lu.
2. **Les observations sont ignorées.** `ViewerLiveSession.ApplyTickResult` ne transmet que `result.Events` (`ViewerReadStreamClient.cs:171-177`). `ViewerEntityStore.ApplyObservation` existe (`:185`) mais n'est appelé que par les tests. L'agent suivi ne montre donc ni `onPath`, ni `sheltered`, ni ses maîtrises, ni son dernier outil, pourtant publiés.
3. **L'activité des autres agents est ignorée.** Le monde publie `Engagement` (action + cible) dans les entrées de perception ; le viewer ne lit jamais les `changes`, donc des agents immobiles ne montrent pas ce qu'ils font.
4. **Pas d'orientation.** Aucun champ de direction n'existe dans le contrat : le viewer ne peut pas l'inventer, et ne le fait pas. C'est un manque de contrat, pas un bug du viewer.
5. **Pas d'état cognitif.** Désir, plan, croyance, groupe ne sont pas publiés par PRISM ; l'inspecteur les omet, conformément à `RENDERING_SPEC.md:93`.

### Trace réelle contre affichage

La position est **fidèle**. Le flux a fourni 156 `entity_snapshot` pour 160 ticks, et chaque agent a un échantillon à presque chaque tick. Sur douze agents :

| Agent | Échantillons | Cellules distinctes | Échantillons immobiles | Retournements immédiats | Départ → arrivée |
| --: | --: | --: | --: | --: | :-- |
| 1 | 157 | **1** | **156** | 0 | `(0,0,57)` → `(0,0,57)` |
| 2 | 157 | 21 | 74 | 6 | `(17,25,31)` → `(17,29,31)` |
| 6 | 157 | 40 | 106 | 1 | `(213,110,29)` → `(215,101,28)` |
| 7 | 157 | 32 | 96 | 4 | `(140,131,36)` → `(148,120,33)` |
| 8 | 157 | 56 | 44 | 3 | `(75,152,29)` → `(68,117,30)` |
| 12 | 157 | 20 | 82 | 7 | `(80,235,30)` → `(68,242,30)` |

Exemples de trajectoires réellement transmises :

- agent 7 : `y = 129` (tick 74) → `y = 123` (tick 82) → `y = 128` (tick 92), soit un aller puis un retour ;
- agent 12 : quitte `(80,235)` vers `(79,233)` aux ticks 8-9, revient à `(79,235)` au tick 79, puis repart vers `y = 239` ;
- agent 2 : va de `(17,25)` à `(18,30)` au tick 12, puis revient jusqu'à `(18,21)` à partir du tick 79 ;
- agent 1 : **ne quitte jamais `(0,0,57)`**.

**Conclusion sur ce point** : l'immobilité et les allers-retours ne sont pas une perte de position du viewer. Le viewer affiche ce que PRISM publie ; PRISM publie des positions qui changent puis reviennent. Le défaut est en amont.

### Pourquoi l'agent 1 est immobile

`PrismWorldGrid.PlanSpawns` choisit les cases d'incarnation « à pas régulier dans l'ordre canonique » et prend, pour le premier agent, **la première case valide**, c'est-à-dire la colonne `(0,0)` (`syne/Simulation.Console/Integration/PrismWorldGrid.cs:201-223` ; les cases sont construites en ordre ligne par ligne, `:160-182`). L'agent 1 démarre donc au **coin du monde**. Si ses deux voisins intérieurs sont infranchissables (eau, falaise), il est piégé. C'est un défaut de placement, côté couplage SYNE→PRISM, pas côté viewer. PRISM déclare pourtant des `SpawnSites` dans son instantané (`GeneratedWorldSnapshot.SpawnSites`) ; SYNE ne les utilise pas pour l'incarnation.

### Pourquoi les allers-retours

Le flux ne porte **ni désir, ni cible de décision, ni raison**. On peut constater le mouvement, pas l'expliquer. Trois causes sont documentées ou plausibles, et l'audit ne peut pas trancher entre elles sans une trace SYNE :

1. **Décisions `Idle`** : SYNE peut décider de ne rien faire ; un agent immobile est alors une décision, pas un bug (REV-43 mesure 4,75 % d'`Idle` sur un run de référence, et jusqu'à 57 % avec l'ancien profil).
2. **Oscillation de cible** : le pont n'émet une commande que si la cible change, ou après `PrismCommandRefreshTicks = 30` ; si deux cibles proches alternent, l'agent fait des allers-retours. `AgentLifecycleSystem.cs` documente un cas réel de va-et-vient entre deux altitudes, corrigé en mémorisant la case d'approche ; notre run montre encore des retours, mais pas nécessairement la même cause.
3. **Blocage puis reprise** : un agent peut rester plusieurs dizaines de ticks sans mouvement si son chemin échoue ou si son budget de déplacement est consommé, puis repartir.

**Ce qui manque pour trancher** : une trace par agent et par tick contenant le désir choisi, la cible, la commande émise et son résultat (`ok`, `path_not_found`, `not_adjacent`…). Le flux de lecture actuel ne la porte pas ; ECHOS ou un journal SYNE pourraient la fournir. Sans elle, dire « c'est un bug du moteur » serait une impression.

### Le HUD ment sur la graine

Le HUD affiche `_options.Seed`, la graine passée en ligne de commande au viewer (valeur par défaut **12345**), et non la graine du monde reçu (`prism/Prism.Viewer/Program.cs:1273`). La capture G6 affiche `SEED: 12345` alors que le run a été lancé avec la graine **7** (`docs/reviews/G6-session-2026-12-12/proof.json`). Le `GeneratedWorldSnapshot` porte pourtant `seed: 7` ; `ViewerWorldFactory.CreateFromSnapshot` ne le lit pas. C'est un défaut de fidélité du HUD, même s'il ne change pas le rendu.

### Gravité

**Gênante**, et **bloquante** si l'objectif du mode viewer est de lire l'activité des agents. La position est juste ; l'état, l'action et l'identité visuelle ne le sont pas ou manquent.

### Effort estimé

| Correction | Effort |
| :-- | :-- |
| Lire les observations (`onPath`, `sheltered`, maîtrises, outil) et `action_started` | **0,5 jour** |
| Afficher l'engagement des autres agents depuis les `changes` | **0,5 jour** |
| Couleur par agent (identité stable) | **0,5 jour** |
| Orientation : ajouter un champ au contrat, le publier, le dessiner | **1 à 2 jours** |
| Afficher désir/plan/croyance (contrat SYNE→viewer à définir) | **2 à 3 jours** |
| Afficher la graine réelle du monde dans le HUD | **1 heure** |

---

## Axe 4 — Le cas des douze agents

### Pourquoi douze ?

**Parce que le Launcher l'écrit en dur.**

```csharp
var syneArguments = new List<string>
{
    "--prism-agents", "12",
    ...
};
```

`launcher/Launcher.App/Composition/OrchestrationFacade.cs:252`, dans `StartPrismViewerSessionAsync`.

Ce n'est ni le profil de démonstration, ni une limite du pack, ni une valeur par défaut du moteur :

- SYNE a **100** agents par défaut (`syne/Simulation.Core/Configuration/AgentSettings.cs:12`) ;
- une expérience du Launcher a **50** agents par défaut (`launcher/Launcher.Application/Ports.cs:126`, `launcher/Launcher.Domain/Model/ExperimentDefinition.cs:51`, champ « Agents initiaux » `MainWindow.axaml:713`) ;
- le mode viewer n'utilise pas `RunEngineProfile` : il construit ses arguments à la main et **ignore la population de l'expérience**.

La valeur est même documentée comme un fait : `docs/prism/MANUAL_RUN.md:179` écrit « `--prism-agents 12` ».

### Ce que le mode viewer fixe aussi

Le même chemin ne transmet au couple ni graine ni pack issus de l'expérience :

- l'hôte est lancé avec `--prepare` seul (`OrchestrationFacade.cs:245-249`) : il compile le pack par défaut (`content/minimal`) et prend la graine par défaut **12345** (`prism/Prism.Host/Program.cs:176`) ;
- SYNE reçoit `--prism-content-dir` mais **pas** `--prism-seed` (`OrchestrationFacade.cs:250-260`).

Une session « viewer » est donc **toujours** : 12 agents, pack `minimal`, graine par défaut. Ce n'est pas la session que l'utilisateur a configurée. C'est une démonstration figée présentée comme un mode de lecture.

### D'où vient le comportement observé

| Symptôme | Cause mesurée | Côté |
| :-- | :-- | :-- |
| Un agent immobile | Agent 1 né sur la première case valide `(0,0)`, au coin du monde ; 156 échantillons sur 157 sans un pas | Couplage SYNE→PRISM (`PlanSpawns`) |
| Des allers-retours | Mouvements réels dans le flux (agent 7 : `y` 129→123→128) ; le viewer les affiche correctement | Décision SYNE (cause non traçable dans le flux actuel) |
| Des agents qui semblent « limités » | Population fixée à 12, pack et graine fixes, pas de lien avec l'expérience | Configuration du Launcher |
| Des couleurs et un monde faux | Palette statique ≠ ids du pack | Viewer (axe 1) |
| Un terrain qui ne change pas | `region_delta` ignoré | Viewer (axe 2) |

Le pack `minimal` ne limite pas la population : `SpawnSiteConfig` vaut `Count = 1` (un site d'apparition, `prism/Prism.Core/World/SpawnSiteSelector.cs:27-32` et `prism/Prism.Content/WorldGenerationConfigCompiler.cs:48`), mais SYNE n'utilise pas cette liste : il incarne sur toutes les colonnes praticables de l'instantané. Le nombre 12 ne vient donc pas du contenu.

### Gravité

**Gênante à bloquante.** Le mode viewer ne peut pas être présenté comme « la session que j'ai configurée » : il ignore la population, la graine et le pack. Pour une démonstration assumée, 12 est un choix ; pour un viewer de fidélité, c'est un défaut de configuration.

### Effort estimé

| Correction | Effort |
| :-- | :-- |
| Remplacer `"12"` par la population de l'expérience (ou un profil « démo 12 » explicite et libellé) | **1 à 2 heures** |
| Transmettre la graine et le pack de l'expérience | **0,5 jour** |
| Placement d'apparition intérieur, connecté, déterministe (utiliser `SpawnSites` ou éviter les bords) | **0,5 jour** |
| Instrumenter la décision SYNE (désir, cible, résultat) pour trancher l'oscillation | **1 à 3 jours** |

---

## Corrections recommandées, dans l'ordre

### Viewer

1. **Appliquer `region_delta`** dans `ViewerLiveSession.Apply` (ou avant le test de statut dans `Program.ApplyEnvelope`), avec un test qui passe par la session et non par `ApplyDelta` seul. *Sans cela, le viewer est structurellement faux pendant un run.* — 2 à 4 h.
2. **Dériver la palette du pack** : publier dans `GeneratedWorldSnapshot` une table `materialId → clé` (additive), et construire `TerrainMaterialPalette` par clé (`water`, `grass`, `stone`, `sand`, `dirt`, `bedrock`, `log`, `leaves`, `iron_ore`, …) au lieu des constantes de `terrain-palette.json`. Le même mapping doit alimenter l'atlas. *Sans cela, toutes les couleurs et l'eau sont fausses.* — 1 à 2 j.
3. **Rendre l'eau dans un passage séparé**, avec transparence et sans la fondre dans le maillage opaque du terrain, conformément à `RENDERING_SPEC.md:27`. — 0,5 à 1 j.
4. **Lire les observations** : `action_started`, `onPath`, `sheltered`, maîtrises, dernier outil ; afficher l'engagement des autres agents depuis les `changes`. — 1 j.
5. **Ajouter l'orientation au contrat** et la dessiner ; donner une couleur stable par agent. — 1,5 à 2,5 j.
6. **Resynchroniser sur place** quand la file du viewer déborde, au lieu d'attendre un `world_snapshot` qui ne vient pas. — 2 à 4 h.
7. **Afficher la graine réelle** du monde dans le HUD. — 1 h.

### Monde / couplage

1. **Publier la table des matières** (id → clé) dans l'instantané, ou un endpoint de contenu : un client externe ne peut pas deviner les ids d'un pack compilé.
2. **Placement d'apparition** : ne pas prendre la première case canonique `(0,0)` ; utiliser les `SpawnSites` de PRISM ou une sélection intérieure et connectée. Corriger l'agent 1 coincé au coin. — 0,5 j.
3. **Trace de décision par agent** (désir, cible, commande, résultat) dans le flux ou un journal : c'est la seule façon de distinguer une décision `Idle` d'une oscillation ou d'un blocage. — 1 à 3 j.
4. **Vérifier le cas `furnace` = id 6** : aujourd'hui, un four posé est traité comme de l'eau par le viewer. La correction 2 ci-dessus le règle, mais un test de non-régression sur les matières construites est nécessaire.

### Configuration

1. **Retirer la valeur `"12"` codée en dur** : utiliser `spec.AgentCount` (ou un profil « démonstration » explicite, libellé dans l'interface). — 1 à 2 h.
2. **Transmettre graine et pack de l'expérience** au couple hôte/SYNE en mode viewer. — 0,5 j.
3. **Documenter le mode viewer** comme une démonstration à population fixe tant que 1 et 2 ne sont pas faits, ou retirer la mention « session pilotée » de `DEMARRER-V2.md`.

---

## Annexe A — Ce que le run de 12 agents a réellement produit

| Élément | Valeur |
| :-- | :-- |
| `contentHash` | `603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1` |
| Graine du monde dans l'instantané | **7** |
| `worldGenVersion` | 2 |
| Dimensions | 256 × 256 |
| Agents dans l'instantané | **12** |
| Overrides initiaux | **569 016** |
| Dont eau (id 14) | **3 475** |
| `region_delta` | **12** (ticks 34, 37-43, 69, 74, 126, 150) |
| `entity_snapshot` | 156 |
| `tick_result` | 156 |
| Événements | `action_started` 134, `action_completed` 99, `action_failed` 11, `macro_step_deferred` 33, `macro_step_completed` 37 |
| Étapes de macro terminées | `Move` 6, `Mine` 13, `Craft` 18 |
| Sortie SYNE | code 0 |

## Annexe B — Fichiers cités

**Monde**
- `prism/Prism.Core/World/WaterBodyGenerator.cs:5`
- `prism/Prism.Core/World/WorldGenerator.cs:97`
- `prism/Prism.Content/WorldGenerationConfigCompiler.cs:46,48`
- `prism/Prism.Core/Content/StableIdRegistry.cs:18`
- `prism/Prism.Core/Content/ContentRegistries.cs:12`
- `prism/Prism.Content/ContentPackCompiler.cs:76-86`
- `prism/Prism.Core/Actions/BlockActionSystem.cs:271,388`
- `prism/Prism.Core/World/WorldGrid.cs:226-245`

**Flux**
- `prism/Prism.Host/Hosting/PrismHostRuntime.cs:615-635,1076,1732,1757-1764`
- `prism/Prism.Viewer/ViewerReadStreamClient.cs:88-108,171-177`
- `prism/Prism.Viewer/ViewerStreamSource.cs:96-98`
- `prism/Prism.Viewer/Program.cs:811-831,1238-1263,1273`

**Viewer**
- `prism/Prism.Viewer/TerrainMeshBuilder.cs:52,295,418-447`
- `prism/Prism.Viewer/ViewerTextureAtlas.cs:87-141`
- `prism/Prism.Viewer/ViewerAssets.cs:269,337`
- `prism/assets/config/terrain-palette.json:7`
- `prism/Prism.Viewer/AgentVisualMeshBuilder.cs:51-56`
- `prism/Prism.Viewer/ViewerEntityStore.cs:159-182,185,228-244`
- `prism/Prism.Viewer.Tests/ViewerWorldDeltaTests.cs:70`

**Agents et configuration**
- `prism/Prism.Core/Perception/PerceptionSystem.cs:86,104,132-145`
- `syne/Simulation.Console/Integration/PrismWorldGrid.cs:160-182,201-223`
- `syne/Simulation.Core/Configuration/AgentSettings.cs:12`
- `launcher/Launcher.App/Composition/OrchestrationFacade.cs:245-260`
- `launcher/Launcher.Application/Ports.cs:126`
- `launcher/Launcher.Domain/Model/ExperimentDefinition.cs:51`
- `launcher/Launcher.App/Views/MainWindow.axaml:713`
- `docs/prism/MANUAL_RUN.md:179`
- `docs/prism/RENDERING_SPEC.md:25,27,93`
- `prism/Prism.Host/Program.cs:176`

**Preuve visuelle**
- `docs/reviews/G6-session-2026-12-12/capture-01-tick-00215.png` (HUD `SEED: 12345` et monde orange)
- `docs/reviews/G6-session-2026-12-12/proof.json` (graine réelle 7, 100 agents)

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Création | Audit de fidélité du viewer demandé par Donovan après le constat sur la V2 installée |
