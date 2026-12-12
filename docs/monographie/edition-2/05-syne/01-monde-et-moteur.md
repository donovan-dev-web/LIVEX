> **Brouillon de l'édition 2 — non figé.** Ce texte prépare la prochaine édition ; il n'est pas publié et ne remplace pas le chapitre de l'édition datée. Les valeurs citées se lisent à la source indiquée ; celles que la revue technique déplace encore seront arrêtées à sa clôture.

# SYNE I. La terre, et ce qu'il en reste dans le moteur

Avant les agents, la terre. Ce chapitre a longtemps décrit un monde contenu dans SYNE : un plan continu, des réserves qui respirent, une géographie qui résiste. Ce monde a existé, et il existe encore comme mode historique. Il n'est plus le monde de LIVEX.

L'édition précédente ouvrait donc la partie sur une description qui n'était déjà plus l'état du projet. Ce chapitre commence par le dire, puis raconte deux choses : ce que le monde était, et ce qu'il est devenu.

## 1. Ce que le monde était

Dans le mode autonome de la V1, SYNE tenait tout : le terrain, les obstacles, les réserves de nourriture et d'eau, le bois, le minerai, les saisons, les déplacements et les décisions. Le monde était une grille logique, sans relief ni matière. Les réserves étaient globales.

Cette description n'est pas fausse ; elle est datée. Elle décrit un moteur qui devait tout porter pour qu'un agent puisse exister. C'est cette charge qui a fini par poser problème : quand le même code contient le monde et la cognition, on ne sait plus ce qui produit un comportement. Le monde contraint, ou la décision obéit ?

Une remarque de méthode accompagne ce souvenir. Dans ce monde-là, les réserves étaient globales et le coût de déplacement forfaitaire : agrandir la carte ne changeait pas l'économie de survie, seulement la densité des rencontres. Ce n'était pas un défaut caché, c'était une propriété du modèle. Elle explique pourquoi la V2 a dû changer autre chose que la taille du terrain.

## 2. Ce que le monde est devenu

En V2, la terre appartient à PRISM. Le monde est un espace voxel borné : des colonnes, une altitude, des couches décrites par des données. La matière est physique. Les ressources sont des objets, posés dans le monde, transportables, stockables, transformables. Un arbre n'est pas une réserve qui se régénère dans une variable : c'est un bloc qu'on abat, un bois qu'on porte, une planche qu'on fabrique.

Ce changement n'est pas cosmétique. Il déplace la nature des décisions. Dans la V1, un agent « allait chercher » : la réserve était partout et nulle part. Dans la V2, il doit savoir où sont les choses, s'y rendre, revenir, stocker, et parfois coopérer pour tenir une chaîne de production. La contrainte n'est plus un chiffre qui monte et descend ; c'est une distance, un outil, une recette.

C'est là que le filtre du chapitre précédent devient visible. PRISM pose des lois : la matière coûte, l'espace résiste, une action échoue si l'outil manque. PRISM offre des capacités : prendre, porter, fabriquer, construire. Il ne dit jamais à un agent de s'installer près d'un gisement, ni de partager sa récolte. Si un groupe se forme autour d'une carrière, c'est une observation, pas une règle.

## 3. Ce que SYNE garde

SYNE ne perd pas le monde : il perd la propriété du monde. Il garde ce qui fait une cognition.

- **La perception locale.** Un agent ne voit qu'une partie de l'espace autour de lui. L'information imparfaite reste le moteur de la diversité, de l'erreur et de l'exploration.
- **Les croyances.** Ce qu'un agent croit du monde est une mémoire datée, pas une lecture directe de l'état physique.
- **Les besoins et l'énergie.** L'action coûte, et cette économie reste dans la cognition.
- **La décision.** Le choix d'agir, d'attendre, de parler ou de renoncer appartient à l'agent.

Le couplage se fait par un contrat : PRISM publie des observations, SYNE produit des intentions, PRISM exécute ou refuse. Un refus n'est pas une panne : c'est une information que l'agent doit apprendre à traiter, comme un obstacle ou une ressource absente.

## 4. Les rythmes du monde ne sont pas des consignes

Trois mécanismes rythment le monde sans le gouverner, et le livre doit les présenter ainsi.

- **Les saisons.** Un cycle régulier module la production. Aucun agent ne « sait » qu'une saison change ; il constate que le monde produit plus ou moins.
- **Les territoires.** Une zone où des présences sont constatées autour d'un point. Ce n'est pas une frontière négociée, ni une propriété revendiquée : c'est une mesure de présence.
- **Les livres et le savoir.** Un livre fige un savoir à un instant ; on peut l'écrire, le lire, compter les lecteurs. Qu'une idée se transmette est une autre affaire, et le livre ne le dira pas avant de pouvoir le mesurer.

Certains de ces mécanismes sont livrés et désactivés par défaut, pour ne pas altérer la trajectoire de référence. Un mécanisme présent mais éteint n'est pas une capacité du monde : c'est une réserve de conception, et le chapitre des modules éteints en donne l'état exact.

## 5. Ce que ce chapitre ne peut pas encore écrire

Le monde de la V2 est mesurable, mais ses mesures ne sont pas arrêtées. Les coûts de tick, les empreintes de génération et les relevés de campagne se lisent dans `docs/prism/PERFORMANCE.md` et dans `docs/prism/benchmarks/` ; ils bougent encore avec la revue technique.

Le livre ne dira donc pas, dans cette édition, ce que le monde « coûte » ni ce qu'il « permet » en chiffres. Il dit ce qu'il est, ce qu'il exige, et où la preuve se trouve. Une édition datée qui annonce une valeur non arrêtée se trompe deux fois : sur la valeur, et sur sa propre méthode.

## 6. Ce que ce chapitre apporte à la question directrice

La question demande un environnement régi par des lois, où des agents autonomes produisent des structures non programmées. Ce chapitre a montré que le projet a déplacé le monde pour rendre cette exigence tenable : un monde qui appartient au moteur physique, une cognition qui n'y accède que par perception, et des contraintes qui se subissent au lieu de s'annoncer.

Le chapitre suivant entre dans la décision elle-même : comment un agent choisit, avec ce qu'il croit savoir d'un monde qu'il ne voit pas entièrement.
