# E1 — Colonies

**Statut** : protocole rédigé, **pack PRISM `livex_e1_colonies` disponible** (REV-49, 18 décembre 2026, `contentHash` `3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90`). **Surcouches prêtes (REV-146, 18 décembre 2026)** : `coPresenceTrust` déclaré dans les deux bras, permutation des places d'apparition active, dispersion et confiance testées. **Fixtures, seuils numériques, packs de contrôle, campagne et mesures : à faire.**

**Aucun run exécuté** : aucune mesure scientifique et aucune campagne n'ont eu lieu pour ce protocole ; les tests de préparation sont dans SYNE (REV-146).
**Références** : REV-14, R5, REV-08. **Phase** : préparation (phase 1); exécution réservée à la phase 2.

## 1. Hypothèse

Des agents dotés des mêmes règles, **sans communication** et sans consigne de regroupement,
forment des **colonies** durables autour de ressources distribuées : des ensembles d'agents qui
restent proches, se déplacent ensemble et persistent dans le temps. Le mécanisme attendu est
générique : la nourriture et l'eau sont dispersées, la survie pousse les agents à rester près
d'une source, et la co-présence suffit à faire apparaître des ensembles stables.

Deux bras : **A** sans `GroupSystem` (aucune notion de groupe dans le moteur), **B** avec
`GroupSystem` actif. La communication est coupée dans les deux bras : aucune colonie ne peut
résulter d'un échange de messages.

**Hypothèse nulle** : le nombre et la durée des colonies du bras A ne dépassent pas ceux d'un
monde où les ressources sont concentrées en un point, ou les ensembles observés ne sont pas plus
stables qu'un regroupement produit par le seul déplacement aléatoire.

## 2. Variables

| Variable | Bras A (sans groupes) | Bras B (avec groupes) |
| :-- | :-- | :-- |
| Monde | `livex_e1_colonies` : ressources distribuées (à créer) | Même monde, même graine |
| Surcouche SYNE | `e1-colonies-no-group-system.json` | `e1-colonies-generic-group-system.json` |
| `groups.enabled` | `false` | `true` |
| Confiance par co-présence | Active (configuration complète) | Active (identique) |
| Communication | `maxSendsPerTick = 0`, `maxReceivesPerTick = 0`, `relayEnabled = false` | Identique |
| Traits | Par défaut (hétérogènes) | Identique |

Les deux bras partent de la **configuration complète**. La seule variable qui change est
`groups.enabled`. La communication coupée est une **ablation déclarée**, identique dans les deux
bras : sans elle, une colonie pourrait naître d'un message.

Variables dépendantes : nombre de colonies stables, taille, durée de vie, stabilité des
adhésions, recouvrement avec les zones de ressources, et — bras B seulement — accord entre les
colonies inférées par ECHOS et les groupes du moteur.

## 3. Profils et versions

- Surcouche SYNE, bras A : `configs/simulation/experiments/e1-colonies-no-group-system.json`.
- Surcouche SYNE, bras B : `configs/simulation/experiments/e1-colonies-generic-group-system.json`.
- Pack PRISM : `livex_e1_colonies` `0.1.0`, sous `prism/content/e1-colonies/`, scellé le
  18 décembre 2026 (REV-49) ; `contentHash` :
  `3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90` (relu par
  `prism-host --content-hash`, épinglé par `E1ColoniesPackTests.E1PackIsSealed`). Aucun autre
  pack n'est touché.
- Horizon : **10 000 ticks**, cinq graines : `1201` à `1205` (`derived`, `baseSeed = 1201`).
- Agents : **100**; monde : graine PRISM fixe par campagne (`seed = 1101`, proposition à valider
  par le propriétaire).

### 3.1 Prérequis manquant : le monde à ressources distribuées

Le pack minimal ne convient pas : l'eau et la nourriture y sont trop concentrées pour distinguer
une colonie d'un attroupement unique. Le pack `livex_e1_colonies` doit contenir :

- **au moins six zones de ressources** séparées par plus que la portée de perception (50 blocs),
  chacune avec de l'eau et une source de nourriture renouvelable ;
- **des sites d'apparition dispersés**, au moins un par zone, pour que le premier tick ne place
  pas tous les agents au même endroit ;
- **aucun chemin direct** qui rende toutes les zones équivalentes en distance ;
- **le groupe `updates` déclaré** (`enabled`, `randomTicksPerRegionPerTick`,
  `grassSpreadChancePermille`), comme l'exige REV-04 ;
- **des matériaux de surface** compatibles avec la pousse d'herbe si `updates.enabled = 1` ;
- **aucun champ de groupe, de colonie ou de chef** : le monde ne code pas la réponse.

**Le pack est créé (REV-49, 18 décembre 2026).** `prism/content/e1-colonies/` reprend le contenu de
base du pack minimal (matériaux, objets, recettes — dont `stone_hoe`, `stone_pickaxe`,
`iron_pickaxe` —, gabarits, effets, croissance, tags) et déclare :

- `world.ponds` : `spacingRegions: 4`, `radius: 2` — mares de 13 colonnes sur une grille de
  64 blocs (centres distants de 64, au-delà de la portée de perception de 50) ; mesuré 13 à 15
  mares sur les graines 1101 et 1201 à 1205 ;
- `initialResources` : 18 champs sur la carte entière `[0, 0, 256, 256]` (aucune aire recentrée
  sur le site d'apparition) — 128 piles de 8 galettes, 64 piles de 8 blés crus, bois, pierre,
  charbon, minerai de fer ; 312 piles au total ;
- `updates` déclaré (`enabled: 1`, `randomTicksPerRegionPerTick: 3`,
  `grassSpreadChancePermille: 100`), avec `grass` et `dirt` ;
- aucun champ de colonie, de chef ou de groupe ; aucun outil ni aucune graine dans les piles
  initiales ; `wheat_seed` vient du minage de l'herbe (`chancePermille: 1000`).

Mesures sur la graine de campagne 1101 (et 1201 à 1205) : toutes les composantes de marche ont
une eau et une nourriture atteignables ; chaque mare a une pile de nourriture et de l'herbe
(source de graine) à 64 pas de marche au plus ; au moins 6 secteurs de 64 × 64 portent de la
nourriture. Tests : `prism/Prism.Content.Tests/E1ColoniesPackTests.cs` (validité, règles du
monde, outils et graines, loi sur les graines de campagne, distribution, scellement) et
`WorldComponentResourceLawTests` (graine 23, tous les packs).

**Sites, dispersion et territoires (décisions de Donovan du 18 décembre 2026, REV-146).**

- **Un seul site d'apparition PRISM par monde** : `SpawnSiteConfig.Count = 1`, constant moteur ;
aucun paramètre de pack ne le lit. Le pack ne promet donc pas un site par zone.
- **La dispersion vient de l'incarnation SYNE** : `PrismWorldGrid.PlanSpawns` choisit 100 colonnes
praticables à pas régulier, puis l'option de campagne `world.shuffleSpawnAssignment = true`
(active dans les surcouches E1 à E7) permute les cases entre agents avec la graine de campagne
(`--seed`, jamais la graine fixe du monde `--prism-seed`). Sans l'option, le plan canonique et
l'affectation restent inchangés. Mesure sur le pack E1, graine monde 1101 : **63 940 cases
d'apparition valides**, plan de 100 agents sur **16 secteurs 64 × 64 sur 16** ; avec permutation
graine 1201, mêmes cases, affectation modifiée (agent 1 : `(0,0,57)` → `(196,240,32)`). Test :
`ExperimentSpawnPlanTests.E1Incarnation_DispersesAgentsAcrossSectorsDeterministically`.
- **Aucune zone de territoire n'est déclarée** dans le pack ni dans la surcouche ; les territoires
restent **actifs comme observés** (`world.territories.enabled = true` par défaut, aucune zone).
- Le terrain garde ses reliefs, ses lacs et sa mer : les itinéraires entre mares ne sont pas des
chemins droits équivalents (aucun test dédié).

### 3.2 La confiance par co-présence fait partie de la configuration complète

La référence active tous les modules : `groups.coPresenceTrust` est donc **actif dans les deux
bras**. C'est lui qui fournit le lien de confiance quand la communication est coupée. Sans lui,
`GroupSystem` ne formerait aucun groupe et le bras B mesurerait zéro par construction.

Le bras A garde exactement la même configuration ; seule `groups.enabled` passe à `false`. La
confiance par co-présence continue d'y produire des liens, mais aucun `GroupSystem` ne les
regroupe : c'est la variable isolée.

**Valeurs validées par Donovan le 18 décembre 2026 (REV-146)** : `enabled = true`, `radius = 6.0`
blocs, `bonusPerTick = 0.08`, `ceiling = 0.5`. Elles sont déclarées explicitement dans les **deux**
surcouches E1 (`groups.coPresenceTrust`). Le seuil de liaison en vigueur est
`groups.trustThreshold = 0.3`.

Mesure courte sans campagne (`E1Overlay_CoPresenceTrustRisesBetweenNearbyAgentsAndCrossesTrustThreshold`) :
deux agents distants de 4 blocs, décroissance 0.9/tick, bonus de co-présence appliqué après
décroissance ; confiance 0.0800, 0.1520, 0.2168, 0.2751, **0.3276 au tick 5** (premier
franchissement de 0.3), plafond 0.5 atteint et symétrique ; un agent à 7 blocs reste à 0.0000
(rayon 6.0 effectif). Test de configuration : `ScientificProfileOverlayTests` lit le bloc brut et
les valeurs effectives après fusion.

## 4. Métriques et règle de décision

Sources : flux SYNE (`decision_made`, `action_completed`, `agent_died`, `group_formed`,
`group_dissolved`, `group_decision`), flux PRISM (`entity_snapshot`), positions reconstruites par
ECHOS. Les champs exacts sont à confirmer sur un run technique court (à faire).

### 4.1 Définition d'une colonie stable

Une colonie est **inférée des positions**, jamais lue dans un champ du moteur :

1. à chaque tick, un graphe de proximité relie deux agents vivants distants de **R = 20 blocs**
   au plus (liaison simple) ;
2. une composante connexe de **N = 5 agents** au moins est une colonie candidate ;
3. elle est **stable** si elle dure **D = 1 000 ticks** consécutifs et si, à chaque fenêtre de
   **W = 100 ticks**, l'indice de Jaccard entre ses membres au début et à la fin de la fenêtre
   vaut **au moins 0,8**.

*Propositions à valider par le propriétaire* : R = 20 blocs (motif : un groupe doit être plus
serré que la portée de perception de 50 blocs, sinon deux zones voisines fusionnent) ; N = 5
(motif : `MinGroupSize` vaut 3 dans `GroupSettings`, on garde une marge au-dessus du minimum du
moteur) ; D = 1 000 ticks (motif : 10 % de l'horizon, assez long pour exclure une rencontre) ;
W = 100 ticks (motif : 1 % de l'horizon, plus long que `ReviewIntervalTicks = 10`) ; Jaccard 0,8
(motif : tolère un départ et une arrivée sur cinq membres sans perdre l'identité du groupe).

| Métrique | Définition | Unité |
| :-- | :-- | :-- |
| `stable_colonies` | Nombre de colonies stables sur le run | colonies / run |
| `colony_size` | Nombre moyen de membres d'une colonie stable | agents |
| `colony_lifetime` | Durée moyenne d'une colonie stable | ticks |
| `colony_stability` | Jaccard moyen entre membres à W ticks d'intervalle | proportion |
| `colony_churn` | Entrées plus sorties, divisées par la taille moyenne | proportion / 1 000 ticks |
| `resource_overlap` | Part des membres à moins de 20 blocs d'une source d'eau ou de nourriture | proportion |
| `colonies_per_zone` | Nombre de colonies stables par zone de ressources | colonies / zone |
| `engine_group_agreement` | Jaccard entre colonies inférées et groupes `group_formed` (bras B) | proportion |

**Règle de décision (à préenregistrer)** : le bras A est positif sur une graine si
`stable_colonies ≥ 2`, si `colony_lifetime` atteint un plancher figé et si `resource_overlap`
dépasse un seuil figé. Le bras B est positif si `engine_group_agreement` atteint un seuil figé :
les groupes du moteur doivent retrouver les colonies inférées, pas les remplacer. Les seuils sont
*à faire* : ils seront mesurés sur le bras de contrôle puis figés avant le premier run. Un
résultat positif sur au moins une des cinq graines est l'objectif de découverte; il ne prouve pas
une formation de colonies générale.

## 5. Contrôles et ablations

1. **Ablation `GroupSystem`** : bras A contre bras B, même monde, mêmes graines, communication
   coupée dans les deux. Si le bras A forme des colonies stables sans le mécanisme de groupe,
   l'émergence vient du monde et des règles individuelles, pas du groupe.
2. **Contrôle de communication coupée** : `message_sent` doit rester à zéro dans les deux bras.
   Un seul message invalide le run.
3. **Contrôle de concentration** (à faire) : un pack où toutes les ressources sont en un point
   doit produire **une** colonie, pas plusieurs. Il exige un pack dédié.
4. **Contrôle de brassage** (à faire) : mêmes agents, ressources retirées, doit faire tomber
   `stable_colonies` à zéro. Il exige un pack dédié.
5. **Contrôle d'absence de consigne** : vérifier dans le pack et la surcouche qu'aucun champ ne
   nomme une colonie, un chef ou un point de rassemblement.
6. **Contrôle de conservation** : l'audit de matière PRISM reste vert sur chaque run.

## 6. Exclusions

Sont exclus : les runs où `message_sent` n'est pas nul, les ticks précédant le premier agent
vivant, les runs dont l'empreinte initiale diffère du profil gelé, les runs ayant subi une reprise
non validée, et les ingestions ECHOS incomplètes. Un run invalide est rapporté comme tel, jamais
corrigé a posteriori.

## 7. Lancement (préparé, non exécuté)

```json
{
  "schema": 1,
  "id": "e1-colonies",
  "title": "E1 — Colonies",
  "profile": "analyse",
  "simulation": "reference",
  "runCount": 5,
  "ticks": 10000,
  "ticksPerSecond": 1000,
  "agentCount": 100,
  "seedStrategy": "derived",
  "baseSeed": 1201,
  "failurePolicy": "continue",
  "world": {
    "contentHash": "3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90",
    "seed": 1101,
    "seedStrategy": "fixed",
    "packId": "livex_e1_colonies",
    "packVersion": "0.1.0"
  },
  "config": {
    "communication": { "maxSendsPerTick": 0, "maxReceivesPerTick": 0, "relayEnabled": false },
    "groups": {
      "enabled": true,
      "coPresenceTrust": { "enabled": true, "radius": 6.0, "bonusPerTick": 0.08, "ceiling": 0.5 }
    },
    "world": { "shuffleSpawnAssignment": true }
  }
}
```

Le bras A reprend exactement la même définition, `config.groups.enabled = false` près : la
confiance par co-présence reste active. Les deux surcouches activent `world.shuffleSpawnAssignment` :
la permutation des places d'apparition est tirée de la graine de campagne (`--seed`, 1201 à 1205),
distincte de la graine fixe du monde (`--prism-seed`, 1101).

## 8. Données et exports

Par run : `experiment.json`, `config.resolved.json`, `run.json`, `provenance.json`,
`stream.jsonl` SYNE, `data/prism/prism-read.jsonl` et son résumé, checkpoint PRISM de fin de run,
rapport ECHOS, séries de colonies inférées et matrices de co-présence. Le paquet `.livexp` scellé
est l'unité d'archive.

## 9. Rejeu

Rejouer une graine positive sur la **même machine, même build, même profil, même seed et même
`contentHash`**. Comparer tick, commandes, événements, positions et empreintes PRISM/SYNE au run
d'origine. Une divergence est attribuée au premier tick/champ divergent et archivée; aucune
généralisation avant confirmation indépendante.

## 10. À faire avant exécution

- [x] Créer le pack `livex_e1_colonies` (six zones, sites dispersés, `updates` déclaré), le
      compiler et mesurer son `contentHash`. **Fait le 18 décembre 2026 (REV-49)** :
      `prism/content/e1-colonies/`, `contentHash`
      `3E73410B2F6961B414F7FA09CF1845EBF5F2F0B93A10A1A3087C98638A2A7C90`, tests
      `E1ColoniesPackTests` (5) et loi des composantes (graine 23) verts en Release.
- [x] Porter le bloc `groups.coPresenceTrust` dans les **deux** surcouches et vérifier que la
      confiance franchit `groups.trustThreshold = 0.3` sous la décroissance en vigueur après
      REV-39. **Fait le 18 décembre 2026 (REV-146)** : valeurs `6.0 / 0.08 / 0.5`, franchissement
      au tick 5 (0.3276), test de configuration et mesure courte verts. Option de campagne
      `world.shuffleSpawnAssignment = true` activée dans les huit surcouches E1 à E7 ; dispersion
      E1 mesurée sur le pack (graine 1101) et testée.
- [ ] Tests et fixtures synthétiques de l'inférence de colonies (graphe de proximité, Jaccard).
- [ ] Seuils numériques figés dans un fichier de préenregistrement.
- [ ] Packs de contrôle (ressources concentrées, ressources retirées).
- [ ] Campagne et mesures (phase 2, autre agent).
