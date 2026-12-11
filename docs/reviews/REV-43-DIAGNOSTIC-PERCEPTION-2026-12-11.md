# REV-43 — Diagnostic de la perception au refus (11 décembre 2026)

Diagnostic pur. **Aucun code modifié, aucune empreinte déplacée.** Le verdict corrige une
erreur du rapport précédent, et il écarte les deux causes que j'avais proposées.

## 1. Ce que la sonde enregistre

`Prism.Host/Ticking/StoneProbe.cs` (déjà livré, inerte sans `LIVEX_STONE_PROBE`) écrit une
ligne par dispatch d'`ObtenirObjet` :

| Champ | Contenu |
| :-- | :-- |
| `pos` | case des pieds de l'agent |
| `hint` | case d'approche envoyée par SYNE |
| `dist` | distance de Manhattan entre les deux |
| `surf` | matériau et altitude de la colonne de l'indice |
| `side` | matériau des quatre cases de côté, à l'altitude de l'indice |
| `view` | pour chacune de ces quatre cases : 1 si elle est dans la perception de l'agent |
| `up` / `down` | matériau au-dessus et en dessous de l'indice |
| `perceived` | nombre de sources perçues de l'objet demandé |
| `result` | `ok` ou le code d'erreur |

Exécution : `minimal`, graine 7, 100 agents, 500 ticks, sonde active. Empreinte couplée
`a9726c172c197cf7` — **identique**, la sonde ne change rien.

## 2. Le fait qui change tout

J'ai apparié chaque issue (`[prod] OK/KO GatherProductionCommand`) avec le dernier dispatch du
même agent. Résultat :

| Matière | Dispatches | Terminés (`OK`) | Refusés (`KO source_not_found`) | Sans issue à 500 ticks |
| :-- | --: | --: | --: | --: |
| `log` | 106 | 85 | **21** | 0 |
| `stone` | **26** | **2** | **0** | **24** |

**Les 21 refus `source_not_found` sont tous du bois.** Les 14 refus « (b) sur place, sans
perception » ne concernent pas la pierre : la sonde montre pour eux `side=S=log`, `view=0000`,
c'est-à-dire une case d'approche d'arbre dont l'arbre a été pris par un autre agent.

Mon rapport précédent disait « 21 refus `source_not_found` à la récolte de pierre ». C'était
faux. Je le corrige ici.

## 3. La pierre : 26 dispatches, tous acceptés, aucun refusé

Les 26 lignes de pierre, sans exception :

| Observation | Valeur |
| :-- | --: |
| Dispatches avec `result=ok` | **26 / 26** |
| Agents déjà sur la case d'approche (`dist=0`) | 25 / 26 |
| Dispatches où un bloc de pierre est dans la vue (`view` = 1 sur le côté `N` ou `S`) | **26 / 26** |
| Sources de pierre perçues au moment du dispatch | **16**, puis 15 au tick 168 |

Exemples bruts, tels quels :

```
t=73  a=26 pos=104.500,67.500,35.000 hint=104,67,35 dist=0 side=N=stone W=air E=air S=stone view=1001 perc=16 ok
t=90  a=16 pos=98.500,65.500,35.000  hint=98,65,35  dist=0 side=N=air  W=air E=air S=stone view=0001 perc=16 ok
t=96  a=11 pos=103.500,66.500,35.000 hint=103,66,35 dist=0 side=N=grass W=stone E=stone S=air view=1110 perc=16 ok
```

## 4. Verdict sur les deux causes proposées

| Cause possible | Verdict | Preuve |
| :-- | :-- | :-- |
| **La case d'approche est mal choisie** (le bloc nommé n'est pas celui qu'on croit) | **Écartée** | `side=S=stone` / `side=N=stone` à l'altitude de l'indice, et c'est bien ce bloc qui est pris. Aucun dispatch ne vise une case vide. |
| **Le bloc en surcharge à l'altitude des pieds n'entre pas dans le volume de perception** | **Écartée** | `view` = 1 sur le bloc visé dans les 26 dispatches, et `perceived=16` sources de pierre perçues à chaque fois. |

Les deux causes sont donc fausses. Le problème n'est pas la perception, et il n'est pas non
plus dans le choix de la case.

## 5. Le verrou réel, avec son chiffre

**24 des 26 macros de pierre n'ont aucune issue à 500 ticks.** Ni succès, ni refus : elles
restent en vol. Et 26 dispatches ne produisent que 2 unités parce que les agents se
concentrent sur la même case :

| Fait | Valeur |
| :-- | --: |
| Dispatches de pierre sur **une seule** case d'approche, `(104,71,35)` | **12** |
| Cases d'approche distinctes utilisées par les 26 dispatches | 6 |
| Blocs réellement pris dans tout l'affleurement | **2** (perception 16 → 15 au tick 168) |
| Unités de pierre terminées | 2 |
| Macros de pierre sans issue | **24** |

Cause structurelle : **seize blocs ne donnent que huit cases d'approche**, parce que le pas de 2
fait partager une case entre deux blocs voisins (bloc à `x=100` → approche `101` ; bloc à
`x=102` → approche `101` aussi). Douze agents s'entassent sur une case qui ne dessert que deux
blocs. Les deux blocs partent, et les dix autres agents restent bloqués là, leur macro sans
issue.

## 6. Ce que le correctif devra toucher

Pas la perception, pas la case d'approche, pas le contrat. Trois choses, dans cet ordre :

1. **La case d'approche doit être propre à un bloc.** Une case partagée par deux blocs est un
   goulot : `PrismResourceSites.Build` choisit « le premier voisin praticable » sans vérifier
   qu'un autre bloc la revendique déjà. C'est le premier correctif, et il est petit.
2. **Une macro de pierre doit rendre une issue.** 24 macros sans succès ni refus en 500 ticks,
   c'est un blocage muet : soit l'étape `Move` n'aboutit jamais (la case est occupée par les
   autres agents), soit l'épuisement des sources n'est pas conclu. Un compteur de ticks par
   macro, et un refus explicite au bout du délai, rendraient le prochain diagnostic trivial.
3. **La contention** : plusieurs agents visant la même case d'approche devraient se répartir sur
   les autres cases du même affleurement. C'est le même correctif que la reprise de macro, mais
   appliqué au choix de l'indice, pas à la source.

Le point 1 seul ne suffira pas : sans le point 2, les macros continueront de bloquer en silence.

## 7. État

- Code **inchangé** depuis `2904bac`. Sonde déjà livrée, inerte sans variable d'environnement.
- Empreintes : `a9726c172c197cf7` (deux exécutions), `contentHash` `603EBB24…B16EE9E1`, monde
  `4944269235643745336` / `610198352612439893` / `4159988830176041141`, neuf dorées inchangées.
- Suites : PRISM **576/576**, SYNE **871/871**.
- Branche `review/projet-v2`, documentation seule, aucune PR, aucun merge.
