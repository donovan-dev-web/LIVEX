# REV-43 — Abandon explicite d'une macro-actions : étude puis livraison (11 décembre 2026)

**Verdict de l'étude : ALIGNÉ**, sous trois conditions tenues ici : l'issue passe par
`action_failed` avec un motif stable (aucun événement ni kind nouveau), le motif est documenté
dans le contrat comme un ajout MINOR, et le délai est justifié par une mesure, pas par un
choix arbitraire.

Deux correctifs livrés, un seul effet mesuré sur le verrou : les 24 macros muettes de pierre
rendent enfin une issue. **La chaîne complète n'apparaît pas.** Le verrou suivant est nommé au
§5.

---

## 1. Étude d'alignement

### 1.1 Vision du projet

| Principe | Ce que l'abandon explicite fait | Verdict |
| :-- | :-- | :-- |
| Émergence collective faible, pas d'apprentissage individuel ([site](https://github.com/donovan-dev-web/LIVEX/blob/review/projet-v2/site/src/content/actualites/emergence-collective-faible-pas-apprentissage-individuel.md)) | il n'apprend rien à l'agent ; il rend visible un échec d'exécution | conforme |
| Déterminisme bit à bit | l'expiration dépend d'un compteur de ticks et de l'ordre des identifiants ; rien d'aléatoire | conforme |
| Observabilité totale | une macro qui n'aboutit pas devient un fait daté, avec son agent et son `commandId` | **c'est précisément l'objet du correctif** |
| Cognition BDI inspectable | l'abandon est constaté par PRISM, pas décidé par SYNE ; la décision reste dans SYNE | conforme |

Une macro qui disparaît sans événement est la même faute que les six événements promis et
jamais émis, que le propriétaire a fait retirer du contrat (D9, REV-01 §10.1). Le projet refuse
les états fantômes.

### 1.2 Le contrat `2.0.0`

- §2 : « Un échec est toujours motivé par un code stable. »
- §5, invariant 3 : « un refus est toujours motivé ; SYNE n'invente jamais un état physique ».
- §8 : `action_failed` porte `{commandId, reason, detail}`.
- §14 : « Ajout de champ facultatif / **nouveau code d'échec** → MINOR ».
- §4 : la macro-actions est un **état de PRISM** (« Fenêtre d'idempotence, actions différées,
  macro-actions »), pas un état de SYNE.

Conséquence : l'issue **est une issue du tick au même titre qu'un refus**, et c'est PRISM qui
la constate, parce que la macro est son état. Ce n'est pas une décision interne à SYNE : si
elle restait dans SYNE, elle ne traverserait pas le contrat et resterait invisible, ce que la
vision refuse. Le vocabulaire ne gagne aucun kind, aucun événement : le motif `macro_stalled`
s'ajoute à la liste des `reason` de `action_failed`, donc **MINOR**, sans passage majeur.

### 1.3 Politique d'émissions

La donnée brute demandée par le propriétaire, c'est la position et la décision. Un
`action_failed{agentId, commandId, reason:"macro_stalled", quantityAcquired}` est un **fait
daté, par agent et par commande** : c'est de la donnée brute. Ce n'est pas une statistique
déguisée, parce que le champ ne résume rien : il porte l'identité de la commande abandonnée et
la quantité réellement acquise. Aucun agrégat n'est émis, et le correctif ne prétend rien
accélérer.

### 1.4 Les sept expériences

E1 à E7 mesurent des motifs collectifs (colonies, commerce, hiérarchies, résilience, économie,
coopération). Une récolte impossible qui ne laisse aucune trace fausse une mesure : le bras
« ressources rares » d'E6 ou d'E5 conclurait à une absence de comportement, alors que la cause
serait une exécution bloquée. L'issue explicite **rend une expérience mesurable** au lieu de la
fausser. Elle ne crée aucun seuil et ne préjuge d'aucun résultat.

### 1.5 Le risque opposé : un délai trop court

Un délai trop court transformerait des macros productives en abandons et changerait les
comportements mesurés. La valeur n'est donc pas choisie au hasard ; elle est bornée par une
mesure, faite sur le code du commit `2904bac` (graine 7, 100 agents, profil `minimal`) :

| Macro terminée | n | min | médiane | max |
| :-- | --: | --: | --: | --: |
| `log` | 85 | 31 | 32 | **67** |
| `stone` | 2 | 81 | 81 | **81** |

**Retenu : 300 ticks.** Deux justifications, aucune arbitraire :

1. 300 vaut **3,7 fois** la macro productive la plus longue mesurée (81 ticks) ;
2. c'est la fenêtre déjà employée par SYNE pour un refus durable
   (`PrismCommandFailureMemory`, 300 ticks) : une seule durée de mémoire dans le projet.

La borne est un constat, pas une garantie : un profil dont l'indice dépasserait 8 blocs la
dépasserait, et il faudra la re-mesurer. Coût en empreintes : mesuré au §4 — **nul**.

---

## 2. Ce qui est livré

### 2.a Une case d'approche propre à chaque bloc

`syne/Simulation.Console/Integration/PrismResourceSites.cs` : un ensemble de cases
revendiquées ; un bloc prend le premier voisin praticable **non revendiqué** (ordre nord,
ouest, est, sud inchangé) ; si toutes sont prises, il partage une case plutôt que de perdre le
bloc.

**Mesuré : sans effet sur cette graine.** 757 gisements avant et après, empreinte couplée
identique. Le défaut visé existe bien — le relevé du 11 décembre montre un agent en
`(104,71,35)` avec `side=N=stone S=stone`, donc deux blocs revendiquant cette case — mais
l'indice restant la case la plus proche, PRISM continue de prendre n'importe quel bloc perçu
dans le rayon de 8. Le correctif est juste, il est simplement inerte à cette échelle. Il est
gardé : il empêche un goulot sur une graine où les voisins nord, ouest et est seraient
impraticables.

### 2.b L'issue explicite : `macro_stalled`

`prism/Prism.Host/Ticking/MacroActionTickPhase.cs` : durée de vie d'une macro-actions de
**300 ticks** ; au-delà, `action_failed{reason:"macro_stalled", quantityAcquired}` puis la
macro est retirée, exactement par le même chemin que les autres échecs (`FailMacro`).

Deux points de mise au point, mesurés :

| Essai | Résultat |
| :-- | :-- |
| Contrôle placé après les `continue` de la boucle | **0 expiration** : une macro en attente d'action différée ou occupée par une action à durée ne passe jamais par la suite de la boucle |
| Contrôle de durée de vie placé **avant** les `continue` | **24 expirations**, exactement les 24 macros muettes |

Un premier essai sur « absence de progrès » (pas d'acquisition, pas de nouvelle étape, pas de
déplacement pendant 300 ticks) ne déclenchait rien : les macros bloquées continuent de faire
des pas. La borne porte donc sur la **durée de vie**, pas sur un silence de mouvement.

---

## 3. Mesure de contrôle (500 ticks, `minimal`, graine 7, 100 agents)

| Grandeur | Avant (`2904bac`) | Après (a + b) |
| :-- | --: | --: |
| Prélèvements `log` | 85 | 85 |
| Prélèvements `stone` | 2 | 2 |
| Fabrications | 170 | 170 |
| Chaînes complètes | 0 | 0 |
| Refus (a) hors case d'approche | 7 | 7 |
| Refus (b) sur place sans perception | 14 | 14 |
| Refus `source_not_found` | 21 | 21 |
| **Abandons explicites `macro_stalled`** | **0 — invisibles** | **24** |
| Agents portant deux pierres | 0 | 0 |
| Empreinte couplée | `a9726c172c197cf7` | `a9726c172c197cf7` |

Le gain est d'observabilité, pas de production : les 24 macros muettes du diagnostic sont
désormais des faits datés. Aucune unité de pierre de plus, aucune chaîne.

---

## 4. Empreintes

| Empreinte | Avant | Après | Mouvement |
| :-- | :-- | :-- | :-- |
| `contentHash` pack minimal | `603EBB24…B16EE9E1` | identique | **aucun** (pack non touché) |
| Monde v2, graines 12345 / 424242 / 999 | `4944269235643745336` / `610198352612439893` / `4159988830176041141` | identiques | **aucun** (génération du monde non touchée) |
| Neuf campagnes dorées | valeurs du 11 décembre | identiques | **aucun** (code PRISM des bots non touché) |
| Empreinte couplée | `a9726c172c197cf7` | `a9726c172c197cf7` | **aucun** |

Deux exécutions consécutives rendent `a9726c172c197cf7` avec les mêmes compteurs, y compris
les 24 abandons. Aucun déplacement d'empreinte n'a eu lieu : ni la génération du monde
(l'approche est une lecture SYNE, pas une donnée du monde), ni le pack, ni les bots.

Le nouvel événement `macro_stalled` ne déplace pas l'empreinte couplée parce qu'il arrive après
le tick 300, sur des agents qui n'avançaient plus : le monde résultant est le même.

---

## 5. Le verrou suivant, avec son chiffre

L'abandon est visible, mais il ne **résout** rien : les agents abandonnent et repartent vers la
même case.

| Fait | Valeur |
| :-- | --: |
| Abandons explicites `macro_stalled` | **24** |
| Unités de pierre gagnées par ces 24 agents | **0** |
| Agents portant deux pierres | 0 |
| Chaînes complètes | 0 |

Le verrou est la **répartition** : après un abandon, l'agent reçoit le même indice — la case
d'approche la plus proche — et revient s'y heurter. C'est le point 2.c de la consigne, qui
n'était pas implémenté dans ce tour. Il faut que l'indice exclue la case qui vient d'échouer
pour cet agent, au moins le temps d'une tentative.

---

## 6. État

- Suites : PRISM **576/576**, SYNE **871/871**.
- Contrat : `macro_stalled` documenté en `API_CONTRACTS-2.0.0.md` §8, ajout MINOR.
- Branche `review/projet-v2`, aucune PR, aucun merge.
- Aucun processus laissé en cours.

## 7. Ce qui reste à décider par Donovan

1. **Garder `macro_stalled` ?** Le motif traverse le contrat comme un échec de plus ; le
   propriétaire peut préférer qu'un abandon reste interne à SYNE. L'étude conclut l'inverse :
   invisible, il fausse les mesures.
2. **La valeur 300.** Elle est bornée par une mesure (81 ticks) et par un précédent (300). Un
   profil plus vaste la dépassera : faut-il un paramètre de profil plutôt qu'une constante ?
3. **Le point 2.c** (répartition des agents entre les cases d'un affleurement) : c'est le seul
   chemin mesuré restant vers une chaîne complète. Il n'a pas été fait dans ce tour.
