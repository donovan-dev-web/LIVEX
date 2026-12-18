# Preuve REV-12 — reprise couplée bit-à-bit après arrêt complet

Date : 18 décembre 2026. Lot 2 (reprise, checkpoints, sauvegarde automatique).

## Protocole réel

Trois processus neufs, binaires Release, contenu `prism/content/minimal`
(empreinte `4C73929B3CD15459F935F36ACEC4A89531C38B8CD4BA1B810291CF2A9299DDB6`),
graine 77, configuration `{"agents":{"initialCount":2}}`, cadence 0 t/s,
checkpoint couplé à chaque tick (`--prism-checkpoint-every 1`).

1. **Référence** : PRISM neuf + SYNE neuf, 20 ticks (0..19), checkpoints `ref-0`..`ref-19`.
2. **Arrêt** : PRISM neuf + SYNE neuf, 10 ticks (0..9), checkpoint `stop-9`, puis arrêt propre.
3. **Reprise** : hôte PRISM neuf `--prepare` pointé sur le store de checkpoints de l'arrêt,
   SYNE neuf `--prism-restore-checkpoint stop-9`, 10 ticks (10..19) jusqu'à l'échéance 20,
   checkpoints `resumed-10`..`resumed-19` dans le même dossier SYNE.

Sorties journal : `PRISM restauration : ready (dernier tick achevé 9, reprise à 10)`,
`SYNE - cognition restaurée : 2 esprit(s) depuis .../stop-9.syne.json (tick 9, empreinte 7d75fdefffdba3da)`,
`SYNE - dernier checkpoint couplé : resumed-19 (tick 19)`, empreinte couplée `fdb7ab56786a2495`
identique à la référence.

## Comparaison bit-à-bit

Compares ticks 10..19, comparaison octet pour octet :

| Grandeur | Résultat ticks 10..19 |
| :-- | :-- |
| `Fingerprint` SYNE | identique (tick 19 : `5320c5c9f9dc4975`) |
| `SnapshotJson` SYNE (cognition, RNG, intention, ProductionGoal, décision) | identique |
| `PreviousObservationsHash` | identique |
| `BridgeState` (pont couplé, production, write-back, mémoires, cooldowns) | identique |
| `host_state` PRISM (SQLite) | identique |
| `world_state` PRISM (SQLite) | identique |

Empreintes SHA-256 au tick 19 (`ref-19` = `resumed-19`) :

- snapshot SYNE : `160b438a81ba12f92e09305b0ff7d7b749c8745e25e9070a666488ed8048d4ea`
- `host_state` PRISM : `032b40fefe227f2dc2a17c16ff80354bd4a9cd57f5d1d63b6319b80ea78d77fc`
- `world_state` PRISM : `286f7877ad523dd4efaed669d9534a1d4592c88b9b47b878f18ef39d0fa1af0b`

## Maillons livrés pour y arriver

- Snapshot du pont couplé (`CoupledBridgeState`) dans `CoupledCheckpointFile` (schéma 3) :
  write-back, production en cours (plan complet, index, commande en vol, échecs,
  prospection), inventaires, positions de case, mémoires de refus, cooldowns, sondes.
- `CaptureState`/`RestoreState` sur `PrismProductionExecutive` et `PrismCommandFailureMemory`.
- Restauration des positions du monde SYNE depuis les `PreviousObservations` du checkpoint.
- Snapshot cognitif : `ProductionGoal` persisté et `DecisionRecord.EntityId` restauré
  (il valait 0, ce qui faisait décider/démarrer une production pour un agent fantôme 0).
- Identité verrouillée dans le manifeste (run-id, graine, agents, pack, origine).

## Refus des champs verrouillés (run réel)

Même checkpoint `stop-9`, hôte préparé, SYNE sans nouveau run :

- `--prism-seed 78` → code 2 :
  `SYNE - reprise couplée refusée - champ verrouillé « graine » : attendu 77, reçu 78.`
- `--prism-agents 3` → code 2 :
  `SYNE - reprise couplée refusée - champ verrouillé « population » : attendu 2 agent(s), reçu 3.`

Le pack modifié est refusé par la comparaison d'empreinte du manifeste (même règle que
PRISM) et par `RunPlan.ValidateLockedFields` côté Launcher (tests unitaires).

## Limites explicites

- La preuve initiale du lot 2 portait sur 20 ticks, 2 agents, pack minimal, un
  checkpoint à chaque tick. Elle est prolongée ci-dessous.
- Les structures PRISM hors chantiers et le RNG restent hors persistance ; le run
  prolongé ci-dessous les sollicite (8 agents, 200 ticks, pack réel) sans divergence.
- Les checkpoints plus anciens que le schéma 3 (sans `BridgeState`) sont refusés à la
  reprise couplée : pas de reprise bit-à-bit déguisée.

## Preuve prolongée (lot 3, 18 décembre 2026)

Trois processus neufs, binaires Release, contenu réel `prism/content/e2-trade-specialized`
(seed 23, 8 agents, `{"agents":{"initialCount":8}}`), cadence 0 t/s, checkpoint
couplé tous les 20 ticks (`--prism-checkpoint-every 20`) :

1. **Référence** : PRISM neuf + SYNE neuf, 200 ticks (0..199), checkpoints `ref-19`..`ref-199`.
2. **Arrêt** : PRISM neuf + SYNE neuf, 200 ticks, checkpoints `stop-19`..`stop-199`
   (état conservé au tick 99 : `stop-99`, empreinte SYNE `2e14e52835a29e9f`).
3. **Reprise** : hôte PRISM neuf `--prepare` pointé sur le store de l'arrêt,
   SYNE neuf `--prism-restore-checkpoint stop-99`, 100 ticks (100..199), checkpoints
   `resumed-119`..`resumed-199` dans le même dossier SYNE.

Sorties journal : `PRISM restauration : ready (dernier tick achevé 99, reprise à 100)`,
`SYNE - cognition restaurée : 8 esprit(s) depuis .../stop-99.syne.json (tick 99, empreinte
2e14e52835a29e9f)`, `SYNE - dernier checkpoint couplé : resumed-199 (tick 199)`, empreinte
couplée `9e44156e7390a582` identique à la référence et à l'arrêt.

### Divergence trouvée puis corrigée

Avant correction, la reprise divergeait sur les **scores de délibération** aux ticks
119, 139 et 159 (uniquement `scores[6]` / `scores[7]`, désir `Cultivate` = 16) :
`confidence` et `utility` différaient de ~4e-4 (ex. tick 119, agent 1 :
`0.8280508171907007` contre `0.8284542714621628`), sans changer la décision choisie
(`chosen` identique), ni `Fingerprint`, ni `host_state`, ni `world_state` ; les ticks
179 et 199 redevenaient identiques. Cause : deux parcelles équidistantes ; à égalité
stricte (`distance < parcelDistance`), `KnowledgeBuilder.Build` choisissait la première
rencontrée dans l'ordre d'insertion du dictionnaire de croyances. Le snapshot trie les
croyances par fait (`OrderedByFact`), la restauration les réinsère dans cet ordre trié :
l'ordre d'insertion changeait, donc la parcelle équidistante retenue aussi, et sa
confiance épistémique avec elle.

Correctif minimal livré dans `syne/Simulation.Core/Cognition/Knowledge.Build.cs` :
`IsCloser(distance, label, bestDistance, best)` départage les cibles à égale distance
par le libellé ordinal le plus petit, pour les gisements (`food`, `water`), les parcelles,
les sources de graine et les pairs. Aucun changement de format ni de schéma.

### Comparaison bit-à-bit après correction

Comparaison octet pour octet des checkpoints `ref-<t>` et `resumed-<t>` à
t = 119, 139, 159, 179, 199 :

| Grandeur | Résultat ticks 119..199 |
| :-- | :-- |
| `Fingerprint` SYNE | identique (tick 199 : `7cd949fa5a21d895`) |
| `SnapshotJson` SYNE (cognition, RNG, intention, ProductionGoal, décision, scores) | identique |
| `PreviousObservationsHash` | identique |
| `BridgeState` (pont couplé, production, write-back, mémoires, cooldowns) | identique |
| Identité du manifeste (run-id, graine, agents, pack, origine) | identique |
| `host_state` PRISM (SQLite) | identique |
| `world_state` PRISM (SQLite) | identique |

Empreintes SHA-256 au tick 199 (`ref-199` = `resumed-199`) :

- snapshot SYNE : `3f6621ddbfa029f2bc4b77c86663005e3f72c2b0d3c3d2376607105032a9a457`
- `host_state` PRISM : `9a8732397b0a994e5cebc132916e3d830a32a719b9920fd4473ad1edcaf25336`
- `world_state` PRISM : `bea1625c343daa24fa9b88f8a54eb8967358913b7df315bb5e81e2a98377b050`
- empreinte couplée SYNE : `9e44156e7390a582`

Limite de cette extension : la comparaison porte sur un checkpoint tous les 20 ticks
(5 points de contrôle après reprise, plus l'empreinte couplée finale) et non sur chaque
tick ; les ticks intermédiaires ne sont pas comparés individuellement. Le coût d'un
checkpoint (`world_state` ~52 Mo) rend un checkpoint par tick trop lourd pour 200 ticks.
