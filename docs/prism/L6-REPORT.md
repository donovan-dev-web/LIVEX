# L6 — Champs de distance par classe : mesure et verdict

**Composant** : PRISM (noyau, navigation, hôte)
**Date du relevé** : 29 novembre 2026
**Lot** : L6 du plan d'implémentation — PRISM-143, porte G1
**Décision liée** : [ADR-015](adr/ADR-015-champs-distance-bfs-par-classe.md), repassée en `[Superseded]` par cette mesure
**Statut** : **mécanisme livré, mesuré, non retenu comme levier de G1 ; désactivé par défaut**

---

## 1. Question posée

L'ADR-015 retenait un **hybride** : des champs de distance BFS par classe pour les besoins
collectifs (« aller vers la ressource la plus proche de telle classe »), l'A\* restant la voie des
cibles exactes. L'étape 3 de l'ADR fixait le critère d'avance : **`ApplyWrites` ≤ 90 ms à
1 000 agents**, sans échec rejoué, et prévoyait le retrait si le critère n'était pas tenu.

Le propriétaire du projet a retenu la voie « mouvement par classe encadrée » : descendre le champ
pour la partie longue du trajet, garder l'A\* pour l'approche exacte, décider par la mesure.

## 2. Méthode

- **Harnais** : `scripts/prism-coupled-benchmark.py` (PRISM-106), hôte PRISM + client couplé SYNE,
  graine 7, pack minimal, contenu `4001351FC64C28AE…`, production
  `stone_pickaxe,chest,wooden_bucket,stone_hoe,furnace`.
- **Environnement** : Windows x64, Release, .NET SDK 10.0.404, machine de développement partagée.
  Le hôte reçoit `PRISM_DISTANCE_FIELDS` (vide = désactivé, `movement` = rejet + guidage).
- **Exécutions** : un run de chauffe jeté puis **2 runs** mesurés par scénario et par mode ; le
  tick 0 et le dernier tick sont exclus, conformément à la méthode du harnais.
- **Coût du champ** : sonde temporaire (supprimée depuis) sur le monde minimal livré, 256 × 256,
  63 359 colonnes praticables, 3 168 sources (une case sur vingt), mesures répétées.

> **Comparaison intra-session uniquement.** La baseline « désactivé » du 29 novembre est à
> 552 ms/tick à 100 agents, contre 431,5 ms dans le relevé publié du 15 novembre : la machine est
> plus chargée aujourd'hui. Les chiffres ci-dessous ne se comparent donc pas au B9 de novembre,
> seulement entre modes mesurés le même jour.

## 3. Coût d'un champ, mesuré

| Construction | Coût |
| :-- | --: |
| Champ dirigé (8 voisins, arêtes du graphe), mémo `CanStandAt` froid | 170,7 ms |
| Champ dirigé, mémo chaud, constructions successives | **31,0 – 42,1 ms** (médiane ≈ 36 ms) |
| Champ symétrique (4 voisins, niveau colonne), mémo chaud | 58,7 – 91,6 ms |
| Champ dirigé avec mémo réinitialisé à chaque construction | 84 – 174 ms |

Deux enseignements techniques, tous deux intégrés au code :

1. **Le mémo `CanStandAt` doit survivre d'une construction à l'autre.** Il est déjà protégé par la
   révision de région de la case, comme le cache A\* ; rouvrir une génération de mémo par classe
   repayait 65 536 évaluations de colonne et faisait passer une construction de 40 ms à 150 ms.
2. **Le champ est en `int[]` réutilisé**, dimensionné une fois par classe : plus d'allocation de
   256 Kio par recalcul.

## 4. Résultat de bout en bout

| Scénario | Mode | Tick (médiane) | Perception | `ApplyWrites` (pathfinding) | Macros | Écart au mode off |
| :-- | :-- | --: | --: | --: | --: | --: |
| 100 agents × 25 ticks | désactivé | 552,2 ms | 18,4 ms | 494,0 ms | 19,3 ms | — |
| 100 agents × 25 ticks | `movement` | 649,3 ms | 23,6 ms | 598,7 ms | 20,1 ms | **+17,6 %** (variance 27,7 % : non concluant) |
| 100 agents × 25 ticks | `movement`, après suppression du second champ | 689,8 ms | 23,3 ms | 630,9 ms | 24,7 ms | **+24,9 %** (variance 11,6 %) |
| 1 000 agents × 8 ticks | désactivé | 1 116,0 ms | 278,5 ms | 202,4 ms | 224,6 ms | — |
| 1 000 agents × 8 ticks | `movement` | 1 077,6 ms | 252,9 ms | 200,0 ms | 192,0 ms | **−3,4 %** (variance 10,1 % : dans le bruit) |

Empreintes de run stables d'un run à l'autre dans les deux modes ; aucun échec de suite.

## 5. Verdict

**Le critère de l'ADR n'est pas tenu, et il ne peut pas l'être par ce levier.**

- À 1 000 agents, `ApplyWrites` vaut **202 ms** avant toute optimisation. Un champ complet coûte
  **≈ 36 ms par classe** ; le pack minimal en demande cinq (pierre, bois, eau, culture, minerai),
  soit **≈ 180 ms** — la totalité du budget que le champ est censé réduire. Le champ ne peut pas
  battre l'A\* sur son propre terrain de coût, exactement ce que l'ADR-015 annonçait
  (« le champ n'est pas moins cher sur son propre coût de calcul »).
- À 100 agents, le guidage **coûte** : le champ est reconstruit par classe et par tick, alors que
  l'approche finale reste un A\* vers la case exacte. Le gain théorique (supprimer les recherches
  longues qui échouent) ne compense pas la construction. Un défaut de conception a été corrigé en
  cours de route — l'hôte construisait **deux** champs par classe (le rejet optimiste et le guidage
  exact) ; le champ dirigé sert désormais aux deux et le second n'est plus construit — sans
  inverser la conclusion : 649,3 ms puis **689,8 ms** contre 552,2 ms de baseline.
- **Le profil a changé de nature.** À 1 000 agents, le pathfinding n'est plus le poste dominant :
  perception 278 ms, macros 225 ms, pathfinding 202 ms, sur un tick de 1 116 ms. Même un
  pathfinder gratuit laisserait le tick à ≈ 900 ms. Le critère « `ApplyWrites` ≤ 90 ms » n'est donc
  plus la contrainte liante de G1 ; il mesure un poste qui pèse 18 % du tick.

**Décision** : PRISM-143 est **retiré comme levier de G1** ; ADR-015 repasse en `[Superseded]`
avec cette mesure. **G1 reste ouverte**, sans changement de statut.

## 6. Ce qui est livré, et dans quel état

Le code reste **derrière un drapeau, désactivé par défaut** (`PRISM_DISTANCE_FIELDS` : vide = rien,
`1` = rejet de classe, `movement` = rejet + guidage). Il coûte zéro quand il est éteint et il est
couvert par 11 tests. Il est conservé, et non supprimé, pour trois raisons explicites :

- la cause mesurée du rejet est le **coût par case** de `CanStandAt` (colonne, surcharges, effets),
  pas l'algorithme ; si ce coût tombe, le champ redevient le bon outil sans réécriture ;
- le champ dirigé est la seule structure de navigation **exacte** sur le graphe 2.5D dont dispose
  le projet, et il est indépendant du nombre d'agents ;
- il ne change aucune trajectoire tant qu'il est éteint.

Si le projet préfère ne conserver aucun mécanisme non retenu, la suppression est un diff isolé :
`DistanceField.RecomputeDirected`/`ComputeDirected`, `MovementGraph.CanStep`,
`AgentLifecycleSystem.TryGetGuidanceField`/`TryStepTo`, `MacroActionTickPhase.TryDescendGuidanceField`.

## 7. Limites du relevé

- **2 runs** par scénario et par mode (le harnais en exige 2 au minimum, 3 par défaut) : deux
  scénarios dépassent 10 % d'erreur-type, donc leurs écarts ne sont **pas** concluants — c'est
  précisément pourquoi aucun gain n'est revendiqué.
- Une seule machine, Windows, sous charge : aucun relevé Linux, aucune répétition inter-jour.
- La **couverture** du guidage (part des pas de macro effectivement guidés) n'est pas publiée dans
  le relevé JSONL : les compteurs existent (`DistanceFieldBuilds`, `GuidanceSteps`,
  `GuidanceFallbacks`) mais le schéma du relevé ne les porte pas encore. C'est la première chose à
  instrumenter si le sujet est rouvert.
- Les scénarios 500 × 10 du harnais n'ont pas été rejoués dans cette passe.
- La mesure `movement` à 1 000 agents a été prise **avant** la suppression du second champ ; ce
  correctif ne peut que réduire ce coût, donc l'écart nul publié (−3,4 %) reste une borne
  défavorable au mode guidé, pas une faveur.

## 8. Reproduction

```bash
# Baseline (champ éteint)
PRISM_DISTANCE_FIELDS= python scripts/prism-coupled-benchmark.py \
  --scenarios 100x25,1000x8 --runs 3 --out /tmp/off.json

# Guidage par classe
PRISM_DISTANCE_FIELDS=movement python scripts/prism-coupled-benchmark.py \
  --scenarios 100x25,1000x8 --runs 3 --no-build --out /tmp/movement.json

# Suites
dotnet test prism/Prism.sln -c Release
```

## 9. Suites après le lot

PRISM **539/539** (Architecture 8, Core 253, Contracts 23, Content 54, Viewer 100, Bots 23,
Host 78), soit +11 tests par rapport au relevé du 29 novembre matin (528) :
4 tests de champ dirigé dans `DistanceFieldTests`, 7 dans `DistanceFieldGuidanceTests`.
Les autres suites (SYNE, ECHOS, Launcher, Installateur, `syne-mock`) n'ont pas été réexécutées
dans cette passe.
