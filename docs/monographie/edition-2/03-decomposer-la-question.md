# Chapitre 3. Décomposer la question, terme à terme

**Question : peut-on construire un environnement virtuel régi par des lois fondamentales, au sein duquel des entités autonomes peuvent produire des comportements et des structures qui n'ont pas été explicitement programmés ?**

Ce chapitre prend la question au mot, littéralement. Chaque terme est défini, situé dans son histoire, traduit en exigences testables, puis confronté à ce qui est réellement mis en place. C'est le contrat de lecture de tout le texte : quand il dira « émergence », « autonome » ou « lois », le lecteur saura quelle promesse exacte est tenue, et laquelle ne l'est pas.

Une règle d'écriture s'applique ici. Les valeurs citées sont les valeurs par défaut du code à la version décrite. Elles vivent dans les documents de configuration et de contenu de chaque composant (`docs/syne/CONFIGURATION.md`, `docs/syne/DATA_MODEL.md`, `docs/prism/CONTENT_SPEC.md`), et ce chapitre ne recopie que celles qu'il peut dater. Là où une valeur n'a pas été vérifiée à la date de cette édition, la phrase reste sans chiffre : une définition n'a pas besoin d'un nombre pour être utile, et un nombre faux coûte plus cher qu'un nombre absent.

## 3.1 « Environnement virtuel » : un espace où les positions ont des conséquences

Un environnement virtuel n'est pas un décor. C'est un espace calculé où des positions ont des conséquences : se déplacer coûte, voir dépend de la distance et des obstacles, puiser épuise une réserve partagée. Sans conséquences, il n'y a pas de monde, seulement une image.

La tentation historique a été le décoratif : des paysages immenses, des habitants-horloges, des économies immobiles dès que le regard se détourne. LIVEX tranche autrement. Le monde est un plan continu, fini, non torique : les positions sont bornées, et il n'existe pas de passage magique d'un bord à l'autre. Cette borne n'est pas un détail technique. Un tore rend les distances ambiguës et complique toute mesure de voisinage ; un plan borné oblige les entités à se répartir, à se disputer les mêmes lieux, et à subir les limites du monde au lieu de les ignorer.

Des réserves globales font respirer le monde en fin de tick, sans aléa : nourriture, eau, bois, minerai, chacune avec sa régénération propre, parfois nulle. Ce sont des réserves partagées, assumées comme une abstraction globale du modèle de ressources, et déclarées comme telles. Une géographie d'obstacles bloque le pas et masque le regard, et une recherche de chemin permet de contourner. Des rythmes purs, sans aléa, scandent le monde.

Ce qui est construit : un métabolisme aveugle qui contraint sans ordonner. Ce qui ne l'est pas : des sources spatiales par zone dans tous les profils, une physique réaliste, une économie monétaire. Ces éléments sont hors périmètre, et le chapitre 27 les rassemble.

Le mot « virtuel » signale une limite à garder en tête : le monde est logique, pas matériel. Il ne simule pas la matière, il calcule des états. Sa crédibilité ne vient pas du réalisme physique, mais de la cohérence des conséquences. Cette cohérence tient en une règle qui vaut pour tout le texte : aucune action n'est gratuite, et aucune conséquence n'est inventée. Un déplacement consomme, un repas ponctionne une réserve, un message perd de la fiabilité. Rien ne se produit sans cause inscrite.

## 3.2 « Entités autonomes » : décider sans recevoir d'ordres, et sans conscience

Autonome signifie ici fonctionnel, non métaphysique. Une entité autonome sélectionne ses actions sans commande externe, à partir de son état interne et de son modèle faillible du monde. Elle n'a ni conscience, ni volonté, ni libre arbitre au sens philosophique. Je ne prétends pas résoudre le problème philosophique du libre arbitre. Une décision produite par un algorithme peut être autonome au sens technique sans être libre au sens métaphysique.

L'histoire du terme va des automates aux agents BDI. Les architectures BDI, proposées par Rao et Georgeff en 1995, organisent le raisonnement en trois composantes : les croyances (ce que l'entité tient pour vrai), les désirs ou objectifs (ce qu'elle cherche), et les intentions (ce à quoi elle s'engage). Entre les deux extrêmes, les architectures réactives et les fonctions d'utilité ont appris à rendre la décision explicable.

LIVEX opérationnalise cette architecture. Chaque entité reçoit huit traits singuliers tirés autour d'une valeur neutre (source : `docs/syne/DATA_MODEL.md`, § 3.2), six besoins à taux et seuils, la faim, la soif, la fatigue, la sécurité, le social et la curiosité (source : `docs/syne/COGNITIVE_ARCHITECTURE.md`), une perception locale et faillible, une mémoire à décroissance exponentielle, des croyances révisables, un catalogue d'actions aux coûts calibrés, et une décision par utilité transparente.

La fonction d'utilité est la clé de l'autonomie fonctionnelle. Sa forme exacte, avec ses constantes et leur origine, est donnée au chapitre 8 ; sa structure suffit ici :

```text
utilité = (bénéfice − coût − risque) × confiance × personnalité + urgence
```

avec un bonus d'alignement quand l'action sert l'objectif courant, et une urgence qui croît avec le niveau du besoin, majorée lorsque l'objectif vieillit ou devient critique. Le tout sans tirage : la décision est donc rejouable.

Un mot sur ce que « sans commande externe » veut dire exactement, parce que la triche est facile ici. Commander les entités par une règle qui décide à leur place serait un script déguisé : « quand la faim dépasse un seuil, va manger » produit un monde où la faim déclenche l'action, et où la personnalité, le risque et les autres besoins ne pèsent rien. LIVEX évite cette triche par une exigence précise : le seuil ne déclenche pas une action, il génère un objectif. L'objectif entre en concurrence avec les autres par sa priorité, et c'est l'utilité qui tranche entre les actions candidates. Une entité affamée peut donc, selon ses autres objectifs, son risque et sa personnalité, choisir de ne pas manger tout de suite. La commande est remplacée par une préférence, la préférence par un score, et le score par une décision.

Ce qui est construit : des trajectoires singulières produites par des règles communes, tracées dans des enregistrements de décision. Ce qui ne l'est pas : l'apprentissage, le langage naturel et la conscience. Ces trois éléments ne sont jamais affirmés, et une phrase qui les suggérerait serait une faute.

## 3.3 « Lois fondamentales » : peu de règles, aveugles, sans exception narrative

Fondamentales veut dire trois choses : petites, locales, sans cas spécial pour le collectif. Comme en physique, où peu de lois engendrent une grande complexité sans la décrire. L'histoire de cette idée va des automates cellulaires, où des règles minimales produisent des dynamiques riches, aux essaims, où la robustesse naît sans chef. La leçon est constante : contraindre sans ordonner.

LIVEX pose ces lois sous la forme d'une boucle à ordre causal strict, décrite au chapitre 11 : percevoir, se souvenir, croire, s'user, éprouver ses manques, désirer, envisager, peser, trancher, s'engager, agir, encaisser, transformer le monde, raconter, recommencer. Les coûts et les gains sont fixes. La communication est publique, locale et dégradable. Les groupes exigent un minimum de membres et se revoient à intervalle régulier. Les naissances se font par consentement, les morts par dissolution, les territoires par présence, les saisons par le tick.

Aucune règle ne dit « au tick mille, créer un événement » ni « si la population dépasse tel seuil, fonder un village ». Les sept principes du chapitre 2 interdisent l'exception narrative. Ce qui est construit : des lois qui rendent possible sans programmer. Ce qui ne l'est pas : la garantie que le possible advienne. L'émergence reste à observer, jamais promise.

Il faut donner un critère opératoire de ce qu'est une loi fondamentale ici, sans quoi le mot sert à tout. Une règle est fondamentale si trois conditions sont réunies.

- Elle ne mentionne que des grandeurs **locales** : l'état d'une entité, ses voisins proches, la réserve partagée.
- Elle est **la même pour tous** : aucune exception par identité, par rang, par région.
- Elle est **sans mémoire du collectif** : elle ne compte pas les populations, ne mesure pas les tendances, ne se souvient pas des siècles.

Ces trois conditions excluent tout mécanisme qui, sous couvert de simuler le tout, déciderait au niveau du tout. Le moteur ne connaît pas « la société » : il connaît des entités et des voisins. S'il existe quelque part un composant qui regarde le collectif, c'est l'observatoire, et il n'écrit jamais dans le monde.

Cette séparation est une décision de conception, et elle a un coût : elle interdit les mécanismes commodes. Un agrégateur qui constaterait la cohésion d'un groupe n'a le droit d'exister que comme observateur : il mesure des liens qui existent déjà, il ne code aucune structure, et son produit ne revient ni dans le monde ni dans la délibération des agents. Une réserve globale, de son côté, est une abstraction assumée : déclarée comme telle, elle n'est pas présentée comme une grandeur locale. Aucune des deux n'est une exception narrative, parce qu'aucune ne mentionne un tick, un seuil de population ou une structure à produire.

## 3.4 « Comportements et structures non explicitement programmés » : l'émergence faible comme critère

Émergence faible signifie : du surprenant mais analysable. Des propriétés du niveau système, non spécifiées comme objectifs, retraçables aux interactions. Le critère de vérification est une chaîne :

```text
action ← intention ← objectif ← besoin ← croyance ← mémoire ← perception
```

Cette chaîne doit pouvoir être remontée jusqu'aux causes locales, rejouée à graine identique, et accompagnée d'une provenance qui distingue le mesuré, l'absent et le zéro observé.

Ce critère a reçu une définition opératoire à cinq conditions, cumulatives, adoptée le 17 octobre 2026 (source : `docs/governance/realignment/EXPERIMENTAL-VALIDATION-2026-10.md`).

1. Aucune règle ne nomme ni ne programme la structure.
2. Une chaîne causale est reconstruite sur un échantillon de décisions.
3. Elle se reproduit sur plusieurs graines, à configuration identique.
4. Elle disparaît ou change de manière mesurée sous une ablation ou un contraste préenregistré.
5. Elle est mesurée par une statistique définie et seuillée avant le run, avec une provenance à trois états.

Le protocole qui accompagne ces conditions exige le pré-enregistrement des seuils, un nombre minimal de graines, un contre-factuel obligatoire, et l'interdiction de déplacer les critères après observation. Un score composite, un visuel ou une scène isolée restent des illustrations, jamais des preuves.

Ce dernier point mérite une insistance, parce qu'il est le plus facile à trahir. Rien n'est plus tentant, devant une structure spectaculaire, que de conclure qu'une société est née. Je m'interdis ce raccourci. Une structure observée est un **fait** : un groupe s'est formé, à tel tick, avec tels membres. Ce qu'elle **signifie** en termes sociologiques est une **interprétation**, qui n'engage pas le moteur. Et l'**hypothèse** qu'elle représenterait un phénomène social général est une troisième chose, qui demanderait des méthodes et des données hors des moyens de ce projet. Ces trois niveaux ne se confondent jamais.

## 3.5 La grille de lecture

La décomposition produit une grille. Pour chaque terme de la question, voici ce qui est exigé et ce qui est construit.

| Terme de la question | Ce qu'il exige | Ce qui est construit dans l'état décrit |
| :-- | :-- | :-- |
| Environnement virtuel | un espace où les positions ont des conséquences | plan continu borné, réserves partagées, obstacles, rythmes purs |
| Entités autonomes | une décision sans commande externe, explicable | BDI opérationnalisé, utilité transparente, sans tirage |
| Lois fondamentales | des règles locales, aveugles, sans exception narrative | boucle à ordre causal strict, coûts fixes, aucun cas collectif écrit |
| Comportements et structures non programmés | émergence faible, traçable et rejouable | quatre niveaux instrumentés, provenance des mesures, chaînes causales |

J'ajoute la preuve attendue pour chaque ligne, parce que c'est cette colonne qui transforme une promesse en engagement.

| Terme | Preuve attendue | Où elle se lit |
| :-- | :-- | :-- |
| Environnement virtuel | configuration du monde et tests du contenu | chapitre 7, et `docs/prism/CONTENT_SPEC.md` |
| Entités autonomes | tests de cognition et trace de décision | chapitre 8 |
| Lois fondamentales | boucle à ordre strict, absence de cas collectif | chapitre 11 |
| Structures non programmées | moteurs de métriques et analyse causale | chapitres 16 et 17 |

Cette grille n'est pas un résumé : c'est ce que le texte s'engage à ne pas redéfinir en cachette. Chaque chapitre suivant montre comment une ligne est remplie, avec quelle preuve et sous quelle réserve.

Un exemple montre l'usage de la grille. La ligne « environnement virtuel » exige un espace où les positions ont des conséquences. Un chapitre qui décrirait un monde sans coût de déplacement, sans réserve finie et sans obstacle ne remplirait pas cette ligne, quelle que soit la beauté du rendu. La grille empêche donc une dérive fréquente : décrire un décor en croyant décrire un monde. Elle a le même usage pour les trois autres lignes, et c'est pourquoi elle est répétée, sous une forme ou une autre, au début de chaque partie.

## 3.6 Ce que décomposer ne règle pas

La décomposition a un mérite et une limite. Le mérite : elle rend la question instruisible, terme par terme, au lieu de la laisser à l'état de slogan. La limite : elle ne tranche rien. Une exigence formulée n'est pas une exigence satisfaite, et une grille remplie décrit un dispositif, pas un résultat.

Trois réserves accompagnent donc la grille.

La première est que « non explicitement programmé » n'est décidable que relativement à un code, une configuration et une version donnés. Une structure absente nulle part dans la version décrite peut avoir été programmée dans une version antérieure, ou l'être demain. La phrase exacte est donc : rien, dans cette version, ne nomme cette structure.

La deuxième est que les catégories de la grille sont elles-mêmes un choix. Un phénomène qui ne tombe dans aucun des quatre niveaux instrumentés restera invisible, et le texte ne pourra pas dire qu'il n'existe pas : il dira qu'il n'a pas été observé.

La troisième est que la grille ne couvre pas la qualité d'une observation. Une chaîne causale complète peut décrire un événement trivial, et un événement remarquable peut être mal tracé. Les deux défauts sont différents, et le chapitre 5 a montré qu'ils ne se corrigent pas de la même manière.

## 3.7 Ce que ce chapitre apporte à la question directrice

Ce chapitre a transformé une phrase en grille. Il a montré que « environnement virtuel », « autonome », « lois » et « non programmé » ont des définitions opératoires, chacune reliée à un mécanisme réel. Il a aussi posé la limite de l'entreprise : les lois rendent possible, elles ne garantissent pas que le possible advienne.

Le chapitre 4 recule d'un pas. Il situe LIVEX dans les lignées dont il hérite, de la vie artificielle aux agents génératifs, et montre comment chacune a fourni une réponse partielle à la question, dont le projet tente la synthèse. Chaque lignée laisse aussi une dette, et c'est cette dette qui indique où le projet doit être neuf.

## 3.8 Ce que ce chapitre ne permet pas encore de conclure

- Il ne démontre pas que les définitions proposées suffisent à trancher la question. Elles la rendent instruisible, ce qui est déjà beaucoup.
- Il n'établit pas que chaque exigence testable soit satisfaite aujourd'hui. La grille sert à situer ce qui l'est et ce qui ne l'est pas.
- Il ne rend pas la notion de « non explicitement programmé » décidable dans l'absolu. Elle ne l'est que relativement à un code, une configuration et une version.
- Il ne garantit pas que la grille couvre tous les cas d'intérêt. Un phénomène non prévu par les catégories restera invisible.
