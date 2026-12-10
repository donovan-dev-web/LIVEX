# REV-02 — Mécanismes collectifs en mode couplé (préparation)

**Document** : préparation de REV-02, ticket P0 du [backlog de revue](BACKLOG-REVUE-LIVEX.md)
**Statut** : préparation documentaire ; **aucun code, aucun test, aucun profil modifié**
**Date** : 10 décembre 2026
**Branche** : `review/projet-v2`
**Contrat de référence** : SYNE↔PRISM `2.0.0` — [pré-release, non en vigueur](../prism/API_CONTRACTS-2.0.0.md)
**Décisions amont** : [REV-01 — décisions du 10 décembre 2026](REV-01-CONTRAT-TICK-2026-12-10.md) (D1 à D11, C1 à C4)
**Dépend de** : REV-01 — **fait**
**Interdit** : tout recalage d'empreinte dorée. Il appartient à REV-39, en une seule passe (§7).

---

## 1. Objet et méthode

REV-02 demande d'« exécuter les mécanismes collectifs choisis dans le mode couplé », avec trois
preuves : un test à plusieurs agents où une information reçue change une décision ultérieure,
des effets physiques qui passent par PRISM, et des répétitions de même graine identiques.

Or REV-01 a établi un fait qui change la lecture du ticket : la communication et les groupes
**tournent déjà** dans `StepCoupled` (E14 : le constat F-01 de la revue de fondations est
périmé). « Rebrancher » ces systèmes serait un travail inutile. Ce document décrit donc l'état
réel, mesure ce qui est effectivement vivant, et isole le seul chaînon manquant.

Sources inspectées dans le code, au 10 décembre 2026 :

| Sujet | Source |
| :-- | :-- |
| Boucle couplée, délégué `decide`, application des observations | `syne/Simulation.Console/Integration/PrismCoupledRunner.cs`, `syne/Simulation.Console/Program.cs` (`RunPrismCoupledAsync`) |
| Tick cognitif couplé | `syne/Simulation.Core/Cognition/CognitionPipeline.Coupled.cs`, `CognitionPipeline.cs` (`StepSocialSystems`) |
| Émission et réception des messages | `CognitionPipeline.Observation.cs` (`EnqueueSharePulse`), `CognitionPipeline.Messages.cs`, `Decision` (`EnqueueHelpRequest`), `CognitionPipeline.Exchanges.cs` |
| Transport et réception | `syne/Simulation.Core/Communication/CommunicationSystem.cs` |
| Confiance | `syne/Simulation.Core/Cognition/Relationships.cs` |
| Groupes | `syne/Simulation.Core/Social/GroupSystem.cs`, `GroupSystem.Components.cs`, `GroupSystem.Affinity.cs`, `GroupSystem.Emergent.cs` |
| Réglages | `configs/simulation/reference.json`, `CommunicationSettings.cs`, `GroupSettings.cs`, `CommitmentSettings.cs` |
| Empreinte couplée | `syne/Simulation.Console/Integration/CoupledFingerprint.cs` |
| Persistance sociale | `syne/Simulation.Core/Persistence/SimulationSnapshot.cs`, `syne/Simulation.Console/Integration/CoupledCheckpointStore.cs` |
| Observabilité | `syne/Simulation.Console/Observability/ObservabilityTickEmitter.cs`, `syne/Simulation.Core/Observability/ObservabilityContract.cs` |
| Flux analytique | `echos/echos/analysis/prism_projection.py`, `launcher/Launcher.App/Composition/EchosAnalysisService.cs` |

Aucun test n'a été lancé, aucun build exécuté : ce document décrit ce que le code fait, lu.

---

## 2. Mécanismes collectifs existants et état réel

| # | Mécanisme | Où il vit | Tourne en couplé ? | État réel mesuré |
| :-- | :-- | :-- | :-- | :-- |
| M1 | Cycle de communication (diffusion + relais) | `CommunicationSystem.Step`, appelé par `StepSocialSystems` | **oui** | La passe s'exécute chaque tick. Le relais est **coupé** (`relayEnabled: false` dans `reference.json`). |
| M2 | Pulsation `Information` issue d'une perception | `EnqueueSharePulse`, appelé **uniquement** par `CognitionPipeline.StepEntity` | **non** | `StepEntity` est la boucle locale (perception SYNE + exécution). Le mode couplé ne l'appelle jamais : `ApplyExternalObservations` écrit mémoire et croyances mais **n'émet aucun message**. Conséquence : en couplé, aucun agent ne partage jamais ce qu'il voit. |
| M3 | Réception → croyance (provenance, confiance dégradée) | `ApplyReceivedMessages` via `StepSocialSystems` | **oui** | Fonctionne, prouvé par `CoupledStepTests.StepCoupled_DeliversMessagesAndUpdatesBeliefs` et `…_UsesReceivedResourceKnowledgeOnTheFollowingDecision` (mais ces tests **injectent** le message à la main). |
| M4 | Confiance inter-agents | `Relationships` (`Interact`, `Reward`, `Penalize`, `Tick`) | **oui** | Alimentée seulement par une réception de message, une récompense ou une pénalité. Sans message, toute confiance reste à `0.0`. La décroissance s'applique **deux fois** par tick couplé (C1, défaut, REV-39). |
| M5 | Groupes émergents et décision collective | `GroupSystem.Step`, revue tous les 10 ticks | **oui** | La revue s'exécute, avec les positions du miroir. La liaison exige une **confiance réciproque ≥ 0,3** : sans message (M2), aucune liaison, donc **aucun groupe ne peut se former**. Le repli par consensus (`IsCoupledGroupFallbackSupported`) est donc inerte de fait. |
| M6 | Engagements (demande d'aide / réponse) | `EnqueueHelpRequest`, `ProcessCommitmentMessages`, `ResolveCommitments` | **oui, si activés** | `commitments.enabled` vaut **false** par défaut : aucun `Request`, aucune `Response`. |
| M7 | Offre d'échange négociée (BDI bilatéral) | `CognitionPipeline.Exchanges.cs` | **oui, si activé** | Exige `plans.enabled` **et** `inventory.enabled` **et** `TrustWith(destinataire) > 0,5`. La première réception porte `initialTrust` = 0,5, donc la condition échoue : il faut au moins deux interactions. Sans M2, il n'y a pas de première interaction. |
| M8 | Règlement physique d'un échange | `PrismExchangeCommandMapper` → `Echanger` → `ExchangeActionSystem` (PRISM) | **oui** | Le règlement passe bien par PRISM, atomique, avec `offerId`. Le protocole complet (surplus → offre → acceptation) reste REV-15. |
| M9 | Appartenance de groupe vers PRISM, ACL de groupe | `DefinirAcces`, `groupMembership` | **non, par décision** | D3 / option B : PRISM reçoit `groupMembership: null`, une ACL de groupe est **stockée et inerte**. Rien à exécuter. |
| M10 | Population (naissance, mort, transmission) | `BirthSystem`, `DeathSystem` | **non, par décision** | `managePopulation: false` (D4). Population fixe, non déclarée dans les métadonnées de run (écart §4.6). |
| M11 | Relais de messages de proche en proche | `RelayPass` | **non, par configuration** | `relayEnabled: false`. Multiplierait le volume de messages ; sans motif propre il reste hors périmètre. |
| M12 | Territoires, saisons, livres | boucle locale SYNE | **non** | Mécanismes de monde local, sans équivalent dans le contrat couplé. Hors périmètre. |

**Conclusion factuelle** : les systèmes collectifs sont branchés, mais la seule source de message
qui fonctionnerait sans configuration spéciale (M2) est **hors du chemin couplé**. En couplé de
référence, le nombre de messages émis est donc **zéro**, la confiance reste nulle, aucun groupe
ne se forme, et aucune croyance ne vient d'un pair. Le mécanisme collectif le plus important est
présent dans le code et mort dans le mode couplé.

---

## 3. Périmètre retenu pour REV-02

### 3.1 Retenus — doivent tourner en mode couplé

| Mécanisme | Ce que REV-02 doit garantir |
| :-- | :-- |
| M2 — partage d'une perception sous forme de pulsation `Information` | produit une pulsation depuis les observations PRISM appliquées, sans passer par la boucle locale |
| M3 — réception → croyance | prouvé avec un message **produit par le système**, pas injecté à la main |
| M4 — confiance | alimentée par la réception réelle, décroissance inchangée (C1 reste REV-39) |
| M5 — groupes et consensus | formation atteignable en couplé, décision collective sans effet physique propre |
| M6 — engagements | restent désactivés par défaut, mais testables en couplé si activés |
| M7/M8 — échange | le règlement physique reste dans PRISM ; rien à changer ici, à couvrir par un test |

### 3.2 Hors périmètre

| Sujet | Motif |
| :-- | :-- |
| ACL de groupe effectives (M9) | D3, option B. Aucun ticket ne paie une version MAJEURE pour un droit inutilisé. |
| Population, naissance, mort, transmission (M10) | D4. REV-17 dépend d'un cadre non ouvert. |
| Déclaration de population fixe dans les métadonnées | Métadonnée de run, aucun effet d'empreinte : à traiter avec la persistance/provenance (REV-12), pas ici. |
| Relais (M11) | Configuration ; changer le défaut changerait le volume de messages sans décision associée. |
| Portée 50 blocs (C3) | REV-39. REV-02 ne touche pas la valeur 55 et n'écrit aucun test qui la fige. |
| Décroissance unique (C1) | REV-39. REV-02 n'ajoute **aucune** assertion qui figerait 0,81. |
| Trait de vitesse à l'incarnation (C2), `Aller` en une complétion (D6) | REV-39. |
| Arbitrage équitable (D5, option B) | REV-03. |
| Protocole d'échange complet | REV-15. |
| Territoires, saisons, livres (M12) | Aucun équivalent dans le contrat couplé. |

---

## 4. Comportement attendu, tick par tick

### 4.1 Partage d'une perception (M2) — comportement cible

| Moment | Étape SYNE | Ce qui se passe |
| :-- | :-- | :-- |
| fin du tick `t−1` | application des observations | PRISM a publié les observations de `t−1` ; le miroir de monde reçoit les positions, l'inventaire et les résumés de région |
| ouverture de `t` | S1–S3 | besoins, préférence de groupe, délibération par identifiant croissant. **Aucune pulsation n'est encore construite** |
| `t`, S5 | communication | pour chaque agent, dans l'ordre des identifiants, une pulsation `Information` au plus est construite depuis les observations appliquées à `t−1` (entité ou gisement, sociabilité ≥ 0,5), puis la diffusion et la réception ont lieu |
| `t`, S5 | réception | chaque destinataire dans la portée reçoit, la confiance est établie ou renforcée (`Interact`), la croyance est écrite avec la provenance `message-<émetteur>` |
| `t`, S6 | groupes | si `t % reviewIntervalTicks == 0`, la revue a lieu avec les positions du miroir |
| `t+1` | S3 | la décision peut s'appuyer sur la croyance reçue. **Pas avant.** |
| `t+1` | S7 | la décision traduite en commande (`Aller`, `ObtenirObjet`, …) part vers PRISM |
| `t+1` | P2–P4 | PRISM exécute ; l'effet physique est publié dans les événements du tick |

Trois invariants de cette chaîne :

1. une information reçue au tick `t` ne peut changer une décision qu'au tick `t+1` ou plus tard —
   déjà vrai, puisque S5 suit S3 ;
2. aucun message ne traverse le contrat ; l'effet physique n'existe que par une commande ;
3. une pulsation au plus par agent et par tick, avec le budget `maxSendsPerTick` partagé, comme
   dans la voie locale.

### 4.2 Groupes et décision collective (M5)

| Moment | Ce qui se passe |
| :-- | :-- |
| `t % 10 == 0` | les composantes connexes du graphe de confiance réciproque ≥ 0,3, avec au moins une croyance ou un but partagé, de taille ≥ 3, deviennent des groupes |
| même tick | leader = plus forte confiance entrante (départage par identifiant minimal) ; décision collective adoptée si le quorum de 0,5 est atteint |
| tick suivant | un membre dont la décision individuelle est `Idle` peut prendre l'action du consensus, avec la preuve `group_consensus` ; le consensus ne modifie **jamais** les scores d'utilité individuels |
| tous les ticks | aucun effet physique n'est créé par un groupe : seule une commande de SYNE à PRISM produit une position ou un inventaire |

Cohérence : ce comportement est celui de `GroupSystem` hors couplé. REV-02 ne change pas la
règle de liaison ; il rend la condition de confiance **atteignable** en couplé.

### 4.3 Engagements et échange (M6, M7, M8)

- `commitments.enabled = false` par défaut : aucune `Request`, aucune `Response`, aucun
  engagement. REV-02 ne change pas ce défaut ; il ajoute le cas de test « activé en couplé ».
- L'offre d'échange reste conditionnée à `plans` et `inventory`. Elle n'est pas le sujet de
  REV-02 ; le test couvre seulement que le règlement accepté produit une commande `Echanger` et
  que l'effet apparaît dans `TickResult`, jamais dans SYNE.

### 4.4 Conformité au contrat 2.0.0, mécanisme par mécanisme

| Point du contrat | État | Verdict |
| :-- | :-- | :-- |
| §5 D1 — SYNE seul propriétaire de la communication, PRISM n'apprend rien | vrai | **conforme** |
| §9 — aucun message ne traverse le contrat | vrai | **conforme** |
| §9 — un message reçu à `t` agit au plus tôt à `t+1` | vrai (S5 après S3) | **conforme**, à prouver par un test de latence |
| §9 — portée 50 blocs, positions `t−1` | le code vaut 55 ; en couplé les positions du miroir sont celles du tick `t−1` | **écart C3, REV-39** ; les positions, elles, sont conformes |
| §3.4 C1 — une seule décroissance par tick | deux décroissances | **écart C1, REV-39** |
| §4 — groupes, liens, décisions collectives appartiennent à SYNE | vrai | **conforme** |
| §10 — population fixe pendant le run | vrai (`managePopulation: false`) | **conforme** |
| §10 — la fixité est **déclarée** dans les métadonnées | aucune déclaration | **écart**, hors REV-02 (§3.2) |
| §5 D3 — ACL de groupe inertes, seuls les droits par agent s'appliquent | vrai, l'hôte envoie `groupMembership: null` | **conforme** |
| §2 — aucun message ne transporte besoin, plan, utilité, message social | vrai : la pulsation porte un fait perçu (`entity\|…` ou `node\|…`) | **conforme** |
| Attendu de fait — une information peut changer une décision ultérieure | la seule source de message non configurée est hors du chemin couplé | **écart de fait**, objet principal de REV-02 |

---

## 5. Tests à ajouter

Aucun test n'est écrit par ce document. Les fichiers existants sont nommés pour être **étendus**,
avec les cas précis.

### 5.1 `syne/Simulation.Core.Tests/Simulation/CoupledStepTests.cs`

Fichier existant, à étendre. C'est le foyer naturel : il exerce déjà `StepCoupled` seul.

| Cas | Ce qu'il prouve |
| :-- | :-- |
| `StepCoupled_EmitsInformationPulsesFromAppliedObservations` | deux agents dans la portée, observations appliquées, une pulsation `Information` apparaît dans `Communication.LastSent` avec le contenu canonique de l'observation |
| `StepCoupled_EmitsAtMostOnePulsePerAgentPerTick` | trois observations partageables, une seule pulsation émise (même règle que la voie locale) |
| `StepCoupled_EmitsNothingBelowSociabilityThreshold` | sociabilité < 0,5 : aucune pulsation, aucune croyance de provenance `message-` |
| `StepCoupled_SharingDisabled_KeepsTheTrajectoryPinned` | partage désactivé (défaut) : `LastSent` vide, confiance nulle, croyances identiques à l'ancienne référence — c'est le test de non-recalage |
| `StepCoupled_ReceivedPulseChangesTheDecisionOnlyAtTheNextTick` | décision du tick de réception identique au témoin, décision du tick suivant différente |
| `StepCoupled_BeliefFromAPulseCarriesTheSenderAsSource` | `Belief.Source == "message-<id>"`, confiance dégradée par la fiabilité |
| `StepCoupled_FormsAGroupOnlyAfterReciprocalInteraction` | sans pulsation : aucun groupe au tick 10 ; avec pulsations : groupe formé, leader et cohésion exposés |
| `StepCoupled_GroupConsensusProducesADecisionNotAPhysicalEffect` | la décision retenue porte la preuve `group_consensus` et la position du monde miroir ne change pas |
| `StepCoupled_CommitmentsEnabled_ExchangesRequestAndResponse` | avec `commitments.enabled` : `Request` puis `Response`, engagement créé chez le demandeur |

Tests à **ne pas** ajouter ici (ils figeraient un défaut ou une décision d'un autre ticket) :
une assertion sur une décroissance de confiance de 0,81 (C1, REV-39), une assertion sur une portée
de 55 blocs (C3, REV-39), une assertion sur le profil de corps (C2, REV-39).

### 5.2 `syne/Simulation.Console.Tests/PrismCoupledRunnerTests.cs`

Fichier existant, à étendre. Il couvre déjà la latence d'observation à la reprise et l'attribution
des refus.

| Cas | Ce qu'il prouve |
| :-- | :-- |
| `SameTickObservationCannotChangeTheSameTickCommand` | l'observation du tick `t` est appliquée **après** `decide(t)` : la commande de `t` est indépendante d'elle |
| `TwoRunsWithTheSameSeedEmitTheSameCommandStream` | deux exécutions, même graine, même hôte simulé : flux de commandes identique, octet pour octet |
| `MessagesOfTwoAgentsReachTheOtherAgentThroughTheRunner` | deux agents réels dans une `SimulationLoop`, hôte `step` qui renvoie leurs observations : une pulsation émise, une croyance reçue, la commande suivante en dépend |

### 5.3 `syne/Simulation.Console.Tests/PrismWorldSynchronizerTests.cs`

Fichier existant, à étendre : la distance d'une pulsation est celle des positions **du miroir**,
appliquées par `PrismWorldSynchronizer`.

| Cas | Ce qu'il prouve |
| :-- | :-- |
| `MessageDistanceUsesTheMirrorPositionsOfTheReceivedTick` | après `Apply`, un couple situé de part et d'autre de la portée ne s'échange pas ; rapproché, il s'échange |
| `MirrorPositionsAreTheOnesUsedByTheNextCoupledDecision` | la position lue par la décision de `t+1` est celle de l'observation de `t` |

### 5.4 `syne/Simulation.Core.Tests/Persistence/CognitionOnlySnapshotTests.cs`

Fichier existant, à étendre, parce que l'état collectif devient réellement non vide.

| Cas | Ce qu'il prouve |
| :-- | :-- |
| `GroupsTrustAndOutgoingMessagesSurviveTheSnapshotRoundTrip` | groupes, liens, confiance et messages en file reviennent identiques (déjà partiellement couvert : vérifier, ne pas dupliquer) |
| `PendingExchangeOffersSurviveTheSnapshotRoundTrip` | les offres en attente et les acceptations reviennent identiques |

### 5.5 `syne/Simulation.Console.Tests/CoupledCheckpointStoreTests.cs`

Fichier existant, à étendre : une reprise ne doit renvoyer aucun message déjà émis.

| Cas | Ce qu'il prouve |
| :-- | :-- |
| `ResumeAfterACoupledCheckpointDoesNotResendAMessage` | le message en file au checkpoint n'est pas réémis deux fois ; les groupes actifs sont restaurés |

### 5.6 `syne/Simulation.Core.Tests/Communication/CommunicationSystemTests.cs`

Fichier existant, à étendre légèrement. Aucun test de portée n'est ajouté.

| Cas | Ce qu'il prouve |
| :-- | :-- |
| `RelayStaysDisabledUnderTheReferenceProfile` | le relais est bien coupé : aucun message relayé même à deux sauts possibles |
| `ReceiveEstablishesThenStrengthensTrust` | première réception → 0,5 ; seconde → renforcée : c'est la condition d'atteignabilité de l'échange (M7) |

### 5.7 ECHOS — seulement si la question 4 est tranchée « oui »

Si le flux d'observabilité SYNE est branché en couplé (§6.2), l'ingestion se teste dans
`echos/echos/tests/test_syne_echos_integration.py` et `echos/echos/tests/test_catalog.py` :
`message_sent`, `message_received`, `group_formed`, `group_decision` ingérés, `MessageVolume` et
`AverageTrustLevel` non nuls. Pas avant cette décision.

---

## 6. Ce qui sera observable dans ECHOS

### 6.1 État actuel, vérifié dans le code

| Fait | Preuve |
| :-- | :-- |
| Le chemin couplé ne construit **aucun** `ObservabilityTickEmitter` ni `ObservabilityServer` : le serveur de contrôle y est `healthOnly` | `Program.cs`, `RunPrismCoupledAsync` ; les émetteurs ne sont construits que dans les chemins local, `--serve`, `--autostart` et le contrôleur |
| Un run couplé ne publie donc ni `snapshot` SYNE, ni `message_sent`, ni `message_received`, ni `group_formed`, ni `group_dissolved`, ni `group_decision` | `ObservabilityTickEmitter.EmitCurrentTickAsync` n'est jamais atteint en couplé |
| ECHOS ne projette du couplé que ce que PRISM publie (`metrics`, `world_snapshot`, `entity_snapshot`) et y ajoute les indicateurs PRISM | `echos/echos/analysis/prism_projection.py`, `EchosAnalysisService.AnalyzeRunAsync` (`prism-indicators`) |
| Les routes sociales (`/api/runs/{id}/native-groups`, `/api/trust-graph`, `/api/beliefs/{id}`) n'ont aucune source pour un run couplé | elles lisent le contexte `agents`/`groups` d'un snapshot SYNE |
| L'état social existe pourtant, et il est persisté : groupes, liens, confiance, messages sortants, engagements | `SimulationSnapshot.cs` (`Groups`, `Trust`, `OutgoingMessages`, `Commitments`) ; `CoupledCheckpointStore` écrit ce snapshot |

Conséquence à écrire sans détour : **aujourd'hui, un run couplé est socialement aveugle pour
ECHOS**. Ce n'est pas un défaut du contrat — D1 range l'observabilité des messages dans le
contrat SYNE — mais un chaînon manquant du branchement.

### 6.2 Si le flux SYNE est branché en couplé (question 4)

| Ce qui deviendrait observable | Source d'événement | Métrique ECHOS correspondante |
| :-- | :-- | :-- |
| chaque pulsation émise, avec émetteur, type, sauts, confiance | `message_sent` | `MessageVolume`, `MaxMessageHops`, `GossipAmplification` |
| chaque réception, avec compréhension et confiance effective | `message_received` | densité du graphe, analyse causale par entité |
| formation et dissolution de groupes | `group_formed`, `group_dissolved` | `GroupFormationRate`, `GroupDissolutionRate`, `AverageCommunitySize` |
| décision collective adoptée | `group_decision` | `DissolvedGroupSuccessShare`, consensus moyen |
| confiance et croyances par agent | snapshot `agents[]` | `AverageTrustLevel`, `NetworkDensity`, `ClusteringCoefficient`, `InferredCommunities` |
| décisions et preuves | `decision_made` | traces décisionnelles, `NativeGroups` |
| coût du dispatch de messages | (aucun) | la domiciliation de la pulsation n'ajoute pas de trame PRISM |

Sans ce branchement, la seule preuve de REV-02 reste un test ; aucune campagne ne pourrait
mesurer l'effet collectif. C'est le motif de la question 4.

---

## 7. Empreintes : ce qui change, ce qui ne doit pas changer

### 7.1 Ce que couvre l'empreinte couplée

`CoupledFingerprint.Compute` hache, en représentation binaire exacte et par identifiant croissant :
le tick final, la position de chaque entité, puis faim, soif, fatigue et énergie. **Aucun état
social n'y figure** : ni croyance, ni confiance, ni groupe, ni message.

Deux conséquences :

1. un changement purement social est **invisible** dans l'empreinte couplée — d'où l'exigence
   d'un second relevé (groupes, confiance, messages) dans les tests de répétition ;
2. un changement social qui modifie une décision finit par déplacer une position, et devient
   alors visible — mais seulement au tick où la décision change.

### 7.2 Ce qui ne change pas dans REV-02

| Empreinte | Pourquoi elle ne bouge pas |
| :-- | :-- |
| checksums dorés SYNE (`DeterminismRegressionTests.GoldenChecksum_IsPinned`, `Ph10DeterminismBaselineTests`) | le partage est livré **désactivé par défaut** ; le chemin local n'est pas modifié |
| empreinte couplée des runs de référence | aucune pulsation émise tant que le partage est éteint : croyances, confiance, décisions et positions identiques |
| empreintes PRISM, `contentHash` des packs | REV-02 ne touche ni le monde, ni le contenu, ni les phases PRISM |

### 7.3 Ce que REV-39 devra recaler, et pourquoi

| Changement | Effet sur la trajectoire | Premier effet attendu |
| :-- | :-- | :-- |
| partage activé par défaut en couplé | des croyances viennent de pairs : cibles crues nouvelles, décisions différentes, positions divergentes | premier tick où une pulsation est reçue : confiance et croyances divergent ; premier tick où elle devient la meilleure cible : positions divergentes |
| C1 — décroissance unique | confiance ×0,9 au lieu de ×0,81 : liens plus durables, groupes plus stables | premier tick cognitif |
| C3 — portée 55 → 50 | moins de destinataires par pulsation | premier message émis à 51–55 blocs |
| C2 — profil de corps | budgets de déplacement différents | premier pas d'un agent dont `speedPermille ≠ 1000` |
| D6 — une seule complétion pour `Aller` | flux d'événements plus court | premier `Aller` accepté |

Ces cinq motifs entrent dans **la même** passe, avec une seule référence datée et le premier tick
de divergence de chaque motif (REV-01 §10.2). REV-02 ne recale rien et ne crée aucune référence.

---

## 8. Critères d'acceptation de REV-02

1. **Portée** : les mécanismes M2 à M8 tournent en mode couplé ; M9 à M12 restent hors périmètre,
   sans modification.
2. **Preuve d'influence** : un test à plusieurs agents montre qu'une pulsation **produite par le
   système** (pas injectée) devient une croyance au tick `t`, et change une décision au tick
   `t+1` — et non au tick `t`.
3. **Latence** : aucune décision du tick `t` ne dépend d'une observation ou d'un message du tick
   `t`. Vérifié par un test dédié.
4. **Unicité** : une pulsation `Information` au plus par agent et par tick, budget
   `maxSendsPerTick` respecté, aucune émission sous le seuil de sociabilité.
5. **Effet physique** : toute conséquence d'une décision collective (déplacement, prélèvement,
   échange) apparaît dans les événements de `TickResult` et **jamais** comme une écriture SYNE ;
   les positions du miroir ne changent que par application d'une observation PRISM.
6. **Répétition** : deux runs de même graine et de même configuration produisent le même flux de
   commandes, les mêmes événements par type et le même relevé social. Le relevé social est
   explicite (groupes, confiance, messages), parce que l'empreinte couplée ne le couvre pas.
7. **Non-recalage** : les empreintes dorées existantes ne bougent pas dans ce ticket. Le partage
   est livré derrière un drapeau **désactivé par défaut** ; son activation par défaut appartient
   à REV-39. Aucun test n'est modifié pour absorber un changement de trajectoire.
8. **Persistance** : un checkpoint couplé capture l'état social (groupes, confiance, messages en
   file, offres) ; une reprise ne renvoie aucun message déjà émis.
9. **Suites** : `Simulation.Core.Tests` et `Simulation.Console.Tests` passent, avec au moins les
   cas du §5 ; les tests `CoupledStepTests` et `PrismCoupledRunnerTests` existants passent
   **sans retouche**.
10. **Ce que le ticket ne fait pas** : pas de portée à 50, pas de décroissance unique, pas de
    profil de corps, pas de `Aller` en une complétion, pas d'arbitrage équitable, pas de
    population déclarée, pas d'ACL de groupe, pas de relais, aucune nouvelle référence
    d'empreinte.

---

## 9. Décisions prises sans attendre le propriétaire

Chacune ne change ni la vision ni le contrat déjà décidé ; elle est donc tranchée ici.

1. **Le point d'émission du partage est l'application des observations**, pas la boucle locale :
   même règle (`WantsToShare`), même contenu canonique, un seul point d'appel de plus.
2. **Une pulsation par agent et par tick**, avec la première observation partageable dans l'ordre
   canonique : c'est déjà la règle de la voie locale (`announced`), la répéter évite deux régimes.
3. **Le drapeau d'activation est `communication.shareObservedFacts`, faux par défaut** : c'est la
   convention du dépôt (« désactivé par défaut ⇒ empreintes inchangées »), et cela garde REV-02
   hors de la passe de recalage.
4. **La portée reste 55 dans le code** : la valeur 50 est une décision de REV-39 (C3). Écrire 50
   ici créerait un second recalage.
5. **Le relais reste coupé** : la décision n'existe pas, et il multiplierait les messages d'un
   facteur non mesuré.
6. **Les groupes ne changent pas de règle** : la condition de liaison reste la confiance
   réciproque ; REV-02 rend seulement la confiance atteignable en couplé.
7. **Aucun message ne porte de besoin, de plan ou d'utilité** : le contenu reste un fait perçu
   (`entity|…`, `node|…`), conforme au §2 du contrat.
8. **L'ordre S5 après S3 est conservé** : il garantit la latence d'un tick ; le déplacer serait un
   changement de sémantique non demandé.
9. **La déclaration de population fixe sort de REV-02** : c'est une métadonnée de run, sans effet
   d'empreinte, à traiter avec la provenance (REV-12).

---

## 10. Questions à trancher par le propriétaire

Quatre points seulement. Chacun change le comportement observable ou le périmètre scientifique.

**Q1 — Que partage un agent : tout ce qu'il perçoit, ou seulement ce qu'il juge nouveau ?**
Partager toute perception partageable (une par tick, la première dans l'ordre canonique) est le
comportement le plus proche de la voie locale, donc le plus défendable. Partager seulement un fait
non encore cru réduirait le volume et l'effet de saturation, mais introduit un jugement
épistémique nouveau (« est-ce nouveau pour moi ») que rien ne tranche aujourd'hui. Ce choix fixe
la densité d'information, donc la vitesse d'émergence des groupes.

**Q2 — La confiance peut-elle naître de la seule co-présence, ou reste-t-elle liée à une
interaction ?**
Aujourd'hui elle naît d'une réception, d'une récompense ou d'une pénalité. Conséquence directe :
dans un profil qui coupe la communication (E1, `maxSendsPerTick: 0`), **aucun groupe ne peut se
former**, y compris dans le bras qui active `GroupSystem` — ce qui vide de sens le contraste prévu
par REV-14. Accorder une confiance initiale par proximité est une règle collective nouvelle, à
décider explicitement, pas un correctif.

**Q3 — Le partage consomme-t-il le budget d'envoi, ou dispose-t-il de son propre budget ?**
Avec `maxSendsPerTick: 1`, un agent qui partage une perception ne peut plus répondre à une
demande d'aide ni envoyer une offre dans le même tick. Budget partagé = discipline stricte et
priorité à décider ; budget dédié = deux canaux simultanés et un volume doublé. Le choix change
le volume de messages, donc toutes les mesures de propagation.

**Q4 — Branche-t-on le flux d'observabilité SYNE dans les runs couplés ?**
Sans lui, ECHOS ne voit ni messages, ni groupes, ni confiance pour un run couplé (§6.1) : la
campagne pourra compter des stocks, jamais une structure sociale. Avec lui, les métriques sociales
deviennent mesurables, au prix d'un débit supplémentaire par tick et d'un branchement à spécifier
(canal WebSocket, ou fichier de flux archivé dans le run). La question est de périmètre : REV-02,
ou un ticket dédié avant REV-08.

---

## 11. Ce que ce document ne fait pas

- Il ne modifie aucun fichier de code, de test, de configuration ou de profil.
- Il ne lance aucun test, aucun build, aucune mesure.
- Il ne recalcule ni ne recale aucune empreinte, et ne crée aucune référence datée.
- Il ne modifie ni le contrat `1.0.0` gelé, ni la pré-release `2.0.0`, ni les décisions de REV-01.
- Il ne pousse aucune branche et n'ouvre aucune PR.

**Auteur** : proposition d'agent, sur mandat de préparation de REV-02, le 10 décembre 2026.
**Aucun code et aucun test n'a été modifié par cette mission documentaire.**
