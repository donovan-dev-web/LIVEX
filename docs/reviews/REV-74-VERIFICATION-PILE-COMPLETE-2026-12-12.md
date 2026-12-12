# REV-74 — Vérification réelle de la pile complète

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Objet** : run couplé PRISM + SYNE + viewer, **sans aucun drapeau de désactivation**, et
preuve observable pour chacune des onze sections allumées par REV-73
**Statut** : [FAIT — dix sections observées, une section sans observable, quatre défauts nommés]

> **Chiffres périmés depuis REV-76 (12 décembre 2026) :** le pack `minimal` porte désormais de la
> nourriture (`initialResources`) et l'eau naturelle est buvable ; les lignes « 0 `Take` », « 0
> `SecureFood` », « besoins à 100 » et l'empreinte couplée de ce rapport décrivent l'état `0.20.0`.
> Le relevé à jour est dans [`REV-76`](REV-76-PACK-PAR-DEFAUT-EAU-NOURRITURE-2026-12-12.md) §3 et §5.
**Amont** : [REV-73](REV-73-PILE-COMPLETE-PAR-DEFAUT-2026-12-12.md) (pile complète par défaut)

---

## 1. Dispositif du run

| Élément | Valeur |
| :-- | :-- |
| Hôte PRISM | contenu `prism/content/minimal`, graine 7, monde 256 × 256, `--headless` |
| SYNE | 12 agents, 600 ticks, 40 ticks/s, `--prism-standby`, observabilité `--observe-port` |
| Viewer | `--connect ws://…/data/read --record stream.ndjson` |
| Drapeaux de désactivation | **aucun** : ni `--disable`, ni `--no-production` |
| Production | active par défaut : `12 recette(s), 1 objectif(s) [stone_pickaxe]` |
| Version moteur | 0.20.0, contrat d'observabilité 0.9.0 |

Deux runs identiques (A et B) ont été exécutés pour le déterminisme. Le flux SYNE a été capturé
sur son WebSocket d'observabilité (16 604 trames par run, 600 snapshots).

**ECHOS** : le mode d'ingestion live existe (`python -m echos.dev_ingest`, WebSocket SYNE), mais
il n'a pas tourné : son paquet `pyarrow` n'est pas installé dans l'environnement de la machine.
Aucune installation n'a été faite (hors périmètre de cette vérification).

---

## 2. Preuve par capacité

Toutes les valeurs viennent du run A ; le run B donne les mêmes comptes.

| # | Section | Ce qui a été réellement observé |
| :-- | :-- | :-- |
| 1 | `agents.knowledge` | **12/12 agents** portent leurs croyances de recette durables au dernier tick : 4 par agent (`recipe-make_stone_head` et `recipe-craft_stone_pickaxe`, entrées + sorties), confiance 1,0. |
| 2 | `agents.planner` | **425 `plan_changed`** (`adopted`), clés `Explore@node:resource-wood-*`, 1 étape chacune. Le plan courant est aussi publié dans chaque `decision_made`. Aucun plan multi-étapes : aucune cible de besoin (nourriture/eau) n'existe dans ce contenu (§4). |
| 3 | `agents.actions.plans` | **Aucun candidat `Take`/`Trade` observé** (ni intention, ni rejet). Même cause que la ligne 4/7 : les besoins sont à 100 sans cible connue, et les plans de besoin n'ont rien à proposer. Mécanisme allumé, non exercé sur ce run. |
| 4 | `agents.actions.inventory` | **Aucun stock local observé** : `inventory` absent de tous les snapshots. L'inventaire porté par PRISM (production : `log:11;stone:3`) est mémorisé dans `MindState._carried` (identifiants de contenu), pas dans `MindState.Inventory` (types de ressource) que publie le snapshot. Défaut nommé §4.2. |
| 5 | `agents.actions.salience` | **1 743 reports (holdover)**, 5 384 décisions fraîches, 1 interruption, 72 absences sur 7 200 décisions-agent. Une intention est tenue au lieu d'être retirée à chaque tick : la section vit. |
| 6 | `agents.actions.commitments` | **Engagements créés** : 192 `message_sent` de type `Request`, 65 `Response`, 11 `group_decision`. 10 des 12 agents portent un engagement au dernier tick (3 524 observations agent-tick avec engagement, 4 481 entrées d'engagement, toutes `Pending`). Aucun `Fulfilled`/`Broken` : l'échéance (100 ticks) tombe après 560, la résolution n'entre pas dans les 600 ticks. |
| 7 | `desires.instrumental` | **Aucune intention `SecureFood`** sur 7 200 décisions. Cause mesurée : la faim et la soif valent 100 chez les 12 agents au tick 599, mais le pack `minimal` n'expose **aucun gisement comestible ni buvable** (0 buvable ; aucun site de nourriture), donc aucune croyance de cible et le désir ne se forme jamais. Défaut de contenu nommé §4.3. |
| 8 | `world.seasons` | **Bascule observée** : `world.season_changed` au tick **360**, `spring → summer` ; le snapshot passe de `spring` (index 0) à `summer` (index 1) et le dernier snapshot est `summer`. |
| 9 | `world.territories` | **Rien** : 0 zone dans `configs/simulation/reference.json`, 0 événement, `territories[]` vide à chaque tick. Section allumée, aucun observable par défaut : défaut de contenu nommé §4.1. |
| 10 | `groups.coPresenceTrust` | **37 liens de confiance non nuls** au dernier tick (rayon 6, plafond 0,5) ; **1 groupe formé au tick 130** (membres 3, 4, 5, cohésion 33,02, distance max des paires liées 5,83), **11 décisions collectives**, dissolution au tick 240 (durée 110, `success = true`). |
| 11 | `communication.relayEnabled` | **257 messages émis, 268 reçus ; 143 relayés** : 136 avec 1 saut, 7 avec 2 sauts (confiance 0,9 par saut), 114 en émission directe. Le relais produit bien des croyances apprises. |

Hors des onze sections, la **production par défaut** est visible : 7 128 traces
`production_engagement` (objectif `stone_pickaxe`), `log:11;stone:3` prélevés, 22 fabrications,
0 chaîne terminée, 0 abandon. Le run a donc miné, transformé et crafté.

---

## 3. Preuves complémentaires demandées

### 3.1 Les agents minent et le terrain change

Le flux PRISM enregistré par le viewer contient **12 `region_delta`**, du tick **34** au tick
**197** (édits de blocs). Deux captures du même flux :

- `docs/reviews/REV-74-2026-12-12/terrain-avant-tick120.png` (tick affiché 120) ;
- `docs/reviews/REV-74-2026-12-12/terrain-apres-tick226.png` (tick affiché 226) ;
- `terrain-diff.png` : 847 384 pixels changent sur 1 024 000.

Le changement de terrain est visible : l'eau s'étend en haut à droite et de la terre est mise à
nu sur la bande herbeuse. **Réserve honnête** : la lumière change aussi entre les deux ticks
(32 % → 100 %), donc l'image de différence mêle éclairage et terrain. La preuve non ambiguë des
édits de blocs est la série `region_delta` ; les captures la montrent à l'œil.

### 3.2 Arrêt propre

| Composant | Code de sortie |
| :-- | :-- |
| Viewer | **0** (arrêt par `POST /control/shutdown`) |
| SYNE | **0** |
| Hôte PRISM | **0** |

`Unhandled exception` : 0 dans les trois sorties.

### 3.3 Déterminisme bit à bit

| Mesure | Run A | Run B |
| :-- | :-- | :-- |
| Empreinte couplée SYNE | `629b4be2c5b1e00b` | `629b4be2c5b1e00b` |
| SHA-256 de la suite des 600 snapshots (ticks 0 → 599) | `8a6a39525909f94f2c317984d6b27a0dd8f1eb2bb2b64e00b53e34ebc64062c1` | identique |
| SHA-256 à partir du tick 20 (580 snapshots) | `828ecc4109680e18307082fe06f32c1f45322e0fef1fada841921f43c4edd84a` | identique |

Les comptes d'événements sont identiques (7 200 `decision_made`, 425 `plan_changed`,
7 128 `production_engagement`, 257 `message_sent`, 268 `message_received`, 1 `group_formed`,
11 `group_decision`, 1 `world.season_changed`).

---

## 4. Défauts trouvés

### 4.1 `world.territories` allumée, aucun observable

La section est active, mais le profil de référence ne déclare **aucune zone**. Aucun événement,
aucun membre. Réparer demande de **décider un contenu de monde** (où sont les « points de
survie »), pas un réglage : c'est une pièce à part, déjà consignée par REV-73 §7.2.

### 4.2 L'inventaire couplé n'apparaît pas dans l'état observable

L'inventaire porté est observé par PRISM (`carriedByKey`) et mémorisé dans
`MindState._carried` (`CognitionPipeline.ApplyExternalInventory` → `MindState.ObserveCarried`).
Le snapshot publie `MindState.Inventory` (types de ressource Food/Water/Wood/Mineral), qui reste
vide en mode couplé. Conséquence : la section est active, la production utilise bien les objets
portés, mais **un lecteur du flux ne voit aucun inventaire**. Corriger demande de décider quel
inventaire fait foi dans le contrat d'observabilité — pièce à part, pas un correctif de fortune.

### 4.3 Désirs instrumentaux et plans de besoin non exerçables avec `minimal`

Le pack `minimal` ne pose aucun gisement comestible ou buvable (SYNE imprime « 0 buvable »).
Les 12 agents finissent à faim 100 et soif 100 sans jamais manger ni boire ; aucune croyance de
source ne peut exister, donc `secureFood` ne se forme pas et `Take`/`Trade` ne sont jamais
candidats. Ce n'est pas l'extinction d'un module : c'est un **contenu de scénario** qui ne donne
pas au désir sa cible. À vérifier avec un pack qui contient eau et nourriture, ou à traiter comme
défaut de contenu.

### 4.4 Horloge du run couplé restée à 0 — corrigé

Constat du premier run : **les 16 602 trames d'observabilité portaient le tick 0**, y compris les
600 snapshots. Cause : `SimulationLoop.CurrentTick` n'avance que dans `AdvanceOneTick`, que le
mode couplé n'appelle pas ; il passe le tick à `CognitionPipeline.StepCoupled`. Conséquence :
saisons inertes (aucune bascule à 360), territoires horodatés au tick 0, plans et décisions tous
estampillés 0.

Correctif minimal, sans toucher aux décisions ni au PRNG :

- `SimulationLoop.SetCoupledTick(tick)` aligne l'horloge sur le tick PRISM ;
- `SimulationLoop.TrackCoupledSeason()` trace la bascule de saison en mode couplé ;
- `TrackCoupledObservations()` appelle le suivi de saison après celui du territoire ;
- `Program.EmitCoupledTickAsync` aligne l'horloge avant de tracer et d'émettre ;
- test `CoupledStepTests.CoupledClock_AdvancesWorldTickAndTracksSeasonChange`.

Après correctif : 600 snapshots de tick 0 à 599, `world.season_changed` au tick 360, empreinte
d'état **inchangée** (`629b4be2c5b1e00b`), déterminisme conservé.

---

## 5. Contrôles exécutés

| Contrôle | Résultat |
| :-- | :-- |
| `dotnet build syne/Syne.sln -c Release` | 0 avertissement, 0 erreur |
| `dotnet test syne/Syne.sln -c Release` | **897/897** (648 `Simulation.Core.Tests`, 249 `Simulation.Console.Tests`) |
| `dotnet test … --filter CoupledStepTests` | 22/22, dont le nouveau test d'horloge |
| `python scripts/release/check_versions.py` | code 0 |
| `python scripts/check_docs.py` | `Aucun écart bloquant` |
| Deux runs couplés même graine | empreinte et flux identiques (§3.3) |

## 6. Pièces à part

1. **Zones de territoire par défaut** : contenu de campagne à décider (§4.1).
2. **Inventaire observable en mode couplé** : choisir l'inventaire qui fait foi (§4.2).
3. **Contenu `minimal` sans eau ni nourriture** : désirs instrumentaux et plans de besoin non
   exerçables ; à traiter par le contenu ou par un pack d'expérience dédié (§4.3).
4. **ECHOS live** : non exécuté faute de `pyarrow` dans l'environnement.

## 7. Fichiers modifiés

**Moteur** : `SimulationLoop.Resources.cs` (`SetCoupledTick`), `SimulationLoop.Seasons.cs`
(`TrackCoupledSeason`), `SimulationLoop.Territories.cs` (`TrackCoupledObservations`).
**Console** : `Program.cs` (`EmitCoupledTickAsync`).
**Tests** : `CoupledStepTests.cs` (1 test).
**Docs** : ce rapport, captures `docs/reviews/REV-74-2026-12-12/`, note au §6.9 de
`docs/syne/CONFIGURATION.md`.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Création | Vérification réelle de la pile complète ; horloge couplée corrigée, dix sections observées, quatre défauts nommés |
