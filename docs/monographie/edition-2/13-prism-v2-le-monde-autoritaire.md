# Chapitre 13. PRISM V2 : le monde autoritaire

Une simulation peut être représentée par une scène, mais elle n'a pas besoin d'une scène pour exister. La V2 pousse cette distinction jusqu'au code : un processus .NET sans fenêtre détient l'état physique du monde, et un visualiseur facultatif se contente de le lire. Le nom qui désignait une représentation Unreal désigne maintenant le monde lui-même.

L'édition précédente décrivait une migration en cours. Ce n'est plus le cadre. L'extraction du monde hors de SYNE est achevée, l'hôte détient le monde, la session se contrôle, et le visualiseur fonctionne comme client. Ce chapitre décrit cet état, et dit aussi ce qui n'est pas encore prouvé.

**Pourquoi ce chapitre compte pour la question directrice.** La question demande un environnement régi par des lois fondamentales. Une loi qui vivrait dans le même processus que celui qui décide ne serait pas une loi : ce serait une convention interne, modifiable par le décideur. En séparant le monde de la cognition, la V2 fait du monde une autorité extérieure : il accepte ou refuse, il ne négocie pas. C'est la condition pour que les entités rencontrent une contrainte qui ne vient pas d'elles.

## 13.1 Un monde sans scène

La solution se divise en contrats, noyau, contenu, hôte, bots et visualiseur. Le noyau porte les règles déterministes. Le contenu compile un pack de données en règles exécutables. L'hôte prépare le monde, distribue les commandes, déroule les phases du tick et expose le contrôle et les flux. Les bots exécutent des campagnes sans fenêtre graphique. Le visualiseur construit une représentation facultative.

Cette organisation répond à une question simple : où vit le monde ? La réponse est l'hôte, et nulle part ailleurs. Un visualiseur qui détiendrait une copie autoritaire du monde créerait deux vérités, et deux vérités divergent toujours. Un client de rendu qui calculerait une position créerait une troisième vérité. Le projet supprime la question en n'ayant qu'une autorité.

Le monde est une grille horizontale bornée de colonnes en deux dimensions et demie. Chaque colonne possède une altitude et des couches déterminées par le contenu. Les régions organisent le stockage et le calcul ; les positions restent des coordonnées entières. Il n'y a ni cavernes, ni surplombs, ni volume dense.

Ce choix de modèle est un compromis assumé, et il vaut d'être défendu. Un monde volumique coûte cher en mémoire et en calcul, et il n'apporte rien à la question posée : chercher de l'eau, cultiver du blé, porter une pierre et se rencontrer ne demandent pas de troisièmes étages. La grille garde des pentes, des constructions et des ressources accessibles en surface, ce qui suffit à produire des contraintes de trajet, donc des décisions. Un monde plus riche n'aurait pas rendu la question plus profonde ; il aurait rendu la mesure plus chère.

Une colonne n'est pas un simple point du plan. Elle porte une altitude, des couches, et parfois un objet posé, un contenant, une culture en croissance. C'est cette épaisseur locale qui donne au monde sa matière : un bloc de pierre doit être atteint, un objet doit être porté, un contenant doit être ouvert. Sans cette épaisseur, une entité se déplacerait dans un espace abstrait où rien ne résiste ; avec elle, chaque geste a un préalable, et chaque préalable coûte du temps. La logistique naît de là, et non d'une règle qui l'exigerait.

Le prix de cette autorité unique mérite d'être nommé, parce qu'il est réel. Le décideur ne peut plus lire l'état du monde dans sa propre mémoire : il reçoit, il traduit, il croit, et parfois il se trompe. Une part de la complexité du système a été déplacée du monde vers la cognition. Ce déplacement est exactement ce que la question directrice demande : une entité qui doit se faire une idée d'un monde qu'elle ne possède pas.

Les dimensions et les bornes de la grille sont des paramètres du contenu, et je les cite une fois, avec leur source et leur date, plutôt que de les semer dans le texte : un monde de deux cent cinquante-six colonnes de côté, une altitude de zéro à soixante-trois, seize régions (`docs/prism/CONTENT_SPEC.md`, relevé du 2 novembre 2026). Ce sont des valeurs de contenu, non des lois du moteur : un autre pack pourrait en choisir d'autres, et le code ne changerait pas.

## 13.2 Ce que la V2 déplace vraiment

La V1 avait un moteur qui possédait à la fois le monde et la cognition, et un rendu qui affichait le résultat. La V2 déplace la propriété du monde : c'est PRISM qui tient l'état physique, et SYNE qui décide.

Ce déplacement a une conséquence que je veux nommer clairement, parce qu'elle a coûté plusieurs mois. Le monde n'est plus un modèle interne au décideur. Une entité ne modifie pas le monde en écrivant dans sa propre mémoire : elle envoie une commande, et le monde l'accepte ou la refuse. Le refus est une réponse ordinaire, non une erreur de transport. Une entité qui tente de récolter un bloc vide reçoit un refus, et ce refus devient pour elle une observation.

Cette séparation introduit une forme de friction absente de la V1. Dans la V1, une entité qui croyait qu'un gisement existait pouvait agir sur cette croyance, puisque le monde était un objet partagé en mémoire. Dans la V2, elle agit sur une demande, et le monde peut dire non. La croyance fausse devient donc coûteuse et visible : elle produit un refus, un déplacement inutile, une perte d'énergie. C'est exactement le genre de conséquence que la question directrice demande : une erreur de croyance qui se paie dans le monde, et non dans un rapport.

## 13.3 La génération et ses empreintes

La génération du monde s'appuie sur une graine et des opérations entières. Une même graine doit produire le même terrain, et cette égalité n'est pas une intention : elle est vérifiée par des empreintes épinglées par des tests et par un rapport de porte (`docs/prism/G2-REPORT.md`).

Cette discipline mérite un mot, parce qu'elle est le pendant de tout ce que le chapitre 11 a décrit côté cognition. Un monde généré avec des flottants dépendants de la plateforme produirait des terrains presque identiques, et « presque » suffit à rendre deux runs incomparables. Les opérations entières suppriment cette classe de divergence. L'empreinte du monde devient alors une identité : deux runs qui partagent l'empreinte partagent le terrain, et toute différence observée ensuite vient des décisions, pas du décor.

## 13.4 Le tick du monde

Le monde avance par ticks, et chaque tick suit un ordre fixe : lire les commandes, exécuter les phases, publier les changements. Une action n'est pas une animation : c'est une opération sur l'état, qui réussit ou échoue, et qui laisse une trace.

C'est ici que la V2 se distingue le plus nettement de la V1. Dans la V1, une entité allait chercher une réserve globale. Dans la V2, elle vise un bloc, un objet, un contenant ; il lui faut un outil, du temps, et parfois un emplacement libre. La matière impose sa logistique, et cette logistique est ce qui rend la coopération intéressante à observer, sans qu'aucune ligne de code ne l'exige.

Le monde porte aussi un temps physique. Une journée dure quatre cent quatre-vingts ticks, une saison quatre jours, et les cultures poussent par stades dont la durée et la sensibilité saisonnière sont déclarées dans le pack de contenu (`docs/prism/CONTENT_SPEC.md`, § 7). Ce temps n'est pas décoratif : il crée des fenêtres. Semer trop tard ne donne rien, récolter trop tôt ne donne presque rien, et une entité qui ne sait pas lire une saison le découvre par ses pertes. Aucune entité ne reçoit l'information « c'est l'hiver » : elle observe que le monde produit moins, ou elle ne l'observe pas.

Un budget de déplacement par tick et un avantage de vitesse sur chemin bornent le mouvement. Ces deux paramètres disent une chose simple et importante : la distance coûte, et le coût dépend du terrain et du trajet. Un monde où le déplacement serait gratuit ne serait pas un espace, ce serait un graphe. Le chapitre 7 a décrit ce que ce coût fait au métabolisme ; ici, je retiens seulement que le monde l'impose, et que la cognition le subit.

## 13.5 Deux contrats, un troisième flux

PRISM ne décide pas à la place des entités, et SYNE ne touche pas au monde. Le lien tient dans deux contrats.

- **Le contrat de commande** : SYNE envoie une intention, PRISM l'accepte ou la refuse. Un refus est une réponse, pas une erreur de transport.
- **Le contrat d'observation** : PRISM publie l'état et les événements ; SYNE les traduit en croyances. Une observation manquante n'est pas un silence neutre : c'est un état du monde que l'entité doit gérer.

Un troisième flux sert l'observation externe : le flux de lecture, destiné à l'observatoire et au visualiseur. Il ne sert pas à décider, et c'est pourquoi il peut être échantillonné, allégé, transporté sans mettre le monde en danger.

La distinction entre les trois flux est la clé de lecture de toute la partie. Le contrat de commande est étroit, versionné, et son refus est une donnée. Le contrat d'observation est la seule source de vérité pour une entité qui veut savoir où elle est. Le flux de lecture est une commodité d'analyse, sans autorité. Confondre le troisième avec le second est l'erreur la plus fréquente d'un nouveau venu : il branche un outil d'analyse sur le flux de lecture et croit ensuite mesurer ce que le monde a montré, alors qu'il mesure ce que le flux a bien voulu transmettre.

Le contrat entre SYNE et PRISM porte une version en vigueur, et une proposition de version majeure existe sans être active. Je renvoie au chapitre 12 pour la règle de compatibilité ; ici, je retiens seulement qu'un contrat de commande se juge sur ce qu'il refuse, pas sur ce qu'il accepte.

## 13.6 Le journal du monde

Le monde tient un journal. Les événements du monde sont publiés, horodatés par le tick, et permettent de reconstituer ce qui s'est passé sans relire tout l'état. Un événement dit ce qu'un instantané ne dit pas : qui a fait quoi, et quand.

Cette complémentarité vaut d'être précisée, parce qu'elle est souvent mal comprise. L'instantané dit l'état : où sont les entités, ce qu'elles portent, ce que contiennent les stocks. Le journal dit la transition : ce qui a été posé, retiré, récolté, refusé. Un lecteur qui ne lit que l'instantané voit un monde ; un lecteur qui ne lit que le journal voit une histoire. La mesure sérieuse a besoin des deux, et c'est pourquoi le chapitre 12 insiste sur la hiérarchie entre les deux.

Un journal a aussi une vertu de diagnostic qui n'apparaît pas dans les instantanés : il montre les refus. Une entité qui demande dix fois la même chose et reçoit dix refus ne se distingue pas, dans un instantané, d'une entité immobile. Dans le journal, elle est visible, et cette visibilité est souvent le point de départ d'une enquête.

## 13.7 Le visualiseur est un client

Le visualiseur ouvre une fenêtre et lit. Il ne calcule pas le monde, ne corrige pas l'état, ne remplace pas l'hôte. Il peut relayer les ordres de contrôle à l'hôte, démarrer, mettre en pause, reprendre, arrêter, quitter. L'hôte reste l'autorité, et le monde ne démarre aucun tick avant l'ordre de départ.

Cette hiérarchie a une conséquence méthodologique que je pose ici et que le chapitre suivant développe : une capture d'écran n'est pas une preuve de fonctionnement. Ce qui prouve, c'est une empreinte, un rejeu, un journal. Le rendu aide à comprendre ; il ne certifie rien.

## 13.8 Les portes et ce qu'elles disent

Le registre des portes porte l'état du projet, et je renvoie à lui plutôt que de le recopier, parce qu'un état change et qu'un livre daté ne doit pas prétendre au présent. Le registre nomme pour chaque porte ce qu'elle décide, si son critère est écrit, quelle preuve existe, où son statut se lit et qui en est propriétaire (`docs/governance/PORTES-G0-G8.md`, critères relus le 12 décembre 2026).

Trois situations y coexistent, et les distinguer est plus instructif que de compter les portes vertes.

Certaines portes disposent d'un rapport et d'une empreinte : la génération, le contrat, les chaînes de production, l'allègement de SYNE. Ces portes sont franchies au sens où une preuve existe et qu'elle est datée.

La porte du budget de performance est ouverte et déclarée non bloquante pour l'implémentation fonctionnelle ; le budget n'est pas tenu au dernier relevé, et un levier a été mesuré puis écarté. Cette phrase est désagréable et je la garde : un monde qui tourne lentement reste un monde, mais je ne peux pas prétendre qu'il tourne vite.

La porte de la livraison orchestrée est bloquante : il manque une session réelle archivée et une recette sur machine propre. Les portes de l'expérience et de la livraison finale ne sont pas exécutables aujourd'hui, faute de protocole exécutable ; sans protocole, il n'y a rien à conclure.

Écrire cela n'est pas un aveu. C'est ce qui distingue un compte rendu d'une brochure, et c'est aussi la raison pour laquelle ce texte ne promet aucune date : une porte bloquante ne se franchit pas par une phrase.

## 13.9 La frontière avec la V1

La V1 existe encore comme histoire. C'était un projet Unreal, un greffon qui exposait les contrats de SYNE aux Blueprints, un rendu qui ne décidait rien. Elle est décrite dans les chapitres d'histoire, et elle reste utile à comprendre : c'est en constatant qu'une scène ne peut pas être l'autorité que le projet a choisi un hôte sans fenêtre.

Un fait daté doit être dit ici, parce qu'une édition précédente aurait laissé croire le contraire. Les paquets Unreal de PRISM et l'entrée de greffon ont été retirés le 12 décembre 2026 ; les publications sont désormais des binaires .NET autonomes, hôte et visualiseur (`docs/prism/RESPONSIBILITIES.md`, § sur l'installateur, relevé du 12 décembre 2026). Une chaîne de construction Unreal hors intégration continue n'a donc plus d'objet pour PRISM. Décrire un rendu Unreal au présent serait faux, et je ne le fais pas.

La frontière est simple à énoncer et difficile à tenir : la V1 représentait un monde décidé ailleurs ; la V2 est ce monde. Un texte qui mélange les deux fait perdre au lecteur la seule distinction qui compte.

## 13.10 Ce que ce chapitre permet d'affirmer

PRISM V2 est un monde physique simulé, déterministe et rejouable, qui ne dépend pas d'un rendu pour exister. Il publie des observations et un journal, il refuse des commandes, il se contrôle depuis l'outil de session. Ses empreintes et ses performances se lisent à la source, avec leur date.

Ce que ce chapitre ne permet pas d'affirmer : qu'un monde ainsi réglé produise de la coopération. Cette question n'appartient pas à PRISM ; elle appartient aux expériences, et les expériences n'ont pas encore eu lieu.

## 13.11 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que le modèle de monde soit suffisant. Une grille sans volume produit des contraintes, pas nécessairement des contraintes intéressantes.
- Il ne donne aucune mesure de performance, et la porte correspondante n'est pas tenue.
- Il ne prouve pas que la séparation des processus améliore quoi que ce soit. Elle rend la contrainte extérieure ; elle ne garantit pas que cette contrainte produise de la vie sociale.
- Il ne décrit pas la version majeure proposée du contrat SYNE↔PRISM, qui n'est pas en vigueur.
- Il ne dit rien des mondes futurs : le contenu est un pack, et un autre pack changerait les nombres de ce chapitre sans changer son architecture.
