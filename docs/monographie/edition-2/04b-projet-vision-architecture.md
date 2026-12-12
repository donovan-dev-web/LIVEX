> **Brouillon de l'édition 2 — non figé.** Ce texte prépare la prochaine édition ; il n'est pas publié et ne remplace pas le chapitre de l'édition datée. Les valeurs citées se lisent à la source indiquée ; celles que la revue technique déplace encore seront arrêtées à sa clôture.

# Chapitre 4b. Le projet : pour construire ainsi, vision et architecture

Pourquoi quatre composants plutôt qu'un seul programme ? Pourquoi séparer décider, mesurer, montrer et archiver ? Ce chapitre répond en partant de la question décomposée : chaque découpe existe pour empêcher une triche précise, et l'architecture est la forme visible de cette vigilance.

## 4b.1 La vision en une phrase

La vision tient en une phrase : **rendre observables les mécanismes à l'origine des comportements collectifs, en séparant le moteur de simulation, l'analyse et la représentation.**

Cette phrase porte plusieurs refus. LIVEX n'est pas un jeu (aucune boucle de divertissement n'est prescrite). Ce n'est pas une preuve d'intelligence. Ce n'est pas une société miniature. Ce n'est pas un moteur physique réaliste. Ce n'est pas une validation automatique : une mesure se lit avec sa provenance.

La communication du projet découle de cette vision : montrer comment le système est conçu, ce qu'il permet d'observer, ce qu'il ne permet pas d'affirmer. La narration publique suit le même cap que le livre.

## 4b.2 Le filtre : des lois et des capacités, jamais des consignes

Tout le projet tient sur une distinction que ce chapitre doit poser avant les autres.

Le monde **pose des lois** : l'espace a une forme, la matière a des coûts, le temps avance par ticks, une action réussit ou échoue. Le moteur **offre des capacités** : percevoir, se déplacer, prendre, fabriquer, parler. Il ne dit jamais *quoi faire*. Aucun script ne décide qu'un agent doit coopérer, se regrouper ou construire une frontière.

Cette règle n'est pas une préférence de style. C'est la condition de la question directrice. Dès qu'un comportement collectif est prescrit, l'observer ne prouve plus rien : on regarde le programme, pas le monde. Un chapitre qui laisse croire que LIVEX fabrique de la société par un réglage est faux, même si ses chiffres sont exacts.

La conséquence pratique est sévère, et elle traverse tout le livre. Les mécanismes collectifs existent comme **conditions** : des réserves qui s'épuisent, une perception locale, une communication imparfaite, des territoires constatés. Ils rendent certaines conduites possibles et d'autres coûteuses. Ils ne les ordonnent pas.

## 4b.3 Une autorité, une cognition, une observation, une orchestration

Les frontières du projet sont stables ; leur emplacement a changé avec la V2. Le texte doit nommer la version avant d'attribuer l'autorité du monde.

- **PRISM V2** possède l'état physique : matière, espace, temps physique, structures, journal du monde. Il exécute les commandes reçues et publie des observations. Le viewer est un client de lecture ; il ne fait jamais avancer la simulation.
- **SYNE** porte la cognition : besoins, croyances, mémoire, décision. Dans le couplage, il applique à ses croyances les observations de PRISM et produit les intentions des agents. Il reste aussi le moteur autonome de la V1, conservé comme mode historique.
- **ECHOS** mesure et conserve, sans écrire dans le monde. Il ingère le flux de la V1 et le flux de lecture de la V2 ; l'ingestion PRISM est branchée dans le cycle de production (`POST /ingest/prism`, voir `docs/ARCHITECTURE.md`).
- **Le Launcher** orchestre : il lance, supervise, archive. Il ne simule rien, n'analyse rien, ne décide rien.

| Composant | V1 | V2 | Frontière à préserver |
| :-- | :-- | :-- | :-- |
| SYNE | Monde et cognition | Cognition couplée ; le monde a été extrait | Ne pas présenter les anciennes tables SYNE comme l'état physique |
| PRISM | Représentation Unreal, via PRISM-LDK | Monde .NET autoritaire, rendu facultatif | Le viewer ne fait pas avancer le monde |
| ECHOS | Ingestion et analyse des flux SYNE | Ingestion PRISM branchée, analyse par run | Une métrique n'est pas une preuve |
| Launcher | Orchestration et archivage V1 | Session V2 pilotée | Un manifeste n'est pas une intégration |

L'extraction du monde hors de SYNE est achevée : les systèmes physiques vivent dans PRISM et `Simulation.Core` ne contient plus de classe de monde. Ce fait est le pivot de l'édition : la V1 décrivait un moteur qui tenait le monde et la cognition ; la V2 sépare les deux, et cette séparation est ce qui rend la cognition lisible.

La boucle couplée est reproductible et rejouée ; la session V2 se pilote depuis le Launcher, en modes Hôte et Viewer, et reste immobile jusqu'à l'ordre de départ. L'état daté de ces affirmations se lit dans `docs/governance/LIVEX-CURRENT-STATUS.md` et dans le registre des portes `docs/governance/PORTES-G0-G8.md`.

## 4b.4 Les niveaux du Launcher

Le Launcher n'est pas un bouton de démarrage. Il organise le travail en niveaux, du composant au paquet scellé, et cette organisation sépare deux unités que l'on confond souvent : l'unité d'échec et l'unité de partage.

| Niveau | Ce qu'il contient |
| :-- | :-- |
| Composant | un binaire et son manifeste |
| Service | un composant lancé et supervisé |
| Session | une pile démarrée, avec ses journaux |
| Run | une exécution reproductible |
| Campagne | une suite de runs avec ses graines et ses paramètres |
| Paquet `.livexp` | l'archive vivante, puis scellée |

Un run échoue et se reprend. Une campagne se partage et se rejoue. Une campagne peut vivre sur plusieurs sessions : c'est le Launcher qui tient cette continuité, pas le moteur.

## 4b.5 Les outils n'ont pas d'autorité

Le `syne-mock` est un serveur de développement. Il expose des routes compatibles avec les contrats de la V1 et permet de travailler une connexion sans lancer le moteur complet. Il ne reproduit pas fidèlement les décisions, le pathfinding ni les systèmes sociaux de SYNE. Ses sorties ne sont pas des résultats.

L'installateur, lui, existe : il installe la release sur Windows et Linux, propose les composants, vérifie l'environnement et permet la désinstallation. Son périmètre est décrit par son manifeste (`installer/build/components.json`), qui fait foi sur ce qui est obligatoire et ce qui est facultatif.

Dans les deux cas la règle est la même : un outil sert, il ne prouve rien. Le mock accélère le développement ; l'installateur rend la release utilisable. Ni l'un ni l'autre ne remplace une mesure.

## 4b.6 Ce que la découpe protège

La topologie « décider ici, mesurer là sans toucher, montrer ailleurs sans décider, archiver sans relayer » rend la question testable au lieu de la proclamer. Chaque composant protège les autres de leurs tentations. Le moteur ne peut pas être mis en scène. L'analyse ne peut pas altérer le monde. La scène ne peut pas décider. L'archive ne peut pas relayer.

C'est cette forme, et non une commodité d'ingénierie, qui donne au livre sa structure. La partie suivante vérifie, composant par composant, que la protection tient — et le premier chapitre commence par la terre, parce que c'est elle qui a changé de propriétaire.
