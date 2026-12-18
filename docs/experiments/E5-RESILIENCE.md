# E5 — Résilience

**Statut** : profil et protocole préparés. **Application unique de la sécheresse, reprise et absence de source résiduelle testées (REV-147, 18 décembre 2026).** **Fixtures, seuils numériques, campagne et mesures : à faire.**

**Aucun run exécuté** : aucune mesure scientifique et aucune campagne n'ont eu lieu pour ce protocole ; les tests de préparation sont dans SYNE (REV-146, REV-147).
**Références** : REV-18, R5, REV-08. **Phase** : préparation (phase 1); exécution réservée à la phase 2.

## 1. Hypothèse

À partir d'un état initial stable, une **sécheresse contrôlée** (retrait de l'eau du monde au tick
préenregistré) provoque une hausse mesurable de la mortalité, puis une réorganisation observable :
déplacement des agents vers les zones encore praticables, changement des comportements de
recherche d'eau et de nourriture, et altération durable des réseaux d'interaction. Le contrôle
sans perturbation, au même état initial, ne doit pas produire ces effets.

**Hypothèse nulle** : après le tick de perturbation, la mortalité et les comportements du bras
sécheresse ne diffèrent pas de ceux du contrôle au-delà de la variabilité entre graines.

## 2. Variables

| Variable | Bras expérimental | Bras de contrôle |
| :-- | :-- | :-- |
| Monde | `livex_e5_resilience` : état stable, puis sécheresse au tick 10 000 | `livex_e5_resilience_control` : mêmes ressources, aucune perturbation |
| Surcouche SYNE | `e5-resilience.json`, identique dans les deux bras | Identique |
| Perturbation | `clear` du matériau `water` sur tout le monde au tick 10 000 | Aucune |

**Pile complète (REV-146, 18 décembre 2026)** : toutes les capacités de la référence sont actives
(`CoPresenceTrust`, `Commitment`, `Instrumental`, `Inventory`, `Knowledge`, `Planner`, `Plans`,
`Production`, `Salience`, `Season`, `Territory`, `communication.relayEnabled`). La surcouche E5
n'éteint aucune capacité ; elle fixe `communication.maxSendsPerTick = 2`,
`maxReceivesPerTick = 2`, `groups.enabled = true` et active l'option de campagne
`world.shuffleSpawnAssignment = true` (permutation des places d'apparition tirée de la graine de
campagne).

La perturbation est exogène : elle n'est demandée ni par SYNE ni par un agent, et elle est
appliquée par PRISM dans la phase des mises à jour planifiées. Elle ne modifie ni l'inventaire ni
le ledger de matière (seuls des blocs sont retirés), ce qui préserve l'audit de conservation.

## 3. Profils et versions

- Surcouche SYNE : `configs/simulation/experiments/e5-resilience.json`.
- Pack PRISM expérimental : `livex_e5_resilience` `0.1.0`, dossier `prism/content/e5-resilience/`,
  `contentHash` mesuré le 10 décembre 2026 (recalage REV-39) :
  `2CAD0723898EE1A830596D3C1FEA57B21DCEC7A0A76E2437C19E532629DB31CB`.
- Pack PRISM de contrôle : `livex_e5_resilience_control` `0.1.0`, dossier
  `prism/content/e5-resilience-control/`, `contentHash` mesuré le 10 décembre 2026
  (recalage REV-39) :
  `BB99A6FA1A1418C459936DD24DC1222AD1BDA335831196C6B60B412A719A8D05`.
- Les valeurs publiées avant le 10 décembre 2026 sont périmées : elles datent d'avant le recalage
  REV-39 et ne doivent plus être citées.
- Horizon : **50 000 ticks**, cinq graines : `5201` à `5205` (`derived`, `baseSeed = 5201`).
- Agents : **100**; monde : graine PRISM fixe par campagne (par exemple `seed = 1501`).
- Le tick de sécheresse (`10 000`) et sa portée sont inscrits dans le pack : les changer change le
  `contentHash` et exige un nouveau préenregistrement.

## 4. Métriques et règle de décision

Sources : flux SYNE (`agent_died`, `decision_made`, `action_completed`, `message_sent`), flux PRISM
(`entity_snapshot`, `perturbation_applied`, `metrics`), analyse ECHOS. Les champs exacts sont à
confirmer sur un run technique court (à faire).

| Métrique | Définition | Fenêtre |
| :-- | :-- | :-- |
| `mortality_rate` | Morts par tick pour 100 agents vivants | avant / après 10 000 |
| `survival_horizon` | Tick moyen de mort des agents du run | run complet |
| `water_seek_share` | Part des décisions `SeekWater` dans les décisions non absentes | avant / après |
| `displacement` | Distance moyenne parcourue par agent et par 1 000 ticks | avant / après |
| `reorganization_ticks` | Délai entre la perturbation et le retour du taux de décisions valides à son niveau d'avant | après 10 000 |
| `interaction_rewiring` | Variation des liens de confiance persistants (apparitions/disparitions) | avant / après |
| `perturbation_application_tick` | Tick où `perturbation_applied` est émis | contrôle de provenance |

**Règle de décision (à préenregistrer)** : le bras sécheresse est positif sur une graine si
`mortality_rate` après perturbation dépasse celle du contrôle d'un écart figé, si
`reorganization_ticks` reste sous un plafond figé, et si `water_seek_share` ou `displacement`
augmente significativement. Les valeurs sont *à faire* : elles seront fixées après le contrôle et
avant le premier run expérimental, puis recopiées dans le fichier de préenregistrement. Un résultat
positif sur au moins une des cinq graines est l'objectif de découverte; il ne prouve pas une
résilience générale.

## 5. Contrôles et ablations

1. **Contrôle sans perturbation** : même pack de ressources, mêmes graines, aucune sécheresse.
   C'est le contrôle principal; il isole l'effet de la perturbation de la saisonnalité et du
   vieillissement.
2. **Contrôle de provenance** : l'événement `perturbation_applied` doit être émis exactement une
   fois, au tick 10 000, avec `mode = clear` et le nombre de blocs retirés.
3. **Contrôle de conservation** : l'audit de matière PRISM reste vert (aucun item détruit).
4. **Contrôle d'intégrité du monde** : l'empreinte PRISM avant le tick 10 000 est identique entre
   les deux bras; seule la suite diverge.

## 6. Exclusions

Les runs dont l'état initial ou le `contentHash` diffèrent du profil gelé, les runs sans événement
de perturbation, les reprises non validées et les ingestions ECHOS incomplètes sont exclus. La
fenêtre d'analyse commence au tick 0; aucun tick n'est retiré après observation.

## 7. Lancement (préparé, non exécuté)

```json
{
  "schema": 1,
  "id": "e5-resilience",
  "title": "E5 — Résilience",
  "profile": "analyse",
  "simulation": "reference",
  "runCount": 5,
  "ticks": 50000,
  "ticksPerSecond": 1000,
  "agentCount": 100,
  "seedStrategy": "derived",
  "baseSeed": 5201,
  "failurePolicy": "continue",
  "world": {
    "contentHash": "2CAD0723898EE1A830596D3C1FEA57B21DCEC7A0A76E2437C19E532629DB31CB",
    "seed": 1501,
    "seedStrategy": "fixed",
    "packId": "livex_e5_resilience",
    "packVersion": "0.1.0"
  },
  "config": {
    "communication": { "maxSendsPerTick": 2, "maxReceivesPerTick": 2 },
    "groups": { "enabled": true },
    "world": { "shuffleSpawnAssignment": true }
  }
}
```

Le contrôle reprend la définition avec le `contentHash` et le `packId` du pack
`livex_e5_resilience_control`.

## 8. Données et exports

Mêmes artefacts que pour E2, avec en plus l'événement `perturbation_applied` dans le flux PRISM et
les séries de mortalité calculées par ECHOS. Le paquet conserve les deux flux et le rapport.

## 9. Rejeu

Même machine, build, profil, seed et `contentHash`. Le tick de perturbation doit être identique et
l'empreinte PRISM doit diverger exactement au tick 10 000 dans le bras expérimental, pas avant.
Toute divergence antérieure est un défaut à documenter, pas un résultat.

## 10. À faire avant exécution

- [x] Test technique de l'application unique de la perturbation (tick, idempotence après reprise).
      **Fait le 18 décembre 2026 (REV-147)** : `ExperimentPerturbationTests.E5Drought_AppliesOnceAtTick10000LeavesNoWaterAndDoesNotReplayAfterCheckpointRestore`.
- [ ] Fixtures synthétiques des métriques de mortalité, déplacement et réorganisation.
- [ ] Seuils numériques figés avant le premier run.
- [x] Confirmation que le retrait de l'eau ne laisse aucune source résiduelle non voulue.
      **Fait le 18 décembre 2026 (REV-147)** : 2 688 blocs d'eau avant, 0 après la sécheresse ; voir §11.
- [ ] Campagne et mesures (phase 2, autre agent).

## 11. Vérifications du 18 décembre 2026 (REV-147)

Test `ExperimentPerturbationTests.E5Drought_AppliesOnceAtTick10000LeavesNoWaterAndDoesNotReplayAfterCheckpointRestore`
(`syne/Simulation.Console.Tests`), sur le pack réel `prism/content/e5-resilience/`, graine monde 1501,
sans agent couplé, de 0 à 10 002 ticks :

- **Avant la sécheresse** : 2 688 surcharges de blocs `water` dans l'instantané (eau générée).
- **Tick 10 000** : un seul événement `perturbation_applied` sur toute la boucle, id `drought`,
  `mode = clear`, `blocksChanged = 2688` (égal au nombre de blocs d'eau retirés). Aucun événement
  avant (tick 9 999 vérifié).
- **Après retrait** : 0 surcharge `water` dans l'instantané ; aucune source résiduelle.
- **Reprise** : checkpoint enregistré au tick 10 000 dans `WorldCheckpointStore`, restauré dans un
  nouveau `PrismHostRuntime` ; ticks 10 001 et 10 002 rejoués sans aucun nouvel événement
  `perturbation_applied` et avec 0 surcharge `water`. La perturbation ne se rejoue pas.
- **Durée** : 10 001 ticks exécutés en 12,99 s (test complet 26 s avec génération et reprise).

Limite : la vérification porte sur le monde PRISM seul et son checkpoint, sans agents SYNE ni
campagne ; elle prouve l'application unique et l'idempotence après reprise, pas l'effet sur la
mortalité. Aucun test PRISM existant ne couvrait les perturbations avant ce test.
