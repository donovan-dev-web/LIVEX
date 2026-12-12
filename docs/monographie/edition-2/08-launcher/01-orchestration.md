> **Brouillon de l'édition 2 — non figé.** Ce texte prépare la prochaine édition ; il n'est pas publié et ne remplace pas le chapitre de l'édition datée. Les valeurs citées se lisent à la source indiquée ; celles que la revue technique déplace encore seront arrêtées à sa clôture.

# Launcher I. Orchestration, supervision et session

Un monde, un observatoire et une scène ne forment pas encore une pile praticable. Il manque un chef d'orchestre qui les lance, les surveille et les arrête proprement, sans s'immiscer dans leurs échanges. Ce chapitre décrit le Launcher : ses couches, ses frontières, sa supervision et sa façon de tenir une session.

Le Launcher est peut-être le composant le plus facile à mal comprendre. On pourrait le croire central, puisqu'il pilote tout : ce serait une erreur. Il est périphérique au flux de données, même s'il est central au flux de commandement. Il ordonne le début et la fin, il n'achemine pas le milieu.

**Pourquoi ce chapitre importe pour la question directrice.** Un chef d'orchestre ne joue pas des instruments : il donne le départ et l'arrêt. Le Launcher compte parce qu'il transforme une intention (« comparer ces configurations ») en suite d'opérations reproductibles. C'est par lui qu'une émergence observée devient une expérience répétable, et non un moment unique.

## 1. Une application de bureau en couches strictes

Le Launcher est organisé en couches, et chaque couche ne connaît que celle qui la suit : présentation, application, domaine, infrastructure. La dépendance est strictement descendante.

Cette contrainte n'est pas décorative. Elle garantit qu'une vue ne décide rien, qu'un cas d'usage ne connaît pas le disque, et que le domaine peut être testé sans interface. C'est ce qui permet de parler d'orchestration sans parler d'écran.

## 2. Deux générations de session

L'édition précédente décrivait un Launcher qui orchestre la V1 et laisse la V2 « à raccorder ». Ce n'est plus le cadre. Le Launcher pilote deux générations de session, et le livre doit les distinguer.

- **La session V1** : SYNE en mode autonome, ECHOS pour l'analyse, l'archive au format de campagne. C'est le mode historique, toujours disponible.
- **La session V2** : l'hôte PRISM porte le monde, SYNE porte la cognition, ECHOS observe, et le viewer lit. Le Launcher propose deux modes, Hôte et Viewer, et relaie les ordres de contrôle à l'hôte.

Dans les deux cas, une règle tient : **le Launcher ne devient jamais l'autorité du monde**. Il ordonne ; l'hôte exécute. Une pile démarrée ne produit aucun tick avant l'ordre de départ, et c'est précisément ce qui rend une session reproductible : le moment zéro est un acte, pas un hasard.

## 3. Superviser sans posséder

Le Launcher observe la santé de ce qu'il a lancé : processus vivants, ports ouverts, flux qui avancent, composants qui répondent. Il agrège cette santé et la présente. Il ne corrige pas l'état du monde, il ne rejoue pas une commande à la place d'un composant.

Cette discipline a un coût : quand un composant tombe, la session s'arrête au lieu de se réparer toute seule. Le projet assume ce choix. Une pile qui se répare en silence produit des runs dont personne ne sait plus ce qui s'est passé.

La supervision se lit à plusieurs niveaux, du processus au run. Le livre n'en donne pas la liste exhaustive ici : elle est décrite dans `docs/launcher/OBSERVABILITY.md`, et elle évolue avec les composants.

## 4. Campagnes, sessions et paquets

Le Launcher sépare trois choses que l'on confond souvent.

- Une **session** est une exécution lancée et observée : une pile, ses runs, ses journaux.
- Une **campagne** est un ensemble de runs avec leurs graines et leurs paramètres, dans le cadre d'une expérience. Elle peut vivre sur plusieurs sessions.
- Un **paquet `.livexp`** porte la campagne : vivant pendant l'exécution, scellé à la fin.

Cette séparation est ce qui permet de reprendre un run raté sans perdre la campagne, et de partager une campagne terminée sans partager une machine. Elle explique aussi pourquoi le format du paquet est un contrat à part entière, et non un détail de stockage.

## 5. Le déploiement existe

L'édition précédente décrivait un installateur à l'état de spécification. Ce n'est plus vrai : l'installateur livre la release sur Windows et Linux, propose les composants selon leur manifeste, vérifie l'environnement et permet la désinstallation.

Le Launcher en dépend pour une raison simple : il détecte les composants par leur manifeste. Une installation incomplète se voit à la détection, pas au premier plantage. C'est un choix de conception : l'erreur doit apparaître au moment où on peut encore la corriger.

## 6. Ce que ce chapitre apporte à la question directrice

Le Launcher ne produit aucune donnée scientifique. Il rend possible une question reproductible : la même pile, la même graine, le même départ, la même trajectoire. Sans lui, chaque observation resterait un événement ; avec lui, elle devient une campagne que l'on peut rejouer et comparer.

Le chapitre suivant entre dans le format de cette campagne, et dans ce qu'un paquet scellé garantit — et ne garantit pas.
