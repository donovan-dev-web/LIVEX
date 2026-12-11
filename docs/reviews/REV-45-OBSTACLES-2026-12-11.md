# REV-45 — Obstacles (11 décembre 2026)

Résultat : **documentation seule**. Le constat montre que tout câblage réel d'obstacles dans SYNE
franchirait une ligne explicite (changer la perception ou la navigation d'un agent, c'est une règle),
et qu'il faudrait en plus inventer une géométrie. Le trou est le bon — même classe que les
territoires — mais il n'est pas réparable par un câblage neutre : **la géométrie du monde
appartient à PRISM depuis SYNE-220 étape 3c**, et SYNE n'a plus d'obstacles du tout.

## 1. Constat (avant code)

### Ce qui existe encore dans SYNE

| Élément | État réel | Où |
| :-- | :-- | :-- |
| Type `Obstacle` (disque `{Id, Position, Radius}`, validé) | présent, utilisé par les tests | `World/Obstacle.cs` |
| Configuration `world.obstacles` + `world.obstacleLayout[]` | **lue et validée**, sans effet | `WorldSettings.cs`, `SimulationOptionsValidator.cs`, `full.json` (`full-rock`, 250/250, rayon 10) |
| `LineOfSight.IsClear` (occlusion exacte d'un segment par un disque) | présent, jamais alimenté | `World/LineOfSight.cs` |
| Événements `world.construction_placed` / `world.construction_removed` | émetteurs présents, jamais déclenchés | `EventSensor.World.cs` |
| `world_delta` (mutations d'environnement) | émetteur présent, jamais déclenché | `ObservabilitySerializer.WorldDeltaMessage` |
| Snapshot `obstacles[]` | présent, **toujours vide** | `WorldSnapshot.cs`, `ObservabilitySerializer.cs` |
| Persistance des obstacles | présente, toujours vide | `SimulationSnapshotCodec` |

### Ce qui est débranché, et où

| Point | Constat |
| :-- | :-- |
| `PrismWorldAdapter.Obstacles` | renvoie `Array.Empty<Obstacle>()` — constant |
| `AddObstacle`, `ReplaceObstacles`, `PlaceConstruction`, `RemoveConstruction` | **corps vides** (`{ }` / `false`) |
| `LastEnvironmentChanges`, `ObstacleRevision` | vides / 0 en dur |
| `IWorld` (documentation) | « Toute géométrie (grille, obstacles, gisements…) a migré vers PRISM » (SYNE-220 étape 3c) |
| `SimulationFactory.Populate` | ne pose **aucun** obstacle, malgré le commentaire de `BuildSimulation` qui dit « layout d'obstacles posé avant les entités » — le commentaire est faux |
| `BirthSystem` | reproduction exigeant la ligne de vue : neutralisé par `&& false` avec le commentaire « SYNE-220 étape 3c : plus de ligne de vue locale » |
| `CognitionPipeline.StepCoupled` | délibère **sans perception locale** : ni `PerceptionSystem`, ni `LineOfSight` — la vue est calculée par PRISM (`PerceptionSystem` de l'hôte) |

### Qui lit les obstacles

- **Le launcher** lit les obstacles de la **description de monde de PRISM** (`/api/world`), pas de
  SYNE : `launcher/Launcher.App/Composition/EchosTelemetryService.cs` l.1323 et
  `launcher/Launcher.Domain/Model/Profiles.cs` l.19 (« PRISM est autoritaire sur la géométrie, il
  fournit aussi ses obstacles »). L'interface utilisateur voit donc les obstacles correctement.
- **SYNE** ne les lit nulle part : `snapshot.obstacles[]` est toujours `[]`, `world_delta` et
  `world.construction_*` ne sortent jamais.
- **Les sept protocoles E1–E7** ne mentionnent pas les obstacles (recherche : zéro occurrence dans
  `docs/experiments/`). E7 construit son mur et son corridor avec des **blocs PRISM** et une
  perturbation planifiée de l'hôte, pas avec `world.obstacleLayout`.

### Comparaison avec les territoires (REV-44)

Même signature : du code présent, un appelant absent, des champs de contrat jamais émis. Mais la
conclusion diffère, et c'est le cœur du constat :

- pour les territoires, la donnée existait **dans SYNE** (les zones) : deux appels suffisaient, et
  l'appartenance est une observation pure ;
- pour les obstacles, la donnée **n'existe plus dans SYNE** : elle est chez PRISM. Câbler les
  obstacles dans SYNE ne consiste pas à appeler un code existant, mais à **recréer une géométrie**
  que l'architecture a retirée.

## 2. Pourquoi je m'arrête (les trois lignes franchies)

1. **Règle de perception.** Pour que les obstacles aient un effet, il faudrait alimenter
   `LineOfSight` et la perception SYNE. Or le mode couplé ne perçoit plus localement : PRISM calcule
   la vue. Réactiver l'occlusion côté SYNE serait une règle nouvelle dans le chemin couplé (deux
   autorités de perception qui divergent).
2. **Règle de navigation.** La navigation SYNE ne connaît plus d'obstacles : les collisions et le
   cheminement sont dans PRISM. Rebrancher un évitement côté SYNE serait une règle nouvelle, en
   double d'une règle existante.
3. **Seuil inventé.** Pour rendre les blocs PRISM visibles dans `snapshot.obstacles[]`, il faudrait
   convertir des cases en disques `{x, y, radius}` — donc **choisir un rayon**. C'est exactement le
   seuil que la consigne interdit de choisir.

Aucun de ces trois points n'est un défaut à corriger : ce sont des décisions d'architecture déjà
prises (SYNE-220 étape 3c). Les rouvrir la nuit, sans le propriétaire, serait forcer du code.

## 3. Effet de cette pièce

- **Aucun code modifié.** Aucune empreinte ne peut bouger : rien n'a changé dans le moteur, dans la
  perception, dans la navigation ni dans l'émission.
- Suites relancées malgré tout : **PRISM 576/576**, **SYNE 871/871**, 0 échec.
- Aucun protocole E1–E7 n'est cassé : aucun ne dépend de `world.obstacleLayout`.

## 4. Ce qui manque, écrit pour le propriétaire

Pour que les obstacles redeviennent une donnée de SYNE (et sortent dans `snapshot.obstacles[]`,
`world_delta`, `world.construction_*`), il faut trancher trois choses :

1. **Qui est autoritaire** sur la géométrie des obstacles pour l'analyse SYNE : PRISM seul (et SYNE
   n'émet rien, le launcher lit PRISM), ou PRISM → SYNE par un flux (nouveau message du contrat
   SYNE↔PRISM, donc changement de contrat).
2. **Quelle forme** SYNE reçoit : des cases `{x, y, z, material}` (fidèles, mais le contrat et le
   snapshot SYNE parlent de disques), ou des disques (il faut alors un rayon, donc un seuil).
3. **Quel effet** les obstacles ont côté SYNE : aucun (observation pure, le cas le plus neutre),
   masquage de la ligne de vue (règle existante à réactiver, aujourd'hui neutralisée par `&& false`),
   ou navigation (règle nouvelle).

Tant que ces trois réponses ne sont pas écrites, SYNE reste sans obstacles et c'est **cohérent** :
`world.obstacles` et `world.obstacleLayout` sont des clés inertes, à documenter comme telles plutôt
qu'à faire semblant.

## 5. Décisions prises ce soir, et questions qui appartiennent au propriétaire

Décisions :

1. **Aucun code.** Le constat montre que le câblage franchit les trois lignes (perception,
   navigation, seuil) : documentation seule, comme la consigne le prévoit.
2. Je ne touche pas `full.json` : `obstacleLayout` reste déclaré et inerte, il n'est pas retiré
   (retirer une clé de configuration est un changement de contrat pour les profils existants).
3. Je ne désactive pas non plus la validation : elle protège un usage local futur.
4. Je n'ajoute aucun événement « obstacle vu » : ce serait une donnée de PRISM présentée comme une
   donnée de SYNE, donc un mensonge d'attribution.

Questions pour le propriétaire :

1. **Autorité de géométrie** : PRISM seul, ou flux PRISM → SYNE ? Si flux, c'est un ajout au contrat
   SYNE↔PRISM — décision de contrat, pas de câblage.
2. **Forme des obstacles vus par SYNE** : cases (fidèles) ou disques (avec un rayon à choisir) ?
3. **Effet** : observation pure, ligne de vue réactivée, ou navigation ? La ligne de vue est déjà
   écrite mais neutralisée ; la réactiver change la trajectoire, donc c'est une décision de
   campagne avec empreintes recalées.
4. **Clés inertes** : faut-il un avertissement au chargement quand `world.obstacles` est vrai en
   monde externe (aujourd'hui silence total), ou documenter l'inertie et rien d'autre ?
