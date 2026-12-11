# REV-43 — Indice d'échec par agent (11 décembre 2026)

Une case d'approche qui vient d'échouer pour un agent sort de **son** indice pendant 120
ticks, puis revient. Aucune exclusion globale, aucune exclusion définitive.

**Résultat : aucune régression.** Le bois reste à 85, la pierre à 2, et les refus baissent de
21 à 13. **La chaîne complète n'apparaît pas** ; le verrou suivant est nommé au §4, avec son
chiffre.

## 1. Ce qui est livré

| Élément | Détail |
| :-- | :-- |
| Mémoire | `Dictionary<ulong, Dictionary<(X,Y,Z), long>>` dans `Program.cs` : par agent, par case, avec une échéance |
| Alimentation | un refus `source_not_found` **et** un abandon `macro_stalled` sur une récolte portant un indice enregistrent la case de cet indice |
| Effet | `HintFor(agentId, item, tick)` écarte cette case pour cet agent seulement, pendant 120 ticks |
| Fin de l'exclusion | l'échéance expire, et `TryNearestForItem` retombe sur la recherche sans filtre si toutes les cases sont écartées : la case revient toujours |
| Signalements | `PrismResourceSites.TryNearestForItem` gagne un prédicat `allow`, avec repli non filtré |

Durée **120 ticks**, justifiée par la mesure du tour précédent : la macro productive la plus
longue du profil minimal dure **81 ticks**, donc 120 laisse à l'agent le temps d'un trajet et
d'une prise sur une autre case. Ce n'est pas un réglage arbitraire, et c'est 40 % de moins
qu'une fenêtre de refus durable.

Pourquoi ce n'est pas le piège du commit `72bde68` :

| Piège du 72bde68 | Ce tour |
| :-- | :-- |
| exclusion **globale** de la case occupée | exclusion **par agent** |
| exclusion de **toutes** les cases occupées, pour toutes les matières | exclusion de **la seule case qui a échoué**, pour la matière de la demande |
| exclusion **permanente** pendant tout le run | exclusion de **120 ticks**, avec repli non filtré |

## 2. Mesure de contrôle (500 ticks, `minimal`, graine 7, 100 agents)

| Grandeur | Avant (`ea4bd1e`) | Après |
| :-- | --: | --: |
| Prélèvements `log` | 85 | **85** (aucune régression) |
| Prélèvements `stone` | 2 | **2** (aucune régression) |
| Fabrications | 170 | 170 |
| Chaînes complètes | 0 | 0 |
| Refus (a) hors case d'approche | 7 | 7 |
| Refus (b) sur place sans perception | **14** | **6** |
| Refus `source_not_found` | **21** | **13** |
| Abandons explicites `macro_stalled` | 24 | 24 |
| Agents portant deux pierres | 0 | 0 |
| Empreinte couplée | `a9726c172c197cf7` | `a9726c172c197cf7` |

La répartition de l'indice s'améliore aussi, mesurée par la sonde : la case la plus demandée
reçoit **10** dispatches de pierre au lieu de 12, sur 6 cases au lieu de 6 — la pression baisse
sans se déplacer d'un bloc.

## 3. Empreintes

| Empreinte | Avant | Après | Mouvement |
| :-- | :-- | :-- | :-- |
| `contentHash` pack minimal | `603EBB24…B16EE9E1` | identique | aucun |
| Monde v2 (12345 / 424242 / 999) | `4944269235643745336` / `610198352612439893` / `4159988830176041141` | identiques | aucun |
| Neuf campagnes dorées | valeurs du 11 décembre | identiques | aucun |
| Empreinte couplée | `a9726c172c197cf7` | `a9726c172c197cf7` | aucun |

Quatre exécutions consécutives du code final rendent `a9726c172c197cf7` avec les mêmes
compteurs, dont deux avec la sonde active. Aucune valeur n'a bougé : le correctif change
l'indice de quelques agents de pierre, mais ces agents n'aboutissaient déjà pas, donc le monde
final est identique.

## 4. Le verrou suivant, avec son chiffre

Le plan d'indice est corrigé et il tient. Ce qui reste n'est plus le choix de la case :

| Fait | Valeur |
| :-- | --: |
| Dispatches de pierre acceptés (`result=ok`) | **26** |
| blocs de pierre dans la vue (`view=1`) sur ces 26 dispatches | 26 |
| Unités de pierre prélevées | **2** |
| Macros de pierre abandonnées à 300 ticks | **24** |
| Agents portant deux pierres | 0 |
| Chaînes complètes | 0 |

**La macro de pierre démarre, avec la bonne case et un bloc perçu, et n'aboutit pas : elle
dure 300 ticks puis se fait abandonner.** Sur 26 départs, 2 seulement produisent une unité.
Le verrou n'est donc ni la perception, ni la case d'approche, ni la répartition : il est dans
le **déroulement** de la macro de pierre après son acceptation. Prochaine mesure à faire : ce
que fait l'agent entre le dispatch et l'abandon (pas de déplacement, action à durée, attente
d'action différée), tick par tick.

Je m'arrête ici, comme demandé : ce n'est pas une correction à tenter à l'aveugle.

## 5. État

- Suites : PRISM **576/576**, SYNE **871/871**.
- `macro_stalled` reste un motif du contrat ; 300 reste une constante documentée.
- Branche `review/projet-v2`, aucune PR, aucun merge, arbre propre.

## 6. Question pour Donovan

Le verrou restant est interne à la macro de pierre. Faut-il l'instruire dans ce ticket REV-43,
ou ouvrir un ticket dédié « déroulement des macros de récolte » ? Ce n'est pas à moi de
trancher le découpage.
