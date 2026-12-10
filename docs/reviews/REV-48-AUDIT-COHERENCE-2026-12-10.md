# REV-48 — Audit de cohérence : les sept expériences peuvent-elles produire un résultat ?

**Date** : 10 décembre 2026. **Statut** : lecture seule. Aucun code, profil, pack ni empreinte
modifiés. **Audit amont** : [REV-41](REV-41-AUDIT-MODULES-INERTES-2026-12-10.md) et
[REV-40](REV-40-PROFIL-COMPLET-2026-12-10.md).

**Crainte du propriétaire** : « si l'ensemble de ces fonctionnalités ne fonctionne pas ensemble, le
projet n'est qu'une coquille et les sept expériences ne seront jamais possibles ».

**Réponse courte** : la coquille n'est pas vide. Six expériences sur sept ont un mécanisme réel
vérifié dans le code, et cinq packs sur sept existent. Ce qui manque est nommable et borné : un
pack, trois capacités d'analyse, deux profils mal réglés, et **un défaut unique qui bloque
aujourd'hui toute expérience couplée au-delà d'une centaine de ticks** (REV-42).

## 1. Prérequis réels, verdict par verdict

Légende : **op.** = opérationnel (vérifié dans le code), **inerte** = présent mais sans effet,
**absent** = n'existe pas, **jamais exercé ensemble** = existe mais n'a jamais tourné avec le reste.

### E1 — Colonies

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| `GroupSystem` | **op.** | 12 groupes formés en 500 ticks (REV-40) |
| Confiance par co-présence | **op.** mais hors profil | `StepCoPresenceTrust` tourne ; aucune surcouche E1 ne l'active |
| Communication coupée | **op.** | surcouche existante, 0 message vérifiable |
| Pack `livex_e1_colonies` | **absent** | `prism/content/` ne contient que les sept autres packs |
| Inférence de colonies (ECHOS) | **absent** | aucun calcul de colonie ou de stabilité spatiale dans `echos/echos/analysis/` |
| Horizon 10 000 | **bloqué** | REV-42 |

**Verdict : impossible en l'état** — pack absent et inférence absente.

### E2 — Commerce

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| Pack `livex_e2_trade` | **op.** | `prism/content/e2-trade-specialized/pack.json`, `contentHash` connu |
| `DesireKind.Trade` | **op.** | énumération `DesireFactory.cs` |
| Création d'offre | **inerte dans ce profil** | `TryCreateTradeOffer` exige `agents.actions.plans.enabled` **et** `agents.actions.inventory.enabled` ; la surcouche E2 n'active ni l'un ni l'autre |
| Commande `Echanger` de bout en bout | **op.** | `PrismExchangeCommandMapper` → `WorldActionCommandHandler.Exchange` |
| Métriques d'échanges (ECHOS) | **partiel** | `CooperationIndex` (densité de transferts) existe ; offres formulées/acceptées non calculées |
| Horizon 50 000 | **bloqué** | REV-42 |

**Verdict : exécutable après une correction nommée** — REV-51 (surcouche E2 : plans + inventaire,
seuil de confiance) et REV-42.

### E3 — Hiérarchies

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| Traits neutres | **op.** | surcouche `e3-identical-initial-traits.json` |
| Pack minimal | **op.** | `livex_minimal` 0.1.0 |
| Degré et betweenness | **op.** | `echos/analysis/social_complexity.py` |
| `influence_share`, Gini d'influence, profondeur | **absent** | aucune métrique de suivi de décision dans ECHOS |
| Horizon 10 000 | **bloqué** | REV-42 |

**Verdict : exécutable après une correction nommée** — REV-53 (métrique d'influence) et REV-42.

### E4 — Traditions

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| Population et transmission intergénérationnelle | **absent** | REV-17, phase ultérieure, décision de report |
| Tout le reste | **absent** | aucun pack, aucun profil |

**Verdict : impossible en l'état** — reporté par décision (REV-17), pas par défaut technique.

### E5 — Résilience

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| Packs `livex_e5_resilience` et `_control` | **op.** | présents, `contentHash` connus |
| Sécheresse programmée au tick 10 000 | **op.** | `perturbations` compilées (`WorldPerturbationCompiler`) et exécutées (`ScheduledUpdatesTickPhase`) |
| `perturbation_applied` | **op.** | émis par la phase, documenté dans le contrat |
| Série de mortalité (ECHOS) | **partiel** | `agent_died` ingéré ; aucune métrique de réorganisation |
| Horizon 50 000 | **bloqué** | REV-42 |

**Verdict : exécutable après une correction nommée** — REV-42 seule. Le mécanisme de perturbation
est le plus solide des sept.

### E6 — Économie

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| Packs `livex_e6_economy` et `_abundant` | **op.** | présents |
| Rareté par pack | **op.** | `initialResources` différents |
| Production | **inerte puis bloquée** | désactivée dans la surcouche E6 ; et sans source, 0 chaîne terminée (REV-43) |
| Inventaire, stockage | **inerte** | `agents.actions.inventory` faux dans la surcouche |
| Gini des stocks (ECHOS) | **op.** | `StockInequalityIndex` dans `prism_projection.py` |
| Horizon 50 000 | **bloqué** | REV-42 |

**Verdict : impossible en l'état** — la production et le stockage, qui portent l'hypothèse, sont
éteints par le profil, et la production ne peut pas finir (REV-43).

### E7 — Coopération / conflit

| Prérequis | Verdict | Preuve |
| :-- | :-- | :-- |
| Packs `livex_e7_cooperation` et `_control` | **op.** | présents |
| Mur au tick 0, corridor au tick 5000 | **op.** | `perturbations` du pack : `isolation-wall`, `corridor-opening` |
| Conflit | **op.** | `DesireKind.Attack` et `Defend` existent |
| Groupes | **op.** | surcouche E7 |
| Engagements, territoires | **inerte** | faux dans la surcouche ; sans eux, « alliance » n'a pas de mécanisme dédié |
| Métriques de coopération (ECHOS) | **op.** | `CooperationIndex`, `SpecializationIndex`, Gini |
| Horizon 10 000 | **bloqué** | REV-42 |

**Verdict : exécutable après une correction nommée** — REV-42 ; REV-54 pour observer les alliances.

## 2. Synthèse des verdicts

| Expérience | Exécutable aujourd'hui | Après correction nommée | Impossible en l'état |
| :-- | :-- | :-- | :-- |
| E1 Colonies | | | **oui** — pack et inférence absents |
| E2 Commerce | | **oui** — REV-51, REV-42 | |
| E3 Hiérarchies | | **oui** — REV-53, REV-42 | |
| E4 Traditions | | | **oui** — reporté (REV-17) |
| E5 Résilience | | **oui** — REV-42 | |
| E6 Économie | | | **oui** — profil + REV-43, REV-42 |
| E7 Coopération | | **oui** — REV-42 (+ REV-54) | |

**Aucune expérience n'est exécutable aujourd'hui**, et une seule raison est commune à cinq d'entre
elles : REV-42. Aucune n'est impossible pour une raison mystérieuse : deux le sont par des manques
nommés, une par décision de report.

## 3. Réponse à la crainte : îlots ou système ?

**Ce sont des îlots partiellement reliés, pas une coquille vide.**

Ce qui tourne ensemble pour de vrai : messages, groupes, saillance, saisons, connaissance, relais,
couplage PRISM, commandes `Aller`, `action_completed`. Mesuré dans REV-40 : 500 ticks autonomes,
10 ticks couplés, 240 déplacements, 35 717 messages.

Ce qui n'a **jamais** tourné dans le même run (vérifié, pas supposé) :

| Combinaison | Pourquoi jamais |
| :-- | :-- |
| Offre d'échange → `Echanger` réglé | plans et inventaire faux dans la surcouche E2 |
| Production → chaîne terminée | aucune source de `stone` sur le pack minimal (REV-43) |
| Territoires → appartenance → instantané | layout jamais appliqué par la fabrique (REV-44) |
| Obstacles → population → cheminement | placement jamais implémenté (REV-45) |
| Livres → connaissance (`LearnFromBooks`) | seuls les tests appellent `WriteBook` |
| Profil complet + couplage + ingestion ECHOS | REV-40 s'arrête avant l'analyse |
| Perturbation planifiée + couplage long | jamais au-delà de quelques ticks |

Contradictions internes relevées :

1. **E2** : le protocole décrit un mécanisme générique d'offre, mais son profil éteint les deux
   réglages que ce mécanisme exige.
2. **E6** : le protocole annonce stockage et contenants, le profil laisse l'inventaire éteint.
3. **E3** : la règle de décision repose sur une métrique qu'ECHOS ne calcule pas.
4. **Toutes** : les protocoles sont écrits comme des ablations d'une configuration complète qui n'a
   jamais été validée (REV-40 la fait exister, REV-41 montre qu'elle est muette par endroits).

## 4. Ce que la cible de E1 à E7 exige du moteur

Ces points ne se règlent pas en allumant un module :

1. **Colonies inférées (E1)** : un calcul de graphe de proximité et de stabilité temporelle dans
   ECHOS. Aucun composant ne le fait.
2. **Influence (E3)** : une analyse de suivi de décision entre agents, ordonnée dans le temps.
   Absente d'ECHOS.
3. **Réorganisation (E5)** : une métrique de retour à la normale après perturbation. Absente.
4. **Transmission intergénérationnelle (E4)** : mécanisme de population absent par décision.
5. **Alliance (E7)** : aucun mécanisme dédié ; la coopération est inférée des transferts, le conflit
   existe (`Attack`). Une « alliance » n'est aujourd'hui qu'une confiance élevée.
6. **Horizon** : les horizons 10 000 et 50 000 ticks supposent un coût de tick couplé stable. Il ne
   l'est pas (REV-42).

## 5. Tickets

| Ticket | Priorité | Bloque | Sujet |
| :-- | :-- | :-- | :-- |
| REV-42 | **P1** | E2, E3, E5, E6, E7 | Coût croissant du tick couplé |
| REV-43 | **P1** | E6 | Source de production |
| REV-49 | **P1** | E1 | Pack PRISM à ressources distribuées |
| REV-50 | **P1** | E1 | Inférence de colonies dans ECHOS |
| REV-51 | **P1** | E2 | Surcouche E2 : plans, inventaire, seuil de confiance |
| REV-52 | **P1** | E6 | Surcouche E6 : production et inventaire |
| REV-53 | **P1** | E3 | Métrique d'influence dans ECHOS |
| REV-54 | P2 | E7 (alliances) | Engagements et territoires dans la surcouche E7 |

REV-44, REV-45, REV-46 et REV-47 (audit précédent) ne bloquent aucune expérience : ce sont des
défauts réels, mais hors du chemin critique de E1 à E7.

## 6. Conclusion

La crainte est **fondée sur le risque, pas sur le constat**. Le moteur n'est pas une coquille : six
expériences sur sept ont leur mécanisme principal vérifié, cinq packs sur sept existent, et le
couplage fonctionne sur de courtes durées.

Mais rien ne peut être mesuré aujourd'hui : le coût du tick couplé arrête tout au-delà d'une
centaine de ticks, et deux expériences sont bloquées par des manques nommés (E1) ou des réglages
incohérents (E2, E6). Avec REV-42, REV-49 à REV-53 traités, six expériences sur sept deviennent
exécutables ; E4 reste un report assumé.
