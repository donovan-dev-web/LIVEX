# Chapitre 12. Les contrats : ce que le monde dit aux autres

Un monde qui décide sans rien publier n'est pas observable. Un monde qui publie n'importe quoi n'est pas comparable. Ce chapitre décrit ce qu'un monde dit aux autres, sous quel contrat, et à quelles conditions ce contrat peut changer.

Un contrat, dans ce projet, n'est pas un document. C'est une interface qui fonctionne et que des tests vérifient. Je décris les contrats parce qu'ils sont la frontière entre ce que le moteur garantit et ce dont il ne répond pas. Tout ce qui est écrit ici est un engagement tenu ; tout ce qui n'y figure pas n'est pas garanti, même si le code le fait aujourd'hui.

**Pourquoi ce chapitre compte pour la question directrice.** Pour observer un phénomène sans le fausser, il faut une langue commune entre celui qui agit et celui qui regarde. Les contrats sont cette langue. Sans eux, chaque client devrait deviner les détails internes du moteur, et toute évolution casserait les observateurs. L'enjeu est précis : la séparation entre décider et mesurer n'est possible que si l'état du monde est transmis de façon stable et lisible. Les contrats rendent l'observation scientifique plutôt qu'artisanale.

## 12.1 Deux frontières, pas une

La version 1 du texte présentait un seul contrat, celui d'un moteur autonome qui publiait son monde vers un observatoire et un moteur de rendu. Cette description n'est plus exacte, et la nuance vaut d'être posée avant tout le reste.

Il existe désormais deux frontières distinctes. La première relie SYNE à PRISM : SYNE envoie des commandes, PRISM renvoie des observations et des événements. La seconde relie le monde à ses observateurs : un flux d'état, des événements, une archive. Ces deux frontières ne portent pas les mêmes versions, ne changent pas au même rythme et ne garantissent pas la même chose.

Deux numéros cohabitent sur cette frontière, et il ne faut pas les confondre. Le contrat de couplage SYNE↔PRISM, celui par lequel la cognition envoie des commandes et reçoit des observations, est en 1.0.0 : le protocole PRISM sur le fil, celui des messages du monde qui circulent sur cette même frontière, est en 1.2.0 (annexe A). Les versions 1.0.0 et 1.1.0 du protocole sont remplacées ; une version 2.0.0 existe à l'état de proposition, et je ne la décris pas comme active. Le contrat d'observabilité porte une version distincte, qui suit les évolutions du flux d'état.

Cette séparation est une décision, pas un accident d'organisation. Tant que les deux frontières étaient confondues, un changement de représentation obligeait à faire évoluer le protocole de commande, et inversement. En les séparant, chaque frontière évolue selon ses contraintes : le protocole de commande reste étroit et stable, le flux d'observation peut s'enrichir de champs additifs sans toucher au premier.

Une conséquence pratique : les ports et les transports décrits dans la suite appartiennent à la frontière d'observation, et le contrat de couplage a son propre transport. Un lecteur qui chercherait un port unique pour tout le système ne le trouvera pas, et c'est voulu.

## 12.2 Deux transports pour une même frontière

Le moteur expose deux transports.

- Un **flux temps réel** par WebSocket, sur le port 5180 par défaut, en JSON textuel encodé en UTF-8, en notation camelCase. Les trames sont des messages texte, jamais des trames binaires.
- Un **contrôle** par HTTP REST, sur le port 5181 par défaut, pour préparer le monde et commander son cycle de vie.

Les ports ne sont pas figés : ils sont configurables, et l'écoute par défaut est locale. Un client ne doit jamais supposer un port en dur.

Cette séparation répond à deux besoins distincts. Le flux d'observation est unidirectionnel et volumineux : il pousse un état par tick. Le contrôle est bidirectionnel, ponctuel et critique : chaque commande a un résultat, et son ordre importe. Mélanger les deux sur un même canal rendrait le contrôle dépendant du débit d'observation, ce qui est exactement ce qu'il faut éviter. Un monde qui produit beaucoup d'état ne doit pas ralentir les ordres de cycle de vie.

## 12.3 Le message d'initialisation

Avant tout instantané, le moteur émet un message d'initialisation qui décrit la topologie statique : dimensions, taille de cellule, cadence, durée simulée par tick, correspondance d'unités, nombre de cellules, entités de départ, cellules, obstacles, emplacements de ressources et régions.

La description est versionnée, et sa version courante est 1.1. Un consommateur qui compare les versions doit accepter une référence 1.0 comme compatible. La version 1.1 ajoute deux champs additifs : la durée simulée par tick, qui vaut soixante par défaut, soit une minute, et cinq pour le profil de représentation, ainsi qu'une correspondance d'unités purement informative. Les champs antérieurs sont inchangés.

| Champ de la description | Rôle |
| :-- | :-- |
| dimensions, taille de cellule | repères spatiaux du monde |
| cadence, durée simulée par tick | repères temporels |
| correspondance d'unités | projection informative |
| entités de départ | identifiant, espèce, position |
| cellules | position, terrain, praticabilité, hauteur, coût |
| obstacles | disques initiaux |
| emplacements de ressources | marqueurs par cellule |
| régions | découpages de cellules |

Chaque entité de départ expose son identifiant, son espèce et sa position. Chaque cellule expose sa position, un type de terrain, sa praticabilité, une hauteur, un coût de déplacement et les obstacles qui la recouvrent. Le type de terrain vaut « plaines » partout, tant que le moteur n'a pas de biomes : c'est un champ prévu, non une fonctionnalité active.

La topologie n'est envoyée qu'une fois. Envoyer la description complète à chaque tick serait coûteux et inutile. Les cellules ne changent que par les mutations d'obstacles, qui sont transmises dans les instantanés. Un client qui reconstruit l'état complet doit donc appliquer les mutations successives à la description initiale. Cette règle impose une discipline au consommateur, mais elle économise une quantité considérable de bande passante sur des runs longs.

## 12.4 L'instantané par tick

Le moteur émet exactement un instantané global par tick. Cet instantané est l'état dynamique autoritaire complet du tick : toutes les entités, les stocks de ressources, les obstacles, les groupes, les territoires et les livres actifs, plus les mutations du monde et les actions exécutées pendant le tick.

Les principaux champs sont les suivants.

| Champ | Rôle |
| :-- | :-- |
| version, version moteur | versions du contrat et du moteur |
| runId, graine | identité du run et graine effective |
| tick, temps simulé | repères temporels |
| nombre de vivants | effectif du tick |
| entités | état complet exposé de chaque entité |
| ressources | stocks des ressources |
| obstacles | constructions et obstacles |
| groupes, territoires, livres | systèmes collectifs activés |
| mutations, actions | changements du monde et résultats d'action du tick |

L'identifiant de run est l'identité de contenu consommée en aval. Depuis une calibration, les runs portent un format canonique qui garde la graine lisible et ajoute un suffixe hexadécimal qui rend deux runs de même graine distincts. La graine effective est aussi exposée directement, ce qui évite aux clients de la dériver du nom.

Le tableau des actions décrit, pour chaque entité, l'action exécutée et son résultat : action, issue exécutée ou bloquée, cause éventuelle, puis les variations d'énergie, de faim, de soif et de fatigue, et, le cas échéant, la réserve consommée. C'est ce tableau qui rend une action inspectable sans lire le code du moteur.

Un instantané est donc auto-suffisant pour l'état dynamique, et non auto-suffisant pour la topologie. Cette distinction a une conséquence directe pour l'observatoire : il conserve la description initiale, l'applique une fois, puis suit les mutations. Un consommateur qui aurait manqué l'initialisation, par exemple à cause d'une reconnexion avant le premier instantané, ne peut pas reconstruire la topologie à partir des seuls instantanés. C'est une des raisons pour lesquelles l'observatoire signale les trous au lieu de les combler, comme le chapitre 16 le montrera.

## 12.5 Les événements

À côté des instantanés, le moteur émet des événements typés, utiles au diagnostic et à l'analyse. La liste rassemble ceux que la version décrite émet ou peut émettre.

| Événement | Moment | Contenu principal |
| :-- | :-- | :-- |
| résumé de tick | à chaque tick | nombre de vivants |
| décision prise | à chaque décision | intention, utilité, état, preuves, cause |
| action terminée | à chaque action | résultat de l'exécution |
| message envoyé | à l'émission | identifiant, émetteur, type, charge |
| message reçu | à la réception | confiance effective, sauts |
| groupe formé | à la formation | membres, identifiant |
| groupe dissous | à la dissolution | durée de vie, bilan |
| décision de groupe | à la décision | intention dominante, part pondérée |
| entité née | à une naissance | parents |
| entité morte | à une mort | identifiant |
| construction posée, retirée | à une mutation | obstacle |
| saison changée | au basculement | saison |
| appartenance territoriale changée | au franchissement | entrée, sortie |
| livre écrit, livre lu | à l'écriture ou à la lecture | auteur, lecteurs |

La règle qui gouverne cette double publication est le point le plus délicat du contrat. Un événement raconte ce qui s'est passé ; un instantané décrit ce qui est. Un consommateur peut s'abonner aux événements pour réagir, afficher un effet, journaliser, mais s'il veut connaître l'état, il doit lire l'instantané. Appliquer les mutations d'un événement en plus de celles d'un instantané produirait un double comptage.

Trois précisions datées méritent d'être reprises, parce qu'elles corrigent des erreurs fréquentes de lecture.

**Une absence n'est pas un zéro.** L'utilité d'une décision n'est jamais un zéro de substitut. Une absence de décision publie une utilité absente, avec un état qui la déclare ; un score reporté est publié séparément, et seul un choix du tick courant expose une utilité de décision fraîche. L'événement porte en plus la chaîne de preuves de la décision : source, sujet, confiance, tick d'observation.

**Une distance non mesurée n'est pas une distance nulle.** L'événement de formation de groupe et l'instantané de groupe portent la distance maximale et la distance moyenne des paires liées ; une valeur absente signifie non mesurée, jamais zéro.

**Une décision collective est exposée, jamais injectée.** La décision d'un groupe reste un constat publié, dans l'état et dans l'événement. Elle n'entre dans aucun score individuel hors candidat individuel tracé, conformément à ce que le chapitre 10 a décrit.

## 12.6 Le contrôle et sa machine à états

Le contrôle suit une machine à états. Un monde inactif se prépare, un monde préparé devient prêt, un monde prêt démarre après acquittement, un monde en cours se met en pause et reprend, un monde arrivé à son nombre maximal de ticks se termine, et une réinitialisation ramène à l'état inactif depuis un monde terminé ou en cours.

Les opérations principales sont préparer, accuser réception, démarrer, mettre en pause, reprendre, réinitialiser et lire l'état. Un monde préparé explicitement doit être acquitté avant d'être démarré ; un démarrage direct conserve l'auto-préparation.

L'acquittement obligatoire mérite une explication, parce qu'il coûte trois appels au lieu d'un. La préparation construit le monde et peut échouer : une disposition invalide, une configuration incohérente, un obstacle hors bornes. Si le moteur démarrait aussitôt, une préparation échouée produirait un run dans un état inattendu. En imposant un accusé de réception explicite, le contrat force le client à vérifier que le monde est réellement prêt avant de le faire avancer. Je préfère le coût à l'ambiguïté.

Une règle illustre la méthode mieux qu'un long discours. Un démarrage alors que le run a atteint son nombre maximal de ticks renvoie une erreur dédiée qui oriente le client vers une réinitialisation plutôt que vers une préparation. Cette précision a remplacé une erreur générique qui induisait en erreur. Rendre les messages justes et corriger explicitement : c'est un petit détail de contrat, et c'est un exemple de la règle générale.

Le contrôle est non intrusif : aucune commande ne retire de tirage au générateur ni ne change la trajectoire. Un run interrompu puis repris produit exactement le même état qu'un run ininterrompu, et un test le vérifie.

## 12.7 Le flux est best-effort, l'archive ne l'est pas

Voici la limite déclarée la plus importante de ce chapitre : le flux temps réel est best-effort. La diffusion WebSocket ne garantit ni l'absence de perte ni la livraison à un client indisponible. Un consommateur lent, déconnecté ou fermé fait perdre des trames : l'émetteur abandonne la trame au bout d'un délai borné et ne la rejoue pas, sans jamais faire échouer la simulation.

Ce flux ne doit donc jamais être la source unique de preuve d'un fait. Une trame manquante n'est pas la preuve qu'un événement n'a pas eu lieu, et le flux seul ne permet pas de reconstituer les trames perdues. L'archive complète est l'export de flux sous forme de fichier, et cet export, lui, n'est jamais best-effort : un export non satisfait lève une erreur plutôt que de produire un fichier tronqué.

C'est pourquoi l'ingestion de l'observatoire accepte les deux voies, le flux temps réel et le fichier d'archive, et porte, sur les séries concernées, les indicateurs de trou et la provenance qui rendent le manque visible plutôt que silencieux. Cette réserve est une limite de transport, pas un défaut de décision : un test vérifie que la diffusion n'altère jamais la trajectoire.

Cette asymétrie entre le direct et l'archive est un choix de conception, et il vaut d'être assumé. Un flux temps réel parfait, avec reprise et acquittement, imposerait au moteur d'attendre ses clients, donc de ralentir quand un observateur ralentit. Un monde scientifique ne peut pas dépendre de la vitesse d'un écran. L'archive, elle, peut être exigeante, parce qu'elle n'a pas de contrainte de temps réel : elle est écrite une fois, complètement, ou elle échoue.

## 12.8 La compatibilité ascendante

La règle est simple et unique. Un ajout de champ est compatible, donc mineur : les consommateurs doivent tolérer les champs qu'ils ne connaissent pas. Une suppression, un renommage ou un changement de sens sont incompatibles, donc majeurs. Le champ de version de l'instantané permet aux consommateurs de détecter les évolutions.

| Modification du contrat | Compatibilité | Version |
| :-- | :-- | :-- |
| ajout d'un champ | compatible | mineure |
| ajout d'un événement | compatible | mineure |
| suppression d'un champ | incompatible | majeure |
| renommage d'un champ | incompatible | majeure |
| changement de sens d'un champ | incompatible | majeure |

Cette règle a une conséquence pratique : plusieurs fonctionnalités récentes, inventaire et engagements par exemple, sont émises sous drapeaux, avec une sortie identique lorsqu'elles sont désactivées. Un consommateur ancien peut donc lire un flux récent sans la plupart des surprises.

La règle rend aussi le versionnage indépendant possible. Puisqu'un ajout est compatible, un composant peut évoluer sans forcer ses clients à changer en même temps. Un client écrit pour une version ancienne continue de fonctionner en ignorant les nouveautés, au lieu de se briser. Dans un projet où les composants versionnent séparément, cette règle n'est pas un confort : c'est ce qui empêche une évolution locale de propager une renumérotation générale.

## 12.9 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré que le monde parle à ses clients par des contrats explicites, versionnés et non intrusifs : une topologie publiée une fois, un instantané par tick qui fait autorité, des événements pour le diagnostic, un contrôle qui ne tire aucun aléa, une compatibilité qui repose sur une seule règle.

C'est ce qui permet de séparer décider, mesurer et montrer sans créer de dépendances cachées. Les clients observent un flux autoritaire ; ils ne le réécrivent pas. Sans cette séparation, l'observateur ferait partie du monde qu'il observe, et la question directrice perdrait son sens : je ne mesure pas l'émergence avec un instrument qui la provoque.

## 12.10 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que les clients exploitent correctement les contrats. Un contrat mal lu produit des mesures fausses sans qu'aucun test du moteur ne s'en aperçoive.
- Il ne donne aucune mesure de débit ni de latence. Ces chiffres dépendent de la machine et ne sont pas publiés pendant la revue ; je ne les avance pas.
- Il ne décrit pas la version 2.0.0 du protocole PRISM, qui est une proposition et non un état.
- Il ne garantit rien sur un flux direct interrompu : la perte est possible, déclarée, et l'archive est la seule voie complète.
