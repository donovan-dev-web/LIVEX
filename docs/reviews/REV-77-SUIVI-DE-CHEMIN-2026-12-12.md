# REV-77 — Suivi de chemin et cycle de vie d'action en mode couplé

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Version moteur** : `0.22.0` (contrat d'observabilité `0.10.0`)
**Objet** : un agent qui décide de manger ne joint pas la ressource. Constat, cause
racine, correctif, preuve par run couplé. Lot précédent : REV-76 (`0a546a1`).

---

## 1. Constat

Run de référence de REV-76 (`/tmp/livex-rev76/finalA2`, graine 7, 2 000 ticks, pile
complète) : 28 `item_consumed` entre les ticks 100 et 506, puis plus rien ; au tick
620 les 12 agents sont à faim **et** soif 100 ; 29 `path_interrupted`, 27
`action_already_active`, 1 140 déplacements.

Quatre défauts distincts, chacun tracé.

### 1.1 Deux autorités déplacent le même corps (PRISM)

- Ordre `Aller` lancé pour l'agent 3 au tick 72, cassé au tick 73 avec
  `stepsRemaining 18` — le même tick qu'un `macro_step_completed` d'étape `Move`
  d'une macro `ObtenirObjet`.
- Agent 11 : chemin cassé au tick 90, juste après une macro terminée au tick 89.

`AgentLifecycleSystem.AdvanceMoveOrders` fait avancer l'ordre de marche et
`MacroActionSystem` fait avancer la macro : deux systèmes écrivent la position du
même agent. L'ordre de marche n'était pas annulé quand la macro prenait le corps
(`prism/Prism.Core/World/AgentLifecycleSystem.cs`, `prism/Prism.Host/Ticking/MacroActionCommandHandler.cs`).

### 1.2 Une commande `Aller` différée est ré-exécutée à chaque tick (PRISM)

La trace porte deux `action_started` pour la **même** `commandId`
`syne:520:6:Aller`, avec `stepCount 27` au tick 520 puis `25` au tick 521. La
résolution par défaut de `IWorldCommandHandler.ResolveDeferred` ré-exécutait
`Execute`, donc `StartMoveOrder` recalculait l'A\* et **remplaçait** l'ordre en
cours à chaque tick. Le chemin n'avançait plus normalement
(`prism/Prism.Host/Ticking/AgentLifecycleTickPhase.cs`).

### 1.3 Une macro est réémise pendant son vol (SYNE)

27 `action_already_active` : `ObtenirObjet` était réémis toutes les ~30 ticks
pendant qu'une macro était en vol. Le dédoublonnage `lastCommands` était indexé par
agent seul, donc une décision d'un autre `kind` écrasait l'entrée et la macro
redevenait émissible (`syne/Simulation.Console/Program.cs`).

### 1.4 Une poursuite sans destination fige l'agent (SYNE)

Agent 6, immobile du tick 640 au tick 1999, `SeekFood@-` sans cible, faim et soif
100, zéro événement PRISM. Sur 1800-1999 : 1 000 décisions `SeekFood` sans cible
sur 2 400 (le reste en `Socialize`).

Deux verrous :
- `CognitionPipeline.ActiveGoals` jugeait la cible « connue » quand `Target` était
  `null` (`syne/Simulation.Core/Cognition/CognitionPipeline.Desires.cs`) ;
- `DesireFactory` générait la poursuite sans destination, à forte utilité
  (`syne/Simulation.Core/Cognition/DesireFactory.cs`).

Le plan vaut `SeekFood@-` en une étape : rien à exécuter, mais rien qui libère non
plus l'objectif.

### 1.5 Eau : aucune croyance au départ (constat séparé)

Aux ticks 1, 10 et 60, les 12 agents ont `water 0` croyance. Aucun ne voit la mer
au spawn. Ce point est **distinct** du suivi de chemin : il porte sur la
connaissance, pas sur l'exécution d'un ordre.

---

## 2. Cause racine, par couche

| Couche | Cause | Symptôme mesuré |
| :-- | :-- | :-- |
| PRISM — exécution | `Aller` différé ré-exécuté : `StartMoveOrder` remplace l'ordre à chaque tick | `action_started` répété, `stepCount` qui recule |
| PRISM — propriété du corps | une macro réussie n'annule pas la marche en vol | `path_interrupted` au tick du pas de macro |
| SYNE — cycle de vie | dédoublonnage par agent, pas par `(agent, kind)` ; macro réémise en vol | `action_already_active` |
| SYNE — intention | poursuite de besoin sans cible générée **et** retenue comme objectif actif | agent figé, `SeekFood@-`, faim 100 |

`path_interrupted` et `action_already_active` ne sont donc **pas** la même cause :
le premier vient de deux autorités de déplacement, le second d'un dédoublonnage
trop large. Le second peut produire le premier (une macro relancée bouscule la
marche), mais l'inverse n'est pas vrai.

---

## 3. Correctif

Aucun délai allongé, aucune tentative ajoutée, aucun seuil élargi, aucune
téléportation, aucun remplacement de position, aucune ressource créée.

1. **PRISM — un seul ordre par corps.** `AgentLifecycleCommandHandler.ResolveDeferred`
   rend `Scheduled` pour `Aller` : la commande différée n'est plus ré-exécutée.
   `AgentLifecycleSystem.TryCancelMoveOrder` expose la marche en vol (commande,
   destination, pas restants) et `MacroActionCommandHandler` l'annule quand la macro
   réussit, en publiant `action_failed` raison `superseded`.
2. **SYNE — une commande de chaque `kind` en vol.** `lastCommands` est indexé
   `(AgentId, Kind)` ; `pendingMacro` bloque la réémission d'`ObtenirObjet` jusqu'à
   l'issue de celle en vol.
3. **SYNE — une poursuite a une destination.** `SeekFood`/`SeekWater`/`SecureFood`
   sans cible croyue ne sont ni générés ni retenus comme objectifs actifs.
   `Explore` reste permise sans cible : c'est de la prospection, pas une poursuite
   de lieu.
4. **SYNE — révision négative justifiée.** `DiscardNodeBelief` retire la croyance
   d'un gisement quand `source_not_found` survient **alors que l'agent est sur la
   case d'approche** (cas b de REV-43). En cas a (pas sur la case), la croyance
   reste vraie : la réviser supprimait des piles réelles (mesuré : 34 → 23
   consommations sur un run intermédiaire).

### Décisions de conception prises (réversibles, non tranchées par le propriétaire)

- **La macro possède le corps.** Une macro réussie annule la marche ; `superseded`
  n'est pas un refus durable pour `PrismCommandFailureMemory` (seuls
  `path_not_found` et `source_not_found` le sont). Lecture la plus simple qui rend
  le monde jouable : une seule autorité à la fois.
- **Une poursuite sans destination est abandonnée, pas convertie.** Elle n'est pas
  transformée en `Explore` : la prospection reste le rôle d'`Explore`, comme le
  documente déjà `DesireFactory`. Conséquence assumée : un agent affamé qui ne
  connaît aucune source ne prospecte pas (voir §7).

---

## 4. Preuve — run couplé réel

Graine 7, 2 000 ticks, pile complète, aucun drapeau de désactivation, pack minimal
(hash `2E117BAC5DFA56A5DB420B4491EADEC30CE083111F9CBF190E51C26EF43DFB7C`),
5 objectifs de production (`stone_pickaxe`, `chest`, `wooden_bucket`, `stone_hoe`,
`furnace`). Deux runs identiques : `rev77e` et `rev77f`.

- 2 000/2 000 ticks, `syne_exit=0` sur les deux.
- Empreinte couplée **`67f053b724306cd0`** sur les deux runs (et sur un run de
  contrôle `rev77c` construit avant l'ajout de `DiscardNodeBelief` : le crochet est
  inerte sur cette trajectoire).
- Décisions : 23 928, dont 9 497 ciblées ; 394 commandes émises ; 1 413
  déplacements ; 24 000 observations positionnées ; 12/12 esprits.

### Consommation par tranche de 200 ticks

| Ticks | 0-199 | 200-399 | 400-599 | 600-799 | 800-999 | 1000-1199 | 1200-1999 |
| :-- | --: | --: | --: | --: | --: | --: | --: |
| `item_consumed` | 9 | 12 | 4 | 4 | 3 | 2 | **0** |
| `Take` confirmés (cumul) | — | — | — | — | — | — | **84** |

REV-76 : 28 consommations, toutes entre 100 et 506. REV-77 : 34, réparties
jusqu'au tick ~1 200 — plus loin, mais toujours pas de quoi nourrir 12 agents.

### Faim et soif (snapshot, min et max sur les 12 agents)

| Ticks | faim min | faim max | soif min | soif max |
| :-- | --: | --: | --: | --: |
| 0-199 | 0 | 99,5 | 0 | 100 |
| 200-399 | 20 | 100 | 100 | 100 |
| 400-599 | 28,5 | 100 | 100 | 100 |
| 600-799 | 37,5 | 100 | 100 | 100 |
| 800-999 | 39,5 | 100 | 100 | 100 |
| 1000-1199 | 37,5 | 100 | 100 | 100 |
| 1200-1399 | 90 | 100 | 100 | 100 |
| 1400-1999 | 100 | 100 | 100 | 100 |

Premier tick à 100 : soif pour les 12 agents au tick 143 ; faim pour 7 agents dès
le tick 200, pour 11 agents au tick 560, pour le dernier (agent 6) au tick 1 220.
**La survie n'est pas tenue.** Voir §7.

### Compteurs d'échec avant / après

| Événement PRISM (2 000 ticks) | REV-76 | REV-77 |
| :-- | --: | --: |
| `path_interrupted` | 29 | **10** |
| `action_already_active` | 27 | **12** |
| `action_failed:superseded` | 0 | 46 (nouvelle raison, honnête) |
| `source_not_found` | 35 (sur 38 tentatives, 600 ticks) | 15 |
| `path_budget_exceeded` | — | 9 |
| `macro_in_flight` | — | 3 |
| `action_started` / `action_completed` | — | 424 / 413 |
| déplacements | 1 140 | 1 413 |
| `item_consumed` | 28 | 34 |
| étapes `Take` | 77 | 84 |
| `Trade` | 0 | **0** |

Aucune section désactivée, aucun test supprimé, aucune valeur attendue affaiblie.

---

## 5. Déterminisme

| Mesure | Avant | Après |
| :-- | :-- | :-- |
| Empreinte couplée (2 runs identiques) | `c81d8526a8a8bb78` | `67f053b724306cd0` ×2 (+1 run de contrôle) |
| `stateChecksum` CLI (2 runs) | `0x9b1846106418c88b` | `0x9b1846106418c88b` ×2 |
| `--disable salience` | `0x76d81287deaade07` | `0x76d81287deaade07` |
| Empreinte de perception | `0x1154163047aa036c` | `0x1154163047aa036c` |

L'empreinte couplée change : c'est l'objet du lot (altération volontaire de
trajectoire couplée). Les empreintes locales ne changent pas : les règles ajoutées
sont bornées au modèle localisé et au write-back couplé. `engineVersion` passe de
`0.21.0` à `0.22.0` (MINOR, `syne/Directory.Build.props`, `syne/component.json`).

Empreintes dorées PRISM ré-épinglées, causes nommées dans les tests :
`Prism.Content.Tests/WorldV2FingerprintTests` (le pack minimal porte
`initialResources`, donc le `contentHash` et l'empreinte de monde changent —
omission de REV-76) et `Prism.Bots.Tests` (mêmes galettes vues par les bots
`random`, plus `Aller` non relancé). Valeurs re-mesurées sur deux passes
identiques.

---

## 6. `Trade`

Zéro, et **aucun événement d'offre** dans les 2 000 ticks (`trade_offer` absent du
flux de lecture). Le correctif ne change pas la négociation et ne touche ni
contenu ni seuils. Cause observée, sans conclusion : les agents qui échangent le
plus sont ceux qui ont un partenaire à portée et un besoin non critique ; les
affamés sont isolés (`Socialize@-` sans cible) et n'émettent donc aucune offre.
À instrumenter avant de conclure.

---

## 7. Ce qui reste, et pourquoi

1. **La soif n'est jamais traitée.** Aucune croyance d'eau n'existe (0/12 aux ticks
   1, 10, 60) : les agents apparaissent loin de la mer et `Explore` vise le nœud le
   plus **lointain** (`Knowledge.Build.cs`), donc l'intérieur des terres. Aucun
   `Drink` en 2 000 ticks. Ce n'est pas un défaut de chemin : c'est un défaut de
   prospection et de connaissance. Décision à prendre (propriétaire) : faut-il
   explorer vers l'inconnu (frontière) plutôt que vers le nœud le plus lointain ?
2. **La faim n'est pas tenue non plus.** 34 consommations là où il en faudrait
   ~400 (faim +0,5/tick, 30 points par `Eat`, 12 agents). Le débit d'acquisition
   est de 394 commandes pour 2 000 ticks. Cause identifiée : quand un besoin n'a
   pas de source connue, la poursuite est maintenant abandonnée (correct : pas de
   destination) mais **rien ne la remplace** — `UtilityEvaluator` donne à `Explore`
   un bénéfice `min(curiosité × 100, 30)` indépendant de la faim, et
   `InterruptionTrigger` ne propose l'exploration qu'au-delà de
   `UtilityExcessMargin`. Trace : agent 3, ticks 1000-1200, faim 100,
   `Socialize@-` à chaque tick, aucune commande. C'est un défaut de **décision**,
   distinct du suivi de chemin ; le corriger demande un arbitrage de conception
   (l'exploration doit-elle servir la survie, et à quel poids ?).
3. Résidus d'exécution : 10 `path_interrupted`, 12 `action_already_active`,
   46 `superseded`, 9 `path_budget_exceeded`, 3 `macro_in_flight`. Aucun ne fige un
   agent ; ils coûtent des ticks.
4. `Trade` : voir §6.

**Suites apportées par REV-78** : la recherche motivée remplace l'abandon sans
cible (point 2), le repère d'exploration est le gisement cru le plus **ancien**
(point 1), l'inventaire couplé est enfin alimenté. Le débit d'acquisition reste
insuffisant et la soif n'est pas tenue : voir
`REV-78-SURVIE-EAU-ET-RECHERCHE-2026-12-12.md` §7.

---

## 8. Fichiers touchés

- `prism/Prism.Host/Ticking/AgentLifecycleTickPhase.cs` — `Aller` différé → `Scheduled`.
- `prism/Prism.Core/World/AgentLifecycleSystem.cs` — `TryCancelMoveOrder`.
- `prism/Prism.Host/Ticking/MacroActionCommandHandler.cs` — la macro annule la marche (`superseded`).
- `prism/Prism.Core.Tests/MoveOrderTests.cs` — test d'annulation.
- `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs`, `prism/Prism.Bots.Tests/DeterministicCampaignTests.cs`,
  `prism/Prism.Bots.Tests/R1CampaignTests.cs` — empreintes dorées ré-épinglées, cause nommée.
- `syne/Simulation.Core/Cognition/DesireFactory.cs` — poursuite sans destination non générée.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Desires.cs` — objectif actif sans destination écarté.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs` — `DiscardNodeBelief`.
- `syne/Simulation.Core/Cognition/Belief.cs` — `BeliefSet.Discard`.
- `syne/Simulation.Core.Tests/Cognition/CognitionKnowledgeTests.cs` — deux tests (poursuite sans cible, révision).
- `syne/Simulation.Console/Program.cs` — `(AgentId, Kind)`, `pendingMacro` avec cible et case d'approche.
- `syne/Directory.Build.props`, `syne/component.json` — 0.22.0.
- `syne/Simulation.Core/Observability/ObservabilityContract.cs` — historique du bump.
- `docs/prism/AGENT_INTERFACE.md` §5.2, `docs/syne/COGNITIVE_ARCHITECTURE.md` §5,
  `docs/syne/API_CONTRACTS.md`, `docs/syne/CHANGELOG.md`,
  `docs/reviews/REV-76-PACK-PAR-DEFAUT-EAU-NOURRITURE-2026-12-12.md` §11.

## 9. Vérifications

| Vérification | Résultat |
| :-- | :-- |
| Build SYNE / PRISM | 0 avertissement, 0 erreur |
| Tests SYNE | 880 réussis (633 `Core` + 247 `Console`), 0 échec |
| Tests PRISM | 593 réussis (Architecture 9, Contracts 25, Core 269, Viewer 104, Content 63, Bots 24, Host 99), 0 échec |
| `scripts/release/check_versions.py` | sortie 0 (`syne` 0.22.0) |
| `scripts/check_docs.py` | sortie 0, aucun écart bloquant |
| Run couplé 2 000 ticks ×2 | 2 000/2 000, empreinte identique |
