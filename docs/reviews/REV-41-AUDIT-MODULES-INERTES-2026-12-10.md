# REV-41 — Audit des modules inertes du profil complet

**Date** : 10 décembre 2026. **Statut** : lecture seule. Aucun code, aucun profil, aucun pack, aucune
empreinte modifiés. **Rapport amont** : [REV-40](REV-40-PROFIL-COMPLET-2026-12-10.md).
**Question du propriétaire** : « ce n'est pas normal et ça empêche d'atteindre l'objectif ».

## 1. Livres — `world.books.enabled`

1. **Déclencheur** : un désir d'écrire ou de lire, ou un appel à `SimulationLoop.WriteBook` /
   `ReadBook`.
2. **Pourquoi jamais** : aucune action, aucun désir n'appelle ces deux méthodes ; elles n'ont aucun
   appelant hors tests. `SimulationLoop.Books.cs` les présente comme « API de la boucle ».
3. **Défaut ? Non.** Décision V0.1 documentée dans `WorldSettings.Books` : « écriture/consultation
   via l'API de la boucle (coût en énergie payé par l'auteur ; bénéfice de lecture posé en
   principe) ». Verrouillée par `OptionalPrimitivesAuditTests.ObservationOnlyPrimitives_ChangeNoAgentDecision`.
4. **Coût** : moyen — il faut un désir, une action et des événements. **Empreintes** : nulles pour la
   référence (désactivé) ; le checksum du profil `full` change.

## 2. Territoires — `world.territories.enabled`

1. **Déclencheur** : une zone déclarée, `ApplyConfiguredLayout`, puis des agents à l'intérieur.
2. **Pourquoi jamais** : `PrismWorldAdapter.ApplyConfiguredLayout` n'a que deux appelants, tous deux
   dans des tests. `SimulationFactory.Build` crée l'adaptateur et ne l'appelle jamais. Aucun run réel
   ne crée donc de zone.
3. **Défaut ? Oui, mais partiel.** L'intention est l'observation seule, sans effet sur les décisions
   (BL-19, `OptionalPrimitivesAuditTests`). Ce qui manque n'est pas le comportement agentique, c'est
   le câblage de l'observation.
4. **Coût** : petit — un appel dans `Build`, avant la population, plus un test. **Empreintes** :
   référence inchangée (désactivé) ; `full` change.

## 3. Obstacles — `world.obstacles` + `world.obstacleLayout`

1. **Déclencheur** : le layout appliqué avant la création des entités.
2. **Pourquoi jamais** : `PrismWorldAdapter.Obstacles` rend `Array.Empty<Obstacle>()` en dur et
   `ReplaceObstacles` est un corps vide sans appelant. `ObstacleLayout` n'est lu que par le
   validateur.
3. **Défaut ? Oui, établi.** Le commentaire de `SimulationFactory.Populate` affirme : « Le layout
   d'obstacles (`world.obstacleLayout`) est appliqué **avant** la création des entités ». Le code ne
   le fait pas.
4. **Coût** : moyen — implémenter le placement et le consommer dans `Populate`. **Empreintes** :
   référence inchangée (désactivé).

## 4. Événements de monde — `world.events`

1. **Déclencheur** : inconnu — aucun type d'événement de monde n'est défini dans le code.
2. **Pourquoi jamais** : zéro consommateur de `World.Events` dans tout `Simulation.Core`.
3. **Défaut ? Ni défaut prouvé, ni fonction définie.** `docs/syne/SYSTEMS_SPEC.md` cite la clé dans
   une liste, sans décrire d'effet attendu.
4. **Coût** : gros si la fonction doit exister (conception), petit si la clé doit disparaître.
   **Empreintes** : nulles tant qu'aucun tirage n'est ajouté.

## 5. Plans — `agents.actions.plans.enabled`

1. **Déclencheur** : une décision `Trade` avec inventaire, cible connue et confiance > 0,5
   (`TryCreateTradeOffer`).
2. **Pourquoi jamais** : aucune décision `Trade` sur 500 ticks — le module n'est pas atteint.
3. **Défaut ? Non.** Le module est câblé et conditionnel. Ce qui manque est une trace, pas un
   déclencheur.
4. **Coût** : petit — un événement d'offre. **Empreintes** : nulles (état inchangé).

## 6. Planner — `agents.planner.enabled`

1. **Déclencheur** : une intention décomposable, décomposée par `PlannerRuntime`.
2. **Pourquoi jamais de trace** : aucun événement n'est émis pour un plan construit, mis en cache ou
   invalidé.
3. **Défaut ? Observabilité seulement.** `CognitionPipeline` instancie bien le planner quand il est
   actif (commentaire SYNE-223).
4. **Coût** : petit. **Empreintes** : nulles.

## 7. Engagements — `agents.actions.commitments.enabled`

1. **Déclencheur** : un message d'engagement, puis `ResolveCommitments` à l'échéance.
2. **Pourquoi jamais** : aucun message d'engagement n'est émis ; les deux passes tournent à vide.
3. **Défaut ? Non pour le câblage**, oui pour la trace : rien ne distingue « aucun engagement » de
   « engagements sans effet ».
4. **Coût** : petit. **Empreintes** : nulles.

## 8. Désirs instrumentaux — `agents.desires.instrumental.enabled`

1. **Déclencheur** : une faim **projetée** à `anticipateTicks` qui atteint le seuil de déclenchement.
2. **Pourquoi jamais** : la faim reste basse sur 500 ticks — les décisions sont `Produce` et
   `Socialize`, aucun `SecureFood`.
3. **Défaut ? Non.** Condition de scénario non remplie, pas un défaut de câblage.
4. **Coût** : petit — horizon plus long ou besoins plus rapides. **Empreintes** : nulles pour la
   référence ; `full` change.

## 9. Production — `agents.desires.production.enabled`

1. **Déclencheur** : un objectif, une recette connue, et une **source** de chaque ingrédient.
2. **Pourquoi jamais de chaîne terminée** : la recette `make_stone_head` est connue, mais le pack
   minimal n'offre aucune source de `stone`. Dix ticks couplés : `source_not_found` = 15,
   `path_not_found` = 3, 18 cibles écartées, **0 chaîne terminée**.
3. **Défaut ? Défaut de contenu, pas de moteur.** La commande part, l'hôte la refuse faute de source.
4. **Coût** : moyen — un pack dédié qui porte la source. **Empreintes** : le pack minimal ne doit pas
   changer ; le nouveau pack a son propre `contentHash`.

## 10. Autres réglages allumés dans `full.json`

| Réglage | Verdict | Preuve |
| :-- | :-- | :-- |
| `communication.relayEnabled` | vivant | 35 717 `message_sent` contre 11 500 en référence |
| `communication.shareObservedFacts` | vivant | même mesure, plus `message_received` 40 386 |
| `world.seasons.enabled` | vivant | `world.season_changed` au tick 360 |
| `agents.knowledge.enabled` | vivant | croyances `recipe-*` au tick 1 |
| `agents.actions.salience.enabled` | vivant | 34 663 délibérations contre 5 000 |
| `groups.coPresenceTrust.enabled` | exécuté, effet non isolé | `StepCoPresenceTrust` tourne ; aucune ablation ne sépare son effet des messages |
| `agents.actions.inventory.enabled` | câblé, sans objet | aucun item à porter sur le pack minimal |
| `reproduction.enabled` (défaut) | jamais déclenché | aucune naissance en 500 ticks ; condition de fusion non remplie |

## 11. Synthèse 1 — y a-t-il une cause commune ?

La disparition de la géométrie et de l'exécution locale depuis **SYNE-220 étape 3c** explique
**quatre** choses, et pas plus :

- aucun déplacement en run autonome (`ActionExecutor.MoveTowardDestination` est vide) ;
- `Produce` « exécuté » sans effet local ;
- obstacles sans géométrie où s'appliquer ;
- territoires sans positions d'agents locales.

Elle **n'explique pas** :

1. `ApplyConfiguredLayout` jamais appelé par la fabrique — omission de câblage, indépendante de la
   géométrie ;
2. `ReplaceObstacles` vide et `Obstacles` constant — un bouchon, pas une conséquence ;
3. `world.events` sans aucun consommateur — non implémenté ;
4. aucune trace pour plans, planner, engagements — observabilité, pas exécution ;
5. livres sans désir — décision V0.1, pas la géométrie ;
6. production sans source — contenu du pack, pas la géométrie ;
7. coût croissant du tick couplé — performance, sans lien avec ce qui précède.

**Conclusion** : une cause commune **partielle**. Quatre modules s'expliquent par la délégation du
monde à PRISM ; six autres ont des causes distinctes.

## 12. Synthèse 2 — profil mal réglé, ou moteur qui n'expose pas ?

**Le moteur n'expose pas ce qu'il faut.** Le profil n'est pas « mal réglé » : le profil de référence
est volontairement minimal, et c'est une décision, pas un oubli.

| Cas | Aucun réglage ne le sauvera | Un réglage suffirait | Le moteur manque | Le contenu manque |
| :-- | :-- | :-- | :-- | :-- |
| Livres | oui — observation seule par décision (BL-19) | | | |
| Événements de monde | oui — aucune implémentation | | | |
| Plans, planner, engagements | oui — aucune trace émise | | | |
| Territoires | | non : le câblage manque aussi | oui | |
| Obstacles | | | oui | |
| Production | | non | | oui — source absente |
| Instrumentaux | | oui — horizon de faim | | |

Conséquence pour la suite : **un profil plus riche ne rendra pas vivants les quatre premiers**. Il
faut du code pour cinq d'entre eux, et du contenu pour un.

## 13. Synthèse 3 — ordre de correction le plus court

1. **Câbler le layout des territoires** dans `SimulationFactory.Build` — petit, sans empreinte.
2. **Implémenter le placement des obstacles** et le consommer avant la population — moyen, sans
   empreinte.
3. **Émettre les traces** de plans, planner et engagements — petit, sans empreinte (le flux change,
   l'état non).
4. **Fournir une source de production** dans un pack dédié — moyen, pack minimal intact.
5. **Trancher `world.events`** : l'implémenter ou retirer la clé — décision, puis petit.
6. **Traiter le coût du tick couplé** — P1, indépendant des cinq points précédents.
7. **Livres** : ne rien faire. Documenter que le module est API-only et retirer l'attente du profil.

Aucune de ces étapes ne touche le profil de référence, les packs existants ni les empreintes
épinglées : tous les réglages concernés sont faux par défaut.

## 14. Défauts réels, avec ticket

| Ticket | Défaut | Priorité |
| :-- | :-- | :-- |
| REV-42 | Coût croissant du tick couplé : l'horizon 500 n'est pas atteint | **P1** |
| REV-43 | Production sans source : aucune chaîne ne peut finir | **P1** |
| REV-44 | Territoires : layout jamais appliqué par la fabrique | P2 |
| REV-45 | Obstacles : `ReplaceObstacles` vide, layout ignoré | P2 |
| REV-46 | Plans, planner, engagements : aucune trace | P2 |
| REV-47 | `world.events` : clé sans consommateur | P3 |

Les livres ne reçoivent pas de ticket : leur inactivité est une décision documentée.

**Référence manquante, à corriger un jour** : le commentaire de `OptionalPrimitivesAuditTests`
renvoie à `docs/realignment-evidence/BL19-OPTIONAL-PRIMITIVES-AUDIT.md`, qui n'existe pas dans le
dépôt. La preuve de la décision V0.1 reste le commentaire de `WorldSettings.Books` et le test
lui-même. P3, sans ticket : ce rapport le consigne.
