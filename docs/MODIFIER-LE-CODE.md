# MODIFIER-LE-CODE — Recettes de modification

**Composant** : LIVEX (général)
**Statut** : [VÉRIFIÉ PARTIELLEMENT — CHEMINS VÉRIFIÉS, COMMANDES NON EXÉCUTÉES]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`ARCHITECTURE.md`](ARCHITECTURE.md), [`NAMING_CONVENTIONS.md`](NAMING_CONVENTIONS.md), [`syne/CONFIGURATION.md`](syne/CONFIGURATION.md), [`prism/CONFIGURATION.md`](prism/CONFIGURATION.md), [`prism/API_CONTRACTS.md`](prism/API_CONTRACTS.md)

---

## Ce qui a été vérifié, et ce qui ne l'a pas été

| Élément | État |
| :-- | :-- |
| Chemins de fichiers cités | **Vérifiés** sur le disque le 12 décembre 2026 |
| Numéros de ligne cités | **Lus** dans le fichier, à cette date |
| Projets de test cités | **Existants** sur le disque |
| Commandes `dotnet test` et `pytest` | **Non exécutées** : aucune n'a été lancée pour écrire cette page |
| Résultat d'un test après modification | **Inconnu** : c'est à toi de le constater |

Une recette dit où regarder et dans quel ordre. Elle ne remplace pas l'exécution.

## Comment lire cette page

Ce n'est pas une page de référence. Chaque section est une recette : elle part d'une intention et va jusqu'au test qui prouve que la modification tient.

Les recettes suivent le même plan : ce que tu veux faire, les fichiers à ouvrir dans l'ordre, les points de vigilance, les tests à relancer, ce qui doit suivre ailleurs, l'effet sur les empreintes.

Deux conventions :

- « Chaîne réelle » veut dire l'ordre dans lequel le code lit la valeur. Modifier un fichier plus loin dans la chaîne ne sert à rien si l'entrée n'est pas déclarée plus haut.
- Une commande marquée **non exécutée** n'a pas été lancée sur cette machine pendant l'écriture de cette page. Le projet et le chemin sont vérifiés ; le résultat ne l'est pas.

## Table des recettes

| Recette | Sujet | Effet sur les empreintes |
| :-- | :-- | :-- |
| [R1](#r1--ajouter-une-clé-de-configuration-syne) | Ajouter une clé de configuration SYNE | Aucun, sauf si le défaut change un comportement de jeu |
| [R2](#r2--ajouter-une-clé-de-configuration-prism) | Ajouter une clé de configuration PRISM | Aucun, sauf si le défaut change la génération ou une règle |
| [R3](#r3--ajouter-un-événement-ou-un-champ-dobservation) | Ajouter un événement ou un champ d'observation | Ré-épinglage probable : le canal d'observation entre dans la cognition |
| [R4](#r4--ajouter-un-paramètre-au-monde) | Ajouter un paramètre au monde | Ré-épinglage des empreintes de monde |
| [R5](#r5--ajouter-une-capacité-à-un-agent) | Ajouter une capacité à un agent | Aucun tant qu'aucun agent ne l'utilise |
| [R6](#r6--corriger-un-défaut-dans-une-mesure-ou-une-porte) | Corriger un défaut dans une mesure ou une porte | Aucun ; un rapport daté ne se réécrit pas |
| [R7](#r7--produire-et-distribuer-une-version) | Produire et distribuer une version | Aucun sur les runs ; le `contentHash` change si le pack change |

---

## R1 — Ajouter une clé de configuration SYNE

### 1. Ce que tu veux faire

Régler un nouveau paramètre du moteur SYNE dans un fichier JSON, avec une borne vérifiée au chargement.

### 2. Les fichiers à ouvrir, dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | `syne/Simulation.Core/Configuration/SimulationOptions.cs` | Si la section n'existe pas : ajouter la propriété de section. Les sections existantes sont `Simulation`, `Agents`, `Resources`, `Communication`, `World`, `Random`, `Performance`, `Groups`, `Reproduction` (lignes 16 à 24) |
| 2 | `syne/Simulation.Core/Configuration/<Section>Settings.cs` | Ajouter la propriété et **sa valeur par défaut**. Exemple de référence : `syne/Simulation.Core/Configuration/CommunicationSettings.cs:41` (`TransmissionRange = 50`) |
| 3 | `syne/Simulation.Core/Configuration/SimulationOptionsValidator.cs` | Ajouter la règle dans `Validate` (`:18`) ou dans une méthode `Validate…` dédiée (`:604`, `:624`, `:678`) ; écrire le message en français avec la valeur reçue, comme `:146` |
| 4 | `configs/simulation/full.json` | Ajouter la clé dans l'**exemple complet**. Ce fichier n'est pas la référence du run par défaut : il montre toutes les clés. La référence est `configs/simulation/reference.json`, lue par `SimulationProfiles.Reference()` (`syne/Simulation.Core/Configuration/SimulationProfiles.cs:71`) et verrouillée par `syne/Simulation.Core.Tests/Configuration/ReferenceProfileParityTests.cs` |
| 5 | `docs/syne/CONFIGURATION.md` | Ajouter la ligne au tableau de la section, avec le fichier qui la lit et l'effet |
| 6 | `syne/Simulation.Core.Tests/Configuration/` | Ajouter le cas de validation : valeur acceptée, valeur refusée, valeur par défaut. Les tests voisins sont `syne/Simulation.Core.Tests/Configuration/ConfigLoaderTests.cs` et `syne/Simulation.Core.Tests/Configuration/ConfigLoaderMergeJsonTests.cs` |
| 7 | `syne/Simulation.Core/Configuration/CliArgs.cs` | Seulement si la clé doit aussi se régler en ligne de commande |

### 3. Points de vigilance

- **Une clé inconnue fait échouer le chargement.** `ConfigLoader` active `UnmappedMemberHandling.Disallow` (`syne/Simulation.Core/Configuration/ConfigLoader.cs:24`). Une faute de frappe dans le JSON est une erreur, pas un silence : c'est un garde-fou, pas une gêne.
- **Les noms sont en camelCase strict** (`syne/Simulation.Core/Configuration/ConfigLoader.cs:23`). `TransmissionRange` en C# s'écrit `transmissionRange` en JSON.
- **Le défaut vit dans la classe de settings, pas dans le validateur.** La valeur par défaut change le comportement de tous les runs qui ne déclarent pas la clé.
- **Deux noms pour un même objet existent déjà.** `agents.traits` porte `aggressiveness`, `agents.traitRanges` porte `aggression` : voir `docs/syne/CONFIGURATION.md` § 3. Vérifie le nom attendu avant d'en inventer un troisième.
- **Le validateur contrôle la valeur, pas l'orthographe de la clé** (`syne/Simulation.Core/Configuration/SimulationOptionsValidator.cs:77`). Un nom de trait faux passe la validation de valeur et échoue plus tard.

### 3bis. Ce qui rend la clé active

Une clé n'existe que si elle est dans la classe de settings. Le fichier JSON ne crée rien : il écrase une valeur qui a déjà un défaut.

| Situation | Effet réel |
| :-- | :-- |
| Clé dans `<Section>Settings.cs`, absente de `configs/simulation/full.json` | La clé est active avec son défaut. Aucun utilisateur ne la voit, aucun exemple ne la montre |
| Clé dans `configs/simulation/full.json`, absente de la classe | **Le chargement échoue** : `UnmappedMemberHandling.Disallow` (`syne/Simulation.Core/Configuration/ConfigLoader.cs:24`) |
| Clé dans la classe, dans `configs/simulation/full.json`, sans règle de validation | La clé est active et accepte n'importe quelle valeur |

Donc l'ordre est : la classe d'abord, `configs/simulation/full.json` ensuite, le validateur avec. Une clé ajoutée au modèle et laissée hors de `configs/simulation/full.json` ne change pas le comportement du produit, mais elle reste invisible : c'est le piège à éviter, pas une sécurité.

### 4. Les tests à relancer

```bash
dotnet test syne/Simulation.Core.Tests -c Release --filter "FullyQualifiedName~Configuration"
```

**Non exécutée** dans ce lot. Le projet `syne/Simulation.Core.Tests` existe.

### 5. Ce qui doit suivre ailleurs

- `docs/syne/CONFIGURATION.md` : la ligne du tableau, avec clé, défaut, source et effet.
- `configs/simulation/full.json` : l'exemple complet se lit comme la référence des clés.
- `CHANGELOG.md` si la clé change un comportement observable.

### 6. Effet attendu sur les empreintes

Aucun si le défaut reproduit l'ancien comportement. Ré-épinglage si la nouvelle valeur par défaut change une décision d'agent : les trajectoires changent, donc les empreintes de run changent. Où : `syne/Simulation.Console.Tests/CoupledFingerprintTests.cs` pour l'empreinte couplée, `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs` et `prism/Prism.Bots.Tests/R1CampaignTests.cs` pour les dorées de campagne ; la cause s'écrit dans `docs/prism/DETERMINISM.md`.

---

## R2 — Ajouter une clé de configuration PRISM

### 1. Ce que tu veux faire

Régler un paramètre PRISM, soit dans le pack de contenu, soit sur la ligne de commande du host.

### 2. La différence, d'abord

| Cas | Où la valeur vit | Qui la lit | Quand elle est lue |
| :-- | :-- | :-- | :-- |
| Paramètre de simulation ou de contenu | `prism/content/minimal/params.json`, et le fichier du même nom dans tout autre pack, sous `world`, `time`, `perception`, `agent`, `movement`, `growth`, `tools`, `mining`, `food`, `granary`, `mastery`, `updates`, `wear` | Un compilateur de `prism/Prism.Content/` | Une fois, au `Prepare` |
| Option de service | Ligne de commande du host | `prism/Prism.Host/Program.cs` | Au démarrage |

Une valeur de simulation n'a rien à faire dans une option de ligne de commande : le pack est la source reproductible, l'option ne l'est pas.

### 3. Cas A — clé de pack, les fichiers dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | `prism/content/minimal/params.json` | Ajouter la clé sous sa section |
| 2 | `prism/Prism.Content/ContentPackCompiler.cs` | Si la section est nouvelle : la brancher. C'est le point d'entrée du pack |
| 3 | `prism/Prism.Content/<Domaine>RuntimeCompiler.cs` | Lire la clé et produire la table typée. Exemples : `prism/Prism.Content/PerceptionSettingsRuntimeCompiler.cs`, `prism/Prism.Content/MovementRuleRuntimeCompiler.cs`, `prism/Prism.Content/GrowthRuleRuntimeCompiler.cs` |
| 4 | Le consommateur du runtime | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` pour l'hôte, ou le système concerné de `prism/Prism.Core/` |
| 5 | `docs/prism/CONFIGURATION.md` | Ligne du tableau : clé, effet, fichier qui la lit |
| 6 | `prism/Prism.Content.Tests/` | Cas de compilation : clé lue, clé absente, valeur hors bornes |

### 4. Cas B — option de host, les fichiers dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | `prism/Prism.Host/Program.cs` | Analyser l'argument (le fichier compare les chaînes littérales, voir `:64`) |
| 2 | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` | Ajouter le paramètre au constructeur, avec sa valeur par défaut et sa garde `ArgumentOutOfRangeException` (modèle : `automaticCheckpointIntervalTicks`, `:209`) |
| 3 | `docs/prism/CONFIGURATION.md` § 5 | Ligne du tableau des options |
| 4 | `prism/Prism.Host.Tests/` | Cas de démarrage avec l'option, et cas d'option absente |

### 5. Points de vigilance

- **Aucune clé inconnue de `prism/content/minimal/params.json` n'est refusée.** Le compilateur valide les références du pack (tags, objets, matériaux), pas les noms de paramètres. Une clé mal orthographiée n'est lue par personne et ne produit aucune erreur : c'est la dette PRISM-146, ouverte dans `docs/prism/ISSUES.md`. Relis le nom dans le compilateur après l'avoir écrit.
- **Le compilateur fixe les constantes du monde.** `baseZ`, `seaLevelZ`, `borderWidth`, les seuils de filons et les sites d'apparition ne sont pas des clés : ils sont calculés dans `prism/Prism.Content/WorldGenerationConfigCompiler.cs:40-60`. Voir `docs/prism/CONFIGURATION.md` § 4bis.
- **Une valeur par défaut dans le compilateur, une seule.** Deux défauts pour la même clé produisent deux comportements selon le chemin d'appel.
- **Le pack minimal est la référence.** Une clé documentée mais absente de `prism/content/minimal/params.json` n'est ni testée ni exercée.

### 6. Les tests à relancer

```bash
dotnet test prism/Prism.Content.Tests -c Release
dotnet test prism/Prism.Host.Tests -c Release
```

**Non exécutées** dans ce lot. Les deux projets existent.

### 7. Ce qui suit ailleurs

- `docs/prism/CONFIGURATION.md` : tableau des clés ou des options.
- `CHANGELOG.md` si un défaut change.
- Empreintes : voir R4 dès que la clé touche la génération ou une règle de simulation.

---

## R3 — Ajouter un événement ou un champ d'observation

### 1. Ce que tu veux faire

Publier une information de plus dans le flux d'observation, pour qu'un consommateur puisse la lire.

### 2. Avertissement avant de commencer

**Le canal d'observation est une entrée de la cognition.** Un champ de plus peut changer les décisions d'un agent, donc ses trajectoires, donc les empreintes. Ce n'est pas un ajout neutre : c'est un changement de comportement possible, à mesurer.

### 3. Les fichiers à ouvrir, dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | `prism/Prism.Contracts/ContractMessages.cs` | Déclarer l'événement ou le champ |
| 2 | `prism/Prism.Contracts/CommandKinds.cs`, puis `docs/prism/schemas/command-envelope.schema.json` | Si c'est une commande : l'ajouter à `All` et au schéma. La liste est partagée par le dispatch, le schéma JSON et la matrice de tests |
| 3 | `prism/Prism.Contracts/ObservationEnvelopeConverter.cs` | Écrire et relire le champ dans l'enveloppe |
| 4 | L'émetteur, dans `prism/Prism.Host/Ticking/` (dossier de `prism/Prism.Host/Ticking/MacroActionTickPhase.cs`) | Le motif existant est `prism/Prism.Host/Ticking/MacroActionTickPhase.cs:363` pour `macro_step_completed`, `:129` pour `macro_stalled` |
| 5 | `prism/Prism.Host/Hosting/PrismHostRuntime.cs:722` | Le dispatch refuse une commande absente de `CommandKinds.All` : la liste et le dispatch doivent rester d'accord |
| 6 | `prism/Prism.Core/Perception/PerceptionSystem.cs` | Si le champ entre dans l'observation de soi : c'est le système qui produit l'état perçu par l'agent (position, inventaire, abri, site d'abri, bonus de récupération). Un champ ajouté ici change ce que l'agent croit de lui-même |
| 7 | Le consommateur côté SYNE — **conditionnel** | `syne/Simulation.Console/Integration/PrismObservationMapper.cs` traduit l'enveloppe, `syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs` range le fait en croyance. Ce geste ne se fait que si la condition de § 3bis est remplie ; sinon la clé entre dans le tableau de § 3ter comme « non consommée », avec sa raison |
| 8 | Le consommateur côté viewer | `prism/Prism.Viewer/ViewerEntityStore.cs:176` pour un événement affiché |
| 9 | `prism/Prism.Contracts/ProtocolVersion.cs:7` | **Ne pas bumper ici.** La version du contrat a une seule autorité : `docs/prism/CONTRAT-VERSIONS.md`. Un ajout de champ facultatif est un changement MINOR du document ; l'alignement du fil (`ProtocolVersion.Current`) se fait **dans le même changement que PRISM-144**, jamais champ par champ |
| 10 | `docs/prism/API_CONTRACTS.md` | La section concernée, la version, la date, la ligne du journal des changements du contrat |
| 11 | `echos/echos/api/routes.py:600` | Ingestion : `@app.post("/ingest/prism")` (fonction `ingest_prism`, `:601`) doit accepter et stocker le champ. Sans cette étape, le champ circule et meurt |
| 12 | `docs/echos/METRICS_DICTIONARY.md` | Décrire la métrique conservée : libellé, unité, plage, fenêtre, provenance. **V2 : l'analyse est hors périmètre** ; on décrit ce qui est stocké pour que la V3 puisse l'analyser |
| 13 | `docs/echos/API_REST.md` | Si le champ ouvre une route de lecture, la documenter. Une route d'analyse n'ouvre qu'en V3 |

### 3bis. Trois gestes obligatoires, un quatrième conditionnel

Ajouter un élément d'observation demande **trois gestes obligatoires** :

1. l'**émettre** dans `prism/Prism.Core/Perception/PerceptionSystem.cs`, ou dans le système qui remplit `SelfObservation` ;
2. le **décrire** dans `docs/prism/API_CONTRACTS.md` § 5.1 ;
3. l'**ajouter au schéma** `docs/prism/schemas/observation-envelope.schema.json`.

Le quatrième — **le consommer côté SYNE** — est **conditionnel**. Il se fait quand un consommateur peut en faire quelque chose sans qu'on lui invente une règle. La condition tient en deux questions, et il faut deux « oui » :

1. **Le fait manque-t-il à SYNE, ou est-il plus frais que sa source locale ?** Si SYNE produit déjà l'information, la clé est un doublon : son propre ordre de déplacement, son propre temps, sa propre décision. Un consommateur n'y trouverait rien de neuf.
2. **Se rattache-t-il à un objet que SYNE connaît déjà ?** Un identifiant qu'il a lui-même émis, une case qu'il croit, une entité qu'il perçoit, un concept qu'il modélise. Sans ce rattachement, il n'y a rien à comparer et rien à décider : la clé serait rangée et jamais lue.

**L'exemple, et il est récent : `self.lastToolUse` (PRISM-147, 12 décembre 2026).** La clé est émise (`AgentBody.LastToolUse`), décrite au § 5.1, présente au schéma, et **non consommée**. Pourquoi : elle porte `{toolItemTypeId, tick}` et **aucun `commandId`**. SYNE envoie ses ordres avec un identifiant de sa fabrication (`syne:<tick>:<agent>:<kind>`) ; sans cet identifiant dans la clé, il ne peut pas dire lequel de **ses** ordres a pris cet outil. Un consommateur écrirait « un outil a servi au tick N », un fait que ni un désir, ni un planner, ni une priorité ne lit — exactement le code mort qu'une recette à quatre gestes fabrique. **Trois gestes ont suffi, et c'est le bon compte.**

**Le contre-exemple, pour la même période.** `self.sheltered`, `self.shelterSiteId` et `self.fatigueRecoveryBonusPermille` ont un consommateur commun : la croyance `structure-<siteId>` (`PrismObservationMapper.TryMapStructureUse`). Trois clés, un seul consommateur, parce que chacune dit à SYNE quelque chose qu'il ne sait pas : qu'il est abrité, sous quel toit, et avec quel bonus de récupération.

**Le tableau de § 3ter se tient à la main, et il n'y a pas de contrôle automatique.** `scripts/check_docs.py` compare des chemins, des renvois et des sources uniques ; il ne sait pas comparer une promesse de documentation à un consommateur de code. Un contrôle de ce genre coûterait cher en CI et se tromperait souvent. La ligne fausse se corrige au moment où on la voit fausse.

### 3ter. L'état de chaque élément du contrat d'observation

Quatorze éléments : neuf dans `self`, cinq genres d'entrée dans `changes[]`. **Dix sont consommés par SYNE, quatre ne le sont pas** — et chaque absence a sa raison. Une clé déclarée et non consommée n'est pas une faute : c'est un état, écrit ici une fois pour toutes.

| Élément | Émetteur | Consommateur SYNE | État |
| :-- | :-- | :-- | :-- |
| `self.position` | `PerceptionSystem.SelfObservation`, rempli par `AgentLifecycleSystem.ObserveAgents` | `PrismWorldSynchronizer.Apply` (position autoritaire) et `TryReadSelfFeet` (case des pieds) | **Consommé** |
| `self.inventory[]` | idem | `PrismObservationMapper.ToCarriedItemIds` et `ToCarriedQuantities` → `ApplyExternalInventory` (SYNE-223) | **Consommé** |
| `self.sheltered` | `StructureEffectConsumer.QueryShelter`, appelé par `ObserveAgents` | `PrismObservationMapper.TryMapStructureUse` → croyance `structure-<siteId>` (SYNE-222) | **Consommé** |
| `self.shelterSiteId` | idem | idem | **Consommé** |
| `self.fatigueRecoveryBonusPermille` | idem | idem, en attribut `shelterBonusPermille` | **Consommé** |
| `self.onPath` | `AgentLifecycleSystem`, ordre de déplacement en cours | aucun | **Non consommé** : SYNE a émis cet ordre lui-même, il le connaît déjà ; un consommateur rangerait un doublon |
| `self.night` | `AgentPerceptionTickPhase`, `CalendarSnapshot.IsNight` | aucun | **Non consommé** : aucune règle de SYNE ne dépend du jour ou de la nuit (`SimulationClock` ne donne qu'une échelle de temps) |
| `self.masteries` | `MasterySystem.Snapshot()`, une passe par tick | aucun | **Non consommé** : SYNE n'a aucune notion de maîtrise (aucune occurrence de `maîtrise` ni de `mastery` dans `syne/`) |
| `self.lastToolUse` | `AgentBody.LastToolUse`, depuis PRISM-147 | aucun | **Non consommé** : la clé ne porte pas de `commandId`, donc SYNE ne peut pas la rattacher à l'ordre qui a pris l'outil (§ 3bis) |
| `changes[]` — `Block` | `PerceptionSystem.AddColumnBlocks` | obstacle (`PrismObservationMapper.MapEntry`) et cible de gisement (`TryMapResourceNode`) | **Consommé** |
| `changes[]` — `GroundItem` | `PerceptionSystem.AddNearbyGroundItems` | `node` : libellé, quantité, cible de nourriture | **Consommé** |
| `changes[]` — `Agent` (dont `engagement`) | `PerceptionSystem.AddNearbyAgents`, `AgentLifecycleSystem.EngagementFor` | croyance `entity-<id>` pour la position, croyance `activity` pour l'engagement | **Consommé** (croyance seulement, voir la note) |
| `changes[]` — `RegionSummary` | `PerceptionSystem.AddRegionSummaries` | `PrismObservationMapper.ToSpatialChunks` → mémoire spatiale par chunk (SYNE-221) | **Consommé** |
| `changes[]` — `ConstructionSite` | `PerceptionSystem.AddNearbyConstructionSites` | croyances `site-<id>` : état et avancement (SYNE-222) | **Consommé** |

**Compte : 14 éléments, 10 consommés, 4 non consommés** (`onPath`, `night`, `masteries`, `lastToolUse`). Les quatre sont dans `self` ; les cinq genres de `changes[]` sont tous consommés.

**Ce que « consommé » ne dit pas.** Remplir une croyance ne prouve pas qu'une décision la lit. La croyance `activity`, écrite depuis `engagement`, est relue par `ContentionCost.FreshestOccupationAge` (une fonction testée, sans appelant de production) et par la console ; aucun planner, désir ni priorité ne la lit. C'est l'état assumé depuis REV-60, pas un oubli.

### 4. Points de vigilance

- **Le fil et le document disent le même numéro.** `ProtocolVersion.Current` vaut `1.2.0`, comme le document (en-tête, § 8 et journal de `docs/prism/API_CONTRACTS.md`) : PRISM-144 est fermé. Le numéro s'écrit dans `docs/prism/CONTRAT-VERSIONS.md` et se propage dans le même changement ; ne pas empiler un numéro de plus.
- **Une commande sans schéma casse la matrice.** `prism/Prism.Contracts/CommandKinds.cs` porte le commentaire : la liste est partagée par le dispatch, le schéma publié et les tests. Ajouter un kind sans son cas de matrice fait échouer `CommandMatrixContractTests`.
- **L'état de soi tient en neuf éléments, et le contrat dit les neuf.** `position`, `inventory`, `sheltered`, `shelterSiteId`, `fatigueRecoveryBonusPermille`, `onPath`, `night`, `masteries` et `lastToolUse` (`prism/Prism.Core/Perception/PerceptionSystem.cs:136-163`) : c'est ce que le contrat décrit (`docs/prism/API_CONTRACTS.md` § 5.1) et ce que le host émet depuis PRISM-147 (fermé le 12 décembre 2026). **Deux éléments sont facultatifs, et pour deux raisons différentes** : `masteries` manque seulement quand l'hôte tourne sans système de maîtrise (« non publié »), `lastToolUse` manque tant qu'aucune action réussie n'a pris d'outil (« rien à dire encore »). **L'outil en main n'est pas émis** : le noyau n'a pas d'état « outil tenu », il choisit le meilleur outil porté au moment de l'action — c'est une décision de conception, pas un raccordement. `lastToolUse` est un fait passé, pas un état présent. **Ajouter une clé demande trois gestes obligatoires et un quatrième conditionnel** : l'émettre dans `PerceptionSystem`, la décrire dans `API_CONTRACTS.md` § 5.1, l'ajouter au schéma `docs/prism/schemas/observation-envelope.schema.json` — puis, **seulement si** la condition de § 3bis est remplie, la consommer côté SYNE. `self.lastToolUse` est l'exemple d'une clé qui s'arrête aux trois : la consommer aurait écrit un fait que personne ne lit.
- **Le viewer n'est pas la source.** Il affiche ce que le host publie ; ne pas y calculer une valeur absente du flux.
- **Un champ non ingéré casse la chaîne en silence.** Publier, consommer et afficher ne suffit pas : si ECHOS n'ingère pas le champ, il est perdu à la fin du run. Le run aura l'air complet, et la donnée manquera. C'est l'oubli le plus coûteux de cette recette.
- **L'analyse est hors périmètre V2.** Toute la partie analyse d'ECHOS est mise de côté : la refonte est décidée pour la V3 (`docs/echos/ROADMAP.md` § 2 bis). Concrètement, un champ ajouté aujourd'hui s'arrête à l'ingestion et au stockage. Il ne produit ni métrique, ni corrélation, ni écran. La V2 doit donc **émettre et conserver** ce que la V3 analysera — sinon la V3 sera aveugle sur la question, sans moyen de revenir en arrière.
- **Un champ dérivé côté consommateur est un calcul caché.** Si SYNE doit déduire la valeur, ce n'est plus une observation : c'est une règle de cognition, à documenter comme telle.

### 5. Les tests à relancer

```bash
dotnet test prism/Prism.Contracts.Tests -c Release
dotnet test prism/Prism.Host.Tests -c Release --filter "FullyQualifiedName~CommandMatrix"
dotnet test prism/Prism.Host.Tests -c Release
dotnet test prism/Prism.Viewer.Tests -c Release
dotnet test syne/Simulation.Core.Tests -c Release
```

**Non exécutées** dans ce lot. Les quatre projets existent.

### 6. Ce qui suit ailleurs

- `docs/prism/API_CONTRACTS.md` : version, section, journal.
- `docs/prism/ISSUES.md` : PRISM-144 si l'alignement du fil n'est pas fait dans le même changement.
- `syne/CHANGELOG.md` et `CHANGELOG.md` : le contrat SYNE↔PRISM change.
- `docs/prism/CONFIGURATION.md` seulement si le champ se règle par une clé.

### 7. Effet attendu sur les empreintes

Ré-épinglage probable. Le champ entre dans la cognition ; même sans changer une règle, il peut changer un ordre de décision. Mesure avant et après sur une campagne courte avant de conclure.

---

## R4 — Ajouter un paramètre au monde

### 1. Ce que tu veux faire

Changer la forme du monde : relief, eau, filons, apparition, roche.

### 2. Les fichiers à ouvrir, dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | `prism/content/<pack>/params.json` | Ajouter ou changer la clé `world.*` |
| 2 | `prism/Prism.Content/WorldGenerationConfigCompiler.cs` | Lire la clé et la traduire en configuration typée. Le modèle existant est `world.stoneOutcrops`, lu à `:86` |
| 3 | `prism/Prism.Core/World/WorldGenerator.cs` | Le consommateur de la configuration. C'est ici que la valeur devient du terrain |
| 4 | `prism/Prism.Core/World/SurfaceHeightGenerator.cs` | Pour tout ce qui touche le relief et la bordure (`BorderWidth`, `:13`, `:41`, `:54`) |
| 5 | `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs` | Ré-épingler les empreintes de monde, ou constater qu'elles n'ont pas bougé |
| 6 | `docs/prism/WORLD_GENERATION.md` et `docs/prism/CONFIGURATION.md` | Décrire la clé, ou la constante calculée si elle n'est pas réglable |

### 3. Points de vigilance

- **Toute la génération est déterministe.** Une valeur qui change le relief change chaque colonne, donc chaque empreinte de monde.
- **Trois familles de valeurs se ressemblent.** Une clé de pack (`world.stoneOutcrops`), une constante calculée (`baseZ`, `seaLevelZ`, `borderWidth`) et une valeur de matériau (tag `ore` pour les filons) : ne pas documenter l'une pour l'autre.
- **Le pack minimal est épinglé.** Les empreintes de `WorldGenVersion 2` sont figées sur `prism/content/minimal` ; un changement de ce pack demande un ré-épinglage assumé, pas une mise à jour silencieuse.
- **Le test d'empreinte est la preuve.** Un changement de génération sans ré-épinglage laisse la suite rouge : c'est le comportement voulu.

### 3bis. Le `contentHash` et les dorées

Le pack est résumé par un `contentHash`, calculé au chargement (`prism/Prism.Content/ContentPackCompiler.cs`). Ce hash entre dans l'identité du monde et dans les paquets `.livexp`.

| Ce que tu touches | Effet sur le `contentHash` |
| :-- | :-- |
| `prism/content/minimal/params.json`, ou le fichier du même nom dans un autre pack | Nouveau hash : le hash couvre les paramètres |
| Matériaux, objets, recettes, gabarits, croissance, effets, tags | Nouveau hash |
| Code de génération seul, pack inchangé | Hash inchangé ; les empreintes de monde peuvent quand même bouger |

Interdits :

- recaler une dorée **sans écrire la cause** dans le même changement ;
- faire passer une suite rouge en changeant l'empreinte attendue, sans nommer le pack ou le code qui l'a déplacée ;
- recopier un `contentHash` d'un rapport dans le code : la valeur de vérité est celle que produit le compilateur, et les tests la comparent.

Les valeurs courantes du pack minimal et les empreintes de monde vivent dans `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs:17-19` et dans `docs/prism/DETERMINISM.md`. Le recalage de décembre est consigné dans `docs/prism/G2-RECALAGE-2026-12-12.md`.

### 4. Les tests à relancer

```bash
dotnet test prism/Prism.Content.Tests -c Release --filter "FullyQualifiedName~WorldV2Fingerprint"
dotnet test prism/Prism.Content.Tests -c Release
dotnet test prism/Prism.Core.Tests -c Release
```

**Non exécutées** dans ce lot.

### 5. Ce qui suit ailleurs

- `docs/prism/WORLD_GENERATION.md` : la couche concernée.
- `docs/prism/CONFIGURATION.md` : clé réelle, ou constante calculée.
- `docs/prism/G2-REPORT.md` **ne se réécrit pas**. Si le pack minimal change, un nouveau rapport daté (modèle : `docs/prism/G2-RECALAGE-2026-12-12.md`) est créé, et l'ancien reçoit un pointeur.
- `CHANGELOG.md`.

### 6. Effet attendu sur les empreintes

Ré-épinglage. Les empreintes de monde changent si la génération change ; les empreintes de run changent aussi, parce que les agents réagissent à un autre terrain.

---

## R5 — Ajouter une capacité à un agent

### 1. Ce que tu veux faire

Donner aux agents un moyen d'agir de plus : une action, une macro, un objet fabriquable.

### 2. La règle du propriétaire, avant le code

**Le monde pose des lois et offre des capacités. Il ne prescrit pas de comportement.** Une capacité se déclare : elle devient possible, elle ne devient pas obligatoire. Aucun code ne doit forcer un agent à s'en servir, ni pondérer sa décision pour l'y pousser sans que ce soit une règle de cognition documentée.

### 3. Les fichiers à ouvrir, dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | `prism/Prism.Contracts/CommandKinds.cs` | Ajouter le kind à `All` |
| 2 | `prism/Prism.Contracts/CommandPayloadValidator.cs` | Décrire les champs attendus et leurs bornes |
| 3 | `prism/Prism.Host/Hosting/PrismHostRuntime.cs:722` | Vérifier que le dispatch accepte le kind par la liste |
| 4 | `prism/Prism.Core/Actions/` | Le système qui exécute l'action. Modèles voisins : `prism/Prism.Core/Actions/BlockActionSystem.cs`, `prism/Prism.Core/Actions/CraftingSystem.cs`, `prism/Prism.Core/Actions/MacroActionSystem.cs`, `prism/Prism.Core/Actions/ContainerActionSystem.cs` |
| 5 | `prism/content/minimal/` | Déclarer ce que le pack rend possible : `recipes/`, `items`, `materials`, `tools`. Une capacité sans contenu n'existe pas dans le monde |
| 6 | `syne/Simulation.Core/Cognition/` | Côté décideur : la capacité peut être choisie. Ne pas y écrire d'obligation ; si une préférence est nécessaire, c'est une règle de cognition à documenter et à calibrer |
| 7 | `prism/Prism.Host.Tests/CommandMatrixContractTests.cs` | Le cas de matrice pour le nouveau kind |
| 8 | `docs/prism/CONFIGURATION.md`, `docs/syne/ARCHITECTURE.md` | Décrire la capacité et son point d'entrée |

### 4. Points de vigilance

- **Un kind non déclaré est refusé au dispatch.** La liste et le dispatch doivent rester d'accord (`prism/Prism.Host/Hosting/PrismHostRuntime.cs:722`).
- **Le contenu fait partie de la capacité.** Une recette sans objet, un objet sans matériau : le compilateur refuse les références inconnues (`prism/Prism.Content/ContentPackCompiler.cs`).
- **La conservation est auditée.** Une action qui crée ou détruit un objet doit passer l'audit de conservation, sinon les runs seront rejetés.
- **Ne pas confondre capacité et comportement.** Un test qui vérifie « l'agent utilise la nouvelle action » est un test de comportement, pas de capacité. Le test de capacité vérifie que l'action est acceptée, exécutée et conserve les quantités.

### 5. Les tests à relancer

```bash
dotnet test prism/Prism.Contracts.Tests -c Release
dotnet test prism/Prism.Host.Tests -c Release --filter "FullyQualifiedName~CommandMatrix"
dotnet test prism/Prism.Core.Tests -c Release
dotnet test prism/Prism.Content.Tests -c Release
dotnet test syne/Simulation.Core.Tests -c Release
```

**Non exécutées** dans ce lot.

### 6. Ce qui suit ailleurs

- `docs/prism/API_CONTRACTS.md` : nouveau kind, version, journal.
- `docs/prism/CONFIGURATION.md` : clés du pack qui règlent la capacité.
- `CHANGELOG.md`.

### 7. Effet attendu sur les empreintes

Aucun tant qu'aucun agent ne choisit la capacité. Dès qu'un agent la choisit, les trajectoires changent et les empreintes de run changent.

---

## R6 — Corriger un défaut dans une mesure ou une porte

### 1. Ce que tu veux faire

Une mesure est fausse, une porte a été franchie sur une preuve erronée, ou une commande de relevé ne passe plus.

### 2. Les fichiers à ouvrir, dans l'ordre

| Ordre | Fichier | Ce qu'on y fait |
| :-- | :-- | :-- |
| 1 | La commande de la mesure | Rejouer la commande avant de conclure. Le protocole est dans `docs/LIRE-UNE-MESURE.md` |
| 2 | Un nouveau rapport daté dans `docs/prism/` | Écrire un rapport neuf, à sa date. Modèles : `docs/prism/G2-REPORT.md`, `docs/prism/L6-REPORT.md`, `docs/prism/G5-R3-REPORT.md` |
| 3 | `docs/governance/PORTES-G0-G8.md` | Mettre à jour l'état de la porte et pointer le nouveau rapport |
| 4 | `docs/governance/CHIFFRES-CANONIQUES.md` | Seulement si la valeur est une valeur canonique. Les comptes de tests ne s'y écrivent plus : § 3 donne la commande et la date |
| 5 | `docs/prism/PERFORMANCE.md` ou `docs/syne/PERFORMANCE.md` | La ligne de mesure datée, avec périmètre et source |
| 6 | `CHANGELOG.md` | Une ligne : ce qui était faux, ce qui est corrigé, la date |

### 2bis. Où écrire une empreinte nouvelle

Une empreinte ne s'écrit ni dans un récit, ni dans un rapport ancien. Trois emplacements, pas quatre.

| Nature | Fichier |
| :-- | :-- |
| Empreinte de monde, pack minimal | `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs:17-19` |
| Empreinte de monde, graines synthétiques `WorldGenVersion 1` | `prism/Prism.Core.Tests/DeterministicCoreTests.cs` |
| Empreinte de campagne, niveau octets | `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs`, `prism/Prism.Bots.Tests/R1CampaignTests.cs` |
| Empreinte couplée SYNE↔PRISM | `syne/Simulation.Console.Tests/CoupledFingerprintTests.cs` |
| Cause et historique | `docs/prism/DETERMINISM.md`, une ligne datée par changement |

**Quand un rapport est remplacé par un nouveau.** Un rapport de porte est vrai à sa date. Si un correctif déplace ses valeurs, on crée un rapport daté qui le remplace — modèle : `docs/prism/G2-RECALAGE-2026-12-12.md` — et on ajoute un pointeur en tête de l'ancien. On ne change pas les chiffres de l'ancien.

**Ce qui ne se fait jamais.** Modifier un chiffre dans un rapport daté ; recopier une empreinte dans une page de documentation ; recaler une dorée sans cause nommée ; supprimer un rapport devenu faux.

### 3. Ce qui ne se réécrit jamais

- **Un rapport daté.** `docs/prism/G2-REPORT.md`, `docs/prism/L6-REPORT.md`, `docs/prism/G5-R3-REPORT.md` racontent une journée. Une erreur se corrige par un rapport suivant qui la nomme, pas par une réécriture du passé.
- **Une empreinte publiée.** Une empreinte change parce que le code change, jamais parce que le rapport est arrangé.
- **Un document archivé.** `docs/ARCHIVES.md` liste ce qui est figé ; on n'y touche pas.
- **Une valeur sans date.** Une mesure sans date, sans périmètre et sans source n'est pas une mesure : elle se retire ou se date.

### 4. Points de vigilance

- **L'ordre compte.** Rejouer d'abord, écrire ensuite. Un rapport écrit avant la mesure recopie l'ancienne valeur.
- **Une porte ne se referme pas pour faire joli.** Si la preuve ne tient plus, la porte se rouvre et le dit.
- **Les chiffres ne vivent qu'à un endroit.** `docs/governance/CHIFFRES-CANONIQUES.md` est la source unique ; les autres pages renvoient.

### 5. Les tests à relancer

La commande de la mesure elle-même, celle du rapport. Pour une correction de code qui suit :

```bash
dotnet test prism/Prism.sln -c Release
dotnet test syne/Syne.sln -c Release
```

**Non exécutées** dans ce lot, et longues : les lancer sur le composant touché d'abord.

### 6. Effet attendu sur les empreintes

Aucun. Corriger une mesure ne change pas le code de simulation. Si le code change pour corriger une mesure, l'empreinte se ré-épingle dans le même changement, avec sa raison.

---

## R7 — Produire et distribuer une version

### 1. Ce que tu veux faire

Livrer une version installable : un pack de contenu identifié, des binaires publiés, une distribution qui les installe.

### 2. La chaîne réelle, dans l'ordre

| Ordre | Étape | Fichier ou commande | Ce qui en sort |
| :-- | :-- | :-- | :-- |
| 1 | Compiler le pack et lire son hash | `dotnet run --project prism/Prism.Host -- --content-hash prism/content/minimal` | `contentHash` du pack |
| 2 | Figer les versions des composants | `installer/build/components.json` | dix identifiants, leurs versions et leurs dossiers |
| 3 | Publier les binaires V2 | `python scripts/release/publish_prism_v2.py --rid <rid>` | `dist/staging/<rid>/prism-host`, `prism-viewer`, `prism-content`, `prism-artifacts.json` |
| 4 | Empaqueter une campagne | `launcher/Launcher.Package/LivexPackageWriter.cs` (écrit), `launcher/Launcher.Package/LivexPackageReader.cs` (relit) | paquet `.livexp` avec son fichier `world.json` |
| 5 | Assembler la distribution | `python scripts/release/build_distribution.py` | le fichier `distribution.json`, `livex-setup`, `packages/<composant>-<version>-<rid>.zip` |
| 6 | Vérifier que l'installateur la lit | `installer/Setup.App/Services/DistributionLoader.cs`, `installer/Setup.Core/Execution/InstallerEngine.cs` | plan d'installation, contrôle des sommes |
| 7 | Recette sur machine propre | Voir `docs/installer/TESTING.md` § 5 | preuve datée pour G6 |

Le `contentHash` produit à l'étape 1 est l'identité du contenu. Il voyage dans le paquet `.livexp` et dans la distribution : deux runs ne sont comparables que si ce hash est identique (`docs/presentation/GLOSSARY.md`, entrée « Pack »).

### 3. Points de vigilance

- **Le hash d'abord, la version ensuite.** Changer le pack après avoir figé `installer/build/components.json` produit une distribution qui ne correspond plus au contenu mesuré.
- **Un composant absent de `installer/build/components.json` n'est pas installé.** C'est le cas des contrats et des schémas : ils ne sont pas un composant.
- **Les archives sont mesurées.** le fichier `distribution.json` produit par le script porte la taille et le SHA-256 de chaque paquet : une archive reconstruite sans mise à jour du manifeste est refusée.
- **Le paquet `.livexp` scellé ne se réécrit pas.** Un paquet scellé est une preuve ; une nouvelle campagne produit un nouveau paquet.
- **Aucune archive externe depuis le 12 décembre 2026.** PRISM V1 et son plugin PRISM-LDK sont retirés : le ZIP public ne contient que des composants du dépôt, et un manifeste qui déclare un composant `external` est refusé par `scripts/release/build_distribution.py`.

`distribution.json`, `prism-artifacts.json` et `world.json` sont des fichiers **produits** par les scripts ou par un paquet. Ils n'existent pas dans le dépôt : leurs chemins dépendent du dossier de sortie.

### 4. Les commandes

```bash
dotnet run --project prism/Prism.Host -- --content-hash prism/content/minimal
python scripts/release/publish_prism_v2.py --rid win-x64
python scripts/release/build_distribution.py
dotnet test installer/Setup.sln -c Release
```

**Non exécutées** dans ce lot. Les scripts et le projet existent.

### 5. Ce qui suit ailleurs

- `installer/build/components.json` : versions et dossiers.
- `docs/installer/COMPONENTS.md` : les dix composants.
- `docs/installer/RELEASE_AND_UPDATE.md` : procédure de release.
- `CHANGELOG.md`, `VERSIONING.md`.
- `docs/governance/PORTES-G0-G8.md` : la preuve de session et la recette d'installation servent G6.

### 6. Effet attendu sur les empreintes

Aucun sur les empreintes de run : distribuer ne change pas la simulation. Un changement de pack change le `contentHash`, donc l'identité du contenu, et oblige à revoir les empreintes de monde (R4).

---

## Vérifier avant d'envoyer

1. La clé ou le kind ajouté est émis et décrit. Si aucun consommateur ne peut le lire aujourd'hui, le tableau de R3 § 3ter dit pourquoi — et cette ligne compte autant qu'un consommateur.
2. Le test qui couvre le changement passe.
3. La page de référence du composant porte la ligne correspondante.
4. Le `CHANGELOG` dit ce qui change pour un lecteur, pas pour un auteur.
5. Si une empreinte est ré-épinglée, la raison est écrite à côté.
