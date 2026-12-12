# REV-61 — Fermer les deux dettes de contrat (PRISM-144, PRISM-145)

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2` — aucune PR
**Périmètre** : `ProtocolVersion.Current`, état de soi des observations, `API_CONTRACTS.md`, `API_CONTRACTS-2.0.0.md`, schéma d'enveloppe, empreintes de campagne

---

## 1. PRISM-144 — le fil et le contrat disent la même version

**Constat de départ.** `ProtocolVersion.Current` valait `1.1.0` depuis REV-58 (champ `engagement`), mais
`API_CONTRACTS.md` déclarait encore `1.0.0` en vigueur : en-tête, §8 (« `ProtocolVersion.Current` vaut
`1.0.0` ») et historique. Le `$id` du schéma disait déjà `1.1.0`.

**Fermé.** La version de contrat est `1.1.0` partout, dans le même changement :

| Endroit | Avant | Après |
| :-- | :-- | :-- |
| `ProtocolVersion.Current` (fil) | `1.1.0` | `1.1.0` |
| `API_CONTRACTS.md` en-tête | `1.0.0` | `1.1.0` |
| `API_CONTRACTS.md` §8 | « vaut `1.0.0` » | « vaut `1.1.0` » |
| `API_CONTRACTS-2.0.0.md` | état de soi `1.0.0` | état de soi de la `1.1.0` |
| `observation-envelope.schema.json` `$id` | `1.1.0` | `1.1.0`, `self` typé |

**Ce que la mineure couvre exactement** — deux ajouts additifs, rien d'autre :

1. `engagement` sur l'entrée d'agent (REV-58) : `{action, target{x,y,z}?, targetAgentId}`, omis quand il est nul ;
2. `onPath`, `night` et `masteries` dans `self` (PRISM-145).

Aucun champ retiré, renommé, ni changé de sens. Un client `1.0.0` reste servi : la compatibilité se juge sur la
MAJOR (`ProtocolVersion.IsCompatibleWith`). Il reçoit ces clés **en plus** et doit les ignorer ; seule une MAJOR
différente est refusée en `protocol_unsupported` (`UnsupportedProtocolVersionException`).

**Test de parité ajouté** : `ProtocolContractTests.CurrentVersionMatchesTheContractAndAnOlderMinorStaysAccepted`
fige `1.1.0`, accepte `1.0.0` et `1.1.0`, refuse `0.9.0`. Si l'un des deux côtés bouge, le test tombe.

## 2. PRISM-145 — huit clés d'état de soi sur neuf

**Constat de départ.** Le contrat décrit neuf clés ; l'hôte en publiait cinq (`position`, `inventory`,
`sheltered`, `shelterSiteId`, `fatigueRecoveryBonusPermille`).

**Fermé pour trois clés, depuis une source vivante, sans copie par observation :**

| Clé | Source | Règle |
| :-- | :-- | :-- |
| `onPath` | `AgentLifecycleSystem._moveOrders` | vrai quand l'agent a un ordre de déplacement en cours |
| `night` | `CalendarSnapshot.IsNight(calendar.DayLengthTicks)` | calculé une fois par tick, au tick courant |
| `masteries` | `MasterySystem.Snapshot()` | `[{category, permille}]`, une passe par tick, `[]` si l'agent n'en a aucune ; `MasterySystem` est déjà le système qui crédite les maîtrises |

`masteries` est la seule clé omise, et seulement quand l'hôte n'a pas de système de maîtrise :
clé absente = « non publié », `[]` = « aucune maîtrise ». Le schéma et les deux contrats disent la même chose.

**Non fermé, et dit tel quel : l'outil en main.** Le noyau PRISM n'a **aucun état « outil tenu »**. Il choisit le
meilleur outil porté au moment de l'action (`BlockActionSystem` prend le `ToolTier` le plus haut de l'inventaire).
Publier la clé exigerait de décider *quelle* règle fait d'un objet l'outil en main — une décision de conception,
pas un raccordement. Je ne l'ai pas prise : la clé reste non publiée en `1.x` et en `2.0.0`, et les deux contrats
le disent.

## 3. Effet mesuré

**Empreinte couplée SYNE : inchangée `6cc161b0b9914bc8`.** Récolte identique (`log` 85, `stone` 13, chaînes 0,
fabrications 170), commandes 4 366, conflits de case 1 844, remplacements 14. Les nouvelles clés ne sont lues par
aucune décision de SYNE : le monde couplé est le même.

**Empreinte octets des campagnes PRISM : recalée une fois, avec sa raison.** Les empreintes de `Prism.Bots.Tests`
sont de **niveau octets** : elles hashent le flux publié. Un ajout additif dans `self` les déplace donc **par
construction**. Les 9 valeurs de la campagne réduite et celle de R1 sont remesurées :

| Campagne | Avant | Après |
| :-- | :-- | :-- |
| R1 cinq chaînes | `72c779a3ac97530e` | `2c53464d30df3a77` |

L'empreinte de **trajectoire** ne bouge pas, et ce n'est pas supposé : `TwoLevelFingerprintTests.
SelfStateKeysAddedInAMinorLeaveTheTrajectoryFingerprintUnchanged` prend le même tick, une fois sans les clés et une
fois avec, et vérifie que le flux sérialisé diffère alors que la trajectoire est identique. Les bots ne lisent que
position, abri et inventaire. Deux exécutions complètes de `Prism.Bots.Tests` donnent les mêmes valeurs : la
déterminisme tient.

## 4. Contrôles

- `Prism.Core` 266, Architecture 9, Contracts 25, Content 63, Viewer 100, Host 95, Bots 24 → **582/582**.
- SYNE : `Simulation.Core.Tests` 637 + `Simulation.Console.Tests` 235 → **872/872**.
- Run couplé de référence sur le binaire final : 500/500 ticks, empreinte `6cc161b0b9914bc8`, journal ci-dessus.
- 4 tests ajoutés : 3 sur l'état de soi (clés, omission, lecture depuis le mouvement et les maîtrises), 1 sur la
  parité de version, 1 sur la trajectoire (5 au total avec celui-ci).
- Arbre propre, aucun processus laissé, traces de run supprimées, aucune PR.

## 5. Ce qui reste ouvert

- **L'outil en main** : sans source, et trancher la règle est une décision de conception (même famille que la
  question « l'agent doit-il renoncer à un bloc »). Consigné, pas contourné.
- Le recalage d'empreinte octets est fait **une seule fois**, comme demandé, et la preuve du non-déplacement de
  la trajectoire est dans la suite, pas seulement dans ce rapport.
