# Chapitre 27. Limites réelles

Un texte qui ne dirait que des réussites serait une brochure. Ce chapitre rassemble les limites du projet, classées par nature : ce que le dispositif n'est pas, les limites de simulation, de méthode, de technique, de couverture de preuve, de provenance, et les questions éthiques.

Ce chapitre pourrait sembler contredire l'ambition d'un texte complet : pourquoi consacrer des pages à ce qui manque ? Parce qu'un projet se définit autant par ses frontières que par son contenu. Un lecteur qui connaît les limites d'un système peut l'utiliser correctement ; un lecteur qui les ignore finira par lui prêter des pouvoirs qu'il n'a pas.

**Pourquoi ce chapitre compte pour la question directrice.** Une réponse honnête inclut ses angles morts. Sans ce chapitre, chaque observation des chapitres précédents pourrait être lue comme une conclusion plus large qu'elle n'est. Écrire les limites protège la question contre les surinterprétations qu'elle ne mérite pas.

## 27.1 Ce que ce dispositif n'est pas

Avant les limites fines, un cadrage net. Ce n'est pas un jeu commercial : il n'y a ni joueur dans le moteur, ni victoire, ni scénario. Ce n'est pas un modèle économique, même si des phénomènes de type économique peuvent apparaître. Ce n'est pas une simulation biologique : les entités ne se reproduisent pas au sens classique et ne vieillissent pas. Ce n'est pas un agent conversationnel : les entités ne parlent pas en langage naturel. Ce n'est pas une société humaine en miniature : c'est un système abstrait dont les phénomènes sociaux sont analogues, jamais identiques.

| Ce que ce n'est pas | Pourquoi le préciser |
| :-- | :-- |
| un jeu commercial | pas de joueur, de victoire ni de scénario |
| un modèle économique | phénomènes analogues, non modélisés |
| une simulation biologique | pas de reproduction sexuée ni de vieillissement |
| un agent conversationnel | pas de langage naturel |
| une société humaine en miniature | analogies sans identité |

Ce cadrage n'est pas de la modestie de façade. Il retire au dispositif des capacités que le lecteur pourrait lui prêter, et il rend ses observations comparables à ce qu'elles sont : des mesures sur un système abstrait.

Une limite de temps mérite d'être ajoutée à ce tableau, parce qu'elle est souvent oubliée. Le monde avance par ticks et par saisons, mais une entité ne perçoit pas le temps comme une durée : elle voit un besoin monter et une culture pousser. Aucune entité ne sait qu'une saison dure quatre jours, et aucune ne peut donc planifier une récolte sur un calendrier. Ce que le monde gagne en réalisme, il le perd en prévoyance possible.

## 27.2 Les limites de simulation

Deux mondes ont existé, et il ne faut pas les confondre. Le monde autonome de la première génération était un plan continu bidimensionnel, sans relief, sans pente, sans maillage de navigation. Il ne simulait pas la matière, il calculait des états. Le monde de la V2 est une grille de colonnes en deux dimensions et demie, avec altitude, objets, contenants, actions matérielles et constructions ; il ne comporte ni cavernes ni surplombs, et ses validations restent partielles.

Une limite surprend toujours, et je la donne telle quelle : dans le monde historique, deux entités pouvaient occuper le même point. Il n'y avait pas de collision entre elles, seulement avec les obstacles. C'est une simplification qui allège le calcul et évite les blocages, mais elle éloigne le modèle d'un espace physique où les corps ne se superposent pas. Le monde de la V2 ajoute une matière et des occupations, sans résoudre la question pour toutes les combinaisons.

Ces limites ne sont pas des défauts cachés : elles définissent le domaine de validité des observations. Ce qui est vrai dans un plan sans relief ne l'est pas nécessairement dans un monde avec terrain.

## 27.3 Les limites de méthode

Une simulation ne prouve rien sur le monde réel. La correspondance entre ses concepts et les sciences humaines est approximative.

C'est la limite la plus profonde, et elle mérite d'être développée. Les mots besoin, croyance, confiance sont employés dans tout ce texte pour décrire des mécanismes, non des états mentaux. Un besoin est un compteur qui monte. Une croyance est un triplet avec une confiance. Ces mots sont commodes, mais ils ne doivent pas faire glisser vers une lecture psychologique. Je m'en sers comme d'un vocabulaire technique, et je rappelle régulièrement qu'une analogie n'est pas une identité.

S'y ajoutent trois limites assumées. Une absence d'émergence n'est pas un échec du projet en soi. Le déterminisme bit-à-bit dépend d'un contexte d'exécution : il vaut pour une version, une graine et une configuration, sur une exécution séquentielle. Et une différence observée sur un seul run peut être un artefact : le nombre de runs nécessaires pour conclure de façon robuste reste une question ouverte.

Une limite de méthode s'ajoute aux précédentes, et elle est inconfortable : la validation par un seul auteur. Les calculs sont testés par des jeux de test, les protocoles sont écrits, mais la relecture indépendante manque. Un test écrit par la même personne qui a écrit le code vérifie la cohérence, pas la justesse de l'intention.

Cette limite ne se corrige pas par un paragraphe. Elle se corrige par la publication : protocoles, seuils, archives et rapports, pour qu'un tiers puisse refaire. C'est l'une des raisons pour lesquelles ce livre décrit les mécanismes avec précision, au risque d'être aride.

## 27.4 Les limites techniques

Le projet est optimisé pour un développeur unique, avec un formatage uniforme et des ressources externes vérifiées à la main. La parallélisation est bornée par le déterminisme : je ne peux pas paralléliser librement des écritures sans introduire un ordre non reproductible.

Les mesures de débit disponibles portent sur le moteur historique, à une version et sur un poste. Elles ne concernent pas le monde de la V2 couplé, et je ne les transpose pas. Le support vise Windows et Linux ; macOS n'est pas prévu.

Une limite d'échelle mérite une phrase : la représentation vise un monde étendu, mais la densité sociale y est faible, ce qui contraint les interactions tant que la population n'est pas montée en effectifs. C'est un compromis documenté, non une découverte tardive.

Une distinction terminologique s'impose ici, parce que les mots disponibles sont trompeurs. Livré veut dire que le code existe et qu'il est vérifié par des tests. Actif veut dire que le comportement change la trajectoire de référence. Calibré veut dire que ses valeurs ont été choisies avec une mesure à l'appui. Trois mots, trois états, et un composant peut être livré, inactif et non calibré en même temps.

Cette distinction explique pourquoi une liste de fonctionnalités ne dit rien de ce qu'un monde produit. Un lecteur qui compte les fonctionnalités livrées surestime ce qu'il observe ; un lecteur qui compte les fonctionnalités actives sous-estime le travail. Le seul décompte honnête est celui des fonctionnalités actives et calibrées, et il est court.

Une conséquence pratique de ces catégories concerne la lecture des métriques. Une métrique calculée sur un système livré mais inactif mesure l'absence du phénomène, et non son absence dans le monde. Une métrique de propagation calculée sans relais mesure la diffusion directe, pas la rumeur. Ces distinctions ne changent pas la valeur du chiffre ; elles changent ce qu'il désigne.

## 27.5 Les limites de couverture

Toutes les capacités prévues ne sont pas livrées, et certaines sont livrées mais inactives.

| Catégorie | Exemples |
| :-- | :-- |
| preuves non publiées | essais de charge de longue durée, reprise de travailleur, parcours d'interface complet |
| livré mais désactivé | saisons, territoires, livres, constructions, inventaire, engagements, contrôle de saillance |
| hors périmètre | rendu interactif complet, ressources spatiales, négociation territoriale, conflit actif |
| spécifié, non implémenté | indice de viabilité dynamique |
| livré en V1, distribution V2 ouverte | installateur de la première version publiée ; acquisition et paquetage des composants du monde |

Deux cas ne doivent pas être confondus avec une capacité livrée. L'indice de viabilité dynamique est spécifié, et aucun moteur ne l'atteste : le chapitre 17 l'a dit, et cette ligne le répète pour la même raison. L'installateur de la première version publiée a été livré ; le paquetage des composants du monde reste à faire, et le chapitre 20 l'a écrit.

Une capacité livrée mais désactivée pose une question de rédaction que je tranche ainsi : elle se décrit comme disponible et inactive, jamais comme active. Une phrase qui dirait « les saisons modulent les réserves » au présent serait fausse si les saisons sont désactivées par défaut.

Un cas concret rend la règle lisible. Deux relevés de la même campagne, faits à deux jours d'intervalle, peuvent différer : l'un sur une machine archivée, l'autre en local, avec un moteur publié absent dans le second. Le second laisse des assertions en échec, et quatre exécutions conditionnelles comptées en échecs si le moteur manque. Les deux relevés sont vrais, et ils ne disent pas la même chose.

La conséquence pratique est celle du chapitre 23 : je cite un relevé avec sa date, sa machine et son assemblage, ou je ne le cite pas. Une moyenne de deux relevés qui ne mesurent pas la même chose serait un chiffre inventé.

## 27.6 Les limites de provenance

Un chiffre peut tromper, et un test vert peut tromper aussi.

Un test vert confirme le comportement qu'il couvre, jamais l'ensemble d'un contrat entre deux composants. Les tests du moteur et ceux d'un émulateur valident des produits distincts, et leur réussite ne démontre pas que les deux simulations soient équivalentes. Aucune preuve d'un composant ne se déduit de la réussite des autres.

Les couvertures de code se lisent avec leur date et leur assemblage : une couverture mesurée sur le moteur n'est pas une couverture du système. Les relevés de tests, les uns après les autres, ne s'additionnent pas : ils changent de périmètre, de version et de machine.

Enfin, un chiffre sans machine, sans version et sans graine n'est pas une mesure, c'est une observation d'atelier. La règle du chapitre 23 s'applique ici : ce qui n'est pas rejouable ne se publie pas. Une provenance partielle n'est donc pas un défaut de forme, c'est une raison de ne pas citer le chiffre. Un chiffre orphelin n'est pas neutre : il circule, il se recopie, et il perd son contexte à chaque copie. C'est ainsi qu'un chiffre d'atelier devient une référence, sans que personne ne l'ait décidé. La règle de provenance est la seule parade connue à ce glissement, et elle coûte une colonne de plus dans chaque rapport.

## 27.7 Les questions éthiques

Le projet soulève des questions qu'il ne résout pas, mais qu'il rend explicites.

La **souffrance simulée** : les entités peuvent mourir et, si le conflit était activé, s'affronter. Une représentation non glorifiante est un choix, et le conflit reste inerte par défaut.

La **tromperie** : simuler le mensonge et la désinformation pose une question de fond, notamment sur ce que le système pourrait suggérer de la désinformation réelle.

La **frontière homme-machine** : un utilisateur observe des entités qui ressemblent à des créatures vivantes, et cette ressemblance est un effet du dispositif, non une propriété des entités.

Le **déterminisme et le choix** : un système déterministe prive-t-il l'entité de choix ? La position du projet est stable depuis le premier chapitre : l'entité a une autonomie fonctionnelle, sans liberté métaphysique.

La position générale est la transparence : mécanismes publics, abstraction annoncée, responsabilité par la documentation des choix. C'est pourquoi la conflictualité collective active reste hors périmètre tant qu'une décision éthique n'a pas été prise.

Une objection prévisible mérite une réponse. Écrire autant de limites, n'est-ce pas se protéger d'avance de toute critique ? La différence entre une limite et une excuse tient à la précision. Une excuse est générale : « c'est difficile ». Une limite est située : tel protocole manque de tel pack, telle métrique mesure l'émission et non la réception. Une limite située peut être vérifiée et contestée ; une excuse ne peut pas.

C'est le critère que j'applique dans ce chapitre. Chaque limite nomme ce qui manque, où cela manque, et à quelle date. Une limite qui ne nommerait rien serait de la rhétorique. Celles de ce chapitre nomment un protocole, un composant, une métrique ou un relevé, et chacune peut être vérifiée par un lecteur qui ouvre le dépôt à la date indiquée. C'est ce qui les distingue d'un avertissement général. Un lecteur qui veut contester ce chapitre n'a pas besoin de me croire : il lui suffit d'ouvrir le fichier cité, à la date citée, et de vérifier si la limite est encore là. Si elle a disparu, il a trouvé une correction à apporter, et le texte aura servi à cela.

## 27.8 Ce que ces limites protègent

Ces limites ne sont pas des aveux de faiblesse. Elles protègent la question. Présenter un comportement spectaculaire comme une preuve d'intelligence, ou un indice comme une validation, aurait détruit la valeur du travail. En écrivant ses limites, je rends le dispositif difficile à mal interpréter, et donc digne de confiance.

Une comparaison aide à comprendre. Un instrument de mesure scientifique publie sa précision et son domaine ; un instrument qui ne le ferait pas serait inutilisable, même s'il tombait juste. Ce texte applique la même règle : chaque observation porte son domaine de validité, et le domaine est étroit.

Une dernière catégorie de limites manque souvent dans les bilans, et je l'ajoute : les limites de l'auteur. Un projet mené par une personne seule hérite de ses angles morts. Certains sujets n'ont pas été examinés, non par choix méthodologique, mais parce qu'ils n'ont pas été vus. Cette limite ne se corrige pas par une phrase ; elle se corrige par la lecture d'autrui, et c'est l'une des raisons pour lesquelles ce texte publie ses protocoles et ses résidus.

Je préfère écrire cette limite que la taire. Un lecteur qui trouve une faiblesse que je n'ai pas nommée ne doit pas conclure que je l'ai cachée ; il doit conclure que je ne l'ai pas vue, ce qui est plus probable et plus utile.

## 27.9 Ce que ce chapitre apporte à la question directrice

Ce chapitre a rassemblé les limites, sans complaisance : domaines non couverts, méthode bornée, plafonds techniques, preuves partielles, chiffres à provenance, questions éthiques.

C'est le pendant nécessaire de tout ce qui précède. La question directrice n'est pas assez solide pour supporter une réponse gonflée ; elle est assez précise pour exiger une réponse bornée, et ce chapitre fixe la borne.

## 27.10 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que la liste soit complète. Une limite inconnue ne s'écrit pas, et son absence ne prouve rien.
- Il ne donne aucune mesure de performance, aucune couverture chiffrée, aucun compte de tests.
- Il ne tranche pas les questions éthiques : il les nomme et indique la position retenue.
- Il ne dit pas quand une capacité désactivée sera calibrée.
- Il ne transforme aucune limite en promesse de correction.
