# Chapitre 11. La boucle, l'ordre causal et la reprise exacte

Le monde a une matière, les entités ont une cognition. Il manque un temps partagé : un ordre qui décide ce qui arrive d'abord, et à quelle fréquence. Ce chapitre décrit la boucle, l'unité de temps, l'ordre causal et la reprise exacte. Il fusionne deux chapitres de l'édition 1, parce qu'ils racontent la même chose en deux temps : un monde qui avance selon un ordre, et un monde que je peux arrêter sans le briser.

Une simulation peut avancer de deux manières : par événements, où chaque action se produit quand elle se produit dans un temps continu, ou par pas discrets, où le monde avance par tranches d'un temps égal. J'ai choisi les pas discrets, et ce choix n'est pas un détail d'implémentation. Un temps continu est plus naturel, mais deux exécutions d'un même monde en temps continu ne se ressemblent plus, parce que les instants s'entrelacent de manière imprévisible. Un temps discret impose à toutes les entités la même grille, si bien que la même graine produit toujours la même histoire. Le tick n'est donc pas seulement une unité de temps : c'est la condition de la reproductibilité.

**Pourquoi ce chapitre compte pour la question directrice.** Une horloge partagée est ce qui permet à plusieurs personnes de se donner rendez-vous : sans elle, chacun vit dans son temps propre, et rien de commun ne peut se produire. Sans temps partagé, je ne pourrais ni comparer deux exécutions, ni remonter une cause, ni dire qu'un phénomène s'est reproduit. La boucle pose la condition de comparabilité sans laquelle la question resterait une impression.

## 11.1 Le tick est une unité de causalité

L'unité de temps est le tick. Par défaut, un tick vaut une minute simulée, et le moteur avance à dix ticks par seconde réelle, soit un rapport de un à dix entre le temps réel et le temps simulé (source : `docs/syne/SIMULATION_LOOP.md`, § 1, document stable au 17 septembre 2026). La cadence et la durée simulée d'un tick sont configurables ; le profil de représentation les change, et l'échelle temporelle recale alors les grandeurs continues du monde, ce que le chapitre 7 a décrit du côté du métabolisme.

Un fait du monde hôte ne se convertit pas dans cette échelle, et je préfère le dire que le lisser. Une journée dure quatre cent quatre-vingts ticks dans le contenu de PRISM (`docs/prism/CONTENT_SPEC.md`, § 7), alors que la référence de SYNE compte mille quatre cent quarante ticks pour vingt-quatre heures (même document SYNE, § 1). Les deux énoncés viennent de documents différents, datés différemment, et ne se déduisent pas l'un de l'autre : soit un tick d'hôte ne vaut pas une minute, soit la journée du monde n'est pas de vingt-quatre heures. Je ne tranche pas à la place des documents, et je n'écris aucune conversion. Ce que je retiens de solide : le tick est l'unité commune, et une journée de contenu est un nombre de ticks, pas une durée d'horloge.

Le tick n'est pas seulement une unité de temps, c'est l'unité de causalité. À chaque tick, les entités perçoivent, évaluent et agissent dans un ordre déterminé. Les conséquences d'une action dans un tick n'affectent le monde qu'en fin de tick, et n'influencent donc les décisions qu'au tick suivant. Cette **fenêtre causale fermée** est ce que le code exécute : la perception et la délibération lisent un état figé en ouverture de tick, les effets sont mis en file, puis appliqués en lot à la fermeture (`syne/Simulation.Core/Actions/TickCommitBuffer.cs`, et l'étape correspondante du pipeline cognitif). Un test dédié, `CausalWindowTests`, constate qu'aucune entité ne perçoit un effet produit dans le même tick.

L'idée que la pause et la reprise ne changent rien vaut d'être appuyée, parce qu'elle est contre-intuitive. Dans beaucoup de simulations, mettre en pause perturbe l'état : un minuteur réel s'est écoulé, un tampon s'est vidé, l'ordonnancement a bougé. Ici, le temps réel d'attente n'entre dans aucun calcul ; seul compte le nombre de ticks accomplis. Un run mis en pause pendant une heure reprend exactement là où il s'était arrêté. C'est cette propriété qui rend l'observation interactive compatible avec la mesure : je peux suspendre un run, regarder, discuter, puis le reprendre, sans altérer ce que j'ai observé.

## 11.2 Les quinze étapes sont une grille de lecture

La boucle de référence compte quinze étapes, dans un ordre causal strict.

| # | Étape | Ce qu'elle fait |
| --: | :-- | :-- |
| 1 | Percevoir | lire les entités, ressources et obstacles proches |
| 2 | Mettre à jour la mémoire | stocker les observations, appliquer la décroissance |
| 3 | Réviser les croyances | intégrer les informations reçues |
| 4 | Mettre à jour l'état interne | énergie, fatigue, état physiologique |
| 5 | Mettre à jour les besoins | calculer les niveaux courants |
| 6 | Générer ou actualiser les objectifs | depuis les besoins non satisfaits |
| 7 | Générer les possibilités | actions candidates |
| 8 | Évaluer les possibilités | score d'utilité |
| 9 | Délibérer | choisir l'action |
| 10 | Définir une intention | engager l'entité sur cette action |
| 11 | Exécuter l'action | appliquer l'action |
| 12 | Produire des conséquences | effets sur l'entité et sur le monde |
| 13 | Modifier le monde | mise à jour de l'environnement |
| 14 | Produire des événements | événements observables |
| 15 | Nouvelles perceptions | retour au début |

Cette table est une grille, et il faut la lire comme une chaîne, non comme une liste. Chaque étape consomme ce que la précédente a produit : je ne peux pas évaluer une possibilité avant de l'avoir générée, ni générer un objectif avant d'avoir mesuré un besoin, ni mesurer un besoin avant d'avoir perçu. L'ordre n'est pas une convention, c'est une dépendance. Le respecter garantit que chaque décision repose sur un état cohérent, non sur un état à moitié mis à jour.

La distinction entre la boucle conceptuelle et son exécution est le point où beaucoup de lectures se trompent. Conceptuellement, chaque entité parcourt les quinze étapes à chaque tick. En pratique, l'ordonnanceur regroupe les étapes par sous-système et leur donne des fréquences différentes : le mouvement et les contraintes immédiates tournent à chaque tick, les besoins et la perception locale à une fréquence moyenne, la délibération à une fréquence adaptative, l'analyse et les agrégations à une fréquence faible. Ces optimisations ne changent pas la sémantique : ce qui est calculé à un tick donné est ce que la boucle conceptuelle aurait calculé, à un coût moindre.

Le niveau de détail applique le même principe à l'espace. La fréquence de décision suit une puissance inverse de deux selon l'éloignement, et une décision n'est réévaluée que lorsque le tick courant est un multiple de l'intervalle ; sinon, l'action courante est poursuivie en report. Les zones chiffrées du document de référence datent d'un monde continu qui n'existe plus, et je ne les recopie pas : le principe survit, les bornes non. Ce report n'introduit aucun aléa : il répète une décision déjà prise.

L'équité du dispositif mérite un mot, parce qu'espacer la délibération d'une entité lointaine pourrait la désavantager. Le mécanisme espace la délibération, jamais la prise en compte des contraintes vitales : le mouvement continue à chaque tick, la perception vitale reste assurée, et seule s'espace la pesée des actions candidates. Un agent qui déciderait à chaque tick ferait presque toujours le même choix, parce que ses besoins et ses perceptions varient lentement. Le dispositif exploite cette inertie ; il ne crée pas de biais systématique.

Un raffinement est livré, désactivé par défaut : un contrôle de saillance qui remplace le report systématique par une reconsidération déclenchée par un signal interne, avec un filet de sécurité périodique. Il est hors trajectoire de référence tant que son effet n'est pas mesuré, et je ne le décris pas comme actif.

## 11.3 La chaîne de traçabilité

De cette séquence découle une chaîne, réutilisée dans tout le texte :

```text
Action ← Intention ← Objectif ← Besoin ← Croyance ← Mémoire ← Perception
```

C'est cette chaîne que l'analyse causale reconstruit, et c'est elle qui distingue un monde inspectable d'un modèle opaque. Dans un modèle opaque, je vois une action et je ne sais pas d'où elle vient : un réseau de neurones produit une sortie, et je peux au mieux la commenter. Ici, chaque flèche est un objet identifiable et mesurable. Une action vient d'une intention, qui vient d'un objectif, qui vient d'un besoin, qui vient d'une croyance, elle-même issue d'une mémoire, elle-même issue d'une perception. Je peux donc répondre à la question « pourquoi cette entité a-t-elle fait cela ? » en remontant les flèches, sans invoquer une intuition.

Cette chaîne a un coût, et je préfère le nommer. Elle impose que chaque étape laisse une trace, donc que la décision porte ses preuves. Une entité qui choisit sans laisser de trace serait moins chère à calculer et inutilisable pour l'analyse. Le projet paie ce coût par choix, et le chapitre 8 a montré que la trace de décision est devenue un objet du contrat, avec ses candidats, leurs scores et leur provenance.

## 11.4 L'ordre d'itération n'est pas une loi causale

À l'intérieur d'un tick, les entités sont traitées par identifiant croissant. La communication s'exécute en une passe, diffusion puis relais. La révision des groupes s'intercale après les décréments de croyances et de confiance, et avant la fusion des naissances. La mortalité, la réduction des effectifs, le cycle des réserves, puis le drainage des événements ferment le tick.

Chacune de ces positions encode une dépendance. Traiter les entités par identifiant croissant garantit que la décision d'une entité ne dépend jamais de l'ordre accidentel de parcours d'une collection. La communication en une passe, diffusion avant relais, garantit qu'un message relayé au tick t ne peut pas être relayé deux fois dans le même tick par la même entité, ce qui borne la propagation. La révision des groupes intervenant après les décréments de confiance signifie qu'un groupe est jugé sur les relations mises à jour, non sur celles du tick précédent. La mort, placée après les naissances, garantit qu'un nouveau-né ne meurt pas dans le tick de sa naissance.

Il faut pourtant être précis sur ce que vaut l'ordre d'itération. C'est un détail d'exécution, pas une loi causale. Deux runs à configuration et graine identiques, dont les entités ont été insérées dans un ordre inversé, produisent exactement la même empreinte d'état complète ; un test d'invariance d'ordre le constate (`CausalOrderInvarianceTests`, comparaison à plusieurs ticks avec contrôle de divergence par graine). Cette distinction est importante pour un lecteur qui voudrait déduire une règle de priorité du fait qu'une entité porte un petit identifiant : il n'y en a pas. L'ordre d'itération sert à rendre le calcul reproductible, pas à favoriser qui que ce soit.

Une exception est déclarée, et je la reprends telle quelle. Le prélèvement sur un gisement reste séquentiel, dans l'ordre des identifiants : une action terminale doit savoir si elle a réussi avant d'appliquer son effet sur le besoin, et différer le prélèvement imposerait soit une révision après coup du résultat, soit une double dépense silencieuse. La conséquence visible est bornée à la quantité d'un stock partagé, jamais à la perception d'une entité. C'est le seul endroit où l'ordre d'itération a un effet observable, et il est nommé.

## 11.5 Le hasard est dérivé, jamais global

Aucune de ces étapes ne consomme de tirage aléatoire global. Là où un hasard est nécessaire, déplacement pseudo-aléatoire, incompréhension d'un message, il est dérivé d'un hachage stable des identifiants et du tick, jamais du générateur global. La conséquence est nette : l'avancement du générateur reste minimal, et deux runs à même graine produisent la même trajectoire.

Ce point est plus profond qu'une règle de style. Un générateur global partagé crée des couplages invisibles : l'entité qui tire un nombre décale la suite de toutes les autres, si bien qu'un changement local, une entité de plus, un message de plus, altère l'histoire entière. En dérivant chaque tirage de sa cause, je rends les hasards indépendants les uns des autres. Ajouter une entité change son histoire et celles de ses voisins, pas celle du monde entier.

Le générateur lui-même est `xoshiro256**`, amorcé par `splitmix64` à partir de la graine. Son état tient en quatre mots de soixante-quatre bits, ce qui le rend sérialisable, condition nécessaire pour la partie suivante. Un générateur dont l'état ne serait pas sérialisable, ou dont le comportement dépendrait de la plateforme, est interdit.

## 11.6 Sauvegarder n'est pas reprendre

Un monde qui ne peut être arrêté ni repris n'est pas un instrument, c'est une démonstration. La persistance garantit deux choses, et la seconde est beaucoup plus exigeante que la première.

La **sauvegarde** capture l'état complet du monde à un tick donné. La **reprise exacte** reprend à ce tick et poursuit de façon que les événements produits soient exactement les mêmes qu'une exécution ininterrompue.

La différence mérite d'être appuyée. Sauvegarder, c'est photographier : j'écris l'état, n'importe qui peut le relire. Reprendre exactement, c'est restaurer aussi l'état caché qui influence l'avenir : la position du générateur, les croyances, les mémoires, les files de messages. Une sauvegarde qui restaurerait les positions sans le générateur produirait une reprise plausible et fausse : le monde redémarrerait, mais sa trajectoire divergerait.

Deux formats coexistent. Un format JSON, simple et inspectable, utile au débogage. Un format SQLite, transactionnel, adapté à l'évolution du schéma et aux requêtes analytiques. Les deux partagent un codec déterministe : à un état donné correspond une représentation canonique, indépendante de la culture et de la plateforme.

Le schéma relationnel compte onze tables, dont l'identité du run, l'état par tick, les entités, les ressources, les groupes, les événements, les messages et les métriques. La colonne capitale est l'état par tick, qui porte l'instantané déterministe complet. La base porte sa version dans son en-tête interne, à la valeur deux (`docs/syne/PERSISTENCE.md`, § 5, relevé du 17 septembre 2026), tandis que le codec JSON versionne séparément. Je n'écris pas le numéro du codec : deux documents du corpus donnent des valeurs différentes, et je ne veux pas choisir à leur place.

La séparation entre l'instantané et les tables est un compromis assumé. L'instantané permet de continuer, parce qu'il contient tout. Les tables permettent d'analyser, parce qu'elles offrent des colonnes, des index et des jointures. Une analyse pourrait se faire à partir du seul instantané, mais requêter un document imbriqué est malaisé. Un peu de redondance pour un gain d'exploitabilité, sans que la vérité du monde en dépende : si les tables étaient corrompues, la reprise resterait possible à partir de l'instantané.

## 11.7 Ce que contient l'instantané

L'instantané contient tout ce qui est nécessaire pour poursuivre sans discontinuité : le monde, au trait près, entités et réserves en place ; la cognition par entité, besoins, mémoire et sa séquence, croyances, confiance, files de messages non éphémères, taux de succès, intention, trace de décision avec ses preuves et ses candidats rejetés ; les groupes actifs et le prochain identifiant de groupe ; l'état du générateur ; l'identité du run.

| Contenu | Sauvegardé | Reconstruit |
| :-- | :--: | :--: |
| Dimensions, obstacles | oui | |
| Entités (traits, positions) | oui | |
| Réserves en place | oui | |
| Besoins, croyances, mémoire | oui | |
| Confiance, intentions, décision reportée | oui | |
| Groupes actifs, prochain identifiant | oui | |
| État du générateur | oui | |
| Grille spatiale | | oui |
| Cache de cheminement | | oui |
| Tampons par tick | | oui |

La règle de la dernière colonne est simple : tout ce qui est dérivable est reconstruit. Reconstruire la grille spatiale plutôt que la sauvegarder élimine toute possibilité de divergence entre la grille et les positions, puisque la grille est une pure fonction des positions. Sauvegarder la grille aurait introduit un risque : une grille désynchronisée, écrite dans un fichier, restaurée telle quelle, produirait des comportements incohérents. Ne conserver que ce qui ne peut pas être recalculé supprime cette classe entière de défauts.

L'identité du run mérite une ligne, parce qu'elle sert à toute la comparaison. L'instantané porte un hash canonique de configuration, insensible à l'ordre des clés et sensible aux valeurs, et un hash d'état, reproductible pour deux runs identiques et divergent avec la graine. Une empreinte d'identité rassemble les versions du moteur et du schéma, la graine et le hash de configuration. Une valeur absente y est déclarée absente, jamais inventée.

La garantie est constatée par un test de reprise : un run relancé depuis un instantané produit exactement le même hash qu'un run ininterrompu. Le nom du test existe dans le corpus et je le cite pour que le lecteur puisse le retrouver, sans prétendre qu'il passe aujourd'hui : la revue technique n'a pas publié de compte arrêté.

## 11.8 La sauvegarde automatique

Une sauvegarde peut être déclenchée automatiquement tous les mille ticks, avec un nombre maximal de sauvegardes conservées de cinq, valeurs par défaut. L'écriture est atomique : soit elle réussit entièrement, soit elle ne laisse aucune trace. Si le programme s'arrête au milieu d'une sauvegarde, l'état précédent reste intact.

La sauvegarde est purement en écriture. Elle ne consomme aucun tirage aléatoire et n'altère donc pas la trajectoire. Ce point est un cas particulier d'une règle générale : tout ce qui est observé est en lecture seule vis-à-vis de la simulation. Un observateur peut sauvegarder, journaliser ou diffuser sans jamais perturber ce qu'il observe. La règle paraît élémentaire ; elle est souvent violée dans les grands systèmes, où l'observabilité modifie l'observé.

## 11.9 Migrer, ou périr avec son format

Le format de persistance est un contrat. Un monde sauvegardé doit pouvoir survivre à plusieurs versions du logiciel, à condition de prévoir une version de schéma et des mécanismes de migration. La version de schéma évolue indépendamment de la version de l'application. Un ajout est mineur, une suppression ou un changement de sens est majeur.

Cette discipline est la contrepartie de la promesse d'archive. Un format d'archive n'est utile que s'il traverse le temps ; un monde archivé aujourd'hui doit pouvoir être rouvert dans deux ans, même si le schéma a évolué. C'est pourquoi la version est enregistrée dans la base elle-même, et pourquoi tout changement de structure s'accompagne d'une migration.

## 11.10 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré que le temps du monde est un temps causal : quinze étapes, un ordre strict, des fréquences distribuées, un niveau de détail qui espace sans fausser, un hasard dérivé de ses causes. Il a montré ensuite que ce monde peut être arrêté et repris sans discontinuité.

Les deux moitiés tiennent ensemble. Sans temps causal, il n'y aurait rien à reprendre : un monde sans avant ni après ne se compare pas. Sans reprise exacte, il n'y aurait pas d'observation longue : une confiance qui se construit, un groupe qui se dissout, une saison qui revient demandent des durées que je ne peux pas observer d'une traite. La boucle et la persistance sont les deux conditions matérielles de la question directrice, avant même qu'elle soit posée à des entités.

## 11.11 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que la trajectoire de référence soit la bonne. Il établit qu'elle est reproductible, ce qui est une condition, pas un résultat.
- Il ne donne aucune mesure de performance. Le coût du tick n'est pas un fait publié pendant la revue, et je ne l'avance pas.
- Il ne règle pas la discordance des échelles de temps entre les documents du corpus, signalée au § 11.1.
- Il ne dit rien des mondes qui n'ont pas été sauvegardés au bon moment : la reprise exacte suppose un instantané valide, et un instantané absent ne se reconstitue pas.
