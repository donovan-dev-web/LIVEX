# Chapitre 21. Le retrait d'Unreal : récit d'une décision

Le 12 décembre 2026, le propriétaire du projet a tranché en une phrase : « Unreal on supprime. » Ce chapitre raconte cette décision, ce qu'elle a retiré, ce qu'elle a coûté, et ce qu'elle a appris. Ce n'est pas un chapitre d'histoire de l'architecture : c'est le récit d'un abandon, avec ses raisons et ses résidus.

**Pourquoi ce chapitre compte pour la question directrice.** Un projet qui garde tout ne choisit rien. La question directrice demande un environnement régi par des lois, et un environnement régi par des lois suppose une autorité unique sur l'état du monde. Tant que deux représentations du monde coexistaient, le projet n'avait pas cette autorité. Le retrait d'Unreal est l'acte qui a rendu la propriété du monde unique, et donc la question posée à un monde unique.

## 21.1 Ce que la première génération était

La première génération de PRISM était une application Unreal. Elle portait une représentation du monde, et un greffon exposait aux Blueprints les contrats du moteur de décision. Un rendu affichait ce que la cognition avait décidé, sans décider lui-même.

Cette architecture avait une vertu : elle montrait vite. Elle avait un défaut, qui est devenu rédhibitoire : la représentation vivait dans la même chaîne que le monde, et le projet ne savait plus qui détenait l'état. Un rendu qui lit le monde peut le corriger ; une scène qui calcule une position peut en devenir la source ; un plugin qui expose des contrats peut devenir un second interprète de ces contrats.

Le chapitre 13 a décrit la réponse : un hôte sans fenêtre détient le monde, et un visualiseur le lit. Le présent chapitre décrit le coût de cette réponse, c'est-à-dire tout ce qu'il a fallu retirer pour qu'elle soit vraie.

## 21.2 La décision et son raisonnement

La décision est datée et signée : 12 décembre 2026, décision du propriétaire, consignée avec son guide d'exécution (`docs/reviews/REV-64-RETRAIT-UNREAL-LDK-2026-12-12.md`, et `docs/governance/ROADMAP.md` § 8). Deux autres pièces portent le même fait : la section 5 de `docs/prism/RESPONSIBILITIES.md`, qui décrit la répartition des responsabilités après le retrait, et l'entrée du `CHANGELOG.md` datée du 12 décembre 2026, qui consigne le retrait au même titre qu'un changement de version.

Le raisonnement tient en trois constats, que le document de retrait reprend. Premièrement, la V2 est un hôte .NET autonome : elle n'a plus besoin d'un moteur tiers sur le poste. Deuxièmement, un composant sans lecteur est un résidu : les archives externes n'étaient plus lues par personne, et un fichier qui décrit des archives que rien ne lit est une dette déguisée en documentation. Troisièmement, une mention vivante d'un composant retiré est un mensonge par omission : un lecteur qui trouve « Unreal » dans une page d'installation croit devoir installer Unreal.

La décision a une conséquence méthodologique, et c'est elle qui m'intéresse ici. Le retrait n'a pas consisté à supprimer du code : il a consisté à supprimer des **chemins**. Un composant disparaît vraiment quand aucun script, aucun manifeste, aucun test et aucune page ne le nomme plus comme disponible.

## 21.3 Ce qui a été retiré

Deux composants ont quitté le manifeste d'installation : l'application de première génération, version 1.0.0, et le greffon, version 1.1.0. Tous deux étaient des archives externes sous licence du moteur. Sept composants restent : l'outil de session, le moteur de décision, l'observatoire, l'hôte du monde, le visualiseur, le contenu et les ressources.

Avec eux ont disparu leurs moyens de transport : un fichier d'entrées externes qui déclarait trois archives pour près d'un gigaoctet, un script de paquetage, un script de vérification d'actifs, la lecture du fichier descripteur du greffon dans le script de contrôle des versions, la branche de construction des distributions externes, remplacée par un refus explicite, et le téléversement d'actifs externes dans les deux scripts de livraison.

Côté outil de session, quatre objets sont tombés ensemble : la carte du composant de première génération, la posture dite commandée avec son port d'observation, le profil d'immersion et son verrou, et l'exigence matérielle qui demandait un projet Unreal. Le sélecteur de modes du monde, hôte ou visualiseur, est resté : il ne concernait pas Unreal.

Cette énumération paraît technique, et elle l'est. Elle porte pourtant une leçon de conception : un composant ne vit pas seulement dans son code. Il vit dans les manifestes, dans les scripts de livraison, dans les profils, dans les tests, dans les notices et dans les pages du site. Retirer le code sans retirer le reste laisse un composant fantôme, qui n'existe plus mais que tout le monde croit disponible.

Un détail de licence mérite une ligne, parce qu'il n'est pas seulement technique. Les deux composants retirés étaient distribués sous une licence du moteur, et cette mention figurait dans les notices. La retirer n'est pas un nettoyage : c'est la conséquence juridique du retrait. Tant qu'un produit déclare une licence, il déclare aussi que le composant correspondant existe. Un composant retiré qui garderait sa ligne de licence laisserait une obligation sans objet.

Le retrait touche enfin les scripts de livraison, et c'est là qu'il devient vérifiable. Une branche de construction des distributions externes a été remplacée par un refus explicite : si quelqu'un tente une ancienne commande, elle échoue au lieu de produire une distribution incomplète. Un refus explicite vaut mieux qu'un silence : il indique que le chemin a été retiré volontairement, et non qu'il s'est cassé.

## 21.4 Ce que le retrait a coûté

Le coût se mesure en mentions, et le relevé du 12 décembre 2026 en donne l'ordre de grandeur : cent quarante-six fichiers nommaient Unreal, cent vingt-huit nommaient le greffon, neuf nommaient la licence du moteur. Sur ces fichiers, une partie est historique, et l'autre est vivante : quatre-vingt-trois pages vivantes ont dû recevoir une phrase de retrait datée.

C'est le vrai prix. Supprimer un composant demande de distinguer, fichier par fichier, ce qui est une trace du passé et ce qui est une promesse du présent. Une revue datée qui mentionne Unreal en 2025 est une archive : la réécrire falsifierait l'histoire. Une page d'installation qui mentionne Unreal est une promesse : la laisser en place tromperait le lecteur. Le même mot exige deux traitements opposés selon le fichier qui le porte.

Le retrait a aussi coûté une partie de la démonstration. Deux cas de test ont été retirés et trois réécrits, parce qu'ils vérifiaient des plans de maintenance et d'installation du greffon. Ces cas ne testaient pas le monde ; ils testaient un chemin qui n'existe plus. Un test qui vérifie un chemin mort est pire qu'un test absent : il occupe une place et donne une fausse assurance.

Le retrait a aussi modifié la façon de nommer les choses. Avant, un document pouvait dire « PRISM » sans préciser la génération, et le lecteur devait deviner s'il s'agissait de l'application ou de l'hôte. Après le retrait, la même ambiguïté devient impossible dans les pages vivantes, parce qu'un seul objet porte encore ce nom. Un retrait clarifie le vocabulaire par élimination, et c'est un effet secondaire utile. Le gain est modeste, mais il se mesure : une phrase ambiguë de moins, c'est un lecteur qui n'a pas à demander de quelle génération je parle.

## 21.5 Ce que le retrait n'a pas touché

Un point mérite d'être dit avec précision, parce qu'il va contre ce qu'un plan automatique aurait fait. Le plan de retrait prévoyait de supprimer deux chapitres de la monographie consacrés à la première génération. Ils ont été conservés tels quels, par une règle du propriétaire : la monographie est une trace historique datée, et je ne réécris pas l'histoire.

Cette exception est plus qu'une indulgence. Elle sépare deux régimes de vérité. Un document de référence décrit ce qui est disponible : il doit être mis à jour, sinon il ment. Un document historique décrit ce qui a été : il doit rester, sinon la trace des décisions se perd. La même phrase « PRISM est une application Unreal » est fausse dans un manuel et vraie dans un chapitre daté de 2025.

Deux résidus graphiques ont également été conservés et déclarés : une maquette d'interface qui porte encore la carte de la première génération, et une icône protégée par le propriétaire. Ils figurent dans la liste des résidus connus, avec leur raison. Je préfère cette liste à une disparition silencieuse : un résidu déclaré ne trompe personne.

La conservation des chapitres historiques a une contrepartie, et je la nomme. Un texte qui garde ses traces doit dire au lecteur où il se trouve dans le temps. Un chapitre daté de la première génération décrit un état qui n'existe plus ; sans date visible, il se lirait comme une description actuelle. La règle du propriétaire conserve donc le contenu, et la date fait le tri. C'est pourquoi ce texte cite les documents avec leur date chaque fois qu'ils décrivent un état passé.

## 21.6 Ce qui reste à trancher

Le document de retrait laisse sept points ouverts, et je les reprends parce qu'ils disent l'état réel de la décision.

Le sort d'un travail en cours conservé dans une remise de version appartient au propriétaire : il n'a pas été supprimé, et son contenu est consigné. Un composant fictif du monde de démonstration subsiste, décrit comme une couche de représentation sans moteur, et sert un scénario d'absence : le retirer supprimerait ce scénario et son contrôle. Les deux traces graphiques mentionnées ci-dessus attendent une décision. La monographie garde ses chapitres sans note de retrait : l'ajout d'une note datée reste possible. Le site n'a pas été compilé après modification, donc le rendu d'un bandeau de retrait n'est pas vérifié. La recette d'installation sur machine propre n'a pas été rejouée. Enfin, les archives déjà publiées sur la plateforme de distribution relèvent d'une action manuelle, hors dépôt.

Cette liste est désagréable à lire, et c'est son intérêt. Un retrait déclaré complet qui laisserait sept points ouverts serait un demi-mensonge. Un retrait qui publie ses restes est un travail fini au sens où tout est nommé, même ce qui n'est pas fait.

Deux de ces points méritent d'être compris, parce qu'ils expliquent pourquoi un retrait ne se termine pas par une suppression. Le travail conservé dans une remise de version n'appartient pas à celui qui nettoie : il appartient à celui qui l'a laissé. Le supprimer sans accord aurait détruit un travail non inventorié, et c'est exactement ce qu'un nettoyage ne doit jamais faire. La règle appliquée est simple : je consigne le contenu, je ne décide pas de son sort.

Le composant fictif du monde de démonstration est un cas plus subtil. Il ne correspond à aucun programme réel, il sert un scénario d'absence, et le retirer supprimerait un test d'interface. Un composant fictif est une donnée de démonstration, pas une promesse de produit ; mais un lecteur qui verrait son nom dans le code pourrait croire le contraire. La décision reste ouverte, et elle est ouverte parce qu'elle a deux coûts opposés : garder un nom ambigu, ou perdre un scénario.

Une difficulté pratique du retrait mérite d'être nommée, parce qu'elle se reproduira. Le mot cherché apparaît dans des textes où il ne désigne pas le composant : une licence nomme un moteur, un article parle d'un concurrent, un rapport cite un outil de rendu. Un retrait automatique par recherche de chaîne produirait des phrases fausses, du type « ce composant a été retiré » appliqué à une licence tierce. Chaque mention a donc été lue, et non remplacée en masse.

Cette lecture manuelle explique le coût. Un retrait par script aurait demandé une heure et laissé des erreurs ; une relecture des pages vivantes a demandé des jours et laissé une liste de résidus. Le choix est cohérent avec la règle du texte : un fait vérifié gagne, et une substitution automatique n'est pas une vérification.

## 21.7 Ce que la décision a appris

Quatre leçons se dégagent, et elles valent au-delà de ce cas.

**Un composant vit dans ses mentions.** Le code est la partie facile. Les manifestes, les scripts, les profils, les tests et les pages sont la partie longue, et c'est là que se joue la vérité d'une disponibilité.

**Deux régimes de vérité coexistent.** Le document de référence se met à jour ; le document historique se conserve. Confondre les deux produit soit une documentation périmée, soit une histoire falsifiée.

**Un test d'un chemin mort est une dette.** Il ne vérifie rien d'utile et rassure à tort.

**Une règle du propriétaire prime sur un plan.** Le plan prévoyait de supprimer deux chapitres ; la règle de conservation de la monographie l'a emporté, et le document de retrait écrit cet écart au lieu de le masquer.

## 21.8 Ce que le retrait laisse au lecteur

Un lecteur qui arrive après le retrait trouvera encore le mot Unreal dans ce texte, et il doit savoir comment le lire.

Il le trouvera dans ce chapitre, où il est le sujet. Il le trouvera dans les chapitres historiques de la monographie, où il décrit ce qui existait. Il ne le trouvera pas dans une page d'installation, parce qu'aucune ne le nomme plus. Cette règle de lecture vaut pour tout composant retiré : une mention datée est une archive, une mention au présent dans un mode d'emploi est une erreur. C'est une consigne de lecture, et non une convention de style : elle permet au lecteur de savoir, sans consulter le dépôt, si la phrase qu'il lit décrit le présent du projet ou son passé.

Le retrait laisse aussi une méthode réutilisable. Pour retirer un composant, je procède en six temps : inventorier les mentions, séparer les traces historiques des promesses vivantes, retirer les chemins de construction et d'installation, retirer les profils et les tests du chemin mort, ajouter une phrase datée sur chaque page vivante, et publier les résidus. Cette méthode n'est pas propre à Unreal, et c'est ce qui la rend utile.

## 21.9 Ce que ce chapitre apporte à la question directrice

Ce chapitre a raconté un retrait : deux composants, leurs transports, leurs profils, leurs tests, et des centaines de mentions à trier. Il a montré pourquoi ce retrait était nécessaire : sans lui, deux représentations du monde coexistaient, et la question directrice n'aurait pas eu un monde unique à interroger.

Il a montré aussi comment un projet assume un abandon : en datant la décision, en énumérant ce qui tombe, en publiant le coût, en conservant l'histoire et en listant les restes. Un abandon silencieux aurait laissé des composants fantômes ; un abandon bavard laisse une trace vérifiable.

## 21.10 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que le retrait soit complet. Sept points restent ouverts, et le document qui les liste porte la date du 12 décembre 2026.
- Il ne décrit pas la première génération en détail : ses chapitres historiques existent dans la monographie, et ce chapitre ne les remplace pas.
- Il ne dit rien de la valeur de cette architecture. Elle a été retirée pour une raison de propriété du monde, non parce qu'elle était mal faite.
- Il ne donne aucune mesure de l'effort de retrait. Les comptes de fichiers sont des comptes de mentions, pas des heures.
- Il ne promet pas que le site sera vérifié, ni que les archives publiées hors dépôt seront retirées. Ces deux actions dépendent d'un tiers ou d'une machine.
