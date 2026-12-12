# Chapitre 10. Ce qui fait qu'un agent n'est pas un autre

Si toutes les entités décidaient avec les mêmes chiffres, le monde produirait une seule trajectoire, répétée mille fois. La diversité d'un monde ne vient pas seulement de ce que ses habitants perçoivent ou savent : elle vient de ce qu'ils sont. Ce chapitre décrit les huit traits de personnalité, la façon dont ils modulent les décisions, et la façon dont ils se transmettent. Il revient aussi sur les six besoins, décrits au chapitre 9, parce que c'est par eux qu'un trait trouve quelque chose à moduler.

Deux jumeaux élevés dans la même maison, avec les mêmes repas et les mêmes voisins : s'ils finissaient par mener des vies identiques, le décor déciderait à leur place. S'ils divergent, il y a en eux une différence qui n'était pas dans le décor. Les traits jouent ce rôle ici : ce sont les quelques nombres qui font qu'une entité n'est pas interchangeable, et donc que les comportements observés ne peuvent pas être attribués au seul environnement. Sans eux, la question se réduirait à « qu'est-ce que le décor impose ? ». Avec eux, elle devient « qu'est-ce que des individus différents, placés dans le même monde, finissent par produire ensemble ? ».

## 10.1 Huit nombres, une identité

Une entité porte huit traits, chacun étant un nombre réel, fixe pour sa vie sauf héritage à la naissance (annexe I).

| Trait | Rôle dans le système |
| :-- | :-- |
| Bravoure | tempère la fuite : une entité brave fuit moins volontiers |
| Curiosité | favorise l'exploration |
| Sociabilité | favorise les actions sociales |
| Avidité | favorise la collecte et le stock |
| Pessimisme | déclaré et hérité, lu par aucune formule |
| Agressivité | détermine les dégâts d'une attaque |
| Force | déclaré et hérité, pas encore lu par la décision |
| Vitesse | longueur du pas de déplacement |

Cette liste est plus courte que les inventaires de la psychologie, et c'est volontaire. Une loi fondamentale doit tenir sur une ligne, et un trait que ne lit aucune formule n'est pas encore une loi : c'est un emplacement réservé. Le tableau le dit en clair, et cette franchise est un engagement de méthode : je ne présente pas comme actif ce qui n'est que prévu.

Chaque trait appartient à un intervalle borné, avec une valeur neutre au centre. La borne basse empêche un trait de devenir un multiplicateur négatif, qui inverserait le sens d'une action ; la borne haute limite le levier d'un seul trait, ce qui évite qu'une entité extrême écrase la population. Le neutre place la moyenne de la configuration là où aucune correction n'est appliquée, et rend lisible tout écart. Une valeur hors bornes, non finie ou absente, est une erreur de configuration : l'entité n'est pas créée. Le moteur ne corrige pas une valeur fausse en silence. Cette sévérité est volontaire : une valeur corrigée sans le dire produirait une population qui ne correspond pas à sa configuration, et des traces qu'il serait impossible de relier à leurs réglages.

Les traits sont tirés individuellement autour de ce neutre. Il n'y a donc pas de classes rigides : les types sont des paramétrages, avec des plages de traits, des taux de besoins et des capacités, mais deux entités d'un même type restent singulières.

Un trait ne dépend ni du tick, ni de l'état de l'entité, ni de ce qu'elle a vécu : il est fixé à la naissance et ne bouge plus, sauf par l'héritage. Cette fixité autorise une comparaison dans le temps. Sur une longue séquence, les besoins montent et redescendent, les croyances se révisent, la mémoire s'efface, et le seul terme du calcul qui ne change pas est la personnalité. Une conduite qui persiste alors que tout le reste a bougé a donc peu de causes possibles : un changement du monde, ou ce terme fixe. Sans cette fixité, une trace ne pourrait rien attribuer, parce que deux causes mouvantes produiraient le même effet.

Le neutre central porte deux choses à la fois, et c'est ce qui le rend utile. Il est un point de comparaison : un trait à sa valeur neutre ne modifie rien, un trait au-dessus favorise la conduite visée, un trait en dessous la freine, si bien qu'un lecteur de trace peut dire, sans calcul, de quel côté penche une entité. Il est aussi une échelle commune : deux entités tirées dans le même intervalle se comparent trait par trait, alors que des échelles propres à chaque individu ne se compareraient pas. Le neutre n'est donc pas un ornement d'initialisation, c'est ce qui rend la personnalité lisible dans une trace. Cette convention vient de la psychologie, où un score se lit par rapport à une moyenne de référence plutôt que comme une quantité absolue ; je la reprends sans prétendre mesurer une personnalité réelle, parce que j'ai seulement besoin d'une échelle comparable d'une entité à l'autre.

Ce tirage porte plus loin qu'il n'en a l'air. Deux agents placés dans une situation identique, mêmes besoins, mêmes croyances, même environnement, peuvent faire des choix différents, parce que leur personnalité module le score. La diversité comportementale n'est donc pas un phénomène émergent à expliquer : elle est semée au départ. Ce qui n'est pas semé, ce sont ses conséquences collectives, et c'est là que la question directrice reprend ses droits.

## 10.2 Deux traits qui ne décident rien

Deux traits, le pessimisme et la force, sont déclarés, transmis à la naissance et lus par aucune formule de décision. Le pessimisme n'est lu nulle part dans le moteur : il n'existe qu'à titre de valeur par défaut dans la configuration des agents. La force est lue dans le jeu de traits et recopiée dans les facteurs d'utilité, mais aucune formule ne lit cette propriété : le modulateur de personnalité ne consulte que l'avidité, la curiosité, la sociabilité et la bravoure. Leur seul effet est donc indirect : ils pèsent dans la moyenne des traits, donc dans la mesure de diversité.

Cette asymétrie a une conséquence pour la lecture des mesures, et je préfère l'écrire ici que la laisser découvrir. Une mesure de diversité établie sur la moyenne des traits compte des traits que la décision n'utilise pas. Deux populations peuvent donc afficher la même dispersion et décider avec les mêmes leviers : l'une disperse ce qui compte, l'autre disperse aussi ce qui ne compte pas encore. Le chiffre ne distingue pas les deux cas, et il ne le prétend pas. Une dispersion de traits est une dispersion d'expression, non une dispersion d'effet ; le jour où le pessimisme et la force entreront dans une formule, la même mesure changera de sens sans changer de calcul.

Un lecteur qui veut interpréter cette dispersion doit donc poser une question simple : quelle part de ce qui varie ici entre dans une décision ? Tant que la réponse est partielle, la mesure décrit un potentiel de différence, pas une différence agissante.

Il serait tentant de les présenter comme des mécanismes, par exemple « la force résiste aux coups » ou « le pessimisme majore le risque perçu ». Ce serait faux. Un trait sans formule n'influence rien, et le décrire comme actif serait exactement le genre d'affirmation que la charte de ce texte interdit. Ces deux emplacements existent pour que l'héritage et les fichiers de configuration soient complets, et pour qu'une version ultérieure puisse les brancher sans changer le format. En attendant, je les nomme comme réservés.

Ce détail est aussi un test de lecture pour le reste du texte. Un mécanisme décrit ici doit nommer où il agit, sinon il n'agit pas.

## 10.3 Le modulateur de personnalité

Un trait n'agit jamais seul ni directement : il entre dans le calcul d'utilité par un facteur multiplicatif appliqué au score de l'action. Pour chaque famille d'action, un trait sert de levier.

```text
modulateur = 0,5 + trait          pour une action favorisée
modulateur = 0,5 + (2 − trait)    pour une action contrariée, comme la fuite
modulateur = 1,0                  pour une action sans trait associé
```

Le modulateur est plancheré, pour qu'un trait extrême ne supprime jamais une action : une branche de comportement fermée serait un script, non une préférence. Il multiplie la partie délibérative du score, celle qui combine bénéfice, coût, risque et confiance. Il ne peut donc pas, à lui seul, déclencher une action contre une urgence, puisque l'urgence est ajoutée après le produit.

Ce point de conception a une conséquence lisible. Le modulateur est publié dans le score de chaque action : dans une trace de décision, je peux dire quelle part du score vient de la personnalité et quelle part vient du besoin. Une préférence tacite serait invisible ; un facteur publié est contestable.

Les actions favorisées par l'avidité sont celles qui touchent aux ressources : chercher, manger, boire, prendre. La curiosité favorise l'exploration, la sociabilité favorise les actions sociales. La fuite est contrariée par la bravoure. Les autres actions gardent un modulateur neutre.

Un exemple rend le mécanisme lisible. Deux entités affamées, avec la même faim, la même croyance et la même distance à la source : celle dont l'avidité est haute verra la recherche de nourriture monter dans son classement, celle dont l'avidité est basse verra le repos ou l'exploration moins écrasés. La différence ne vient ni du monde, ni du besoin, mais d'un nombre fixé à la naissance. C'est exactement le genre d'écart que la question demande de pouvoir attribuer : une conduite singulière, rattachée à une cause locale, et rejouable.

Il faut noter ce que le modulateur ne fait pas. Il ne crée pas de préférence exotique, ne renverse pas un ordre établi par une urgence, et n'agit jamais sur les besoins eux-mêmes. Il déplace des scores dans une famille d'actions, à l'intérieur d'un calcul dont les autres termes restent inchangés. Cette retenue est ce qui rend la personnalité lisible dans une trace : une part du score se nomme, et le reste s'explique par le besoin.

## 10.4 Ce que la vitesse change

La vitesse n'agit pas sur le choix, mais sur l'exécution : le pas de déplacement d'un tick dépend du trait, ce qui donne à une entité rapide un rayon d'action plus grand et un taux de rencontre plus élevé.

La distinction est importante et souvent confondue dans les commentaires de simulation. Un trait peut rendre une action plus désirable, comme la bravoure, ou plus efficace, comme la vitesse. Dans le premier cas, il change la décision ; dans le second, il change le monde que la décision produit. Confondre les deux conduit à attribuer à la personnalité des effets qui viennent d'un avantage mécanique.

La conséquence se voit dans une trace. La vitesse n'y apparaît pas comme un terme du score : elle n'entre dans aucune utilité, et une entité rapide ne désire pas plus se déplacer qu'une autre. Ce qui change pour elle, c'est le monde qu'elle traverse, donc le nombre de rencontres qu'elle peut faire et de sources qu'elle peut atteindre avant de manquer d'énergie. Un lecteur qui chercherait la vitesse dans la colonne des préférences ne la trouverait pas, et il aurait raison : elle agit ailleurs.

## 10.5 L'héritage

Les entités se reproduisent, et leurs traits se transmettent. La fusion n'est pas une moyenne naïve : elle combine une dominance et une mutation.

La moyenne pure diluerait les traits extrêmes à chaque génération et ramènerait toute population vers le neutre en quelques générations, effaçant ce que les traits servaient à produire. La dominance déplace donc le mélange vers le parent dont le trait s'écarte le plus du neutre, et non vers le plus grand : un trait bas est aussi exprimant qu'un trait haut. La mutation, quand elle est activée, ajoute une perturbation bornée, tirée d'un générateur stable indexé par trait et par graine : les mêmes parents, à la même graine, produisent le même enfant.

Dans l'état décrit, la dominance et la mutation sont nulles par défaut. L'enfant est donc exactement la moyenne de ses parents, et la population converge doucement vers le neutre. C'est un fait de configuration, pas une propriété du modèle : les paramètres existent, et les activer demanderait une campagne dédiée, parce que cela change la trajectoire.

L'héritage porte aussi une part de savoir : les souvenirs et les croyances des parents peuvent être transmis, filtrés par un seuil de saillance. C'est ce qui distingue un patrimoine génétique d'un patrimoine culturel, et le chapitre 27 rappelle que la transmission culturelle n'est pas encore cognitive dans l'état décrit.

## 10.6 Ce que la diversité donne à observer

Le projet mesure une diversité d'expression des traits : si la population converge vers le neutre, la mesure baisse, et cette uniformisation se date. Un monde qui perd sa diversité de tempéraments perd une partie de sa capacité à produire de l'inattendu.

La dérive est prévisible, et c'est ce qui la rend lisible. Dans l'état décrit, la dominance et la mutation sont nulles : l'enfant est la moyenne de ses parents, et la dispersion se resserre à chaque génération, ce qui ramène la population vers le neutre. Une baisse de la mesure de diversité n'est donc pas un constat sur les comportements : c'est la conséquence arithmétique d'un réglage d'héritage, et la confondre avec un appauvrissement du monde serait une erreur de lecture. La mesure ne vaut que comparée à ce que la configuration promet.

La conséquence pour la comparaison est directe. Quand la dispersion est faible, deux entités se ressemblent, et une différence de trajectoire entre deux runs s'explique plus probablement par le monde que par les individus. Quand elle est forte, la même différence peut venir des tempéraments, et il faut alors ouvrir les traces avant de conclure. La mesure de diversité ne tranche pas cette question : elle dit seulement laquelle des deux lectures est la plus plausible, et c'est déjà beaucoup pour un indicateur qui ne calcule rien d'autre qu'une dispersion.

Cette métrique a une valeur de diagnostic plus que de résultat. Elle ne dit pas que le monde est intéressant ; elle dit que les individus qui le peuplent ne sont plus interchangeables. Une population uniforme produira des trajectoires proches, quelle que soit la richesse des règles. C'est pourquoi le tirage individuel des traits n'est pas un ornement d'initialisation : c'est la condition pour que deux agents placés devant la même source d'eau ne fassent pas la même chose.

D'où vient qu'une entité ne soit pas interchangeable avec sa voisine ? De huit nombres fixés à la naissance, lus par quelques formules, et transmis. Rien n'est tiré au sort pendant la vie, rien ne dépend de l'humeur du moment, et c'est pourquoi deux entités placées devant la même source peuvent faire deux choses différentes sans que le hasard soit invoqué. La personnalité est un terme fixe dans un calcul mouvant, et c'est ce qui la rend attribuable.

La réserve tient en une liste courte. Huit traits sont un choix minimal, dont rien n'établit qu'il soit le bon. Deux d'entre eux ne sont lus par aucune formule et ne pèsent que dans une moyenne. Leurs valeurs par défaut ne sont pas calibrées, et l'héritage n'a pas été observé sur des générations longues. Ce que ce chapitre défend est donc la forme du mécanisme, pas son réglage.
