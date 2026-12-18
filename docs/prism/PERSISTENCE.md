# PERSISTENCE — Points de reprise et reprise bit-à-bit

**Composant** : PRISM
**Statut** : [IMPLÉMENTATION EN COURS — CHECKPOINT HOST/WORLD GÉNÉRÉ (SOCLE)]
**Dernière mise à jour** : 18 décembre 2026
**Dépend de** : [`DATA_MODEL.md`](DATA_MODEL.md), [`DETERMINISM.md`](DETERMINISM.md), `../syne/PERSISTENCE.md`
**Source Monographie** : Annexe G (schéma SQLite)

---

## 1. Principes

- La persistance est **séparée** de celle de SYNE et d'ECHOS (chacun possède sa base) mais **couplée par un jeu de points de reprise** : un point de reprise est valide si SYNE et PRISM ont enregistré le **même tick** et leurs empreintes sont consignées dans un manifeste commun.
- La reprise est **bit-à-bit** : un run restauré puis poursuivi produit les mêmes empreintes qu'un run continu (`DETERMINISM.md` §6).
- Stockage : un fichier SQLite par run (`<LIVEX_DATA>/prism/<runId>/world.sqlite`), comme le choix de SYNE (ADR-011), **sans compression** : `prism/Prism.Host/Persistence/WorldCheckpointStore.cs` écrit le point de reprise tel quel. La compression `Deflate`/`Brotli` n'existe que dans `prism/Prism.Benchmarks/Program.cs`, qui compare des tailles de charges utiles ; elle n'est pas branchée sur la persistance.

## 2. Contenu d'un point de reprise

| Table | Contenu |
| :-- | :-- |
| `meta` | `schemaVersion`, `runId`, `seed`, `worldGenVersion`, `contentHash`, version PRISM, `tick` |
| `chunks` | `chunkId`, `ids` et `states` compressés, empreinte ; **seulement les chunks modifiés depuis la génération** (le reste se régénère depuis la graine) |
| `agents` | Position, profil, maîtrises, `activeAction` (machine à états sérialisée) |
| `inventories` | Piles par agent, avec fraîcheur et durabilité |
| `containers` | Piles, capacités, listes d'accès |
| `ground_items` | Objets au sol |
| `sites`, `structures` | Chantiers, structures, intégrité |
| `scheduled` | Contenu de la roue temporelle (échéance, type, cible, paramètres) |
| `rng` | États des flux séquentiels (les flux à compteur n'ont pas d'état) |
| `ledger` | Compteurs d'audit par `ruleId` |
| `commands_seen` | Fenêtre d'idempotence des `commandId` récents |
| `checksums` | Empreintes de run jusqu'à ce tick |

Génération + **différentiel** (chunks modifiés) plutôt qu'un monde dense : un point de reprise est typiquement bien plus petit que 12,6 Mo ; le plein monde reste le pire cas.

## 3. Cadence

| Paramètre | Défaut | Rôle |
| :-- | :-- | :-- |
| `persistence.checkpointIntervalTicks` | 500 | Intervalle de points de reprise automatiques |
| `persistence.keepCheckpoints` | 3 | Nombre de points automatiques récents conservés par run |
| `persistence.onStop` | `true` | Point de reprise à l'arrêt propre |

**État actuel (lot 2, 18 décembre 2026) :** si un store SQLite est configuré, le host écrit un checkpoint synchrone à la cadence réglée, conserve les N plus récents pour le préfixe du run et sauvegarde aussi à l'arrêt propre. Défauts conservés : **500 ticks**, **3 conservés**, **checkpoint à l'arrêt activé**. Ces checkpoints automatiques ne remplacent pas la sauvegarde manuelle couplée de l'utilisateur. Cette écriture n'est pas encore hors chemin critique.

Les réglages sont pilotables par arguments de l'hôte PRISM (et par le plan de run, `RunPlanAutoSave.ToHostArguments()`) :

| Argument hôte | Défaut | Bornes | Rôle |
| :-- | :-- | :-- | :-- |
| `--checkpoint-enabled <true\|false>` | `true` | booléen | cadence automatique périodique (le checkpoint à l'arrêt reste indépendant) |
| `--checkpoint-interval <n>` | `500` | `1..10 000 000` ticks | intervalle entre deux checkpoints automatiques |
| `--checkpoint-retain <n>` | `3` | `1..1 000` | checkpoints automatiques conservés par préfixe de run |
| `--checkpoint-on-stop <true\|false>` | `true` (sauf `PRISM_CHECKPOINT_ON_STOP=0`) | booléen | checkpoint à l'arrêt propre / fin `maxTicks` |

Une valeur hors borne ou non booléenne est refusée au démarrage (code 2). `PRISM_CHECKPOINT_ON_STOP=0` reste honoré quand `--checkpoint-on-stop` n'est pas fourni. Côté plan de run, les bornes sont les mêmes (`execution.autoSave.everyTicks` dans `[1, 10 000 000]`, `execution.autoSave.retain` dans `[1, 1 000]`).

## 4. Reprise

1. Une sauvegarde manuelle couplée est demandée via le contrôle SYNE du Launcher; la demande est prise en compte après l'achèvement d'un tick PRISM et écrit le checkpoint PRISM et le snapshot cognitif SYNE au même identifiant et tick.
2. Les données PRISM et SYNE résident dans des dossiers de checkpoints stables partagés entre les lancements du Launcher. La reprise relance le host préparé, puis demande à SYNE de restaurer l'identifiant indiqué.
3. PRISM refuse un `contentHash` différent, régénère le monde de base, applique son snapshot et restaure les phases. SYNE inspecte le manifeste **avant** toute restauration : graine (`--prism-seed` ≠ graine du checkpoint), population (`agents.initialCount`/`--prism-agents` ≠ checkpoint), pack (`contentHash`/pack ≠ manifeste) et configuration différente sont refusés avec la cause écrite (code 2), sans nouveau run.
4. Le premier `TickRequest` reçu après restauration doit être `tick + 1`; le run couplé du Launcher n'impose pas de nombre maximal de ticks.
5. Format SYNE **schéma 3** : le snapshot contient la cognition (`SnapshotJson`), les `PreviousObservations`, l'**état du pont couplé** (`BridgeState` : write-back, production en cours, prospection, inventaires, mémoires de refus, cooldowns) et l'**identité verrouillée** (`Identity` : run-id, graine, agents, pack id/version, origine `manual`/`automatic`). Le manifeste porte la même identité et un commit atomique. Un checkpoint sans `BridgeState` ou d'un schéma antérieur est refusé à la reprise couplée.
6. **Liste et statut réels** : `GET /api/control/checkpoints` (autorisé Bearer) renvoie `schema: livex.syne.checkpoints.v1` avec `latest` (plus grand tick complet), `checkpoints[]` (identifiant, tick, date de sauvegarde UTC, taille, empreinte, contenu, identité, origine, `complete`/`error`), `saveStatus` (dernière sauvegarde manuelle : `idle`/`queued`/`running`/`succeeded`/`failed` avec `error`) et `lastAutomaticSave`. Un snapshot orphelin sans manifeste est listé `complete: false` et n'est jamais `latest`. Le `POST /api/control/checkpoint` répond 202 avec `state: queued` et `statusUrl: /api/control/checkpoints` ; le suivi réel est dans `saveStatus`.
7. **Preuve REV-12** : un run arrêté proprement puis une pile neuve relancée depuis le checkpoint reproduisent bit à bit le run continu de référence (voir `docs/launcher/REV-12-PREUVE.md`).

## 5. Évolution du schéma

`PRAGMA user_version` ; migrations ascendantes fournies ; un format sans migration impose `MAJOR` (`VERSIONING.md` §3).

## 6. Interventions et rejouabilité

`interventions.log` (DETERMINISM §7) est stocké avec le point de reprise.

### État d'implémentation

`Prism.Host.Persistence.WorldCheckpointStore` crée un fichier SQLite à `user_version=2` et stocke le tick, la seed, le `contentHash`, l'état sérialisé d'un `ICheckpointableWorldHost` et, si un pack a été préparé, le snapshot du monde généré. Les bases v1 sont migrées en ajoutant la colonne de snapshot du monde. `OrderedWorldHost` capture/restaure le tick et l'état des phases checkpointables ; le dispatch sauvegarde aussi sa fenêtre d'idempotence, l'occupation des agents (`ActionDurationTracker`), les actions en attente de résolution et le canal de retour des macro-étapes (format v3, qui relit encore v1 et v2). Avec un store configuré, le runtime sauvegarde à la cadence par défaut de 500 ticks et à l'arrêt, puis ne garde que les trois checkpoints automatiques les plus récents du même run. L'option host `--checkpoint-dir` permet au Launcher de conserver cette base entre deux instances. La restauration est admise depuis un host `ready` qui n'a encore exécuté aucun tick, ce qui permet au client couplé de charger le point avant Play. À la restauration, le monde généré est reconstruit puis son empreinte est recalculée et vérifiée. Le host refuse un `contentHash` différent.

Le Launcher expose une demande manuelle `POST /api/control/checkpoint` au SYNE couplé. Le point est écrit à la prochaine frontière de tick, après l'application des observations SYNE de ce tick; le runner vérifie que le status PRISM porte ce même tick et le même `contentHash` avant puis après l'écriture. Après les deux sauvegardes, SYNE écrit un manifeste de commit atomique dans son dossier stable. Un identifiant manuel est immuable côté PRISM comme côté SYNE : une sauvegarde répétée avec le même ID est refusée, et il faut en choisir un nouveau. Les checkpoints automatiques peuvent, eux, remplacer leur propre ID de tick avant la purge de rétention. La route valide l'identifiant et répond « queued » ; le statut réel (en file, en cours, réussi, échoué avec cause) est suivi par `CoupledCheckpointStatusTracker` et exposé par `GET /api/control/checkpoints`. Les deux écritures ne sont pas transactionnelles entre processus : toute paire incomplète reste sans manifeste et doit être refusée à la reprise. Le contrôle Viewer ne sauve pas le seul monde séparément, ce qui éviterait de présenter un checkpoint désynchronisé comme une reprise couplée.

Ce snapshot persiste les colonnes, surcharges, zones, strates, arbres et sites d'apparition. Les phases de cycle de vie et de construction du host capturent les agents (profil, position et emplacements d'inventaire), objets au sol et prochain ID, règles de déplacement, sites de chantier, progression, ACL et gabarits compilés ; les contributions modifient la grille partagée et l'empreinte est recalculée avant publication et sauvegarde. Le cycle de vie capture aussi les ordres de déplacement `Aller` en cours (chemin, prochaine étape, cible et commande d'origine). Le ledger, les réservations de stations, la roue temporelle et l'état des actions différées sont checkpointés ; les structures autres que les chantiers et l'état du RNG ne le sont pas encore. Les anciens checkpoints sans état des phases optionnelles restaurent ces systèmes à vide ; le format de cycle de vie accepte encore la version 1 sans ordres de déplacement. Un test de reprise compare un run continu et un run restauré au milieu d'un déplacement : résultats de tick sérialisés, empreinte du monde et entités sont identiques. La sauvegarde automatique reste synchrone et non couplée à SYNE. Depuis le lot 2, la reprise couplée SYNE↔PRISM persiste aussi l'état du pont (production, write-back, inventaires, mémoires) dans le snapshot SYNE schéma 3 et restaure les positions du monde depuis les `PreviousObservations` ; la preuve réelle arrêt/redémarrage est dans `docs/launcher/REV-12-PREUVE.md`.

## 7. Flux continu exporté (`stream.jsonl`) — volume mesuré et projection

Depuis le lot 3 (18 décembre 2026), un run continu exporte son flux SYNE au fil de l'eau dans `data/stream.jsonl` (`BatchStreamFile` : une ligne JSON par trame, sans filtre ni reformulation) et le Launcher scelle un `.livexp` à l'arrêt propre. `BatchStreamFile` ouvre le fichier en `FileMode.Create` et écrit toutes les trames dans ce seul fichier : **il n'y a ni rotation ni plafond de taille**.

**Mesuré (lot 3, 18 décembre 2026, 2 agents, pack minimal)** : 407 lignes pour 69 ticks, soit **17 466 736 octets**, environ **250 Ko par tick**.

**Projeté (arithmétique linéaire, non mesuré)** : à ce débit, 200 ticks feraient environ 50 Mo ; au-delà de 10 000 ticks, plusieurs Go. L'archive `.livexp` devient donc lourde pour un run continu long.

**Point V3** : à traiter avec la refonte complète du flux de données et de l'ingestion ECHOS — rotation ou plafond du flux, format plus compact. Aucun correctif n'est apporté en V2.

## Points restés ouverts dans ce document

Compression : Deflate vs Brotli à trancher par mesure (B5).
Reprise SYNE↔PRISM : preuve réelle arrêt/redémarrage sur 20 ticks documentée (lot 2, `docs/launcher/REV-12-PREUVE.md`) ; les structures PRISM hors chantiers et le RNG restent hors persistance et pourront rouvrir la preuve si un run long les sollicite différemment.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 18 décembre 2026 | **Flux continu `stream.jsonl` : volume mesuré et projection** (lot 3 : 407 lignes, 69 ticks, 17 466 736 octets, ≈ 250 Ko/tick à 2 agents, pack minimal ; ni rotation ni plafond) ; point V3 consigné | Consigne du propriétaire du 18 décembre 2026 ; mesure du lot 3 |
| 3 novembre 2026 | Ledger, roue temporelle et actions différées confirmés checkpointés ; RNG et structures hors chantiers explicitement non persistés | Audit de cohérence avec le code |
| 3 novembre 2026 | Ordres de déplacement `Aller` checkpointés ; preuve de reprise identique (tick, empreinte, entités) sur un run interrompu en cours de marche | PRISM-050/076 |
| 2 novembre 2026 | État des chantiers/gabarits raccordé au checkpoint du host ; cadence automatique, rotation, delta régional et empreinte recalculée | PRISM-075/076/091 |
| 2 novembre 2026 | État autonome initial des chantiers (progression, contributeurs, propriétaire et ACL), avant son raccordement au checkpoint du host | PRISM-091/093 |
| 2 novembre 2026 | Cycle de vie des agents, inventaires/objets au sol et règles de déplacement checkpointés dans l'hôte | PRISM-050/075/076 |
| 1er novembre 2026 | Création | Refonte V2 |
