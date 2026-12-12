# Annexe E. Chronologie et généalogie

**État de cette annexe** : arrêtée au 12 décembre 2026. Chaque ligne porte une date et un fait vérifiable. Une ligne sans date n'entre pas dans cette table : elle appartiendrait à un récit, pas à une chronologie.

**Ce que cette annexe donne** : la ligne du temps du projet, avec les faits datés qui changent la lecture du livre. **Ce qu'elle ne donne pas** : les dates de conception antérieures aux documents datés. Ces dates existent peut-être, mais je ne les ai pas vérifiées, et une chronologie qui comble ses trous par vraisemblance n'est plus une chronologie.

## E.1 La généalogie en trois états

Le projet a connu trois états, et chacun explique une partie du livre.

**Premier état, le plan.** La première génération simulait un monde en plan continu à deux dimensions : pas de relief, pas de pente, pas de maillage de navigation. Deux agents pouvaient occuper le même point. L'espace était un support de déplacement, pas une matière.

**Deuxième état, la séparation.** La cognition a été extraite du monde. Le monde est devenu un composant autoritaire, et la cognition un moteur qui envoie des commandes et reçoit des observations. Cette séparation est la décision structurante du livre.

**Troisième état, la matière.** Le monde est devenu une grille de colonnes bornée, avec altitude, blocs, objets, contenants, cultures et chantiers. La cognition n'a pas changé de rôle : elle a changé d'interlocuteur.

La généalogie complète tient en une phrase : un monde-support est devenu un monde-contrainte, et la cognition a cessé d'en être le propriétaire.

## E.2 Les faits datés

| Date | Fait | Ce que cela change dans le livre |
| :-- | :-- | :-- |
| 30 septembre 2026 | Actions primitives et inventaire implémentés (version de moteur 0.14.0) ; raisonnement par moyen-fin, politique de reconsidération et engagements acceptés | chapitres 8, 9 et 10 : une décision aboutit à une action atomique, dans un inventaire borné |
| 7 octobre 2026 | Relevé du passage de 4 à 16 Gio par entrée de campagne | chapitre 20 : le format d'archive n'est pas un détail, il fixe la taille d'une campagne |
| octobre 2026 | Campagne de validation expérimentale : mécanisme spatial confirmé, cycle social non confirmé | chapitre 24 : le seul verdict avec contraste du livre |
| 29 octobre 2026 | Rapport de performance daté | chapitre 5 : une mesure se cite avec sa date et sa machine |
| 4 novembre 2026 | Gel du contrat de couplage en 1.0.0, édition 1 arrêtée, glossaire mis à jour | chapitres 14 et 22, annexe A : le gel est un repère, pas une fin |
| 14 novembre 2026 | Rapport de porte daté (G5) | charte : une référence interne se date |
| 15 novembre 2026 | Plan d'implémentation et bilan de santé du monde datés | chapitre 16 : l'état du monde en production se lit à une date |
| 29 novembre 2026 | Porte G2 franchie ; décision de recherche de chemin retirée après mesure | chapitres 5 et 23, annexe D : une mesure peut retirer une décision |
| 10 décembre 2026 | Constat : un droit d'accès de groupe est stocké et inerte | annexe A : un droit stocké n'est pas un droit appliqué |
| 11 décembre 2026 | Territoires du profil de référence à zéro membre ; deux champs redondants retirés du contrat d'observabilité en 0.7.0 | chapitre 16 : une capacité calculée peut être vide |
| 12 décembre 2026 | Contrats d'observabilité 0.9.0, de couplage 1.0.0 et de protocole 1.2.0 ; retrait complet de la première génération ; retrait du serveur de développement ; charte et plan de l'édition 2 | chapitre 7, annexes A et H : une date qui clôt et qui ouvre |

Cette table est courte, et c'est voulu. Les autres faits du projet sont datés dans leurs documents ; les recopier ici produirait une chronologie qui vieillirait plus vite que le livre.

## E.3 Ce qui a été conservé

Trois choses ont survécu au changement de génération.

**La cognition.** Besoins, croyances, mémoire, confiance, intentions et traces de décision n'ont pas été réécrits pour changer de monde. Leur interface a changé, pas leur vocabulaire.

**Le déterminisme.** La contrainte est antérieure au monde voxel, et elle a été étendue à lui. C'est pourquoi je peux comparer des runs de la première et de la seconde génération dans les mêmes termes.

**Le refus du rendu comme preuve.** Le rendu a changé deux fois de nature, et la règle n'a pas bougé : une image illustre, elle ne prouve pas.

## E.4 Ce qui a été changé

Le monde, d'abord : d'un plan continu à une grille de colonnes. Le propriétaire de l'état physique, ensuite : de la cognition au monde. La navigation, enfin : d'un calcul de chemin en deux dimensions à une navigation de surface, avec des positions qui ont des conséquences physiques.

## E.5 Ce qui a été abandonné

Trois abandons ont laissé leur trace dans ce livre, et deux sont datés du même jour.

La première génération de représentation a été retirée le 12 décembre 2026, avec son plugin, ses profils, ses scripts de distribution et ses notices. Ses chapitres historiques restent dans la monographie, comme trace datée.

Le serveur de développement qui émulait une partie du protocole a été retiré le même jour. Ses résultats n'ont jamais été interchangeables avec ceux du moteur, et le livre ne les cite pas comme des mesures.

Une optimisation de recherche de chemin a été retirée après mesure le 29 novembre 2026. C'est l'abandon le plus instructif : il montre qu'une décision acceptée peut être défaite par sa propre évaluation.

## E.6 La chronologie des calendriers

Une précision qui évite une erreur de conversion. Le projet connaît deux calendriers, et je ne convertis jamais l'un en l'autre.

Le calendrier de la cognition compte en ticks d'une minute, sur une journée de mille quatre cent quarante ticks. Le calendrier du contenu compte une journée de quatre cent quatre-vingts ticks, une saison de quatre jours et des cultures de cent cinquante ticks, avec une marge de vingt-cinq.

Ces deux calendriers vivent chacun dans leur cadre, avec leur source. Une phrase qui mélangerait les deux produirait un chiffre faux, et aucun calcul de conversion ne le rendrait juste.

## E.7 Ce que cette annexe ne permet pas de conclure

- Elle n'établit pas la date de conception du projet : aucune source datée ne la donne.
- Elle ne liste pas tous les faits datés : elle liste ceux qui changent la lecture du livre.
- Elle ne dit rien de l'ordre des travaux à venir : une chronologie regarde en arrière.
- Elle ne convertit pas les calendriers : chaque calendrier reste dans son cadre.
