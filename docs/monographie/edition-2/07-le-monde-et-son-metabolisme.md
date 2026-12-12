# Chapitre 7. Le monde et son métabolisme

Avant les habitants, la terre. Non un décor, mais un métabolisme : un espace fini où des réserves respirent, une géographie qui résiste, des rythmes qui passent, sans jamais raconter d'histoire à la place de ceux qui y vivent. C'est la première réponse concrète à la question directrice : des lois aveugles, qui contraignent sans ordonner.

Ce chapitre a une ambition précise. Il ne décrit pas un monde réaliste au sens visuel, mais les conditions minimales pour que des comportements non écrits puissent apparaître : un espace fini où les entités se rencontrent, de la matière limitée, une géographie qui gêne le pas et le regard, des rythmes qui changent le contexte sans l'orchestrer. Chacun de ces choix peut sembler anodin ; mis bout à bout, ils forment la scène sur laquelle la question peut se jouer.

Une précaution de version commande tout le chapitre, et je la donne d'emblée. Le monde physique appartient à PRISM depuis la V2, et SYNE a cédé cette responsabilité ; `Simulation.Core` ne contient plus aucune classe de monde (source : `docs/prism/RESPONSIBILITIES.md`, § 4). Un texte qui décrit un espace de cinq cents unités avec des réserves globales décrit la V1, et il faut le dire. Je décris donc le monde de la V2, puis je rappelle les traits de la V1 qui expliquent la forme des chapitres suivants.

**Pourquoi ce chapitre compte pour la question directrice.** Imaginez une grille dont les cases coûtent : se déplacer use, la nourriture s'épuise, les murs cachent la vue. Si le plateau n'avait aucune conséquence, aucune pression n'apparaîtrait, et rien d'inattendu ne pourrait naître. C'est le premier maillon de la question : pour que des comportements non programmés apparaissent, il faut d'abord un monde qui contraint.

## 7.1 L'espace

Le monde de la V2 est un volume de blocs : deux cent cinquante-six colonnes de côté et soixante-quatre niveaux d'altitude, avec des régions de seize colonnes pour le partitionnement (source : `docs/prism/CONTENT_SPEC.md`, § 7, valeurs par défaut relevées le 2 novembre 2026). Les positions sont bornées : le monde est fini, et ses bords arrêtent. Il n'y a pas de passage magique d'un bord à l'autre du monde.

Un tore aurait été l'option facile. Sur un tore, une entité qui marche longtemps revient à son point de départ, et le monde n'a pas de bord. C'est élégant pour un jeu, et cela affaiblit la question : sans bord, les entités ne se heurtent jamais à la finitude de leur monde. Or la finitude est ce qui crée la pression. Un espace borné et de la matière limitée produisent une tension de cohabitation, et cette tension est le premier moteur des structures que je cherche ensuite.

Le monde de la V1 était un plan continu de cinq cents unités de côté, borné par un simple écrêtage des positions. Je le mentionne parce qu'il explique la forme de plusieurs chapitres repris de l'édition précédente, et parce que la différence est instructive. Passer d'un plan continu à un volume de blocs n'est pas un changement d'échelle : c'est un changement de nature. Un bloc se mine, se pose, se remplace ; une position continue ne se possède pas. La V2 ajoute donc la matière comme objet manipulable, et c'est cet ajout qui rend possible la fabrication.

Une clé informative, `world.metersPerUnit` en V1, indiquait la correspondance entre une unité du monde et une longueur physique. Elle n'entrait dans aucun calcul du moteur, elle servait aux clients pour projeter l'espace. La même séparation vaut en V2 : le moteur connaît des blocs et des ticks, le client décide de ce qu'un bloc vaut à l'écran. Un monde n'est pas une image agrandie.

## 7.2 La matière

En V1, la matière tenait en quatre réserves globales : nourriture, eau, bois, minerai, chacune avec sa quantité initiale et sa régénération par tick, consommées par une action. Une entité qui mangeait ne se déplaçait pas vers un champ : elle ponctionnait un stock commun, quelle que soit sa position. Le modèle était communaliste par construction : ce que l'un consommait, l'autre ne le consommait pas.

Ce modèle existe encore, déclaré et testé séparément, comme base de comparaison. Il n'est plus le monde par défaut. Le profil de référence de la V1 tournait déjà en modèle localisé : trois gisements par type, à des positions dérivées de la graine, une portée d'interaction de deux unités, une consommation et une régénération au gisement, et des réserves publiées qui n'étaient plus que l'agrégat des gisements pour l'observabilité (source : `docs/monographie/05-syne/01-monde-et-moteur.md`, note de conformité du 17 octobre 2026).

En V2, la matière est celle d'un pack de contenu : des blocs, des objets, des piles, des conteneurs, des recettes. Tout est décrit par de la donnée, et le hachage du pack entre dans la reproductibilité d'un run, avec la graine, la configuration et les versions (source : `docs/prism/CONTENT_SPEC.md`, § 1). Ce détail a une conséquence directe pour la lecture des mesures : deux runs ne se comparent que si leurs empreintes de contenu sont égales.

Les objets périssent. Une pile porte une fraîcheur, calculée à sa création à partir de la durée de vie de son type, et les piles ne fusionnent que si leur fraîcheur et leur tick de création sont identiques. Un conteneur ralentit la péremption, un grenier davantage (source : `docs/prism/CONTENT_SPEC.md`, § 3.2 et § 7). Rien de tout cela ne décide à la place des agents ; tout cela rend le stockage coûteux et la thésaurisation risquée.

Une réserve vide n'interdit pas la quête, elle interdit l'action terminale. Sans nourriture accessible, pas de repas, seulement la poursuite. C'est cette bascule qui fait converger les besoins vers les mêmes lieux et prépare, sans l'écrire, les rassemblements dont naîtront les liens.

## 7.3 La géographie qui résiste

Une géographie bloque le pas et masque le regard. En V1, elle était faite de cercles : un disque refusait un pas dont la cible tombait dedans, et un segment qui le traversait cachait la cible. Le cercle n'était pas un caprice : tester un pas dans un disque se réduit à comparer une distance à un rayon, et tester un segment dans un disque se réduit à une distance d'un point à une droite. Deux tests exacts, peu coûteux, sans cas particulier.

En V2, la géographie est faite de blocs. Un bloc solide arrête le pas, et le chemin est calculé par PRISM sur une commande de déplacement ; la recherche locale a disparu du moteur cognitif. La description du monde indique, pour chaque cellule, si elle est marchable et à quel coût, et une cellule est déclarée non marchable dès qu'un bloc solide la recouvre, y compris quand il ne la couvre qu'à moitié. C'est ce détail qui empêche un agent de couper à travers une paroi à cause d'un arrondi.

La géographie n'est pas qu'un mur : elle est aussi une information. Ce qui est derrière un obstacle n'est pas perçu, et ce qui n'est pas perçu n'entre ni dans la mémoire ni dans la croyance. Le chapitre 8 reprend ce fil, parce que c'est là que la perception partielle devient une décision.

## 7.4 Le coût du pas

En V1, se déplacer coûtait un forfait d'énergie par tick de déplacement, indépendamment de la distance parcourue : un pas court et un pas long coûtaient le même prix, et un agent immobile ne payait rien. Cette règle rendait le repos attractif et décourageait l'errance gratuite. Le déplacement lui-même suivait une direction dérivée d'un hachage stable, jamais d'un tirage global, et la cible restait locale, dans un rayon inférieur à la moitié de la portée de perception. Un agent ne se rendait pas vers un lieu qu'il ne connaissait pas : il se dirigeait vers un point proche, cohérent avec ce qu'il pouvait percevoir. Quand un chemin devait contourner un obstacle, une recherche sur une grille bornée s'en chargeait, avec un plafond de développement assumé : mieux vaut un agent myope qu'un agent qui gèle le monde en cherchant un chemin.

En V2, le vocabulaire change. Le déplacement est une commande adressée à l'hôte, avec un budget de mouvement par tick de mille milli-blocs et un gain de vitesse sur les segments de chemin calculés, fixé à deux mille pour mille (source : `docs/prism/CONTENT_SPEC.md`, § 7). L'hôte calcule le trajet, exécute le pas et publie la position observée. La cognition ne connaît plus la géométrie : elle connaît une intention de se rendre quelque part et un retour d'état.

Ce déplacement du coût a une conséquence que je veux explicite, parce qu'elle explique plusieurs comportements des chapitres suivants. En V1, le coût dépendait du fait de bouger, pas de la distance. En V2, le coût dépend de la topologie du monde : un trajet long coûte plus qu'un trajet court, un détour coûte plus qu'une ligne droite. L'économie de la survie n'est donc plus séparable de la géographie, et c'est un progrès pour la question : un monde où la nourriture se trouve partout ne produit presque aucune tension spatiale.

## 7.5 Les rythmes

Trois rythmes scandent le monde sans le diriger.

**Les jours et les saisons.** L'hôte fait avancer un temps physique : une journée dure quatre cent quatre-vingts ticks, et une saison quatre jours (source : `docs/prism/CONTENT_SPEC.md`, § 7). Les cultures poussent selon des stades, avec une durée par stade de cent cinquante ticks et une variation de vingt-cinq, et leur croissance dépend de la saison : favorable au printemps, neutre en été, faible en automne, nulle en hiver, selon les facteurs déclarés dans le pack. Aucune entité ne sait qu'une saison change ; elle constate seulement que le monde autour d'elle produit plus ou moins. C'est ainsi qu'un rythme global devient, pour une entité locale, une simple variation de son environnement.

**Les territoires.** Un territoire n'est pas une propriété revendiquée : c'est une zone où des présences sont constatées. Il est calculé sur les positions observées, sans comportement agentique et sans tirage. Cette nuance compte, parce que le mot fait imaginer une frontière négociée : à la date de cette édition, il n'y a aucune négociation.

**Les savoirs.** Un livre matérialise un savoir figé à son tick de rédaction. Son écriture coûte, sa lecture enregistre un lecteur distinct. Le bénéfice cognitif de la lecture n'est pas encore établi dans l'état décrit : je peux écrire, lire et compter les lecteurs, sans pouvoir dire qu'une idée se transmet. Décrire une transmission culturelle serait une faute de version, et le chapitre 27 la range avec les limites.

## 7.6 La fenêtre causale

Le métabolisme s'applique en fin de tick, après les boucles des agents, la communication, la révision des groupes, les naissances et la mortalité. Cette position n'est pas un détail d'implémentation : elle définit une fenêtre causale. Une action d'un tick n'affecte la matière qu'en fin de tick, et n'influence donc les décisions qu'au tick suivant.

Pourquoi insister sur un ordre, et pas sur un simple « à la fin » ? Parce qu'un ordre ambigu produit un déterminisme fragile. Si deux agents mangeaient à la même fin de tick et que le résultat dépendait de l'ordre d'itération, la même graine pourrait produire deux trajectoires selon un détail de boucle. En fixant l'ordre et la place de chaque étape, le moteur rend la trajectoire indépendante de toute latitude cachée. C'est ce qui autorise une empreinte dorée, et c'est aussi ce qui rend l'explication possible : un agent réagit à l'état du tick précédent, jamais à un état modifié en cours de route par un voisin.

Le temps de la simulation est discret. Un tick vaut une minute simulée (source : `docs/LIRE-UNE-MESURE.md`, § 3bis), et cette convention vaut pour toutes les durées du texte : un chiffre donné en ticks ne se convertit jamais en secondes réelles.

Cette fenêtre causale a une seconde conséquence, moins visible et précieuse : elle rend l'explication possible. Puisqu'une action ne peut influencer la matière qu'au tick suivant, je peux remonter de la cause à l'effet sans ambiguïté de simultanéité. Une entité qui réagit à ce qu'elle perçoit réagit à l'état du tick précédent, jamais à un état modifié en cours de route par un voisin.

C'est aussi ce qui rend une empreinte de contenu utile. Un pack de contenu décrit la matière, les recettes et les paramètres d'un monde ; son hachage entre dans l'identité d'un run, avec la graine et la configuration. Modifier un bloc, une durée de croissance ou une probabilité de récolte change donc le hachage, et deux runs ne se comparent plus que si l'expérience le déclare. Cette règle paraît technique ; elle évite une erreur courante, celle de comparer deux campagnes qui ne jouaient pas dans le même monde.

## 7.7 Ce que le métabolisme rend possible

Rien, dans le code, ne dit que des entités doivent se rassembler. Il n'y a pas de place de village, pas de point de rendez-vous. Tout ce qui existe, c'est de la matière limitée, des positions qui coûtent, et des besoins qui montent. Si la matière est abondante, les entités se croisent au hasard. Quand elle se raréfie ou s'éloigne, toutes ont intérêt à être là où se trouve la nourriture, et cette convergence suffit à augmenter la fréquence des rencontres. Les rencontres font les relations, les relations font les groupes. Aucune de ces étapes n'est écrite : chacune est une conséquence de la précédente.

Voilà ce que le métabolisme apporte à la question : non pas des structures, mais les tensions dont des structures peuvent naître. Un monde sans coût et sans rareté aurait rendu la question sans objet.

## 7.8 Ce que ce chapitre apporte à la question directrice

Ce chapitre a décrit la terre et son métabolisme : un espace borné, de la matière limitée qui se gâte, une géographie qui bloque le pas et le regard, des rythmes purs, une fenêtre causale stricte. Ici, les lois contraignent, elles n'ordonnent pas.

Il a aussi corrigé une description devenue fausse. Le monde de l'édition précédente, plan continu de cinq cents unités et réserves globales, n'est plus le monde par défaut. La V2 a une matière manipulable, des gisements et des conteneurs, et un temps physique qui pèse sur les cultures. Les valeurs citées viennent du document de contenu daté du 2 novembre 2026, et elles sont déclarées par ce document comme des hypothèses de départ : la calibration est un travail ouvert, et une valeur de ce chapitre peut changer sans que le mécanisme change.

## 7.9 Ce que ce chapitre ne permet pas encore de conclure

- Il ne démontre pas qu'un monde viable suffise à faire apparaître du collectif. Un métabolisme ne produit rien seul ; il faut des habitants qui perçoivent, croient et décident.
- Il n'établit pas que les valeurs par défaut soient les bonnes. Elles sont des hypothèses datées, et le document qui les porte le dit.
- Il ne garantit pas que la matière soit accessible partout. Une absence de source atteignable a déjà bloqué une campagne, et ce défaut de contenu est un fait du projet, pas une hypothèse.
- Il ne dit rien du coût de ce monde à grande population. Le budget de tick de l'hôte n'est pas tenu à cent agents à la date de cette édition (source : `docs/governance/LIVEX-CURRENT-STATUS.md`, § G1).
