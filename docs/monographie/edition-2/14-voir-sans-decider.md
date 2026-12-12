# Chapitre 14. Voir sans décider

Recevoir des données et dessiner un monde sont deux problèmes distincts. Ce chapitre décrit le contrat de lecture du visualiseur : quel message fait autorité, comment un instantané se projette dans une scène, et pourquoi un affichage peut tromper alors même que les données sont justes.

**Pourquoi ce chapitre compte pour la question directrice.** La question demande des structures observables. Or un affichage n'est pas neutre : il sélectionne, lisse, amplifie. Une couleur mal choisie peut faire croire à une alliance qui n'existe pas ; une interpolation trop généreuse peut transformer une oscillation en trajectoire fluide. Ce chapitre est donc celui où je pose une règle de lecture visuelle, pour que ce que le spectateur croit voir corresponde à ce que le monde a produit.

## 14.1 L'instantané fait autorité

Le monde envoie trois sortes de messages : la description initiale, une fois ; les instantanés, un par tick ; les événements, dont les mutations du monde. Leur statut n'est pas le même.

| Message | Fréquence | Statut |
| :-- | :-- | :-- |
| Description initiale | une fois, avant les instantanés | topologie : taille, échelle, cadence, obstacles |
| Instantané | un par tick | source de vérité de l'état courant |
| Mutations du monde | ponctuel | changements d'obstacles, utiles au journal |
| Événements typés | ponctuel | décisions, actions, communications, groupes |

La règle de consommation est explicite : l'instantané est la référence, les événements servent au journal et aux effets ponctuels. Un événement peut décrire une modification qui figure aussi dans l'instantané du même tick ; l'appliquer une seconde fois produirait un doublon. Le cas typique est un obstacle détruit : l'événement le signale, et l'instantané suivant ne le contient plus. Appliquer les deux conduit à supprimer deux fois la même chose.

Cette règle n'est pas un détail d'implémentation : elle définit ce que le spectateur voit comme vrai. Un rendu qui recomposerait l'état à partir des seuls événements dériverait, parce qu'un flux d'événements peut perdre un message là où un instantané complet se corrige à chaque tick.

## 14.2 Construire le décor avant le premier tick

L'ordre de la séquence de préparation n'est pas protocolaire, il est structurel. Le visualiseur doit construire son décor avant que le premier instantané n'arrive, à partir de la topologie de la description initiale.

Un piège est documenté par le projet : la liste des obstacles peut être vide dans un monde valide. Un rendu qui conclurait « aucun obstacle reçu, donc le monde n'est pas prêt » attendrait indéfiniment, ou pire, construirait un décor sans obstacles puis les verrait apparaître. La règle est donc de distinguer l'absence de donnée de la donnée vide, la même distinction, transposée au rendu, que celle qui gouverne l'observatoire entre un zéro observé et un zéro non mesuré. Un monde sans obstacle est un monde où les entités voient loin ; ce n'est pas une erreur de transport.

Cette distinction paraît mineure et elle est la source d'une famille entière de défauts. Une liste vide, un champ manquant, un tableau présent mais de longueur nulle : trois situations que le code doit traiter séparément, et qu'un raccourci confond volontiers. Le projet paie cette rigueur dans chaque client, parce qu'un client qui comble un vide par une valeur plausible produit une image fausse sans jamais lever d'erreur.

## 14.3 Projeter un instantané

La projection d'un instantané dans une scène suit des étapes stables.

**Les entités.** Chaque entité du monde possède un objet dans la scène, identifié de façon persistante. Une entité qui meurt libère son objet ; une entité qui naît en crée un. Cette persistance d'identité est ce qui permet de suivre une entité à l'écran sans la confondre avec sa voisine.

**Les positions.** Elles sont converties par un facteur d'échelle unique et centralisé. Deux conversions divergentes dans deux graphes produiraient un monde en double, et c'est le genre d'erreur qui ne se voit pas tant que tout est immobile.

**Les groupes.** La couleur d'une entité dérive de son appartenance à un groupe déclaré par le monde. Le rendu n'infère aucune communauté : il affiche celles que le moteur a formées. Cette règle est la plus importante du chapitre, et j'y reviens au § 14.7.

**Les états internes.** Besoins, objectifs et croyances peuvent être projetés en indicateurs, barres, teintes, panneaux, mais uniquement comme lecture, jamais comme source.

**Les signaux.** Un message est public et local ; sa portée est une donnée du monde, pas une décision du rendu.

Un principe traverse ces étapes : le rendu ne déduit rien. Une valeur qu'il ne reçoit pas reste absente ; une couleur qu'il invente serait une interprétation déguisée en donnée.

## 14.4 La cadence n'est pas celle du monde

Le monde avance par ticks ; l'écran se rafraîchit à sa propre cadence. Le rendu interpole donc entre deux états reçus.

Cette interpolation a trois conséquences qu'il faut assumer.

Elle **adoucit** les trajectoires : une entité qui change de direction brusquement apparaîtra en courbe. Un spectateur qui mesure une vitesse sur l'image mesure la courbe, non le tick. Elle **retarde** légèrement l'image : le monde affiché est en retard d'un intervalle d'interpolation. Elle ne doit **jamais** être réinjectée dans le monde : un rendu qui renverrait sa position interpolée comme une correction serait une source de non-déterminisme.

Il faut donc lire un rendu comme une traduction : fidèle sur les positions, approximative sur les instants, muette sur les décisions. Quand une question porte sur un instant précis, la trace du moteur fait foi, pas l'image.

## 14.5 Un flux troué ne fabrique pas de tick

Voici la propriété la plus utile du dispositif, et la plus difficile à croire avant de l'avoir vue. Un flux peut avoir des trous, et le client ne doit pas les combler.

Le comportement attendu tient en trois phrases. L'état publié reste le dernier tick reçu. Il n'avance pas seul pendant le silence. Il ne produit aucun tick intermédiaire. Une déconnexion déclare le flux dégradé, sans fabriquer de tick pour compenser.

Ce comportement a été vérifié sur la surface de service que l'outil de session consomme : un rejeu de flux comportant un trou de plusieurs ticks montre que l'état publié ne bouge pas pendant le silence et reprend au tick suivant reçu (relevé du 17 octobre 2026, mentionné ici pour sa date, non comme une garantie de version).

Une réserve est déclarée, et je la reprends parce qu'elle borne ce que le dispositif prouve : le service ne représente pas l'ancienneté du dernier instantané. Un flux connecté mais silencieux n'est pas distingué d'un flux vivant, parce que le contrat de transport ne prescrit ni monotonie de tick ni champ d'ancienneté. Un observateur qui regarde l'écran ne peut donc pas savoir, à l'image seule, si le monde avance ou s'il est figé. Cette limite est un fait du contrat, pas un oubli du rendu, et le chapitre 16 montre comment l'observatoire la traite de son côté.

## 14.6 Le visualiseur tel qu'il est

Le visualiseur de la V2 n'est plus une scène Unreal. C'est une application .NET qui s'appuie sur Silk.NET, livrée avec l'hôte et publiée comme binaire autonome ; les paquets Unreal et l'entrée de greffon ont été retirés le 12 décembre 2026 (`docs/prism/RESPONSIBILITIES.md`, et `docs/prism/RENDERING_SPEC.md` pour la spécification du visualiseur). La validation graphique sur Windows et Linux est différée : le code est livré, l'aspect final n'est pas validé sur les deux systèmes.

Le visualiseur connaît trois modes. Un mode client, qui se connecte à un hôte par un point d'accès de lecture. Un mode embarqué, qui héberge un hôte dans le visualiseur. Un mode de rejeu, qui relit un fichier de flux.

Deux mécanismes portent la même idée que le reste du chapitre. La file d'attente d'une connexion vivante est bornée : au-delà d'une limite, les changements les plus anciens sont sautés et la session se resynchronise sur le prochain instantané complet, sans jamais bloquer le flux. Un client lent perd donc des images, et il ne ralentit pas le monde. C'est la traduction, côté rendu, de la règle du flux best-effort que le chapitre 12 a posée.

Un dernier détail a valeur d'avertissement. Le visualiseur peut afficher des silhouettes de démonstration, construites depuis des instantanés enregistrés, désactivables par une option, et qui ne représentent pas un flux vivant. Une capture montrant ces silhouettes ne prouve rien sur un run. C'est exactement le genre de confusion que ce chapitre cherche à rendre impossible.

En mode client, la grille du visualiseur vient de l'instantané de l'hôte, et les changements de région sont appliqués à cette grille : le visualiseur ne génère pas un monde qu'il prétend vivre. Cette phrase ferme une tentation fréquente : afficher un décor plausible quand les données manquent, pour que l'image soit belle. Le projet préfère une image pauvre à une image inventée.

## 14.7 Ce que l'écran montre réellement

Il faut être précis sur ce que le visualiseur dessine, sinon la règle de lecture reste abstraite. Les entités apparaissent comme des silhouettes simples, des volumes d'une colonne sur une colonne et deux de haut, colorés selon leur état, avec un marqueur de l'action en cours (`docs/prism/RENDERING_SPEC.md`, § 2). Les matériaux utilisent une palette intégrée et un grain discret calculé dans le programme d'affichage, sans texture ni ressource externe.

Ce niveau de détail est un choix, et il faut le défendre plutôt que le subir. Une silhouette qui porterait un visage, une démarche, une émotion, inviterait le spectateur à lire une intériorité que le modèle ne contient pas. Une boîte colorée dit ce qu'elle sait : une position, un état, une action. Elle ne raconte pas d'histoire, et c'est précisément ce qui la rend utilisable comme instrument. Le jour où un rendu plus riche existera, la règle ne changera pas : il devra montrer ce que le monde déclare, et rien de plus.

Le marqueur d'action mérite une mention, parce qu'il est la seule fenêtre du rendu sur la décision. Il indique ce que l'entité fait au tick affiché, sans indiquer pourquoi. Le pourquoi se lit dans la trace de décision, côté moteur, et le chapitre 8 a montré ce qu'elle contient. Un spectateur qui voudrait comprendre une conduite à partir de l'image seule se tromperait d'instrument : l'image montre le geste, la trace explique le choix.

## 14.8 Enregistrer et rejouer

L'enregistrement et le rejeu ne sont pas des conforts de démonstration. Ce sont les seuls moyens de regarder deux fois la même chose.

Un flux enregistré, une enveloppe par ligne, peut être relu au rythme voulu, y compris à un rythme très lent ou d'un seul coup. Un phénomène bref, une rencontre, un changement de groupe, devient alors inspectable image par image, sans dépendre de la vitesse du monde ni de la réactivité de la machine. C'est le pendant visuel de la reprise exacte décrite au chapitre 11 : le moteur garantit qu'un run peut être repris à l'identique, et l'enregistrement garantit qu'un flux peut être revu à l'identique.

La différence entre les deux garanties vaut d'être précisée. La reprise exacte porte sur l'état et sur la trajectoire future : elle restaure le générateur et tout ce qui influence la suite. Le rejeu d'un flux porte sur ce qui a été publié : il restitue les trames reçues, dans leur ordre et avec leurs trous éventuels. Un fichier de flux ne permet donc pas de continuer un run, et un instantané ne permet pas de revoir une scène sans calculer le monde. Les deux instruments sont complémentaires, et aucun ne remplace l'autre.

Une limite du rejeu découle de ce qui précède : un flux troué reste troué au rejeu. Le fichier enregistre ce qui est arrivé au client, pas ce que le monde contenait. Un rejeu fidèle d'un flux incomplet donne une image incomplète, et c'est encore une fois la bonne réponse : l'instrument restitue ce qu'il a, et déclare le reste absent.

## 14.9 Trois interdits

Trois interdits structurent cette partie, et ils reprennent les interdits du projet.

**Ne pas décider.** Aucune règle du rendu ne modifie le monde. Un décor ne change pas un comportement, et un clic ne doit pas devenir une commande déguisée.

Chacun de ces interdits a une application concrète, et il vaut mieux la nommer que la laisser à l'interprétation. Ne pas décider signifie qu'aucun élément d'interface ne produit une action sur le monde : ni un bouton qui déplace une entité, ni un glissement qui modifie un objet, ni un raccourci qui force une récolte. Le contrôle dont dispose le spectateur porte sur la session, démarrer, suspendre, reprendre, arrêter, jamais sur le contenu du monde. Un outil d'inspection peut montrer, il ne peut pas corriger.

**Ne pas inférer.** Aucune structure, groupe, communauté, réseau, ne doit être dessinée si le monde ne l'a pas déclarée. Une couleur de groupe vient du monde ; une proximité à l'écran n'est pas une appartenance. Cette règle est celle qui protège le plus directement la question directrice : si le rendu déduisait des communautés à partir de distances, tout regroupement visuel deviendrait une « structure émergente », et le projet pourrait se féliciter d'avoir trouvé ce qu'il aurait lui-même dessiné.

**Ne pas promettre.** Une visualisation ne prouve rien. Un rassemblement à l'écran n'est pas une société ; c'est une image, à lire avec les mêmes précautions qu'une métrique.

Le dernier interdit concerne l'humain plutôt que la machine : une image frappe plus qu'un tableau, et c'est pourquoi elle doit être encadrée. Un lecteur qui verrait une foule colorée conclurait à une organisation ; le même lecteur devant un tableau de cohésions conclurait à une mesure. Le rendu doit donc rester en retrait, et le texte doit dire ce qu'il ne montre pas.

## 14.10 Ce que ce chapitre apporte à la question directrice

Ce chapitre a établi comment un monde devient visible sans devenir faux. La hiérarchie des messages, la construction du décor avant le premier tick, l'interdiction d'inférer, l'interdiction de réinjecter l'interpolation et l'aveu de la cadence forment ensemble une règle de lecture : ce que le spectateur voit est une traduction du monde, avec ses conventions explicites, et non une interprétation du rendu.

C'est ce qui permet de dire qu'une structure observée à l'écran l'a bien été dans le monde. Sans cette règle, le rendu serait le lieu idéal d'une illusion confortable : montrer une coordination qui n'existe pas. Un spectateur ne peut pas distinguer, à l'image, une organisation que le monde a formée d'un simple voisinage que la caméra a rendu lisible. Cette confusion est la raison d'être de tout le chapitre, et elle ne se corrige pas par un meilleur rendu : elle se corrige par une règle.

## 14.11 Ce que ce chapitre ne permet pas encore de conclure

- La fidélité visuelle n'est pas mesurée : rien n'établit qu'un spectateur juge correctement une structure à partir de l'image, et la validation graphique sur les deux systèmes est différée.
- L'interpolation n'est pas validée comme reconstruction exacte des trajectoires entre deux ticks.
- Les choix de représentation, couleurs, indicateurs, échelles, ne sont pas standardisés et pourraient induire des lectures différentes.
- L'ancienneté du dernier instantané n'est pas représentée : un écran figé et un écran vivant peuvent se ressembler.
- Une capture d'écran ne constitue pas une preuve. Elle documente une impression, pas un fait.
