# Chapitre 28. La question, à nouveau

La question était : « Peut-on construire un environnement virtuel régi par des lois fondamentales, au sein duquel des entités autonomes peuvent produire des comportements et des structures qui n'ont pas été explicitement programmés ? »

Je n'y réponds ni oui, ni non. J'ai montré comment cette question est devenue un dispositif qui tourne, et ce que ce dispositif permet honnêtement d'affirmer.

Une conclusion de projet technique prend souvent la forme d'un bilan triomphal. Je refuse ce ton, non par fausse modestie, mais parce qu'un bilan triomphal trahirait la question. La question n'était pas de construire un système impressionnant, mais de produire des comportements non écrits et de le démontrer honnêtement. La seconde partie, la démonstration honnête, est aussi exigeante que la première.

**Pourquoi ce chapitre compte pour la question directrice.** Il la referme sans la fermer. Une question qui reçoit une réponse trop tôt cesse d'être une question ; une question qui ne reçoit jamais d'état de la preuve cesse d'être un travail. Ce chapitre donne l'état, et laisse la question ouverte pour de bonnes raisons.

## 28.1 Ce qui a été construit

Le projet a produit une plateforme expérimentale en temps réel, avec quatre responsabilités séparées, et un outil d'installation qui les dépose.

**La cognition décide.** Un moteur déterministe, persistant, indépendant du rendu, qui porte les besoins, les croyances, la mémoire, la confiance, les intentions et les traces de décision. Dans le couplage, il applique aux croyances les observations du monde et envoie ses commandes.

**Le monde simule.** Un hôte sans fenêtre détient l'état physique : terrain, objets, contenants, stocks, constructions, temps. Il accepte ou refuse les commandes, publie ses observations et tient un journal.

**L'observatoire mesure sans toucher.** Il ingère, résume, stocke, publie, et signale ses trous au lieu de les combler.

**L'outil de session archive sans relayer.** Il lance, supervise, arrête, et scelle des campagnes dans un paquet reproductible.

Autour, deux outils assument des rôles modestes : l'installateur promet sans affirmer, et le visualiseur montre sans décider.

| Composant | Verbe | Serment |
| :-- | :-- | :-- |
| cognition | décider | ne jamais réécrire le monde |
| monde | simuler | ne jamais confondre le rendu avec l'état |
| observatoire | mesurer | ne jamais toucher au monde |
| session | orchestrer et archiver | ne pas relayer le flux de données |
| visualiseur | montrer | ne jamais inférer une structure |
| installateur | installer | ne jamais promettre |

Ce tableau n'est pas décoratif. Chaque serment correspond à une tentation réelle, rencontrée dans le projet ou dans des projets voisins, et chaque chapitre a montré comment elle est tenue.

Une précision sur le mot construit. Rien de ce qui précède n'a été construit d'un coup. Chaque composant a une histoire, avec des corrections, des retraits et des reculs. Le texte les a racontés séparément, et la conclusion ne les fond pas en une trajectoire unique, parce qu'une trajectoire unique serait une reconstruction après coup.

Ce que je peux dire sans reconstruire : à cette date, quatre responsabilités existent et sont séparées, un instrument de mesure existe et publie ses trous, un format d'archive existe et se scelle, et un installateur existe et refuse de mentir sur son résultat. Ces quatre phrases sont vérifiables dans les chapitres correspondants.

Une remarque sur ce qui ne figure pas dans ce tableau : aucun composant ne porte le verbe « prouver ». C'est volontaire. Aucun composant ne prouve rien seul ; la preuve est une propriété de la chaîne, du déterminisme à l'archive, et elle reste bornée par les protocoles non exécutés.

Cette absence a une conséquence sur la lecture du tableau. Il décrit des rôles et des serments, pas des réussites. Un serment tenu n'est pas un résultat ; c'est une condition pour qu'un résultat puisse un jour être discuté.

## 28.2 Ce qui tient la démonstration

Trois dispositifs font tenir l'ensemble.

Le premier est le **déterminisme** : même graine, mêmes réglages, même version, même trajectoire, au bit près, du générateur jusqu'au paquet. Sans lui, aucune comparaison n'aurait de sens.

Le deuxième est le **primat du code** : en cas de doute, le code prime ; un chiffre non vérifié n'entre pas dans le texte ; les empreintes épinglées rendent une modification silencieuse impossible à cacher.

Le troisième est l'**honnêteté des mesures** : la provenance de chaque valeur est publiée, une absence de mesure n'est pas un zéro observé, une absence de détection n'est pas l'absence du phénomène, et les limites sont écrites au lieu d'être tues.

Ces trois dispositifs ne sont pas indépendants, ils forment une chaîne. Le déterminisme rend la comparaison possible ; le primat du code garantit que la comparaison porte sur le système réel ; l'honnêteté des mesures garantit que la comparaison ne trompe pas. Retirer un maillon, et la chaîne perd sa valeur.

Il faut mesurer ce que cette liste vaut. Six familles d'observables, ce n'est pas six découvertes. C'est six manières de regarder un même monde, avec des réserves différentes et des dépendances différentes. Une trajectoire dépend des règles ; une viabilité dépend d'un horizon ; une métrique dépend d'une fenêtre ; un espace dépend d'une image ; une société dépend d'une définition.

Le lecteur qui veut instruire la question doit donc choisir sa famille et assumer sa réserve. Un même run peut montrer des groupes qui se forment et une cohésion qui baisse : ce n'est pas une contradiction, c'est deux observables qui mesurent deux choses différentes.

## 28.3 Ce que cette version permet d'observer

La version décrite permet d'observer des trajectoires individuelles traçables et rejouables, des populations viables sur un horizon calibré, des espaces, des groupes qui se forment et se dissolvent, une information qui circule et se dégrade, et un ensemble de métriques assorti de ses réserves. Elle permet de comparer deux runs de façon reproductible et de reconstruire des chaînes causales bornées.

Elle ne permet pas d'observer une émergence forte, ni de tenir une société durable pour acquise, ni d'affirmer qu'un comportement observé soit autre chose qu'une conséquence de paramètres choisis.

## 28.4 Ce qui reste ouvert

Quatre chantiers restent ouverts, et je les nomme comme des constats d'inachèvement, non comme des promesses.

Le raccordement de l'observatoire au cycle d'un run de production n'est pas fait : les métriques portent sur le flux du moteur historique, et la voie d'ingestion du monde n'alimente pas encore les moteurs analytiques.

Le cycle complet de session du monde reste une tâche d'intégration : le manifeste est raccordé, la campagne archivée de bout en bout ne l'est pas.

La porte de la livraison orchestrée est bloquante : il manque une session réelle archivée et une recette sur machine propre.

Et les sept protocoles d'expérience ne sont pas armés : six sont rédigés, le quatrième manque de mécanismes, et aucun n'a été exécuté. Le chapitre 25 a donné le détail de cet état, et il n'a pas changé depuis.

Ces quatre chantiers ne sont pas de même nature, et je les classe pour éviter une lecture uniforme. Le premier est un raccordement de mesure : il ne change pas le monde, il change ce que je sais de lui. Le deuxième est une intégration de session : il ne change pas la science, il change la praticabilité. Le troisième est une porte de livraison : il ne dépend pas du code, il dépend d'une recette et d'une archive réelle. Le quatrième est un travail scientifique : il dépend de packs, de seuils et de jeux de test.

Cette classification a une conséquence sur les priorités. Un raccordement de mesure débloque les trois autres, parce qu'il rend les effets visibles. Une recette de livraison ne débloque rien scientifiquement, mais elle rend le dispositif utilisable par un tiers. L'ordre de ces chantiers n'est pas une décision de rédaction ; il appartient au propriétaire du projet.

Cette méthode a un coût, et le texte l'a payé plusieurs fois. Un chiffre refusé faute de source, un chapitre réduit faute de matière, un plan contredit par le code : chacun de ces moments a produit un texte plus court et plus juste. La longueur n'est pas un critère de qualité ; l'exactitude en est un.

Elle a aussi une limite, que je nomme pour finir. La méthode garantit qu'un énoncé est vérifiable, pas qu'il est intéressant. Un texte peut être exact et ennuyeux, et la rigueur ne protège pas de l'ennui. Ce que la méthode protège est plus modeste et plus important : elle empêche de prendre une impression pour un fait.

## 28.5 Ce que la méthode a appris

Ce texte a raconté deux calibrations, un essai de charge qui plafonne, des trous signalés, des divergences assumées et un retrait. De ces récits se dégage une méthode.

Mesurer avant d'affirmer. Isoler une cause avant de corriger. Assumer une correction par un changement de version et un recalcul d'empreinte. Publier les échecs. Refuser de présenter une intention comme une livraison. Figer les seuils avant le premier run, et ne jamais les déplacer après.

Je peux résumer cette méthode en une phrase : **un résultat n'est un résultat que si je peux le rejouer et en énoncer les limites**. Tout ce texte l'applique, du calcul d'une décision au scellement d'un paquet.

## 28.6 Ce que le retrait d'Unreal a ajouté à la méthode

Un épisode mérite sa place dans une conclusion, parce qu'il a modifié la méthode elle-même : le retrait de la première génération, raconté au chapitre 21.

Il a appris qu'un composant vit dans ses mentions autant que dans son code. Il a appris que deux régimes de vérité coexistent : le document de référence se met à jour, le document historique se conserve. Il a appris qu'un test d'un chemin mort est une dette. Et il a appris qu'un plan automatique peut être arrêté par une règle du propriétaire, à condition que l'écart soit écrit.

Sur le fond, ce retrait a rendu la question posable. Tant que deux représentations du monde coexistaient, le projet n'avait pas un monde à interroger. Il en a un, désormais, et c'est cet unique propriétaire de l'état physique qui rend la contrainte extérieure réelle.

Une objection philosophique traverse tout le texte, et elle mérite d'être nommée ici plutôt que d'être laissée au lecteur. Si les entités sont déterministes, peut-on dire qu'elles produisent des comportements non programmés ? La réponse du projet est constante depuis le chapitre 3 : non programmé signifie non écrit dans une règle, et non libre au sens métaphysique. Un comportement est non programmé quand aucune ligne de code ne le nomme, quand il résulte de l'interaction de règles locales, et quand il disparaît si l'une de ces règles est retirée.

Cette définition est opératoire, et c'est ce qui la rend utile. Elle ne tranche pas la question de la liberté ; elle tranche celle de l'attribution. Un comportement attribuable à des règles locales, reproductible et réfutable, est exactement ce que la question demande. Tout le reste, et notamment le mot libre, appartient à une discussion que ce texte ne tranche pas, et qu'il ne prétend pas clore par une définition. Cette réserve n'affaiblit pas la conclusion : elle indique seulement où s'arrête la compétence du dispositif, et où commence celle du lecteur. Une conclusion qui prétendrait couvrir les deux serait plus longue et moins exacte.

## 28.7 La question, à nouveau

Je repose la question dans sa forme citée : « Peut-on construire un environnement virtuel régi par des lois fondamentales, au sein duquel des entités autonomes peuvent produire des comportements et des structures qui n'ont pas été explicitement programmés ? » Je n'y ai pas répondu. J'ai construit l'instrument qui rend la question testable : des lois locales, des entités autonomes, une observation sans contact, une reproductibilité stricte, une archive rejouable, et des protocoles écrits qui attendent leurs seuils et leurs packs.

Que l'émergence advienne ou non, la règle reste la même : ne pas tricher avec la question. Si un jour un comportement collectif non programmé apparaît dans ce monde, je pourrai dire quelles règles locales l'ont produit, le rejouer et le réfuter. Si rien n'apparaît, ce sera un résultat, non un silence.

Cette dernière phrase mérite d'être pesée. Dans beaucoup de projets, l'absence de résultat est vécue comme un échec et dissimulée. Ici, elle est traitée comme une donnée. Un monde où les structures ne se forment jamais, documenté, serait une information sur les conditions nécessaires à l'émergence.

Le contrat de lecture a une seconde clause, moins souvent respectée : signaler un problème précis. Un lecteur qui referme ce texte en sachant dire « la métrique de propagation mesure l'émission, pas la réception » a gagné quelque chose qu'aucune conclusion ne donne. Il peut contester.

C'est pour cette raison que le texte publie ses réserves à côté de chaque affirmation, et non dans une annexe. Une réserve séparée de son affirmation se lit comme une précaution ; une réserve accolée se lit comme une information. Le lecteur doit pouvoir trouver la limite au même endroit que le fait, sans chercher.

Le texte se termine donc sans réponse, et ce n'est pas une coquetterie. Une réponse aurait exigé des runs qui n'ont pas eu lieu, avec des seuils figés et des packs qui n'existent pas. Écrire cette réponse aujourd'hui aurait produit un document plus satisfaisant et moins vrai, et le lecteur n'aurait eu aucun moyen de faire la différence avant longtemps.

Ce que le texte offre à la place est un état vérifiable : quatre responsabilités séparées, un instrument qui publie ses trous, un format d'archive qui se scelle, un installateur qui refuse de mentir, six protocoles rédigés et aucun exécuté. Un lecteur peut contester chacun de ces points, et c'est précisément ce qu'un travail honnête permet. Cette contestation n'est pas un accident de lecture : c'est la fonction du texte. Un document qui ne pourrait pas être contredit n'aurait pas besoin d'être lu, il suffirait d'être cru, et ce n'est pas ainsi qu'une question se travaille. La question demande un interlocuteur, pas un croyant : quelqu'un qui accepte les faits vérifiés et refuse les autres.

## 28.8 Le premier succès

Le premier succès de ce texte n'est pas une découverte, c'est une clarté. Si, en refermant, le lecteur sait reformuler le projet, trouver ses preuves et signaler un problème précis, alors le contrat de lecture est tenu.

Le monde continue de tourner, et il attend ses enquêtes. Je ne dirai pas quand elles viendront, parce que je ne le sais pas, et parce qu'une date serait une promesse que ce texte n'a pas le droit de faire.

## 28.9 Ce que ce chapitre ne permet pas encore de conclure

- Il ne répond pas à la question directrice, et ne présente aucune observation comme une réponse.
- Il n'annonce ni résultat, ni calendrier, ni priorité entre les chantiers ouverts.
- Il ne résume pas les chapitres : il en tire une méthode et un état de la preuve.
- Il ne prétend pas que le dispositif soit achevé : quatre chantiers et sept protocoles restent ouverts.
- Il ne promet pas que le lecteur conclura à ma place. C'est le propre d'une question laissée ouverte.
