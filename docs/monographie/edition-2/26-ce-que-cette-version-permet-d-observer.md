# Chapitre 26. Ce que cette version permet d'observer

Chaque observation de ce chapitre dépend des règles et des paramètres cités. Chacune illustre un comportement possible, jamais une loi générale. La visualisation aide à voir, jamais à prouver. Et les expériences ambiguës, expliquées, valent autant que les réussites.

Ce chapitre occupe une place délicate. C'est celui où le lecteur attend le plus, et celui où le risque de surinterprétation est le plus grand. J'applique donc une discipline constante : décrire ce que l'instrument permet de voir, sans transformer une observation en conclusion.

La question ne se satisfait pas d'une réponse vague : elle demande des faits situés, rapportés à une version, une graine et un profil. Ce chapitre montre ce que le dispositif rend visible, et rien de plus. L'absence d'expérience scientifique, constatée au chapitre 25, ne retire rien à ce que je décris ici : elle retire seulement le droit d'appeler ces observations une réponse.

## 26.1 La charge de la preuve

Une observation n'est lisible que si elle porte son contexte. Six éléments sont nécessaires : la version, la graine, les réglages, c'est-à-dire le profil et la surcouche, l'effectif, la durée et le régime.

Un chiffre sans ces éléments est ininterprétable. « Un groupe s'est formé au tick douze cents » ne veut rien dire si je ne précise pas la graine, le profil et l'effectif. J'attache donc à chaque observation son contexte, et j'invite le lecteur à exiger ce contexte partout, y compris dans les textes qui ne sont pas le mien.

Cette exigence a une forme concrète dans les traces. L'identité d'un run rassemble la version du moteur, la graine et une empreinte de configuration qui change avec les valeurs ; une empreinte d'état permet de comparer deux runs identiques et de voir qu'ils divergent quand la graine change. Une mesure publiée porte une empreinte de seize caractères, ce qui suffit à distinguer deux trajectoires sans décrire un monde.

Une remarque sur la granularité, avant les familles d'observables. Ce que je peux observer dépend de ce qui est publié. Une observation publiée par tick donne une trajectoire fine ; une observation résumée à intervalle régulier donne une tendance. Les deux sont utiles, et elles ne répondent pas aux mêmes questions. Une rencontre brève entre deux entités se voit dans la première et disparaît dans la seconde.

Cette dépendance est une limite, pas un défaut. Un monde qui publierait tout à chaque tick serait illisible et coûteux ; un monde qui ne publierait que des moyennes rendrait les événements invisibles. Le dispositif choisit un compromis, le publie, et le lecteur doit savoir lequel il regarde.

## 26.2 Les trajectoires individuelles

Le premier observable est la trajectoire d'une entité. Je peux suivre son état, position, énergie, faim, soif, fatigue ; ses décisions chiffrées, avec l'action choisie et son score ; ses actions et leurs conséquences en variations d'état. Je peux remonter une chaîne causale bornée, de l'action jusqu'aux besoins et aux perceptions, sans que le système conclue seul. Je peux inspecter ses croyances au tick récent, son réseau de confiance, ses groupes actifs et sa mémoire bornée.

| Observable individuel | Ce qu'il montre |
| :-- | :-- |
| état au fil du temps | position, énergie, faim, soif, fatigue |
| décisions chiffrées | action choisie, score, drapeaux |
| chaîne causale | de l'action à la perception |
| croyances récentes | ce que l'entité tient pour vrai |
| réseau de confiance | ses relations dirigées |
| groupes actifs | ses appartenances |
| mémoire bornée | ses souvenirs et leur saillance |

Je prends Charlie, l'agent dont j'ai suivi la décision au chapitre 8. Je peux ouvrir sa trajectoire et lire, dans l'ordre, ce qu'il a perçu, ce qu'il a cru, ce qu'il a décidé, ce qu'il a fait, et ce que le monde lui a répondu. La chaîne tient pour une entité nommée : un besoin qui monte, une croyance qui se révise, une action choisie pour une raison que je peux nommer, une conséquence dans le monde.

Cette lecture a une limite qui ne se voit pas dans la table. Elle ne me dit pas si Charlie est représentatif, ni si ce qui lui arrive arrive aux autres. Elle ne me dit pas si sa décision est fréquente, ni si elle change quelque chose à l'ensemble. Suivre une entité, c'est comprendre un cas ; mesurer une population, c'est compter des cas sans en comprendre aucun. Les deux lectures ne se remplacent pas, et je les tiens séparées dans tout ce chapitre.

Ces observables sont rejouables à graine identique et remontables jusqu'à la perception. L'avertissement reste entier : un comportement observé dépend des règles et des paramètres, et ne constitue pas une loi.

## 26.3 Les populations viables

Le deuxième observable est la viabilité d'une population. Le profil de viabilité expose le résultat de population, survivant, éteint ou inconnu, le tick d'extinction éventuel, une pente d'énergie, les parts d'actions affamées et le régime des réserves.

La question « le monde a-t-il tenu ? » reçoit donc une réponse simple et vérifiable. Aucune de ces grandeurs ne dit ce que devient Charlie : une population déclarée viable peut avoir perdu des entités en route, et le profil de viabilité ne les nomme pas. Sa limite est nette : la viabilité est un observable de survie, non un jugement sur l'intérêt du monde. Un monde qui survit en ne faisant rien satisferait ce profil. C'est pourquoi le profil publie aussi le tick d'extinction, la pente d'énergie et les parts d'actions affamées : ces valeurs décrivent la manière de survivre, et non seulement le fait de survivre.

La lecture d'un état interne mérite une phrase, parce qu'elle est tentante et dangereuse. Une barre d'énergie, une teinte de besoin, un panneau d'objectif sont des lectures : ils affichent une valeur publiée, sans l'interpréter. Une barre pleine ne dit pas qu'une entité est en bonne santé, elle dit qu'un compteur est haut. La nuance paraît byzantine ; elle sépare une interface qui informe d'une interface qui raconte une histoire.

La viabilité a un piège de lecture, et je le signale. Un profil qui affiche « survivant » ne dit pas que le monde est en équilibre : il dit qu'à la fin de l'horizon, au moins une entité vivait. Une population qui décroît lentement jusqu'à un unique survivant affiche le même verdict qu'une population stable. La pente et les parts d'actions affamées sont là pour cela : elles distinguent une survie et une agonie.

## 26.4 Les espaces

Le troisième observable concerne l'espace : densités autour des sources, déviations produites par les obstacles, saisons, territoires observés par présence.

Ces observables sont visuels, et c'est leur faiblesse. Une carte de densité à un instant donné peut suggérer un rassemblement qui n'est qu'une coïncidence ; une animation peut donner l'impression d'une organisation absente des chiffres. Une visualisation est un instrument d'exploration, non une preuve. Ce qui compte, ce sont les séries, les comptages et la comparaison reproductible.

Le chapitre 16 a montré un cas concret de cette faiblesse, dans l'autre sens : un dispositif territorial existe, il est calculé, et il est vide sur le profil de référence. Une carte qui afficherait des zones colorées laisserait croire à une vie territoriale ; le comptage dit zéro membre.

## 26.5 Les groupes en formation et en dissolution

Le quatrième observable concerne le social : la confiance comme relation dirigée qui se gagne lentement et se perd vite, des groupes d'au moins trois membres revus à intervalle régulier, un consensus exprimé en part pondérée d'une intention, et des naissances par consentement.

Ces observables posent la question de la durabilité. Une structure qui apparaît et disparaît n'est pas encore une société ; ce que je peux observer, à cette date, ce sont des formations et des dissolutions, mesurées plutôt que provoquées.

Le mot société demande une précision que le chapitre 11 a posée et que je répète ici. L'observatoire compte des groupes par cohésion, des communautés inférées par le graphe de confiance, des dissolutions et des naissances. Ce sont des faits mesurables. Le mot société est une interprétation de ces faits, et le moteur ne la porte pas. Un lecteur qui veut parler de société doit donc ajouter sa définition, et cette définition ne sera pas vérifiée par le dispositif.

Le vocabulaire de cette famille demande la même prudence que celui des besoins. Parler de diffusion suggère une propagation d'information vérifiée ; ce qui est mesuré est un volume d'émissions et un délai de couverture. Parler de rumeur suggère une déformation ; ce qui est modélisé est une décroissance de confiance et un taux d'incompréhension. Ces mécanismes produisent des effets analogues à une rumeur, et ils ne sont pas une rumeur.

Le mot territoire demande la même prudence que le mot société. Un territoire est une zone de présence, calculée sur des positions ; il n'est ni défendu, ni revendiqué, ni négocié. Une carte qui colore des zones ne montre pas une souveraineté, elle montre des comptages. Le chapitre 16 a montré le cas limite : une zone déclarée, calculée, et vide.

## 26.6 L'information

Le cinquième observable concerne la circulation : émission et réception par tick, taux d'incompréhension, confiance qui décroît à chaque saut, volumes échangés, couverture des émetteurs, délai pour qu'une fraction de la population émette, concentration de l'émetteur dominant.

Deux précisions sémantiques comptent, et je les répète parce qu'elles évitent des surinterprétations. Ce qui est mesuré est l'émission, non la réception : le délai publié est celui au bout duquel une majorité d'entités ont émis. Et la décroissance de confiance par saut est théorique : elle décrit la règle, pas une précision observée.

Un troisième fait, plus récent, change la lecture de cette famille. Un message compris réécrit désormais les croyances du récepteur, avec une provenance qui nomme l'émetteur. La communication n'est donc plus seulement un volume : elle est une cause de révision cognitive, et la couverture des émetteurs devient un indicateur indirect de propagation des croyances, non une preuve de compréhension.

## 26.7 Les métriques et l'indice d'émergence

Le sixième observable est l'ensemble des métriques : sept familles, un indice d'émergence normalisé qui publie ses contributions, et un catalogue de 61 fiches. À quoi s'ajoutent une provenance qui distingue l'absence de mesure du zéro observé, des phénomènes signalés avec un avertissement, une complexité bornée, deux modes de comparaison, légère ou complète, une synthèse multi-runs, et des rapports déterministes.

La règle qui gouverne tout est celle du chapitre 18 : un indice d'émergence est un indicateur exploratoire, jamais une preuve, et un zéro non mesuré n'est pas un zéro observé.

Le statut de l'indice mérite d'être répété avec sa date. L'indice d'émergence demeure exploratoire ; ses poids sont hérités et non calibrés ; le protocole de verdict impose une provenance en trois états et traite une provenance inattendue comme un échec de critère, non comme un silence.

Un exemple montre pourquoi le contexte n'est pas un ornement. Supposons qu'une série affiche une hausse de la cohésion moyenne. Sans contexte, cette hausse peut venir de trois choses : une vraie convergence des relations, une population plus petite où les liens pèsent davantage, ou un changement de fenêtre qui exclut les ticks difficiles. Les trois explications produisent le même dessin, et seule la provenance permet de les distinguer.

C'est pourquoi la provenance n'est pas une colonne technique réservée aux spécialistes. C'est ce qui permet à un lecteur de refuser une conclusion. Un texte qui publie une courbe sans provenance demande à être cru ; un texte qui publie la provenance permet de le vérifier.

Un lecteur qui veut vérifier une observation dispose de trois voies. La première est la trace de décision : elle donne les candidats, leurs scores et les preuves, pour une entité et un tick. La deuxième est le journal du monde : il donne les faits horodatés, y compris les refus. La troisième est la comparaison de deux runs : elle donne l'effet d'un paramètre, à condition que la version et la graine soient identiques.

Ces trois voies ne se remplacent pas. La trace explique un choix, le journal raconte une transition, la comparaison isole un effet. Un lecteur qui n'utilise qu'une voie conclura trop vite, et c'est souvent ainsi que naissent les surinterprétations.

## 26.8 Ce qu'une lecture prudente demande

Lire ces observables sans surinterpréter exige de préciser, à chaque fois, la version, la graine, les réglages, l'effectif, la durée et le régime. Toute capture doit être rapportée à sa version.

Cette exigence peut sembler tatillonne. Elle est ce qui protège ce livre. Un lecteur qui accepte un chiffre sans son contexte acceptera aussi une conclusion sans preuve, et le projet aura formé un lecteur crédule au lieu d'un lecteur exigeant.

## 26.9 L'expérience négative

Un résultat nul n'est pas un échec du projet : il peut être une information. Une absence d'émergence, documentée, reste un résultat ; ce qui serait inacceptable serait de la présenter comme une réussite, ou de maquiller une absence de mesure en zéro observé.

La campagne d'octobre 2026 en donne l'exemple. Un mécanisme individuel est confirmé par contraste, un cycle social ne l'est pas, et le verdict est publié avec ses graines en échec, sans déplacement de seuil. Ce n'est pas une défaite du projet : c'est la seule manière de publier un résultat négatif sans se déshonorer.

Il faut aussi dire ce que ces observables ne sont pas : ils ne sont pas des indicateurs de progrès. Une cohésion qui monte n'est pas une bonne nouvelle, une dissolution n'est pas un échec, une population stable n'est pas une réussite. Ces mots appartiennent au jugement, et le dispositif ne juge pas. Il publie des états, et l'interprétation reste au lecteur, avec ses critères à lui.

Cette neutralité est exigeante, parce qu'un lecteur attend un récit. Un monde qui produit des groupes qui se forment et se défont est un récit possible ; je ne le raconte pas, je le mesure. La différence entre les deux est celle entre une observation et une fable.

Un dernier point concerne la temporalité des observables. Certains se lisent à un instant, comme une densité ou un état ; d'autres se lisent sur une fenêtre, comme une cohésion, un taux ou une pente. Comparer un observable instantané à un observable de fenêtre produit des conclusions fausses, même quand les deux chiffres sont justes. La règle est simple : chaque observable porte sa fenêtre, et deux observables de fenêtres différentes ne se mettent pas dans la même phrase.

Cette règle a une conséquence sur les rapports. Un rapport qui affiche côte à côte une densité instantanée et une cohésion agrégée sur une journée ne ment pas, mais il invite à une comparaison qui n'a pas de sens. 

C'est pourquoi la provenance de chaque métrique indique sa fenêtre, et pourquoi le lecteur doit la lire avant le chiffre. Une mesure sans fenêtre est une mesure sans date, et une mesure sans date ne se compare à rien. 

Cette exigence paraît lourde ; elle évite pourtant la faute la plus fréquente des rapports automatiques, qui alignent des chiffres justes et en tirent une comparaison fausse. Une fenêtre déclarée ne rend pas le chiffre vrai, elle rend la comparaison honnête. C'est la différence entre un tableau qui informe et un tableau qui persuade : le premier laisse le lecteur juger, le second décide à sa place.

Ce chapitre a montré ce que la version permet d'observer, et il a tenu une distinction que je ne veux pas laisser se perdre : suivre une entité n'est pas mesurer une population. Des trajectoires traçables et rejouables, des populations viables sur un horizon, des espaces, des groupes en formation et en dissolution, une information qui circule et se dégrade, un indice assorti de ses contributions et de ses réserves : c'est la matière à partir de laquelle la question pourra être instruite, et ce n'est pas la réponse. La différence entre les deux est exactement la différence entre ce chapitre et le chapitre 25.

La réserve est double. Aucune série chiffrée de monde n'est donnée ici, faute de run scientifique exécuté, et aucune visualisation n'est présentée comme une preuve. Les observables ne sont pas garantis stables d'un profil à l'autre, et les phénomènes rares restent invisibles tant qu'aucune métrique ne les nomme. Un lecteur qui prendrait ces lectures pour un résultat aurait sauté le chapitre précédent ; un lecteur qui les prendrait pour rien aurait sauté celui-ci.
