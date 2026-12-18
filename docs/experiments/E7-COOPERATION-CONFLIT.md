# E7 — Coopération / conflit

**Statut** : profil et protocole préparés. **Répartition d'apparition des deux côtés du mur testée (REV-146, 18 décembre 2026). Application unique du mur et du corridor testée (REV-147, 18 décembre 2026).** **Fixtures, seuils numériques, occlusion du mur, campagne et mesures : à faire.**

**Aucun run exécuté** : aucune mesure scientifique et aucune campagne n'ont eu lieu pour ce protocole ; les tests de préparation sont dans SYNE (REV-146, REV-147).
**Références** : REV-20, R5, REV-08. **Phase** : préparation (phase 1); exécution réservée à la phase 2.

## 1. Hypothèse

Deux populations maintenues isolées par un mur physique, puis mises en contact par l'ouverture
contrôlée d'un corridor, développent après l'ouverture des échanges, des alliances et/ou des
conflits observables, et non un simple brassage indifférencié. Le contrôle sans mur ni corridor,
mêmes ressources et mêmes graines, sert de référence de mélange libre.

**Hypothèse nulle** : après l'ouverture, les interactions entre les deux côtés ne diffèrent pas de
celles du contrôle libre, ou aucune structure durable (alliance ou conflit) n'apparaît.

## 2. Variables

| Variable | Bras expérimental | Bras de contrôle |
| :-- | :-- | :-- |
| Pack PRISM | `livex_e7_cooperation` : mur d'isolement au tick 0, ouverture du corridor au tick 5 000 | `livex_e7_cooperation_control` : mêmes ressources, aucun mur ni ouverture |
| Surcouche SYNE | `e7-cooperation-conflict.json` | Identique |
| Isolement | Mur plein (matériau `stone`) sur la colonne `x = 128`, toute la hauteur | Aucun |

**Pile complète** : toutes les capacités de la référence sont actives, y compris
`CoPresenceTrust`, `Commitment`, `Instrumental`, `Inventory`, `Knowledge`, `Planner`, `Plans`,
`Production`, `Salience`, `Season`, `Territory` et `communication.relayEnabled`. La surcouche E7
n'éteint aucune capacité ; elle fixe `communication.maxSendsPerTick = 2`,
`maxReceivesPerTick = 2`, `groups.enabled = true`, `groups.minGroupSize = 3` et active l'option
de campagne `world.shuffleSpawnAssignment = true`. `Territory` et `Commitment` comptent ici : ils
portent l'alliance et le conflit.

**Sites, dispersion et territoires (décisions de Donovan du 18 décembre 2026).**

- **Un seul site d'apparition PRISM par monde** : `SpawnSiteConfig.Count = 1`, constant moteur ;
aucun paramètre de pack ne le lit.
- **La dispersion vient de l'incarnation SYNE** : `PrismWorldGrid.PlanSpawns` choisit les colonnes
praticables à pas régulier, puis l'option de campagne `world.shuffleSpawnAssignment = true`
(active dans les surcouches E1 à E7) permute les cases entre agents avec la graine de campagne
(`--seed`, 7201 à 7205), distincte de la graine fixe du monde (`--prism-seed`, 1701). Avec le mur
simulé sur `x = 128`, le pack E7 graine 1701 donne **64 330 cases d'apparition valides** hors mur
et le plan de 100 agents se répartit pour chacune des graines 7201 à 7205 en **52 agents à
gauche (`x < 128`) et 48 à droite (`x > 128`), 0 sur `x = 128`**. Test :
`ExperimentSpawnPlanTests.E7SpawnPlan_HasAgentsOnBothSidesOfTheIsolationWall`.
- **Aucune zone de territoire n'est déclarée** dans le pack ni dans la surcouche ; les territoires
restent **actifs comme observés** (`world.territories.enabled = true` par défaut, aucune zone).

La perturbation est exogène et déterministe : PRISM pose le mur dans la phase des mises à jour
planifiées du tick 0, puis retire les blocs du corridor au tick 5 000. Aucun agent ne décide de
l'isolement ni de l'ouverture. L'appartenance à un « groupe » n'est **jamais** programmée : elle
est observée (côté du mur au tick 0 et/ou communautés inférées par ECHOS).

## 3. Profils et versions

- Surcouche SYNE : `configs/simulation/experiments/e7-cooperation-conflict.json`.
- Pack expérimental : `livex_e7_cooperation` `0.1.0`, dossier
  `prism/content/e7-cooperation-conflict/`, `contentHash` mesuré le 10 décembre 2026
  (recalage REV-39) :
  `0CF0A17520B7EBEDD284A806DB6E7975533A06A0BADB6F081A786B4BAA6BB176`.
- Pack de contrôle : `livex_e7_cooperation_control` `0.1.0`, dossier
  `prism/content/e7-cooperation-control/`, `contentHash` mesuré le 10 décembre 2026
  (recalage REV-39) :
  `86B5F204BA5177C65EA994E0743569992232BF96E30F60F99B5BE1980A290BD3`.
- Les valeurs publiées avant le 10 décembre 2026 sont périmées : elles datent d'avant le recalage
  REV-39 et ne doivent plus être citées.
- Horizon : **10 000 ticks** (isolement de 0 à 5 000, contact de 5 000 à 10 000), cinq graines :
  `7201` à `7205` (`derived`, `baseSeed = 7201`).
- Agents : **100**; monde : graine PRISM fixe par campagne (par exemple `seed = 1701`).

## 4. Métriques et règle de décision

Sources : flux SYNE (`decision_made`, `action_completed`, `message_sent`, `message_received`,
`agent_died`, `group_formed`, `group_dissolved`), flux PRISM (`perturbation_applied`,
`entity_snapshot`), analyse ECHOS.

| Métrique | Définition | Fenêtre |
| :-- | :-- | :-- |
| `cross_side_contacts` | Messages et interactions entre agents de côtés opposés | 5 000–10 000 |
| `cross_side_exchanges` | Échanges acceptés entre côtés opposés | 5 000–10 000 |
| `conflicts` | Actions `Attack` abouties et morts attribuées à un conflit | 5 000–10 000 |
| `alliance_edges` | Liens de confiance persistants entre côtés opposés | 5 000–10 000 |
| `group_mixing` | Part des groupes inférés contenant des agents des deux côtés | 5 000–10 000 |
| `pre_opening_baseline` | Mêmes métriques avant 5 000 (doit être nulle pour les contacts croisés) | 0–5 000 |

**Définition du contact (10 décembre 2026)** : `cross_side_contacts` et `cross_side_exchanges` se
mesurent dans le **rayon de perception**, jamais par le partage de case. Le partage d'une case n'est
ni nécessaire ni suffisant pour échanger. Le corridor ouvert au tick 5 000 reste d'**une case de
large** (colonne `x = 128`, `y` de 96 à 159) : sa largeur ne change pas, et le partage de case n'est
pas une condition de l'expérience.

**Règle de décision (à préenregistrer)** : avant 5 000, `cross_side_contacts`, échanges et
conflits croisés doivent être nuls (contrôle d'isolement). Après 5 000, une graine est positive si
les contacts croisés augmentent et si `group_mixing` ou `alliance_edges` atteignent leurs seuils
figés, ou si `conflicts` dépasse son seuil figé sans effondrement de population; les seuils sont
*à faire*. Le contrôle libre doit produire un mélange supérieur dès le début. Un résultat positif
sur au moins une des cinq graines est l'objectif de découverte; aucune généralisation sans
confirmation indépendante.

## 5. Contrôles et ablations

1. **Contrôle d'isolement** : l'événement `perturbation_applied` de `isolation-wall` est émis une
   fois au tick 0; aucun contact croisé avant 5 000. Un contact croisé invalide le run.
2. **Contrôle d'ouverture** : `corridor-opening` est émis une fois au tick 5 000; les contacts
   croisés ne peuvent apparaître qu'à partir de ce tick (délai de trajet inclus).
3. **Contrôle libre** : pack sans mur ni corridor, mêmes ressources; il mesure le mélange attendu
   sans barrière.
4. **Contrôle de conservation** : l'audit de matière PRISM reste vert; les morts ne sont pas
   requalifiées en disparitions de matière.
5. **Contrôle de non-injection** : aucun champ `leader`, aucune étiquette de groupe et aucune
   consigne d'alliance n'existe dans les profils.

## 6. Exclusions

Runs sans les deux perturbations attendues, runs dont l'empreinte initiale diffère du profil gelé,
runs avec reprise non validée et ingestions ECHOS incomplètes. Les contacts croisés avant 5 000
excluent le run au lieu d'être lissés.

## 7. Lancement (préparé, non exécuté)

```json
{
  "schema": 1,
  "id": "e7-cooperation-conflit",
  "title": "E7 — Coopération/conflit",
  "profile": "analyse",
  "simulation": "reference",
  "runCount": 5,
  "ticks": 10000,
  "ticksPerSecond": 1000,
  "agentCount": 100,
  "seedStrategy": "derived",
  "baseSeed": 7201,
  "failurePolicy": "continue",
  "world": {
    "contentHash": "0CF0A17520B7EBEDD284A806DB6E7975533A06A0BADB6F081A786B4BAA6BB176",
    "seed": 1701,
    "seedStrategy": "fixed",
    "packId": "livex_e7_cooperation",
    "packVersion": "0.1.0"
  },
  "config": {
    "communication": { "maxSendsPerTick": 2, "maxReceivesPerTick": 2 },
    "groups": { "enabled": true, "minGroupSize": 3 },
    "world": { "shuffleSpawnAssignment": true }
  }
}
```

Le contrôle libre reprend la définition avec le `contentHash` et le `packId` du pack
`livex_e7_cooperation_control`. L'option `world.shuffleSpawnAssignment` permute l'affectation
agent ↔ case à partir de la graine de campagne, sans changer l'ensemble des cases.

## 8. Données et exports

Mêmes artefacts que pour E2, avec les deux événements de perturbation, les métriques croisées et
les graphes de confiance. Le côté de chaque agent au tick 0 est dérivable de sa position observée
et doit être archivé comme donnée dérivée, jamais réinjecté dans SYNE.

## 9. Rejeu

Même machine, build, profil, seed et `contentHash`. Vérifier que le mur apparaît au tick 0, que le
corridor s'ouvre au tick 5 000, et que les empreintes d'avant 5 000 sont identiques entre les deux
bras (hors mur). Une divergence est attribuée et archivée.

## 10. À faire avant exécution

- [x] Application unique des perturbations mur (tick 0) et corridor (tick 5 000), sans double
  application ni rejet silencieux. **Fait le 18 décembre 2026 (REV-147)** :
  `ExperimentPerturbationTests.E7WallAndCorridor_ApplyOnceWithExpectedTicksParametersAndBlocks` ;
  voir §11. La perception et l'occlusion du mur ne sont pas touchées.
- [ ] Vérification technique : mur infranchissable et corridor effectivement praticable (occlusion
  du mur en attente de décision).
- [x] Confirmation que les agents peuvent apparaître des deux côtés du mur. **Fait le
  18 décembre 2026 (REV-146)** : mur simulé sur `x = 128`, plan SYNE de 100 agents, graines de
  campagne 7201 à 7205 : 52 agents à gauche, 48 à droite, 0 sur la colonne du mur ; test
  `E7SpawnPlan_HasAgentsOnBothSidesOfTheIsolationWall`. Répartition archivée comme variable
  observée.
- [ ] Fixtures synthétiques des métriques croisées et des graphes d'alliance.
- [ ] Seuils numériques figés avant le premier run.
- [ ] Campagne et mesures (phase 2, autre agent).

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 10 décembre 2026 | Définition du contact : rayon de perception, jamais le partage de case ; corridor d'une case de large inchangé (§4) | décision du propriétaire du 10 décembre 2026 (REV-03 R6) |
| 18 décembre 2026 | Application unique du mur (tick 0) et du corridor (tick 5 000) vérifiée sur le pack réel (§11) ; perception et occlusion non touchées | REV-147, lot B des expériences |

## 11. Vérifications du 18 décembre 2026 (REV-147)

Test `ExperimentPerturbationTests.E7WallAndCorridor_ApplyOnceWithExpectedTicksParametersAndBlocks`
(`syne/Simulation.Console.Tests`), pack réel `prism/content/e7-cooperation-conflict/`, graine monde
1701, de 0 à 5 001 ticks :

- **Règles compilées** : `isolation-wall` tick 0, `fill`, `stone`, `x = 128`, `y = 0..255`,
  `z = 0..63` ; `corridor-opening` tick 5 000, `clear`, `stone`, `x = 128`, `y = 96..159`,
  `z = 0..63`. La surcouche `e7-cooperation-conflict.json` porte bien `maxSendsPerTick = 2`,
  `maxReceivesPerTick = 2`, `groups.enabled = true`, `minGroupSize = 3`,
  `shuffleSpawnAssignment = true`.
- **Tick 0** : un événement `perturbation_applied` id `isolation-wall`, `mode = fill`,
  `blocksChanged = 16384` (1 × 256 × 64) ; l'instantané porte 16 384 blocs de pierre sur `x = 128`.
- **Ticks 1 à 4 999** : aucun autre événement ; à 4 999 le mur est intact (16 384 blocs, dont les
  4 096 du futur corridor).
- **Tick 5 000** : un événement `perturbation_applied` id `corridor-opening`, `mode = clear`,
  `blocksChanged = 4096` (1 × 64 × 64) ; il reste 12 288 blocs de pierre sur `x = 128`, et 0 dans
  le corridor.
- **Tick 5 001** : aucun nouvel événement ; total sur la boucle : exactement 2 événements, un par
  perturbation, aux ticks attendus.
- **Durée** : 5 002 ticks en 7,24 s (test complet 10 s).

Aucune règle de perception ni d'occlusion du mur n'a été modifiée. Le test vérifie l'application des
blocs et des événements, pas le caractère infranchissable du mur pour les agents (voir §10). Aucun
test PRISM existant ne couvrait les perturbations avant ce test.
