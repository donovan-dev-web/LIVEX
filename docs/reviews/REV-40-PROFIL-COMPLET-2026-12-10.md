# REV-40 — Profil de simulation complète : ce qu'il fait réellement

**Date** : 10 décembre 2026. **Statut** : constat, aucun correctif.
**Profil** : `configs/simulation/full.json`. **Référence** : `configs/simulation/reference.json` (inchangée).
**Machine** : Windows, build Release. **Graine** : 7. **Horizon** : 500 ticks, pack minimal
(`livex_minimal` 0.1.0, `contentHash` `4001351F…`).

## 1. Objet

Savoir si « tous les modules actifs » est une configuration qui tourne. Ce rapport constate ; il ne
corrige rien. Aucune empreinte existante n'est touchée : le profil est nouveau, et les empreintes
citées ci-dessous sont des mesures du jour, pas des valeurs épinglées.

## 2. Ce que le profil active

Le profil part du profil de référence et allume les seize réglages que le moteur laisse à faux :

| Section | Réglage |
| :-- | :-- |
| `communication` | `relayEnabled`, `shareObservedFacts` |
| `groups` | `coPresenceTrust.enabled` |
| `world` | `events`, `obstacles` (+ `obstacleLayout`), `seasons.enabled`, `territories.enabled` (+ zones), `books.enabled` |
| `agents` | `knowledge.enabled` (+ deux recettes), `planner.enabled` |
| `agents.actions` | `plans`, `inventory`, `salience`, `commitments` |
| `agents.desires` | `instrumental.enabled`, `production.enabled` (+ objectif `stone_pickaxe`) |

`world.externalWorld` n'est pas activé : c'est un mode de couplage, pas un module.

Deux dépendances sont imposées par le validateur, et le profil les respecte :

- `agents.desires.production.enabled` sans objectif → refus, code 2 :
  « agents.desires.production.enabled exige au moins un objectif dans agents.desires.production.goals. »
- `agents.desires.instrumental.enabled` sans inventaire → refus, code 2 :
  « agents.desires.instrumental.enabled exige agents.actions.inventory.enabled : une réserve de
  nourriture n'existe pas sans inventaire. »

## 3. Ce qui refuse de démarrer

**Rien.** Le profil complet démarre, tourne 500 ticks et sort en code 0, sans exception et sans
avertissement. Deux exécutions successives donnent le même checksum : `0x18d6930bba9e13dd`.

## 4. Run autonome SYNE — 500 ticks, 100 agents

| Mesure | Complet | Référence |
| :-- | :-- | :-- |
| Code de sortie | 0 | 0 |
| Agents vivants | 100 | 100 |
| Trames de flux | 177 157 | 138 651 |
| Checksum d'état | `0x18d6930bba9e13dd` | `0xa43a54297a25b0a2` |
| `message_sent` / `message_received` | 35 717 / 40 386 | 11 500 / 26 125 |
| `group_formed` / `group_dissolved` | 12 / 11 | 13 / 13 |
| `group_decision` | 30 | 0 |
| `world.season_changed` | 1 (tick 360) | 0 |
| Décisions | `Produce` 28 139, `Socialize` 18 896, `Rest` 1 705, `Explore` 810, `Idle` 450 | `Socialize` 24 309, `Explore` 17 821, `Idle` 7 550, `Rest` 320 |
| Délibérations complètes | 34 663 / 50 000 | 5 000 / 50 000 |
| Interruptions | 261 | 0 |
| Agents ayant bougé | **0** | **0** |

Le run complet avance et produit plus d'événements que la référence. La saillance, les saisons, la
connaissance et le relais ont un effet mesurable.

**Aucun agent ne bouge, dans aucun des deux bras.** Ce n'est pas une régression du profil : depuis
SYNE-220 étape 3c, `ActionExecutor.MoveTowardDestination` ne fait plus rien — le déplacement est
calculé et exécuté côté PRISM. Un run SYNE seul ne peut donc pas répondre à « les agents bougent-ils ».

## 5. Run couplé — PRISM minimal, 100 agents, 10 ticks

| Mesure | Complet | Référence |
| :-- | :-- | :-- |
| Ticks | 10/10 OK | 10/10 OK |
| Esprits incarnés | 100/100 | 100/100 |
| Observations positionnées | 1 000 | 1 000 |
| Déplacements | **240** | **0** |
| Décisions | `Produce` 450, toutes ciblées | `Idle` 450 |
| Commandes émises | 104 | 0 |
| Empreinte couplée | `4ee2805ea91bd01f` | `f9b41feb1491b0d2` |
| Durée par tick | 100–200 ms | 3–116 ms |

En couplage, le profil complet fait bouger les agents et émet des commandes ; la référence reste
immobile. C'est le seul mode qui exerce réellement les modules.

Échecs observés côté PRISM sur ces 10 ticks : `action_failed:source_not_found` = 15,
`action_failed:path_not_found` = 3, `macro_step_completed` = 30, `macro_step_deferred` = 28,
`action_started` = 20, 18 cibles écartées, « refus durables : path_not_found=3, source_not_found=15 »,
et **0 chaîne de production terminée**.

## 6. Ce qui reste inerte en autonome

| Module | Constat | Cause probable |
| :-- | :-- | :-- |
| `books` | `books: []` au tick 500, aucun événement `world.book_*` | aucun désir ni action ne demande d'écrire ou de lire un livre |
| `territories` | `territories: []`, aucun événement de territoire | SYNE n'a plus de géométrie ; l'appartenance n'est jamais alimentée |
| `obstacles` | `obstacles: []` malgré `obstacles: true` et un layout fourni | même cause : le placement appartient au monde, absent en autonome |
| `world.events` | aucun événement de monde émis sur 500 ticks | aucun tirage d'événement ou aucun type d'événement branché |
| `plans`, `commitments` | aucune trace dans le flux ni l'instantané | pas d'événement dédié ; impossible de distinguer « inactif » de « sans déclencheur » |
| `planner` | aucun plan visible | pas d'événement dédié |
| `production` | 28 139 décisions `Produce`, toutes `executed`, delta d'énergie 0, aucun objet produit | l'exécution locale ne fait rien ; seule la commande PRISM agit |
| `instrumental` | pas de trace distincte de `Produce` | le désir se confond avec la production |

## 7. Ce qui est incohérent ou coûteux

1. **`Produce` se déclare « executed » sans rien produire** (autonome). Le flux ne distingue pas un
   succès d'un no-op. Priorité **P2**.
2. **Horizon 500 couplé non atteint** : 74 ticks en 295 s, durée par tick passée de 100–200 ms à
   2,7–7,8 s après une quarantaine de ticks, charge utile 719 Ko par tick. Avec `--export-stream`,
   le coût est de ~7 s par tick dès le début. Cause non établie ; hypothèse : les commandes et les
   cibles refusées s'accumulent. Priorité **P1** : c'est le seul obstacle à une campagne à 500 ticks.
3. **Production sans source** : la recette existe dans la connaissance, mais le pack minimal n'offre
   aucune source de `stone`. 15 `source_not_found` en 10 ticks, 0 chaîne terminée. Priorité **P1**.
4. **Le coût du tick couplé croît avec le nombre de ticks** alors que la charge utile décroît :
   signal d'un état qui grossit côté SYNE ou côté hôte. Priorité **P1**, lié au point 2.

## 8. Ce qui manque pour que « tous les modules actifs » soit une configuration réelle

1. Un run couplé de 500 ticks qui termine : traiter le coût croissant du tick (point 7.2).
2. Un pack où l'objectif de production a une source : sans elle, la production ne peut pas finir.
3. Un chemin d'action pour les livres : aucun désir ne demande d'écrire ou de lire.
4. Un chemin d'observation pour les territoires : les zones sont déclarées, l'appartenance n'est
   jamais alimentée.
5. Un emplacement d'obstacles en mode autonome, ou l'acceptation explicite que ce module n'existe
   qu'en couplage.
6. Un ou des événements pour `plans`, `planner`, `commitments`, `instrumental`, sans quoi leur effet
   est indémontrable.
7. Une distinction dans le flux entre « exécuté avec effet » et « exécuté sans effet ».
8. Une mesure du couplage complet à 500 agents, non faite ici.

## 9. Conclusion

« Tous les modules actifs » **démarre et tourne** : 500 ticks autonomes, 10 ticks couplés, aucune
exception, comportement déterministe. En couplage, le profil complet change réellement la
trajectoire : les agents bougent et émettent des commandes, la référence non.

Mais la configuration n'est pas encore *prouvée* : la moitié des modules allumés ne produit aucune
trace observable, la production ne termine pas sur le pack minimal, et l'horizon 500 n'est pas
atteint en couplage. Trois défauts P1 sont consignés, aucun corrigé.
