# COMMUNICATION_PROTOCOL.md

**Composant** : SYNE
**Statut** : [STABLE]
**Dernière mise à jour** : 5 décembre 2026
**Dépend de** : `DATA_MODEL.md`, `COGNITIVE_ARCHITECTURE.md`
**Source Monographie** : §3.16 (communication inter-entités), ADR-008 (communication non confidentielle), Annexe H (config communication)

---

> ⚠ Ce document traite de la **communication entre entités dans le monde simulé** (pulsations lumineuses). Pour le transport **entre composants** (SYNE↔ECHOS↔PRISM V2, l'hôte .NET), voir `../COMMUNICATION.md` et `API_CONTRACTS.md`. Le projet Unreal et PRISM-LDK de la V1 ont été retirés le 12 décembre 2026.

## 1. Le principe : pulsations lumineuses

La communication est un **signal lumineux public**, local et dégradable :

- **Publicité** : visible de quiconque le perçoit (ADR-008 — non confidentiel). Pas de canaux privés.
- **Portée** : locale — le signal est nul au-delà du rayon effectif `transmissionRange` (**défaut 50 u.** depuis REV-39, 10 décembre 2026 — bornes [1, 70] ; le contrat écrit annonce 50 blocs, le code s'y aligne ; distincte de la portée de perception, 50 u.).
- **Limite de ligne de vue** : la portée est délimitée par la **distance** et la **ligne de vue** (`LineOfSight.IsClear` — pas de transmission à travers les obstacles).
- **Interception** : toute entité dans la portée (ligne de vue) reçoit le message **quelle que soit sa cible** — **[TRANCHÉE et livrée]** (décision n°8, SYNE-051).

(Monographie §3.16.1)

## 2. Les 7 types de messages

| Type | Usage | Exemple |
| :-- | :-- | :-- |
| **Information** | Partager une observation | « Nourriture à (85, 42) » |
| **Request** | Demander de l'aide / collaboration | « Peux-tu m'aider à chasser ? » |
| **Response** | Répondre à une requête | « Oui » / « Non » |
| **Announcement** | Diffuser une intention de formation | « Formation de groupe ! » |
| **Warning** | Alerter d'un danger | « Danger devant ! » |
| **Trading** | Proposer un échange | « 5 nourriture pour 3 eau » |
| **Acknowledgement** | Confirmer la réception | ack vers un ID de message |

Le type **Information** porte les observations partageables. **Trading** porte
désormais le protocole bilatéral d'échange en mode SYNE↔PRISM; les autres usages
sociaux conservent leurs traitements propres.

(Monographie §3.16 ; prototype V2 §07-COMMUNICATION-PROTOCOL)

## 3. Modèle de message

```text
MessageId (ulong, hash déterministe SplitMix64) | SenderId (émetteur d'origine, préservé aux relais) | TargetId (optionnel, ignore le broadcast) | Type | Payload | Confidence | Hops | Tick
```

- **MessageId** : `ulong` dérivé par hash stable (émetteur, tick, séquence) — **déterministe, aucun PRNG global** (DETERMINISM.md §3) : deux runs au même seed produisent les mêmes identifiants.
- **Confidence** : quantité portée par le message ; ajustée à la réception par la **confiance du récepteur envers l'émetteur** (`Relationships.TrustWith` — inconnue = 0.0).
- **Hops** : nombre de relais (**0** à l'émission). Le **SenderId d'origine est préservé** à chaque relais — seuls `hops+1` et la confiance changent.
- **Dégradation par hop** : **perte ~10 %/hop** (`confidence *= 0.9^hops`, `hopConfidenceDecay`, décision n°10).

## 4. Diffusion et relais

- **Diffusion** : le signal est reçu par toutes les entités dans le rayon (broadcast local), **quel que soit TargetId** (interception incluse). Dégradation = confiance amoindrie + incompréhension.
- **Relais** (SYNE-053) : un message **compris** (hors incompréhension) est relayé par le récepteur, **une seule fois par entité** (`RelaySeen`, anti-boucle), tant que `hops < maxHops` (défaut 2). Le relais partage le cap `maxSendsPerTick` et applique `confidence × hopConfidenceDecay` + `hops++`.
- **Incompréhension** : taux configurable (défaut 5 %) — tirage déterministe `SplitMix64(receiverId, messageId)` (0 PRNG global).
- **Ordre** : la communication s'exécute en **une passe par tick** (`CommunicationSystem.Step`, `PERFORMANCE.md` — `batchCommunication`), dans un ordre causal strict : **diffusion** (identifiants croissants) puis **relais** — la chaîne est bornée à `maxHops` sauts par tick.

## 5. Contraintes de bande passante et latence (Annexe H)

| Paramètre | Défaut | Note |
| :-- | :-- | :-- |
| `communication.transmissionRange` | 50 | Portée effective une pulsation (décision n°7 ; bornes [1, 70]) — **50 depuis REV-39**, 10 décembre 2026 ; le code vaut 50 (`syne/Simulation.Core/Configuration/CommunicationSettings.cs:41`). La valeur 55 était celle du jalon ph6 |
| `communication.relayEnabled` | false | Active le relais au-delà du rayon (désactivé par calibration) |
| `communication.maxHops` | 2 | Nombre maximal de sauts d'un message |
| `communication.maxSendsPerTick` | 1 | Max d'envois (y compris relais) par entité et par tick |
| `communication.maxReceivesPerTick` | 1 | Max de réceptions traitées par tick |
| `communication.incomprehensionRate` | 0.05 | Probabilité d'incompréhension |
| `communication.trustDecay` | 0.9 | Déclaré mais **non lu** par le pipeline, qui utilise `agents.trust.decayFactorPerTick` (`TICK_QUANTITIES.md` §2) |
| `communication.hopConfidenceDecay` | 0.9 | Dégradation de confiance par hop (décision n°10) |
| `communication.sendEnergyCost` | 0 | Coût fixe d'émission d'une pulsation (neutralisé par calibration) |
| `communication.sendEnergyPayloadFactor` | 0 | Coût d'émission par caractère de payload |
| `communication.receiveEnergyCost` | 0 | Coût fixe de réception d'une pulsation (neutralisé par calibration) |
| `communication.receiveEnergyPayloadFactor` | 0 | Coût de réception par caractère de payload |

**Latence** : non instantanée (optionnel) — ex. 1 tick pour 10 unités. La **vitesse de signal** (temporisation de la ligne de vue) reste un **paramètre configurable** (§3.16.6) **[ouvert]**.

## 6. Coûts (décision n°9 — coûts neutralisés par calibration)

Les coûts de production d'une pulsation (énergie, temps) sont **configurables** (SYNE-052) et **neutralisés par défaut** (calibration) :

- coût d'envoi : énergie = `sendEnergyCost` + `payloadLength` × `sendEnergyPayloadFactor`, soit **0 par défaut** ;
- coût de réception : énergie = `receiveEnergyCost` + `payloadLength` × `receiveEnergyPayloadFactor`, soit **0 par défaut**.

La calibration a ramené ces coefficients à zéro : à la fréquence d'émission du scénario de référence, le coût d'envoi dépassait le coût de déplacement recalibré, ce qui épuisait lentement les entités. Les coûts sont appliqués via `BodyNeeds.ExertEnergy` (émetteur à l'émission, récepteur avant traitement). Une réception **écartée par le cap** `maxReceivesPerTick` ne coûte rien.

## 7. Mécanique de réception (intégration cognitive)

1. Les messages entrants sont mis en file (`CommunicationState`), bornée par `maxReceivesPerTick`.
2. À la réception, la **confiance du message** est ajustée par la **confiance du récepteur envers l'émetteur** (`TrustWith`).
3. L'interaction est marquée (`Relationships.Interact`) : première rencontre → confiance initiale, relation connue → renforcement (véracité), décroissance `× agents.trust.decayFactorPerTick` par tick sans interaction.
4. Les messages **Information** compris alimentent croyances et mémoire. Les messages **Trading** valides sont traités par le protocole ci-dessous avant le parseur générique des observations.

## 7.1 Négociation d'échange SYNE↔PRISM

Le protocole est offre ciblée → acceptation/refus → règlement atomique dans PRISM.
L'enveloppe reste publiquement interceptable, mais le récepteur vérifie que son
identifiant correspond au destinataire déclaré. Les messages malformed, expirés,
rejoués ou adressés à un autre agent ne déclenchent pas d'action.

- SYNE ne crée une offre qu'à partir d'une décision `Trade`, avec les réglages
  `agents.actions.plans.enabled` et `agents.actions.inventory.enabled` actifs,
  un pair de confiance, un besoin faim/soif déclenché et un objet PRISM connu
  porté à au moins 2 exemplaires. L'offre transfère 1 exemplaire, donc conserve
  au moins une unité de surplus.
- Le destinataire accepte seulement si l'objet offert répond à au moins un de
  ses besoins faim/soif déclenchés et s'il possède au moins 2 exemplaires d'un
  objet répondant au besoin demandé. Le choix est déterministe : clé d'objet
  ordinalement la plus petite. Sinon, il envoie un refus explicite.
- Le demandeur choisit son besoin déclenché le plus élevé (égalité : faim).
  L'objet offert peut aussi répondre à un besoin propre si sa quantité observée
  laisse une unité excédentaire. La réponse d'acceptation
  identifie l'objet précis que le destinataire cédera; SYNE vérifie de nouveau
  le destinataire, l'offre, le besoin et l'inventaire observé avant de créer le
  règlement.
- Les objets sont classés par les tags PRISM `edible` et `drinkable`. La quantité
  est de 1 par côté; aucune monnaie, valeur d'objet, utilité économique globale
  ou résultat scientifique n'est programmé.
- Les offres expirent après `agents.actions.commitments.expiryTicks` (minimum
  technique : 1 tick). Les offres, réponses déjà traitées et règlements acceptés
  non terminés sont inclus dans le snapshot cognitif. L'identifiant de commande
  PRISM est stable par offre; l'état est effacé uniquement après un résultat
  explicite de règlement.
- PRISM reste l'autorité physique : `Echanger` vérifie proximité, perception,
  disponibilité des deux lots et capacité, puis valide les deux inventaires
  atomiquement. SYNE n'anticipe pas l'échange dans son inventaire observé.

(Monographie §3.16, prototype V2 §07)

## 8. Suivi et observabilité

- Activité exposée par `MessageSent`/`MessageReceived` (id, émetteur d'origine, cible, type, payload, hops, confiance effective) — alimente l'observabilité et les traces pour ECHOS (heatmap de communication, `SenderConcentration`...).
- Événements typés `message_sent` / `message_received` (`ExternalEvent`, `ObservabilityContract` 0.4.0) diffusés sur WebSocket (SYNE-054) — ingestion ECHOS générique.

---

## Points restés ouverts dans ce document
- **Latence de signal** (durée de traversée) : valeur à choisir — paramètre configurable (optionnel).
- Coûts/bénéfices des livres (décisions n°18/19) et modèles d'héritage — hors protocole mais liés à la transmission de connaissance.