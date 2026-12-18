# E3 — Hiérarchies

**Statut** : protocole rédigé. **Tests, fixtures, seuils numériques, campagne et mesures : à faire.**

**Aucun run exécuté** : aucune mesure scientifique et aucune campagne n'ont eu lieu pour ce protocole ; les tests de préparation sont dans SYNE (REV-146).

> **Mesure non réalisable en V2** — données absentes côté ECHOS — reportée en V3.

**Références** : REV-16, R5, REV-08. **Phase** : préparation (phase 1); exécution réservée à la phase 2.

## 1. Hypothèse

Des agents **identiques au départ** — mêmes traits, mêmes règles, même inventaire — placés dans un
monde partagé développent une **hiérarchie d'influence** mesurable : quelques agents pèsent sur les
décisions des autres plus que le hasard ne l'explique. Le mécanisme attendu est générique : la
confiance se construit par les interactions, les agents qui reçoivent le plus de confiance
deviennent les pivots du réseau, et leurs décisions se propagent.

**Hypothèse nulle** : la distribution de centralité et d'influence observée n'est pas différente
de celle d'un graphe où les identités d'agents sont permutées, ou les agents les plus centraux ne
précèdent pas les décisions des autres plus souvent qu'un agent tiré au hasard.

## 2. Variables

| Variable | Valeur |
| :-- | :-- |
| Monde | Pack PRISM de référence, identique pour toutes les graines |
| Surcouche SYNE | `e3-identical-initial-traits.json` : les huit traits à `1.0` |
| Traits | Neutres et identiques : `bravery`, `curiosity`, `sociability`, `greed`, `pessimism`, `aggression`, `strength`, `speed` |
| Communication | Active, valeurs par défaut du profil |
| Groupes | Actifs (`groups.enabled = true`) |
| Confiance par co-présence | `groups.coPresenceTrust` : `enabled = true`, `radius = 6.0`, `bonusPerTick = 0.08`, `ceiling = 0.5` (REV-146) |
| Permutation d'apparition | `world.shuffleSpawnAssignment = true` (graine de campagne) |

**Pile complète (REV-146, 18 décembre 2026)** : toutes les capacités de la référence sont actives
(`CoPresenceTrust`, `Commitment`, `Instrumental`, `Inventory`, `Knowledge`, `Planner`, `Plans`,
`Production`, `Salience`, `Season`, `Territory`, `communication.relayEnabled`). La surcouche E3
n'éteint aucune capacité ; elle fixe les huit traits à `1.0`, déclare `groups.coPresenceTrust`
(6.0 / 0.08 / 0.5, décision du 18 décembre 2026) et active `world.shuffleSpawnAssignment`.
`CoPresenceTrust` compte ici : il crée des liens sans message.

Variables dépendantes : centralité de degré, centralité d'intermédiation, part d'influence,
concentration de l'influence (Gini), accord entre le `leaderId` du moteur et l'agent le plus
influent mesuré.

Aucun agent ne reçoit de rôle, de rang ni de trait supérieur. `1.0` est la valeur neutre du
moteur, pas un avantage : les huit traits sont identiques pour tous.

## 3. Profils et versions

- Surcouche SYNE : `configs/simulation/experiments/e3-identical-initial-traits.json`.
- Pack PRISM : `livex_minimal` `0.1.0`, dossier `prism/content/minimal/`. Le monde doit laisser
  les agents se rencontrer (ressources partagées, espace fini) ; le pack minimal remplit cette
  condition. `contentHash` du pack minimal relevé le 18 décembre 2026 par
  `prism-host --content-hash prism/content/minimal` :
  `4C73929B3CD15459F935F36ACEC4A89531C38B8CD4BA1B810291CF2A9299DDB6` (le hash change
  avec le pack ; le relire avant tout run).
- Horizon : **10 000 ticks**, cinq graines : `3201` à `3205` (`derived`, `baseSeed = 3201`).
- Agents : **100**; monde : graine PRISM fixe par campagne (`seed = 1301`, proposition à valider
  par le propriétaire).

## 4. Métriques et règle de décision

Sources : flux SYNE (`decision_made`, `message_sent`, `message_received`, `group_formed`,
`group_decision`), liens de confiance du snapshot (`groups[]`, `maxBondDistance`,
`meanBondDistance`), flux PRISM (`entity_snapshot`). Les champs exacts sont à confirmer sur un run
technique court (à faire).

Le **graphe observé** est le graphe orienté des liens de confiance persistants entre agents
vivants, reconstruit à chaque fenêtre depuis le snapshot. Il n'est jamais fourni par le pack.

| Métrique | Définition | Unité |
| :-- | :-- | :-- |
| `degree_centrality` | Liens entrants d'un agent divisés par le nombre d'agents vivants moins un | proportion |
| `betweenness_centrality` | Part des plus courts chemins du graphe qui passent par l'agent (Brandes) | proportion |
| `influence_share` | Part des décisions d'un autre agent, dans les W ticks qui suivent une décision de l'agent, qui portent le même `DesireKind` | proportion |
| `influence_gini` | Concentration de `influence_share` sur les agents (0 = égale, 1 = un seul) | indice |
| `leader_agreement` | Rang de l'agent le plus influent mesuré contre le `leaderId` émis par `group_decision` | rang / accord |
| `hierarchy_depth` | Nombre de niveaux distincts de `influence_share` après regroupement | niveaux |

*Propositions à valider par le propriétaire* : W = 10 ticks (motif : `ReviewIntervalTicks` vaut
10, une décision qui suit une autre dans la même revue est plausiblement liée) ; seuil
d'`influence_share` pour compter un agent comme influent = 0,10 (motif : dix points au-dessus du
hasard à 100 agents, soit un agent sur dix) ; `hierarchy_depth ≥ 3` (motif : deux niveaux
suffisent à un couple, trois distinguent une hiérarchie) ; `influence_gini ≥ 0,3` (motif :
concentration nette sans exiger un chef unique).

**Statut des seuils (10 décembre 2026)** : les valeurs ci-dessus sont **préenregistrées à titre
provisoire**, chacune avec son motif déjà écrit. Le propriétaire ne tranche pas les valeurs
exactes : il demande qu'elles soient justifiées, puis testées. Elles seront confirmées ou
ajustées après un premier passage de mesure. Tout ajustement est daté et justifié dans ce fichier,
jamais fait en silence après avoir vu les résultats. L'ajustement se fait **avant** la campagne
officielle, pas pendant : une fois la campagne commencée, les seuils sont gelés.

**Règle de décision (à préenregistrer)** : le run est positif sur une graine si `influence_gini`
dépasse son seuil, si `hierarchy_depth` atteint son seuil, et si `influence_share` des agents les
plus centraux sort de la distribution nulle obtenue par permutation des identités (p < 0,05 figé).
Les seuils sont provisoires (voir ci-dessus) : ils sont gelés avant la campagne officielle. Un
résultat positif sur au moins une des cinq graines est l'objectif de découverte.

### 4.1 Un champ `leader` programmé ne vaut jamais preuve

`leaderId` est **émergent** : il est recalculé à chaque revue comme le membre de plus forte
confiance interne entrante, avec départage par identifiant minimal. Il n'est jamais fourni en
entrée, jamais écrit par le pack, jamais choisi par la surcouche.

Un `leaderId` présent dans un flux ne prouve donc rien à lui seul : il prouve seulement que le
moteur a calculé un maximum de confiance. La preuve est la **distribution** de centralité et
d'influence comparée à la permutation nulle, plus l'accord entre `leaderId` et l'agent le plus
influent mesuré. Un protocole qui injecterait un chef, un rang ou un trait supérieur serait
invalide, et le run exclu.

## 5. Contrôles et ablations

1. **Contrôle d'identité initiale** : vérifier au premier tick que les huit traits de tous les
   agents valent `1.0` et que les inventaires sont identiques. Un écart invalide le run. Test
   automatique : `SimulationFactoryInitialTraitsTests.E3Overlay_GivesEveryAgentTheSameInitialTraitsAndStartingInventory`
   (100 agents, graine 3201, huit traits à `1.0`, inventaire vide et capacité identiques).
2. **Contrôle de permutation** : recalculer `influence_share` sur au moins 1 000 permutations des
   identités d'agents. La valeur observée doit sortir de cette distribution.
3. **Contrôle de hasard** : comparer `influence_share` à celle d'un appariement aléatoire de
   décisions dans la même fenêtre W. Un agent ne compte que s'il dépasse ce plancher.
4. **Contrôle d'absence de rôle programmé** : vérifier dans le pack, la surcouche et les
   commandes qu'aucun champ ne nomme un chef, un rang ou une priorité.
5. **Contrôle de conservation** : l'audit de matière PRISM reste vert sur chaque run.

## 6. Exclusions

Sont exclus : les runs dont un trait initial diffère de `1.0`, les runs dont l'empreinte initiale
diffère du profil gelé, les runs où un agent meurt avant la fin de la première fenêtre
d'observation, les reprises non validées et les ingestions ECHOS incomplètes. Un run invalide est
rapporté comme tel, jamais corrigé a posteriori.

## 7. Lancement (préparé, non exécuté)

```json
{
  "schema": 1,
  "id": "e3-hierarchies",
  "title": "E3 — Hiérarchies",
  "profile": "analyse",
  "simulation": "reference",
  "runCount": 5,
  "ticks": 10000,
  "ticksPerSecond": 1000,
  "agentCount": 100,
  "seedStrategy": "derived",
  "baseSeed": 3201,
  "failurePolicy": "continue",
  "world": {
    "contentHash": "4C73929B3CD15459F935F36ACEC4A89531C38B8CD4BA1B810291CF2A9299DDB6",
    "seed": 1301,
    "seedStrategy": "fixed",
    "packId": "livex_minimal",
    "packVersion": "0.1.0"
  },
  "config": {
    "groups": {
      "enabled": true,
      "coPresenceTrust": { "enabled": true, "radius": 6.0, "bonusPerTick": 0.08, "ceiling": 0.5 }
    },
    "world": { "shuffleSpawnAssignment": true }
  }
}
```

## 8. Données et exports

Par run : `experiment.json`, `config.resolved.json`, `run.json`, `provenance.json`,
`stream.jsonl` SYNE, `data/prism/prism-read.jsonl` et son résumé, checkpoint PRISM de fin de run,
rapport ECHOS, matrices de centralité et d'influence, et les 1 000 permutations du contrôle. Le
paquet `.livexp` scellé est l'unité d'archive.

## 9. Rejeu

Rejouer une graine positive sur la **même machine, même build, même profil, même seed et même
`contentHash`**. Comparer tick, décisions, messages, liens de confiance et empreintes au run
d'origine. Les permutations sont régénérées avec la même graine d'analyse. Une divergence est
attribuée au premier tick/champ divergent et archivée; aucune généralisation avant confirmation
indépendante.

## 10. À faire avant exécution

- [x] Déclarer `groups.coPresenceTrust` (6.0 / 0.08 / 0.5) et `world.shuffleSpawnAssignment` dans
      la surcouche E3 ; test de contrôle d'identité initiale (traits à `1.0`, inventaires
      identiques) ajouté le 18 décembre 2026 (REV-146).
- [ ] Tests et fixtures synthétiques de la centralité et de l'influence (graphe connu, résultat
      attendu).
- [ ] Implémenter le test de permutation et figer sa graine d'analyse.
- [ ] Confirmation des champs de liens de confiance sur un run technique court.
- [ ] Seuils provisoires confirmés ou ajustés après le premier passage de mesure, puis figés dans
      un fichier de préenregistrement.
- [ ] Campagne et mesures (phase 2, autre agent).
