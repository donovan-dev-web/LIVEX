# CONFIGURATION — Clés du pack de contenu PRISM

**Composant** : PRISM
**Statut** : [STABLE]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`CONTENT_SPEC.md`](CONTENT_SPEC.md), [`PERSISTENCE.md`](PERSISTENCE.md)
**Source Monographie** : Annexe H

---

## 1. Principe

La configuration de PRISM vit dans le pack de contenu, pas dans un fichier global. Le fichier lu est `params.json` à la racine du pack : `prism/content/minimal/params.json` pour le pack minimal. Le host le lit au `Prepare` et le compile en tables typées ; aucune clé n'est relue pendant un tick.

Priorité : `params.json` du pack, puis les options de ligne de commande du host pour ce qui n'est pas de la simulation (ports, chemins, cadence).

Chaque clé ci-dessous indique le fichier qui la lit. Une clé absente n'est lue par personne.

## 2. Monde et génération

| Clé | Effet | Fichier qui lit |
| :-- | :-- | :-- |
| `world.size` | Dimensions de la grille en blocs `[x, y, z]` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs` |
| `world.regionSize` | Taille d'une région en blocs `[x, y]` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs` |
| `world.stoneOutcrops.radius` | Rayon d'un affleurement rocheux | `prism/Prism.Content/WorldGenerationConfigCompiler.cs` |
| `world.stoneOutcrops.minimumDistance` | Distance minimale entre deux affleurements | `prism/Prism.Content/WorldGenerationConfigCompiler.cs` |
| `time.dayLengthTicks` | Durée d'un jour en ticks | `prism/Prism.Content/ContentPackCompiler.cs`, `prism/Prism.Core/Time/WorldCalendar.cs` |
| `time.seasonLengthDays` | Durée d'une saison en jours | `prism/Prism.Content/ContentPackCompiler.cs`, `prism/Prism.Core/Time/WorldCalendar.cs` |

## 3. Perception et agents

| Clé | Effet | Fichier qui lit |
| :-- | :-- | :-- |
| `perception.nearRadius` | Rayon de perception proche, en blocs | `prism/Prism.Content/PerceptionSettingsRuntimeCompiler.cs` |
| `perception.midRadiusChunks` | Rayon du résumé moyen, en chunks | `prism/Prism.Content/PerceptionSettingsRuntimeCompiler.cs` |
| `perception.maxObservedPerAgent` | Plafond d'entrées observées par agent et par tick | `prism/Prism.Content/PerceptionSettingsRuntimeCompiler.cs` |
| `agent.inventorySlots` | Nombre d'emplacements d'inventaire par agent | `prism/Prism.Content/ContentPackCompiler.cs` |
| `agent.moveBudgetPerTick` | Budget de déplacement par tick | `prism/Prism.Content/ContentPackCompiler.cs`, `prism/Prism.Core/World/AgentBody.cs` |
| `movement.pathSpeedupPermille` | Accélération de déplacement le long d'un chemin, en pour mille | `prism/Prism.Content/MovementRuleRuntimeCompiler.cs` |
| `mastery.gainPerActionPermille` | Gain de maîtrise par action, en pour mille | `prism/Prism.Content/MasteryRuleRuntimeCompiler.cs` |
| `mastery.maxSpeedupPermille` | Plafond d'accélération par maîtrise | `prism/Prism.Content/MasteryRuleRuntimeCompiler.cs` |

## 4. Monde vivant et règles

| Clé | Effet | Fichier qui lit |
| :-- | :-- | :-- |
| `updates.enabled` | Entier **0 ou 1** (le booléen `true` est refusé par le contrôle de plage) ; actif si 1, absent d'un groupe `updates` présent vaut 1, un pack sans groupe `updates` est refusé au démarrage (`updates.required`) | `prism/Prism.Content/ContentPackCompiler.cs`, `prism/Prism.Host/Hosting/PrismHostRuntime.cs` |
| `updates.randomTicksPerRegionPerTick` | Nombre de tirages aléatoires par région et par tick | `prism/Prism.Content/ContentPackCompiler.cs`, `prism/Prism.Host/Hosting/PrismHostRuntime.cs` |
| `updates.grassSpreadChancePermille` | Chance de propagation d'herbe, en pour mille | `prism/Prism.Content/GrassSpreadRuleRuntimeCompiler.cs` |
| `growth.<type>.stageTicks` | Durée d'un stade de croissance | `prism/Prism.Content/GrowthRuleRuntimeCompiler.cs` |
| `growth.<type>.jitterTicks` | Gigue déterministe d'un stade, en ticks | `prism/Prism.Content/GrowthRuleRuntimeCompiler.cs` |
| `growth.waterRadius` | Rayon d'humidité autour d'un point d'eau | `prism/Prism.Content/GrowthRuleRuntimeCompiler.cs` |
| `wear.structure.decayPerTickPermille` | Usure d'une structure par tick, en pour mille | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` |
| `granary.decaySlowdownPermille` | Ralentissement de la péremption dans un grenier | `prism/Prism.Content/ContainerDecayRuntimeCompiler.cs` |
| `mining.baseTicksPerHardness` | Ticks de minage par unité de dureté | `prism/Prism.Content/BlockActionRuleRuntimeCompiler.cs` |
| `tools.<type>.durability` | Durabilité d'un outil | `prism/Prism.Content/ContentPackCompiler.cs` |
| `food.<type>.nutrition` | Apport nutritionnel d'un aliment | `prism/Prism.Content/ConsumptionRuleRuntimeCompiler.cs` |
| `food.<type>.shelfLifeTicks` | Durée de conservation d'un aliment | `prism/Prism.Content/ConsumptionRuleRuntimeCompiler.cs`, `prism/Prism.Core/Accounting/PerishableStack.cs` |

## 4bis. Paramètres du monde calculés, non réglables

Ces valeurs apparaissent dans [`WORLD_GENERATION.md`](WORLD_GENERATION.md). Aucune n'est une clé de `params.json` : le compilateur les dérive de `world.size` et des matériaux du pack.

| Nom | Valeur | Fichier qui la calcule |
| :-- | :-- | :-- |
| `baseZ` | `verticalSize × 30 / 64` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:58` |
| Amplitude du relief | `verticalSize × 12 / 64` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:59` |
| `borderWidth` | `min(6, min(width, height) / 4)` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:60` |
| `seaLevelZ` | `verticalSize × 26 / 64` | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:46` |
| Filons | profondeur 2 à `min(verticalSize / 2, 24)`, échelle 18, seuil 10 000 | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:40-43` |
| Sites d'apparition | `new SpawnSiteConfig()`, activé si le pack fournit eau et ressources | `prism/Prism.Content/WorldGenerationConfigCompiler.cs:48` |

Changer l'une de ces valeurs demande de modifier ce fichier, pas un pack. `world.stoneOutcrops` reste la seule section de génération lue dans `params.json` (`prism/Prism.Content/WorldGenerationConfigCompiler.cs:86`).

## 5. Options du host (ligne de commande)

| Option | Effet | Fichier |
| :-- | :-- | :-- |
| `--content <dir>` | Dossier du pack de contenu | `prism/Prism.Host/Program.cs` |
| `--content-hash` | Calcule et affiche l'empreinte d'un pack, sans lancer le monde | `prism/Prism.Host/Program.cs` |
| `--seed <n>` | Graine du run | `prism/Prism.Host/Program.cs` |
| `--control-port <n>` | Port du plan de contrôle HTTP | `prism/Prism.Host/Program.cs` |
| `--read-port <n>` | Port du flux de lecture WebSocket | `prism/Prism.Host/Program.cs` |
| `--ticks-per-second <n>` | Cadence du host | `prism/Prism.Host/Program.cs` |
| `--checkpoint-dir <dir>` | Dossier des points de reprise | `prism/Prism.Host/Program.cs` |
| `--work-dir <dir>`, `--log-dir <dir>` | Dossiers de travail et de journal | `prism/Prism.Host/Program.cs` |
| `--headless`, `--autostart`, `--prepare` | Mode de démarrage | `prism/Prism.Host/Program.cs` |
| `--instance-id`, `--correlation-id` | Identité d'instance et corrélation des journaux | `prism/Prism.Host/Program.cs` |
| `--info`, `--version`, `--help` | Information et aide | `prism/Prism.Host/Program.cs` |

La cadence de sauvegarde automatique est un paramètre du runtime, pas une clé de fichier : `automaticCheckpointIntervalTicks`, valeur par défaut 500 (`prism/Prism.Host/Hosting/PrismHostRuntime.cs:209`).

## 6. Variables d'environnement

| Variable | Effet | Fichier |
| :-- | :-- | :-- |
| `PRISM_DISTANCE_FIELDS` | Mode du champ de distance (`movement`, `1` pour rejet seul) | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` |
| `PRISM_VERIFY_CACHES` | Vérifie les caches de perception au lieu de les utiliser | `prism/Prism.Core/Perception/PerceptionSystem.cs` |

## 7. Clés qui n'existent pas

Ces noms ont figuré dans une version antérieure de ce document. Aucune ligne du code ni aucun `params.json` ne les lit : ils ne sont plus présentés comme des réglages.

| Nom retiré | Situation |
| :-- | :-- |
| `world.genMaxAttempts` | Aucune occurrence dans `prism/` ni `configs/`. Dette suivie par PRISM-146 |
| `world.borderWidth` | Aucune occurrence. Dette suivie par PRISM-146 |
| `mechanisms.structureWear` | Aucune occurrence. L'usure se règle par `wear.structure.decayPerTickPermille` |
| `agent.transferMaxDistance` | Aucune occurrence. La distance de transfert est une règle du noyau |
| `interfaces.controlPort`, `.dataPort`, `.readPort` | Aucune occurrence de ces numéros dans `prism/`. Les ports se passent par `--control-port` et `--read-port` |
| `host.threads` | Aucune occurrence. Le host est mono-processus |
| `persistence.*`, `determinism.*` | Aucune clé de fichier. La cadence de sauvegarde et l'intervalle d'empreinte sont des paramètres du runtime |
