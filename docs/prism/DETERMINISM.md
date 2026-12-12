# DETERMINISM — Déterminisme du monde PRISM

**Composant** : PRISM
**Statut** : [IMPLÉMENTATION EN COURS — PRISM-024/025/030]
**Dernière mise à jour** : 11 novembre 2026
**Dépend de** : [`adr/ADR-007-determinisme-entier-flux-hasard.md`](adr/ADR-007-determinisme-entier-flux-hasard.md), `../syne/DETERMINISM.md`
**Source Monographie** : §2.3.4

---

## 1. Engagement

À **seed, configuration, version de PRISM, version de SYNE et `contentHash`** identiques, un run produit une trajectoire du monde identique : mêmes blocs, mêmes inventaires, mêmes événements, **mêmes empreintes**.

| Niveau | Garantie | Condition |
| :-- | :-- | :-- |
| **Exact, même plateforme** | Bit-à-bit | — |
| **Exact, entre plateformes** (cible V2) | Bit-à-bit pour l'état du monde PRISM | Arithmétique entière, aucune dépendance flottante dans `Prism.Core` ; la matrice CI exécute les suites sous Windows et Linux avec les empreintes épinglées ; le job dédié de rejeu interplateforme reste PRISM-079 |
| **Ensemble SYNE + PRISM** | Exact sur une plateforme ; entre plateformes, le niveau de SYNE (statistique tant que ses flottants influencent la cognition) | Voir `../launcher/INTEGRATION_CONTRACT.md` §12 |

## 2. Les cinq piliers

1. **Seed unique** du run, dérivée en **graines de flux nommés** par `Mix64(runSeed, hash(nom))`.
2. **Arithmétique entière / virgule fixe** pour tout ce qui influence l'état.
3. **Hasard à compteur** (sans état) pour ce qui doit être indépendant de l'ordre ou parallèle ; `xoshiro256**` seulement pour les processus séquentiels.
4. **Ordre causal strict** : l'ordre fixe de `SIMULATION_LOOP.md` §2 ; commandes dispatchées dans l'ordre canonique `(agentId, commandId, kind)` ; clés de priorité stateless pour les conflits qui le requièrent.
5. **Aucune source d'aléa implicite** : pas d'horloge, pas d'itération sur un dictionnaire non trié, pas d'identités d'objets, pas de threads qui écrivent.

## 3. Flux de hasard

| Flux | Famille | Usage | Clé de compteur |
| :-- | :-- | :-- | :-- |
| `terrain` | séquentiel / treillis | Relief, zones | `(ix, iy, iz)` |
| `ores` | séquentiel / treillis | Filons | `(ix, iy, iz)` |
| `forest` | compteur | Placement des arbres | `(cellX, cellY)` |
| `spawn` | compteur | Sites d'apparition | `(candidateIndex)` |
| `randomTicks` | **compteur** | Permutation des colonnes à mettre à jour | `(tick, regionId, role)` |
| `conflicts` | **compteur** | Priorité d'arbitrage | `(tick, agentId)` |
| `growthJitter` | **compteur** | Gigue de croissance | `(blockIndex, cycleStartTick, stage)` |
| `drops` | **compteur** | Drops probabilistes | `(blockIndex, tick)` |

`Mix64` : fonction de mélange 64 bits à entiers (SplitMix64), implémentée à l'identique sur toutes les plateformes. L'arbitrage des intentions calcule une priorité par `(runSeed, conflicts, tick, agentId)`, puis départage les égalités par identifiant stable et cible canonique. Ajouter un flux ne décale jamais les autres ; ajouter un tirage dans un flux à compteur ne décale rien.

Les mises à jour aléatoires sélectionnent des colonnes sans doublon dans chaque région à l'aide d'un départ et d'un pas premiers entre eux, dérivés du tick et de la région. Les calculs peuvent s'exécuter en parallèle ; les intentions d'écriture sont ensuite appliquées séquentiellement dans l'ordre canonique région/ordinal.

## 4. Empreintes

| Empreinte | Définition |
| :-- | :-- |
| Région | FNV-1a 64 des colonnes et surcharges triées canoniquement |
| Monde | FNV-1a 64 de la suite ordonnée (`regionId` croissant) des empreintes de régions, plus des tables d'état (agents, conteneurs, chantiers, structures, calendrier, files programmées) en ordre canonique, plus les métadonnées du monde généré (version, graine, tentative, zones, sites de spawn, `contentHash`) |
| Run | Suite des empreintes de **comportement** aux ticks `k × checksumIntervalTicks` + empreinte finale : cellules et tables d'état, jamais l'identité du contenu |
| Trajectoire (run de bots) | FNV-1a 64 des frames prises toutes les 100 ticks — par agent sa case, son état `sheltered` et ses totaux d'inventaire par type d'objet, plus les compteurs d'événements par type — en ordre canonique : insensible à un ordre d'émission interne (PRISM-107) |
| Octets (run de bots) | FNV-1a 64 du flux sérialisé complet de chaque tick (événements et observations, payloads JSON bruts), dans l'ordre publié : critère du contrat et du rejeu bit-à-bit (PRISM-107) |

Les deux derniers niveaux répondent à deux questions distinctes — « la simulation se comporte-t-elle pareil ? » et « le flux est-il identique ? » — et ne se comparent jamais l'un à l'autre : une optimisation se juge sur la trajectoire, une empreinte d'octets qui bouge seule est une différence d'ordre d'émission. Contrat complet : [`TESTING.md`](TESTING.md) §3.1.

**Identité et comportement.** Le `contentHash` figure dans l'empreinte de monde publiée dans `checksum`, parce qu'il fait partie des métadonnées du monde généré — vérifié le 10 décembre 2026 (REV-39) : la déclaration `updates.enabled` a déplacé les trois empreintes de monde `WorldGenVersion 2` sans déplacer une seule cellule. Il n'est pas un critère de recalage : un changement qui ne modifie qu'un fichier de déclaration — ajout d'un drapeau, renommage de clé, réorganisation de `params.json` — ne change aucune cellule ni aucun événement, et ne recale donc aucune empreinte dorée. La valeur `contentHash` citée dans un document s'actualise, elle, une seule fois, avec la liste des changements d'identité (règle : [`API_CONTRACTS-2.0.0.md`](API_CONTRACTS-2.0.0.md) §13).

Les empreintes sont publiées dans `checksum` (flux de lecture) et consignées dans les résultats de run. ECHOS peut comparer deux runs et situer **le premier tick de divergence**.

## 5. Mondes et runs dorés

- **Monde doré** : pour chaque `(seed, worldGenVersion, contentHash)` de référence, l'empreinte du monde généré est figée dans le dépôt.
- L'identité de contenu est **enregistrée avec** la référence, mais elle n'entre pas dans la comparaison : deux mondes dorés se comparent par leurs cellules et par leurs empreintes de comportement. Une valeur `contentHash` citée se met à jour **une seule fois**, dans la passe de recalage.
- **Run doré** : un run de bots de 5 000 ticks (seeds `12345`, `424242`, `999`, les seeds déjà utilisées pour la calibration SYNE) ; empreintes aux ticks 500, 1000, … figées.
- Toute altération volontaire impose `MINOR` au minimum, la mise à jour de `worldGenVersion` ou `engineVersion`, et le **re-calage assumé** des empreintes dorées dans la même PR (même règle que SYNE).

## 6. Vérifications

| Test | Contenu |
| :-- | :-- |
| Rejeu | Deux exécutions du même run → empreintes identiques à chaque intervalle |
| Parallélisme | Même run avec 1, 2, 8 threads → empreintes identiques |
| Plateformes | Windows et Linux → mêmes empreintes (job CI dédié) |
| Reprise | Run interrompu au tick `t`, restauré, poursuivi → empreintes identiques à un run continu |
| Ordre | Permutation des commandes d'un tick (même ensemble) → même résultat (dispatch canonique par `(agentId, commandId, kind)`) |
| Analyseur | Refus de `float`/`double`, `DateTime.Now`, `Random`, `Dictionary` itéré sans tri dans `Prism.Core` |
| Caches | `PRISM_VERIFY_CACHES=1` recalcule sans mémo la fenêtre de perception, le masque de région et `CanStandAt`, et échoue sur la première divergence (PRISM-108) |
| Indépendance du rendu | Run avec et sans visualiseur connecté → mêmes empreintes |

## 7. Déterminisme et interventions humaines

Une intervention (Q-05) est une **commande journalisée** (`interventions.log` : tick, commande) et rejouable. Un run avec interventions porte un drapeau `interventions: true` dans ses métadonnées et est exclu des comparaisons ECHOS par défaut.

## Points restés ouverts dans ce document

Preuve inter-plateformes à produire en phase P7.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | **REV-60 : l'activité d'autrui entre dans la croyance — aucune empreinte ne bouge.** Le fait `activity` (`action|x,y,z|agentVisé`) est écrit sur le sujet `entity-<id>` à côté de la position, dans le même `BeliefSet`, avec la même révision, le même âge (`UpdatedTick`) et la même expiration. **Empreinte couplée inchangée** `6cc161b0b9914bc8`, deux exécutions identiques et contrôle sur le binaire final ; récolte et conflits inchangés. Motif de la stabilité : aucun planner, désir, priorité ni `Knowledge.Build` ne lit le prédicat, et l'empreinte ne hashe que positions et besoins. Le savoir existe pourtant : 11,95 croyances d'activité par décision (0 à 35). Rapport : `../reviews/REV-60-CROYANCE-AUTRUI-2026-12-12.md` | Une capacité se prouve inerte par l'empreinte et par le nombre d'agents qui ne s'en servent pas (15 sur 79) |
| 12 décembre 2026 | **REV-58 : l'action et la cible d'un agent sont publiées — re-épinglage assumé, cause mesurée.** Le champ `engagement` (`{action, target?, targetAgentId}`) d'une entrée `Agent` est lu à la source (`CommandDispatchPhase._pending`, puis l'ordre de déplacement) et n'est pas dupliqué. **Empreinte couplée ré-épinglée une seule passe, avec sa cause** : `72518191ed201e19` → **`6cc161b0b9914bc8`** (500 ticks, `minimal`, graine 7, 100 agents). Motif : l'entrée d'agent participe au diff, donc une entité qui change d'action est publiée même si sa position ne change pas ; SYNE réapplique la croyance d'entité, et le monde diverge dès la première action publiée. Effet mesuré : observations d'entité 169 074 → 223 718 (+32,4 %), 342,3 → 448,3 par tick observé, 92,1 % portent un engagement ; commandes émises 3 916 → 4 366 ; `prism_cell_conflicts_total` 1 269 → 1 844 ; récolte inchangée (`log` 85, `stone` 13, chaînes 0). Trois exécutions identiques `6cc161b0b9914bc8`, `/metrics` identiques ; contrôle de causalité : engagement neutralisé, l'empreinte redonne `72518191ed201e19`. **Propriété du système, pas un détail** : le canal d'observation est une **entrée de la cognition** — une observation fraîche réapplique une croyance, donc une entité qui fait quelque chose devient visible même immobile, et ses voisins révisent ce qu'ils croient d'elle. La règle de fraîcheur n'est pas touchée : l'abaisser serait une règle de comportement. Rapport : `../reviews/REV-58-ACTION-AUTRUI-2026-12-12.md` | Voir ce qui se passe autour de soi est une loi du monde : l'empreinte se re-épingle pour un comportement voulu, avec sa mesure avant/après |
| 12 décembre 2026 | **Voie A de REV-56 : une macro en vol n'est plus délogée.** `CommandDispatchPhase` refuse une commande `Aller` (motif `macro_in_flight`) tant qu'une étape de macro-actions est en attente pour cet agent ; auparavant le `Aller` écrasait le `Miner` en attente et la macro expirait à 300 ticks. **Empreinte couplée ré-épinglée une seule passe, avec sa cause** : `a9726c172c197cf7` → `72518191ed201e19` (500 ticks, `minimal`, graine 7, 100 agents). Motif : l'agent reste à son bloc, mine, et 13 blocs de pierre sont pris au lieu de 2 ; le monde diverge au premier refus. Reproduction : quatre exécutions identiques `72518191ed201e19`, `/metrics` identiques (`prism_cell_conflicts_total` 1 437 → 1 269, `prism_overwritten_pending_actions_total` 24 → 6). Aucune empreinte de bot ni de monde n'est touchée : la garde est dans l'hôte, hors de `Prism.Core`. | REV-56 : une empreinte qui bouge se justifie par la mesure ; le plafond de 24 unités du constat dépassait la pierre du monde (16 blocs) |
| 10 décembre 2026 | **Borne de recherche par déplacement (REV-42).** La recherche A* d'un `Aller` ou d'un pas de macro est bornée par la distance — `1 024 + 64 × distance` nœuds, plafonnée à la taille du monde — au lieu du monde entier. Une cible inatteignable coûtait 65 536 nœuds et ~350 ms ; neuf agents dans ce cas portaient le tick couplé de 16 à 3 689 ms. Re-épinglage assumé de trois empreintes dorées, bot `random` : g1 `af7f0e0ec8b3d7bb` → `d0f42a077f07c242`, g2 `e494c4ae2c5c18f1` → `bec4160225be9ba4`, g3 `0363d6027604a6bf` → `91b7301c26fe0e2f` ; `greedy` et `planner` inchangés. Le déterminisme ne bouge pas : deux exécutions couplées de 500 ticks rendent la même empreinte `8e888796483be6ce` |
| 11 décembre 2026 | **Territoires câblés (REV-44).** Deux appels manquaient : la pose des zones de `world.territories.zones[]` (aucun appelant de production) et le suivi d'appartenance en mode couplé (le mode couplé ne passe pas par `AdvanceOneTick`). **Aucune empreinte ne bouge** : l'appartenance reste une fonction pure des positions (`distance ≤ radius`), 0 tirage PRNG, aucun test de case, aucun comportement agentique. Empreinte couplée `06dea8b34ece425e` avant et après (trois exécutions identiques). Le snapshot porte désormais la zone `full-centre` (0 membre sur le profil de référence) |
| 11 décembre 2026 | **Journal du monde `world.events` (REV-47).** Message additif (contrat 0.8.0 → 0.9.0) : une trame par tick qui réunit les faits du monde déjà émis (mêmes types, mêmes charges utiles), sans compteur. **Aucune empreinte ne bouge** : le journal est une copie de trames déjà construites, ajoutée après elles ; aucun état lu plus tôt, aucun tirage. Empreintes `8f093e3e202fc937` (40 ticks) et `a9726c172c197cf7` (500 ticks) identiques avant et après |
| 11 décembre 2026 | **Traces des plans et des engagements (REV-46).** Champs **additifs** d'observabilité (contrat 0.7.0 → 0.8.0) : `plan` dans `decision_made`, événements `plan_changed` et `production_engagement`, `resolvedTick` dans `agents[].commitments[]`. **Aucune empreinte ne bouge** : la trace de plan est un champ transitoire remis à zéro à chaque tick, lise en lecture seule par l'émetteur, et rien de cela n'entre dans une décision ni dans un tirage PRNG. Empreinte couplée `a9726c172c197cf7` avant et après (compteurs identiques) |
| 11 décembre 2026 | **Allègement des émissions (REV-50).** Retrait de deux agrégats recalculables du snapshot d'observabilité SYNE : `readCount` dans `books[]` (valait `readers.Count`) et `memberCount` dans `territories[]` (valait `members.Count`, décision du propriétaire du 11 décembre 2026) ; contrat d'observabilité 0.6.0 → 0.7.0, les deux tests de territoire calculent désormais la valeur sur les membres. **Aucune empreinte ne bouge** : l'observabilité n'entre pas dans l'empreinte couplée, et rien du monde, de la cognition ni du contrat SYNE↔PRISM n'est touché. Empreinte couplée `a9726c172c197cf7` avant et après (compteurs identiques), `contentHash` `603EBB24…B16EE9E1`, trois empreintes de monde et neuf dorées inchangées |
| 11 décembre 2026 | **Indice d'échec par agent (REV-43, septième passage).** Une case d'approche qui vient d'échouer pour un agent sort de son indice 120 ticks, puis revient ; l'exclusion est par agent, par case et bornée, jamais globale ni définitive. **Aucune empreinte ne bouge** : `a9726c172c197cf7` sur quatre exécutions (dont deux avec la sonde active), `contentHash` `603EBB24…B16EE9E1`, monde `4944269235643745336` / `610198352612439893` / `4159988830176041141`, neuf dorées inchangées. Motif : les agents dont l'indice change n'aboutissaient déjà pas, donc le monde final est le même. Mesure : `log` 85, `stone` 2, fabrications 170, chaînes 0, refus (a) 7 / (b) 14 → 6, `source_not_found` 21 → 13 |
| 11 décembre 2026 | **Abandon explicite `macro_stalled` (REV-43, sixième passage).** Une macro-actions qui dure plus de 300 ticks rend `action_failed{reason:"macro_stalled"}` au lieu de disparaître sans événement. La macro est un état de PRISM (§4 du contrat), donc l'issue est constatée par PRISM et motivée par un code stable : ajout **MINOR**, ni kind ni événement nouveau. Mesuré sur le profil `minimal`, graine 7, 100 agents, 500 ticks : **aucune empreinte ne bouge** — empreinte couplée `a9726c172c197cf7` sur deux exécutions, `contentHash` `603EBB24…B16EE9E1`, monde `4944269235643745336` / `610198352612439893` / `4159988830176041141`, neuf dorées inchangées. Motif de l'absence de mouvement : les 24 abandons arrivent après le tick 300, sur des agents qui n'avançaient plus, et le monde résultant est identique. La case d'approche propre à chaque bloc (`PrismResourceSites.Build`) est également sans effet mesurable sur cette graine : 757 gisements avant et après |
| 11 décembre 2026 | **Diagnostic de perception, sans code (REV-43, cinquième passage).** La sonde `LIVEX_STONE_PROBE` a été activée le temps d'une exécution de 500 ticks (graine 7, 100 agents). Elle n'écrit qu'un fichier et ne touche à aucun état : l'empreinte couplée reste `a9726c172c197cf7`, `contentHash` `603EBB24…B16EE9E1`, les trois empreintes de monde et les neuf dorées ne bougent pas. Aucun code n'est modifié ni poussé pour ce passage : la sonde était déjà livrée et reste inerte sans variable d'environnement |
| 11 décembre 2026 | **Dernier verrou : résultat négatif (REV-43, quatrième passage).** Deux variantes de plan ont été essayées pour faire rejoindre le bloc suivant d'un affleurement (écarter la case d'approche occupée, partout puis pour l'affleurement seul). Toutes deux mesurées, toutes deux annulées : `log` 85 → 45 dans la première, `stone` 2 → 0 dans les deux. **Aucune empreinte ne bouge**, puisque le code revient à l'état du commit `2904bac` : `contentHash` `603EBB24…B16EE9E1`, monde `4944269235643745336` / `610198352612439893` / `4159988830176041141`, neuf dorées inchangées, empreinte couplée `a9726c172c197cf7` (deux exécutions). L'empreinte des variantes est conservée pour la traçabilité : `2ad3f33d37dcd0c5` (exclusion partout, non livrée) et `ac831bc4c3848185` (exclusion minérale, non livrée) |
| 11 décembre 2026 | **Une unité par prise (REV-43, troisième passage).** Une étape de récolte demande **une unité** au lieu de la quantité entière, et se répète tant que la quantité demandée n'est pas atteinte (`StepGathered >= step.Quantity`) ; `GathersCompleted` compte des unités. Le pack, la physique et le contrat SYNE↔PRISM n'ont pas bougé, et **aucune empreinte n'a bougé** : `contentHash` reste `603EBB24…B16EE9E1`, les trois empreintes de monde restent `4944269235643745336`, `610198352612439893`, `4159988830176041141`, les neuf dorées restent celles du second passage, et l'empreinte couplée reste `a9726c172c197cf7` sur deux exécutions de 500 ticks. Même monde, même état final : le correctif change la comptabilisation et l'enchaînement du plan, pas ce que le monde devient. Mesure : `stone` 0 → **2** unités terminées, `log` 85, fabrications 170, chaînes 0 |
| 11 décembre 2026 | **Affleurement élargi et reprise de macro (REV-43, second passage).** L'emprise passe de 5 × 5 à 7 × 7 cases, soit **seize** blocs de pierre isolés par zone d'apparition (pas de 2, surcharge, altitude des pieds), et la distance minimale à la zone d'apparition passe à 4, mesurée en **Chebyshev** — un centre à (3, 3) était à Manhattan 6 mais son carré recouvrait la case d'apparition, et l'agent naissait dans la pierre (quatre campagnes rendaient la même empreinte vide). Par ailleurs, un `not_perceived` sur une étape de prise n'abandonne plus la macro : la source est épuisée et une autre source perçue qui produit l'objet demandé prend le relais. Re-épinglage assumé et mesuré : `contentHash` `50A19489…DABC` → `603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1` ; monde graine 12345 `16480838098421679178` → `4944269235643745336`, graine 424242 `5077735054680084717` → `610198352612439893`, graine 999 `242037002370478099` → `4159988830176041141` ; dorées `45feb3a52e671d3d` → `3fc1dc03809961e6`, `07e969d10ef39b57` → `00784e4161d61d57`, `ded32fb5921715d9` → `3a34ef571342c49b`, `4d1a06500c08e514` → `d8ffec8a41e0a784`, `b05368e2d80cc52e` → `ccfba1d979b1c998`, `1a97a5ad921b5421` → `091d79e39b79697d`, `07fbbbe4e6c93f87` → `d2e45d3cc2e9204a`, `8b1941833423a638` → `533864bf7dbc543d`, `d52cb29b82602fa4` → `f062a53374269913` ; R1 réduite inchangée (`72c779a3ac97530e`). Déterminisme : deux exécutions couplées de 500 ticks rendent la même empreinte `a9726c172c197cf7` |
| 11 décembre 2026 | **Affleurement de pierre (REV-43).** Le pack minimal déclare `world.stoneOutcrops` (`radius` 12, `minimumDistance` 3) et la génération pose neuf blocs de pierre **en surcharge** près de chaque zone d'apparition (carré de 5 × 5 cases, blocs isolés à pas de 2, à l'altitude des pieds). Cause : la table des gisements ne lit que les surcharges, et la pierre du sous-sol n'en est jamais une — la récolte de pierre rendait `source_not_found` dans tous les cas (mesuré le 11 décembre : 85 dispatches, 0 case `stone` à côté d'une case d'approche). Re-épinglage assumé et mesuré : `contentHash` du pack minimal `4001351F…5DF4F` → `50A19489B9561B5CBA800B18E402E17AA51A1406F9EC7F84FF00E3F41EC7DABC` ; empreintes de monde `WorldGenVersion 2` graine 12345 `5736469057491437186` → `16480838098421679178`, graine 424242 `8854212592826731653` → `5077735054680084717`, graine 999 `12819276740778726720` → `242037002370478099` ; neuf empreintes dorées de campagne `d0f42a077f07c242` → `45feb3a52e671d3d`, `172e14bab11e7e7e` → `07e969d10ef39b57`, `ffde28674bbc6174` → `ded32fb5921715d9`, `bec4160225be9ba4` → `4d1a06500c08e514`, `6896049703c9b10a` → `b05368e2d80cc52e`, `9ec59c6e8875c763` → `1a97a5ad921b5421`, `91b7301c26fe0e2f` → `07fbbbe4e6c93f87`, `0181f2dc0e0c3dc5` → `8b1941833423a638`, `779321ec07449a5f` → `d52cb29b82602fa4` ; R1 réduite inchangée (`72c779a3ac97530e`). Le déterminisme ne bouge pas : deux exécutions couplées de 500 ticks rendent la même empreinte `19358963bc141b58` |
| 10 décembre 2026 | Empreinte de run définie par le **comportement** ; `contentHash` classé comme identité de contenu, hors comparaison dorée | Décision du propriétaire du 10 décembre 2026 (REV-04, V4) : une déclaration qui ne change pas le comportement ne recale rien |
| 11 novembre 2026 | Empreintes de run de bots séparées en deux niveaux : **trajectoire** (grossière, insensible à l'ordre d'émission interne) et **octets** (flux complet, rejeu bit-à-bit) — `RunTrajectory` et `RunFingerprint.AppendSerializedTick` dans `Prism.Bots` | PRISM-107 : une permutation d'ordre interne obligeait à re-épingler six empreintes et bloquait PRISM-104 |
| 2 novembre 2026 | Mix64, flux nommés, xoshiro256**, hasard à compteur et FNV-1a canonique amorcés dans Prism.Core | PRISM-024/025 |
| 2 novembre 2026 | Bruit de valeurs, octaves et domaine déformé en entier/16.16 avec vecteurs fixes | PRISM-030 |
| 1er novembre 2026 | Création | Refonte V2 |
