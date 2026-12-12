# Chapitre 15. Le monde en production

Un monde qui ne produirait rien serait un terrain de marche. La V2 a ajouté une matière qui se transforme : des blocs à extraire, des outils à fabriquer, des cultures à faire pousser, de l'eau à transporter, des aliments à cuire, des contenants à remplir. Ce chapitre décrit ce que le monde produit, ce que cette production impose, et ce que le monde publie quand elle a lieu.

**Pourquoi ce chapitre compte pour la question directrice.** Une structure sociale peut naître de la seule proximité. Elle peut aussi naître d'une dépendance : si pour manger il faut un outil, si pour avoir un outil il faut du bois et de la pierre, si pour cuire il faut du combustible, alors les entités se rencontrent autour d'objets, et non seulement autour d'elles-mêmes. La production est ce qui transforme un espace en économie. Sans elle, la question directrice porterait sur des entités qui se croisent ; avec elle, elle porte sur des entités qui ont besoin les unes des autres sans que personne ne l'ait écrit.

## 15.1 Un contenu de départ, compilé

Le monde ne connaît pas ses règles par le code. Le contenu est un pack de données, compilé en règles exécutables par le composant de contenu. Le pack minimal décrit dix-sept blocs, dont deux techniques, une vingtaine d'objets, huit gabarits de construction et quatorze étiquettes (`docs/prism/CONTENT_SPEC.md`, § 5, relevé du 2 novembre 2026).

Cette séparation entre le code et le contenu a une conséquence directe sur la lecture de ce chapitre. Les chiffres que je cite appartiennent au pack de départ, pas au moteur. Un autre pack pourrait changer le nombre de blocs, la durée d'une culture ou le prix d'un objet sans qu'une ligne de code change. Je le dis une fois, et je date : ce qui suit décrit un contenu, à une date, pas une loi du logiciel.

## 15.2 Trois paliers, et un amorçage à mains nues

La chaîne des outils tient en trois paliers. Le palier zéro est celui des mains : une bûche s'obtient à la main, la pierre aussi, lentement. Le palier un est celui du bois et de la pierre : une planche, un manche, une tête de pierre, un établi, puis une pioche de pierre. Le palier deux est celui du fer : minerai, charbon, four, lingot, pioche de fer.

Chaque bloc minable déclare le palier minimal de l'outil qui le mine. Et le graphe de dépendances doit pouvoir s'amorcer sans aucun outil, sinon il ne s'amorce jamais : la pierre et le charbon de surface se minent à mains nues, lentement, précisément pour que le premier établi soit possible.

Cette contrainte d'amorçage est le détail le plus instructif de tout le contenu. Un graphe de fabrication mal conçu se referme : il faut une pioche pour avoir du fer, et du fer pour avoir une pioche. Le pack évite la fermeture en rendant la pierre accessible à mains nues et lente. La lenteur est ce qui empêche que cette porte de secours devienne la voie normale : extraire de la pierre à mains nues coûte du temps, donc de l'énergie, donc des décisions.

Un fait daté complète ce point, parce qu'il a été corrigé dans le document lui-même. Le brouillon du contenu donnait le minerai de fer comme un bloc de palier deux, tout en écrivant qu'il demande une pioche de pierre, donc de palier un. La spécification retient le palier un pour le minerai, et réserve le palier deux aux outils obtenus grâce au fer. Cette correction est écrite dans le document, avec sa raison, et je la reprends telle quelle : une chaîne de production qui se contredirait dans son propre tableau serait inutilisable.

## 15.3 Ce que la récolte de pierre impose

La pierre est le premier matériau sérieux, et elle concentre tout ce que la production impose.

Il faut d'abord atteindre le bloc. La distance coûte, le terrain coûte, un détour coûte. Le budget de déplacement par tick et l'avantage de vitesse sur chemin bornent ce que le trajet peut être ; le chapitre 7 a décrit ce que ce coût fait au métabolisme.

Il faut ensuite disposer du bon outil. À mains nues, la pierre se mine lentement ; avec une pioche de pierre, le même bloc cède plus vite, et certains blocs deviennent accessibles qui ne l'étaient pas. L'outil n'est donc pas un bonus de confort, c'est une condition d'accès.

Il faut encore porter le résultat. Un objet occupe un inventaire, et un inventaire a une capacité. Une entité qui mine plus qu'elle ne peut porter doit choisir : laisser, revenir, ou renoncer. Ce choix n'est écrit nulle part, il découle de la capacité.

Il faut enfin un emplacement. Poser un établi, un four, un coffre, c'est occuper une case du monde, et cette case doit être libre et praticable. Une construction est donc un acte spatial, pas seulement un acte technique.

Ces quatre contraintes, atteindre, outiller, porter, poser, suffisent à produire des rendez-vous. Deux entités qui ont besoin de la même carrière se rencontrent ; une entité qui a un four et pas de blé rencontre une entité qui a du blé et pas de four. Aucune règle de coopération n'a été écrite pour cela : c'est la matière qui a disposé les lieux.

## 15.4 L'agriculture et le temps du monde

Les cultures suivent quatre stades, avec une durée par stade de cent cinquante ticks et une variation de vingt-cinq. Leur croissance dépend de la saison, selon des facteurs déclarés en millièmes dans le pack : favorable au printemps, neutre en été, faible en automne, nulle en hiver. Une culture qui n'est pas récoltée à temps finit par flétrir, après un délai déclaré de six cents ticks.

Ce dispositif produit une contrainte que je veux nommer, parce qu'elle est invisible dans un tableau de métriques : la fenêtre. Semer trop tard dans une saison fait pousser la culture pendant l'hiver, où le facteur est nul, ce qui revient à perdre la graine et le travail. Récolter trop tôt donne moins. Une entité qui ne sait pas lire une saison le découvre par ses pertes, et une entité qui la lit sans pouvoir la mesurer n'a qu'une croyance, pas un calendrier.

L'origine des graines mérite une ligne, parce qu'elle est un choix de conception qui évite l'impasse. Miner un bloc d'herbe donne une graine, avec une chance déclarée en millièmes sur la position et le tick ; le pack minimal fixe cette chance à mille pour mille, ce qui rend le premier cycle agricole déterministe. Sans cette règle, un monde pourrait ne jamais amorcer l'agriculture faute de graines, et le contenu resterait lettre morte. La leçon est la même qu'au palier zéro : une chaîne doit avoir une porte d'entrée que personne ne peut manquer.

## 15.5 L'eau, la cuisson, le stockage

Trois chaînes complètent l'ensemble, et chacune ajoute une contrainte différente.

L'eau demande un seau, puis un transport, puis un puits pour irriguer à proximité. La contrainte est ici une contrainte de distance et de capacité : l'eau pèse, et un puits change la géographie d'une parcelle.

La transformation demande une station et du combustible : du blé cru devient une galette cuite au four, avec un gain de valeur nutritive et de durée de conservation. La contrainte est ici une contrainte de temps différé : manger cru est possible, mais moins rentable, et ce qui n'est pas cuit se gâte plus vite.

Le stockage, enfin, oppose une capacité limitée à des objets périssables qui perdent de la valeur avec le temps. C'est la contrainte la plus sociale des cinq, parce qu'elle crée une raison de thésauriser, donc une raison de se méfier, donc une raison de choisir à qui faire confiance. Le chapitre 10 a décrit la confiance comme une relation dirigée ; le stockage est l'une des rares choses du monde qui donne un intérêt matériel à cette direction.

### Construire, user, réparer

Les huit gabarits du pack de départ ne sont pas des décorations. Un abri de trois cases sur trois, un puits, un grenier, un segment de chemin, un escalier, un segment de pont, deux formes d'arbre : chacun occupe plusieurs cases, et chacun change une propriété du lieu.

Un pont franchit une eau qui bloquait le trajet. Un escalier rend praticable une pente qui coûtait trop. Un chemin donne l'avantage de vitesse prévu par le contenu, et rapproche donc deux lieux sans déplacer personne. Une construction n'est pas seulement un objet posé : c'est une modification durable de la géographie, décidée par une entité et subie par les autres.

La durabilité complète ce tableau. Un outil s'use à l'usage, et le pack déclare cette limite. Une pioche de pierre rend plus de travail qu'elle n'a coûté de matière, mais pas indéfiniment : il faut la refaire, donc retrouver de la pierre, donc revenir à la carrière. Cette usure est ce qui empêche la production de s'arrêter au premier outil et transforme un geste unique en cycle. Sans elle, une entité fabriquerait une pioche et n'aurait plus jamais besoin de personne ; avec elle, la dépendance se renouvelle.

### Ce que le pack ne contient pas

Un contenu se définit autant par ce qu'il exclut, et deux exclusions valent d'être dites. Le type de terrain vaut « plaines » partout tant que le monde n'a pas de biomes : le champ existe et n'est pas actif. La paille reste une extension, non un matériau du pack de départ. Une entité ne rencontre donc pas de désert, ni de forêt dense, ni de ressource qui n'aurait pas été déclarée.

Ces absences ne sont pas des oublis, et je ne les présente pas comme des manques à combler. Elles disent la taille du monde actuel : cinq chaînes, un terrain uniforme, dix-sept blocs. Un lecteur qui chercherait une économie complexe ne la trouvera pas ici. Il trouvera une économie qui fonctionne, dont chaque dépendance est écrite, et dont les extensions sont nommées.

## 15.6 Le journal du monde

Un monde qui produit doit pouvoir raconter ce qu'il a produit. Depuis le 11 décembre 2026, PRISM publie un journal du monde : une trame par tick quand le tick porte un fait du monde, dont la liste réunit les onze familles de faits existantes, avec leur type et leur charge utile d'origine (relevé du 11 décembre 2026, `docs/prism/TESTING.md`, entrée du journal du monde). Le contrat d'observabilité est passé de la version 0.8.0 à la version 0.9.0 à cette occasion, par un message additif, et aucun type de fait nouveau n'a été ajouté.

Ce que le journal apporte tient en une phrase : un run se relit comme une suite de faits horodatés, sans compteurs à recalculer. Avant lui, un lecteur qui voulait savoir ce qui s'était passé devait comparer deux instantanés et déduire les transitions. Après lui, les transitions sont publiées.

Un relevé accompagne cette livraison, et je le cite avec sa date et son périmètre, parce qu'il vaut comme exemple de mesure honnête : sur quarante ticks et vingt entités, douze trames ont été émises et deux cent cinquante-six entrées recueillies, dont une majorité de messages reçus et envoyés, plus six entrées de groupes. Ce ne sont pas des chiffres du monde en général, ce sont les chiffres d'un relevé court, et ils ne disent rien de la richesse d'un run long.

## 15.7 Les territoires existent, et ils sont vides

Le plan de ce chapitre annonçait les territoires. La vérification du dépôt oblige à une formulation précise, et je préfère la précision au plan.

Un territoire est une zone de présence, calculée sur les positions observées. L'appartenance est une fonction pure de la distance : une entité appartient à une zone si sa distance au centre est inférieure ou égale au rayon déclaré. Le calcul ne consomme aucun tirage aléatoire et ne produit aucun comportement : une entité n'agit pas en fonction d'un territoire, elle y est comptée.

Le câblage a été livré le 11 décembre 2026 : les zones déclarées dans la configuration sont désormais posées au peuplement, et le suivi d'appartenance tourne aussi en mode couplé (relevé du 11 décembre 2026, `docs/prism/TESTING.md`, et `docs/prism/DETERMINISM.md`). L'empreinte du run n'a pas bougé, ce qui confirme que le dispositif n'influence rien.

Mais le fait décisif est celui-ci : sur le profil de référence, la seule zone présente porte zéro membre. Un allègement daté confirme cette nature inerte : le champ de comptage des membres a été retiré de l'émission, parce qu'il valait exactement la taille de la liste des membres et qu'un agrégat recalculable n'a pas à voyager (relevé du 11 décembre 2026, `docs/prism/TESTING.md`). Le volume économisé est nul sur le profil de référence, ce qui dit tout : la zone est vide, et un compteur de zéro ne coûte rien.

Un run porte donc les territoires de sa configuration, et leur peuplement reste un choix de contenu qui n'a pas été fait. Écrire « les entités forment des territoires » serait faux aujourd'hui. J'écris ce qui est vrai : le dispositif existe, il est inerte sur le profil de référence, et il ne produit aucune conduite.

Cette honnêteté a un coût narratif. Le plan promettait un récit de territoires ; je livre un dispositif vide et daté. C'est le prix de la règle du fait vérifié, et ce prix est plus bas que celui d'une page fausse.

## 15.8 Ce que la production fait à la question

Ce chapitre a montré un monde qui produit : cinq chaînes, trois paliers, des cultures saisonnières, de l'eau à transporter, des aliments à cuire, des contenants limités, un journal des faits et des territoires présents mais vides.

Ce que cela change pour la question directrice est précis. Une production crée des dépendances matérielles, et une dépendance matérielle crée des raisons de se rencontrer, d'échanger, de tenir parole ou de la trahir. Les entités du monde ne sont plus seulement des voisines : elles sont situées dans une chaîne où ce qui manque à l'une existe parfois chez l'autre. La coopération n'est toujours pas programmée ; elle devient possible pour une raison tangible. La différence est celle entre un espace et un marché : dans un espace, deux entités se croisent ; dans un marché, deux entités ont quelque chose à se dire. Le contenu ne crée pas le marché, il crée les manques qui pourraient le faire naître, et il laisse aux entités le soin de décider si ces manques valent une rencontre.

## 15.9 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que les entités utilisent ces chaînes. Un contenu disponible n'est pas un contenu pratiqué, et aucune mesure de pratique n'est publiée ici.
- Il ne dit rien des territoires peuplés : le dispositif est inerte sur le profil de référence, et je n'anticipe pas ce qu'il produirait.
- Il ne compare pas les packs. Le contenu de départ est un choix, et un autre choix donnerait une autre économie.
- Il ne donne aucune mesure de rendement, de durée de cycle ou de perte. Ces chiffres dépendent d'un run, et aucun relevé long n'est cité.
- Il ne décrit pas la construction à grande échelle : les gabarits existent, leur usage reste à mesurer.
