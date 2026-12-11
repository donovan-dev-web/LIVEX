# REV-50 — Allègement des émissions (11 décembre 2026)

Audit complet des émissions de SYNE, puis un seul retrait. **Le flux d'observabilité était déjà
presque entièrement de la donnée brute** : la consigne a trouvé peu à retirer, et c'est le
résultat honnête de l'audit.

- **Retiré** : `readCount` dans `books[]` du snapshot — un compte recalculable, réémis à chaque
  tick.
- **Gardé** : tout le reste, parce que chaque agrégat restant est lu par un protocole, un test,
  le launcher, ECHOS, ou strictement nécessaire à l'inspection. Liste et citations au §3.
- **Aucune empreinte déplacée**, aucun comportement d'agent modifié, contrat SYNE↔PRISM intact.

## 1. Ce qui est retiré

| Champ | Message | Motif du retrait | Volume |
| :-- | :-- | :-- | :-- |
| `books[].readCount` | `snapshot`, un livre par tick | valait `readers.Count`, dans le **même message**, juste à côté de `readers[]` ; aucun lecteur côté ECHOS (modèle `Book` sans ce champ), aucun côté launcher | ≈ 15 octets par livre et par tick (`"readCount":1,`) |

Le champ est retiré du JSON, de l'enregistrement `BookSnapshot` et de son calcul. La propriété
`Book.ReadCount` du monde reste : c'est un état interne, pas une émission.

La version du **contrat d'observabilité** passe de `0.6.0` à `0.7.0` (retrait de champ), avec
la note datée dans `ObservabilityContract.cs`. `docs/syne/API_CONTRACTS.md` est aligné. Le
contrat **SYNE↔PRISM ne change pas** : ce n'est pas le même document ni la même famille de
messages.

## 2. Volume avant / après, par tick

Profil de référence (couplé, `full.json`, 100 agents) : **0 octet par tick**. Les livres sont
désactivés par défaut (`world.books.enabled`), donc `books[]` est vide dans tous les runs
mesurés : le retrait ne change rien de mesurable sur ce profil.

Quand un livre est émis : **≈ 15 octets par livre et par tick** en moins, soit `"readCount":1,`.
Pour un run de 10 000 ticks avec 3 livres, cela fait environ 450 ko. C'est une projection
arithmétique sur la forme sérialisée, **pas une mesure sur run** : aucun profil mesuré
n'active les livres.

Aucune promesse de gain de tick n'est faite ici, et aucun gain de tick n'a été mesuré.

## 3. Ce qui est gardé, et pourquoi

| Émission | Nature | Pourquoi elle reste | Preuve |
| :-- | :-- | :-- | :-- |
| `decision_made` (1 par agent et par tick) | donnée brute : intention, état de décision, utilité, tick de décision, cible | c'est la décision brute que la consigne demande de garder ; c'est la cognition BDI inspectable | `EventSensor.Cognition.cs` |
| `snapshot.agents[]` (position, inventaire, croyances, objectifs) | donnée brute | position et croyance brutes, base de toute analyse | `WorldSnapshot.cs` |
| `snapshot.actions[]` et événement `action_completed` | donnée brute, dupliquée entre snapshot et événement | duplication de **donnée brute**, pas un agrégat ; ECHOS ingère les deux | `ObservabilitySerializer.cs`, `EventSensor.Core.cs` |
| `tick_summary.aliveCount` | agrégat (un compte) | ECHOS exige **un `tick_summary` par snapshot, sur le même tick** | `Simulation.Console.Tests/BatchStreamExportTests.cs`, `ObservabilityChainedLoopTests.cs` |
| `groups[].size` | agrégat (= `members.Count`) | lu par le launcher pour l'inspection | `launcher/Launcher.App/Composition/EchosTelemetryService.cs` (`ReadInt32(item, "size")`), `Views/GroupsGraphControl.cs` |
| `groups[].cohesion`, `consensus` | moyennes | lues par ECHOS (modèle `Group`) et par le launcher | `echos/echos/ingestion/models.py` |
| `groups[].maxBondDistance`, `meanBondDistance` | maximum et **moyenne** | lus par le protocole **E3 — Hiérarchies** et par un test d'ADR | `docs/experiments/E3-HIERARCHIES.md`, `AdrGroupObserverTests.cs` |
| `territories[].memberCount` | agrégat (= `members.Count`) | **deux tests** l'exigent explicitement | `ObservabilityTerritoryTests.cs`, `Simulation.Core.Tests/World/TerritoryTests.cs` |
| `resources[].quantity` | total de réserve | lu par ECHOS (modèle `Resource`) | `echos/echos/ingestion/models.py` |
| `world_delta`, `crop_*`, `item_*`, `message_*`, `group_*`, `agent_*` | événements bruts | faits datés par entité | `ObservabilityTickEmitter.cs` |
| Résumés console de fin de run (`write-back`, `production`, contenu PRISM) | agrégats | **surface d'inspection** de chaque run ; c'est ce qu'on lit pour juger une campagne | `Simulation.Console/Program.cs` |
| `PrismCoupledProfile` (durées, compteurs par phase) | agrégats | mesure de performance demandée par le projet ; hors flux d'observabilité | `Simulation.Console/Integration/PrismCoupledProfile.cs` |

Résultat de l'audit : sur treize familles d'émissions, **une seule** portait un agrégat
recalculable sans consommateur. Les autres sont soit de la donnée brute, soit nécessaires.

## 4. Empreintes

| Empreinte | Avant | Après | Mouvement |
| :-- | :-- | :-- | :-- |
| Empreinte couplée (500 ticks, graine 7, 100 agents) | `a9726c172c197cf7` | `a9726c172c197cf7` | aucun |
| `contentHash` pack minimal | `603EBB24…B16EE9E1` | identique | aucun |
| Monde v2 (12345 / 424242 / 999) | `4944269235643745336` / `610198352612439893` / `4159988830176041141` | identiques | aucun |
| Neuf campagnes dorées | valeurs du 11 décembre | identiques | aucun |

Compteurs du run identiques : `log` 85, `stone` 2, fabrications 170, chaînes 0, refus (a) 7 /
(b) 6, 24 abandons, 0 agent à deux pierres. L'observabilité n'entre pas dans l'empreinte
couplée, et le correctif ne touche ni le monde, ni la cognition, ni le contrat SYNE↔PRISM.

## 5. Suites

- SYNE : **871/871** (`Simulation.Core.Tests` 636, `Simulation.Console.Tests` 235).
- PRISM : **576/576**, non modifié par ce correctif.

## 6. Question pour Donovan

Le seul agrégat restant qui serait retirable sans casser un test est `territories[].memberCount` :
deux tests l'exigent aujourd'hui. **Faut-il retirer le champ et adapter les deux tests, ou
garder le champ parce qu'un test est un consommateur comme un autre ?** Je ne tranche pas : la
règle de la maison dit qu'un agrégat lu par un test reste, et la direction dit de retirer les
agrégats recalculables. Les deux se contredisent sur ce champ précis.
