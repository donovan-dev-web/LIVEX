# COGNITIVE_ARCHITECTURE.md

**Composant** : SYNE
**Statut** : [STABLE]
**Dernière mise à jour** : 22 septembre 2026
**Dépend de** : `DATA_MODEL.md`, `SIMULATION_LOOP.md`
**Source Monographie** : §3.8, §3.11–3.14 (BDI, croyances, besoins, objectifs, décision/utilité)

---

## 1. Architecture BDI

Chaque entité suit le paradigme BDI (Belief-Desire-Intention) :

| Composante | Contenu |
| :-- | :-- |
| **Croyances (Beliefs)** | Faits que l'entité tient pour vrais, avec confiance (0-1) et source |
| **Désirs / Objectifs (Desires/Goals)** | États recherchés, générés depuis les besoins non satisfaits, avec priorité |
| **Intentions (Intentions)** | Action sélectionnée par la fonction d'utilité, avec niveau d'engagement (`commitmentLevel`) et conditions d'interruption |

(Monographie §3.8.2)

## 2. Pipeline cognitif

```mermaid
flowchart LR
    P[Perception] --> M[Mémoire]
    M --> B[Croyances]
    B --> N[Besoins]
    N --> G[Objectifs]
    G --> F[Filtrage faisabilité]
    F --> E[Évaluation/utilité]
    E --> D[Délibération]
    D --> A[Action]
    A --> O[DecisionRecord + événements]
```

Chaîne de traçabilité : `Action ← Intention ← Objectif ← Besoin ← Croyance ← Mémoire ← Perception`.

## 3. Perception

- Rayon de perception de l'entité, **défaut 50 unités** (décision n°6, plage 20–70), doit rester > vitesse de déplacement/tick pour éviter les angles morts.
- Observation : `entity_id, entity_type, position, confidence, tick, attributes`.
- Confiance = `1.0 - (distance/radius) × 0.3`, clampée [0.7, 1.0].
- **Grille spatiale** : requêtes des cellules voisines (fenêtre 3×3, SYNE-012), mises à jour incrémentales.
- **Perception étagée** : `rotationInterval` groupes (`id % rotationInterval`, défaut 4) — chaque entité perçoit au tick `t ≡ groupe`.
- **Ligne de vue (J.V0.1, ADR-013)** : un obstacle cercle sur le segment sujet→cible masque la perception (intersection segment-disque).

(J.V0.1, SYNE-011/SYNE-012 ; Monographie §3.9)

### 3.1 Ce que l'agent perçoit vraiment en mode couplé

En couplé, la perception est celle de PRISM, pas le rayon SYNE de 50 unités :

- **Blocs et objets au sol** : le diff de perception de l'hôte, rayon `nearRadius` **16 blocs**
  (`prism/content/minimal/params.json`). Un bloc ressource perçu devient un gisement
  (`resource-<kind>-<n>`) sur sa **case d'approche**.
- **Résumés de région** : une région par 16 × 16 blocs, publiée pour les régions à ±3 de
  celle de l'agent (`midRadiusChunks`), avec un **masque de tags** des ressources exposées
  (bois, pierre, minerai, eau). SYNE le range dans sa mémoire spatiale (`SpatialMemory`) et
  **le décode** : le bit d'un tag est son identifiant de registre (index du nom après tri
  ordinal), publié par PRISM (`RegionTagMask`). Le pack donne `drinkable` = bit 2 ; SYNE lit
  `tags.json` pour connaître ce bit et `world.regionSize` pour ramener un indice de région à
  une position. Le masque est **cumulatif** : il dit « cette région contenait au moins ce tag »,
  pas « l'eau y est encore ».
- **Messages** : un fait de gisement reçu d'un pair crée une croyance de provenance dégradée.

Conséquence à connaître : **une mer à 50 blocs n'existe pas pour l'agent**. Il ne peut croire
à l'eau que s'il s'en approche à moins de 16 blocs, ou si un pair lui en parle, ou s'il a vu
le masque de sa région. C'est pourquoi le monde par défaut pose des mares intérieures
(`world.ponds`, une par 32 blocs, en surcharge comme la mer) : la génération met l'eau à
portée, la perception de contact en fait une croyance, et le masque de région la fait
**chercher** avant de la voir.

## 4. Mémoire et Croyances

- **Mémoire** : stocke les expériences passées ; décroissance exponentielle de la salience (seuil d'oubli 0.01 ; capacité 1000 avec éviction du moins saillant ; decay par type 0.01/0.005/0.002). Ne représente pas le monde « tel qu'il est » mais « tel que perçu » (décision n°11, SYNE-013).
- **Croyance de source** : elle naît d'une **observation directe** (bloc ou objet perçu) ou d'un
  **message** reçu, jamais d'une déduction de distance. Une observation négative (`source_not_found`)
  **retire** la croyance (`DiscardNodeBelief`), que l'agent soit ou non sur la case d'approche
  (REV-80 : la distinction de REV-43 laissait revenir l'agent sur une pile vidée — 76 refus et le
  débit coupé à t≈1 000, mesuré REV-79).
- **Mémoire spatiale** : un masque de tags par région, avec confiance et oubli. La recherche
  d'eau la consulte : la région crue la plus proche qui porte le bit `drinkable` devient la
  destination (son centre), à la place du pas aveugle. Le chunk où l'agent se tient est écarté
  — il y est déjà et n'y voit pas d'eau.
- **Croyances** : interprétation du monde. Révision continue (décision n°12, SYNE-014) :
  - conflictuel (sujet+prédicat, valeur différente) : concurrentes −0.1 (min 0.1) + création au signal ;
  - aligné (même fait, même source) : +0.2 (max 1.0) ;
  - même fait, sources différentes : moyenne ;
  - plafond par snap (`maxChangePerSnap`) dans la formule de révision ; les croyances expirées plafonnent à 0.4.

(Monographie §3.10, §3.11)

## 5. Besoins et Objectifs

- 6 besoins (faim, soif, fatigue, sécurité, social, curiosité).
- Objectifs générés depuis les besoins non satisfaits (seuils par défaut : **50/50/70**/0.5/0.7/0.3 — faim/soif dès **≥ 50**, repos > 70, décision n°4 ; configurables `needs.*TriggerThreshold`).
- Filtrage de faisabilité (capacité, cible croyue accessible, taux de succès > 0, pas d'échec récent en mémoire).
- Priorité : `goal.priority = need_level × success_probability × urgency_factor`.
- **Toute intention a une exécution possible** : une poursuite a une destination, une action sociale a un pair cru. Sans l'un ou l'autre, elle n'est pas candidate — une intention inexécutable qui gagne fige l'agent (mesuré : `Socialize@-` à chaque tick, faim et soif 100).
- **Recherche motivée** : un besoin déclenché sans source connue produit **sa propre poursuite** (`SeekFood`/`SeekWater`) et non une exploration. Le pipeline l'ancre sur un **point de prospection** : un pas de 8 blocs (le rayon dans lequel l'hôte cherche une source autour de l'indice — `AcquisitionHintRadius` ; un pas de 25 blocs demandait un A* refusé par le budget de nœuds, mesuré), direction déterministe tirée de (identité, tick, besoin), aucun tirage du PRNG. Le point est conservé tant qu'il est devant (destination persistante), remplacé quand il est atteint, et la recherche est **abandonnée** si le monde refuse la destination (`path_not_found`). Sa valeur suit la même formule : bénéfice du besoin, confiance épistémique neutre (aucune cible crue) — elle vaut donc moins qu'une source connue, sans constante ajoutée.
  **Elle balaie une région, pas un point (REV-80)** : quand une région est *crue* porteuse d'eau
  (masque `drinkable`), la recherche la couvre par **quatre points** — aux quarts et trois quarts de
  la région, 8 blocs d'écart — au lieu de viser son centre : une mare de rayon 2 n'est pas
  forcément visible du centre. Chaque point **effectivement atteint** (distance ≤ rayon
  d'interaction) est enregistré comme prospection (`MindState.SearchedPoints`, 64 maximum,
  transitoire) et n'est plus visé ; un point non atteint reste visé. La région n'est donc plus
  « connue » par sa seule mention dans le masque : ce qu'on n'a pas vu n'est pas cru connu.
- **Repère d'exploration** : le gisement cru **le plus ancien** (par tick d'observation, puis libellé), pas le plus lointain — viser le plus lointain était un biais de comportement qui poussait l'agent vers le bord de la carte.
- **Révision négative (REV-80, renverse REV-77)** : un refus `source_not_found` retire la croyance du gisement visé (`DiscardNodeBelief`) **dans tous les cas**, y compris avant d'atteindre la case d'approche : l'hôte dit qu'il ne perçoit aucune source autour de l'indice, ce qui est la même information qu'un refus sur place. Maintenir la distinction faisait revenir l'agent sur une pile vidée en boucle (mesuré REV-79 : 76 refus, débit coupé à t≈1 000 ; après, 30 refus et les cibles écartées tombent). La mémoire datée n'est pas touchée. Un nœud vide ne redevient pas une cible.
- **Actions terminales (SYNE-042)** : faim/soif déclenchées → SeekFood/SeekWater résolus en **Eat/Drink** si la réserve globale correspondante est disponible (sinon poursuite de la quête), évalués à chaque délibération. **Le contact est une case, pas un rayon (REV-91)** : `AtFoodSource`/`AtWaterSource` exigent que l'agent se tienne sur la case de contact du gisement — la rive praticable, seule case dont les pieds sont à un niveau du bloc et que le cube 3×3×3 de la consommation accepte ; le point publié est cette case et la marche la vise. SYNE ne connaît pas le niveau, donc il ne se croit pas au contact depuis les autres cases du cube. **Manger ce qu'on porte est un fait certain (REV-80)** : `AtFoodSource` est vrai dès que l'inventaire porte de la nourriture, donc `Eat` reçoit la confiance épistémique pleine et cesse de perdre contre `SeekFood`. Sans cette loi, un agent couple remplissait son sac, puis réclamait encore à manger sur des piles qu'il ne pouvait plus prendre (mesuré graine 7 : 918 refus `capacity_reached`, 13 galettes en main, faim 96, 35 consommations en 2 000 ticks). Après : 0 refus, 102 consommations, faim minimale ≈ 30. Genèse des désirs : `DesireFactory` itère l'ordre canonique des besoins, saute `Idle`/`Eat`/`Drink` (résolus), écarte les classes déjà actives. Eat/Drink sont exécutés atomiquement par `ActionExecutor` (une action par entité par tick) et consomment la réserve (DATA_MODEL §8.1).

- **Désir agricole (REV-92)** : `Cultivate` est un désir **instrumental** qui ne vient pas d'un besoin seul mais de deux **faits** — l'agent porte une graine (`wheat_seed`) et croit une parcelle (sol labourrable perçu, fait `parcel-<x>-<y>-<z>`, publié par `PrismObservationMapper`). Il est proposé par `AgriculturalDesires`, puis **évalué comme les autres** : bénéfice de faim (`min(faim,100) × 0.6`), coût de déplacement, risque de flétrissement (0.20), confiance épistémique de la parcelle. Aucune règle « si faim > X alors planter » n'existe : l'agent peut préférer chercher une pile, échanger, ou attendre. Le pont émet `Cultiver{ parcel }` (la case d'air au-dessus du sol perçu) ; l'hôte laboure, sème, attend la maturité et récolte, et choisit la graine portée (`TryResolveSeed`).

- **La graine est un moyen, pas une consigne (REV-93)** : la même intention a deux entrées. Si l'agent ne porte pas de graine mais **croit** un bloc qui en rend (fait `seed-<x>-<y>-<z>`, publié par le pont pour un matériau dont le pack liste un produit de graine — l'herbe donne `wheat_seed` à 1 000 ‰), la cible de `Cultivate` est ce bloc et le pont émet `ObtenirObjet { item, hint }`, que l'hôte exécute (il cherche la source près de l'indice, la rejoint, y prélève). Une parcelle qui rend une graine porte les deux faits. Une fois la graine en main, la cible redevient la parcelle. La parcelle reste exigée : sans terre crue, une graine ne mène à rien, et le désir ne se propose pas. Aucun seuil, aucun script d'étapes : l'étape suivante se déduit de l'état du monde, et le désir peut perdre contre l'eau, la socialisation ou l'exploration.

## 6. Décision par utilité

**Formule** : `utility = (benefit − cost − risk) × confidence × personality_modifier + urgency`

- **Benefit** : satisfaction potentielle d'un besoin par l'action (ex. `Eat = Min(Hunger, 30)`) ; bonus **×1.2** si alignés avec l'objectif courant (`deliberation.alignBonus`, configurable — implémenté).
- **Cost** : coût de l'action (énergie, temps, risques).
- **Risk** : risque de l'action.
- **Confidence** : fiabilité de l'information (moyenne des croyances associées ; base 0.5 ; plages par action ex. `Trade = 0.5 + trust × 0.5`) ; historique de succès module (`× (0.5 + successRate × 0.5)`).
- **Urgency** : sigmoïde `1 / (1 + exp(-0.1 × (need - 50))) × 20`, +5 si goalAge > 100, +10 si état critique (énergie < 10 ou faim > 85, seuils configurables).
- **PersonalityMod** : module par trait (`risky × (0.5 + bravery)`, `Explore × (0.5 + curiosity)`, `social × (0.5 + sociability)`, `Gather × (0.5 + greed)`), Min 0.1.

**Sélection** : utilité maximale. Optimisations : cache d'utilité (objectifs inchangés → pas de recalcul) ; arrêt précoce si score > 0.9.

**Anti-oscillation (hystérésis, implémenté)** : passage à une nouvelle action seulement si elle dépasse l'action courante de `actionSwitchMargin` (défaut 0.05, `deliberation.actionSwitchMargin`).

**Interruptions (implémenté)** : déclencheur **centralisé** `InterruptionTrigger` (SYNE-043) — unique point « l'action en cours est-elle interrompue ? » évalué à tout tick, y compris hors délibération : besoin critique (faim > 85 → **Eat** si réserve disponible, sinon SeekFood ; énergie < 10 → Rest) et utilité supérieure de > 10 (`interruption.utilityExcessMargin`) vs utilité de l'action courante (même formule que la délibération). Aucune consommation de PRNG (déterminisme, DETERMINISM.md §3).

**Acquisition en mode couplé (REV-79)** : une acquisition est une **macro-action de l'hôte**
(`ObtenirObjet`) et son cycle de vie est celui de la commande, pas celui d'une fenêtre de temps :

1. une seule acquisition en vol par agent ; la réémettre pendant ce temps ne fait que la faire
   refuser (`action_already_active`) ;
2. la quantité demandée est la **capacité de portage** du pack (`agent.inventorySlots`) : une
   acquisition remplit une réserve, elle ne prélève pas un objet ; l'hôte s'arrête de lui-même
   quand les sources sont épuisées ;
3. quand l'hôte publie l'issue (`action_completed` ou `action_failed`), la commande est
   **dépensée** : l'empreinte de dédoublonnage `(agent, kind)` est effacée, donc la reprise sur
   la même pile est immédiate. La répétition est bornée par la fin de la macro et par la mémoire
   de refus, jamais par une durée choisie ;
4. un refus `source_not_found` retire la croyance du gisement, avant comme sur la case d'approche (§4).

Sans la règle 3, la reprise attendait 30 ticks après chaque macro (10 043 commandes
« non réémises » sur 2 000 ticks, mesuré REV-78) ; sans la règle 2, une macro rendait un seul
objet et 76 repas couvraient 2 000 ticks pour douze agents.

**Mode couplé (REV-76, 12 décembre 2026)** : SYNE ne passe pas par `ActionExecutor`. PRISM
exécute `Consommer` et publie `item_consumed` / `action_completed` ; SYNE applique alors la
satisfaction du **catalogue d'actions** (`CognitionPipeline.ApplyExternalConsumption`, 30 points
par `Eat`/`Drink` par défaut) au moment où la commande est confirmée, jamais à son émission — une
commande refusée ne rend donc rien. Le montant reste une propriété de la cognition : le pack de
contenu déclare ce qui se mange et ce qui se boit, pas combien cela rassasie un esprit. Sans cet
appel, la faim et la soif montaient à 100 et n'en redescendaient plus malgré 1 391 décisions
`Eat` (REV-76).

(Monographie §3.13, §3.14)

## 7. DecisionRecord (trace)

Chaque décision produit une trace complète : besoins, croyances considérées, scores d'utilité par action, action choisie. C'est la base de l'analyse causale ECHOS et de l'observabilité.

Implémentation V0.1 : `MindState.LastDecisionRecord` (`DecisionRecord` : tick, identifiant d'entité, action choisie, cause, scores par action, flags `deliberated`/`interrupted`, décision par défaut en cas de holdover/catégorie vide). La délibération à fréquence (LOD, décision n°14) **reporte en holdover** la dernière décision entre deux délibérations ; `LastDecisionScores` expose les scores du dernier passage.

**Exécution (jalon SYNE ph4)** : chaque tick, après décision, `ActionExecutor` applique **atomiquement** l'action choisie — effets (coûts d'énergie, récupérations, consommation de réserve) issus du catalogue déclaratif `agents.actions.catalog` (CONFIGURATION §6.2), déplacement pseudo-aléatoire déterministe par (id, tick, désir) avec pas borné par la vitesse et **interdiction d'entrer dans un obstacle** (rejet → sur place, SYNE-041). Le résultat est tracé : `MindState.LastActionResult` (`ActionResult` : outcome Executed/Blocked, deltas d'effets, réserve consommée), émis en observabilité `action_completed` (API_CONTRACTS §2.2).

(Monographie §3.14.12, §4.5.2)

## 8. Exemple exhaustif

Voir Monographie §3.8.3 (Alice, tick 5000) et §3.13.4 (Charlie) : exemples complets de cycle perçu → décidé → exécuté avec chiffres d'utilité.

---

## Points restés ouverts dans ce document
- Dimensionnement exact des seuils de besoins : défauts actés **50/50/70** (décision n°4, configurables `needs.*TriggerThreshold`, cf. CONFIGURATION.md §6.2) — calibration générale à faire.
- Coûts/bénéfices d'actions (énergie, temps, risque) : valeurs [HÉRITÉ] du prototype à réévaluer ; cf. décision n°9 pour les coûts de communication.
- Bonus d'alignement (×1.2) et `actionSwitchMargin` (0.05) : **configurables** (`deliberation.alignBonus`/`actionSwitchMargin`), valeurs optimales à confirmer en calibration.