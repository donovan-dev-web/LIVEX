# Constat de coordination collective — SYNE et PRISM

**Date** : 12 décembre 2026.
**Nature** : constat seul, lecture seule. Aucune capacité implémentée, aucun seuil, aucun contenu.
**Question unique** : qu'est-ce qui existe déjà dans SYNE pour qu'un agent sache qu'un autre exploite le
même objet, renonce, propose un échange ou se répartisse le travail — et qu'est-ce qui manque ?
**Orientation du propriétaire** (mot pour mot) : « il faut que les agents puissent prendre une décision,
la pierre peut être minée, mais ils peuvent aussi l'échanger contre une autre ressource à un autre agent,
ou travailler de manière collaborative sur un même objet en se répartissant les tâches, ou en assignant
un agent à la récolte de pierre — si on veut une émergence comportementale collective et une véritable
auto-organisation qui se forme naturellement. »

**Périmètre des preuves** : le code de `syne/Simulation.Core`, `syne/Simulation.Console` et
`prism/Prism.Host` / `Prism.Core`, les contrats (`docs/prism/API_CONTRACTS*.md`, `CommandKinds.cs`,
schémas), et le run de référence du 12 décembre 2026 (500 ticks couplés, `minimal`, graine 7,
100 agents, `configs/simulation/full.json`, empreinte `72518191ed201e19`).

---

## 1. Ce que le run de référence montre déjà

Sur 16 blocs de pierre et 26 dispatchs de récolte :

- **9 agents convergent sur la même case** `(104,71)` et visent le **même bloc**. Aucun ne sait qu'un
  autre le vise ; aucun ne renonce volontairement. Le premier qui planifie mine, les autres lisent
  `not_perceived` 80 ticks plus tard et recommencent (`docs/reviews/REV-56-VERROU-RESIDUEL-2026-12-12.md`).
- **13 unités sur 12 agents**, 0 pierre au sol, et 10 abandons de macro (3 000 agent-ticks, 6,0 % du run).
- **0 décision `Trade`** dans le run, **0 message de revendication**, **0 affectation**. La
  coordination observée est une **file d'attente par accident** : la ressource est prise par le premier
  arrivé, sans annonce, sans renoncement informé, sans répartition.

Ce n'est pas un défaut d'exécution : c'est le résultat exact de ce que le cadre permet aujourd'hui.

## 2. Mécanisme par mécanisme

### 2.1 Perception d'autrui — **partiel**

| Fait | Preuve |
| :-- | :-- |
| PRISM perçoit les agents comme entités (`PerceptionEntityKind.Agent`, priorité 0) | `prism/Prism.Core/Perception/PerceptionSystem.cs` (`PerceptionEntityKind.Agent`) |
| SYNE les reçoit en observation `entity` : **identité et position seulement** | `syne/Simulation.Console/Integration/PrismObservationMapper.cs` (`MapEntry` → `Observation(id, "entity", position, 1.0, tick, …)`) |
| La cognition en fait un fait de position (`EntityPositionPredicate`), utilisé pour choisir une cible `peer` | `syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs`, `Knowledge.Build.cs` |
| PRISM **connaît** l'action en vol de chaque agent (`CommandDispatchPhase._pending`) mais ne la publie pas | `prism/Prism.Host/Ticking/ConflictTraces.cs` (« kept for the metrics only »), `PrismHostServer.cs` |
| En mode couplé, SYNE ne perçoit rien localement | `CognitionPipeline.Coupled.cs`, test `CoupledStepTests.StepCoupled_NeverMovesAnythingLocally` |

**Verdict : partiel.** Un agent sait **où** est un autre agent, jamais **ce qu'il fait** ni **ce qu'il
vise**. Un renoncement informé est donc impossible : l'information qui le rendrait rationnel n'existe
pas dans l'observation.

### 2.2 Engagements et leur partage — **partiel (privé)**

| Fait | Preuve |
| :-- | :-- |
| Un seul type d'engagement : aide à la survie (`help-food`) | `syne/Simulation.Core/Cognition/Commitment.cs` (`RequestType`, « un seul type d'engagement (aide à la survie) ») |
| Créé chez le **demandeur** à la réception d'une `Response` positive | `CognitionPipeline.Messages.cs` (`ProcessCommitmentMessages`) |
| Cycle de vie complet : `Pending`/`Fulfilled`/`Broken`/`Expired`, `ResolvedTick`, expiration | `Commitment.cs` |
| Persisté et exposé : `agents[].commitments[]` | `SimulationSnapshotCodec.cs`, `Observability/AgentSnapshot.cs` |
| Visibilité **privée A↔B** : « pas de propagation sociale de la rupture » | `Commitment.cs`, commentaire de classe |

**Verdict : partiel.** L'engagement existe, il est honoré ou rompu, il pèse sur la confiance — mais il
est **invisible pour tout tiers**, ne porte jamais sur un objet, et ne peut pas servir de base à une
répartition (« je prends celui-ci, prends celui-là »).

### 2.3 Échange et sa déclaration au contrat — **partiel, et endormi**

| Fait | Preuve |
| :-- | :-- |
| Désir `DesireKind.Trade` et plan associé | `syne/Simulation.Core/Cognition/DesireFactory.cs`, `PlanLibrary.cs` |
| Création d'offre conditionnée : `Trade` actif, plan **et** inventaire actifs, cible `entity` perçue, confiance **> 0,5**, besoin vital déclenché (faim/soif), objet porté en **quantité ≥ 2**, aucune offre en attente | `CognitionPipeline.Exchanges.cs` (`TryCreateTradeOffer`) |
| Offre **1 ↔ 1**, unicast à un pair perçu, expiration = `commitments.expiryTicks` | `CognitionPipeline.Exchanges.cs` |
| Réponse : `accept` ou `decline` **définitif** (pas de contre-offre) ; acceptation → règlement | `CognitionPipeline.Exchanges.cs` (`ProcessIncomingOffer`, `ProcessIncomingResponse`, `PendingExchangeSettlements`) |
| `Echanger` **déclaré au contrat** avec charge utile validée | `prism/Prism.Contracts/CommandKinds.cs`, `docs/prism/API_CONTRACTS.md` (`offerId, recipientAgentId, offeredItem, offeredQuantity, requestedItem, requestedQuantity`) |
| Règlement PRISM : adjacence ≤ 3, objet perçu, stock suffisant, transfert **tout-ou-rien** | `prism/Prism.Core/Actions/ExchangeActionSystem.cs`, tests `ExchangeActionSystemTests` |
| Protocole d'offre : messages `Trading` (`offer`/`accept`/`decline`), **hors du contrat PRISM** | `Message.cs` (`MessageType.Trading`), `CognitionPipeline.Exchanges.cs` |
| Preuve de bout en bout offre → acceptation → `Echanger` → règlement : **absente** | `docs/reviews/REV-02-MECANISMES-COLLECTIFS-2026-12-10.md` |
| Blocage E2 : la surcouche laisse `plans` et `inventory` à faux, or `TryCreateTradeOffer` exige les deux | `configs/simulation/experiments/e2-trade-specialized.json`, `CognitionPipeline.Exchanges.cs` |

**Verdict : partiel.** La chaîne existe et elle est déclarée au contrat, mais elle ne se réveille que
sous faim ou soif, à un prix fixe 1 ↔ 1, sans découverte d'offre, sans connaissance du surplus
d'autrui, sans négociation. Dans le run de référence, elle ne produit **aucune** décision.

### 2.4 Affectation d'un agent à une tâche — **absent**

| Fait | Preuve |
| :-- | :-- |
| `GroupObjective`, `PropagateObjectives`, `collectiveAlignBonus` retirés (A0-3) | ADR A0-3, `docs/syne/ISSUES.md` (SYNE-076), test `AdrGroupObserverTests` |
| Ce qui reste : une préférence de groupe (`GroupDecisionPreference`) consultée **en repli** seulement | `syne/Simulation.Core/Social/GroupSystem.cs`, `CognitionPipeline.Coupled.cs` |
| La décision de groupe est **publiée**, jamais injectée dans l'utilité d'un agent | événement `group_decision`, `ObservabilityContract.cs` |
| Aucun symbole d'affectation, de rôle ou de spécialisation dans `Simulation.Core` | recherche `Assign` : aucun résultat dans la cognition |
| Le conflit de case est **constaté**, pas arbitré | `prism_cell_conflicts_total`, `ConflictTraces.cs` |

**Verdict : absent.** Rien ne permet aujourd'hui de dire « toi, la pierre ; moi, le bois ». Un groupe
peut tomber d'accord sur une décision, il ne peut pas la distribuer.

### 2.5 Module de communication — **présent, mais rien pour revendiquer**

| Fait | Preuve |
| :-- | :-- |
| 7 types : Information, Request, Response, Announcement, Warning, Trading, Acknowledgement | `syne/Simulation.Core/Communication/Message.cs` |
| Charge utile en texte libre, portée `transmissionRange` (55 par défaut), confiance −10 %/saut, relais `relayEnabled` faux, 1 envoi et 1 réception par tick | `Message.cs`, `CommunicationSettings` |
| Charges utiles réellement émises : `help-food`, offre d'échange (`offer`/`accept`/`decline`) | `CognitionPipeline.Messages.cs`, `CognitionPipeline.Exchanges.cs` |
| Partage de faits : positions d'agents et de gisements **perçus** | `WantsToShare`, `communication.shareObservedFacts` |
| « J'occupe cet objet », « il me faut X à tel endroit », « je m'arrête » : **aucun type** | `MessageType` (aucun type d'intention) |

**Verdict : présent comme tuyau, absent comme revendication.** Le canal porte une négociation
bilatérale et des faits ; il ne porte ni intention, ni occupation, ni plan.

## 3. Verdicts

| Mécanisme | Verdict | Ce qui manque |
| :-- | :-- | :-- |
| Perception d'autrui | **partiel** | l'action et la cible d'un agent perçu |
| Engagements et leur partage | **partiel (privé)** | visibilité au-delà de la paire, engagement sur un objet |
| Échange et sa déclaration au contrat | **partiel, endormi** | découverte d'offre, surplus d'autrui, ratio, contre-offre ; E2 débloqué |
| Affectation d'un agent à une tâche | **absent** | tout : rôle, affectation, distribution d'une décision |
| Module de communication | **présent** pour les faits et la négociation | revendication, intention, occupation |

## 4. Les trois capacités qui ouvrent le plus

Classement par **possibilités ouvertes pour l'émergence** rapportées au **coût**. Ce ne sont pas des
propositions à coder : c'est la matière d'une décision.

### 4.1 Publier l'activité d'autrui dans l'observation — coût faible, ouverture large

PRISM connaît déjà l'action en vol et sa cible (`CommandDispatchPhase._pending`) ; il ne les publie
pas. Ajouter `action` et `target` à l'entité `Agent` de l'observation, et les mapper dans
`PrismObservationMapper`, donnerait à SYNE la seule information qui rend le renoncement **informé** :
« cet agent mine le bloc que je visais ». C'est le prérequis de tout le reste, y compris de
l'échange et de la répartition. Coût : un champ d'observation, un mapping, une empreinte re-épinglée,
aucune règle de décision ajoutée — les agents restent libres d'en faire quelque chose ou non.

### 4.2 Élargir l'échange au-delà de la survie — coût moyen, ouverture large

Le chemin complet existe (offre, acceptation, règlement `Echanger`, tout-ou-rien testé) et il est
**dormant** : il ne se réveille que sous faim ou soif, avec un ratio 1 ↔ 1. Le débloquer (E2) est
d'abord une **décision de configuration** (REV-51), pas du code. L'élargir ensuite (offrir sur un
surplus, pas seulement sur un besoin vital) ouvrirait l'échange de pierre contre bois que le
propriétaire décrit. Coût : cognition (une raison d'échanger hors survie) et une empreinte ; le
règlement, lui, est déjà écrit.

### 4.3 Revendication d'un objet dans le monde — coût le plus élevé, ouverture la plus directe

Une revendication (« ce bloc est à moi pour N ticks ») visible dans la perception, avec expiration,
ferait exactement ce que le run de référence rate : les 9 agents de la même case se répartiraient au
lieu de se superposer. C'est la capacité la plus directe pour l'auto-organisation, et la plus chère :
état persistant, péremption, déterminisme, et une empreinte. Mesure honnête du rapport : le gain de la
voie « réservation » avait été estimé à **3 unités au mieux** sur ce monde (16 blocs pour 25 agents) —
négatif en unités, positif en comportement. La décision dépend donc de l'objectif : rendement ou
émergence.

**Ordre recommandé pour la décision** : 4.1 d'abord (faible coût, prérequis de tout), puis 4.2
(configuration d'abord, code ensuite), puis 4.3 si l'émergence prime sur le rendement.

## 5. Ce que le constat ne dit pas

- Il ne propose aucune implémentation et ne modifie rien.
- Il ne mesure pas de scénario multi-agents dédié : les chiffres viennent du run de référence et des
  traces du 12 décembre.
- Il ne confirme pas la clé de configuration exacte des groupes dans `full.json` (elle n'est pas sous
  `agents.groups`) ; le comportement de groupe constaté est celui du code, pas d'un réglage vérifié.
- La preuve de bout en bout de l'échange (offre → acceptation → `Echanger` → règlement) reste à
  écrire ; elle manque au dossier, pas au code.

## 6. Fichiers cités

- `syne/Simulation.Core/Communication/Message.cs`
- `syne/Simulation.Core/Cognition/Commitment.cs`
- `syne/Simulation.Core/Cognition/CognitionPipeline.Exchanges.cs`
- `syne/Simulation.Core/Cognition/CognitionPipeline.Messages.cs`
- `syne/Simulation.Core/Cognition/CognitionPipeline.Coupled.cs`
- `syne/Simulation.Core/Cognition/DesireFactory.cs`, `PlanLibrary.cs`, `UtilityEvaluator.cs`
- `syne/Simulation.Core/Social/GroupSystem.cs`
- `syne/Simulation.Console/Integration/PrismObservationMapper.cs`
- `syne/Simulation.Core.Tests/Adr/AdrGroupObserverTests.cs`
- `prism/Prism.Core/Perception/PerceptionSystem.cs`
- `prism/Prism.Core/Actions/ExchangeActionSystem.cs`
- `prism/Prism.Host/Ticking/ConflictTraces.cs`, `CommandDispatchPhase.cs`, `PrismHostServer.cs`
- `prism/Prism.Contracts/CommandKinds.cs`, `docs/prism/API_CONTRACTS.md`
- `docs/reviews/REV-56-VERROU-RESIDUEL-2026-12-12.md`
- `docs/reviews/REV-02-MECANISMES-COLLECTIFS-2026-12-10.md`
