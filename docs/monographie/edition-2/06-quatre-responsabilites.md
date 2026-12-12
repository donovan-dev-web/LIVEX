# Chapitre 6. Quatre responsabilités, quatre interdits

Pourquoi quatre composants plutôt qu'un seul programme ? La question n'est pas d'architecture logicielle, elle est de méthode. Un programme unique qui déciderait, simulerait, mesurerait et afficherait serait plus simple à écrire, et il rendrait la question directrice indécidable : impossible de savoir si le comportement observé vient de la règle, du rendu ou de la mesure. J'ai donc découpé, et chaque découpe existe pour empêcher une triche précise.

Ce chapitre pose la vision en une phrase, nomme la règle qui distingue une loi d'une consigne, décrit les quatre responsabilités et leurs quatre interdits, puis montre ce que la découpe ne protège pas.

## 6.1 La vision en une phrase

**Rendre observables les mécanismes à l'origine des comportements collectifs, en séparant le moteur de simulation, l'analyse et la représentation.**

Cette phrase porte plusieurs refus, et il vaut mieux les dire en clair. LIVEX n'est pas un jeu commercial : aucune boucle de divertissement n'y est prescrite. Ce n'est pas une preuve d'intelligence : aucune conscience n'y est affirmée. Ce n'est pas une société miniature : c'est un système abstrait. Ce n'est pas un moteur physique réaliste : l'espace est un plan continu, sans mécanique du solide. Ce n'est pas non plus une validation automatique : une mesure se lit avec sa provenance.

Deux manières de présenter un projet comme celui-ci s'opposent, et le choix entre elles décide de tout le reste. La première met la promesse au centre : « un monde où une société émerge toute seule ». Elle attire vite et déçoit ensuite, parce qu'aucune phrase de ce genre ne survit à une vérification. La seconde met la méthode au centre : « un dispositif capable d'observer, honnêtement, si et comment une structure apparaît ». Elle demande un effort et se vérifie. J'ai choisi la seconde, et ce texte ne s'en écarte pas.

## 6.2 Des lois et des capacités, jamais des consignes

Tout le projet tient sur une distinction qu'il faut poser avant les autres.

Le monde **pose des lois** : l'espace a une forme, la matière a des coûts, le temps avance par ticks, une action réussit ou échoue. Le moteur **offre des capacités** : percevoir, se déplacer, prendre, fabriquer, parler. Il ne dit jamais quoi faire. Aucun script ne décide qu'un agent doit coopérer, se regrouper ou construire une frontière.

Cette règle n'est pas une préférence de style, c'est la condition de la question directrice. Dès qu'un comportement collectif est prescrit, l'observer ne prouve plus rien : je regarde le programme, pas le monde. Un chapitre qui laisserait croire que LIVEX fabrique de la société par un réglage serait faux, même si ses chiffres étaient exacts.

La conséquence pratique est sévère, et elle traverse tout le texte. Les mécanismes collectifs existent comme **conditions** : des réserves qui s'épuisent, une perception locale, une communication imparfaite, des territoires constatés. Ils rendent certaines conduites possibles et d'autres coûteuses. Ils ne les ordonnent pas.

## 6.3 Une autorité, une cognition, une observation, une orchestration

Les frontières du projet sont stables ; leur emplacement a changé avec la V2. Avant d'attribuer une responsabilité, il faut donc nommer la version, sans quoi la phrase est fausse une fois sur deux.

- **PRISM V2** possède l'état physique : matière, espace, temps physique, structures, journal du monde. Il exécute les commandes reçues et publie des observations. Le viewer est un client de lecture ; il ne fait jamais avancer la simulation.
- **SYNE** porte la cognition : besoins, croyances, mémoire, décision. Dans le couplage, il applique à ses croyances les observations de PRISM et produit les intentions des agents. Il reste aussi le moteur autonome de la V1, conservé comme mode historique.
- **ECHOS** mesure et conserve, sans écrire dans le monde. Il ingère le flux de la V1 et le flux de lecture de la V2 ; l'ingestion PRISM est branchée dans le cycle de production (source : `docs/governance/LIVEX-CURRENT-STATUS.md`, P10 ECHOS livré).
- **Le Launcher** orchestre : il lance, supervise, archive. Il ne simule rien, n'analyse rien, ne décide rien.

L'orchestration mérite un exemple, parce qu'elle touche à l'autorité. Depuis la P11, le viewer porte le plan de contrôle de la session : les ordres de lecture, de pause, d'arrêt et de sortie sont relayés à l'hôte, qui reste l'autorité. La pile reste immobile avant l'ordre de départ (source : `docs/governance/LIVEX-CURRENT-STATUS.md`, relevé du 15 novembre 2026). Une session qui aurait avancé pendant que le regard arrive aurait déjà commencé sans personne, et l'observation serait décalée d'un nombre inconnu de ticks.

Le Launcher organise aussi le travail en niveaux, et cette hiérarchie sépare deux unités souvent confondues. L'unité d'échec est le run : il échoue, il se reprend. L'unité de partage est la campagne : elle se scelle, elle se rejoue. Entre les deux, la session tient la continuité d'une pile démarrée, avec ses journaux. Confondre ces niveaux coûte cher : une campagne perdue pour un run raté, ou rien à partager tant que tout n'est pas fini.

| Composant | V1 | V2 à la date de cette édition | Frontière à préserver |
| :-- | :-- | :-- | :-- |
| SYNE | monde et cognition | cognition couplée ; le monde a été extrait | ne pas présenter les anciennes tables SYNE comme l'état physique |
| PRISM | représentation Unreal, via PRISM-LDK | monde .NET autoritaire, rendu facultatif | le viewer ne fait pas avancer le monde |
| ECHOS | ingestion et analyse des flux SYNE | ingestion PRISM branchée, analyse par run | une métrique n'est pas une preuve |
| Launcher | orchestration et archivage V1 | session V2 pilotée | un manifeste n'est pas une intégration |

Les versions de cette date se lisent à leur source : contrat SYNE↔PRISM 1.2.0 (`docs/prism/CONTRAT-VERSIONS.md`), SYNE 0.19.0 (`syne/component.json`), hôte PRISM 2.0.0-preview.1 (`prism/component.json`), lus le 12 décembre 2026.

## 6.4 Les quatre interdits

La topologie tient en quatre phrases, et chacune interdit une tentation précise.

**Le moteur ne peut pas être mis en scène.** Une simulation qui préparerait un événement pour l'écran produirait du récit, pas un phénomène. C'est ce qui interdit les scripts de scénario, et donc ce qui rend la question instruisible.

**L'analyse ne peut pas altérer le monde.** Un observatoire qui écrirait dans le monde modifierait le phénomène qu'il décrit. C'est la règle la plus facile à enfreindre sans le voir : une métrique qui « corrige » une valeur aberrante rend la série plus lisse et la mesure fausse.

**La scène ne peut pas décider.** Le rendu affiche un état, il ne le produit pas. Un viewer qui ferait avancer le monde serait une seconde autorité, et deux autorités ne se départagent pas.

**L'archive ne peut pas relayer.** Un outil d'archivage qui transmettrait des messages deviendrait un composant du système, sans contrat ni traçabilité. Il archive, il rejoue, il ne relaie pas.

Ces quatre interdits ont une contrepartie utile : chacun rend une erreur attribuable. Si une trajectoire diverge, je sais quel composant n'a pas pu en être la cause. Sans cette exclusion, un diagnostic devient une enquête sans bornes.

Les quatre interdits contraignent aussi l'écriture de ce texte, et c'est peut-être leur usage le plus utile au lecteur. Un chiffre lu dans le viewer ne peut pas être présenté comme une mesure du monde : c'est un affichage, avec sa cadence et ses arrondis. Un chiffre produit par l'analyse ne peut pas être présenté comme une observation directe : c'est un calcul sur un flux, avec ses hypothèses. Un chiffre tiré d'une archive ne peut pas être présenté comme l'état courant : c'est une trace, avec sa date. Ces trois règles suffisent à écarter la plupart des affirmations fausses que produit ce genre de projet, y compris les plus séduisantes, celles qui mélangent une belle image et un nombre réel.

Il reste une tentation que les interdits ne couvrent pas, et il faut la nommer : le commentaire. Une trace exacte accompagnée d'une phrase qui la surinterprète est plus dangereuse qu'une trace fausse, parce qu'elle est crédible. C'est pourquoi chaque chapitre sépare le fait, l'interprétation et l'hypothèse, et pourquoi la frontière entre les trois est vérifiée à la relecture, pas seulement à l'écriture.

## 6.5 La bascule de la V2 : le monde change de propriétaire

Le fait central de cette édition est une extraction. En V1, SYNE détenait le monde et la cognition ; PRISM le représentait. En V2, les systèmes physiques vivent dans PRISM, et `Simulation.Core` ne contient plus aucune classe de monde : `PrismWorldAdapter` est la seule implémentation de `IWorld` et se borne à refléter l'état observé (source : `docs/prism/RESPONSIBILITIES.md`, § 4).

Cette extraction est ce qui rend la cognition lisible. Tant que le moteur tenait le monde et décidait, la trace d'une décision se perdait dans la géométrie. Depuis, une commande sort, une observation revient, et la chaîne est courte.

La bascule a un coût de vocabulaire, et il faut le dire. Un texte qui attribue le monde à SYNE décrit la V1 ; un texte qui l'attribue à PRISM décrit la V2. Les deux se lisent encore, mais pas dans la même phrase. C'est pourquoi chaque chapitre de composant commence par nommer sa version.

Ce que l'extraction a retiré concrètement, et qui explique la nouvelle forme des chapitres suivants : la recherche de chemin locale a disparu, le chemin est calculé par PRISM sur une commande de déplacement ; la perception géométrique a disparu, les observations arrivent par le flux et s'intègrent à la mémoire ; les gisements et les stocks de ressources ont disparu, remplacés par des objets, des inventaires et des conteneurs ; la saison est devenue un événement, et non plus un calcul local ; le point de reprise est devenu cognitif, accompagné d'une référence de monde au lieu d'une copie du monde (source : `docs/prism/RESPONSIBILITIES.md`, § 4).

La conséquence pour le lecteur est simple à énoncer, et facile à oublier. Un chapitre qui décrirait un agent calculant son chemin, ou comptant les réserves d'une carte locale, décrirait la V1. Un chapitre exact aujourd'hui parle de commandes émises, d'observations reçues et de croyances révisées. La même phrase ne peut pas servir aux deux périodes.

## 6.6 Les outils n'ont pas d'autorité

Trois objets ont changé de statut à la date de cette édition, et une phrase qui les décrirait comme avant serait fausse.

**L'émulateur de contrats de la V1 n'existe plus.** Il servait à développer les clients Unreal sans lancer le moteur complet ; il a été retiré le 12 décembre 2026 (source : `docs/reviews/REV-62-RETRAIT-SYNE-MOCK-2026-12-12.md`). Pour développer PRISM seul, le remplaçant est `Prism.Bots`, un ensemble de bots déterministes, qui joue dans le vrai monde au lieu d'imiter un contrat.

**Les paquets Unreal ne sont plus distribués.** Les paquets PRISM pour Windows et Linux et l'entrée `prism-ldk` ont été retirés le 12 décembre 2026 ; les publications sont désormais des binaires .NET autonomes, l'hôte et le viewer (source : `docs/prism/RESPONSIBILITIES.md`, § 5). PRISM V1 reste un fait historique documenté, et son rendu n'est plus une pièce livrée.

**L'installateur, lui, existe.** Il installe la release sur Windows et Linux, propose les composants, vérifie l'environnement et permet la désinstallation. Son périmètre est décrit par son manifeste, `installer/build/components.json`, qui fait foi sur ce qui est obligatoire et ce qui est facultatif.

Dans les trois cas, la règle est la même : un outil sert, il ne prouve rien. Un bot ne remplace pas une campagne, un paquet ne remplace pas une mesure, un installateur ne remplace pas une recette d'installation sur machine propre, qui reste ouverte à cette date.

## 6.7 Ce que la découpe ne protège pas

La séparation empêche quatre tricheries, elle n'empêche pas toutes les erreurs. Trois exemples, tous constatés dans le dépôt, valent mieux qu'un avertissement général.

Le premier est une frontière qui existe sur le papier et pas dans les faits. Le noyau PRISM stocke des règles d'accès qui portent un type de groupe, mais l'hôte ne fournit jamais l'appartenance : la phase de perception transmet une appartenance nulle, et ces règles sont donc stockées et inertes. Seuls les droits par agent s'appliquent (source : `docs/prism/RESPONSIBILITIES.md`, § 2, constat du 10 décembre 2026). Une découpe propre ne garantit pas qu'un mécanisme annoncé soit actif ; il faut le vérifier.

Le deuxième est la confusion entre un manifeste et une intégration. Un composant qui déclare ses points d'accès n'est pas un composant raccordé.

Le cas est instructif, parce qu'il a été corrigé en deux temps. Le manifeste de PRISM déclarait un type et des capacités qui ne satisfaisaient pas les exigences du Launcher, et le composant restait donc verrouillé : une déclaration incomplète suffisait à bloquer une pile. Depuis, le manifeste déclare son type, son rattachement et ses capacités de flux et de cadence, et le Launcher ne refuse plus PRISM. Puis le paquet a appris à porter la référence du monde, avec l'empreinte du contenu, la graine et le pack, et le Launcher a appris à ordonner les démarrages selon les besoins déclarés, à transmettre l'adresse du producteur au consommateur, et à refuser un consommateur sans producteur (source : `docs/governance/LIVEX-CURRENT-STATUS.md`).

Ce qui reste ouvert est nommé, et ce n'est pas un détail : la recette d'installation sur machine propre n'est pas faite. Une pile qui démarre sur la machine de son auteur n'a pas encore prouvé qu'elle démarre ailleurs, et aucun chapitre ne peut présenter cette preuve comme acquise.

Le troisième est la tentation de lire une absence comme un résultat. Une ACL inerte, une ingestion branchée mais pas encore analysée, un viewer livré mais pas encore piloté depuis le Launcher à une date antérieure : chacun de ces états se décrit, et aucun ne se résume par « ça marche ».

## 6.8 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré que la découpe du projet n'est pas arbitraire : elle répond, composant par composant, au risque de tricher avec la question. Il a posé la distinction entre lois et consignes, attribué les quatre responsabilités à leurs titulaires de la V2, nommé les quatre interdits, et signalé trois endroits où la séparation ne protège pas.

Une dernière remarque, qui vaut pour tous les chapitres de composant. La découpe ne rend pas le texte plus simple à écrire, elle le rend plus honnête. Chaque affirmation doit nommer son composant, sa version et sa source, et cette contrainte ralentit la phrase. En échange, une erreur reste localisée : elle a un propriétaire, une date et une preuve à consulter. C'est ce que je cherche dans un texte technique, et c'est ce que je demande au lecteur d'exiger de moi.

La partie II ouvre le monde. Le chapitre 7 commence par la terre et son métabolisme : l'espace, les ressources, les obstacles et les rythmes, avant les habitants et leur cognition.

## 6.9 Ce que ce chapitre ne permet pas encore de conclure

- Il ne prouve pas que la découpe suffise à rendre la question décidable. Elle rend les causes attribuables, ce qui est une condition, pas une réponse.
- Il n'établit pas que chaque frontière soit tenue dans le code à cette date. Deux exemples du dépôt montrent le contraire, et la vérification est un travail continu.
- Il ne garantit pas que quatre responsabilités restent le bon nombre. Une cinquième pourrait apparaître, par exemple pour la provenance des sources, et le texte devrait alors changer de forme.
- Il ne dit rien des performances de l'ensemble, qui restent le point faible de la version décrite.
