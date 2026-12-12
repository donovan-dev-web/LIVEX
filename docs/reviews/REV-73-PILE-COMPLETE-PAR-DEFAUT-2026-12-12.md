# REV-73 — La pile complète par défaut : les quatorze sections SYNE

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Objet** : appliquer la règle du propriétaire — la configuration de référence est la **pile
complète** ; un drapeau ne sert qu'à **retirer** une capacité — aux quatorze sections encore
éteintes par défaut
**Statut** : [FAIT — onze sections allumées et prouvées, trois signalées et laissées éteintes]
**Amont** : [REV-72](REV-72-PRODUCTION-PAR-DEFAUT-2026-12-12.md) (production par défaut)

---

## 1. La règle appliquée

La production est devenue une capacité par défaut (REV-72). Le même rapport a relevé quatorze
sections SYNE restaient éteintes et contredisaient la règle. Ce lot les traite dans l'ordre
demandé : **inventaire d'abord**, puis allumage **par familles**, tests après chaque famille,
recalibration, drapeaux d'ablation.

Une section **qui n'a pas de fonction** ne s'allume pas : elle est signalée (§2), avec la preuve
qu'elle est inerte. On ne simule pas un module.

---

## 2. Inventaire des quatorze sections

« Prête » veut dire : le mécanisme est branché, un test ou une mesure le prouve, et l'allumer
change quelque chose d'observable.

| # | Section | Ce qu'elle active réellement | Effet si on l'allume | Prête ? | Décision |
| :-- | :-- | :-- | :-- | :-- | :-- |
| 1 | `agents.knowledge` | Injecte les recettes déclarées en **croyances durables** (source `config`, confiance 1, jamais décrues) à la création de chaque esprit | Croyances `recipe-*` en plus ; aucun candidat de décision nouveau (les faits de recette ne sont pas des cibles) | **Oui** (`RecipeKnowledgeTests`, `BookRecipeTests`, persistance) | **Allumée**, avec les deux recettes de référence (`make_stone_head`, `craft_stone_pickaxe`) — sans recette, l'activer n'injecterait rien |
| 2 | `agents.planner` | Planificateur : plan = suite d'étapes dérivée de l'intention, cache borné, replanification sur échec | L'étape **réellement exécutée** est celle du plan : un agent arrivé à sa cible publie la consommation (`eat`) au lieu de la poursuite | **Oui** (`PlannerTests`, traces REV-46) | **Allumée** |
| 3 | `agents.actions.plans` | Bibliothèque de plans candidats : ajoute `take` (si `greed` ≥ 1 et place libre) et `trade` (si pair de confiance > 0,5) aux objectifs de besoin | Candidats supplémentaires à la délibération ; exige l'inventaire | **Oui** (`AdrCognitivePrimitivesTests`) | **Allumée** |
| 4 | `agents.actions.inventory` | Inventaire porté (`MindState.Inventory`) : `take`/`give`/`trade` opèrent dessus ; `eat`/`drink` peuvent consommer la réserve portée | État d'inventaire visible par esprit ; **aucune décision ne change seule** (mesure REV-41 confirmée) | **Oui** (`InventoryTests`, `AdrCognitivePrimitivesTests`) | **Allumée** |
| 5 | `agents.actions.salience` | Décide **quand** délibérer entre deux délibérations planifiées (franchissement de seuil, condition critique, filet périodique) | Une intention est **tenue** au lieu d'être retirée à chaque tick : trajectoire différente (mesurée) | **Oui** (`CognitionPipelineTests`, REV-41 : 34 663 délibérations contre 5 000) | **Allumée** |
| 6 | `agents.actions.commitments` | Demande d'aide (`Request`), réponse positive, `Commitment`, objectif d'aide pondéré par la confiance, résolution (honoré / expiré) | Engagements et mouvements de confiance quand la faim devient critique | **Oui** (câblé ; traces `production_engagement` et `commitments[]` depuis REV-46) | **Allumée** |
| 7 | `desires.instrumental` | Sécurité alimentaire : `secureFood` (aller à la source connue) puis `take` quand la faim **projetée** franchira son seuil | Candidat de constitution de stock ; **exige l'inventaire** (validateur) | **Oui** (`InstrumentalDesiresTests`) | **Allumée** (avec l'inventaire) |
| 8 | `world.events` | **Rien.** Aucun type d'événement de monde n'est défini, aucun consommateur de `World.Events` n'existe dans `Simulation.Core` | Rien, quel que soit le profil | **Non** (REV-41 §4) | **Reste éteinte** : clé inerte, signalée |
| 9 | `world.obstacles` | **Rien côté SYNE.** Depuis SYNE-220 étape 3c, la géométrie appartient à PRISM : `PrismWorldAdapter.Obstacles` rend une liste vide, `AddObstacle`/`ReplaceObstacles`/`PlaceConstruction` sont des corps vides | Rien : `snapshot.obstacles[]` reste `[]`, le launcher lit PRISM | **Non** (REV-45, décisions du propriétaire du 12 décembre) | **Reste éteinte** : inerte par architecture, signalée |
| 10 | `world.seasons` | Cycle de saisons = fonction pure du tick (0 tirage) : module la régénération/dégradation et émet `world.season_changed` | Régénération saisonnière des réserves ; événement au tick de bascule | **Oui** (`SeasonTests`, REV-41 : bascule au tick 360) | **Allumée** |
| 11 | `world.territories` | Zones « points de survie » posées au peuplement (REV-44), appartenance = fonction pure des positions, événements + snapshot `territories[]` | Observation seule : **aucune décision d'agent ne change** ; sans zone déclarée, rien à observer | **Oui** (`TerritoryTests`, REV-44 a câblé les deux appels manquants) | **Allumée** ; le **contenu** (où sont les zones) reste une décision de campagne |
| 12 | `world.books` | **API de la boucle** : `WriteBook`/`ReadBook`, coût d'écriture, apprentissage des recettes déclarées. Aucune action, aucun désir ne les appelle | Rien dans un run : aucun livre n'est écrit ni lu | **Non en run** (API only, REV-41 §1, décision V0.1) | **Reste éteinte** : signalée |
| 13 | `groups.coPresenceTrust` | Confiance réciproque bornée entre agents proches (rayon 6, +0,08/tick, plafond 0,5), appliquée avant la revue des groupes | Les groupes peuvent se former **sans message** ; seuil de lien atteignable à `maxSendsPerTick = 0` | **Oui** (`CoupledStepTests`, `GroupSystemTests`) | **Allumée** |
| 14 | `communication.relayEnabled` | Relais entité-à-entité d'un message compris, borné par `maxHops`, confiance dégradée par saut | Nettement plus de messages (REV-41 : 35 717 `message_sent` contre 11 500), donc des croyances apprises par relais | **Oui** (`CommunicationSystemTests`, `CommunicationAntiRelayTests`) | **Allumée** |

**Synthèse** : onze sections sur quatorze sont fonctionnelles et allumées. Trois ne le sont pas —
`world.events` (aucun consommateur), `world.obstacles` (géométrie chez PRISM), `world.books`
(API sans appelant). Elles restent éteintes et sont consignées (§6).

---

## 3. Allumage par familles, et ce qui a cassé

### Famille 1 — cognition (`agents.*`, `desires.instrumental`)

`agents.knowledge` (avec ses deux recettes), `agents.planner`, `agents.desires.instrumental`.

Deux défauts trouvés, tous deux corrigés :

1. **L'affinité de groupe comptait la connaissance innée.** Tous les esprits partagent les mêmes
   recettes `config` : le critère « une part commune avec ce pair » (décision n°24) devenait vrai
   pour **toute** paire, et des groupes se formaient sans aucun vécu commun. Correctif :
   `GroupSystem.Affinity` ignore les croyances de source `config` (une connaissance innée est
   identique pour tous, elle ne distingue personne).
2. **Le garde-fou de la production testait la présence d'un graphe de recettes.** Avec des
   recettes par défaut, il aurait allumé un désir de production **local** sans exécutif : les
   agents auraient poursuivi un but sans effet. Correctif : le désir n'est formé que si un
   **exécutif de production** existe (mode couplé PRISM). La règle « pas de vœu pieux » est
   conservée, son test devient le bon.

### Famille 2 — actions (`actions.*`)

`plans`, `inventory`, `salience`, `commitments` — et, avec l'inventaire, `desires.instrumental`
(le validateur refuse un stock sans contenant : les deux se retirent ensemble).

Un défaut trouvé et corrigé, sur les **gardes de coquille** du validateur : trois erreurs
refusaient un contenu déclaré sur une section éteinte (`agents.knowledge.recipes`,
`world.territories.zones`, `world.obstacleLayout`). Elles rendaient **impossible** l'ablation
`--disable` sur tout profil qui porte son contenu — dont le profil par défaut, qui déclare
désormais ses recettes. Elles sont retirées : une section éteinte **ignore** son contenu.

Effet mesuré : la **saillance** change la trajectoire (elle décide quand délibérer) ; l'inventaire
seul **ne** la change pas, ce que REV-41 avait déjà relevé (« câblé, sans objet » sur ce
scénario) — l'ablation se prouve donc sur l'état du mécanisme (inventaire absent), pas sur la
trajectoire.

### Famille 3 — monde (`world.*`)

`world.seasons` et `world.territories` allumées. `world.events`, `world.obstacles` et
`world.books` **restent éteintes** (§2, lignes 8, 9 et 12) : famille partiellement appliquée,
parce que trois sections n'ont pas de fonction à allumer.

### Famille 4 — groupes et communication (`groups.*`, `communication.*`)

`groups.coPresenceTrust` (rayon 6, +0,08/tick, plafond 0,5 — paramètres de campagne inchangés) et
`communication.relayEnabled` allumées. `SimulationProfiles.Reference()` déclare désormais le
relais explicitement : le chemin HTTP (`config ?? ReferenceJson()`) ne doit pas dépendre d'un
défaut.

**Tests touchés** (assumptions « éteint par défaut ») : `AdrDeterminismNeutralTests`,
`OptionalPrimitivesAuditTests`, `AdrCognitivePrimitivesTests`, `InstrumentalDesiresTests`,
`CognitionPipelineTests`, `CoupledStepTests`, `TerritoryTests`, `SeasonTests`,
`ConfigLoaderTests`, `ConfigLoaderMergeJsonTests`, `RecipeKnowledgeTests`,
`RecipeKnowledgePersistenceTests`, `BookRecipeTests`, `SimulationOptionsValidatorTests`.
Chacun est passé d'une assertion « éteint par défaut » à une **ablation explicite**, ou à la
nouvelle valeur attendue avec son motif.

---

## 4. Recalibration

L'altération de trajectoire est attendue. `engineVersion` passe de **0.19.0** à **0.20.0**
(bump MINOR, `VERSIONING.md`).

| Valeur de référence | Avant | Après | Où |
| :-- | :-- | :-- | :-- |
| Empreinte de perception (25 entités, 200 ticks, graine 12345) | `0x61d66ce1d9143f2d` | **`0x1154163047aa036c`** | `ObservabilityNonIntrusionTests.PlainRun_StillReproducesThePinnedPerceptionChecksum` |
| `stateChecksum` CLI (100 agents, 200 ticks, graine 12345) | non épinglée | **`0x9b1846106418c88b`** | mesure de ce rapport |
| `stateChecksum` avec `--disable salience` (même run) | — | `0x76d81287deaade07` | mesure de ce rapport |

**Cause isolée** : la saillance décide désormais quand délibérer (une intention est tenue au lieu
d'être retirée à chaque tick), et les désirs instrumentaux ajoutent un candidat de constitution de
stock porté par l'inventaire actif.

**Le déterminisme bit à bit reste vrai** : deux exécutions de la même graine rendent
`0x9b1846106418c88b` (mesure de ce rapport, deux dossiers d'export distincts), et
`FullPipeline_SameSeed_IsBitForBitReproducible` + `CapabilityAblationTests` le verrouillent en
test. Deux exécutions de la même **ablation** rendent la même empreinte.

---

## 5. Drapeaux d'ablation

Nouveau drapeau **`--disable <sections>`** (liste séparée par des virgules, répétable) : il
**retire** une capacité de la pile complète. Douze valeurs : `knowledge`, `planner`, `plans`,
`inventory`, `salience`, `commitments`, `instrumental`, `production`, `seasons`, `territories`,
`co-presence`, `relay`. Une valeur inconnue est refusée (code 2) avec la liste acceptée.
`--no-production` reste l'alias historique de `--disable production`.

`--disable inventory` retire **aussi** les désirs instrumentaux : un stock sans contenant est
refusé par le validateur, et l'ablation doit rester une configuration valide.

Ablation vérifiée par `CapabilityAblationTests` (9 cas) : chaque section s'éteint par son drapeau,
la configuration reste valide, une section inconnue est refusée, le mécanisme est réellement
absent, la saillance retirée change la trajectoire, et deux exécutions de la même ablation sont
identiques. Documentation : `docs/syne/CONFIGURATION.md` §6.17.

---

## 6. Défaut annexe — `--simulation reference`

**Constat** : le drapeau était validé contre les scénarios connus puis ignoré par
`ApplyCliOverrides`. Il « ne changeait aucune option », donc il mentait sur son nom.

**Décision : il fait ce qu'il annonce, il ne disparaît pas.** `Program.ResolveOptions` applique
désormais `SimulationProfiles.Reference()` comme **base explicite** quand le drapeau est présent,
puis `--config` surcouche. Motif : le profil de référence est ce que le drapeau nomme ; le
Launcher et le chemin HTTP ne doivent pas dépendre d'un défaut supposé identique. Le profil valant
aujourd'hui exactement les défauts intégrés (ADR-016), **aucune trajectoire ne change** — le
drapeau gagne un sens sans coûter un recalage. Preuve :
`CapabilityAblationTests.SimulationReference_AppliqueLeProfilDeReference` et
`…_SurcoucheConfig_GardeLaPrioriteDeLaConfig`.

---

## 7. Ce qui reste éteint, et pourquoi

| Section | Motif | Ce qu'il faudrait |
| :-- | :-- | :-- |
| `world.events` | Aucun consommateur, aucun type d'événement de monde défini (REV-41 §4). À ne pas confondre avec le **message d'observabilité** `world.events` (REV-47), qui est un type de trame, pas une capacité de simulation | Une conception d'événements de monde, ou le retrait de la clé — décision, pas réglage |
| `world.obstacles` | La géométrie appartient à PRISM (SYNE-220 étape 3c). `world.obstacleLayout` est lu et validé sans effet ; le launcher affiche les obstacles de PRISM | Un flux PRISM → SYNE (ajout au contrat SYNE↔PRISM), justifié par une expérience — décision du propriétaire déjà consignée (REV-45 §6) |
| `world.books` | API de la boucle sans appelant : aucune action, aucun désir n'écrit ni ne lit (décision V0.1) | Un désir et une action d'écriture/lecture, plus une contrepartie de lecture (SYNE-131) |

**Pièces à part, hors de ce lot** :

1. **Exécutif de production local.** Le désir de production reste **couplé-only** : le moteur
   local n'a ni décomposition de recettes ni exécution. Le garde-fou du §3 le dit maintenant
   explicitement au lieu de le déduire d'un graphe de recettes.
2. **Contenu de monde.** Les zones de territoire et les obstacles de `full.json` sont du contenu
   de campagne : `world.territories` est active mais n'a rien à observer sans zone déclarée. Le
   placement se décide une fois, avec les packs d'expérience (REV-44 §8, REV-49/51/52).
3. **`world.events` / `world.books`** : conception ou retrait, comme ci-dessus.

---

## 8. Contrôles exécutés

| Contrôle | Résultat |
| :-- | :-- |
| `dotnet build Syne.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet test Syne.sln -c Release` | **896/896** (647 `Simulation.Core.Tests`, 249 `Simulation.Console.Tests`), 0 échec |
| `dotnet test prism/Prism.sln -c Release` | **290/290** (99 `Prism.Host.Tests`, 104 `Prism.Viewer.Tests`, 63 `Prism.Content.Tests`, 24 `Prism.Bots.Tests`), 0 échec — PRISM n'est pas modifié par ce lot |
| `python scripts/release/check_versions.py` | lit les cinq sources, code 0 |
| `python scripts/check_docs.py` (garde-fou documentaire) | `Aucun écart bloquant`, code 0 |
| Déterminisme bit à bit | deux runs CLI identiques → `0x9b1846106418c88b` ; deux runs ablatés identiques → `0x76d81287deaade07` |

PRISM n'est pas modifié par ce lot : sa suite est exécutée pour constater l'absence d'effet de
bord, pas pour valider le travail.

---

## 9. Fichiers modifiés

**Moteur** : `KnowledgeSettings`, `PlannerSettings`, `PlansSettings`, `InventorySettings`,
`SalienceSettings`, `CommitmentSettings`, `InstrumentalSettings`, `SeasonSettings`,
`TerritorySettings`, `CoPresenceTrustSettings`, `CommunicationSettings`,
`SimulationProfiles`, `SimulationOptionsValidator`, `CliArgs`, `CognitionPipeline`,
`Knowledge.Recipes`, `GroupSystem.Affinity`, `ObservabilityContract`.
**Console** : `Program` (`ResolveOptions`, `ApplyDisableSections`).
**Profil** : `configs/simulation/reference.json` (pile complète déclarée).
**Version** : `syne/Directory.Build.props`, `syne/component.json` (0.20.0).
**Tests** : 15 fichiers adaptés, `CapabilityAblationTests` ajouté.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Création | Règle du propriétaire : la pile complète est la référence ; onze sections allumées, trois signalées |
