# Annexe D. Décisions d'architecture retenues

**État de cette annexe** : arrêtée au 12 décembre 2026. Elle ne liste que les décisions qui tiennent encore et qui ont un effet visible dans le livre. Une décision remplacée n'y figure pas : elle vit dans son document, avec son statut.

**Règle de lecture.** Une décision d'architecture se juge à son effet. Cette annexe donne, pour chaque décision retenue, ce qu'elle change dans le monde ou dans le livre. Une décision sans effet visible est une note de réunion, pas une décision.

## D.1 Le monde appartient au monde

**Décision.** Le monde physique est tenu par un composant unique, autoritaire, sans fenêtre. La cognition ne l'écrit pas : elle envoie des commandes, et le monde accepte ou refuse.

**Effet dans le livre.** C'est la décision qui structure les chapitres 6, 13 et 22. Elle explique pourquoi deux représentations du monde ne peuvent pas coexister, et pourquoi le retrait de la première génération a rendu la question posable.

**Ce qu'elle interdit.** Une cognition qui déplace un agent sans commande acceptée. Un rendu qui décide de l'état physique.

## D.2 Le monde est une grille de colonnes

**Décision.** Le monde est borné, découpé en régions, et décrit par colonnes en deux dimensions et demie : une altitude par colonne, avec des blocs et des surcharges.

**Effet dans le livre.** Les chapitres 8 et 13 décrivent un espace où les positions ont des conséquences, sans cavernes ni surplombs. La navigation se fait en surface.

**Ce qu'elle interdit.** Un espace tridimensionnel libre, et par conséquent toute affirmation sur un monde souterrain.

## D.3 La pile est en .NET, sans fenêtre obligatoire

**Décision.** Le noyau du monde et la cognition sont écrits en .NET. Le rendu est un client facultatif, qui lit un flux publié.

**Effet dans le livre.** Cette décision rend possible l'observation sans contact du chapitre 15 et l'installation sans moteur graphique du chapitre 20. Elle explique aussi pourquoi le livre parle de protocole et non d'interface.

**Ce qu'elle interdit.** Un monde qui ne pourrait tourner que dans une fenêtre.

## D.4 Le déterminisme est une contrainte de conception

**Décision.** Le monde calcule en arithmétique entière et tire son hasard à compteur. Aucun générateur non contrôlé n'entre dans une trajectoire.

**Effet dans le livre.** Le chapitre 23 entier. Sans cette décision, aucune comparaison de runs ne serait possible, et la campagne d'octobre n'aurait pas eu de verdict.

**Ce qu'elle interdit.** Une parallélisation libre des écritures, et tout algorithme dont le résultat dépend d'un ordre non fixé.

## D.5 Les actions sont des primitives atomiques

**Décision.** Une action réussit entièrement ou échoue entièrement. Un déplacement qui tombe sur un obstacle laisse l'agent sur place.

**Effet dans le livre.** Le chapitre 9 décrit une décision qui aboutit à une action vérifiable, et le chapitre 12 une boucle sans effet partiel. Une trajectoire se lit alors comme une suite d'états, non comme une suite d'intentions.

**Ce qu'elle interdit.** Un état intermédiaire invisible, qui rendrait toute reprise ambiguë.

## D.6 L'inventaire a une capacité

**Décision.** Les ressources stockables entrent dans un inventaire borné, avec un poids et des emplacements.

**Effet dans le livre.** Cette décision crée la rareté locale qui rend le commerce et la constitution de réserves observables. Elle rend aussi la famine possible, ce que le chapitre 24 raconte.

**Ce qu'elle interdit.** Un agent qui transporte une quantité illimitée, et donc l'abondance sans coût.

## D.7 Le raisonnement par moyen-fin reste individuel

**Décision.** Un agent peut construire un plan candidat par objectif, avec des alternatives, sans modifier le système de décision.

**Effet dans le livre.** Le chapitre 9 décrit des plans alternatifs, et le chapitre 10 montre que deux agents aux mêmes règles peuvent suivre des plans différents.

**Ce qu'elle interdit.** Une planification collective implicite : aucun plan n'est partagé entre agents par le moteur.

## D.8 Les engagements pèsent sur la confiance

**Décision.** Une promesse est une structure, et son respect ou son abandon modifie la confiance.

**Effet dans le livre.** Le chapitre 11 décrit une confiance qui se gagne lentement et se perd vite, avec un mécanisme, non par métaphore.

**Ce qu'elle interdit.** Une confiance qui monterait sans interaction.

## D.9 Le transport de référence est HTTP et WebSocket

**Décision.** Le transport est un protocole de messages textuels sur deux canaux : des requêtes pour la lecture, un flux pour le temps réel.

**Effet dans le livre.** Cette décision explique pourquoi un instantané peut être demandé à tout moment, et pourquoi un tick peut être paginé. L'annexe A en donne les versions.

**Ce qu'elle interdit.** Un couplage par mémoire partagée, qui rendrait la reproductibilité dépendante d'un processus unique.

## D.10 Le plafond de réponse est paginé

**Décision.** Un tick qui dépasse un plafond de réponse est renvoyé en pages, avec un curseur.

**Effet dans le livre.** Le chapitre 22 décrit un monde qui peut publier un tick volumineux sans perdre de données, et un consommateur qui doit lire toutes les pages.

**Ce qu'elle interdit.** Une troncature silencieuse, qui ferait passer un tick incomplet pour un tick complet.

## D.11 Une décision retirée, et pourquoi elle figure ici

**Décision retirée.** Une optimisation de recherche de chemin par champs de distance précalculés a été acceptée, puis retirée après mesure, le 29 novembre 2026.

**Effet dans le livre.** Elle illustre la règle du chapitre 5 : une décision se juge à sa mesure, et une mesure peut la retirer. Une annexe qui ne listerait que les décisions gagnantes donnerait une fausse idée du travail.

**Ce qu'elle apprend.** Le statut d'une décision n'est pas un jugement sur celui qui l'a prise. C'est un état, daté, révisable.

## D.12 Ce que cette annexe ne recopie pas

Elle ne recopie ni les contextes complets, ni les alternatives examinées, ni les conséquences détaillées de chaque décision. Ces éléments vivent dans les documents de décision, à leur date.

Elle ne dit pas non plus quelles décisions sont en cours de discussion. Une décision non prise n'est pas une décision : elle n'a pas d'effet, et une annexe qui l'affirmerait créerait une promesse.

## D.13 Ce que cette annexe ne permet pas de conclure

- Elle n'établit pas que ces décisions soient bonnes : elle dit qu'elles tiennent et ce qu'elles changent.
- Elle ne donne aucune date d'adoption pour les décisions antérieures au relevé : ces dates vivent dans les documents.
- Elle ne garantit pas leur stabilité future : une décision retenue peut être retirée par une mesure.
- Elle ne remplace pas la lecture d'un document de décision avant de modifier un composant.
