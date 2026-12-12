# CONFIGURATION.md

**Composant** : SYNE
**Statut** : [STABLE]
**Dernière mise à jour** : 22 septembre 2026
**Dépend de** : `DATA_MODEL.md`, `DETERMINISM.md`
**Source Monographie** : Annexe H (configuration et paramètres), §3.6.2 (seed), §3.4 (scheduler)

---

## 1. Principe

La configuration est un **contrat reproductible** : le même `config.json` + même seed + même version moteur doit remplacer la même trajectoire. Toute évolution de la configuration doit suivre `VERSIONING.md`.

## 2. Fichier de configuration V1 (Annexe H)

```json
{
  "simulation": {
    "worldWidth": 500,
    "worldHeight": 500,
    "maxTicks": 1000000,
    "ticksPerSecond": 10,
    "simulatedSecondsPerTick": 60,
    "autoSaveEveryNTicks": 1000,
    "maxBackups": 5
  },
  "agents": {
    "initialCount": 100,
    "traits": { "bravery": 1.0, "curiosity": 1.0, "sociability": 1.0, "greed": 1.0,
                 "pessimism": 1.0, "aggressiveness": 1.0, "strength": 1.0, "speed": 1.0 },
    "needs": { "hungerRate": 0.5, "thirstRate": 0.7, "fatigueRate": 0.3,
               "safetyDriftRate": 0.001, "socialDriftRate": 0.003, "curiosityDriftRate": 0.002,
               "hungerTriggerThreshold": 50, "thirstTriggerThreshold": 50, "fatigueTriggerThreshold": 70 },
    "perception": { "radius": 50, "confidenceFalloff": 0.3, "rotationInterval": 4, "lineOfSight": true },
    "memory": { "maxCapacity": 1000, "recallThreshold": 0.01,
                "observationDecayRate": 0.01, "eventDecayRate": 0.005, "interactionDecayRate": 0.002 },
    "beliefs": { "updateStrength": 0.3, "maxChangePerSnap": 0.5, "alignBonus": 0.2,
                 "conflictPenalty": 0.1, "expiryTicks": 100, "expiredCap": 0.4, "timeDecayPerTick": 0.999,
                 "spatialMemory": { "maxChunksPerAgent": 512, "decayPerTick": 0.999,
                                    "forgetThreshold": 0.05 } },
    "planner": { "enabled": false, "maxPlanSteps": 6, "cacheCapacity": 64, "replanOnFailure": true },
    "knowledge": { "enabled": false, "learnFromBooks": true,
                   "recipes": [ { "id": "stone_pickaxe", "station": "atelier",
                                  "inputs": [ { "item": "stone", "quantity": 3 },
                                              { "item": "wood", "quantity": 2 } ],
                                  "outputs": [ { "item": "pickaxe_stone", "quantity": 1 } ] } ] },
    "actions": { "moveEnergyCost": 0.03, "restEnergyGain": 1.5, "restFatigueRecovery": 2.0,
                 "deliberation": { "intervalTicks": 10, "alignBonus": 1.2,
                                   "actionSwitchMargin": 0.05, "conflictTieMargin": 0.5 },
                 "interruption": { "enabled": true, "utilityExcessMargin": 10.0,
                                   "criticalHunger": 85.0, "criticalEnergy": 10.0 },
                 "catalog": {
                   "idle": { },
                   "seekFood": { "movement": true },
                   "seekWater": { "movement": true },
                   "eat": { "energyCost": 0.2, "hungerRecovery": 30.0, "reserve": "food", "energyRecovery": 2.0 },
                   "drink": { "energyCost": 0.2, "thirstRecovery": 30.0, "reserve": "water", "energyRecovery": 1.0 },
                   "rest": { },
                   "flee": { "movement": true },
                   "socialize": { "movement": true },
                   "explore": { "movement": true }
                 } }
  },
  "resources": {
    "food": { "initial": 20000, "regenerationRate": 20 },
    "water": { "initial": 20000, "regenerationRate": 10 },
    "wood": { "initial": 50, "regenerationRate": 0.1 },
    "mineral": { "initial": 0, "regenerationRate": 0 }
  },
  "communication": {
    "transmissionRange": 50,
    "relayEnabled": true,
    "maxHops": 2,
    "maxSendsPerTick": 1,
    "maxReceivesPerTick": 1,
    "incomprehensionRate": 0.05,
    "trustDecay": 0.9,
    "hopConfidenceDecay": 0.9,
    "sendEnergyCost": 0,
    "sendEnergyPayloadFactor": 0,
    "receiveEnergyCost": 0,
    "receiveEnergyPayloadFactor": 0
  },
  "world": { "metersPerUnit": 1.0, "seasons": { "enabled": true }, "territories": { "enabled": true }, "books": { "enabled": false, "writeCostEnergy": 20.0, "readBenefit": 1.0 }, "events": false, "obstacles": false },
  "groups": {
    "enabled": true,
    "reviewIntervalTicks": 10,
    "trustThreshold": 0.3,
    "minGroupSize": 3,
    "sharedBeliefBonus": 0.1,
    "goalAlignmentBonus": 0.2,
    "consensusThreshold": 0.5,
    "coPresenceTrust": { "enabled": true }
  },
  "reproduction": {
    "enabled": true,
    "intervalTicks": 100,
    "consentTrustThreshold": 0.6,
    "maxBirthsPerTick": 1
  },
  "agents": {
    "inheritance": { "salienceThreshold": 0.01 }
  },
  "random": { "seed": 12345, "engine": "xoshiro256**" },
  "performance": {
    "parallelPerception": true,
    "spatialGrid": true,
    "decisionCaching": true,
    "batchCommunication": true
  }
}
```

## 2bis. Deux fichiers, deux rôles

- **`configs/simulation/reference.json` est la référence.** Le profil par défaut du moteur lui correspond : `SimulationProfiles.Reference()` (`syne/Simulation.Core/Configuration/SimulationProfiles.cs:71`) et `ReferenceJson()` (`:109`). Le test `syne/Simulation.Core.Tests/Configuration/ReferenceProfileParityTests.cs` verrouille l'égalité entre les défauts, le profil et ce fichier.
- **`configs/simulation/full.json` est un exemple complet.** Aucun code ne le lit par défaut : il montre toutes les clés et leurs valeurs. Une clé qui n'y figure pas reste active par son défaut. Depuis REV-73, `reference.json` et `full.json` ne diffèrent plus par les drapeaux de capacité : la référence **est** la pile complète. `full.json` garde un contenu de monde en plus (zones, obstacles, recettes).

Les deux ne portent pas le même contrat : modifier `reference.json` change le run par défaut ; modifier `full.json` change un exemple.

## 3. Plages des traits initiaux

`agents.traitRanges` permet de définir les bornes de chaque trait tiré
à la création d'un agent. Le tirage suit `[min, max)`; une plage dégénérée
(`min` égal à `max`) rend ce trait identique pour tous les agents initiaux sans
modifier la consommation du PRNG.
Deux clés nomment le même trait, à deux niveaux différents, et il ne faut pas les confondre : `agents.traits` porte la clé de configuration `aggressiveness` (`syne/Simulation.Core/Configuration/AgentSettings.cs:20`), que la fabrique d'entités mappe sur le trait `aggression` ; `agents.traitRanges` et `TraitSet` portent le nom de trait `aggression` (`syne/Simulation.Core/Entities/TraitSet.cs:21`). Le validateur contrôle la valeur, pas le nom : `syne/Simulation.Core/Configuration/SimulationOptionsValidator.cs:77`.

Les traits non indiqués conservent la plage historique `[0.5, 1.5]`. Par exemple,
pour partir avec le vecteur de traits neutre et identique :

```json
{
  "agents": {
    "traitRanges": {
      "bravery": { "min": 1.0, "max": 1.0 },
      "curiosity": { "min": 1.0, "max": 1.0 },
      "sociability": { "min": 1.0, "max": 1.0 },
      "greed": { "min": 1.0, "max": 1.0 },
      "pessimism": { "min": 1.0, "max": 1.0 },
      "aggression": { "min": 1.0, "max": 1.0 },
      "strength": { "min": 1.0, "max": 1.0 },
      "speed": { "min": 1.0, "max": 1.0 }
    }
  }
}
```

Cette option rend les traits initiaux identiques, pas les positions ni les
interactions ultérieures. Les valeurs scalaires historiques de `agents.traits`
restent acceptées et validées, mais ne pilotent pas l'initialisation; utiliser
`agents.traitRanges` pour définir les traits tirés des entités.

## 4. Flags expérimentaux (ligne de commande)

| Flag | Valeur | Effet |
| :-- | :-- | :-- |
| `--headless` | bool | Pas de console |
| `--world-size 500 500` | int int | Dimensions du monde |
| `--seed 12345` | int | Seed du PRNG |
| `--max-ticks 2000` | int | Nombre de ticks à exécuter |
| `--config path/to/config.json` | string | Fichier de configuration |
| `--serve` | bool | Active l'API HTTP de contrôle et la diffusion WebSocket du run |
| `--serve-port 5181` | int | Port HTTP de contrôle (défaut : 5181, bind `127.0.0.1`) |
| `--observe` | bool | Active l'émission WebSocket (SYNE-080, API_CONTRACTS §2) |
| `--observe-port 5180` | int | Port du serveur WebSocket (défaut : 5180, bind 127.0.0.1) |

(Annexe H.2) Ces ports sont des valeurs par défaut configurables, non des
constantes d'intégration. `--serve` active aussi le flux WebSocket ; utiliser
`--observe-port` pour le configurer. Ces options concernent le moteur .NET, seul
émetteur depuis le retrait de `syne-mock` (12 décembre 2026).

## 5. Configuration par espèce (Monographie §3.12.5)

```json
{
  "species": "Human",
  "consumption_rate": 0.5,
  "dehydration_rate": 0.3,
  "base_metabolism": 0.1,
  "movement_cost": 0.2
}
```

> V0.1 : paramétrages (« Entité A » / « Entité B ») plutôt que classes codées en dur (cf. `DATA_MODEL.md`).

## 6. Priorité de chargement

1. `config.json` défaut intégré.
2. `--config <fichier>` (surcouche).
3. FLAGS CLI pour overrides (seed, taille, ticks).

## 6. Validation de configuration

- Validation des plages à l'import :
  - `perception.radius` ∈ [20, 70] (décision n°6) ; `rotationInterval` ≥ 1 ;
  - `memory.maxCapacity` > 0 ; taux de décroissance ≥ 0 ;
  - `beliefs.updateStrength` ∈ [0, 1] ;
  - `beliefs.spatialMemory.maxChunksPerAgent` ≥ 1 ; `decayPerTick` ∈ (0, 1] ; `forgetThreshold` ∈ [0, 1) (SYNE-221) ;
  - `agents.planner.maxPlanSteps` ≥ 1 ; `agents.planner.cacheCapacity` ≥ 0 (0 = cache désactivé) (SYNE-223) ;
  - `agents.desires.instrumental.anticipateTicks` >= 1 ; `reserveTarget` >= 1 ; la section est refusée quand `agents.actions.inventory.enabled` est faux (un stock sans contenant) (SYNE-222) ;
  - `agents.knowledge.recipes[]` : `id` non vide et unique ; `station` non vide quand elle est fournie ; au moins une entrée et une sortie ; `item` non vide, unique dans sa liste ; `quantity` ≥ 1 (SYNE-222). **Un contenu déclaré sur une section éteinte n'est plus une erreur** (REV-73) : `--disable knowledge` doit rester valide sur le profil par défaut, qui déclare ses recettes — la section éteinte ignore son contenu ;
  - `actions.deliberation.intervalTicks` ≥ 1 ; `alignBonus` > 0 ; `actionSwitchMargin`/`conflictTieMargin` ≥ 0 ;
  - `actions.interruption.utilityExcessMargin` ≥ 0 ; `criticalHunger` ∈ (0, 100] ; `criticalEnergy` ∈ [0, 100) ;
  - `needs.hungerTriggerThreshold`/`thirstTriggerThreshold`/`fatigueTriggerThreshold` ∈ (0, 100] ;
  - `actions.catalog` complet : une entrée **obligatoire** pour chaque action (`idle`, `seekFood`, `seekWater`, `eat`, `drink`, `rest`, `flee`, `socialize`, `explore`, `take`, `give`, `trade`, `attack`, `defend`, `secureFood` — les 5 primitives atomiques D7 depuis engineVersion 0.14.0, `secureFood` depuis SYNE-222) — échec déclaratif si une clé manque.
  - `communication.transmissionRange` ∈ [1, 70] (`syne/Simulation.Core/Configuration/SimulationOptionsValidator.cs:144-147` : seul contrôle, `< = 0` ou `> 70`) ; `maxSendsPerTick`/`maxReceivesPerTick` ≥ 0 ; `maxHops` ≥ 1 ; `incomprehensionRate`/`hopConfidenceDecay`/`trustDecay` ∈ [0, 1] ; coûts (base + facteurs) ≥ 0 (SYNE-052/053). **Aucun contrôle croisé avec la perception** : `transmissionRange` > `perceptionRange` est une configuration **acceptée**, et c'est celle de `configs/simulation/reference.json` (50 contre 50 — voir § 6.3).
   - `groups.enabled`/`reproduction.enabled` booléens ; `reviewIntervalTicks`/`intervalTicks` ≥ 1 ; `trustThreshold`/`consensusThreshold`/`consentTrustThreshold` ∈ [0, 1] ; `minGroupSize` ≥ 2 ; `maxBirthsPerTick` ≥ 1 ; `agents.inheritance.salienceThreshold` > 0.
  - `resources.<type>.initial` ≥ 0 ; `regenerationRate` ≥ 0 ; `degradationTick` > 0 ou absent (SYNE-070).
  - dimensions `worldWidth`/`worldHeight` > 0 ; `maxTicks` > 0 ; traits dans [0, 2] ; moteur `"xoshiro256**"` exclusif.
- Une configuration invalide stoppe avec un message d'erreur explicite (code de sortie 2).
- Une propriété inconnue ou mal orthographiée est refusée lors du chargement/fusion JSON au lieu d'être ignorée silencieusement; les noms suivent exactement le camelCase du contrat.

### 6.1 Clés de décision — Décision + Utilité (jalon SYNE ph3)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.actions.deliberation.intervalTicks` | 10 | n°14 | Fréquence de délibération (ticks entre deux) — LOD, défaut haute |
| `agents.actions.deliberation.alignBonus` | 1.2 | n°13 | Bonus ×1.2 si l'action rejoint l'objectif courant (COGNITIVE_ARCHITECTURE §6) |
| `agents.actions.deliberation.actionSwitchMargin` | 0.05 | n°13 | Hystérésis anti-oscillation |
| `agents.actions.deliberation.conflictTieMargin` | 0.5 | n°22 | Marge de conflit de priorités → résolution probabiliste force × confiance |
| `agents.actions.interruption.enabled` | true | n°15 | Interruptions d'action actives |
| `agents.actions.interruption.utilityExcessMargin` | 10.0 | n°15 | Marge d'utilité requise pour interrompre (besoin critique) |
| `agents.actions.interruption.criticalHunger` | 85.0 | n°6 | Seuil de faim critique (COGNITIVE_ARCHITECTURE §6) |
| `agents.actions.interruption.criticalEnergy` | 10.0 | n°6 | Seuil d'énergie critique |

### 6.2 Clés d'actions déclaratives + seuils de besoins (jalon SYNE ph4)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.needs.hungerTriggerThreshold` | 50 | n°4 | Déclenchement du besoin de faim (≥) |
| `agents.needs.thirstTriggerThreshold` | 50 | n°4 | Déclenchement du besoin de soif (≥) |
| `agents.needs.fatigueTriggerThreshold` | 70 | n°4 | Déclenchement du besoin de repos (>) |
| `agents.actions.catalog.<action>.movement` | false | n°4 | Action de déplacement (pas déterministe + coût d'énergie) |
| `agents.actions.catalog.<action>.energyCost` | 0.03 (mouvement) / 0 | n°4, ADR-016 | Coût énergétique par exécution (défaut mouvement = `agents.actions.moveEnergyCost`) |
| `agents.actions.catalog.<action>.energyRecovery` | 1.5 (rest) / **2.0 (eat)** / **1.0 (drink)** / 0 | n°4, ADR-016 | Énergie récupérée — levier de survie D1/B1 : manger/boire rapporte plus qu'il ne coûte |
| `agents.actions.catalog.<action>.fatigueRecovery` | 2.0 (rest) / 0 | n°4, ADR-016 | Fatigue récupérée |
| `agents.actions.catalog.<action>.hungerRecovery` | 0 | n°4 | Faim réduite (ex. eat : 30) |
| `agents.actions.catalog.<action>.thirstRecovery` | 0 | n°4 | Soif réduite (ex. drink : 30) |
| `agents.actions.catalog.<action>.reserve` | — | n°4 | Réserve globale requise/consommée (ex. eat → `food`, drink → `water`) |
| `agents.actions.catalog.<action>.reserveConsumption` | 1.0 | n°4 | Quantité consommée de la réserve par exécution |

Chaque action du catalogue doit être déclarée (liste fermée §6) ; `Eat`/`Drink` sont les
**actions terminales** résolues depuis SeekFood/SeekWater quand la réserve est disponible
(SYNE-042, DATA_MODEL.md §7). Le catalogue inclut depuis engineVersion 0.14.0 les
primitives atomiques D7 (`take`, `give`, `trade`, `attack`, `defend`) — déclarées pour
la complétude (liste fermée), inertes tant que les drapeaux ci-dessous sont éteints.

**Clés du jalon ADR cognitifs (engineVersion 0.14.0 — ADR acceptés du
30/09/2026). Depuis REV-73 (engineVersion 0.20.0) elles sont ACTIVES PAR DÉFAUT :
la pile complète est la configuration de référence, et `--disable <section>` les
retire** :

| Clé | Défaut | ADR | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.actions.plans.enabled` | true | D3 | Bibliothèque de plans candidats par objectif (candidats Take/Trade ajoutés à la délibération) |
| `agents.actions.inventory.enabled` | true | D8 | Inventaire des entités (poids/slots) — les primitives Take/Give/Trade opèrent dessus |
| `agents.actions.inventory.capacityWeight` | 20.0 | D8 | Capacité de poids par entité (`capacitePoids` de l'ADR) |
| `agents.actions.inventory.takeAmount` | 5.0 | D7/D8 | Quantité par primitive Prendre (réserve → inventaire) |
| `agents.actions.inventory.giveAmount` | 1.0 | D7 | Quantité par primitive Donner (inventaire → pair) |
| `agents.actions.inventory.tradeAmount` | 1.0 | D7 | Quantité par côté de l'échange fixe 1 Food ↔ 1 Water |
| `agents.actions.salience.enabled` | true | D2 | Contrôle de saillance (étape 3bis) : entre deux délibérations, poursuite de l'intention sauf saillance ou filet de sécurité |
| `agents.actions.salience.reconsiderThreshold` | 1.0 | D2 | Seuil de score déclenchant la délibération complète |
| `agents.actions.salience.needThresholdWeight` | 1.0 | D2 | Poids d'un franchissement de seuil de besoin depuis la dernière délibération |
| `agents.actions.salience.interruptionConditionWeight` | 2.0 | D2 | Poids d'une condition d'interruption remplie (réservé, la condition critique force déjà SEUIL_MAX) |
| `agents.actions.salience.forcedReconsiderationTicks` | 50 | D2 | Filet de sécurité : reconsidération forcée tous les N ticks sans saillance (0 = désactivé) |
| `agents.actions.commitments.enabled` | true | D5 | Engagements communicationnels : Request/Response → `Commitment` → objectif candidat pondéré par la confiance |

En mode couplé SYNE↔PRISM, l'échange `Trade` est activé seulement lorsque les
plans et l'inventaire sont actifs et que le pack PRISM permet de classifier les
objets. Il suit une négociation bilatérale ciblée, une unité excédentaire contre
une unité répondant au besoin; `tradeAmount` continue de régler la primitive
locale historique et ne pilote pas cette politique couplée.
| `agents.actions.commitments.expiryTicks` | 100 | D5 | Durée de validité : non honoré au-delà → Broken (pénalité de confiance) |
| `agents.trust.commitmentBonus` | 0.10 | D5 | Bonus de confiance d'un engagement tenu (`Fulfilled`) |
| `agents.trust.commitmentPenalty` | 0.15 | D5 | Pénalité de confiance d'un engagement rompu/expiré — distincte du mensonge factuel (`liePenalty`) |

**Profil de référence recalé (calibration D1, engineVersion 0.13.0 — ADR-015)** :
`../../configs/simulation/reference.json` et `SimulationProfiles.Reference()` portent
`catalog.eat.energyRecovery = 2.0` et `catalog.drink.energyRecovery = 1.0` —
manger/boire compense le coût métabolique du déplacement vers la ressource (sans
cela : mort lente, énergie moyenne 69 → 49 entre t800 et t1200). Le bénéfice
Eat/Drink de la formule d'utilité est déplafonné (`min(need, 100) × 0.6`, plafond
60, monotone). Les défauts intégrés (`ActionCatalogSettings`) restaient inchangés
à ce jalon : la calibration ne vivait que dans le profil de référence.

**Calibration B1 des défauts (engineVersion 0.15.0 — ADR-016)** : les valeurs
intégrant les défauts **eux-mêmes**, pour qu'un run lancé sans surcouche (dont le
chemin Launcher `--simulation reference`, qui ne fait que pousser
`agents.initialCount` + `ticksPerSecond`) soit viable à horizon 2500 ticks :

| Levier | Avant (0.14.0) | Après (courant) | Pourquoi |
| :-- | :-- | :-- | :-- |
| `agents.actions.moveEnergyCost` | 0,5 | **0,03** | mouvement = 75 à 98 % des ticks en régime établi : à 0,5 (puis 0,05 en D1) son coût dépasse le revenu amorti de Eat/Drink |
| `agents.needs.socialDriftRate` | 0,001 | **0,003** | besoin **sans mécanisme de satisfaction** : franchissait 0,7 au tick ~700 et déclenchait Socialize en permanence (96 % des décisions en fin de run) |
| `agents.needs.curiosityDriftRate` | 0,002 | **0,002** | idem (seuil 0,3 franchi au tick ~600 au lieu de ~150) |
| `resources.food` | 100, régén 0, dégrad. 100 | **20 000, régén 20, pas de dégradation** | la dégradation annulait la régénération en fin de période : réserve réduite à sa valeur initiale, épuisée avant t2000 à 100 agents |
| `resources.water` | 1 000, régén 5 | **20 000, régén 10** | idem sans dégradation |
| coûts de communication | 0,5 / 0,2 (+payload), relais, 5/3 | **0, relais coupé, 1/1** | ~0,12 énergie/tick d'envoi, soit 4× le coût de déplacement recalibré |
| `catalog.eat/drink.energyRecovery` | 0 / 0 | **2,0 / 1,0** | hérité de D1 (déjà porté par le profil de référence) |
| `restEnergyGain` / `restFatigueRecovery` | 0,5 / 1 | **1,5 / 2** | hérité de D1 |

`../../configs/simulation/reference.json` rejoue explicitement les mêmes valeurs (le
chemin HTTP `config ?? ReferenceJson()` ne doit pas dépendre d'un défaut qu'on
oublierait de recaler) ; `../../configs/simulation/raw.json` reste le **jalon
historique non calibré**, qui reproduit l'ancien comportement — il s'éteint aux
alentours du tick 300, c'est mesuré et documenté (ADR-016).

Les deux dérives ont été recalibrées une seconde fois après 0.15.0 : elles valent **0,003** et **0,002** aujourd'hui (`syne/Simulation.Core/Configuration/NeedsSettings.cs:44,52`, `syne/Simulation.Core/Configuration/SimulationProfiles.cs:92-93`, `configs/simulation/reference.json`) ; `syne/Simulation.Core.Tests/Configuration/ReferenceProfileParityTests.cs` verrouille ces valeurs. Les anciennes valeurs 0,0002 et 0,0005 venaient de la calibration B1 et servaient à masquer le besoin, pas à le faire cycler.

### 6.3 Clés de communication (jalon SYNE ph5)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `communication.transmissionRange` | 50 | n°7 | Portée effective d'une pulsation (recalibrée au jalon ph6 ; bornes [1, 70] indépendantes de la perception [20, 70]) |
| `communication.relayEnabled` | `true` (REV-73) | n°10, ADR-016 | Relais des messages compris au-delà du rayon — actif par défaut (pile complète), `--disable relay` le retire. Les coûts énergétiques restent neutres (B1) |
| `communication.maxHops` | 2 | n°10 | Nombre maximal de sauts avant abandon du relais |
| `communication.maxSendsPerTick` | 1 | Annexe H, ADR-016 | Cap d'émission (envois + relais) par entité et par tick |
| `communication.maxReceivesPerTick` | 1 | Annexe H, ADR-016 | Cap de réception traitée par tick |
| `communication.incomprehensionRate` | 0.05 | Annexe H | Probabilité d'incompréhension (tirage déterministe) |
| `communication.trustDecay` | 0.9 | n°10 | **Non lue** : le pipeline de confiance utilise `agents.trust.decayFactorPerTick` (`syne/Simulation.Core/Configuration/TrustSettings.cs:16`, défaut 0.9). Clé à retirer ou à brancher — voir `docs/ETAT-DES-MODULES.md` |
| `communication.hopConfidenceDecay` | 0.9 | n°10 | Dégradation de confiance par hop (× 0.9) |
| `communication.sendEnergyCost` | 0 (B1) | n°9, ADR-016 | Coût d'émission d'une pulsation (SYNE-052) — **neutre** depuis B1 : à ~0,2 envoi/agent/tick l'envoi coûtait ~0,12 énergie/tick, soit 4× le coût de déplacement recalibré |
| `communication.sendEnergyPayloadFactor` | 0 (B1) | n°9, ADR-016 | Coût d'émission par caractère de payload |
| `communication.receiveEnergyCost` | 0 (B1) | n°9, ADR-016 | Coût de réception d'une pulsation |
| `communication.receiveEnergyPayloadFactor` | 0 (B1) | n°9, ADR-016 | Coût de réception par caractère de payload |

> `transmissionRange` défaut **50** depuis REV-39 (10 décembre 2026) : le contrat écrit
> (`../prism/AGENT_INTERFACE.md` §6, `../prism/API_CONTRACTS-2.0.0.md` §9) annonce 50 blocs, le code s'aligne sur le
> texte. Historique : 20 u. au prototype (les pulsations du scénario défaut n'atteignaient aucune
> entité, SYNE-060), puis 55 u. au jalon ph6 — valeur remplacée par 50. Validation en
> **bornes indépendantes** : `transmissionRange` ∈ [1, 70] et `agents.perception.radius` ∈ [20, 70]
> — la portée de pulsation peut donc dépasser le rayon de perception sans violation de config.

### 6.4 Clés de groupes — réseau social émergent (jalon SYNE ph6)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `groups.enabled` | true | n°24 | Active la révision périodique des groupes |
| `groups.reviewIntervalTicks` | 10 | — | Fréquence (LOD) de révision des composantes |
| `groups.trustThreshold` | 0.3 | n°24 | Confiance réciproque minimale d'un lien social |
| `groups.minGroupSize` | 3 | n°24 | Taille minimale d'un groupe émergent |
| `groups.sharedBeliefBonus` | 0.10 | n°24 | Bonus d'affinité par croyance partagée |
| `groups.goalAlignmentBonus` | 0.20 | n°24 | Bonus d'affinité par but partagé |
| `groups.consensusThreshold` | 0.5 | n°24 | Quorum pondéré d'une décision collective |

(`SOCIAL_NETWORK.md` §9)

### 6.5 Clés de reproduction — naissance par fusion consentie (SYNE-062)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `reproduction.enabled` | true | n°17 | Active la naissance par fusion consentie |
| `reproduction.intervalTicks` | 100 | n°17 | Fréquence de passe candidature de fusion |
| `reproduction.consentTrustThreshold` | 0.6 | n°17 | Confiance réciproque requise → consentement (couplé à CHILDREARING, jalon ph7) |
| `reproduction.maxBirthsPerTick` | 1 | n°17 | Nombre maximal de naissances par passe |

### 6.6 Clés d'héritage — mécanismes fins (SYNE-063, §6.6.3)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.inheritance.salienceThreshold` | 0.01 | n°16 | Salience minimale d'un souvenir parental transmis (ex-`DefaultSalienceThreshold`) |
| (mécanismes fins dominante/mutation) | n°16 | §6.6.3 | Configurés par `InheritanceSettings` (dominance [0,1], taux de mutation ≥ 0) — défauts 0.5 / 0.01 |

### 6.7 Clés de ressources — cycle de vie (SYNE-070)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `resources.food.initial` | 20 000 | n°4, ADR-016 | Réserve initiale de nourriture (Eat : −1.0 / exécution) |
| `resources.food.regenerationRate` | 20 | n°4, ADR-016 | Régénération par tick (**apport net**) |
| `resources.food.degradationTick` | absent (inerte) | ADR-016 | Période de dégradation (perte de `rate × période`) — **neutralisée** en B1 : avec une dégradation de période, la régénération est intégralement annulée en fin de période et la réserve se réduit à sa valeur initiale |
| `resources.water.initial` | 20 000 | n°4, ADR-016 | Réserve initiale d'eau (Drink : −1.0 / exécution) |
| `resources.water.regenerationRate` | 10 | n°4, ADR-016 | Régénération par tick |
| `resources.wood.initial` | 50 | n°4 | Réserve initiale de bois (consommation à la mécanique agentique des constructions — **ouverte**, §6.8) |
| `resources.wood.regenerationRate` | 0.1 | n°4 | Régénération par tick |
| `resources.mineral.initial` | 0 | n°2.4 | Réserve initiale de minéraux (4ᵉ type, SYNE-070) |
| `resources.mineral.regenerationRate` | 0 | n°2.4 | Régénération par tick |

Validation §6 : `initial` ≥ 0 ; `regenerationRate` ≥ 0 ; `degradationTick` > 0 ou absent.

### 6.8 Clés d'environnement — constructions = obstacles statiques (SYNE-071)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `world.obstacles` | `false` | n°20 | Active le monde avec obstacles (flag vivant ; appelle `ApplyConfiguredLayout` au build CLI/serveur) |
| `world.obstacleLayout[]` | `[]` | n°20 | Layout **initial** des obstacles/constructions — liste de disques |
| `world.obstacleLayout[].id` | — (requis) | n°20 | Identifiant unique de l'obstacle (`targetId` des événements, clé de retrait) |
| `world.obstacleLayout[].x` | — (requis) | n°20 | Abscisse du centre (dans `[0, worldWidth]`) |
| `world.obstacleLayout[].y` | — (requis) | n°20 | Ordonnée du centre (dans `[0, worldHeight]`) |
| `world.obstacleLayout[].radius` | 10 | n°20 | Rayon de la zone bloquante (perception/ligne de vue/mouvement, ADR-013) |

Exemple (extrait) :

```json
{
  "world": {
    "obstacles": true,
    "obstacleLayout": [
      { "id": "maison-1", "x": 100, "y": 100, "radius": 10 },
      { "id": "rocher-bas", "x": 480, "y": 490, "radius": 20 }
    ]
  }
}
```

Validation §6 : par entrée `id` non vide, `radius` > 0, `x`/`y` dans le monde ; une section éteinte ignore son layout au lieu de le refuser (REV-73, ablation). Le layout est **déclaré, pas généré** : la pose ne consomme aucun tirage de PRNG (SYNE-071), donc `random.seed` ne change pas le relief — deux seeds partagent la même carte d'obstacles. Faire varier les obstacles par seed demanderait une clé de configuration dédiée et un générateur, qui n'existent pas en V0.1. Mutations dynamiques (`AddObstacle`, `PlaceConstruction`/`RemoveConstruction`) validées à l'exécution (bornes + id unique) — la **mécanique agentique** d'une construction (qui, coût en bois/minéraux, durée) reste **ouverte** (décision n°20, §2.20).

**Inertie en monde externe (décision du propriétaire du 12 décembre 2026, REV-45).** Depuis SYNE-220 étape 3c, la géométrie du monde appartient à PRISM. En mode couplé, `world.obstacles` et `world.obstacleLayout` sont **lus et validés mais ne posent aucun obstacle dans SYNE** : `PrismWorldAdapter.Obstacles` rend une liste vide, `snapshot.obstacles[]` reste `[]`, et le launcher lit les obstacles de la description de monde de PRISM. PRISM reste la seule autorité en V2 : **aucun flux PRISM → SYNE n'existe**, et il n'en existera pas sans expérience qui le justifie. Un avertissement au chargement quand `world.obstacles` est vrai en monde externe est **reporté à la phase de nettoyage** (`SimulationOptionsValidator` ne rend que des erreurs, un canal d'avertissement serait un ajout d'API). Détail : [`../reviews/REV-45-OBSTACLES-2026-12-11.md`](../reviews/REV-45-OBSTACLES-2026-12-11.md) §6.

### 6.9 Clés d'environnement — cycle de saisons (SYNE-072)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `world.seasons` | `{enabled: true}` | n°4 | Bloc du cycle de saisons — **l'ancien drapeau booléen homonyme, mort (jamais consommé), devient cet objet** ; `enabled` = cycle actif (modulation de la régénération + événement `world.season_changed`) |
| `world.seasons.enabled` | `true` | n°4 | Cycle actif (pile complète, REV-73) ; `--disable seasons` le retire |
| `world.seasons.seasonLengthTicks` | `360` | n°4 | Durée d'une saison en ticks (≥ 1) |
| `world.seasons.initialSeason` | `spring` | n°4 | Saison du tick 0 — `spring`, `summer`, `autumn` ou `winter` |
| `world.seasons.cycle[]` | 4 saisons × facteurs ×1 | n°4 | Les 4 définitions (une par saison) : `name`, `foodFactor`, `waterFactor`, `woodFactor`, `mineralFactor` — facteur &gt; 1 = saison favorable, &lt; 1 = défavorable, appliqué à la régénération/dégradation en fin de tick (SYNE-070) |

Saison courante (fonction pure du tick, 0 tirage PRNG — DETERMINISM.md §3) :
`saison(tick) = (initialSeasonIndex + tick / seasonLengthTicks) mod 4`.

Exemple (extrait) :

```json
{
  "world": {
    "seasons": {
      "enabled": true,
      "seasonLengthTicks": 360,
      "initialSeason": "spring",
      "cycle": [
        { "name": "spring", "foodFactor": 1.0, "waterFactor": 1.0, "woodFactor": 1.0, "mineralFactor": 1.0 },
        { "name": "summer", "foodFactor": 1.0, "waterFactor": 1.2, "woodFactor": 1.0, "mineralFactor": 1.0 },
        { "name": "autumn", "foodFactor": 1.1, "waterFactor": 1.0, "woodFactor": 1.2, "mineralFactor": 1.0 },
        { "name": "winter", "foodFactor": 0.8, "waterFactor": 0.9, "woodFactor": 1.0, "mineralFactor": 1.0 }
      ]
    }
  }
}
```

Validation §6 : `seasonLengthTicks` &gt; 0 ; `initialSeason` dans {spring, summer, autumn, winter} ; `cycle` = les 4 saisons **exactement une fois** ; facteurs ≥ 0.

**Mode couplé (REV-74).** PRISM pilote les ticks : la boucle SYNE n'appelle pas
`AdvanceOneTick`. Depuis REV-74, la console aligne l'horloge du monde sur le tick PRISM
(`SimulationLoop.SetCoupledTick`) et trace la bascule de saison (`TrackCoupledSeason`).
Sans cet alignement, tout le flux d'observabilité portait le tick 0 et le cycle restait
bloqué sur `spring` : aucune bascule à 360 n'était émise. Le tick de bascule est le même
qu'en boucle locale ; les facteurs de régénération ne s'appliquent pas (PRISM est
autoritaire sur les réserves). Vérifié sur 600 ticks couplés : `spring → summer` au tick
360, empreinte d'état inchangée.

### 6.10 Clés d'environnement — territoires (SYNE-073)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `world.territories` | `{enabled: true}` | n°21 | Bloc du suivi de territoire — zones « points de survie » dont la **présence des entités** délimite le territoire effectif (décision n°21) ; `enabled` = suivi actif (appartenance + événement `world.territory_membership_changed` + snapshot `territories[]`) |
| `world.territories.enabled` | `true` | n°21 | Suivi actif (pile complète, REV-73) ; `--disable territories` le retire. Observation pure : aucune décision d'agent ne change |
| `world.territories.zones[]` | `[]` | n°21 | Zones (disques « points de survie ») suivies — liste de `{id, centerX, centerY, radius}` |
| `world.territories.zones[].id` | — (requis) | n°21 | Identifiant unique de la zone (`targetId` des événements, clé du snapshot) |
| `world.territories.zones[].centerX` | — (requis) | n°21 | Abscisse du centre (dans `[0, worldWidth]`) |
| `world.territories.zones[].centerY` | — (requis) | n°21 | Ordonnée du centre (dans `[0, worldHeight]`) |
| `world.territories.zones[].radius` | `20` | n°21 | Rayon du disque (la présence dans le disque délimite le territoire effectif) |

Appartenance (0 tirage PRNG, DETERMINISM.md §3) : `entité ∈ zone ⟺ distance(entité, centre) ≤ radius`, suivie en fin de tick — `Entered`/`Left` tracés par zone (ordre de pose) et identifiant croissant, drainés `world.territory_membership_changed` (API_CONTRACTS §2.2).

Exemple (extrait) :

```json
{
  "world": {
    "territories": {
      "enabled": true,
      "zones": [
        { "id": "camp", "centerX": 250, "centerY": 250, "radius": 40 },
        { "id": "foret", "centerX": 100, "centerY": 400, "radius": 25 }
      ]
    }
  }
}
```

Validation §6 : par zone : `id` non vide et unique, `radius` &gt; 0, `centerX`/`centerY` dans le monde ; une section éteinte ignore ses zones au lieu de les refuser (REV-73, ablation). Le suivi est **purement observationnel** (aucun comportement agentique, aucune revendication) — les **sources spatiales de ressources** du territoire restent **hors V0.1** (§6.7).


### 6.11 Clés d’environnement — livres (SYNE-121)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `world.books` | `{enabled: false}` | n°18/19 | Active les livres et leurs événements/snapshot additifs |
| `world.books.enabled` | `false` | n°18/19 | Désactivé par défaut ; ne change pas le run de référence |
| `world.books.writeCostEnergy` | `20.0` | n°18 | Énergie débitée à l’auteur à l’écriture ; valeur provisoire, SYNE-120 |
| `world.books.readBenefit` | `1.0` | n°19 | Bénéfice de principe tracé à la lecture ; son effet cognitif attend le moteur mémoire |

Exemple : `{"world":{"books":{"enabled":true,"writeCostEnergy":20,"readBenefit":1}}}`.
Les coûts doivent être positifs ou nuls. En V0.1, l’écriture et la lecture sont des appels explicites de l’API du moteur ; l’accès spatial, le temps de rédaction et l’effet cognitif détaillé restent hors de ce sous-jalon — **sauf** la transmission du savoir qu'un livre **déclare** (§6.13, SYNE-224) : une lecture apprend les recettes écrites dans le contenu.

### 6.12 Clés d’échelle temporelle (ADR-017)

| Clé | Défaut | Plage validée | Rôle |
| :-- | :-- | :-- | :-- |
| `simulation.simulatedSecondsPerTick` | `60` | `[1, 3600]` (entier) | Secondes simulées par tick — 60 : 1 tick = 1 minute simulée (ADR-005, comportement historique **inchangé**) ; une valeur plus fine (5, par exemple) reste possible par surcouche, sans profil dédié |
| `world.metersPerUnit` | `1.0` | `> 0` | **Informatif** : mètres par unité SYNE — jamais calculé par le moteur, transmis aux clients (`world_initialized`). Vaut `1` sur le profil enregistré, ce qui **est** la convention spatiale (ADR-013) : 1 unité SYNE = 1 mètre = 1 bloc PRISM |

Règle de conversion (ADR-017, inventaire complet `TICK_QUANTITIES.md`) : `dt = simulatedSecondsPerTick / 60` est appliqué **une fois au démarrage du run** — les quantités de **classe A** (taux de besoins, énergie mouvement/repos, régénérations/dégradation des réserves, décroissances mémoire/croyances/confiance, durée des saisons) sont exprimées **par minute simulée** dans la config et mises à l'échelle en valeurs par tick effectif ; les classes B (cadences en ticks) et C (effets par action) sont inchangées. Le ratio temps réel est `R = ticksPerSecond × simulatedSecondsPerTick` — l'UI doit l'afficher (ADR-005).

Profils enregistrés (`SimulationProfiles`) :

| Profil | Fichier | Monde | TPS | spt | R |
| :-- | :-- | :-- | :-- | :-- | :-- |
| `reference` | `../../configs/simulation/reference.json` | 500 × 500, cellule 10 | 10 | 60 | 600 (historique : 1 tick = 1 min) |

Un seul profil calibré subsiste. Le profil `prism` (256 × 256, cellule 16, 6 TPS,
5 s/tick, décor en cinq disques) a été retiré : PRISM est autoritaire sur
la géométrie de son monde — le mode couplé lit les dimensions, les obstacles et
les gisements dans l'instantané PRISM (ADR-013) — et sa cadence n'était qu'une
calibration SYNE qui ralentissait les désirs. Une échelle plus fine reste
accessible par surcouche (`simulation.simulatedSecondsPerTick`), avec la
sémantique de fusion ordinaire.

Exemple : `{"simulation":{"simulatedSecondsPerTick":5}}`.
Validation : valeur entière dans `[1, 3600]` (0, négatif, > 3600 et non entier rejetés) ; `world.metersPerUnit` strictement positif et fini.

Scénario batch : `--simulation reference` (ou aucun scénario : c'est le défaut intégré). Depuis REV-73, le drapeau **applique le profil de référence explicitement** (`SimulationProfiles.Reference()`) comme base, puis `--config` le surcouche ; il ne dépend plus d'un défaut supposé identique. Le profil valant aujourd'hui les défauts (ADR-016), aucune trajectoire ne change. `prism` est **refusé** — le scénario n'existe plus, ni au CLI ni dans le champ « Scénario » du Launcher.

### 6.13 Clés de connaissance — recettes et savoir durable (SYNE-222/224)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.knowledge` | `{enabled: true}` | SYNE-222 | Connaissance initiale déclarée ; **active par défaut** (pile complète, REV-73) ; `--disable knowledge` la retire |
| `agents.knowledge.enabled` | `true` | SYNE-222 | Active l'injection des recettes déclarées dans les croyances durables |
| `agents.knowledge.recipes[]` | 2 recettes de référence (`make_stone_head`, `craft_stone_pickaxe`) | SYNE-222 | Recettes connues au départ : `{id, station?, inputs[], outputs[]}` — mêmes identifiants que le pack de contenu PRISM |
| `agents.knowledge.learnFromBooks` | `true` | SYNE-224 | Une lecture transmet les recettes déclarées dans le livre |

Une croyance de recette est **durable** (`Belief.IsDurable`) : elle ne décroît pas et n'expire pas — c'est la différence entre un **fait observé** (périssable) et une **connaissance** ; le drapeau est persisté de façon additive (`durable`, absent quand faux).

Chaque recette produit jusqu'à trois croyances `recipe-<id>` : `inputs` et `outputs` au format canonique trié (`stone:3;wood:2`), et `station` quand elle est déclarée. La connaissance déclarée est injectée à la **création de chaque esprit** (nouveau-nés compris), source `config`.

Apprentissage par les livres (SYNE-224, nécessite `world.books.enabled`, §6.11) : une ligne du contenu qui commence exactement par `recipe:` déclare une recette, format `recipe:<id>|<station ou ->|<entrées>|<sorties>` —

```text
recipe:stone_pickaxe|atelier|stone:3;wood:2|pickaxe_stone:1
recipe:sharp_stone|-|stone:1|sharp_stone:1
```

Les autres lignes sont de la prose ignorée ; une ligne mal formée est ignorée sans erreur (une faute dans un livre ne doit pas faire échouer un tick). Une recette répétée garde sa dernière déclaration dans le texte. La croyance apprise porte la source `book:<id>` et le tick de lecture (on peut dire **quand** l'agent l'a apprise) ; elle est persistée comme toute croyance durable. Un livre lu peut donc **remplacer** une recette configurée de même identifiant.

### 6.14 Clés du planificateur — plans, cache, replanification (SYNE-223)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.planner` | `{enabled: true}` | SYNE-223 | Planificateur intégré ; **actif par défaut** (pile complète, REV-73) ; `--disable planner` le retire |
| `agents.planner.maxPlanSteps` | `6` | SYNE-223 | Étapes maximales retenues (troncature au-delà) |
| `agents.planner.cacheCapacity` | `64` | SYNE-223 | Taille du cache de plans ; `0` = pas de cache (plans reconstruits) |
| `agents.planner.replanOnFailure` | `true` | SYNE-223 | Une étape bloquée invalide le plan et force une replanification |

Le choix algorithmique est consigné dans [`adr/ADR-019`](adr/ADR-019-planificateur-chainage-arriere-borne.md) : **chaînage arrière borné sur règles de décomposition** (HTN léger), pas GOAP, pour la V2.

Le planificateur transforme l'intention délibérée en une suite d'étapes construites avec le **vocabulaire d'actions existant** (aucune action nouvelle, aucun tirage PRNG) : une intention de recherche portant une cible connue donne deux étapes (aller vers, puis consommer) ; toute autre intention donne un plan d'une étape, ce qui garde l'exécutif et le cache uniformes. Une poursuite est **franchie** dès que la cible est à portée d'interaction ; une étape terminale ne se franchit qu'en s'exécutant.

Le cache est borné et déterministe (ordre de réutilisation strict, éviction du moins récemment utilisé) et porte une clé stable `« <intention>@<cible|-> »` ; il est **invalidé** quand une étape est bloquée, et le plan est alors retiré — la délibération suivante reconstruit. Les plans sont **transitoires** : ils ne sont pas persistés, car ils se redérivent à l'identique des mêmes entrées (aucun état caché ne manque après une reprise).

Exemple : `{"agents":{"planner":{"enabled":true,"maxPlanSteps":4}}}`.

### 6.15 Clés des désirs instrumentaux — sécurité alimentaire (SYNE-222)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.desires.instrumental` | `{enabled: true}` | SYNE-222 | Désirs instrumentaux ; **actifs par défaut** (pile complète, REV-73) ; `--disable instrumental` les retire |
| `agents.desires.instrumental.enabled` | `true` | SYNE-222 | Active la sécurité alimentaire ; exige `agents.actions.inventory.enabled` (`--disable inventory` les retire ensemble) |
| `agents.desires.instrumental.anticipateTicks` | `240` | SYNE-222 | Horizon d'anticipation : la faim **projetée** à cet horizon doit atteindre son seuil de déclenchement (classe A, période → `/dt`) |
| `agents.desires.instrumental.reserveTarget` | `3` | SYNE-222 | Réserve de nourriture (unités en inventaire) en deçà de laquelle l'agent n'est **pas** en sécurité |

Un désir **instrumental** vise un moyen, pas un état : l'agent qui n'est pas encore affamé mais dont la faim franchira son seuil à l'horizon, et dont la réserve est sous le niveau visé, se met en quête d'un **stock de nourriture**. Aucun vocabulaire d'action n'est inventé — la chaîne est `secureFood` (aller vers la source connue, poursuite) puis `take` (primitive d'inventaire D8) ; consommer reste `eat`.

Le désir n'est proposé que si l'agent **sait** où trouver de la nourriture (croyance de gisement, à portée ou non) : sans cible crue, la prospection reste le rôle d'`explore`, et le désir instrumental ne remplace jamais le désir physiologique — il s'efface dès que la faim franchit son seuil. Son bénéfice ne vient pas de la faim mais du **manque de réserve** (`60 × (reserveTarget − stock) / reserveTarget`) ; il est fourni à la délibération sans modifier la formule d'utilité.

Deux conséquences, toutes deux conditionnées par l'inventaire actif (donc absentes de la référence) :

- **Prendre** privilégie la nourriture quand la réserve est sous le niveau visé, même si la soif domine la faim : c'est le moyen poursuivi, pas son substitut.
- **Manger/boire** est possible à même la **réserve portée** quand aucun gisement n'est à portée, et `seekFood`/`seekWater` se résolvent en `eat`/`drink` dès que l'agent porte de quoi satisfaire le besoin — sinon un stock constitué ne servirait à rien. La réserve est débitée de `catalog.eat.reserveConsumption` (resp. `drink`).

Exemple : `{"agents":{"actions":{"inventory":{"enabled":true}},"desires":{"instrumental":{"enabled":true,"anticipateTicks":240,"reserveTarget":3}}}}`.

### 6.16 Clés du désir de production (SYNE-223)

| Clé | Défaut | Décision | Rôle |
| :-- | :-- | :-- | :-- |
| `agents.desires.production` | `{enabled: true, goals: ["stone_pickaxe"]}` | SYNE-223 | Désir de production ; **actif par défaut** (la pile complète est la référence) |
| `agents.desires.production.enabled` | `true` | SYNE-223 | Active le désir ; `false` le retire sans toucher au reste |
| `agents.desires.production.goals` | `["stone_pickaxe"]` | SYNE-223 | Objets visés, en identifiants de contenu ; le validateur refuse une section active sans objectif |
| `agents.desires.production.benefit` | `45` | SYNE-223 | Bénéfice d'utilité de l'objectif, plafonné sous une faim installée |
| `agents.desires.production.maxPlanNodes` | `128` | SYNE-223 | Borne du graphe de recettes déplié |
| `agents.desires.production.retryTicks` | `30` | SYNE-223 | Délai minimal avant de redemander une étape refusée |

**Règle du projet** : la configuration de référence est la **pile complète** — tous les modules
activés, toutes les capacités en place, production comprise. Les drapeaux servent à **retirer**
une capacité pour tester une procédure précise, jamais à l'allumer : la production se retire par
`--no-production`, et `--production <objets>` ne fait que choisir ses objectifs.

Le désir n'est formé que là où un **exécutif de production** existe : le mode couplé PRISM, qui
décompose la recette et exécute les commandes chez l'hôte. Le moteur local n'en a **aucun** (la
décomposition et l'exécution des recettes appartiennent à PRISM), donc un désir local serait un vœu
pieux : aucun candidat n'est produit. Depuis REV-73, le test du garde-fou n'est plus la présence
d'un graphe de recettes (`agents.knowledge` en fournit désormais par défaut) mais la présence de
l'exécutif — sinon la connaissance par défaut aurait allumé un désir sans effet.

### 6.17 Drapeaux d'ablation — `--disable` (REV-73)

La configuration de référence est la **pile complète** : toutes les sections ci-dessus sont
actives par défaut. Un drapeau ne sert qu'à **retirer** une capacité pour mesurer son ablation.
`--disable <sections>` accepte une liste séparée par des virgules et se répète.

| Section | Ce que le drapeau éteint | Clé mise à `false` |
| :-- | :-- | :-- |
| `knowledge` | recettes déclarées injectées dans les croyances | `agents.knowledge.enabled` |
| `planner` | planificateur, cache et replanification | `agents.planner.enabled` |
| `plans` | bibliothèque de plans candidats | `agents.actions.plans.enabled` |
| `inventory` | inventaire **et** désirs instrumentaux (un stock exige un contenant) | `agents.actions.inventory.enabled` |
| `salience` | contrôle de saillance | `agents.actions.salience.enabled` |
| `commitments` | engagements communicationnels | `agents.actions.commitments.enabled` |
| `instrumental` | désirs instrumentaux seuls (l'inventaire reste) | `agents.desires.instrumental.enabled` |
| `production` | désir de production (équivalent à `--no-production`) | `agents.desires.production.enabled` |
| `seasons` | cycle des saisons | `world.seasons.enabled` |
| `territories` | suivi du territoire | `world.territories.enabled` |
| `co-presence` | confiance par co-présence | `groups.coPresenceTrust.enabled` |
| `relay` | relais entité-à-entité | `communication.relayEnabled` |

Une section inconnue est refusée à l'analyse des arguments (code 2) avec la liste des valeurs
acceptées. Chaque ablation est vérifiée : `CapabilityAblationTests` éteint les douze sections et
mesure le mécanisme ; la trajectoire de la saillance retirée diffère de la pile complète, et deux
exécutions de la même graine et de la même ablation rendent la même empreinte.

**Sections volontairement éteintes** (aucune capacité à allumer) :

| Clé | Défaut | Motif |
| :-- | :-- | :-- |
| `world.events` | `false` | **Aucun consommateur** dans le moteur : aucun type d'événement de monde n'est défini (REV-41 §4). La clé est inerte, pas une capacité |
| `world.books.enabled` | `false` | Les livres sont une **API de la boucle** : aucune action, aucun désir n'appelle `WriteBook`/`ReadBook`, donc aucun run n'écrit ni ne lit (REV-41 §1, décision V0.1). L'apprentissage par les livres (§6.13) fonctionne dès que cette API est appelée |
| `world.obstacles` | `false` | La géométrie appartient à PRISM depuis SYNE-220 étape 3c : `PrismWorldAdapter` rend une liste vide (REV-45). Inerte par architecture, pas par choix de profil |

---

## Points restés ouverts dans ce document
- Valeurs de calibration (taux de besoins, seuils) issues du prototype [HÉRITÉ] — à consolider en décisions numériques.
- Clés de configuration par espèce en V0.1 : format final à stabiliser avec le modèle de paramétrages.
Le monde exporté vers un consommateur est discrétisé avec `simulation.worldCellSize`
(défaut `10`). Cette valeur est déterministe et produit `cellCountX/Y` par
arrondi supérieur; elle est incluse dans `world_initialized`.
`world_initialized.world.agents[]` contient les identifiants, espèces et
positions 2D initiales créés par le même processus déterministe que le moteur
réutilise au démarrage. SYNE n'expose pas de types de terrain configurables :
les cellules exportées utilisent pour l'instant `terrainType: "plains"`.
L'aménagement environnemental configurable se limite aux obstacles
(`world.obstacles` / `world.obstacleLayout`) et aux territoires.
`POST /api/control/prepare` peut surcharger la cadence de cette préparation
avec `ticksPerSecond` (entier strictement positif). La valeur est incluse dans
`world_initialized.world.ticksPerSecond` et réutilisée par `start`.
Depuis ADR-017 (contrat description 1.1), `world_initialized.world` inclut
aussi `simulatedSecondsPerTick` et `metersPerUnit` (§6.12).