# Annexe B. Dictionnaire des métriques et des formules

**État de cette annexe** : arrêtée au 12 décembre 2026. Les fiches de métriques de cette date forment un catalogue de soixante et une entrées. Cette annexe donne la règle de lecture, les familles, les unités et les conventions d'échelle. Elle ne recopie pas les soixante et une fiches : elle donne la forme d'une fiche et renvoie au catalogue pour les valeurs.

**Avertissement.** Une métrique mesure une grandeur définie ; elle ne mesure pas ce que le lecteur espère. Cette annexe est écrite pour rendre ce malentendu difficile.

## B.1 La règle de lecture en trois temps

Toute lecture d'une métrique suit trois temps, et sauter un temps produit une erreur de lecture, pas une erreur de mesure.

**Premier temps, la fiche.** Chaque métrique a une fiche qui donne son unité, son domaine, sa population, sa fenêtre, son statut et son avertissement. Sans la fiche, un nombre est un nombre.

**Deuxième temps, la couverture.** Il faut vérifier quels ticks ont été mesurés, combien manquent, et si la conservation des détails est complète. Une courbe qui relie deux points distants de mille ticks ne montre pas mille ticks.

**Troisième temps, l'affichage autorisé.** La fiche dit ce que la vue peut montrer. Deux unités ne se mettent pas sur le même axe, et une valeur non mesurée ne s'affiche jamais comme un zéro.

Cette règle a une version courte, et je la donne telle quelle : chercher la fiche, vérifier la couverture, n'afficher que ce que la fiche autorise.

## B.2 Les familles de métriques

Le catalogue se lit par familles. Chaque famille correspond à un moteur de calcul, et chaque moteur publie ses séries par tick.

| Famille | Ce qu'elle décrit |
| :-- | :-- |
| Diversité cognitive | distribution des croyances, des objectifs et des actions entre agents |
| Propagation de l'information | émissions, réceptions, sauts, incompréhension |
| Complexité sociale | confiance, groupes, communautés inférées, densité du réseau |
| Convergence des objectifs | part d'agents qui poursuivent un même but, consensus |
| Boucles de rétroaction | récurrences entre décisions et états |
| Durabilité des ressources | réserves, consommation, viabilité de la population |
| Dynamique des groupes | formations, dissolutions, tailles, sorties |
| Indice d'émergence | signaux agrégés par l'indice, en statut exploratoire |

Deux familles ne doivent pas être confondues. La complexité sociale compte des structures observées ; la dynamique des groupes compte des événements dans le temps. Une population peut avoir une structure stable et une dynamique nulle, ou l'inverse.

### Les moteurs qui publient

Huit moteurs publient des séries, et il est utile de savoir lequel produit quoi avant de citer une valeur.

Le moteur de diversité cognitive publie la distribution des croyances, des objectifs et des actions. Le moteur de propagation publie les volumes, les sauts et l'incompréhension. Le moteur de complexité sociale publie la confiance, le graphe et les communautés inférées. Le moteur de convergence publie la part d'agents qui poursuivent un même but. Le détecteur de boucles publie des récurrences, en statut exploratoire. Le moteur de durabilité publie les réserves, la consommation et la viabilité. Le moteur de dynamique des groupes publie les formations, les dissolutions et les tailles. Le moteur d'indicateurs publie les signaux et l'indice composite.

Un même run alimente les huit. Une phrase qui attribuerait une valeur au « moteur » sans dire lequel serait imprécise, et cette imprécision se propage dans les rapports.

## B.3 La forme d'une fiche

Une fiche de métrique porte neuf éléments, et chacun répond à une question de lecture.

| Élément | Question à laquelle il répond |
| :-- | :-- |
| nom | quel calcul exactement |
| unité | en quoi le nombre est exprimé |
| domaine | quelles valeurs sont possibles |
| population | sur quoi le calcul porte, et quel dénominateur |
| fenêtre | sur quelle durée la valeur est agrégée |
| statut | stable, exploratoire ou suspendu |
| avertissement | ce que la valeur ne dit pas |
| renommage | l'ancien nom, s'il a changé |
| visualisation | ce que la vue a le droit de montrer |

Le dénominateur est l'élément le plus souvent négligé, et c'est celui qui trompe le plus. Une part calculée sur les agents vivants, une densité calculée sur les paires possibles, une couverture calculée sur les émetteurs observés : trois dénominateurs, trois significations. Une part de cent pour cent sur un dénominateur d'un seul agent n'est pas une unanimité.

## B.4 Les unités

Les unités du catalogue ne sont pas toutes des nombres simples. Certaines sont des rapports, d'autres des variances, d'autres des sorties structurées.

| Unité | Sens | Exemple de fiche |
| :-- | :-- | :-- |
| sauts | nombre maximal de sauts d'un message | profondeur de propagation |
| messages par entité et par tick | volume rapporté à la population et au temps | volume de messages |
| groupes pour mille ticks | événements normalisés sur la fenêtre observée | taux de formation |
| entités | taille moyenne d'une communauté inférée | taille moyenne |
| membres | sorties moyennes par dissolution | sorties par dissolution |
| unité par tick | volume consommé rapporté à la durée observée | consommation |
| confiance | poids déclaré entre zéro et un | confiance moyenne |
| unité au carré | variance, jamais comparable à la grandeur de base | variance de confiance |
| non numérique | sortie structurée : comptages classés, liste, texte | phénomènes détectés |

La variance est le piège le plus courant. Une variance de confiance s'exprime en confiance au carré ; la comparer à une confiance moyenne est une faute d'unité, et une faute d'unité ne se corrige pas par une phrase d'explication.

## B.5 Les dénominateurs publiés

Le catalogue publie les dénominateurs, et il faut les lire avant tout ratio. Les principaux sont : le nombre d'agents vivants, le nombre de paires d'agents pour une densité de réseau, le nombre d'émetteurs observés pour une couverture, le nombre de réserves dont la capacité est publiée pour une couverture de ressources, et le nombre de dissolutions qui publient un succès pour une part de succès.

Un ratio sans son dénominateur est une opinion. Un ratio avec un dénominateur qui exclut silencieusement une partie de la population est une opinion déguisée. La règle est donc : le dénominateur est publié avec la valeur, et il se lit en premier.

## B.6 Les conventions d'échelle

Neuf conventions, toutes vérifiables dans le dictionnaire.

L'axe temporel porte des ticks réels. Une lacune se voit comme un point nul, et l'axe n'est pas décalé pour la masquer.

Les fractions sont publiées brutes entre zéro et un. Une conversion en pourcentage est une décision d'affichage, et elle doit être documentée.

Les entropies existent en deux unités : en bits brut et en fraction normalisée. Deux unités, deux séries, jamais sur le même axe.

Les variances s'expriment au carré et ne se comparent pas à la grandeur d'origine.

La valeur nulle a trois états distincts : un zéro publié est un zéro observé, un indicateur de non-mesure est un repli neutre, et une absence de point est un tick sans observation.

L'échantillonnage réduit la couverture, et l'âge réel d'un contexte est publié. Un contexte détaillé peut être en retard de plusieurs ticks sur le dernier tick du run.

Le statut exploratoire s'affiche toujours avec sa mention. Un statut suspendu ne produit aucun résultat.

Deux runs ne se comparent que si la conservation, la cadence d'échantillonnage, la cadence d'analyse, la version et la graine sont connues.

L'arrondi d'affichage ne modifie jamais la valeur publiée.

### Le masque des trous

Une série publiée par tick porte une provenance par tick. Ce masque remplit trois fonctions, et chacune évite une erreur.

Il montre les ticks sans observation, qui apparaissent comme des points nuls et non comme des zéros. Il indique la cadence réelle d'un contexte détaillé, qui peut être en retard sur le dernier tick du run. Et il permet de compter les exclusions d'une distribution : une classe vide comptée comme zéro fausserait la lecture.

La conséquence pratique est simple : avant de lire une courbe, regarder le masque. Une courbe complète et une courbe trouée peuvent avoir la même forme, et seule la seconde dit la vérité sur la couverture.

### La distribution d'une métrique

Le catalogue permet de calculer une distribution : des intervalles et des effectifs, avec les exclusions comptées. Trois règles l'encadrent.

Aucune extrapolation : la distribution décrit les valeurs observées, pas une population plus large.

Les classes vides sont affichées comme vides, jamais comme une valeur nulle de la grandeur.

Et l'intervalle choisi est publié avec la distribution, parce qu'un changement d'intervalle change la forme du dessin sans changer les données.

## B.7 L'indice d'émergence

L'indice d'émergence est un indicateur exploratoire. Il agrège des signaux de plusieurs familles avec des poids, et il publie ses contributions.

Les poids en vigueur sont datés et non calibrés : ils sont hérités d'une version antérieure, et aucune campagne n'a établi qu'ils produisent un classement juste. Le catalogue les donne, et le livre ne les présente jamais comme validés.

Trois règles entourent l'indice. Un indice ne prouve pas une émergence : il signale des valeurs qui franchissent des seuils déclarés. Un signal porte sa règle, sa valeur et son seuil. Et une provenance inattendue est traitée comme un échec de critère, jamais comme un silence.

## B.8 Ce que ces métriques ne mesurent pas

Une annexe de métriques qui ne dirait pas ses angles morts serait un catalogue publicitaire. Six manques sont connus.

La propagation mesure l'émission, pas la réception. Le délai publié est celui au bout duquel une majorité d'agents ont émis.

La décroissance de confiance par saut décrit une règle, pas une précision observée.

Une communauté est inférée par le graphe de confiance ; elle n'est pas une organisation déclarée. Le mot communauté est donc une lecture du graphe, pas une entité du monde.

Un territoire est une zone de présence calculée, jamais une souveraineté.

Le mot culture n'a pas de métrique. Il est un horizon de recherche, et le catalogue ne le mesure pas.

Et les séries du monde qui n'ont pas de point de publication dédié, comme les saisons ou les débits, ne figurent pas dans le dictionnaire. Leur absence n'est pas une absence de phénomène : c'est une absence de publication.

## B.9 Renommages et continuité

Certaines métriques ont changé de nom. Le catalogue conserve l'ancien nom dans la fiche, ce qui permet de relire une série ancienne sans la confondre avec une autre. L'annexe H donne la liste des termes abandonnés dans le livre ; le catalogue donne la liste des noms abandonnés dans le code.

Les deux listes ne coïncident pas, et c'est normal. Un mot du livre peut changer sans que la métrique change de nom, et une métrique peut être renommée sans que le livre en parle.

### Le catalogue et le livre

Le catalogue de métriques et cette annexe n'ont pas le même objet, et il faut le dire pour éviter une confusion de statut.

Le catalogue est un document de référence vivant : il change avec chaque métrique ajoutée, renommée ou suspendue. Cette annexe est datée : elle décrit la forme d'une fiche et les conventions de lecture, et elle ne suit pas les ajouts.

Un lecteur qui cite une valeur doit donc citer le catalogue à sa date, et non cette annexe. Une annexe datée qui recopierait les fiches serait fausse au premier ajout, et elle donnerait l'illusion d'une source unique.

Une conséquence pour le lecteur du livre imprimé mérite d'être écrite. Il ne peut pas ouvrir le catalogue, et cette annexe ne le remplace pas. Ce qu'il peut faire, c'est lire les valeurs du livre avec leurs réserves, et savoir qu'une fiche existe pour chaque métrique citée. Le livre donne la règle ; le dépôt donne la fiche. Cette répartition est la seule qui reste vraie après impression.

Une dernière conséquence concerne la comparaison entre éditions. Une métrique renommée change de fiche, pas de sens. Une métrique suspendue disparaît des résultats, pas de la mémoire du projet. L'annexe H donne les mots abandonnés ; le catalogue donne les noms abandonnés ; les deux ensemble permettent de relire une série ancienne sans la confondre avec une série actuelle.

## B.10 Ce que cette annexe ne permet pas de conclure

- Elle ne donne aucune valeur mesurée : le catalogue les donne, à sa date.
- Elle n'établit pas que l'indice soit calibré : il ne l'est pas.
- Elle ne dit pas quelles métriques sont pertinentes pour une question donnée : c'est le rôle d'un protocole.
- Elle ne remplace pas la lecture d'une fiche avant de citer un chiffre.
- Elle ne prétend pas que le catalogue soit complet : les séries sans point de publication n'y figurent pas.
