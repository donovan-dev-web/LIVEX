# REV-75 — Trois sections sans fonction : retrait

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Objet** : appliquer la règle du propriétaire — une fonction qui doit rester désactivée est
un bug ou du poids mort — aux trois sections que REV-73 avait laissées éteintes :
`world.events`, `world.obstacles`, `world.books`
**Statut** : [FAIT — trois sections retirées avec leur code, leurs tests et leurs clés ; aucune empreinte ne change]
**Amont** : [REV-73](REV-73-PILE-COMPLETE-PAR-DEFAUT-2026-12-12.md) (pile complète par défaut),
[REV-45](REV-45-OBSTACLES-2026-12-11.md) (obstacles : PRISM autoritaire)

---

## 1. La règle de décision appliquée

| Cas | Décision |
| :-- | :-- |
| La capacité a un usage réel et identifiable en V2, seul le câblage manque | Corriger, allumer par défaut, prouver par un observable pendant un run |
| Aucun consommateur, aucun écrivain, ou usage d'une étape ultérieure | Retirer : clé, types, code, tests, mentions des pages vivantes |
| Usage réel mais conception qui dépasse ce lot (désir, action, flux de contrat) | Laisser éteint, retirer le poids mort, décrire la pièce à part |

Aucune des trois sections ne tombe dans le premier cas. Aucune ne se corrige par du câblage :

- `world.events` **ne définit aucun type d'événement de monde** : il n'y a rien à câbler.
  À ne pas confondre avec le **message d'observabilité** `world.events` (REV-47), qui est un type
  de trame et reste vivant.
- `world.obstacles` porte une **géométrie qui appartient à PRISM** (SYNE-220 étape 3c). Câbler
  une seconde autorité créerait la divergence que REV-45 a tranchée.
- `world.books` a une **lecture** qui fonctionne et une **écriture** sans appelant. Corriger
  l'écriture demande un désir, une action et une contrepartie de lecture : c'est exactement la
  conception hors lot de la règle 3.

## 2. Verdict par module

| Section | Verdict | Motif |
| :-- | :-- | :-- |
| `world.events` | **RETIRÉ** | Zéro consommateur, zéro type d'événement défini. La clé ne pilotait rien |
| `world.obstacles` (+ `world.obstacleLayout[]`) | **RETIRÉ** | La géométrie vit chez PRISM ; l'adaptateur SYNE rendait une liste vide et ses mutations étaient des corps vides |
| `world.books` (écriture **et** lecture) | **RETIRÉ** | Aucun run n'écrivait ni ne lisait : l'API n'avait d'appelant que dans les tests |

### 2.1 `world.books` — quelle symétrie, et pourquoi

**Choix retenu : retirer les deux côtés.** Un livre n'est ni écrit ni lu par un run. La lecture
« fonctionnait » au sens où la méthode marchait ; elle n'avait aucun appelant hors tests. Garder la
lecture en laissant l'écriture morte, c'est garder la moitié d'un module qui dort — précisément ce
que la règle du propriétaire refuse. Retirer les deux garde une symétrie honnête : **aucun livre
dans SYNE**, ni en écriture, ni en lecture.

La loi du projet est respectée : le code décrit des lois du monde et des capacités, jamais des
règles de comportement imposées. Une écriture corrigée aurait dû être une **action qu'un agent
choisit** (désir de transmettre, coût, contrepartie de lecture), pas une étape de run. Ce design
dépasse ce lot : il devient la pièce à part du §6. La connaissance par recettes, elle, ne perd
rien — elle vit dans `agents.knowledge` et ne dépendait pas des livres.

## 3. Ce qui a été supprimé

### 3.1 Configuration

| Retiré | Remarque |
| :-- | :-- |
| `WorldSettings.Events` | clé inerte |
| `WorldSettings.Obstacles`, `WorldSettings.ObstacleLayout` | + `StaticObstacleSettings.cs` supprimé |
| `WorldSettings.Books` | + `BookSettings.cs` supprimé (`enabled`, `writeCostEnergy`, `readBenefit`) |
| `KnowledgeSettings.LearnFromBooks` | ne servait qu'à la lecture d'un livre |
| Bloc de validation `world.obstacleLayout[]` et celui de `world.books` | `SimulationOptionsValidator` |
| Clés dans `configs/simulation/full.json` | l'exemple ne montre plus de section morte |

### 3.2 Code du moteur

| Retiré | Détail |
| :-- | :-- |
| `SimulationLoop.WriteBook` / `ReadBook`, `LastBookChanges`, `ClearBookChanges`, `BooksEnabled` | + `SimulationLoop.Books.cs` supprimé ; `AdvanceOneTick` déplacé dans `SimulationLoop.cs` |
| `World.Book`, `BookChange`, `BookChangeKind` | fichier `Book.cs` supprimé |
| `Cognition.BookRecipeParser`, `KnowledgeBuilder.LearnRecipeKnowledge`, `CognitionPipeline.LearnFromBook` | fichier `BookRecipes.cs` supprimé |
| `World.Obstacle`, `EnvironmentChange`, `EnvironmentChangeKind`, `LineOfSight`, `ObstacleGeometry`, `ResourceNode.BlockedCells` | plus aucun producteur ni consommateur |
| `IWorld.Obstacles`, `ObstacleRevision`, `LastEnvironmentChanges`, `ClearEnvironmentChanges`, `Books`, `AddBook` | l'interface ne porte plus de géométrie ni de livre |
| `PrismWorldAdapter.Obstacles`, `AddObstacle`, `ReplaceObstacles`, `PlaceConstruction`, `RemoveConstruction` | c'étaient des corps vides |
| Snapshot : `ObstacleSnapshot`, `BookSnapshot`, `WorldChangeSnapshot`, clés `obstacles[]`, `books[]`, `worldChanges[]` | `WorldSnapshot`, `ObservabilitySerializer` |
| Événements : `world.construction_placed`, `world.construction_removed`, `world.book_written`, `world.book_read`, trame `world_delta` | `ObservabilityContract`, `EventSensor.World`, `ObservabilityTickEmitter`, `ObservabilitySerializer` |
| Persistance : `ObstacleSnapshotDto`, `BookSnapshotDto`, champs `Obstacles`/`Books` de `WorldSnapshotDto`, reprise des livres | `SimulationSnapshot`, `SimulationSnapshotCodec`, `SimulationSnapshotRestorer` |
| `SimulationFactory` : commentaire et pose de layout d'obstacles | inchangé pour les territoires |

**Le contrat SYNE↔PRISM ne change pas.** `world_initialized.world.obstacles[]` et
`cells[].obstacles[]` restent dans la description 1.1 et restent **vides** : PRISM est la seule
autorité (REV-45). Retirer ces champs aurait modifié un contrat vers un module que ce lot ne touche
pas.

### 3.3 Tests

La suite passe de 896 à 877 tests : **19 tests nets retirés avec leur code**. Sont supprimés :
`BookRecipeTests` en entier, `ObservabilityConstructionTests` en entier, les tests livres de
`SimulationLoopTests` et d'`ObservabilityTerritoryTests`, les trois tests de layout d'obstacles
du validateur, le test NaN de layout, les tests de mouvement dans un obstacle
(`ActionExecutorTests`, `CognitionPipelineTests`). Les assertions d'ablation sur `world.events` et
`world.books` partent avec les clés. Les huit fichiers de déterminisme qui posaient deux obstacles
en no-op ne les posent plus. Le test de drain des tampons est **réécrit**, pas supprimé : il
draine désormais un changement de saison au lieu d'un livre, et garde son intention. Le test de
section partielle de `ConfigLoaderTests` est réécrit sur les territoires au lieu du layout
d'obstacles.

### 3.4 Documentation vivante

`docs/syne/CONFIGURATION.md` (§6.8, §6.11, §6.13, liste des sections éteintes, exemple JSON),
`docs/syne/API_CONTRACTS.md` (§2, §2.1, §2.2, §2.3, retraits 0.10.0), `docs/ETAT-DES-MODULES.md`
(les trois lignes du tableau, section de retrait), `docs/syne/SYSTEMS_SPEC.md`,
`docs/syne/DETERMINISM.md`, `docs/syne/DATA_MODEL.md`, `docs/syne/TESTING.md`,
`docs/syne/ISSUES.md` (SYNE-071 et SYNE-121 passent en RETIRÉ), `docs/syne/PERSISTENCE.md`,
`docs/syne/adr/ADR-014-calibration-baselines.md`. L'historique reste dans les CHANGELOG et dans
les rapports datés.

## 4. Preuve observable

**Aucune section n'est allumée : il n'y a donc rien à prouver en run.** Les trois sections sont
retirées, pas corrigées. La preuve demandée pour une section allumée — un observable produit
pendant un run — ne s'applique à aucune d'elles.

Ce qui est prouvé à la place, et qui est le point sensible :

- **Le message `world.events` (journal du monde) est toujours émis.** C'est un type de trame, pas
  la clé de configuration retirée. `ObservabilityTerritoryTests` et les tests de l'émetteur
  passent, journal compris.
- **Les territoires restent observables** : leur test d'émission et de snapshot passe, inchangé.
- **Les recettes de `agents.knowledge` restent injectées** : leurs tests passent, inchangés.

## 5. Déterminisme et empreintes

Aucune de ces capacités n'était active : la trajectoire doit être **identique**. Mesure :

| Valeur | Avant (REV-73) | Après (REV-75) |
| :-- | :-- | :-- |
| Empreinte de perception (25 entités, 200 ticks, graine 12345) | `0x1154163047aa036c` | `0x1154163047aa036c` (inchangée) |
| `stateChecksum` CLI 100 agents × 200 ticks, graine 12345 | `0x9b1846106418c88b` | `0x9b1846106418c88b` (deux dossiers d'export distincts) |
| `stateChecksum` avec `--disable salience` | `0x76d81287deaade07` | `0x76d81287deaade07` |

**Aucune empreinte de référence n'est recalculée : aucune n'a changé.** Le déterminisme bit à bit
reste vrai : deux runs de même graine rendent la même empreinte, et
`FullPipeline_SameSeed_IsBitForBitReproducible`, `CapabilityAblationTests` et
`ObservabilityNonIntrusionTests` le verrouillent en test.

## 6. Ce qui reste éteint, et la pièce à part

**Aucune des trois sections ne reste éteinte** : elles sont retirées.

**Pièce à part — le livre comme action choisie.** Si un jour un agent doit transmettre un savoir
matériellement, il faut une **capacité**, pas une clé de configuration :

1. un **désir** de transmettre (ou de consulter) un savoir, né d'une croyance et d'un coût ;
2. une **action** `Write`/`Read` dans le catalogue, avec cible (un support) et coût énergétique ;
3. une **contrepartie de lecture** qui n'est pas un chiffre posé en principe : la recette lue
   devient une croyance durable, et le lecteur peut la citer ;
4. une trace d'observabilité propre, au moment de l'action.

Tant que ces quatre pièces n'existent pas, aucun livre dans SYNE. La connaissance des recettes,
elle, est disponible sans livre (`agents.knowledge`, `agents.knowledge.recipes[]`).

**Seconde pièce (déjà tranchée, hors lot)** : aucun flux PRISM → SYNE pour les obstacles. Il
n'existera pas sans expérience qui le justifie (REV-45 §6). PRISM reste l'autorité.

## 7. Contrats

| Contrat | Version | Effet |
| :-- | :-- | :-- |
| Observabilité SYNE | `0.9.0 → 0.10.0` | Retraits : `obstacles[]`, `books[]`, `worldChanges[]` du snapshot ; `world_delta`, `world.construction_placed/removed`, `world.book_written/read`. Aucun run ne change : ces champs étaient vides ou jamais émis |
| SYNE ↔ PRISM | `1.1` (inchangé) | `world_initialized.obstacles[]` reste, vide |
| Persistance SYNE | schéma `5` (inchangé) | Un fichier antérieur qui porte `books`/`obstacles` se lit encore : une liste absente vaut une liste vide |
| Moteur (`engineVersion`) | `0.20.0` (inchangé) | Aucune règle de simulation n'est modifiée |

## 8. Contrôles exécutés

| Contrôle | Résultat |
| :-- | :-- |
| `dotnet build syne/Syne.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet test syne/Syne.sln -c Release` | **877/877** (631 `Simulation.Core.Tests`, 246 `Simulation.Console.Tests`), 0 échec |
| `dotnet test prism/Prism.sln -c Release` | **290/290** (99 `Prism.Host.Tests`, 104 `Prism.Viewer.Tests`, 63 `Prism.Content.Tests`, 24 `Prism.Bots.Tests`), 0 échec — PRISM n'est pas modifié par ce lot |
| `python scripts/release/check_versions.py` | lit les cinq sources, code 0 |
| `python scripts/check_docs.py` | aucun écart bloquant, code 0 |
| Déterminisme | deux runs CLI identiques → `0x9b1846106418c88b` ; `--disable salience` → `0x76d81287deaade07` |
| Empreinte de perception épinglée | `0x1154163047aa036c`, inchangée |

PRISM n'est pas modifié : sa suite est exécutée pour constater l'absence d'effet de bord.

## 9. Fichiers

**Supprimés** : `World/Book.cs`, `World/Obstacle.cs`, `World/EnvironmentChange.cs`,
`World/LineOfSight.cs`, `Simulation/SimulationLoop.Books.cs`, `Cognition/BookRecipes.cs`,
`Configuration/BookSettings.cs`, `Configuration/StaticObstacleSettings.cs`,
`Simulation.Core.Tests/Cognition/BookRecipeTests.cs`,
`Simulation.Console.Tests/ObservabilityConstructionTests.cs`.

**Moteur** : `WorldSettings`, `KnowledgeSettings`, `SimulationOptionsValidator`, `IWorld`,
`PrismWorldAdapter`, `WorldDescription`, `ResourceNode`, `SimulationLoop` (+ `Seasons`,
`Territories`), `CognitionPipeline.Observation`, `Knowledge.Recipes`, `WorldSnapshot`,
`ObservabilitySerializer`, `ObservabilityContract`, `EventSensor.World`, `SimulationSnapshot`,
`SimulationSnapshotCodec`, `SimulationSnapshotRestorer`.
**Console** : `ObservabilityTickEmitter`.
**Profil** : `configs/simulation/full.json`.
**Tests** : 14 fichiers adaptés, 2 supprimés, 2 réécrits sur une autre capacité.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Création | Règle du propriétaire : trois sections sans fonction sont retirées, pas réglées |
