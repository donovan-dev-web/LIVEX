# Chapitre 1. La question qui exige un monde

Il y a des questions qu'une conversation ne tranche pas. Une telle question se discute longtemps, avec des exemples et des arguments, puis chacun repart avec la même incertitude qu'en arrivant. Celle qui porte ce projet est de cette famille : pour avancer, il faut construire quelque chose, le laisser tourner, puis regarder honnêtement ce qui se passe.

**Peut-on construire un environnement virtuel régi par des lois fondamentales, au sein duquel des entités autonomes peuvent produire des comportements et des structures qui n'ont pas été explicitement programmés ?**

Je l'appelle la question directrice, parce qu'elle commande tout le reste. Chaque rayon de perception, chaque taux de décroissance de la mémoire, chaque table de la base d'analyse existe pour la rendre testable au lieu de la laisser à l'état de slogan. Et chaque limite rappelée dans ce texte existe pour ne pas tricher avec elle : un comportement spectaculaire à l'écran ne répond pas à la question si je ne peux pas dire quelles règles locales l'ont produit, ni le reproduire.

## 1.1 Une réponse argumentée, une réponse instrumentée

Deux réponses à cette question n'ont pas la même valeur, et la différence est facile à voir.

Une réponse argumentée dira : « il est plausible que des structures sociales apparaissent sans être programmées, puisque les fourmilières existent ». C'est une intuition placée dans une conversation. Elle ne dit rien de ce monde-ci, avec ces règles-ci. Elle ne se réfute pas, parce qu'elle ne prédit rien.

Une réponse instrumentée dira : « dans ce monde précis, avec ces règles, ce groupe s'est formé à tel tick, avec tels membres, et voici la chaîne de causes qui l'a produit ; rejouez la même graine et vous le retrouverez au même endroit ». C'est un fait placé dans un dispositif. Il peut être contesté, refait, contredit.

Tout le projet est le passage de la première à la seconde. Ce passage a un prix : il faut un monde qui tourne, des lois lisibles, des instruments qui ne mentent pas, et la capacité de rejouer une trajectoire à l'identique. Il a aussi une conséquence désagréable : une fois le dispositif construit, il peut donner une réponse décevante, et le dispositif ne permet pas de la maquiller.

Cette exigence explique le vocabulaire employé dans tout le texte. Le mot « émergence » ne désigne pas un phénomène magique. Il désigne une propriété du niveau système qui n'a pas été écrite comme objectif, mais qui reste retraçable à des interactions locales. Le mot « autonome » ne désigne pas une volonté libre, mais une sélection d'action sans commande externe. Sans ces définitions, la question devient une invite à l'admiration, et une invite à l'admiration ne se vérifie pas.

Une objection revient souvent, et elle mérite une réponse franche. Pourquoi ne pas se contenter d'observer des sociétés humaines, ou des essaims réels, qui existent déjà ? Parce que l'objet d'étude ne serait plus le même. Une fourmilière réelle ne me dit pas ce que produiraient ces lois-ci dans ce monde-ci, pas plus qu'une société réelle ne me dit ce que produirait un ensemble de règles que j'ai choisies. Le dispositif ne remplace pas l'observation du réel ; il ajoute un cas, construit, dont je connais toutes les règles et dont je peux refaire la trajectoire. Ce n'est pas une vérité sur le monde. C'est un objet de plus, offert à la comparaison.

## 1.2 Ce que les mondes scriptés ne peuvent pas donner

J'ai aimé les mondes ouverts comme beaucoup de gens, puis je les ai regardés de près. Le garde patrouille toujours au même endroit. Le villageois marche entre deux points. Le village reste identique si la machine tourne des heures. Ce n'est pas de la vie, c'est une illusion orchestrée : des arbres de comportement et des machines à états, aussi sophistiqués soient-ils, restent écrits à l'avance. Leurs habitants ne peuvent pas décider de former un groupe imprévu, d'inventer une route, de transmettre un savoir à un voisin. Leurs réponses sont des cas prévus, pas des choix.

Pour la question directrice, la conséquence est nette. Si les comportements collectifs sont écrits, je n'observe que ce que j'ai programmé. Un groupe qui se forme là où le script l'a prévu ne prouve rien. Il faut donc un mécanisme dans lequel les régularités collectives ne figurent nulle part dans le code, seulement dans les interactions.

Il faut dire aussi ce que ces mondes réussissent, parce que la critique serait injuste sans cela. Un jeu scripté produit du spectacle lisible et contrôlable, dans un budget de calcul maîtrisé, avec une qualité d'image et une densité d'événements qu'aucune simulation expérimentale n'atteint. Le problème n'est pas la technique, il est l'usage. Une illusion orchestrée est excellente pour raconter une histoire écrite ; elle est inutile pour observer une histoire qui n'a pas été écrite. Le chapitre 2 démonte ce raisonnement limite par limite.

## 1.3 Le modèle opaque, écarté au cœur du monde

Restait une option séduisante : confier la cognition à un grand modèle de langage, qui parle bien et surprend. Je l'ai écartée pour le cœur du système, pour quatre raisons que le chapitre 2 développe.

Un tel modèle coûte cher par entité et par tick, ce qui interdit les populations et les durées utiles. Il tire ses réponses au sort au lieu de les reproduire à l'identique, ce qui interdit de comparer deux expériences. Il ne permet pas de reconstruire exactement pourquoi telle décision a été prise plutôt qu'une autre, ce qui interdit de remonter la chaîne causale. Enfin, sa cohérence dans la durée n'est pas garantie, alors qu'un monde persistant exige une cohérence tenue sur des milliers de ticks.

Ce refus n'est pas un jugement sur ces modèles. Ils sont excellents pour étudier le langage et la narration. Ils sont inadaptés au rôle que la question exige : une cause locale, inspectable, rejouable. Si un modèle apprenant entre un jour dans LIVEX, ce sera comme une expérience identifiée, comparée à une base qui s'en passe, jamais comme le moteur de la cohérence du monde.

## 1.4 La troisième voie : programmer les lois, pas les scènes

La voie retenue ne scripte ni les scènes collectives, ni la cognition. Elle programme l'environnement et les lois qui peuvent laisser apparaître des régularités : des besoins, des perceptions incomplètes, des souvenirs qui s'effacent, des croyances faillibles, des actions coûteuses, des messages qui se dégradent. Puis elle observe, mesure, analyse et reproduit.

Cette posture est mécaniste : chaque phénomène doit pouvoir être retracé à ses causes locales, sans narration cachée ni composant opaque. Elle est aussi artisanale, au sens propre : construire, expérimenter, douter de ses hypothèses, recommencer, et documenter ce qui a été appris.

Le mot « lois » mérite lui aussi une précision, parce qu'il promet beaucoup. Il ne désigne pas des lois au sens juridique, ni des lois physiques au sens fort. Il désigne un petit nombre de règles locales, les mêmes pour toutes les entités, qui ne mentionnent ni le collectif, ni un moment de l'histoire, ni une structure à produire. Une règle du type « au tick mille, fonder un village » serait une consigne ; une règle du type « boire réduit la soif de tant, et coûte tant » est une loi du jeu. Toute la difficulté est de tenir cette distinction pendant des milliers de lignes de code, parce que la consigne est toujours plus facile à écrire que la loi, et qu'elle donne plus vite un résultat visible.

Cette voie a un coût que je préfère annoncer. Elle produit des mondes lents à convaincre : il faut du temps simulé, des populations, des graines, avant qu'une régularité se dessine. Elle produit aussi des mondes qui peuvent rester ternes, sans que cela prouve un défaut du dispositif. Un monde où rien de notable n'apparaît n'est pas un échec de méthode ; c'est une observation, à condition qu'elle soit instrumentée. La méthode ne garantit pas le spectacle, elle garantit de savoir ce que je regarde.

```mermaid
flowchart TB
    Q["La question directrice"] --> M["Un monde, des lois, aucun scénario"]
    M --> C["Décider : SYNE"]
    M --> O["Mesurer : ECHOS"]
    M --> R["Montrer : PRISM"]
    M --> A["Archiver : le Launcher"]
    C --> X["Des comportements et des structures non écrits"]
    O --> X
    R --> X
    A --> X
```

*Légende : les quatre responsabilités qui entourent le monde, et le fait qu'elles concourent toutes à rendre observables des comportements non écrits. Ce que ce schéma ne montre pas : ni les contrats qui relient ces blocs, ni les responsabilités qui changent de titulaire entre la V1 et la V2 ; les chapitres 6 et 12 s'en chargent.*

## 1.5 Quatre responsabilités, et une bascule de version

La séparation des responsabilités a évolué entre deux périodes, et cette évolution explique la moitié des différences entre l'édition précédente et celle-ci.

En V1, SYNE détenait le monde simulé, ECHOS l'observait, PRISM le représentait sous Unreal, et le Launcher orchestrait les sessions et archivait les campagnes. En V2, le monde physique appartient au moteur PRISM : il est l'autorité de l'état physique, et SYNE traite la cognition des agents en lui envoyant des commandes. PRISM renvoie des observations et des événements, que le couplage applique aux croyances de SYNE. ECHOS sait ingérer les enveloppes de lecture de PRISM, et cette voie est raccordée à l'ingestion de production à la date de cette édition (source : `docs/governance/LIVEX-CURRENT-STATUS.md`, relevé du 15 novembre 2026 complété le 29 novembre 2026).

Pourquoi quatre responsabilités, et pas trois ? Parce que chacune ferme une tricherie possible, et que trois blocs n'en fermeraient que deux. Si le rendu pouvait modifier le monde, une mesure ne dirait plus ce que le moteur a fait. Si l'observatoire écrivait dans le monde, la mesure changerait le phénomène qu'elle décrit. Si la cognition disposait du monde entier au lieu d'une perception partielle, l'exploration, l'erreur et la rumeur disparaîtraient, et avec elles une partie de ce que je cherche à observer. L'archivage, enfin, n'est pas un rangement : c'est ce qui permet de rouvrir une campagne des mois plus tard et de la rejouer.

Cette séparation a un prix, et il faut le dire avant d'en montrer le bénéfice. Quatre responsabilités veulent dire trois frontières au moins, donc des contrats, des versions de contrats, et des tests de compatibilité. Chaque fois qu'un composant veut une information de plus, la demande passe par une addition de contrat, avec sa règle, sa date et ses schémas. C'est lent, et c'est parfois irritant, parce que la même information serait disponible en une ligne si les responsabilités étaient confondues. Ce prix est accepté pour une raison précise : une frontière franchie sans contrat est une mesure qui ne vaut plus rien. Le chapitre 12 décrit ces contrats et la manière dont ils changent, et l'annexe A en garde la forme datée.

Il y a une conséquence plus discrète, et plus utile. Une séparation nette permet de remplacer un composant sans réécrire les autres. C'est exactement ce qui s'est produit avec le monde : le moteur qui détenait la simulation a cédé cette responsabilité à PRISM en V2, et la cognition a continué de décider à partir d'observations reçues par contrat. Sans frontière, cette bascule aurait été une réécriture complète. Avec elle, c'est un changement de titulaire, documenté, daté, et vérifié par des empreintes.

Deux périodes cohabitent donc dans ce texte, et je les nomme chaque fois que c'est utile. La V1 est une histoire : un monde sous Unreal, des contrats de transport, un rendu qui représentait les décisions d'un moteur séparé. Les documents de cette période restent des références historiques. La V2 est le présent : le monde physique dans le moteur, la cognition par contrat, un rendu qui n'écrit rien.

## 1.6 Ce que j'attends d'une observation

Une observation ne vaut, pour ce projet, que si elle satisfait trois conditions.

La première est la traçabilité : je dois pouvoir remonter la chaîne

```text
action ← intention ← objectif ← besoin ← croyance ← mémoire ← perception
```

jusqu'aux causes locales, sur un échantillon de décisions, avec les valeurs qui ont pesé.

La deuxième est la reproductibilité : la même graine, la même configuration et la même version doivent produire la même trajectoire. Sans cela, une différence entre deux campagnes ne peut être attribuée ni à une règle ni au hasard, et la comparaison perd son sens.

La troisième est la provenance : chaque mesure doit dire si elle est mesurée, absente ou observée à zéro. Ces trois états ne se confondent pas. Un zéro observé dit que l'instrument a regardé et n'a rien vu ; une mesure absente dit que l'instrument n'a pas regardé. Confondre les deux, c'est fabriquer un résultat avec un trou.

Cette troisième condition est celle que je sous-estimais au début. Une courbe plate se lit facilement comme un monde vide ; elle dit souvent seulement que la sonde n'était pas branchée, ou que le profil de campagne ne contenait rien à observer. Depuis, chaque série de mesures porte son état de provenance, et une série sans provenance n'entre pas dans un rapport. Ce détail d'ingénierie coûte peu à l'écriture et sauve beaucoup de conclusions.

Ces trois conditions sont exigeantes, et elles coûtent du temps de développement qui ne se voit pas à l'écran. C'est le prix d'une réponse qui tienne : une réponse instrumentée se conteste, et c'est précisément ce que je cherche.

Le bénéfice apparaît au moment de comparer deux campagnes. Sans reproductibilité, une différence entre deux populations peut venir d'une règle, du hasard, ou de la machine. Avec elle, la différence a une cause assignable, et une campagne devient une expérience au sens ordinaire du terme : une question, deux conditions, un résultat, et la possibilité de refaire le tout. C'est ce qui permet d'écrire, plus loin, des phrases comme « cette valeur a changé, et la trajectoire de référence aussi ». Une telle phrase n'est possible que si la trajectoire était épinglée avant le changement.

## 1.7 Ce que ce chapitre apporte à la question directrice

Ce chapitre a établi pourquoi la question exige un objet construit plutôt qu'un débat, pourquoi les mondes scriptés ne peuvent pas y répondre, pourquoi un modèle opaque a été écarté du cœur du système, et pourquoi LIVEX choisit une voie mécaniste : des lois locales, explicites, instrumentées, rejouables.

Il a aussi posé le vocabulaire. Désormais, quand le texte dit « observable », « autonome » ou « émergent », il s'agit de propriétés précises et vérifiables, pas d'impressions. Le chapitre 2 démonte ce que les mondes scriptés et les agents génératifs produisent réellement, afin d'établir avec rigueur la première limite qui justifie tout le reste : le script ne peut pas produire d'histoire propre.

## 1.8 Ce que ce chapitre ne permet pas encore de conclure

- Il ne démontre pas que la question soit tranchable en l'état. Il montre seulement qu'elle exige un objet, et que l'objet est constructible.
- Il n'établit pas que LIVEX réussisse. Poser une exigence n'est pas la satisfaire.
- Il ne prouve pas que la voie mécaniste soit la seule possible, ni la meilleure. C'est un choix argumenté, et révisable. Une autre équipe, avec les mêmes exigences de traçabilité, pourrait retenir un modèle opaque et un protocole de comparaison différent ; le texte n'aurait alors pas la même forme, et peut-être pas les mêmes conclusions.
- Il ne garantit pas qu'une observation future soit interprétable. Sans les instruments décrits plus loin, une surprise resterait une anecdote.
