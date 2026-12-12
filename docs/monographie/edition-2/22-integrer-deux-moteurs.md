# Chapitre 22. Intégrer deux moteurs sans confondre leurs rôles

Un monde V2 n'est plus le seul travail d'un moteur. PRISM fait avancer le monde physique ; SYNE conserve la cognition des entités et leurs décisions. Pour qu'ils forment une simulation unique, ils doivent partager l'ordre du temps, des identifiants, des commandes et des observations. Les contrats rendent cette frontière vérifiable.

**Pourquoi ce chapitre compte pour la question directrice.** La question demande des entités autonomes dans un environnement régi par des lois. Une autonomie qui vivrait dans le même processus que le monde ne serait pas une autonomie : le décideur pourrait modifier la loi qui le contraint. Le couplage de deux moteurs séparés est ce qui rend la contrainte extérieure réelle, et donc la question testable.

## 22.1 Deux propriétaires, un seul temps

La règle de propriété est simple et elle gouverne tout le chapitre. PRISM est propriétaire de l'état physique : terrain, objets, contenants, stocks, constructions. SYNE est propriétaire de l'état cognitif : besoins, croyances, mémoire, confiance, intentions. Aucun des deux ne possède ce que l'autre détient.

Cette séparation n'est pas une préférence d'architecture, c'est une condition de lecture des résultats. Une entité qui se trompe sur la position d'un gisement ne peut pas corriger le monde pour rendre sa croyance vraie : elle envoie une commande, le monde l'accepte ou la refuse, et le refus devient une observation. Une croyance fausse se paie donc en déplacements et en énergie, jamais en correction silencieuse.

Une conséquence suit, et je la pose avant les mécanismes : un run couplé et un run autonome ne sont pas la même chose, même avec la même graine et la même configuration. Le premier fait décider une cognition sur un monde qu'elle ne possède pas ; le second fait décider une cognition sur un monde qu'elle portait. Toute affirmation sur un run doit donc nommer son contexte. Les chapitres qui suivent y reviennent, et le chapitre 25 en fait une règle de lecture des résultats.

## 22.2 La boucle couplée telle qu'elle est livrée

La boucle livrée tient en cinq pièces, et chacune a un rôle borné.

Le client de simulation prépare et contrôle l'hôte du monde : préparation, démarrage, avance d'un tick, arrêt. Le client de flux de lecture lit le flux, vérifie les versions et les séquences, et sait se resynchroniser sur un instantané complet lorsqu'il détecte un trou. Le convertisseur d'observations traduit les observations physiques en observations cognitives : une position, un bloc, un objet deviennent une perception utilisable par la cognition. La chaîne de traitement cognitive applique ces observations aux croyances, avec la provenance qui les distingue d'une perception directe. Le lanceur de couplage orchestre ce parcours, et l'interface de ligne de commande l'expose par un paramètre d'adresse.

Ce découpage a une vertu : chaque pièce est vérifiable seule. Je peux tester le client de flux sur un flux enregistré, le convertisseur sur une enveloppe fixe, et la chaîne de traitement sur des observations fabriquées. Un couplage monolithique ne se testerait que de bout en bout, ce qui rendrait toute panne opaque.

Un point de version mérite d'être dit, parce qu'il périme un texte antérieur. Le document d'intégration de l'édition 1 décrivait le protocole du monde à la version 1.0.0 et un couplage « à achever ». Le protocole en vigueur est plus récent, et l'extraction du monde est achevée. Je décris donc l'état, en renvoyant la version exacte au chapitre 12 et à l'annexe A, qui sépare le protocole et le contrat de couplage, plutôt que de recopier un numéro qui bougera.

### Le tick couplé, pas à pas

La boucle se lit en six temps. Le client prépare l'hôte du monde et vérifie qu'il est prêt. La cognition calcule les décisions du tick. Les commandes sont transmises au monde. Le monde applique, avance d'un tick, et publie ses observations. Le client de flux vérifie la séquence et traduit les observations. La chaîne de traitement cognitive applique ces observations aux croyances, et le tick suivant recommence.

L'autorité du temps est un point qu'il faut nommer, parce qu'il est la source de la plupart des erreurs d'intégration. C'est le monde qui avance le tick, pas la cognition. Une cognition qui avancerait son propre temps produirait un décalage, et deux horloges décalées rendent toute comparaison impossible. Le monde est donc le métronome, et la cognition suit.

### La resynchronisation

Un flux peut manquer une trame. Le client de flux détecte un trou par la séquence des ticks, et se resynchronise sur le prochain instantané complet plutôt que de reconstruire l'état manquant. Cette règle a un coût : les observations perdues ne sont pas récupérées. Elle a un bénéfice : l'état après resynchronisation est un état publié par le monde, non une reconstruction locale.

La distinction est la même que celle du chapitre 14, transposée du rendu à la cognition. Un client qui comblerait un trou par interpolation produirait une croyance que personne n'a observée. Ici, le trou devient une absence d'observation, et l'entité continue avec ce qu'elle savait déjà.

## 22.3 Le commandement et l'idempotence

Les échanges de tick suivent un ordre strict : le monde avance, produit ses observations et ses événements, la cognition décide, et les commandes du tick suivant sont transmises. Un commandement n'est pas une animation : c'est une demande d'opération sur l'état, qui réussit ou échoue.

Deux règles rendent ce dialogue sûr. Les commandes sont **idempotentes** : un rejeu n'applique pas deux fois la même action. Et une observation absente n'est jamais assimilée à une valeur zéro. Ces deux règles paraissent techniques ; elles sont en fait la condition pour qu'un flux perdu ne devienne pas un fait.

L'idempotence mérite un exemple. Si le transport perd un accusé et que la cognition renvoie la même commande de récolte, le monde ne doit pas prélever deux fois la ressource. Sans cette règle, un incident réseau produirait un avantage matériel, et le run deviendrait incomparable à un run sans incident. Une simulation qui récompense les pannes de transport n'est pas un instrument.

### Le refus est une observation

Le monde peut refuser une commande : récolter un bloc vide, poser un objet sur une case occupée, ouvrir un contenant qui n'existe pas. Un refus n'est pas une erreur du système, c'est une réponse. Et cette réponse doit devenir une observation pour l'entité, sans quoi la cognition répéterait indéfiniment la même demande.

C'est ici que le couplage change la nature de la croyance. Une entité qui croyait qu'un gisement existait encore reçoit un refus, et ce refus contredit sa croyance. Selon le mécanisme du chapitre 9, la croyance se révise, avec une provenance qui nomme l'observation. Une croyance fausse coûte donc un déplacement, un refus, et une révision. C'est exactement le comportement qu'une entité autonome doit avoir dans un monde qu'elle ne possède pas.

### La provenance, du monde à la croyance

Chaque observation reçue du monde porte sa provenance : elle vient d'une perception ou d'un message, et le chapitre 10 a décrit ce que cette distinction permet. Le couplage ajoute un cas : une observation traduite depuis le monde physique. Elle n'est ni une perception locale calculée par la cognition, ni un message d'une autre entité.

Cette troisième provenance est ce qui rend une trace lisible. Un lecteur qui voit une croyance peut remonter à sa source, et savoir si l'entité a vu, appris, ou reçu du monde. Sans cette distinction, une croyance venue du monde ressemblerait à une croyance venue d'un voisin, et la chaîne causale du chapitre 16 perdrait un maillon.

## 22.4 La migration du monde est achevée

Un fait de structure vaut d'être daté. Depuis le 7 novembre 2026, le moteur cognitif ne contient plus aucune classe de monde : ses anciennes classes ont été retirées, et l'adaptateur qui reflète l'état observé est la seule implémentation de l'interface de monde (annexe I, entrée du 7 novembre 2026). Les descriptions qui subsistent, taille de monde, description, position, sont des descriptions, pas de la géométrie autoritaire.

Cette migration avait un critère précis, et il vaut d'être cité : le critère n'était pas atteint tant qu'un conteneur nommé subsistait à côté de l'adaptateur. Un conteneur de monde, même inutilisé, aurait laissé deux sources possibles pour une position, donc une divergence possible. La leçon dépasse ce cas : une duplication de structure se paie un jour, et il vaut mieux la retirer avant qu'elle serve.

Un résidu est conservé à dessein, et il faut le nommer : le calcul d'appartenance territoriale reste une analyse sociale sur positions observées, sans géométrie de monde. Le chapitre 15 a décrit ce qu'il fait et ce qu'il ne fait pas.

## 22.5 Ce qui est prouvé, et à quel titre

Le couplage a fait l'objet de preuves mécaniques de longue durée : des campagnes de plusieurs milliers de ticks, rejouées sur plusieurs hôtes, comparées par empreinte, avec une reprise partagée entre les deux moteurs. Ces preuves sont consignées dans des rapports datés du dépôt, et je renvoie à eux plutôt que d'en recopier les valeurs : une empreinte citée sans son rapport n'est qu'un nombre.

Ce qui est prouvé par ces campagnes est précis, et je ne l'étends pas. Elles prouvent que le transport, l'ordonnancement des ticks, la conversion des observations et la reprise fonctionnent ensemble, de façon reproductible, sur la durée annoncée. Elles ne prouvent pas qu'un monde peuplé produise une structure sociale. La reproduction d'une trajectoire et la valeur scientifique d'un phénomène sont deux questions différentes.

Une distinction de périmètre s'impose également. Les campagnes du monde observent ses propres bots, c'est-à-dire des agents scriptés côté monde. Les campagnes couplées observent la cognition du moteur sur le monde physique. Une campagne de bots ne peut pas remplacer une campagne couplée, et une campagne couplée ne mesure pas la cognition d'un agent scripté. Chaque preuve répond à son propre critère.

## 22.6 Ce qui reste ouvert

Trois chantiers restent ouverts, et je les nomme comme des chantiers, non comme des détails.

Le raccordement de l'observatoire au cycle d'un run de production n'est pas fait. L'observatoire sait valider et conserver le flux de lecture du monde, mais il ne produit pas encore les métriques attendues sur ce flux. Tant que ce raccordement n'existe pas, les métriques du chapitre 17 portent sur le flux du moteur historique, et je ne peux pas dire qu'elles mesurent le monde de la V2.

Le cycle complet de session du monde reste une tâche d'intégration : lancement, attribution des ports, préparation coordonnée et archivage des résultats du monde. Le manifeste de l'hôte est raccordé à l'outil de session, ce qui n'est pas la même chose qu'une campagne de bout en bout archivée.

Le calibrage et les ablations sont différés après la livraison complète. Ce sont eux qui diraient si les valeurs retenues sont bonnes, et ils n'ont pas eu lieu.

## 22.7 Le visualiseur, entre deux descriptions

Un fait daté corrige ici une description antérieure. Le document d'intégration de l'édition 1 indiquait que le client de flux du visualiseur n'était pas connecté à la ligne de commande de lancement, et que l'aperçu utilisait des agents de démonstration. La spécification du visualiseur, plus récente, décrit trois modes câblés : connexion à un hôte, hôte embarqué, et rejeu d'un fichier. Le chapitre 14 décrit ces modes et leurs limites.

Je ne tranche pas entre les deux documents sur le point de savoir si le mode direct est le mode par défaut. Je retiens ce qui est vrai dans les deux : une démonstration statique n'est pas une campagne en direct, et une capture d'écran ne prouve rien. C'est la règle du chapitre 14, et elle ne dépend pas de la version du visualiseur.

## 22.8 Ce que le couplage interdit

Trois interdits structurent l'intégration, et ils découlent tous de la propriété du monde.

La cognition ne peut pas écrire l'état physique. Elle n'a pas d'accès direct aux blocs, aux stocks ni aux contenants : elle n'a que des commandes. Un moteur cognitif qui modifierait une position sans passer par une commande rendrait le monde décoratif.

La cognition ne peut pas lire l'état complet. Elle reçoit ce que le contrat d'observation publie, avec ses portées et ses conditions de ligne de vue. Un accès complet transformerait la perception en omniscience, et supprimerait la croyance faillible qui fait tout l'intérêt du dispositif.

Le monde ne peut pas décider à la place de la cognition. Il applique et refuse, il ne choisit pas d'objectif. Un monde qui déciderait produirait des agents apparents, et la question directrice deviendrait sans objet.

### Deux générations de session

Deux générations de session coexistent, et les confondre fausse la lecture des preuves.

La première orchestre la pile publiée : un moteur qui porte son monde, un observatoire qui ingère son flux, un rendu qui affiche. C'est la session décrite par les relevés de la première version publiée, et c'est elle qui a produit les métriques du chapitre 17.

La seconde orchestre le couplage : deux moteurs séparés, un monde autoritaire, une cognition qui reçoit. La préparation et le contrôle du monde y passent par des appels dédiés, et le cycle complet de session reste une tâche d'intégration, comme le § 22.6 l'a dit.

Cette distinction explique une phrase qui se lirait mal autrement. Une campagne menée dans la première génération ne prouve rien sur la seconde : les rôles ne sont pas les mêmes, et le monde n'a pas le même propriétaire. Inversement, une preuve de couplage ne valide pas les métriques calculées sur l'ancien flux. Chaque génération a ses preuves, et je ne les additionne pas : un total commun laisserait croire à une pile unique déjà validée, alors qu'il s'agit de deux dispositifs distincts, l'un livré et l'autre en cours de raccordement.

## 22.9 Ce que l'intégration permet d'affirmer

LIVEX possède une boucle fonctionnelle entre une cognition et un monde autoritaire qu'elle ne possède pas. Les observations du monde alimentent les croyances, les commandes sont acceptées ou refusées, les ticks sont ordonnés, la reprise est partagée, et les preuves de longue durée existent avec leurs rapports.

C'est cette boucle qui donne son sens matériel à la question directrice. Une entité qui décide dans un monde qu'elle ne possède pas est confrontée à une extériorité : elle peut se tromper, être refusée, et payer. C'est une condition de la question, pas sa réponse.

## 22.10 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas qu'une expérience scientifique ait été conduite. Les preuves citées sont mécaniques, et le chapitre 25 dit ce qui manque pour passer à l'expérience.
- Il ne donne aucun compte de tests. Ces comptes ne sont pas arrêtés pendant la revue technique, et je ne les cite pas.
- Il ne décrit pas l'observatoire comme raccordé au run de production : ce raccordement reste à faire.
- Il ne tranche pas le mode par défaut du visualiseur, faute de documents concordants.
- Il ne dit rien du coût du couplage. Aucune mesure de performance n'est publiée ici, et la porte du budget n'est pas tenue. Un lecteur qui voudrait savoir combien de ticks par seconde produit une boucle couplée ne trouvera pas le chiffre dans ce chapitre, parce qu'il dépend de la machine, de la taille du monde et du nombre d'entités, et parce qu'aucun relevé de campagne longue n'est cité.
