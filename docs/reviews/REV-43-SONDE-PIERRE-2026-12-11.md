# REV-43 — Sonde de diagnostic sur la pierre (reprise du 11 décembre 2026)

Une seule question : hypothèse A (`selfFeet` fausse le classement) ou hypothèse B (le bloc
n'est pas dans le volume de perception au dispatch) ?

**Réponse : aucune des deux.** Les positions concordent et la perception voit le bloc. La
sonde montre autre chose : l'indice envoyé avec la récolte désigne un gisement qui ne contient
pas la matière demandée.

Aucune correction n'a été faite. Aucun pack n'a été modifié. Aucune voie n'a été ouverte.

## 1. La sonde

Deux morceaux, tous deux inertes sans la variable d'environnement `LIVEX_STONE_PROBE` :

| Côté | Fichier | Ce qu'il écrit |
| :-- | :-- | :-- |
| PRISM | `prism/Prism.Host/Ticking/StoneProbe.cs` | au dispatch d'un `ObtenirObjet` : tick, agent, objet, position réelle de l'agent (milli-blocs ramenés en blocs), case d'indice, distance réelle, surface de la colonne, matériau des **quatre cases de côté à la hauteur de l'indice**, présence de chacune dans la vue, matériau au-dessus et en dessous, nombre de sources perçues pour l'objet, issue |
| SYNE | `syne/Simulation.Console/Integration/StoneProbeLog.cs` | à la fin d'une récolte : tick, agent, objet, case crue (`selfFeet`), indice, distance, issue (`ok`, `miss_a`, `miss_b`) |

Pourquoi les quatre cases de côté : l'indice est la **case d'approche**, une case vide où
l'agent doit se tenir. Le bloc visé est donc sur un côté, à la même altitude. Regarder la case
d'indice elle-même ne dit rien — c'est l'erreur de la première version de la sonde, corrigée.

Mesure : profil `minimal`, graine 7, 100 agents, 500 ticks, tout le reste inchangé.

## 2. Ce que la sonde a écrit

| Grandeur | Valeur |
| :-- | --: |
| Dispatches `ObtenirObjet` journalisés | 207 |
| dont pierre | 85, tous `source_not_found` |
| dont bois | 122, dont 115 `ok` et 7 `source_not_found` |

### Les positions concordent (hypothèse A)

Distance réelle entre la case des pieds publiée par PRISM et la case d'indice :

| Distance (Manhattan, altitude comprise) | Dispatches de pierre |
| :-- | --: |
| 0 | 76 |
| 1 | 7 |
| 2 | 1 |
| 5 | 1 |

83 des 85 refus se produisent avec l'agent **sur** la case d'approche, mesuré par PRISM et non
par la croyance de SYNE. Le classement de SYNE (87 « sur place », 7 « hors case ») est donc
juste. `selfFeet` ne fausse rien : **hypothèse A réfutée**.

### Le bloc est dans la vue (hypothèse B)

Matériau des quatre cases de côté, sur les 85 refus de pierre :

| Matériau | Occurrences |
| :-- | --: |
| air | 220 |
| `coal_ore` | 51 |
| `iron_ore` | 34 |
| `grass` | 35 |
| **`stone`** | **0** |

| Constat | Valeur |
| :-- | --: |
| Refus avec un minerai adjacent | 59 / 85 |
| dont ce minerai est **dans la vue** de l'agent | **59 / 59** |
| Refus avec au moins une case de côté dans la vue | 85 / 85 |

À chaque fois qu'un minerai est à côté de l'agent, il est dans `GetPerceivedEntries`. La
perception n'est pas en cause : **hypothèse B réfutée**.

### Contrôle sur le bois

| Constat | Valeur |
| :-- | --: |
| Tronc adjacent et dans la vue | 91 |
| Tronc adjacent et hors de la vue | 7 |

Le bois est perçu puis prélevé (84 réussites) ; la machinerie d'acquisition fonctionne.

## 3. Ce que la sonde montre à la place

L'objet demandé est `stone`. Les gisements atteints sont des **minerais** : `coal_ore` et
`iron_ore`. Leurs produits sont `coal` et `iron_ore_chunk`, pas `stone`. Aucune case `stone`
n'apparaît à côté d'une case d'approche, sur 85 tentatives.

Trois faits de code expliquent cela, tous vérifiables sans exécution :

1. **La table des gisements ne lit que les surcharges.** `PrismResourceSites.Build` parcourt
   `grid.Blocks`, et `PrismWorldGrid.TryParse` ne remplit `Blocks` qu'avec les surcharges
   **non aériennes** de l'instantané. La pierre du sous-sol n'est pas une surcharge : elle
   n'entre jamais dans la table. Seuls l'eau, les arbres, les minerais et les constructions
   peuvent être des gisements.
2. **La famille `Mineral` mélange la pierre et les minerais.** `PrismContentMaterials` range
   sous `Mineral` tout matériau qui porte le tag `ore` **ou** le tag `stone`. `stone` et
   `iron_ore` (qui porte aussi le tag `stone`) sont donc la même famille.
3. **L'indice suit la famille, pas l'objet.** `LoadDropItemKinds` associe `stone` à `Mineral`,
   et la prospection envoie l'agent au **plus proche gisement de la famille**. Pour une
   demande de `stone`, cet indice désigne le plus souvent une veine de minerai.

Conséquence : `source_not_found` est la **réponse correcte**. Il n'y a pas de pierre
percevable à l'endroit où la récolte est demandée, et il ne peut pas y en avoir tant que la
pierre n'existe pas en surcharge.

## 4. Empreintes

| Contrôle | Valeur |
| :-- | :-- |
| Empreinte couplée, run avec sonde | `86a368e6dcd3b128` |
| Empreinte couplée de référence | `86a368e6dcd3b128` |
| Prélèvements / fabrications | identiques : `log` 84, `stone` 0, 167 |
| Refus (a) / (b) | identiques : 7 / 87 |

La sonde ne bouge aucune empreinte : elle lit et elle écrit un fichier, et elle rend
immédiatement quand la variable d'environnement est absente. Elle reste dans le dépôt pour que
la mesure soit reproductible ; sans `LIVEX_STONE_PROBE`, elle ne coûte qu'un test de chaîne.

## 5. Recommandation de voie

Le diagnostic déplace la question. Ni la physique ni la perception ne bloquent la pierre : la
pierre n'existe pas comme gisement. La plus petite modification qui débloque la chaîne est
**l'affleurement de pierre**, celle que la mesure du 10 décembre avait fait écarter faute de
cause :

- **Voie recommandée — affleurement de pierre par zone d'apparition** (la modification de pack
  déjà spécifiée). Elle crée des blocs `stone` en **surcharge**, donc des gisements dans la
  table, donc des cases d'approche, donc des blocs percevables. Coût : génération de monde.
  Risque d'empreintes : élevé et assumé — `contentHash` et les trois empreintes de monde
  changent, et les neuf empreintes dorées sont à re-calculer. C'est la voie qui rend la chaîne
  possible.
- **Complément recommandé — indice par objet, pas par famille.** Envoyer l'agent vers un
  gisement dont les produits contiennent l'objet demandé. Coût : faible, côté SYNE seulement.
  Risque d'empreintes : faible. Sans lui, une demande de `stone` continuera d'aller vers une
  veine de minerai, même quand des affleurements existeront.

Les deux voies de conception du rapport d'état (adjacence en colonne, perception des blocs vus
récemment) **ne répondent pas à cette cause** : l'une et l'autre supposent un bloc à portée
que la perception manquerait, et la sonde montre que ce bloc n'existe pas.

## 6. État

- Empreinte couplée inchangée, compteurs inchangés.
- Suites au dernier passage complet : PRISM 576/576, SYNE 871/871.
- Aucune correction, aucun changement de comportement, aucune modification de pack.
- Aucune PR, aucun merge.
