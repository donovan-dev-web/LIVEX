# Chapitre 18. Le Launcher : orchestrer sans relayer

Un monde, un observatoire et un visualiseur ne forment pas encore une pile praticable. Il manque un chef d'orchestre qui les lance, les surveille et les arrête proprement, sans s'immiscer dans leurs échanges. Ce chapitre décrit le Launcher : ses couches, ses frontières, sa supervision et son plan de communication.

Le Launcher est peut-être le composant le plus facile à mal comprendre. Je pourrais le croire central, puisqu'il commande tout : ce serait une erreur. Le Launcher est périphérique au flux de données, même s'il est central au flux de commandement. Il ordonne le début et la fin, il n'achemine pas le milieu. Comprendre cette nuance, c'est comprendre pourquoi l'architecture résiste à la panne d'un seul composant.

**Pourquoi ce chapitre compte pour la question directrice.** Un chef d'orchestre ne joue pas des instruments : il donne le départ et l'arrêt, sans s'installer dans le son. Le Launcher est ce chef d'orchestre. Il compte pour la question parce que c'est lui qui transforme une intention, comparer ces configurations, en suite d'opérations reproductibles : par lui, une émergence observée devient une expérience répétable, et non un moment unique. Sa discipline, commander sans posséder, superviser sans dégrader, est ce qui permet d'étudier la question à l'échelle d'une campagne.

## 18.1 Une application de bureau en couches strictes

Le Launcher est organisé en couches, et chaque couche ne connaît que celle qui la suit. La dépendance est strictement descendante.

La couche **présentation** porte les fenêtres et la mise en page. La couche **application** valide les intentions : démarrer, arrêter, suspendre. La couche **domaine** porte les règles d'orchestration, le modèle de campagne, le modèle de paquet et la santé agrégée. La couche **infrastructure** apporte les processus, le réseau, les fichiers et les horloges, par des interfaces déclarées dans le domaine.

Une règle est nette : le domaine ne référence jamais le cadre d'interface, ni les types de processus, ni les chemins de fichiers. Ces dépendances sont introduites par l'infrastructure. Et le Launcher ne référence aucun assemblage du monde, de l'observatoire ou du visualiseur : les composants sont des processus externes, pas des bibliothèques. Seul un assemblage de contrat de référence est autorisé, pour réutiliser les types sérialisés du contrat d'observation.

Cette règle d'indépendance garantit qu'un composant peut être remplacé sans recompiler le Launcher. Puisqu'il ne référence pas leurs assemblages, il ne dépend que de leurs contrats. Un composant peut changer d'implémentation interne, ou être réécrit dans un autre langage, tant que son contrat ne change pas. C'est aussi ce qui permet d'orchestrer un composant qui n'existe pas encore : l'installateur sera un exécutable à lancer, sans que le Launcher en connaisse le code.

## 18.2 Les deux frontières

La distinction la plus importante de l'architecture sépare deux frontières.

La **frontière de contrôle** couvre le démarrage, l'arrêt, la suspension, la configuration, les requêtes d'état et les requêtes d'analyse. Le Launcher y intervient pleinement. La **frontière de données** couvre les instantanés, les changements, les événements, les résultats d'analyse et les rapports. Le Launcher n'y touche qu'en bordure, pour l'archivage, jamais pour relayer.

Trois conséquences en découlent. Le Launcher ne dégrade jamais un composant : si l'analyse est indisponible, il signale l'absence au lieu de la remplacer par une lecture approximative. Il ne devient jamais propriétaire de l'état simulé : il détient des références et des empreintes, pas une copie du monde. Il ne dégrade jamais la mesure : il transporte, date, rattache et archive un résultat, sans l'interpréter.

Cette notion de non-dégradation est plus profonde qu'elle n'en a l'air. Il serait tentant, lorsqu'un composant est indisponible, de compenser : estimer une métrique manquante, reconstruire un état par interpolation. Le Launcher s'interdit cette compensation. Une absence reste une absence, elle est signalée, jamais comblée. C'est la même règle que l'observatoire applique à ses trous, portée à l'échelle de l'orchestration.

## 18.3 Le modèle de concurrence

Le Launcher est un processus de bureau événementiel. Il n'exécute aucun calcul scientifique. Quatre unités le composent : le fil d'interface, mono-thread et asynchrone ; une boucle d'orchestration en tâche de fond unique ; un pool de supervision pour le sondage et la collecte ; et une tâche séquentielle dédiée à l'écriture du paquet.

Quatre règles garantissent la robustesse. Une seule séquence d'orchestration, afin qu'une action de l'utilisateur n'entre pas en conflit avec une réaction automatique. Aucune attente bloquante sur l'interface, afin qu'un composant figé ne fige pas la fenêtre. Une écriture de paquet sérialisée, sans accès concurrent au fichier. Une annulation coopérative, propagée par jeton, jamais par terminaison forcée d'un fil.

Ces règles répondent à des situations concrètes. Un composant qui se fige ne doit pas geler l'interface. Un utilisateur qui annule ne doit pas laisser un paquet à moitié écrit. Une reprise automatique ne doit pas entrer en conflit avec une action manuelle. Ces contraintes sont techniques, mais leur effet est visible : l'application reste réactive quand un composant se comporte mal.

## 18.4 La supervision à six niveaux

Superviser une pile, c'est l'observer à plusieurs échelles. Le Launcher distingue six niveaux emboîtés.

| Niveau | Objet |
| :-- | :-- |
| L0 | la machine : processeur, mémoire, disque, réseau |
| L1 | le processus : identifiant, disponibilité, mémoire, redémarrages |
| L2 | le service : disponibilité, latence, erreurs, connexions |
| L3 | la simulation : tick, cadence, entités, événements par seconde |
| L4 | la campagne : progression, échecs, durée médiane |
| L5 | l'ensemble : santé agrégée, alertes actives |

Un niveau supérieur se compose des niveaux inférieurs ; aucun ne duplique une mesure. Le niveau de simulation se nourrit du flux existant, sans ouvrir un second canal : la supervision ne crée pas de trafic supplémentaire dans un monde qu'elle observe.

Trois exigences structurent cette supervision. Elle ne modifie jamais le résultat d'une simulation : aucune métrique ne consomme le générateur aléatoire et ne conditionne la logique simulée. Elle est légère par défaut : aucune dépendance obligatoire à un outil de supervision externe, ces outils restant des exports optionnels. Et le contrat est identique pour tous les composants, sans exception.

La première exigence mérite d'être rappelée : aucune métrique consommée par la supervision n'entre dans la simulation. Un compteur de latence, un taux d'occupation mémoire, un nombre de redémarrages sont des informations sur le système, pas des entrées du système. Les mêler au générateur ou à la logique simulée introduirait une dépendance invisible entre l'observation et le phénomène.

## 18.5 Les états d'un composant

Neuf états décrivent un composant, et deux distinctions évitent les confusions les plus fréquentes.

| État | Signification |
| :-- | :-- |
| Non installé | absent du poste |
| Arrêté | installé, non lancé |
| Démarrage | lancement en cours |
| Actif | processus vivant, service répondant, critères satisfaits |
| Dégradé | processus et service répondent, mais un critère est hors seuil |
| Injoignable | processus vivant, mais la sonde échoue ou le tick est figé |
| Arrêt en cours | arrêt demandé |
| Échec | terminaison anormale |
| Inconnu | pas d'information |

**Dégradé n'est pas injoignable.** Un composant dégradé répond encore : sa cadence est trop basse, ou un client attendu s'est absenté. Un composant injoignable est vivant mais ne répond plus. La différence détermine la réaction : j'attends un composant dégradé, j'interviens sur un composant injoignable.

**Un tick figé en pause n'est pas un blocage.** Le moteur peut être légitimement suspendu. La détection de blocage ne s'applique donc que lorsque la simulation se déclare en cours : un run est déclaré bloqué si le tick n'avance plus pendant une durée de garde, alors que l'état est en cours. Cette règle évite l'alerte la plus stupide possible, signaler comme panne un monde volontairement mis en pause.

**« Connecté » n'est pas un état.** C'est une relation entre deux composants : « l'observatoire est connecté au moteur » décrit un lien, et s'affiche comme attribut de ce lien, jamais comme l'état de l'un des deux. Confondre les deux rendrait deux problèmes distincts illisibles : un service en panne, et un lien rompu entre deux services sains.

## 18.6 La règle d'agrégation

Chaque composant porte un poids selon le profil actif, requis ou optionnel.

| Situation | État global |
| :-- | :-- |
| Tous les composants requis actifs, aucun optionnel en échec | sain |
| Un composant requis dégradé, ou un optionnel en échec ou injoignable | dégradé |
| Un composant requis en échec, injoignable ou arrêté alors que le profil l'exige | hors service |
| Aucun composant démarré | inactif |

L'état global suit le composant requis le plus dégradé : pour les optionnels, seuls l'échec et l'injoignabilité comptent. La règle n'est pas symétrique, et c'est voulu : le visualiseur peut être indisponible sans empêcher une campagne d'analyse de produire des résultats, alors qu'un moteur absent rend la campagne impossible. Un optionnel simplement dégradé ne fait donc pas basculer l'état global : la pile reste saine, et l'anomalie s'affiche sur le composant qui la porte.

L'état global affiche toujours sa cause principale : non pas « dégradé », mais « dégradé, moteur, cadence de tick basse ». Un état sans cause oblige l'utilisateur à enquêter, ce qui est exactement le travail qu'un tableau de bord doit épargner.

## 18.7 Le contrat de santé

Chaque composant expose, sur son point de contrôle, cinq points d'entrée.

| Point d'entrée | Sémantique |
| :-- | :-- |
| vivacité | le processus est vivant |
| disponibilité | prêt à travailler |
| détail | détail par sous-vérification, avec durée |
| information | identifiant, version, version de protocole, compilation, plateforme, graine courante |
| métriques | métriques du composant, en texte ou en JSON |

Le détail de santé est une liste de vérifications nommées, chacune avec son statut et sa durée. Une réponse utile ressemble à : processus sain, interface saine, progression du tick dégradée avec le message « cadence en dessous du seuil ». Le message est ce qui permet d'agir ; le statut seul ne suffit pas.

Le point d'information joue un rôle particulier pour la mesure : il publie la version de protocole, la graine courante et le monde chargé. C'est ce qui permet de vérifier après coup qu'une comparaison entre deux runs portait bien sur la même version et la même graine. La condition de reproductibilité est ainsi exposée comme un service, et non comme une convention.

Être prêt a un sens différent selon le composant. Pour le moteur, être prêt signifie que l'interface de contrôle écoute et qu'un monde est chargé ou chargeable. Pour l'observatoire, être prêt signifie que son interface d'analyse répond ; sa connexion au moteur est un état de lien, non une condition de disponibilité, car un observatoire sans flux reste un observatoire. Pour le visualiseur, la question est explicitement en attente : la spécification de supervision ne tranche pas ce que « prêt » veut dire pour un client de rendu.

## 18.8 Nommer les métriques

Les métriques suivent une convention unique : un préfixe de projet, le composant, le nom de la mesure et l'unité. Les étiquettes sont volontairement restreintes : instance, expérience, run, composant.

Une interdiction mérite d'être citée telle quelle : aucune étiquette par entité. Une étiquette qui prendrait pour valeur l'identifiant d'une entité produirait un nombre de séries égal au nombre d'entités, multiplié par le nombre de métriques. À mille entités, la collecte s'effondre. Ce n'est pas une limite technique anodine, c'est une contrainte de conception : je supervise un système par ses grandeurs agrégées, pas par ses individus. Les individus sont dans les traces, qui n'ont ni la même structure ni le même coût.

## 18.9 Journaux, corrélation, innocuité

Deux exigences complètent la collecte. Les journaux doivent être corrélables : un même identifiant permet de relier une entrée d'un composant à celle d'un autre, et de rattacher une ligne au run et à la campagne en cours. Sans corrélation, un incident multi-composants devient une énigme.

Et la supervision doit être innocue : son coût en temps et en volume reste borné, et elle n'introduit aucun tirage dans le moteur. C'est la même règle que pour la mesure analytique : observer n'est acceptable que si l'observation ne change pas ce qui est observé.

## 18.10 Le plan de communication

Le Launcher distingue le contrôle et les données. Le contrôle est faible en volume et centralisé : il passe par le Launcher. Les données sont volumineuses et directes : elles ne passent pas par lui.

Le trait commun est simple : le Launcher est sur le chemin de tout ce qu'il doit commander ou archiver, et sur le chemin d'aucun flux de données temps réel. C'est ce qui lui permet de commander sans devenir un goulot d'étranglement, et de rester hors du chemin critique de la simulation.

L'espace d'adressage interne du Launcher réserve une plage de ports, et les ports des composants restent configurables. Un port en dur serait une dépendance cachée : un poste où le port est occupé rendrait la pile inutilisable sans qu'aucun code ne soit fautif.

Ce plan de communication distingue le Launcher d'un courtier de messages. Un courtier est sur le chemin de toutes les données ; il peut les inspecter, les transformer, les rediriger, mais il devient un point de défaillance unique et un goulot d'étranglement. Le Launcher, lui, est un orchestrateur : il commande le début et la fin, et les données vont directement du producteur au consommateur. Si le Launcher s'arrêtait au milieu d'un run, la simulation continuerait de produire ses instantanés vers l'analyse et le visualiseur ; seul le commandement serait interrompu.

## 18.11 Blocage et sécurité

Deux sujets complètent l'orchestration. La détection de blocage : un run est déclaré bloqué si le tick n'avance pas pendant un délai donné alors que la simulation est en cours. La sécurité : le Launcher ne fait pas d'hypothèse sur la confiance des entrées, les chemins de paquet sont validés, et les ports sont vérifiés avant usage.

La détection de blocage est un garde-fou, non un diagnostic. Elle indique qu'un run ne progresse plus, sans prétendre dire pourquoi. La cause peut être un composant figé, une ressource saturée, un verrou. Le Launcher alerte, et l'humain diagnostique. Cette répartition est cohérente avec le reste du système : le Launcher signale l'anomalie, il n'invente pas l'explication.

## 18.12 Le déploiement

Le Launcher est distribué comme une application de bureau autonome, sans installation de langage ni de base de données. La version 0.1 cible Windows et Linux ; macOS n'est pas prévu. Il ne s'installe pas comme service et ne s'exécute pas dans un conteneur : il suppose un poste de travail, une session interactive et un système de fichiers local.

Ce choix découle du rôle : le Launcher est un poste de commandement, non un service d'arrière-plan. Il suppose un humain devant l'écran. Un utilisateur qui voudrait le faire tourner sur un serveur sans écran se tromperait de composant : la production scientifique se fait par des scripts de campagne, pas par l'interface.

## 18.13 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré comment orchestrer une pile sans la confondre : couches strictes, deux frontières, supervision à six niveaux, plan de communication où le contrôle est centralisé et les données sont directes. C'est ce qui permet de poser la question à l'échelle d'une campagne, sans dégrader ni la simulation, ni l'analyse, ni le visualiseur.

Et c'est ce qui autorise à dire d'une observation qu'elle est valide : le monde a tourné jusqu'au tick annoncé, avec la version et la graine annoncées, sans incident silencieux. Une structure observée dans ces conditions peut être discutée ; une structure observée sur un run interrompu ne peut pas.

## 18.14 Ce que ce chapitre ne permet pas encore de conclure

- La durée de garde de la détection de blocage est à calibrer selon la durée de tick attendue ; sa valeur n'est pas fixée.
- Le contrat de santé suppose une exposition par composant, ce qui n'est pas confirmé pour le visualiseur.
- La supervision prouve qu'un run s'est déroulé, non que ses résultats sont intéressants.
- Aucune validation à l'échelle n'a été faite sur des campagnes longues : le coût réel de la collecte sur plusieurs heures reste à mesurer.
- Ce chapitre ne décrit pas les campagnes ni le paquet de session, qui font l'objet du chapitre suivant.
