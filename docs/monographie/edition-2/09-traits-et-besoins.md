# Chapitre 9. Ce qui fait qu'un agent n'est pas un autre

Si toutes les entités décidaient avec les mêmes chiffres, le monde produirait une seule trajectoire, répétée mille fois. La diversité d'un monde ne vient pas seulement de ce que ses habitants perçoivent ou savent : elle vient de ce qu'ils sont. Ce chapitre décrit les huit traits de personnalité, la façon dont ils modulent les décisions, et la façon dont ils se transmettent. Il décrit aussi les six besoins, parce que c'est par eux qu'un trait trouve quelque chose à moduler.

**Pourquoi ce chapitre compte pour la question directrice.** Deux jumeaux élevés dans la même maison, avec les mêmes repas et les mêmes voisins : s'ils finissaient par mener des vies identiques, le décor déciderait à leur place. S'ils divergent, il y a en eux une différence qui n'était pas dans le décor. Les traits jouent ce rôle ici : ce sont les quelques nombres qui font qu'une entité n'est pas interchangeable, et donc que les comportements observés ne peuvent pas être attribués au seul environnement. Sans eux, la question se réduirait à « qu'est-ce que le décor impose ? ». Avec eux, elle devient « qu'est-ce que des individus différents, placés dans le même monde, finissent par produire ensemble ? ».

## 9.1 Huit nombres, une identité

Une entité porte huit traits, chacun étant un nombre réel, fixe pour sa vie sauf héritage à la naissance (source : `docs/syne/DATA_MODEL.md`, § 3.2).

| Trait | Rôle dans le système |
| :-- | :-- |
| Bravoure | tempère la fuite : une entité brave fuit moins volontiers |
| Curiosité | favorise l'exploration |
| Sociabilité | favorise les actions sociales |
| Avidité | favorise la collecte et le stock |
| Pessimisme | déclaré et hérité, lu par aucune formule |
| Agressivité | détermine les dégâts d'une attaque |
| Force | déclaré et hérité, pas encore lu par la décision |
| Vitesse | longueur du pas de déplacement |

Cette liste est plus courte que les inventaires de la psychologie, et c'est volontaire. Une loi fondamentale doit tenir sur une ligne, et un trait que ne lit aucune formule n'est pas encore une loi : c'est un emplacement réservé. Le tableau le dit en clair, et cette franchise est un engagement de méthode : je ne présente pas comme actif ce qui n'est que prévu.

Chaque trait appartient à un intervalle borné, avec une valeur neutre au centre. La borne basse empêche un trait de devenir un multiplicateur négatif, qui inverserait le sens d'une action ; la borne haute limite le levier d'un seul trait, ce qui évite qu'une entité extrême écrase la population. Le neutre place la moyenne de la configuration là où aucune correction n'est appliquée, et rend lisible tout écart. Une valeur hors bornes, non finie ou absente, est une erreur de configuration : l'entité n'est pas créée. Le moteur ne corrige pas une valeur fausse en silence.

Les traits sont tirés individuellement autour de ce neutre. Il n'y a donc pas de classes rigides : les types sont des paramétrages, avec des plages de traits, des taux de besoins et des capacités, mais deux entités d'un même type restent singulières.

Le choix de l'intervalle mérite un mot, parce qu'il n'est pas neutre. Un trait est toujours positif et borné : une borne basse empêche un multiplicateur négatif, qui inverserait le sens d'une action, et une borne haute limite le levier d'un seul trait, ce qui évite qu'une entité extrême écrase la population. Une valeur hors bornes, non finie ou absente n'est pas corrigée en silence : elle fait échouer la création de l'entité. Cette sévérité est volontaire, parce qu'une valeur corrigée sans le dire produirait une population qui ne correspond pas à sa configuration, et donc des traces qu'il serait impossible de relier à leurs réglages.

Le neutre central a un autre mérite, plus discret : il rend les écarts lisibles. Un trait à sa valeur neutre ne modifie rien. Un trait au-dessus favorise la conduite visée, un trait en dessous la freine. Cette convention vient de la psychologie, où un score se lit par rapport à une moyenne de référence plutôt que comme une quantité absolue ; je la reprends sans prétendre mesurer une personnalité réelle, parce que j'ai seulement besoin d'une échelle comparable d'une entité à l'autre.

Ce tirage porte plus loin qu'il n'en a l'air. Deux agents placés dans une situation identique, mêmes besoins, mêmes croyances, même environnement, peuvent faire des choix différents, parce que leur personnalité module le score. La diversité comportementale n'est donc pas un phénomène émergent à expliquer : elle est semée au départ. Ce qui n'est pas semé, ce sont ses conséquences collectives, et c'est là que la question directrice reprend ses droits.

## 9.2 Deux traits qui ne décident rien

Deux traits, le pessimisme et la force, sont déclarés, transmis à la naissance et lus par aucune formule de décision. Le pessimisme n'est lu nulle part dans le moteur : il n'existe qu'à titre de valeur par défaut dans la configuration des agents (`syne/Simulation.Core/Configuration/AgentSettings.cs`, ligne 19). La force est lue dans le jeu de traits et recopiée dans les facteurs d'utilité (`syne/Simulation.Core/Cognition/UtilityEvaluator.cs`, lignes 26 et 41), mais aucune formule ne lit cette propriété : le modulateur de personnalité ne consulte que l'avidité, la curiosité, la sociabilité et la bravoure (`UtilityEvaluator.cs`, lignes 224 à 241). Leur seul effet est donc indirect : ils pèsent dans la moyenne des traits, donc dans la mesure de diversité.

Il serait tentant de les présenter comme des mécanismes, par exemple « la force résiste aux coups » ou « le pessimisme majore le risque perçu ». Ce serait faux. Un trait sans formule n'influence rien, et le décrire comme actif serait exactement le genre d'affirmation que la charte de ce texte interdit. Ces deux emplacements existent pour que l'héritage et les fichiers de configuration soient complets, et pour qu'une version ultérieure puisse les brancher sans changer le format. En attendant, je les nomme comme réservés.

Ce détail est aussi un test de lecture pour le reste du texte. Un mécanisme décrit ici doit nommer où il agit, sinon il n'agit pas.

## 9.3 Le modulateur de personnalité

Un trait n'agit jamais seul ni directement : il entre dans le calcul d'utilité par un facteur multiplicatif appliqué au score de l'action. Pour chaque famille d'action, un trait sert de levier.

```text
modulateur = 0,5 + trait          pour une action favorisée
modulateur = 0,5 + (2 − trait)    pour une action contrariée, comme la fuite
modulateur = 1,0                  pour une action sans trait associé
```

Le modulateur est plancheré, pour qu'un trait extrême ne supprime jamais une action : une branche de comportement fermée serait un script, non une préférence. Il multiplie la partie délibérative du score, celle qui combine bénéfice, coût, risque et confiance. Il ne peut donc pas, à lui seul, déclencher une action contre une urgence, puisque l'urgence est ajoutée après le produit.

Ce point de conception a une conséquence lisible. Le modulateur est publié dans le score de chaque action : dans une trace de décision, je peux dire quelle part du score vient de la personnalité et quelle part vient du besoin. Une préférence tacite serait invisible ; un facteur publié est contestable.

Les actions favorisées par l'avidité sont celles qui touchent aux ressources : chercher, manger, boire, prendre. La curiosité favorise l'exploration, la sociabilité favorise les actions sociales. La fuite est contrariée par la bravoure. Les autres actions gardent un modulateur neutre.

Un exemple rend le mécanisme lisible. Deux entités affamées, avec la même faim, la même croyance et la même distance à la source : celle dont l'avidité est haute verra la recherche de nourriture monter dans son classement, celle dont l'avidité est basse verra le repos ou l'exploration moins écrasés. La différence ne vient ni du monde, ni du besoin, mais d'un nombre fixé à la naissance. C'est exactement le genre d'écart que la question demande de pouvoir attribuer : une conduite singulière, rattachée à une cause locale, et rejouable.

Il faut noter ce que le modulateur ne fait pas. Il ne crée pas de préférence exotique, ne renverse pas un ordre établi par une urgence, et n'agit jamais sur les besoins eux-mêmes. Il déplace des scores dans une famille d'actions, à l'intérieur d'un calcul dont les autres termes restent inchangés. Cette retenue est ce qui rend la personnalité lisible dans une trace : une part du score se nomme, et le reste s'explique par le besoin.

## 9.4 Ce que la vitesse change

La vitesse n'agit pas sur le choix, mais sur l'exécution : le pas de déplacement d'un tick dépend du trait, ce qui donne à une entité rapide un rayon d'action plus grand et un taux de rencontre plus élevé.

La distinction est importante et souvent confondue dans les commentaires de simulation. Un trait peut rendre une action plus désirable, comme la bravoure, ou plus efficace, comme la vitesse. Dans le premier cas, il change la décision ; dans le second, il change le monde que la décision produit. Confondre les deux conduit à attribuer à la personnalité des effets qui viennent d'un avantage mécanique.

La conséquence se voit dans une trace. La vitesse n'y apparaît pas comme un terme du score : elle n'entre dans aucune utilité, et une entité rapide ne désire pas plus se déplacer qu'une autre. Ce qui change pour elle, c'est le monde qu'elle traverse, donc le nombre de rencontres qu'elle peut faire et de sources qu'elle peut atteindre avant de manquer d'énergie. Un lecteur qui chercherait la vitesse dans la colonne des préférences ne la trouverait pas, et il aurait raison : elle agit ailleurs.

## 9.5 L'héritage

Les entités se reproduisent, et leurs traits se transmettent. La fusion n'est pas une moyenne naïve : elle combine une dominance et une mutation.

La moyenne pure diluerait les traits extrêmes à chaque génération et ramènerait toute population vers le neutre en quelques générations, effaçant ce que les traits servaient à produire. La dominance déplace donc le mélange vers le parent dont le trait s'écarte le plus du neutre, et non vers le plus grand : un trait bas est aussi exprimant qu'un trait haut. La mutation, quand elle est activée, ajoute une perturbation bornée, tirée d'un générateur stable indexé par trait et par graine : les mêmes parents, à la même graine, produisent le même enfant.

Dans l'état décrit, la dominance et la mutation sont nulles par défaut. L'enfant est donc exactement la moyenne de ses parents, et la population converge doucement vers le neutre. C'est un fait de configuration, pas une propriété du modèle : les paramètres existent, et les activer demanderait une campagne dédiée, parce que cela change la trajectoire.

L'héritage porte aussi une part de savoir : les souvenirs et les croyances des parents peuvent être transmis, filtrés par un seuil de saillance. C'est ce qui distingue un patrimoine génétique d'un patrimoine culturel, et le chapitre 27 rappelle que la transmission culturelle n'est pas encore cognitive dans l'état décrit.

## 9.6 Les six besoins, et le piège de l'exutoire manquant

Six besoins montent à leurs rythmes : faim, soif, fatigue, sécurité, social, curiosité (source : `docs/syne/COGNITIVE_ARCHITECTURE.md`). Chacun a une action dédiée, et la manière dont le besoin redescend n'est pas la même pour tous.

| Besoin | Action générée | Quand le besoin baisse |
| :-- | :-- | :-- |
| Faim | chercher de la nourriture, puis manger | au contact de la source |
| Soif | chercher de l'eau, puis boire | au contact de la source |
| Fatigue | se reposer | pendant le repos |
| Sécurité | fuir | à l'arrivée à une cible crue |
| Social | socialiser | à l'arrivée à une cible crue |
| Curiosité | explorer | à l'arrivée à une cible crue |

Les rythmes et les seuils de ces besoins vivent dans la configuration du composant : la faim monte plus vite que la curiosité, et chaque besoin a son seuil de déclenchement. Je ne recopie pas ces valeurs ici. Elles ont été calibrées, elles ont bougé, et une valeur recopiée sans sa version serait fausse dès le lot suivant. Ce que la structure du chapitre défend, c'est la forme du mécanisme, pas le réglage du moment.

L'asymétrie entre les deux familles est structurante. La faim et la soif se comblent au contact de la ressource, ce qui oblige l'agent à y être. La sécurité, le social et la curiosité ne se comblent qu'à l'arrivée : un déplacement inachevé ne satisfait rien. Cette différence crée une tension durable entre le manque et sa satisfaction différée, et c'est elle qui pousse les entités à sortir, à fuir et à se retrouver.

L'histoire de la calibration du besoin social mérite d'être racontée, parce qu'elle illustre une erreur de méthode que je veux éviter dans tout le texte. Ce besoin n'avait d'abord aucun exutoire : rien ne le faisait redescendre. À son rythme initial, il franchissait son seuil et déclenchait la socialisation en permanence, jusqu'à occuper la quasi-totalité des décisions en fin de monde, et le déplacement payé sans gain compensé tuait lentement la population. Le premier réglage a ralenti la dérive, ce qui ne traitait que le symptôme : le besoin ne pouvait de toute façon jamais être comblé. Le second réglage a traité la cause, en apaisant le besoin à l'arrivée. Dès lors, la dérive ralentie n'était plus nécessaire à la survie, et le rythme a pu reprendre une valeur de cycle.

La leçon vaut au-delà de ce besoin. Quand un besoin tyrannique tue le monde, la première question n'est pas « comment le ralentir ? » mais « lui manque-t-il un exutoire ? ». Ralentir un besoin sans issue déplace le problème ; lui donner une issue le résout.

## 9.7 Ce que la diversité donne à observer

Le projet mesure une diversité d'expression des traits : si la population converge vers le neutre, la mesure baisse, et cette uniformisation se date. Un monde qui perd sa diversité de tempéraments perd une partie de sa capacité à produire de l'inattendu.

Cette métrique a une valeur de diagnostic plus que de résultat. Elle ne dit pas que le monde est intéressant ; elle dit que les individus qui le peuplent ne sont plus interchangeables. Une population uniforme produira des trajectoires proches, quelle que soit la richesse des règles. C'est pourquoi le tirage individuel des traits n'est pas un ornement d'initialisation : c'est la condition pour que deux agents placés devant la même source d'eau ne fassent pas la même chose.

## 9.8 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré comment le projet fabrique de l'irréductibilité individuelle avec huit nombres et quelques formules. Une même situation peut produire des choix différents, non parce que le hasard est intervenu, mais parce que deux entités n'ont pas les mêmes leviers. La question demande des comportements non explicitement programmés : les traits sont exactement cela. Personne n'a écrit « cette entité explorera le nord-est au tick quatre mille » ; j'ai écrit une préférence, et le monde a fait le reste.

## 9.9 Ce que ce chapitre ne permet pas encore de conclure

- Rien n'établit que huit traits suffisent, ni que cette liste soit la bonne. C'est un choix de modélisation minimal, révisable.
- Deux traits sont déclarés et transmis mais lus par aucune formule : le pessimisme n'est lu nulle part, la force est recopiée dans les facteurs sans qu'aucune formule ne consulte la propriété (`UtilityEvaluator.cs`, lignes 26, 41 et 224 à 241). Leur influence actuelle est indirecte, et je ne leur prête aucune autre vertu.
- Les valeurs par défaut des traits sont neutres et ne sont pas calibrées : aucune campagne n'a établi qu'une population neutre vaut mieux qu'une population dispersée.
- L'héritage n'a pas été observé sur des générations longues. La dérive de la variance des traits dans le temps reste à mesurer.
