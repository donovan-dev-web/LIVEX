# REV-78 — Survie, eau et recherche motivée

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Version moteur** : `0.23.0` (contrat d'observabilité `0.10.0`)
**Objet** : la survie ne tient pas. Soif 100 pour les 12 agents dès t=143, faim 100
pour 7 agents dès t=200, aucun `Drink` exécuté. Ce lot instruit la chaîne de l'eau
et le calcul de décision, puis ajoute la capacité qui manquait : une recherche
motivée par un besoin non satisfait.

---

## 1. Chaîne de l'eau : où elle casse

### 1.1 L'eau existe et PRISM la publie

Le pack minimal déclare l'eau comme matériau `perceivable`, tags `["drinkable"]`
(`prism/content/minimal/materials/base.json:8`). `PrismResourceSites.Build` parcourt
tous les blocs ressource du monde et rend **201 gisements buvables** sur 1 081
gisements ; le journal du run le confirme :

```
SYNE - contenu PRISM : ... 1081 gisement(s) exposé(s) dont 201 buvable(s)
```

Chaque gisement buvable porte sa **case d'approche** (voisin latéral à ±1 niveau) et
le bloc source visé par `Consommer` (`PrismResourceSites.cs`, `Site.Source`). Rien ne
manque côté publication.

### 1.2 La perception est de 16 blocs, la génération garantit l'eau à 120

- Perception des blocs et objets : `nearRadius: 16`
  (`prism/content/minimal/params.json:8`). Un bloc ressource n'entre dans les
  changements perçus que dans ce rayon (`PerceptionSystem.AddBlockEntries`).
- Résumés de région : `midRadiusChunks: 3`, donc ±3 régions de 16 blocs, avec un
  **masque de tags** des ressources exposées (`PerceptionSystem.AddRegionSummaries`).
  SYNE les range dans `SpatialMemory` (`PrismObservationMapper.ToSpatialChunks` →
  `CognitionPipeline.ApplyExternalSpatialObservations`) mais **aucun code ne relit ce
  masque** : `TagMaskAt` n'a aucun appelant hors persistance.
- Génération : un site d'apparition exige une source de chaque catégorie à
  `MaximumResourceDistance = 120` blocs au plus
  (`prism/Prism.Core/World/SpawnSiteSelector.cs`). C'est une borne **haute**.

Conséquence : au départ, l'eau est à une distance comprise entre 17 et 120 blocs —
donc **hors de portée de perception** pour la quasi-totalité des agents. Trace du run
REV-77 : `water 0` croyance chez les 12 agents aux ticks 1, 10 et 60.

### 1.3 La croyance de source ne se crée que par contact ou par message

`KnowledgeBuilder.Build` ne fabrique une cible d'eau que depuis une croyance
`node-resource-water-*` (`Knowledge.Build.cs`). Cette croyance est écrite uniquement
par une observation de bloc (`StoreObservation`, type `node`) ou par un message reçu
(`ApplyReceivedMessages`). Il n'existe **aucune** inférence à distance : ni depuis un
résumé de région, ni depuis la mémoire spatiale, ni depuis une déduction
« la mer entoure l'île ».

### 1.4 Séparation nette des cinq maillons

| Maillon | État mesuré |
| :-- | :-- |
| Eau à portée ? | **Non** : 17 à 120 blocs, perception 16 |
| Eau publiée ? | **Oui** : 201 gisements buvables, case d'approche + bloc source |
| Eau perçue ? | Seulement en s'approchant à ≤ 16 blocs |
| Croyance créée ? | Seulement par perception directe ou message ; 0/12 au spawn |
| `Drink` sélectionné ? | **Jamais** en 2 000 ticks (0 décision `Drink`, REV-77 comme REV-78) |

Le maillon qui casse est donc **connaissance**, pas exécution : aucune décision `Drink`
n'a même été prise. Le seul agent qui ait jamais bu (agent 6, 9 fois, REV-76) se tenait
au bord de l'eau et avait fini par percevoir des blocs.

---

## 2. Calcul de décision : le cas agent 3, t=1000-1200

Trace brute (`decision_made`, REV-77) :

```json
{"tick":1100,"agentId":"3","action":"Socialize",
 "cause":"hunger=100,thirst=100,fatigue=100",
 "value":{"intention":"Socialize","utility":85.79808430920444,
          "rejected":["Idle","Explore","Rest","Produce"],
          "plan":{"key":"Socialize@-","target":null,"stepCount":1}}}
```

- `Socialize` gagne avec **85,8**. Bénéfice = `needs.Social × 60`
  (`UtilityEvaluator.BenefitOf`), et l'urgence reçoit **+10** parce que l'état est
  critique (`UrgencyOf` → `IsCriticalFor`), même si le besoin critique est la faim.
- `Explore` est rejeté : son bénéfice est `Math.Min(needs.Curiosity × 100, 30)` —
  la faim n'entre pas dans son score.
- `SeekFood` et `SeekWater` **ne sont pas candidats** : depuis REV-77, une poursuite
  sans cible était écartée (`DesireFactory`), et `ResolveTerminal` renvoyait
  `Explore` quand aucune source n'était connue. L'agent affamé n'avait donc aucune
  intention de survie à évaluer.
- `Socialize@-` n'a **pas de cible** : aucune commande n'est émise. L'agent reste
  immobile, faim et soif à 100 — un besoin non satisfait, une intention inexécutable
  qui gagne, et rien pour chercher.

Deux défauts de capacité, distincts du chemin :

1. une intention **sans exécution possible** peut gagner (`Socialize` sans pair) ;
2. aucune **recherche** n'existe pour un besoin dont la source est inconnue.

---

## 3. Correctif

Aucune constante de survie, aucun bonus de faim, aucune curiosité augmentée, aucune
marge d'interruption touchée. Cinq lois de capacité :

1. **Une intention sans exécution n'est pas candidate** (`DesireFactory`) :
   `Socialize`, `Give`, `Trade`, `Flee` sans pair cru sont écartés ; `SecureFood` sans
   source aussi.
2. **Un besoin sans source produit sa propre recherche** : `ResolveTerminal` renvoie
   `SeekFood`/`SeekWater` (et non `Explore`) ; `ResolveTarget` l'ancre sur un **point
   de prospection** (`TargetType = "point"`, libellé `search-<besoin>`). Sa valeur suit
   la formule existante : bénéfice du besoin, confiance épistémique neutre (aucune
   cible crue), coût et risque de déplacement. Elle vaut donc **moins** qu'une source
   connue, sans terme ajouté.
3. **Le point est une destination persistante** : conservé tant qu'il est devant,
   remplacé à l'arrivée, abandonné si le monde refuse la destination
   (`path_not_found` → `CognitionPipeline.AbandonSearch`). Direction tirée de
   (identité, tick, besoin) par `SplitMix64` — aucun tirage du PRNG, aucun biais.
4. **Un plan n'a d'étape terminale que sur un gisement** (`Planner.Build`) :
   planifier « boire un point » produisait des `Consommer` sur une case vide, tous
   refusés `not_perceived` (mesuré : 133 refus, zéro eau bue).
5. **Le « stock porté » lit l'inventaire observé** (`Inventory.Observe` +
   `ApplyExternalInventory(…, carriedFood)`) : un agent couplé peut manger ce qu'il
   ramasse. Sans cela, `Inventory._byKind` restait vide et 51 refus
   `capacity_reached` s'accumulaient avec 14 consommations pour 537 décisions `Eat`.

### `Explore` : le nœud le plus lointain était un comportement prescrit

`Knowledge.Build` choisissait le repère par `distance > landmarkDistance` — le
gisement cru le **plus lointain**. Ce n'est pas une loi du monde : c'est un biais qui
pousse l'agent vers le bord de la carte. Remplacé par le gisement cru **le plus
ancien** (`belief.UpdatedTick`, départage par libellé) : « aller revoir ce qu'on sait
le moins récemment ». Déterministe, sans extrême de distance.

### Choix réversibles, assumés

- **Portée d'un pas de recherche : 8 blocs**, le rayon dans lequel l'hôte cherche une
  source autour de l'indice (`AcquisitionHintRadius`). Un pas de 25 blocs demandait un
  A* que le budget de nœuds refuse (`path_budget_exceeded`, 113 fois) : la recherche
  ne bougeait pas. Réversible.
- **Direction aveugle** (hash) tant que le masque de tags des régions n'est pas
  décodé. C'est le prochain gain d'information, pas une règle de survie.
- **Le point n'est pas une croyance** : il a une confiance de 1 dans la trace, mais
  `EpistemicFor(SeekWater)` lit la source crue (nulle) — la recherche reste à
  confiance neutre dans l'utilité.

---

## 4. Preuve — run couplé réel

Graine 7, 2 000 ticks, pile complète, aucun drapeau de désactivation, pack hash
`2E117BAC5DFA56A5DB420B4491EADEC30CE083111F9CBF190E51C26EF43DFB7C`.
Deux runs identiques : `rev78d` et `rev78e`.

- 2 000/2 000 ticks, `syne_exit=0`, empreinte couplée **`13cdc996004f4510`** sur les deux.
- 23 928 décisions dont 23 880 ciblées ; **913 commandes** ; 1 212 `action_started` ;
  812 `action_completed` ; 228 étapes de macro ; **76 `item_consumed`**.

### Consommation par tranche de 200 ticks

| Ticks | 0-199 | 200-399 | 400-599 | 600-799 | 800-999 | 1000-1199 | 1200-1399 | 1400-1599 | 1600-1799 | 1800-1999 |
| :-- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |
| `item_consumed` | 6 | 17 | 12 | 8 | 7 | 7 | 5 | 7 | 3 | 3 |

REV-77 : 34 consommations, arrêt au tick ~1 200. **Première fois que la consommation
ne s'arrête pas** : chaque tranche en contient.

### Faim et soif par tranche (min et max sur les 12 agents)

| Ticks | faim min | faim max | soif min | soif max |
| :-- | --: | --: | --: | --: |
| 0-199 | 0 | 99,5 | 0 | 100 |
| 200-399 | 36,5 | 100 | 100 | 100 |
| 400-599 | 27 | 100 | 100 | 100 |
| 600-799 | 30 | 100 | 100 | 100 |
| 800-999 | 42,5 | 100 | 100 | 100 |
| 1000-1199 | 32 | 100 | 100 | 100 |
| 1200-1399 | 40,5 | 100 | 100 | 100 |
| 1400-1599 | 40 | 100 | 100 | 100 |
| 1600-1799 | 38,5 | 100 | 100 | 100 |
| 1800-1999 | 35,5 | 100 | 100 | 100 |

**La faim n'est pas tenue pour tous** : le minimum reste entre 27 et 42, mais le
maximum reste à 100. Détail par agent (ticks passés à faim 100 sur ~1 990) :

| Agent | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| :-- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |
| Ticks à 100 | 1799 | 1799 | 1619 | 1799 | 1799 | 5 | 1559 | 959 | 1799 | 1139 | 1799 | 1079 |

Premier tick à 100 : t=200 pour 6 agents, 260 à 920 pour 5 autres, 1 400 pour l'agent 6.
L'agent 6 est le seul à manger assez (5 ticks à 100). Les autres consomment, mais
**six fois moins souvent qu'il ne faut** (≈ 75 repas pour ≈ 400 nécessaires : faim
+0,5/tick, 30 points par repas, 12 agents).

**La soif n'est pas tenue du tout** : 100 pour les 12 agents dès t=143, aucun
`Drink` décidé, aucune consommation d'eau. Cause : §1.4, inchangée par ce lot.

### Compteurs d'échec et d'action

| Événement PRISM (2 000 ticks) | REV-77 | REV-78 |
| :-- | --: | --: |
| `item_consumed` | 34 | **76** |
| commandes émises | 394 | 913 |
| `action_started` / `action_completed` | 424 / 413 | 1 212 / 812 |
| `path_interrupted` | 10 | 7 |
| `action_already_active` | 12 | 20 |
| `source_not_found` | 15 | 51 |
| `superseded` | 46 | 23 |
| `path_budget_exceeded` | 9 | 5 |
| `path_not_found` | 0 | 6 |
| `Trade` | 0 | **0** |
| décisions `Drink` | 0 | **0** |

Aucune section désactivée, aucun test supprimé, aucune valeur attendue affaiblie.

---

## 5. `Trade`

Zéro, et **aucun événement d'offre** dans le flux de lecture (aucun `trade_offer`).
Le lot ne touche ni contenu ni seuil. Cause observée, sans conclusion : les agents
sont occupés à chercher et à manger ; aucun n'émet d'offre vers un affamé.

---

## 6. Déterminisme

| Mesure | Avant | Après |
| :-- | :-- | :-- |
| Empreinte couplée (2 runs identiques) | `67f053b724306cd0` | `13cdc996004f4510` ×2 |
| `stateChecksum` CLI | `0x9b1846106418c88b` | `0x9b1846106418c88b` (×1, inchangé) |
| `--disable salience` | `0x76d81287deaade07` | `0x76d81287deaade07` (inchangé) |
| Empreinte de perception (scénario local) | `0x1154163047aa036c` | `0x67b8fcc909665b19` |

Le `stateChecksum` et l'ablation ne bougent pas : le modèle global n'exécute aucune
des branches ajoutées. L'empreinte de perception du scénario local change (recherche,
règle d'intention, repère d'exploration) ; ré-épinglée après mesure, cause citée dans
le test. `engineVersion` 0.22.0 → **0.23.0** (MINOR, `syne/Directory.Build.props`,
`syne/component.json`).

---

## 7. Ce qui reste, et ce qu'il faut décider

1. **Trouver l'eau.** La recherche existe, elle est choisie (`SeekWater` 3 377
   décisions, 913 commandes), elle bouge (8 blocs par pas), mais elle est **aveugle** :
   en 2 000 ticks aucun agent n'atteint la côte. Le prochain gain n'est pas un poids,
   c'est une **information disponible et inutilisée** : le masque de tags des résumés
   de région est déjà stocké (`SpatialMemory`), il suffit de décoder le bit du tag
   `drinkable` du pack pour viser une région crue contenant de l'eau. Cela demande de
   publier la correspondance tag → bit (contrat PRISM) — décision de contrat, pas de
   réglage.
2. **Le débit d'acquisition.** 76 repas pour ≈ 400 nécessaires. Les commandes sont
   supprimées par le dédoublonnage `(agent, kind)` + fenêtre de 30 ticks
   (10 043 « non réémises ») et chaque acquisition rend **un** objet. Ce n'est pas un
   seuil à élargir : c'est le cycle de vie d'une acquisition répétée qu'il faut
   regarder (une macro terminée devrait rendre la suivante immédiatement disponible,
   même cible).
3. `action_already_active` remonte (12 → 20) : plus de commandes, plus de collisions.
   Aucune ne fige un agent.
4. `Trade` : voir §5.

---

## 8. Fichiers touchés

- `syne/Simulation.Core/Cognition/DesireFactory.cs` — recherche au lieu d'exploration ;
  social sans pair écarté.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Desires.cs` — `SearchDestination`,
  `AbandonSearch`, cible `point` acceptée.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Messages.cs` — identité d'entité
  passée à l'ancrage.
- `syne/Simulation.Core/Cognition/Planner.cs` — étape terminale seulement sur un gisement.
- `syne/Simulation.Core/Cognition/Knowledge.Build.cs` — repère = croyance la plus ancienne.
- `syne/Simulation.Core/Cognition/Inventory.cs` — `Observe`.
- `syne/Simulation.Core/Cognition/CognitionPipeline.Observation.cs` — inventaire observé
  (nourriture portée).
- `syne/Simulation.Console/Program.cs` — nourriture portée calculée depuis le catalogue,
  abandon de recherche sur `path_not_found`.
- `syne/Simulation.Core.Tests/Cognition/CognitionKnowledgeTests.cs`,
  `syne/Simulation.Core.Tests/Simulation/CoupledStepTests.cs`,
  `syne/Simulation.Console.Tests/PrismCoupledRunnerTests.cs`,
  `syne/Simulation.Console.Tests/ObservabilityNonIntrusionTests.cs` — contrats mis à jour,
  empreinte ré-épinglée.
- `syne/Directory.Build.props`, `syne/component.json` — 0.23.0.
- `syne/Simulation.Core/Observability/ObservabilityContract.cs` — historique du bump.
- `docs/syne/COGNITIVE_ARCHITECTURE.md` §3.1/§4/§5, `docs/prism/AGENT_INTERFACE.md` §5.2,
  `docs/syne/API_CONTRACTS.md`, `docs/syne/CHANGELOG.md`,
  `docs/reviews/REV-77-SUIVI-DE-CHEMIN-2026-12-12.md` §7.

## 9. Vérifications

| Vérification | Résultat |
| :-- | :-- |
| Build SYNE / PRISM | 0 avertissement, 0 erreur |
| Tests SYNE | 880 réussis (633 `Core` + 247 `Console`), 0 échec |
| Tests PRISM | 593 réussis, 0 échec |
| `scripts/release/check_versions.py` | sortie 0 (`syne` 0.23.0) |
| `scripts/check_docs.py` | sortie 0, aucun écart bloquant |
| Run couplé 2 000 ticks ×2 | 2 000/2 000, empreinte identique |
