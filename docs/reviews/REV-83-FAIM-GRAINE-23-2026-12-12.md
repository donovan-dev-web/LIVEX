# REV-83 — Faim de la graine 23 et marche vers sa propre case

**Date** : 13 décembre 2026 · **Branche** : `review/projet-v2` · **Horizon** : 2 000 ticks, 12 agents,
graines 7, 11 et 23, deux passes identiques par graine.

**Verdict : la survie n'est pas tenue.** La famine de la graine 23 a changé de cause et de forme,
mais elle n'est pas réglée : des agents restent à 100 de faim et de soif. Je ne masque pas ce
résultat et je ne passe pas à `Trade`.

---

## 1. La cause trouvée : une cible de recherche traduite en prélèvement

Un désir de nourriture sans source en vue produit une cible de type **point** —
`search-SeekFood`, huit cases dans une direction tirée. Le pont la traduisait quand même en
`ObtenirObjet` : l'hôte cherchait un objet **là où l'agent n'avait rien perçu**, refusait
`source_not_found`, et l'agent restait immobile en redécidant la même chose toutes les 30 ticks.

Mesures de la graine 23 avant correction (`rev82j`) : 250 décisions `SeekFood` par tranche,
**0 marche, 0 repas**, faim à 100 dès t ≈ 1 500, 4 puis 2 consommations par tranche.

Ce n'était donc ni des piles épuisées, ni une portée de pile : c'était le **type de cible** que le
pont ignorait.

## 2. Les correctifs

| Correctif | Fichier | Effet |
| :-- | :-- | :-- |
| Une cible `point` devient un `Aller` ; une cible `node` reste un `ObtenirObjet` | `syne/Simulation.Console/Integration/PrismDecisionCommandMapper.cs` | L'agent marche vers la zone à explorer au lieu de saisir dans le vide |
| Aucun `Aller` vers la case où l'agent se tient déjà (`selfFeet` de l'observation) | `syne/Simulation.Console/Program.cs` | Marches à `stepCount = 0` : 107 sur 289 → **0 sur 335** |
| Budget de chemin : second essai au budget du monde quand le budget proportionnel est épuisé | `prism/Prism.Core/World/AgentLifecycleSystem.cs` | **Retiré** : il cassait un test de mémoïsation (`PathMemoVerificationTests`) et deux empreintes dorées de bots (`random`, graines 1 et 2), et je n'avais aucune mesure de son effet (voir §5) |

Le troisième correctif était écrit pour une observation des graines 7, 11 et 23 : plusieurs agents
restent à 100 de faim et de soif avec 22 à 70 refus `path_budget_exceeded`. `NodeBudgetExceeded` dit
« je n'ai pas fini d'explorer », jamais « il n'y a pas de chemin ». Il est **retiré le jour même** :
`PathMemoVerificationTests.VerificationCatchesACachedPathTheWorldHasOutgrown` échoue (le test vérifie
qu'un chemin mémorisé se rejoue au même budget, ce que le second essai efface), et deux empreintes
dorées de bots changent. Une capacité qui déplace deux empreintes dorées sans mesure ne s'ajoute pas.

## 3. Mesures par graine et par tranche

Deux passes identiques par graine : graine 7 `392b50f2f54f1744`, graine 11 `3c2685289d755e8c`,
graine 23 `a4c293faf80aaf8f`.

### Graine 23 (`rev83a`)

| Tranche | `Drink` | Repas | Faim min | Soif min | `path_budget_exceeded` | marches `stepCount=0` |
| :-- | --: | --: | --: | --: | --: | --: |
| 0–249 | 94 | 46 | 0,0 | 0,0 | 38 | 0 |
| 250–499 | 315 | 63 | 20,0 | 17,9 | 45 | 0 |
| 500–749 | 326 | 65 | 20,0 | 20,0 | 44 | 0 |
| 750–999 | 372 | 40 | 24,0 | 20,0 | 32 | 0 |
| 1 000–1 249 | 120 | 20 | 29,0 | 36,0 | 27 | 0 |
| 1 250–1 499 | 185 | 19 | 27,5 | 35,1 | 24 | 0 |
| 1 500–1 749 | 361 | 31 | 27,5 | 29,1 | 32 | 0 |
| 1 750–1 999 | 360 | 40 | 34,0 | 38,9 | 34 | 0 |

Consommations 221 → **318** ; `Drink` 1 308 → 2 133. Mais **le minimum par tranche cache les
agents qui meurent** : les agents 1, 2, 5 et 9 restent à **100 de faim et 100 de soif**, avec 70,
63, 69 et 22 refus `path_budget_exceeded`. Ce sont eux qui portent le défaut ouvert (§5).

### Graine 7 (`rev83b`)

| Tranche | `Drink` | Repas | Faim min | Soif min | `path_budget_exceeded` | marches `stepCount=0` |
| :-- | --: | --: | --: | --: | --: | --: |
| 0–249 | 393 | 55 | 0,0 | 0,0 | 11 | 0 |
| 250–499 | 614 | 90 | 20,0 | 20,2 | 14 | 0 |
| 500–749 | 340 | 56 | 20,0 | 20,4 | 19 | 0 |
| 750–999 | 420 | 62 | 20,0 | 20,1 | 17 | 0 |
| 1 000–1 249 | 304 | 45 | 20,0 | 3,0 | 16 | 0 |
| 1 250–1 499 | 161 | 27 | 20,0 | 20,4 | 17 | 0 |
| 1 500–1 749 | 248 | 29 | 20,0 | 20,6 | 17 | 0 |
| 1 750–1 999 | 421 | 35 | 20,0 | 20,0 | 16 | 0 |

L'**agent 1** reste à 100 de faim et de soif, avec 71 refus `path_budget_exceeded` et 2 marches.
C'est le même défaut que sur la 23.

### Graine 11 (`rev83e`)

| Tranche | `Drink` | Repas | Faim min | Soif min | `path_budget_exceeded` | marches `stepCount=0` |
| :-- | --: | --: | --: | --: | --: | --: |
| 0–249 | 536 | 39 | 0,0 | 0,0 | 6 | 0 |
| 250–499 | 462 | 41 | 21,5 | 20,2 | 9 | 0 |
| 500–749 | 212 | 36 | 30,5 | 38,0 | 11 | 0 |
| 750–999 | 316 | 40 | 30,5 | 25,5 | 9 | 0 |
| 1 000–1 249 | 527 | 20 | 38,5 | 45,0 | 10 | 0 |
| 1 250–1 499 | 369 | 16 | 24,5 | 39,0 | 4 | 0 |

L'**agent 1** reste à 100 de faim et de soif (49 refus). L'**agent 2** reste à 100 de soif.

### Marches nulles

Sur les trois graines : **0 marche à `stepCount = 0`** (contre 107 sur 289 avant), et les compteurs
restent nuls dans chaque tranche. La séquence a disparu, pas seulement baissé. Les marches ouvertes
à la fin d'un run ne dépassent pas 5 par agent.

## 4. Ce qui est vérifié

| Vérification | Résultat |
| :-- | :-- |
| Build SYNE et PRISM, Release | **0 avertissement, 0 erreur** |
| `engineVersion` | 0.28.0 dans `Directory.Build.props`, `component.json`, `API_CONTRACTS.md`, `CHANGELOG` SYNE, `ObservabilityContract.cs` |
| Deux passes par graine | empreintes identiques : 7, 11 et 23 |

Les avertissements observés avant (12 PRISM, 3 SYNE) n'étaient pas du code : c'étaient des
`MSB3026` de fichiers verrouillés par un hôte PRISM resté en vie. Un hôte oublié tenait les DLL ;
après nettoyage des processus, les deux solutions compilent à 0 avertissement.

## 5. Ce qui reste ouvert, et ce qui n'a pas été mesuré

- **Le budget de chemin reste le point bloquant n° 1.** Les agents qui meurent ont tous des refus
  `path_budget_exceeded`, et le second essai au budget du monde — écrit, puis retiré — demandait de
  ré-épingler deux empreintes dorées sans preuve de gain. La prochaine étape est de mesurer
  d'abord, puis de ré-épingler si le gain est réel.
- **Les runs de ce tour n'ont pas démarré** : l'hôte PRISM refuse `prepare` en état `Ready` (HTTP
  409) ou meurt entre le contrôle de santé et le premier appel. Les mesures du §3 viennent des runs
  `rev83a/b/c/e/j/k`, faits avec les deux premiers correctifs seulement.
- **Graine 31 non jouée.** Elle devait vérifier qu'une graine qui va bien n'est pas un hasard ; le
  temps a manqué.
- Les agents 1 (graines 7, 11, 23), 2 et 5 (graine 23) restent à 100 : ce sont eux qui décideront du
  verdict final.
- `target_out_of_bounds` (35, agent 12, graine 23) reste à instruire : une cible de recherche
  tombait hors du monde.

## 6. Réversibilité

Chaque correctif est indépendant : retirer la condition `TargetType` du mapper rend la cible `point`
à nouveau traduite en prélèvement ; retirer le test `selfFeet` réémet les marches nulles ; retirer
`FindMovePath` rend le budget proportionnel sec. Aucun n'ajoute de règle de comportement : ils
portent sur la traduction d'une intention, le cycle de vie d'une marche et le budget d'une
recherche.
