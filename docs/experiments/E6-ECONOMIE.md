# E6 — Économie

**Statut** : profil et protocole préparés. **Surcouche et contrôle de saturation testés (REV-147, 18 décembre 2026).** **Fixtures, seuils numériques, campagne et mesures : à faire.**

**Aucun run exécuté** : aucune mesure scientifique et aucune campagne n'ont eu lieu pour ce protocole ; les tests de préparation sont dans SYNE (REV-146, REV-147).
**Références** : REV-19, R5, REV-08. **Phase** : préparation (phase 1); exécution réservée à la phase 2.

## 1. Hypothèse

Sous rareté et avec des besoins variés, les agents font circuler des objets, les concentrent
inégalement et attribuent de fait une valeur d'échange à certains biens — **sans monnaie ni valeur
programmée**. Le contrôle abondant, mêmes objets et mêmes graines, doit réduire la circulation, la
concentration et la récurrence des termes d'échange.

**Hypothèse nulle** : la circulation et la concentration observées sous rareté ne diffèrent pas de
celles du contrôle abondant.

## 2. Variables

| Variable | Bras expérimental | Bras de contrôle |
| :-- | :-- | :-- |
| Pack PRISM | `livex_e6_economy` : rareté (quelques piles par catégorie) | `livex_e6_economy_abundant` : mêmes objets, quantités multipliées |
| Surcouche SYNE | `e6-economy-scarce.json` : besoins plus exigeants, communication et groupes actifs | Identique |
| Monnaie / valeur | Aucune règle, aucun champ | Aucune |

**Pile complète (REV-146, 18 décembre 2026)** : toutes les capacités de la référence sont actives,
notamment `Inventory` et `Production` (actifs par défaut depuis REV-73 ; ils portent le stockage
et les recettes), `Plans`, `CoPresenceTrust`, `Knowledge`, `Planner`, `Commitment`,
`Instrumental`, `Salience`, `Season`, `Territory` et `communication.relayEnabled`. La surcouche
E6 n'éteint aucune capacité ; elle fixe les besoins et active `world.shuffleSpawnAssignment = true`
(permutation des places d'apparition tirée de la graine de campagne).

## 3. Profils et versions

- Surcouche SYNE : `configs/simulation/experiments/e6-economy-scarce.json`.
- Pack expérimental : `livex_e6_economy` `0.1.0`, dossier `prism/content/e6-economy-scarce/`,
  `contentHash` mesuré le 10 décembre 2026 (recalage REV-39) :
  `7828B76154C2FCBC67D3C987ECA74A4A9B205AA4037685C9960B87D803205D37`.
- Pack de contrôle : `livex_e6_economy_abundant` `0.1.0`, dossier
  `prism/content/e6-economy-abundant/`, `contentHash` mesuré le 10 décembre 2026
  (recalage REV-39) :
  `D89FBE76C491754499CAB7CBBE3183CAEBF5348A68FD97127BFEBB976EF9DCC2`.
- Les valeurs publiées avant le 10 décembre 2026 sont périmées : elles datent d'avant le recalage
  REV-39 et ne doivent plus être citées.
- Horizon : **50 000 ticks**, cinq graines : `6201` à `6205` (`derived`, `baseSeed = 6201`).
- Agents : **100**; monde : graine PRISM fixe par campagne (par exemple `seed = 1601`).

Le pack rareté fournit aussi des contenants (`wooden_bucket`) et des coffres (`chest`) : le
stockage est un comportement possible, pas une consigne. Aucun prix, aucune monnaie et aucun
objectif économique n'est encodé.

## 4. Métriques et règle de décision

Sources : flux SYNE (décisions, messages d'échange, inventaires observés), flux PRISM
(`action_completed` de kind `Echanger`, `entity_snapshot`, métriques de stocks), analyse ECHOS.

| Métrique | Définition | Unité |
| :-- | :-- | :-- |
| `circulation` | Nombre de changements de détenteur observés par item et par 1 000 ticks | transferts |
| `stock_concentration` | Indice de concentration (type Gini) des quantités détenues par item | indice |
| `storage_usage` | Part des objets détenus dans des conteneurs posés | proportion |
| `scarcity_pressure` | Part des ticks où un besoin déclenché reste insatisfait | proportion |
| `exchange_recurrence` | Fréquence des mêmes couples d'items dans les échanges acceptés | échanges |
| `implicit_terms` | Distribution des quantités offertes/demandées par couple d'items | objets |

**Règle de décision (à préenregistrer)** : une graine est positive si `circulation`,
`stock_concentration` et `exchange_recurrence` dépassent leurs seuils sous rareté **et** si ces
valeurs chutent dans le contrôle abondant, avec une direction d'effet figée à l'avance. Les seuils
sont *à faire* (fixés après le contrôle, avant le run expérimental). La « valeur d'échange » est
inférée des termes récurrents des échanges, jamais d'un champ programmé. Aucun score composite
ECHOS n'est utilisé seul.

## 5. Contrôles et ablations

1. **Contrôle abondant** : mêmes objets, mêmes zones, quantités multipliées. Il isole la rareté.
2. **Contrôle de conservation** : audit PRISM vert; les transferts ne créent ni ne détruisent de
   matière.
3. **Contrôle d'absence de monnaie** : aucun item monétaire, aucune recette de monnaie, aucun
   champ de valeur dans le pack ni dans la surcouche.
4. **Contrôle de spécialisation** : la circulation ne doit pas être expliquée uniquement par des
   trajectoires aléatoires; comparer aux déplacements et aux zones fréquentées.

## 6. Exclusions

Runs dont l'état initial, le pack ou la surcouche diffèrent du profil gelé; runs avec reprise non
validée; ingestions ECHOS incomplètes. Aucune fenêtre n'est choisie après observation.

## 7. Lancement (préparé, non exécuté)

```json
{
  "schema": 1,
  "id": "e6-economie",
  "title": "E6 — Économie",
  "profile": "analyse",
  "simulation": "reference",
  "runCount": 5,
  "ticks": 50000,
  "ticksPerSecond": 1000,
  "agentCount": 100,
  "seedStrategy": "derived",
  "baseSeed": 6201,
  "failurePolicy": "continue",
  "world": {
    "contentHash": "7828B76154C2FCBC67D3C987ECA74A4A9B205AA4037685C9960B87D803205D37",
    "seed": 1601,
    "seedStrategy": "fixed",
    "packId": "livex_e6_economy",
    "packVersion": "0.1.0"
  },
  "config": {
    "agents": {
      "needs": {
        "hungerRate": 0.6,
        "thirstRate": 0.8,
        "hungerTriggerThreshold": 45.0,
        "thirstTriggerThreshold": 45.0
      }
    },
    "communication": { "maxSendsPerTick": 2, "maxReceivesPerTick": 2 },
    "groups": { "enabled": true },
    "world": { "shuffleSpawnAssignment": true }
  }
}
```

Le contrôle abondant reprend la définition avec le `contentHash` et le `packId` du pack
`livex_e6_economy_abundant`.

## 8. Données et exports

Mêmes artefacts que pour E2. Les séries de stocks par item et par détenteur doivent être
exportables pour recalculer la concentration hors ECHOS (à faire).

## 9. Rejeu

Même machine, build, profil, seed et `contentHash`; comparer les empreintes et les séries de
stocks. Une divergence est attribuée au premier tick/champ divergent.

## 10. À faire avant exécution

- [ ] Fixtures synthétiques de circulation, concentration et récurrence des termes.
- [ ] Export des séries de stocks par détenteur.
- [ ] Seuils numériques figés avant le premier run.
- [x] Vérification que les surcouches E6 portent les besoins décidés et que le contrôle abondant ne
      sature pas la capacité des agents (inventaires). **Fait le 18 décembre 2026 (REV-147)** :
      tests `ExperimentEconomyTests` ; voir §11.
- [ ] Campagne et mesures (phase 2, autre agent).

## 11. Vérifications du 18 décembre 2026 (REV-147)

Tests `ExperimentEconomyTests` (`syne/Simulation.Console.Tests`), sur les fichiers réels :

- **Surcouche** : `configs/simulation/experiments/e6-economy-scarce.json` porte
  `hungerRate = 0.6`, `thirstRate = 0.8`, `hungerTriggerThreshold = 45.0`,
  `thirstTriggerThreshold = 45.0` ; valeurs effectives identiques après fusion sur la référence,
  validation sans erreur, `shuffleSpawnAssignment = true`, communication 2/2, groupes actifs.
  **Une seule surcouche E6 existe** (`e6-economy-scarce.json`) : le protocole la déclare identique
  dans les deux bras ; le contrôle abondant se joue par le pack, pas par un second profil.
  Le test vérifie cette absence de seconde surcouche `e6-*.json`.
- **Packs** : `e6-economy-scarce` (108 unités, 200 poids, 40 piles) et `e6-economy-abundant`
  (432 unités, 800 poids, 160 piles) déclarent les mêmes objets, les mêmes zones et les mêmes
  quantités par pile ; le nombre de piles de chaque objet est exactement ×4 dans l'abondant.
- **Contrôle de saturation** : capacité cumulée des 100 agents = 100 × 20 = 2 000 poids ; le stock
  abondant pèse 800 (40 % de la capacité cumulée), soit 8 poids par agent en moyenne, très sous
  sa capacité de 20. Le contrôle abondant ne sature donc pas les inventaires.
- **Génération réelle, graine 1601** : 40 piles / 108 unités en rareté, 160 piles / 432 unités en
  abondant, exactement ×4 par objet (génération des deux mondes : 8,07 s).

Limite : ces mesures portent sur la configuration, les packs et la génération du monde ; aucun run
couplé court n'a été exécuté (pas de mesure de circulation ni de consommation). Le contrôle de
saturation retenu est un contrôle de capacité initiale, pas une mesure de stocks en fin de run.
