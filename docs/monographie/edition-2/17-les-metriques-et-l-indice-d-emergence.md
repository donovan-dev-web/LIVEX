# Chapitre 17. Les métriques et l'indice d'émergence

Mesurer l'émergence, c'est mesurer un phénomène que je ne veux pas avoir provoqué. Ce chapitre décrit les sept familles de métriques, le catalogue qui les nomme, le score composite qui les rassemble, et la règle qui évite le plus d'erreurs : distinguer un zéro observé d'un zéro non mesuré.

Il faut tenir d'emblée une distinction qui structure tout le chapitre. Une métrique n'est pas un verdict. C'est une transformation, appliquée à un instantané du monde, qui produit un nombre ou une structure. Ce nombre peut être exact et néanmoins trompeur, s'il est lu comme une conclusion. J'impose donc deux disciplines : nommer chaque métrique pour qu'elle dise exactement ce qu'elle mesure, et publier, à côté de chaque valeur, la preuve que l'instrument a bien mesuré.

**Pourquoi ce chapitre compte pour la question directrice.** Un thermomètre qui modifierait la température en la mesurant ne servirait à rien. La question demande d'observer une émergence que je n'ai pas provoquée ; il faut donc des instruments qui comptent sans influencer. Ce chapitre est celui où cette exigence devient concrète : chaque métrique pose une question précise au monde, et chaque réponse est assortie de sa provenance. C'est ce qui permet de dire non seulement ce que je vois, mais ce que je n'ai pas vu.

## 17.1 Sept familles, un registre

L'observatoire calcule sept familles de métriques, plus un moteur composite.

| Famille | Ce qu'elle mesure |
| :-- | :-- |
| Diversité cognitive | dispersion des croyances et des objectifs |
| Propagation de l'information | circulation et dégradation des messages |
| Complexité sociale | structure du réseau de relations |
| Convergence des objectifs | alignement ou divergence des buts |
| Répétitions d'action | régularités dans l'historique des décisions |
| Durabilité des ressources | stocks, capacités et flux |
| Dynamique des groupes | formation, vie et dissolution des communautés |
| Indicateurs d'émergence | score composite des familles précédentes |

Le registre est ce qui rend l'ensemble extensible sans le rendre opaque. Chaque moteur expose un contrat simple : un nom, une liste de métriques, une fonction de calcul sur un instantané. Le registre les compose sans connaître leurs détails internes. Ajouter une famille ne demande donc pas de modifier les autres, ce qui préserve la lisibilité.

## 17.2 Le catalogue fait foi

Les métriques ne sont pas décrites seulement dans ce livre. Elles sont décrites dans un catalogue versionné, qui porte la version 2.0.0 et compte soixante et une fiches (`docs/echos/METRICS_SPEC.md`, relevé du 22 septembre 2026). En cas d'écart entre ce chapitre et le catalogue, le catalogue fait foi.

Chaque fiche précise l'identifiant, le moteur, le libellé français, l'unité, le domaine, la définition, la formule, la population du dénominateur, la fenêtre, le sens de lecture d'une hausse, le statut, les états de données possibles, l'avertissement éventuel et la forme de visualisation recommandée. Cette exhaustivité n'est pas de la bureaucratie : elle est ce qui permet à deux lecteurs de lire le même chiffre de la même façon. Une métrique sans population de dénominateur est ambiguë, une métrique sans fenêtre est incomparable à elle-même d'un tick à l'autre.

Le nombre de fiches est un chiffre vérifié, et je le cite avec sa date, sans l'étendre. Soixante et une fiches décrites ne signifient pas soixante et une métriques calculées sur chaque run : un catalogue décrit ce qui peut être demandé, et la disponibilité réelle dépend de la fenêtre et de la provenance.

## 17.3 Renommer pour dire la vérité

Une révision sémantique mérite d'être racontée, parce qu'elle est la meilleure illustration de la méthode du chapitre. Plusieurs métriques portaient des noms qui affirmaient plus que ce qu'elles mesuraient.

Une « centralité de réseau » mesurait en réalité la concentration des émissions : elle est devenue « concentration de l'émetteur ». Une « vitesse de diffusion de l'information » mesurait le délai d'émission, c'est-à-dire le moment où une majorité d'entités ont émis, non la réception : elle est devenue « délai de couverture des émetteurs ». Un « potentiel de coopération » ne testait aucune compatibilité par paire : il est devenu « concordance de catégories de buts ». Une « dégradation de précision de rumeur » était un calcul théorique, sans précision observée : elle est devenue « décroissance théorique par saut ». Un « détecteur de boucles » mesurait des répétitions, non des boucles causales, et ses métriques ont été renommées en conséquence. Enfin, un « indice d'imprévisibilité » a été retiré, parce qu'il aurait exigé une base prédictive hors échantillon, qui n'existe pas.

Renommer une métrique pour qu'elle dise la vérité est un acte de méthode, pas de cosmétique. Les anciens noms restent consignés pour migrer les séries historiques, et ne doivent plus être employés.

Ce passage est l'un des plus importants du texte, et il mérite d'être lu lentement. Il raconte une tentation universelle : appeler émergence ce qui n'est qu'une mesure. Un nom ambitieux rend un résultat plus impressionnant et ment sur sa portée. Un « détecteur de boucles » qui compterait des répétitions ferait croire à une causalité circulaire démontrée. J'ai préféré me priver de ces noms flatteurs, et le lecteur doit y voir une garantie : quand une métrique porte un nom, elle le mérite.

## 17.4 Les sept familles

**Diversité cognitive.** Elle mesure la dispersion des croyances et des objectifs : entropie des triplets de croyances observés, entropie normalisée, part des croyances hors de la valeur majoritaire, variance des confiances, entropie des catégories d'objectifs, convergence, couverture, diversité d'action, nombre de décisions, âge moyen des objectifs et diversité d'expression des traits.

**Propagation de l'information.** Volume de messages par entité et par tick, délai de couverture des émetteurs, décroissance théorique par saut, nombre maximal de sauts observés, concentration de l'émetteur dominant et couverture des émetteurs. Le délai mesuré porte sur l'émission, pas sur la réception, et le libellé le dit.

**Complexité sociale.** Confiance moyenne, variance de confiance, densité du réseau, coefficient de clustering moyen sur voisinage symétrisé, degré sortant moyen, nombre de communautés inférées par propagation d'étiquettes déterministe, et correspondance de taille des communautés.

**Convergence des objectifs.** Alignement global, entropie des objectifs, concordance de catégories et comptages par catégorie.

**Répétitions d'action.** Nombre de paires entité-action répétées dans la fenêtre, fréquence moyenne des répétitions, équilibre de la distribution des actions et répétitions amplifiées. L'avertissement est explicite : cette famille ne détecte pas de boucle causale, elle compte des répétitions.

**Durabilité des ressources.** Taux de remplissage, nombre de réserves critiques, couverture des réserves publiées, consommation par tick, temps de récupération moyen, nombre d'épisodes de récupération et nombre de crises non résolues. Une crise encore ouverte au dernier tick observé est une observation censurée, jamais un zéro rassurant.

**Dynamique des groupes.** Nombre de communautés inférées, taille moyenne, couverture de population, durée de vie moyenne déclarée, taux de formation et de dissolution normalisés, comptages bruts, part de succès déclarés sur les dissolutions qui le publient, et sorties de membres par dissolution.

Une remarque sur la distinction entre communautés inférées et groupes déclarés. Le moteur publie des groupes qu'il a constitués par cohésion ; l'observatoire peut inférer des communautés à partir du graphe de relations. Ces deux ensembles ne coïncident pas, et il serait faux de les additionner. Un groupe déclaré est une structure constatée par le moteur, une communauté inférée est une structure déduite par l'analyse. Le catalogue les sépare, et les métriques de l'un ne se mélangent jamais avec celles de l'autre.

## 17.5 L'entropie et sa normalisation

Deux familles reposent sur l'entropie de Shannon.

```text
H(P) = -Σ p_i log2(p_i)     pour tout p_i > 0
```

Deux conventions coexistent et ne se mélangent jamais : les entropies brutes, exprimées en bits, qui croissent avec le nombre de catégories ; et les entropies normalisées, exprimées en fractions, ramenées à leur maximum atteignable. Seules les versions normalisées entrent dans le score composite.

| Forme | Expression | Unité | Usage |
| :-- | :-- | :-- | :-- |
| Entropie brute | `-Σ p_i log2 p_i` | bits | lecture directe d'une dispersion |
| Entropie normalisée | `H / log2 k` | fraction | entrée du score composite |

La normalisation répond à un piège précis. Une entropie brute dépend du nombre de catégories : une même dispersion sur dix valeurs donne une entropie plus grande que sur deux. Additionner des entropies brutes favoriserait donc mécaniquement les situations à nombreuses catégories, ce qui n'est pas ce que je veux mesurer. La normalisation ramène chaque entropie à la fraction de son maximum, ce qui la rend comparable d'une famille à l'autre.

## 17.6 Le score composite

Le score combine six composantes normalisées, avec des poids qui somment à un.

```text
EmergenceScore = Σ w_i × c_i     (c_i dans [0, 1], somme des w_i = 1)
```

| Composante | Poids |
| :-- | --: |
| Diversité des croyances normalisée | 0,15 |
| Diversité des objectifs normalisée | 0,15 |
| Délai de couverture des émetteurs, normalisé | 0,10 |
| Coefficient de clustering | 0,15 |
| Part moyenne des répétitions d'action | 0,20 |
| Couverture de communauté | 0,25 |

Ces poids sont vérifiés à la source (`docs/echos/EMERGENCE_INDICATORS.md`, et l'inventaire des métriques), et deux qualités les rendent lisibles. Ils somment à un, donc le score est borné. Ils sont déclarés comme hérités et non calibrés : aucune campagne d'analyse de sensibilité ne les a validés. Et ils sont publiés comme un jeu de paramètres, non codés en dur dans la formule, afin qu'une étude puisse les discuter sans modifier le calcul en cachette.

Chaque terme est publié comme contribution distincte, et la somme des contributions égale exactement le score. C'est un invariant testé : n'importe quelle interface peut décomposer le score sans le recalculer.

Un avertissement accompagne toujours ce score : c'est une heuristique d'observation, de statut exploratoire, jamais une preuve scientifique d'émergence. Le texte de l'avertissement est un invariant publié tel quel.

Le choix de publier les poids mérite une justification, car il touche à l'honnêteté du score. Un score à poids cachés serait un oracle : je l'accepterais sans savoir ce qu'il privilégie. Ici, je peux constater que la couverture de communauté pèse le plus, suivie des répétitions d'action, puis de trois composantes à poids égal et du délai en dernier. Ce n'est pas une vérité, c'est un choix, et il est affiché comme un choix.

## 17.7 La complexité du système

Un second indicateur composite, la complexité du système, est la moyenne de trois grandeurs normalisées : la diversité normalisée des croyances, celle des objectifs, et une fonction normalisée du délai de couverture. C'est une formule bornée dans l'intervalle unité. L'avertissement est net : ce n'est pas une approximation de la complexité de Kolmogorov. C'est une moyenne de dispersions normalisées, à statut exploratoire.

Cet avertissement vaut d'être souligné, car il prévient une confusion classique. Le mot complexité évoque, pour un informaticien, la complexité algorithmique ou celle de Kolmogorov, des notions précises et profondes. L'indicateur n'a rien à voir : c'est une moyenne de trois dispersions, sans lien avec la longueur minimale d'un programme qui engendrerait le monde.

## 17.8 L'indice de viabilité dynamique : une spécification, pas une capacité

Le plan de cette édition prévoyait de fusionner dans ce chapitre un indice de viabilité dynamique. La vérification du dépôt oblige à une précision, et je préfère la précision au plan.

Cet indice existe comme spécification mathématique, et il n'existe pas comme moteur. Le document qui le décrit porte le statut de brouillon, avec la mention explicite qu'aucun moteur correspondant n'existe dans le code, et que l'interface de viabilité publie des séries sources et une calibration après coup, pas cet indice (`docs/echos/DYNAMIC_VIABILITY_INDEX.md`, statut du document).

Sa définition est différente de celle du score : une moyenne géométrique de composantes de viabilité, avec un noyau géométrique, une couverture et des régimes. Il ne consomme pas le score composite, et les deux lisent des séries distinctes. Le score composite reste le seul composite implémenté et publié tant que l'indice n'est ni implémenté ni calibré.

Écrire cela dans un chapitre intitulé « les métriques et l'indice d'émergence » a un coût : le lecteur qui attendait un second indice reçoit un document de spécification et une phrase de statut. Je préfère ce coût à une description d'une capacité qui n'existe pas. Un indice décrit et un indice calculé ne sont pas la même chose, et le livre doit dire lequel il présente.

## 17.9 Les phénomènes signalés

L'observatoire signale quelques phénomènes dont la condition est satisfaite, avec la trace des signaux déclencheurs, valeur observée et seuil.

| Phénomène | Condition |
| :-- | :-- |
| Franchissement de seuil de communautés | plus de deux communautés |
| Répétitions d'action soutenues | plus de cinq paires répétées |
| Convergence forte des objectifs | convergence supérieure à 0,7 |
| Concentration des émetteurs | part de l'émetteur dominant supérieure à 0,3 |
| Dynamique organisationnelle | plus de cinq communautés et sorties par dissolution supérieures à un |

Deux précautions les encadrent. Les libellés décrivent ce qui est réellement observé : un comptage, pas une formation ; des répétitions, pas une boucle causale. Et les seuils sont hérités, non calibrés : une absence de détection n'est pas l'absence du phénomène, et l'interface doit l'écrire à côté d'une liste vide.

## 17.10 La provenance, règle la plus importante

Plusieurs métriques dépendent d'une fenêtre que le tick courant ne porte pas, et renvoient alors une valeur de repli neutre. Cette valeur est la bonne réponse du moteur, mais elle n'est pas une observation. La confondre avec une mesure réelle est exactement ce qui a laissé passer plusieurs métriques à zéro sur des runs réels.

Un indicateur de provenance distingue les cas, pour chaque couple moteur-métrique et à chaque tick.

| Provenance | Signification | Lecture correcte |
| :-- | :-- | :-- |
| vrai | la métrique a été calculée | valeur observée |
| faux | repli neutre, faute de fenêtre | non mesuré |
| absence | tick sans observation, distinct du faux | pas observé à ce tick |

La règle de consommation est sans ambiguïté : un faux ne s'affiche jamais comme un zéro, et une absence ne se lit pas comme un zéro non plus. Cette distinction s'accompagne d'une obligation de publication de la fenêtre réellement couverte : les ticks manquants sont listés, le sous-échantillonnage est annoncé, la cadence des contextes détaillés est publiée, et le niveau de fidélité de conservation est écrit dès le début du run.

L'importance de cette règle ne peut pas être surestimée. La faute la plus grave qu'un observatoire puisse commettre n'est pas de se tromper, mais de présenter une absence de mesure comme une mesure nulle. Une courbe plate à zéro suggère un monde où rien ne se passe ; si elle est due à un instrument qui n'a pas mesuré, elle fabrique une conclusion fausse. J'ai payé cette leçon : plusieurs métriques restaient à zéro non parce que le monde était vide, mais parce que l'instrument n'avait rien vu. Depuis, la provenance est publiée point par point.

## 17.11 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré comment l'observatoire pose la question, famille par famille : les croyances se dispersent-elles, l'information circule-t-elle, le social se complexifie-t-il, les objectifs convergent-ils, les actions se répètent-elles, les ressources tiennent-elles, les groupes vivent-ils et meurent-ils. Il a montré aussi la limite qui protège l'instrument : un chiffre n'est jamais une preuve, et un zéro n'est jamais un fait tant que sa provenance n'est pas établie.

C'est ce qui distingue une mesure d'un argument. Un score composite calculé, décomposé et publié avec ses poids et son avertissement reste une mesure ; le même nombre présenté seul deviendrait un argument, et l'argument serait faux, puisque les poids ne sont pas calibrés.

## 17.12 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que soixante et une fiches soient calculables sur un run donné. Un catalogue décrit ce qui peut être demandé.
- Il ne valide pas les poids du score : ils sont hérités, non calibrés, et aucune analyse de sensibilité n'est citée.
- Il ne présente pas l'indice de viabilité dynamique comme une capacité : c'est une spécification non implémentée.
- Il ne donne aucune valeur de score sur un run réel. Une valeur de référence existe dans un test, et je ne la cite pas comme un résultat de monde.
- Il ne dit rien des métriques qui n'existent pas : un phénomène rare sans métrique reste invisible, et c'est une limite déclarée.
