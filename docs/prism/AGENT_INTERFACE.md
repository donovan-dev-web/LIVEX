# AGENT_INTERFACE — Impact sur les agents BDI (côté SYNE)

**Composant** : PRISM (impact SYNE)
**Statut** : [ADAPTATION COGNITIVE LIVRÉE — `PrismObservationMapper`, write-back BDI ; CONTRAT 1.0.0 GELÉ]
**Dernière mise à jour** : 15 novembre 2026
**Dépend de** : [`API_CONTRACTS.md`](API_CONTRACTS.md), [`adr/ADR-009-planification-dans-syne-savoir-des-recettes.md`](adr/ADR-009-planification-dans-syne-savoir-des-recettes.md), `../syne/COGNITIVE_ARCHITECTURE.md`
**Source Monographie** : —

---

## 1. Principe

Le BDI reste le moteur de décision. Ce qui change, c'est la **taille de l'espace d'actions** : il faut un planificateur pour enchaîner les étapes d'une chaîne de production, et une mémoire spatiale pour ne pas scanner le monde. Ce document est la spécification cognitive côté SYNE ; l'implémentation est dans le périmètre de la phase P9.

## 2. Croyances

Un agent croit des choses sur un monde qu'il ne voit qu'en partie.

| Croyance | Source | Remarque |
| :-- | :-- | :-- |
| **Mémoire spatiale** : carte mentale par région — « du fer vu ici, il y a tant de ticks », confiance décroissante | Observations proche/moyen | 1 000 agents × 256 régions = 256 k entrées ; à 16 octets l'entrée ≈ 4 Mo. Entrée = `(regionId, masque de tags u32, tickVu u32, confiance u8, divers)` : **un masque de tags par région**, pas une entrée par tag |
| **Inventaire et outils** | Observation de soi (PRISM) | Source de vérité : PRISM |
| **Recettes connues** | Savoir (§7) | Variante simple ou riche |
| **Chantiers et structures observés / accessibles** | Observations | Avec droits d'accès connus |
| **Croyances sociales** : qui maîtrise quoi, qui possède quoi, qui a tenu ses engagements | Interactions, événements | Déjà dans SYNE (confiance), étendues aux compétences |

La décroissance de confiance suit le mécanisme existant d'oubli (ADR-007 de SYNE) ; elle est de classe A (multipliée par `dt`).

## 3. Désirs et besoins

Les besoins existants (faim, soif, fatigue) restent dans SYNE. Ils engendrent des **désirs instrumentaux** que le planificateur dérive sans script : « avoir une pioche », « avoir un stock de nourriture », « avoir un abri ». Un besoin de **sécurité alimentaire à horizon long** (niveau de stock) évite que les agents ne vivent qu'au jour le jour. Les valeurs d'effet d'un objet consommé arrivent de PRISM dans l'événement `item_consumed`.

## 4. Planification

Un planificateur **intégré à la délibération** construit la séquence de macro-actions par **chaînage arrière** à partir des recettes connues. Le choix algorithmique, laissé ouvert ici, est tranché par **[SYNE ADR-019](../syne/adr/ADR-019-planificateur-chainage-arriere-borne.md)** (6 novembre 2026) : chaînage arrière **borné sur règles de décomposition** (HTN léger), pas GOAP, pour la V2 — coût et déterminisme à 1 000 agents, et état du monde non supposé complet. Le plan est mis en cache et recalculé **sur événement d'échec**, pas à chaque tick. L'agent ne délibère que sur événement (fin d'action, échec, perception notable).

| Point | Règle |
| :-- | :-- |
| Profondeur | Bornée (`planMaxDepth`) |
| Cache | Par `(but, état d'inventaire connu)` |
| Replanification | Sur `action_failed` (la raison oriente le replan), `site_destroyed`, outil cassé |
| Traçabilité | `Action ← Plan ← Intention ← Objectif ← Besoin ← Croyance ← Mémoire ← Perception` |
| Budget | Mesuré par B7 (`PERFORMANCE.md` §3) |

## 5. Macro-actions et information locale

SYNE n'envoie pas un ordre par bloc : il émet des macro-actions (`ObtenirObjet`, `Fabriquer`/`FabriquerMacro`, `Cultiver`, `DemarrerChantier`/`Contribuer`, `Demander`/`Offrir`).

**Règle d'honnêteté épistémique.** Une macro-action porte un **indice** (`hint`) tiré des croyances de l'agent (position ou chunk). PRISM ne cherche jamais « le fer le plus proche » dans le monde entier ; il exécute vers l'indice et ne reconnaît que des sources **perçues par cet agent**. Si rien n'est trouvé, il échoue avec `source_not_found`, et SYNE **révise la croyance** (le fer n'est plus là). Cela préserve le principe « information locale » et rend l'exploration utile.

### 5.1 Ce que SYNE émet réellement (6 novembre 2026, étape 3b)

Le write-back P9 a longtemps parlé le strict minimum (un `Aller` par décision, un
`Consommer` par soif) : la faim ne pouvait pas aboutir, faute de commande pour
prélèvement ou consommation d'objet. État livré par l'étape 3b :

| Décision SYNE | Commande PRISM | Condition |
| :-- | :-- | :-- |
| `SeekFood`, `SecureFood` | **`ObtenirObjet`** `{ tag: "edible", quantity: 1, hint, hintRadius: 8 }` | catalogue d'objets lisible (`items/*.json`) et au moins un objet comestible déclaré |
| `SeekFood`, `SecureFood` | `Aller` (repli) | catalogue absent ou sans comestible |
| `Eat` | **`Consommer`** `{ item }` | l'agent porte un objet **identifié comme comestible** par le catalogue (le plus petit identifiant, choix déterministe) |
| `Drink` | `Consommer` `{ target }` | bloc d'eau connu (boire à la source) |
| `SeekWater`, `Explore`, `Socialize`, `Flee` | `Aller` | cible crue |

Deux conséquences à connaître :

- **L'indice reste l'opinion de l'agent.** `hint` est le bloc qu'il *croit* être une
  source ; `hintRadius` borne la recherche. Si PRISM échoue (`source_not_found`),
  c'est la croyance qui est à réviser, pas la consigne.
- **Un objet comestible au sol devient une cible nommée** (`resource-food-<id>`)
  quand le catalogue le reconnaît ; sans catalogue, il reste « l'objet 4 » et la
  faim ne trouve aucune cible. Le nom est la seule forme que `Knowledge.KindFromLabel`
  sait relire.

**Ce que SYNE fait d'un refus.** Un échec **durable** (`path_not_found`,
`source_not_found`) est attribué à la consigne (le `commandId` de l'événement est
rapproché de la commande émise) puis mémorisé : la même consigne n'est pas réémise
pendant 300 ticks. Un échec **transitoire** (`not_adjacent`) ou **defectueux**
(`invalid_payload`) reste retenté — le masquer cacherait un défaut de SYNE. La
conséquence assumée : SYNE **cesse de redemander** mais ne révise pas encore la
croyance qui visait cette cible — la décision reste la même, donc l'agent n'agit
pas sur ce désir tant que la croyance ne change pas, et la cible redevient
demandable après la fenêtre. La mesure ne montre aucune perte d'action aboutie
(86 avant comme après) : ce sont des répétitions qui disparaissent, pas du
comportement.

`Cultiver` est câblé depuis REV-92 (13 décembre 2026) : le désir `Cultivate` de
SYNE le produit quand l'agent porte une graine et croit une parcelle, et le pont
traduit la cible en `Cultiver{ parcel }`. L'hôte choisit la graine portée
(`TryResolveSeed`), SYNE ne la nomme pas.

**Obtenir la graine (REV-93, 13 décembre 2026).** Tant que l'agent ne porte pas de
graine, la même intention vise le bloc cru qui en rend et le pont émet
**`ObtenirObjet` `{ item: "wheat_seed", quantity: 1, hint, hintRadius: 8 }`** :
l'hôte cherche la source près de l'indice, la rejoint et y prélève. La croyance
`seed-<x>-<y>-<z>` vient du pack (produits du matériau), pas d'une supposition, et
un `source_not_found` la révise comme les autres gisements. Rien n'est nouveau côté
PRISM : c'est la macro d'acquisition déjà utilisée pour la nourriture.

Restent à câbler : `FabriquerMacro` (chaîne de fabrication ; SYNE décompose les
recettes et émet `Fabriquer`/`ObtenirObjet` étape par étape),
`DemarrerChantier`/`Contribuer` (chantiers), `Transferer` (dons/échanges). Aucune
décision SYNE ne les produit aujourd'hui — ce sont les désirs correspondants qui
manquent, pas le vocabulaire PRISM.

### 5.2 Propriété du mouvement et cycle de vie d'une action

Une action PRISM a une durée : `action_started` à l'acceptation, puis **une seule**
issue (`action_completed`, ou `action_failed` avec un `reason`). Un corps ne reçoit
qu'un ordre de déplacement à la fois ; cette règle est appliquée par l'hôte, pas par
la politesse de l'appelant.

**Déplacement (`Aller`).** La commande crée un ordre de marche et son chemin
(`StartMoveOrder`) : case d'approche calculée par A* 2D (repli sur un voisin libre si
la case exacte est occupée), puis une case par tick. `ResolveDeferred` répond
`Scheduled` : une commande `Aller` différée n'est **pas ré-exécutée** — la ré-exécuter
recalculait l'ordre à chaque tick et remplaçait le chemin en cours (même `commandId`,
27 puis 25 cases restantes, `action_started` répété ; mesuré REV-77). L'ordre publie
`action_completed` à l'arrivée ; `path_interrupted` si le corps a bougé autrement que
par cet ordre, `superseded` si une autre autorité a pris le corps.

**Macro-action (`ObtenirObjet`, `FabriquerMacro`, …).** Une macro réussie **prend
possession du corps** : elle annule la marche en vol de l'agent et publie
`action_failed`/`superseded` pour l'ordre annulé. Sans cette règle, la marche
continuait pendant que la macro déplaçait le même corps et le chemin cassait au tick
suivant (ordre `Aller` lancé t=72, cassé t=73 le tick d'un pas de macro ; agent 11
cassé t=90 juste après une macro terminée t=89 ; mesuré REV-77).

**Quantité d'une acquisition (REV-81).** `ObtenirObjet` prélève **au plus** la place libre de
l'inventaire, comptée en **objets** (`AgentInventory.FreeSpace`) : piles entamées du même objet plus
emplacements vides × `maxStack`. Demander la quantité nominale et refuser le tout quand elle ne
rentre pas produisait 832 `capacity_reached` sur la graine 23 alors que l'inventaire pouvait encore
prendre une partie. La quantité publiée par le pas (`quantityAcquired`) est celle **réellement**
prise ; le refus `capacity_reached` ne reste que pour une place libre nulle.

**Une seule marche en vol (REV-82).** Une commande `Aller` reste en vol jusqu'à son issue
(`action_completed` à l'arrivée, `action_failed` sinon) ; tant qu'elle l'est, l'agent n'en émet pas
d'autre. La réémission toutes les 30 ticks (fenêtre de dédoublonnage) créait une **nouvelle**
commande qui remplaçait l'ordre de déplacement avant son avance : sur la graine 7, l'agent 2 est
resté à la même case du tick 900 à 2 000, et l'agent 5 gardait 27 `Aller` ouverts à la fin (40
départs pour 16 clôtures). Une fois la règle appliquée, le maximum tombe à 3 marches ouvertes par
agent : `Drink` 967 → 2 091, consommations 165 → 306, soif minimale 20,0–27,8 sur toutes les
tranches de la graine 7. Aucune règle de comportement n'est ajoutée : c'est le cycle de vie d'une
commande.

**Une recherche se parcourt (REV-83).** Une cible de type `point` (`search-SeekFood`, huit blocs
dans une direction tirée) n'est pas un gisement : le pont l'envoie en `Aller`, jamais en
`ObtenirObjet`. Demander une acquisition sur un point que l'agent n'a pas perçu produisait
`source_not_found` toutes les 30 ticks et un agent immobile (graine 23 : faim à 100 dès t ≈ 1 500),
alors que la même décision envoyée en `Aller` fait marcher l'agent jusqu'à la pile qu'il perçoit
ensuite. Le pont n'émet pas non plus de `Aller` dont la cible est la case où l'agent se tient déjà
(`stepCount = 0`, mesuré 107 sur 289, puis 0 sur 335).

**Ce que SYNE doit respecter.** Une seule commande de chaque `kind` en vol par agent ;
une macro `ObtenirObjet` n'est pas réémise avant son issue (sinon l'hôte la refuse en
série `action_already_active`). Le `commandId` est la seule clé de corrélation : une
issue ne s'attribue qu'à la commande effectivement émise.

**Destination de recherche.** Une poursuite de besoin sans source connue porte un
**point** (`targetType = "point"`, libellé `search-<besoin>`) : c'est une destination
ordinaire pour `Aller`, mais sa confiance épistémique est neutre — elle ne se fait pas
passer pour une source. Le point est conservé tant que l'agent ne l'a pas atteint
(destination persistante, une seule commande `Aller` en vol), puis remplacé. Si PRISM
refuse la destination (`path_not_found`), SYNE abandonne la recherche et en choisit une
autre au tick suivant.

**Révision de croyance.** Un refus `source_not_found` a deux causes (REV-43) :
(a) l'agent n'était pas sur la case d'approche ; (b) il y était et ne perçoit rien.
Seul (b) dit que le gisement n'est plus là : SYNE retire alors la croyance
(`DiscardNodeBelief`) au lieu de la laisser décroître. En (a) la croyance reste
vraie — c'est le déplacement qui a échoué — et la retirer supprimait des piles
réelles (mesuré REV-77 : 34 → 23 consommations).

### 5.3 Masque de tags de région : la correspondance tag → bit

Un **résumé de région** (`PerceptionEntityKind.RegionSummary`) ne transporte pas de noms de
tags : il porte `x`, `y` (indices de région) et un `tagMask` de 32 bits. Le bit d'un tag est
son **identifiant de registre**, c'est-à-dire l'**index de son nom après tri ordinal** (règle
de `StableIdRegistry`, contrat de contenu). Un client qui lit les mêmes fichiers de contenu
peut donc décoder le masque ; la règle est publiée par `Prism.Core.Perception.RegionTagMask`
(`BitFor`, `RegistryIdOf`, `MaskOf`) et utilisée par le compilateur de perception, donc elle
ne peut pas diverger.

Exemple, pack minimal : les tags triés sont `container` (0), `crop` (1), `drinkable` (2)… ;
le bit de `drinkable` vaut donc `0b100`. Un masque qui contient ce bit contient de l'eau
**exposée** dans cette région. Trente-deux tags au plus.

Ce que le masque **dit** : « cette région contient au moins une ressource exposée de ce tag ».
Ce qu'il ne dit pas : où exactement, en quelle quantité, ni si la ressource est encore là. Un
agent qui le relit vise la **région** (son centre), pas un bloc : la perception de contact
reste la seule source d'une croyance de gisement.

### 5.4 Eau douce intérieure

Le monde par défaut pose des **mares** (`world.ponds` : une par grille de
`spacingRegions` régions, rayon `radius`), sur les disques entièrement plaine ou forêt. Chaque
mare est un bassin de deux blocs, rempli d'eau **en surcharge** jusqu'au niveau du sol — comme
la mer —, et chaque cellule prend la zone `Shore`, donc ni site d'apparition ni arbre dedans.

Pourquoi une loi de génération et non un réglage de comportement : la soif monte de 0,7 point
par tick et un `Drink` rend 30 points (lois de SYNE), soit une boisson toutes les 43 ticks ; à
une cellule par tick cela borne le trajet utile à une vingtaine de cellules. Une carte où
l'eau n'existe qu'au bord rend la survie impossible quel que soit l'algorithme de décision.
Les mares sont l'endroit où le monde met l'eau à portée ; elles ne sont pas un secours
accordé à un agent en particulier.

## 6. Communication et groupes

- Communication par pulsations : inchangée dans SYNE ; le rayon V2 est **50 blocs** (distance horizontale, non occultée en V2) calculé sur les positions du tick précédent.
- **Groupes** : notion SYNE ; PRISM ne reçoit que des listes d'identifiants autorisés. Transferts : un accord est conclu côté SYNE, puis `Transférer` est exécuté atomiquement par PRISM (distance maximale `transferMaxDistance`, par défaut 3 blocs).
- Les **messages informatifs** (« du fer au nord ») ont une valeur réelle : ils mettent à jour la mémoire spatiale de l'agent qui les reçoit, avec une confiance dérivée de la confiance sociale.

## 7. Savoir des recettes

| Variante | Fonctionnement | Usage |
| :-- | :-- | :-- |
| **Simple** (défaut) | Tous les agents connaissent toutes les recettes dès le départ | Référence de calibrage |
| **Riche** | Les recettes se **découvrent** par essai, observation d'un autre agent ou enseignement ; peuvent être consignées dans des **livres** (`Book` de SYNE) | Condition d'expérience ; la transmission du savoir devient une raison supplémentaire de former des groupes |

Recommandation : commencer par la variante simple, activer la riche par configuration d'expérience (`knowledge.mode = "rich"`).

## 8. Compatibilité avec l'existant

Le contrat PRISM est branché sur la **cognition actuelle de SYNE** : le mode couplé est la voie d'exécution de référence depuis la fin de la V2. `Simulation.Console.Integration.PrismCoupledRunner` pilote le run via `--prism-url` ; `PrismWorldAdapter` est l'unique implémentation de `IWorld` et lit le monde PRISM, si bien que `Simulation.Core` ne contient plus de classes de monde locales. Les intentions de déplacement, manger et boire sont traduites en commandes PRISM et les réponses lockstep sont validées. Les chaînes non encore couvertes sont listées au §5 (`FabriquerMacro`/`Cultiver`, chantiers, `Transferer`) : ce sont les désirs SYNE qui manquent, pas le transport. Le LLM dans la boucle reste hors périmètre ; un usage hors boucle (génération de recettes ou de noms, figés ensuite dans les données) est une piste ultérieure.

## 9. Impact sur le déterminisme de SYNE

Le planificateur doit être déterministe : ordre d'exploration fixe (identifiants croissants), départages explicites, aucun `HashSet` itéré sans tri. Toute modification de la boucle cognitive incrémente `engineVersion` de SYNE (`VERSIONING.md` §3).

## Points restés ouverts dans ce document

Choix GOAP vs HTN : **tranché** par [SYNE ADR-019](../syne/adr/ADR-019-planificateur-chainage-arriere-borne.md) (chaînage arrière borné, 6 novembre 2026) ; le spike était renvoyé à P9 (ISSUES `SYNE-2xx`).

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | **§5.2 ajoutée** : propriété du mouvement (un seul ordre par corps), `Aller` différé non ré-exécuté, macro qui annule la marche (`superseded`), une commande de chaque `kind` en vol, révision négative sur `source_not_found` | Le run couplé REV-76 montrait deux autorités de déplacement sur le même corps (`path_interrupted`) et une macro réémise pendant son vol (`action_already_active`) |
| 6 novembre 2026 | **§5.1 ajoutée** : ce que SYNE émet réellement depuis l'étape 3b — `ObtenirObjet` (tag `edible`) pour la faim, `Consommer { item }` pour manger un objet porté identifié, `Aller` en repli ; objets comestibles au sol nommés `resource-food-<id>` | Le document décrivait la cible (macro-actions + indice) sans dire ce qui était branché, et la faim n'aboutissait pas en mode couplé |
| 3 novembre 2026 | Vocabulaire des macro-actions aligné (`FabriquerMacro`, `DemarrerChantier`) | Audit de cohérence avec le code |
| 2 novembre 2026 | Ajout du client HTTP lockstep ; mapping d'actions et extraction du monde restent ouverts | SYNE-210/220 |
| 1er novembre 2026 | Création | Refonte V2 |
