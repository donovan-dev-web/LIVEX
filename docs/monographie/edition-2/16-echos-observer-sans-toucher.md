# Chapitre 16. ECHOS : observer sans toucher

Un monde qui décide sans être observé ne produit pas de connaissance. Un observatoire transforme l'exécution d'un monde en données compréhensibles, sans jamais écrire dans ce monde. Ce chapitre décrit sa place, son architecture, son ingestion, la manière dont il remonte une chaîne de causes, et la façon la plus importante dont il reste honnête : en signalant ses trous plutôt qu'en les recousant.

L'analogie la plus juste est celle du télescope. Un télescope n'agit pas sur l'étoile qu'il observe ; il collecte sa lumière, la concentre, et produit une image. Il a des aberrations, une résolution finie, des nuits où il ne voit rien. Un astronome honnête note les nuits manquées. ECHOS se veut de cette nature : un instrument qui regarde le monde de loin, sans le toucher, et qui documente ses propres limites.

**Pourquoi ce chapitre compte pour la question directrice.** Une mesure qui modifierait le phénomène rendrait toute réponse suspecte. L'observatoire doit donc être en aval du monde, jamais dedans. C'est cette position qui autorise à dire « voici ce que le monde a produit » sans craindre de l'avoir influencé. Et c'est elle qui rend la question directrice mesurable : sans observatoire séparé, l'auteur d'un monde ne pourrait que raconter ce qu'il croit avoir vu.

## 16.1 La place d'ECHOS

ECHOS se place entre le monde et la présentation. Il consomme un flux, calcule, stocke, puis publie une lecture. Trois relations le définissent.

Il **observe** le moteur par un flux temps réel, en lisant des instantanés et des événements. Il **contrôle** le moteur par une interface de commande, pour démarrer, suspendre, reprendre et réinitialiser. Il **publie** une interface de lecture, en lecture seule, consommée par l'outil de session.

Il ne modifie jamais la persistance de référence du moteur. Les données d'analyse sont séparées des données de simulation : d'un côté, l'état canonique du monde ; de l'autre, les agrégations, métriques et indices mesurés.

Cette séparation est ce qui garantit la non-ingérence. Le monde a sa propre sauvegarde, autoritaire ; l'analyse a la sienne, dérivée. Si l'analyse corrompait sa base, le monde resterait intact : il suffirait de réingérer. Inversement, si le monde était restauré à un état antérieur, l'analyse devrait être recalculée, mais elle ne pourrait pas remonter le temps du monde. Cette asymétrie est voulue : l'analyse est un point de vue, non une autorité.

## 16.2 L'architecture

Le composant décompose quatre responsabilités : l'analyse, c'est-à-dire les calculs ; l'application, c'est-à-dire l'interface de lecture et le contrôle ; le stockage, c'est-à-dire les données d'analyse ; l'ingestion, c'est-à-dire les clients de transport. La responsabilité d'interface a été retirée : aucune page n'est servie, aucune application de bureau n'est lancée par l'observatoire. La présentation appartient à l'outil de session.

Ce retrait est une décision assumée. Une interface web et un shell de bureau existaient en version de travail ; ils ont été supprimés parce qu'ils dupliquaient la présentation de l'outil de session et alourdissaient le projet. Il coûte une certaine autonomie : je ne peux plus ouvrir une page et voir des courbes. Il rapporte une clarté de rôle : l'observatoire ne montre rien, il publie. La répartition stricte évite le doublon que connaissent beaucoup de systèmes, où deux composants affichent les mêmes données avec des incohérences entre eux.

La pile repose sur Python : un service d'interface, des bibliothèques de calcul numérique et de manipulation tabulaire, une bibliothèque de graphes pour le réseau de relations, et un stockage qui combine une base relationnelle pour les agrégations et un format colonnaire pour les séries lourdes. Une divergence avec la spécification de conception est assumée et documentée : la conception initiale prévoyait un cadre applicatif lourd, et le prototype retient un cadre plus léger, mieux adapté à un service sans interface. Le projet n'a pas réécrit la spécification pour la faire coïncider avec le code, il a écrit l'écart.

## 16.3 L'ingestion

L'ingestion consomme le flux du monde tick après tick, par un client de transport, et les modèles d'ingestion valident les structures reçues avant de les accepter. Toutes les données ne sont pas stockées à chaque tick : l'ingestion résume à intervalle régulier et conserve toujours le dernier tick en détail.

Le sous-échantillonnage mérite une justification. Stocker chaque tick d'un run de plusieurs centaines de milliers de ticks produirait des volumes considérables pour un gain souvent nul, parce que les métriques varient lentement. Mais l'important n'est pas le choix, c'est sa publication : une courbe sous-échantillonnée doit dire qu'elle l'est, sans quoi le lecteur croirait à une résolution qu'elle n'a pas. La cadence de contexte et le facteur de sous-échantillonnage sont donc exposés par l'interface de lecture, et la part conservée en détail garantit que l'état final reste accessible.

Je n'écris pas les volumes exacts d'un tick résumé. Le document source de l'édition 1 donnait des ordres de grandeur, mesurés sur un état antérieur du contrat, et ces valeurs ont bougé avec l'allègement des émissions. Un volume recopié sans sa version serait faux dès la livraison suivante.

## 16.4 Signaler les trous plutôt que les recoudre

C'est ici que se joue l'honnêteté de l'instrument. Un trou survient lorsqu'un tick manque : reconnexion, interruption, enchaînement de runs. Deux attitudes sont possibles, recoudre silencieusement ou signaler. L'observatoire signale.

L'interface publie trois choses : la liste des ticks réellement observés, la liste des ticks manquants entre le premier et le dernier tick observé, et un indicateur de provenance aligné point par point. Un trou n'est jamais interpolé ni décalé : il est visible. Le rattrapage invisible est hors périmètre.

Cette règle a un coût visuel : les courbes présentent des lacunes là où une interpolation produirait une ligne continue et rassurante. J'assume cette laideur, parce qu'une ligne continue sur des données manquantes serait un mensonge. Une lacune est une information, non un défaut.

Une conséquence concrète est déjà survenue dans le projet, et elle vaut d'être racontée. Plusieurs métriques restaient à zéro sur des runs réels non pas parce que le monde était vide, mais parce que l'instrument n'avait rien mesuré. La distinction entre un zéro observé et une absence de mesure n'existait pas encore dans la lecture, et personne ne pouvait la voir. Depuis, la provenance est publiée point par point, et le chapitre 17 en fait une règle.

## 16.5 La reprise après une mort violente du flux

Un instrument qui perd son flux doit se rétablir. Après une mort violente de la connexion, le client se reconnecte rapidement et reprend l'ingestion. Ce comportement est prouvé par test, non promis. Les ticks manqués pendant l'interruption ne sont pas inventés : ils apparaissent comme lacunes.

La distinction entre une déconnexion voulue et une mort violente est importante. Une déconnexion normale n'appelle pas de reconnexion : le client s'arrête proprement. Une mort violente doit être détectée et compensée, sans quoi l'observatoire resterait aveugle alors que le monde continue de tourner.

Une seconde voie d'ingestion existe depuis le 4 novembre 2026 : l'observatoire peut valider et conserver le flux de lecture de PRISM V2. Cette voie ne rejoint pas encore le cycle de production des runs ni les moteurs analytiques ; les deux chemins restent distincts (`docs/monographie`, note de mise à jour du 4 novembre 2026 sur le chapitre d'architecture de l'observatoire). Cette distinction est essentielle, parce qu'un lecteur pourrait croire que toutes les métriques de ce livre portent sur le monde PRISM. Ce n'est pas le cas : les métriques décrites au chapitre 17 ont été construites sur le flux du moteur historique, et la voie PRISM est une capacité d'ingestion, pas encore une chaîne d'analyse complète.

## 16.6 Remonter une chaîne de causes

Une métrique dit qu'un phénomène existe. Elle ne dit pas pourquoi. L'analyse causale reconstruit une chaîne à partir des traces du moteur.

Tout part de la chaîne de traçabilité que le chapitre 11 a posée : action, intention, objectif, besoin, croyance, mémoire, perception. Le moteur produit, à chaque décision, une trace : les besoins, les croyances considérées, les scores par action, l'action choisie, les drapeaux de délibération et d'interruption. L'observatoire stocke ces traces et les expose.

La reconstruction renvoie une liste de couches, chacune portant un libellé, le tick et un détail. Trois bornes l'encadrent, et chacune est publiée avec la réponse. La **profondeur** est bornée : au-delà d'un maximum, la profondeur demandée est réduite, et la profondeur servie est annoncée. Le **périmètre** est borné aux traces disponibles : la chaîne ne prétend pas expliquer ce que le moteur n'a pas enregistré. L'**honnêteté sémantique** est la troisième : la reconstruction ne conclut pas, elle expose une chaîne d'états, et laisse à l'analyste le soin de séparer l'observation, l'interprétation et l'hypothèse.

Je n'écris pas la valeur du maximum de profondeur, parce qu'elle appartient à la configuration du service et que le document qui la citait décrit un état ancien. Ce qui compte ici est la règle : une borne servie est publiée, jamais silencieuse. Un lecteur qui reçoit une chaîne de quatre couches alors qu'il en demandait dix sait que quatre est tout ce qui existe.

Remonter une chaîne n'est pas démontrer une causalité au sens fort. C'est rendre inspectable une séquence de décisions, afin qu'un humain puisse formuler une hypothèse et la tester par une nouvelle expérience. La différence entre explication et causalité démontrée est la même qu'entre un indice et une preuve, et le chapitre 25 y reviendra.

Une précision de provenance s'impose ici, et elle concerne la lecture de tout le chapitre. Les traces de décision que l'observatoire reconstruit viennent du moteur, avec leurs preuves, leurs scores et leurs candidats rejetés. L'observatoire ne recalcule pas une décision : il lit une décision déjà prise et la range. Cette modestie est ce qui rend la chaîne vérifiable, parce qu'une reconstruction calculée par l'observatoire serait une seconde opinion, et deux opinions sur une même décision ne se départagent pas.

## 16.7 Comparer deux runs

Comparer deux runs est le geste scientifique élémentaire : faire varier un paramètre et observer la différence. L'observatoire expose une comparaison à deux niveaux.

Un **résumé léger** compare sans empreinte et sans verdict : il présente des ordres de grandeur et ne conclut pas. Un **résumé complet** compare avec séries et empreinte, et seul ce niveau autorise à parler d'identité stricte.

Cette gradation vient de l'expérience. Deux usages coexistent : un usage exploratoire, où je veux un ordre de grandeur sans engager une conclusion, et un usage strict, où je veux affirmer une identité. Confondre les deux ferait dire « identique » à partir d'un aperçu.

L'empreinte canonique est un hachage de contenu : les séries de métriques, les résumés de tick, le journal d'événements et les contextes, sérialisés de façon triée, en excluant l'étiquette du run. Exclure l'étiquette est un détail qui porte une idée : deux runs du même protocole, nommés différemment, doivent avoir la même empreinte. L'empreinte porte sur le contenu, pas sur le contenant.

Un incident est consigné dans le projet, et je le reprends parce qu'il illustre la fragilité des méta-métriques. À une époque, la graine était dérivée du nom du run : deux runs « identiques » ne l'étaient donc pas réellement, et les comparaisons ne portaient que sur des différences de nom. La correction a consisté à propager la graine effective depuis le moteur. Une méta-métrique ne vaut que si ses entrées sont ce qu'elles prétendent être.

## 16.8 La synthèse multi-runs et les rapports

Au-delà de la comparaison par paires, l'observatoire expose une synthèse sur un ensemble de runs : le contexte de contrôle, c'est-à-dire les paramètres communs, et la dispersion des résultats. Cette synthèse sert à observer une tendance sans surinterpréter un cas.

La règle statistique élémentaire s'impose ici : une répétition ne suffit pas. Une différence observée sur un run unique peut être un artefact. C'est pourquoi les campagnes se rejouent sur plusieurs graines, et pourquoi le nombre de runs nécessaires pour conclure reste une question ouverte. Je ne donne pas ce nombre : il dépend du phénomène étudié, et aucun protocole exécuté ne l'a fixé.

Les rapports sont déterministes : les exports sont triés, sans horodatage d'émission, sans aléa. Deux lectures d'un run inchangé produisent un corps identique. Un rapport sans horodatage peut sembler étrange ; c'est un choix. Si un rapport portait l'heure de son émission, deux lectures du même run produiraient des rapports différents, et je ne pourrais plus vérifier par comparaison binaire qu'il s'agit du même contenu.

## 16.9 Les limites assumées

Les limites de l'observatoire sont écrites, et je les reprends sans les adoucir (`docs/echos/LIMITATIONS.md`, document stable au 22 septembre 2026).

Un indice d'émergence est une mesure particulière, pas une preuve. L'observation peut introduire un biais de conception : les mesures reflètent les choix de celui qui les a écrites. Un phénomène rare mais intéressant peut passer inaperçu si la métrique correspondante n'existe pas. Sur le plan technique, la volumétrie des événements peut dépasser la capacité d'analyse, les calculs quadratiques doivent être parallélisés aux hautes échelles, et l'analyse causale précise devient difficile avec des boucles de rétroaction multiples.

La règle d'or du document est citée telle quelle : l'observatoire ne doit jamais transformer une métrique en vérité scientifique. Un indice d'émergence reste une mesure particulière d'un phénomène, jamais une preuve de l'existence d'une intelligence ou d'une société. Cette phrase est reprise mot pour mot dans toute sortie d'indicateurs, et un test la vérifie comme invariant.

Ce dernier point est le plus fort du chapitre. Un avertissement qui figurerait dans un document de conception serait une intention. Un avertissement présent dans chaque réponse, vérifié par un test, est une contrainte. La différence entre les deux est celle entre une promesse et un dispositif.

## 16.10 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré comment un observatoire se place entre un monde et un regard, sans toucher au monde : il ingère, résume, stocke, publie, et signale ce qu'il n'a pas vu. Il a montré ensuite comment il remonte une chaîne de causes et comment il compare deux expériences.

Un dernier point tient à la position de l'observatoire, et il décide de la valeur de tout ce qui précède : un instrument en aval ne peut pas être la cause d'une structure qu'il mesure, mais il peut en être le témoin partial. La partialité est ici déclarée, bornée et datée, et c'est tout ce que je peux garantir.

C'est la condition pour que la mesure ne fabrique pas le phénomène. Une structure observée par un instrument séparé, sur un run dont la version et la graine sont publiées, avec ses trous déclarés, est une observation discutable. Une structure observée par le composant qui l'a produite serait une affirmation.

## 16.11 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que les métriques disent quelque chose d'intéressant. Il établit qu'elles sont mesurées, tracées et publiées.
- Il ne donne aucun volume, aucune latence, aucun coût de collecte. Ces chiffres dépendent de la machine et de l'état du contrat, et aucun relevé de campagne longue n'est cité.
- Il ne dit pas que la voie d'ingestion PRISM alimente les moteurs analytiques : ce n'est pas le cas aujourd'hui.
- Il ne prouve pas qu'une chaîne reconstruite soit une explication. Une causalité de modèle reste une causalité de modèle.
