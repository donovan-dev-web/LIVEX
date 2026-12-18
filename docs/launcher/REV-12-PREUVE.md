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

- La preuve porte sur 20 ticks, 2 agents, pack minimal, un checkpoint à chaque tick.
  Les structures PRISM hors chantiers et le RNG restent hors persistance ; un run long
  peut rouvrir la preuve s'il les sollicite autrement.
- Les checkpoints plus anciens que le schéma 3 (sans `BridgeState`) sont refusés à la
  reprise couplée : pas de reprise bit-à-bit déguisée.
