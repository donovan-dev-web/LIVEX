# Protocoles d'expérience LIVEX — phase 1 (préparation)

> **État.** Aucun run exécuté. Les protocoles ne sont pas exécutables en l'état : voir [`EXECUTER-UN-PROTOCOLE.md`](EXECUTER-UN-PROTOCOLE.md).

**Statut global** : préparation seule. **Aucun run scientifique, aucune mesure et aucun test de campagne n'a été exécuté.**

**Mesure en V2.** E2 et E3 ne sont pas mesurables en V2 : ECHOS n'ingère pas les données nécessaires. Ce n'est pas un défaut à corriger, et aucun ticket ECHOS n'est ouvert. La refonte d'ECHOS avec ses mesures vient en V3 ; la V2 porte sur SYNE et PRISM. Les protocoles E2 et E3 restent en place, avec la mention de report.
**Références** : [roadmap d'alignement](../reviews/ROADMAP-ALIGNEMENT-LIVEX.md) (R5, REV-08 et REV-14 à REV-20), [backlog de revue](../reviews/BACKLOG-REVUE-LIVEX.md).

## Configuration de référence

La référence est **tous les modules actifs** : une simulation complète les active tous. Une
expérience est une **ablation** par rapport à cette configuration, jamais un assemblage de modules
séparés : chaque protocole déclare ce qu'il éteint ou abaisse, et pourquoi. Un module faux par
défaut dans le code n'est pas la référence : c'est un réglage à activer pour une simulation
complète.

Cette bibliothèque contient les protocoles **préenregistrables** des expériences prioritaires
préparées à ce stade : E1 (colonies), E2 (commerce), E3 (hiérarchies), E5 (résilience), E6
(économie) et E7 (coopération/conflit). E1 dispose de son pack PRISM à ressources distribuées
`livex_e1_colonies` (`prism/content/e1-colonies/`, REV-49, 18 décembre 2026) ; E4 reste différée
jusqu'aux mécanismes de population et de transmission intergénérationnelle.

Chaque protocole fixe :

- l'hypothèse et les variables indépendantes ;
- les profils exacts (surcouche SYNE, pack PRISM, version, `contentHash` mesuré) ;
- les métriques, leur source et la règle de décision ;
- les contrôles et ablations ;
- le nombre de graines (cinq), les horizons et le nombre d'agents ;
- les commandes de lancement et le manifeste des données exportées ;
- la procédure de rejeu ;
- ce qui reste **à faire** avant l'exécution : seuils numériques à préenregistrer, tests et
  fixtures synthétiques, campagne et mesures.

## Règles communes

- **Aucun seuil d'émergence n'est inventé ici.** La définition quantitative d'un résultat positif
  est une procédure : les seuils sont figés dans le protocole, puis recopiés tels quels dans le
  fichier de préenregistrement du paquet, **avant** le premier run. Tant qu'un seuil porte la
  mention *à faire*, l'expérience n'est pas exécutable comme preuve.
- **Un indice composite ECHOS n'est jamais une preuve à lui seul.** Les métriques citées sont
  indépendantes du score, ou explicitement marquées exploratoires.
- **Un résultat nul est publiable.** Le résultat positif visé (au moins une seed sur cinq) est un
  objectif de découverte, jamais une condition d'acceptation du code.
- **Provenance obligatoire** : build, plateforme, machine, profil, seed, `contentHash`, versions
  des composants et empreintes sont archivés par run.
- **Aucune campagne en phase 1.** Les commandes ci-dessous sont préparées et vérifiées plus tard,
  par l'agent de validation.

## Correspondance protocole ↔ fichiers

| Expérience | Surcouche SYNE | Pack PRISM (`packId`, version) | Horizon | Graines de base | Mesure réalisable en V2 |
| :-- | :-- | :-- | --: | :-- | :-- |
| E1 — Colonies | `configs/simulation/experiments/e1-colonies-no-group-system.json` (bras B : `e1-colonies-generic-group-system.json`) | `livex_e1_colonies` 0.1.0 (REV-49) | 10 000 | 1201–1205 | bloqué — fixtures d'inférence, seuils et packs de contrôle |
| E2 — Commerce | `configs/simulation/experiments/e2-trade-specialized.json` (ablation : `e2-trade-no-communication.json`) | `livex_e2_trade` 0.1.0 | 50 000 | 4201–4205 | non — données absentes côté ECHOS, reportée en V3 ; tentative comportementale : chaîne offre → règlement absente, blocage d'arbitrage consigné (REV-147) |
| E3 — Hiérarchies | `configs/simulation/experiments/e3-identical-initial-traits.json` | `livex_minimal` 0.1.0 | 10 000 | 3201–3205 | non — données absentes côté ECHOS, reportée en V3 |
| E5 — Résilience | `configs/simulation/experiments/e5-resilience.json` | `livex_e5_resilience` 0.1.0 (contrôle : `livex_e5_resilience_control`) | 50 000 | 5201–5205 | bloqué — application unique et absence de source résiduelle testées (REV-147) ; seuils, fixtures et campagne |
| E6 — Économie | `configs/simulation/experiments/e6-economy-scarce.json` | `livex_e6_economy` 0.1.0 (contrôle : `livex_e6_economy_abundant`) | 50 000 | 6201–6205 | bloqué — surcouche et contrôle de saturation testés (REV-147) ; seuils, fixtures et export |
| E7 — Coopération/conflit | `configs/simulation/experiments/e7-cooperation-conflict.json` | `livex_e7_cooperation` 0.1.0 (contrôle : `livex_e7_cooperation_control`) | 10 000 | 7201–7205 | bloqué — application unique du mur et du corridor testée (REV-147) ; seuils, fixtures, occlusion du mur et campagne |

La colonne « Mesure réalisable en V2 » prend trois valeurs : **oui** (les données existent côté ECHOS), **non** (ECHOS n'ingère pas les données ; mesure reportée en V3) et **bloqué** (un prérequis manque : pack, seuils, tests ou fixtures). Aucun protocole n'est à **oui** à ce jour.

**Surcouches (REV-146, 18 décembre 2026).** Les huit surcouches E1 à E7 tournent sur la pile
complète et activent toutes `world.shuffleSpawnAssignment = true` (permutation des places
d'apparition tirée de la graine de campagne, absente par défaut dans le moteur). E1 (les deux
bras) et E3 déclarent `groups.coPresenceTrust` à `enabled = true`, `radius = 6.0`,
`bonusPerTick = 0.08`, `ceiling = 0.5` ; E2 active explicitement `agents.actions.plans` et
`agents.actions.inventory` (REV-51).

**Tests des mécanismes (REV-147, 18 décembre 2026).** Sur les packs réels et sans modifier PRISM :
E5 (graine 1501, 2 688 blocs d'eau avant, événement `drought` unique au tick 10 000, 0 bloc d'eau
après, reprise au tick 10 000 sans rejeu) ; E7 (graine 1701, mur tick 0 `fill` 16 384 blocs,
corridor tick 5 000 `clear` 4 096 blocs, 12 288 blocs de mur restants, 2 événements exactement) ;
E6 (surcouche 0.6 / 0.8 / seuil 45, abondant ×4 par objet et 800 poids pour 2 000 de capacité
cumulée, 432 unités générées contre 108) ; E2 (tentative courte : `Trade` évalué 29 fois, jamais
retenu, 0 offre, 0 règlement, blocage d'arbitrage consigné dans `E2-COMMERCE.md` §11).

Les packs PRISM vivent sous `prism/content/<dossier>/`. Le Launcher les sélectionne par
`world.packId` et `world.packVersion` sous le répertoire `content/` de l'installation de
`prism-host`; un pack absent ou ambigu fait échouer le run explicitement.

## Prérequis techniques à vérifier (à faire)

- Compiler les packs et confirmer les `contentHash` ci-dessus avec :
  `dotnet run --project prism/Prism.Host -- --content-hash prism/content/<dossier>`.
- Vérifier que les packs d'expérience sont bien déployés sous `content/` par la chaîne de
  publication (aujourd'hui seule l'installation du pack minimal est décrite).
- Vérifier la présence des champs de métriques cités dans chaque protocole sur un run technique
  court (hors campagne scientifique).
- Écrire les fixtures synthétiques des calculs et exports ECHOS, puis figer les seuils.

## Documents

- [E1 — Colonies](E1-COLONIES.md)
- [E2 — Commerce](E2-COMMERCE.md)
- [E3 — Hiérarchies](E3-HIERARCHIES.md)
- [E5 — Résilience](E5-RESILIENCE.md)
- [E6 — Économie](E6-ECONOMIE.md)
- [E7 — Coopération/conflit](E7-COOPERATION-CONFLIT.md)
