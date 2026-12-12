# Chapitre 11. Groupes, confiance et communication

Voici le cœur de la question directrice : les structures collectives. Ce chapitre décrit comment des groupes apparaissent sans être écrits, comment la confiance se construit et s'érode, et par quel canal l'information circule. Aucune de ces structures n'est scriptée : toutes naissent de règles locales.

L'enjeu mérite d'être posé avant les mécanismes, parce qu'une société peut être programmée de deux manières, et les deux sont des échecs au regard de la question. Je peux écrire les groupes : « au tick mille, ces entités forment une tribu ». Je peux aussi écrire des conditions si précises que le résultat est garanti à la main : « toute entité proche d'une autre pendant cent ticks devient son alliée ». Dans les deux cas, la structure est un script déguisé. Je cherche un troisième chemin : des règles locales assez générales pour ne mentionner aucune structure, et assez riches pour qu'une structure en résulte.

Des villages qui se forment sans urbaniste, des alliances qui naissent sans traité, des rumeurs qui se répandent sans crieur : personne n'a écrit « fondez un groupe ». Chaque mécanisme décrit ici, confiance, cohésion, leader, territoire, naissance, mort, est local et aveugle, et pourtant il engendre des objets collectifs qu'aucune règle n'a nommés.

## 11.1 La confiance, une relation dirigée

Toutes les structures sociales reposent sur une confiance, et cette confiance est **dirigée** : la confiance de A envers B n'est pas celle de B envers A.

Une première rencontre établit une confiance initiale. Sans interaction, la confiance décroît à chaque tick, par un facteur multiplicatif. Une vérité constatée accorde un petit bonus, un mensonge constaté inflige une pénalité bien plus forte. Un engagement tenu accorde un bonus, un engagement rompu une pénalité distincte du mensonge factuel.

Le caractère dirigé est un point décisif, souvent mal compris. Si la confiance était symétrique, elle serait une propriété de la paire, et le réseau serait un graphe non orienté. En la rendant dirigée, le moteur autorise des situations que la symétrie interdirait : A peut faire confiance à B sans réciprocité, la défiance peut être unilatérale. C'est ce qui rend possible la notion de leader, qui est simplement celui auprès de qui les autres convergent, sans qu'il ait besoin de leur rendre la pareille. C'est aussi ce qui rend le mensonge intéressant : tromper une entité qui vous fait confiance est un gain asymétrique.

L'écart entre le gain d'une vérité et le coût d'un mensonge encode une prudence. Un acte de tromperie coûte plusieurs fois ce que rapporte un acte de sincérité. Un agent peut mentir une fois ; s'il est pris, il lui faudra plusieurs vérités pour revenir à son niveau.

La décroissance sans interaction a une conséquence structurante : il faut entretenir une relation pour la garder. Un lien qui n'est pas nourri s'éteint à petit feu, même sans conflit. C'est ce qui empêche un réseau de se figer : les vieilles alliances distantes s'effacent, laissant place à de nouvelles, plus locales. Le réseau social du monde n'est pas un état stable, c'est un flux.

Une précision de version, qui compte pour la lecture des traces. Les engagements existent dans le modèle, avec leur bonus et leur pénalité, mais leur déclenchement est désactivé par défaut : la production de requêtes et de réponses liée aux besoins sociaux attend une configuration dédiée. Les valeurs de seuil, de facteur et de bonus vivent dans la configuration du composant ; je ne les recopie pas ici, parce qu'elles ont bougé avec la calibration et qu'elles bougeront encore.

## 11.2 Un groupe est une cohésion constatée

Les groupes ne sont jamais scriptés. Aucune entité ne décide de créer un groupe. Le système observe les relations existantes et en déduit les structures, à chaque révision.

```text
cohésion(A, B) = min(confiance(A→B), confiance(B→A)) × affinité(A, B)
affinité(A, B) = 1 + bonus si but partagé + nombre de croyances partagées × coefficient
lien(A, B) ⇔ confiance réciproque ≥ seuil ET affinité > 1
```

Un lien exige donc deux conditions : une confiance réciproque suffisante, et au moins un point commun, une croyance partagée ou un but partagé. La confiance seule ne suffit pas. Deux entités peuvent se faire entièrement confiance et ne jamais former de groupe si elles s'ignorent mutuellement, parce que la cohésion demande un contenu commun. Réciproquement, deux entités qui partagent une croyance sans se connaître ne forment pas de groupe.

Cette double condition est le cœur du chapitre. Un groupe n'est pas seulement un amas de gens qui s'apprécient : c'est un amas de gens qui s'apprécient et qui partagent quelque chose. Un groupe est un ensemble qui partage un sens, et cette exigence relie les groupes aux croyances et à la communication. Pour qu'un groupe se forme, il faut qu'une information partagée ait circulé.

Charlie en donne le cas. Il perçoit un voisin à portée, et il entend ce que ce voisin dit d'un gisement qu'il vient de voir. Le message est compris : la croyance s'installe chez Charlie, avec une confiance plus basse que s'il avait vu le gisement lui-même, et une provenance qui nomme l'émetteur. Les deux entités partagent désormais un fait, et chacune fait assez confiance à l'autre pour que la réciproque tienne. Le lien existe. Un troisième arrive avec la même croyance, et le groupe se forme, sans que personne l'ait décidé. Charlie n'en est pas le leader ; il est l'un de ceux en qui la confiance se gagne, ce qui n'est pas la même position. Rien de tout cela ne serait arrivé si le message était resté un signal observable : c'est la croyance partagée qui fait la cohésion, et c'est l'échange qui a fabriqué la croyance.

La révision suit un ordre strict. Les liens sont construits entre toutes les paires, dans l'ordre croissant des identifiants ; les composantes connexes sont calculées par union-find à racine minimale ; les composantes d'au moins trois membres sont retenues ; le cycle de vie s'applique ensuite.

Le choix de l'union-find à racine minimale est un détail technique qui porte toute la reproductibilité des groupes. En cas de fusion de deux ensembles, c'est le plus petit identifiant qui devient représentant. Combiné à l'itération des paires dans l'ordre croissant, cela garantit que deux runs identiques produisent exactement les mêmes composantes, dans le même ordre. Sans cette discipline, deux exécutions pourraient former les mêmes groupes avec des identifiants internes différents, et les traces ne se compareraient plus.

Le seuil de trois membres n'est pas arbitraire : il évite qu'une simple paire d'amis soit étiquetée groupe. Une dyade est une relation ; un groupe est un ensemble qui a une vie propre, un leader, une décision possible. Le seuil marque la frontière entre la relation interindividuelle et la structure collective.

Une remarque de conformité, que je reprends de la note du 17 octobre 2026. La règle de lien n'a aucune clause de proximité spatiale : deux membres distants restent liés tant que la confiance réciproque et l'affinité le permettent. Ce n'est pas un oubli, c'est la confiance qui fait le travail : elle s'éteint faute d'être entretenue. La portée spatiale d'un lien est donc une **grandeur mesurée**, avec sa distance maximale et moyenne par groupe, et une valeur absente se déclare absente, jamais zéro.

## 11.3 Le leader est constaté, pas élu

Le leader n'est ni élu ni nommé. C'est le membre dont la somme des confiances internes entrantes est maximale, c'est-à-dire celui à qui les autres font le plus confiance, avec un départage déterministe par identifiant minimal.

À chaque révision, les intentions courantes des membres votent, chaque vote étant pondéré par la confiance envers le leader. L'intention dominante devient la décision collective du groupe si sa part pondérée atteint le seuil de consensus. La décision est publiée dans l'instantané et émise en événement.

Le mode de désignation est l'inverse d'une élection. Dans une élection, chacun vote pour désigner celui qui commanderait. Ici, personne ne désigne : je constate qui, spontanément, reçoit le plus de confiance. Le leader est la conséquence d'un réseau asymétrique, pas d'un mécanisme de décision. Une entité peut devenir leader sans l'avoir cherché ; une autre peut perdre ce statut parce que la confiance s'est redistribuée.

La pondération du vote introduit une hiérarchie douce, et cette hiérarchie se recompose à chaque révision. Le seuil de consensus empêche un groupe divisé de décider : si les intentions sont trop dispersées, aucune n'atteint la moitié, et le groupe reste sans décision. C'est un garde-fou, et un groupe qui ne décide pas est un résultat, pas un échec à réparer.

Un point d'honnêteté borne ce mécanisme. La décision collective est un constat publié, jamais une cause de l'utilité individuelle. Un mécanisme qui aurait propagé l'objectif collectif dans le score des membres a existé et a été retiré le 17 octobre 2026 : si un membre tient compte de la décision de son groupe, il en fait un candidat individuel tracé, soumis à la même formule que les autres. L'observateur qui agrège les paires demeure, mais il mesure et publie ; il ne code aucune structure et n'influence aucune délibération.

## 11.4 Le cycle de vie et le renouvellement des groupes

Le cycle de vie tient en trois temps. La **formation** donne un identifiant séquentiel à un noyau de membres liés qui n'a pas de groupe actif. La **continuité** maintient le groupe tant que l'ensemble de ses membres est identique, en recalculant cohésion, leader et décision à chaque révision. La **dissolution** survient à tout changement de composition : les membres restants au-delà de la taille minimale reforment un nouveau groupe.

Chaque dissolution émet un bilan : durée de vie, indicateur de succès, c'est-à-dire le fait d'avoir produit au moins une décision collective, et renouvellement des membres. Ce renouvellement est émergent, mesuré plutôt que provoqué.

La règle de dissolution est plus radicale qu'elle n'en a l'air. Un simple départ ou une simple arrivée dissout le groupe entier et en reforme un autre. Pourquoi ne pas ajouter ou retirer un membre, alors ? Parce que ce choix rend la notion de groupe durable honnête. Un groupe n'est pas un objet conservé à travers ses transformations ; c'est une configuration stable de relations. Dès que la configuration change, l'objet d'avant n'existe plus.

Le cas de Charlie montre ce que la règle coûte. Le groupe qu'il a rejoint tient tant que sa composition ne bouge pas. Un membre s'éloigne, la confiance s'éteint faute d'être entretenue, et il s'en va : le groupe est dissous, avec son bilan et sa durée. Charlie et les autres reforment un groupe au tick suivant, avec un nouvel identifiant, une cohésion recalculée et peut-être un autre leader. Du point de vue de Charlie, rien n'a changé : les mêmes voisins, la même confiance, le même fait partagé. Du point de vue de la mesure, tout a changé : un groupe est mort et un autre est né. C'est exactement ce que la règle veut rendre visible, et c'est pourquoi je ne la corrige pas.

C'est cette règle qui donne au renouvellement sa valeur de mesure. Une règle indulgente donnerait des chiffres artificiellement bas. Ici, chaque recomposition est comptée, et un monde où les groupes se dissolvent sans arrêt est un monde où les relations sont instables. Ce fait se mesure, sans que personne ne l'ait écrit. C'est un exemple pur de la méthode : ne pas définir la stabilité, la laisser apparaître et la compter.

## 11.5 La parole est publique et dégradable

Le mot « communication » désigne deux choses très différentes dans ce projet, et la confusion est constante. D'un côté, la communication entre composants : SYNE parle à PRISM et à ECHOS par des messages réseau, sur des ports, avec des contrats, et le chapitre 14 en traite. De l'autre, la communication entre entités : des agents simulés échangent des signaux dans le monde. Ce chapitre ne parle que de la seconde. Quand un agent émet, il ne fait pas une requête réseau : il fait un geste dans le monde, qui se propage comme une onde et que d'autres peuvent percevoir.

Le principe est simple, et chaque adjectif est un choix.

La parole est **publique** : le signal est visible de quiconque le perçoit, et il n'existe pas de canal privé. Une entité qui intercepte un message peut le lire, quelle que soit la cible visée. La parole est **locale** : le signal est nul au-delà d'une portée effective, et un obstacle entre émetteur et récepteur interrompt la transmission. La parole est **dégradable** : le message perd de la confiance à chaque saut, et il peut être mal compris.

La publicité et la dégradation introduisent trois phénomènes impossibles dans un système adressé : l'interception, la rumeur, et la saturation, quand une entité qui parle à tout le monde fait du bruit pour tout le monde. Ces trois phénomènes sont le tissu des sociétés humaines, et ils n'apparaissent que parce que le canal est public.

Une asymétrie fine complète le dispositif : la portée de la parole dépasse légèrement la portée de perception. Une entité peut donc entendre un signal venant d'un peu plus loin qu'elle ne peut voir son émetteur, et recevoir une information sans identifier clairement sa source. Le monde gagne là une incertitude de plus, cohérente avec l'observabilité partielle qui traverse tout le projet.

Le contrat prévoit sept types de messages : information, requête, réponse, annonce, alerte, échange, accusé de réception. Un seul est produit par la décision d'un agent dans l'état décrit : l'information. Les requêtes et les réponses ont un chemin de production livré, mais il dépend des engagements communicationnels, désactivés par défaut. Les quatre autres types existent dans le format et sont transportables, sans producteur décisionnel. Décrire des agents qui demandent de l'aide serait donc faux par défaut ; décrire un format qui sait transporter une demande, et un moteur qui sait la produire une fois les engagements activés, est exact. La nuance est mince à l'écrit, mais elle sépare une capacité d'une réalité.

La diffusion touche toutes les entités à portée, ligne de vue comprise, quelle que soit la cible. La réception peut être incomprise, selon un taux configurable, et cette incompréhension est tirée d'un hachage déterministe, jamais du générateur global. Le relais, désactivé par défaut, permettrait à un message compris d'être repris par un récepteur, une seule fois par entité, dans la limite d'un nombre de sauts. La communication s'exécute en une passe par tick, diffusion puis relais, selon un ordre strict.

L'identifiant d'un message est calculé par hachage stable de l'émetteur, du tick et d'un compteur de séquence. Aucune émission ne consomme le générateur pseudo-aléatoire global : une entité qui émet mille messages ne décale pas la suite de nombres des autres usages. Cette économie du hasard est ce qui garde un run rejouable quand des milliers de messages circulent.

## 11.6 Un message réécrit une croyance

Le point le plus important de ce chapitre, et le plus récent dans l'histoire du projet, est celui-ci : un message compris ne reste pas un phénomène observable, il devient une croyance.

Un message compris dont le contenu est interprétable, position d'une entité ou état d'un gisement, est converti en fait et installé dans les croyances du récepteur, avec une confiance réduite. Cette confiance est le produit de trois termes, la confiance du message, la confiance relationnelle envers l'émetteur et la confiance de la charge utile, borné à l'intervalle unité. La provenance est conservée : la croyance porte une source qui nomme le message et son émetteur, jamais une source de perception. Je peux donc toujours distinguer ce qu'une entité a vu de ce qu'elle a appris par autrui.

Un message non compris, envoyé de soi à soi, ou dont le contenu n'est pas interprétable ne produit aucune croyance : il reste un événement de communication, sans effet cognitif. Cette règle évite la croyance fantôme, celle qui serait imputée à un message qui n'a rien transmis.

Ce chemin change l'interprétation des mesures. Dans une version antérieure, une entité pouvait recevoir une information sans que ses croyances changent : la communication n'était qu'une trace d'activité. Aujourd'hui, recevoir un message frais peut rafraîchir une croyance ancienne ou en créer une nouvelle, à confiance dégradée. La communication est une cause de révision, et non plus seulement un symptôme.

Cela déplace aussi la formation des groupes. La cohésion exige un point commun, et la convergence par communication directe est un chemin réel : une entité qui partage l'observation d'un gisement peut faire naître chez une autre une croyance commune, qui entre alors dans le calcul de la cohésion. Les croyances partagées ne viennent plus seulement d'observations indépendantes qui se ressemblent, mais aussi d'un échange explicite.

## 11.7 Coûts, et une calibration instructive

Les coûts énergétiques d'émission et de réception sont neutres dans l'état décrit. Cette neutralité est le fruit d'une calibration, et son histoire vaut d'être racontée.

Dans une version antérieure, envoyer et recevoir coûtaient de l'énergie, proportionnellement à la longueur de la charge utile. À la fréquence d'émission du scénario de référence, le coût d'envoi dépassait largement le coût de déplacement recalibré : parler coûtait plus cher que marcher. En régime établi, cela épuisait lentement les entités. La calibration a neutralisé ces coûts et désactivé le relais par défaut.

La cascade évitée mérite d'être nommée : moins de messages, donc moins de croyances partagées, donc moins de groupes, donc moins de coopération. Un seul paramètre aurait façonné toute la vie sociale du monde, sans que personne ne l'ait voulu. C'est le piège classique de ce genre de modèle : une dimension devient plus contraignante qu'elle ne devrait, et le monde se tait par accident.

La règle tirée de cet épisode vaut partout : aucune dimension du monde ne doit être plus contraignante qu'elle ne devrait. Le levier est toujours un réglage de paramètre, jamais une ligne de code qui forcerait un comportement.

## 11.8 Naissance, mort, conflit

La naissance repose sur une fusion consentie : deux entités fusionnent si elles se consentent mutuellement une confiance suffisante, à proximité physique, avec une ligne de vue dégagée, assez d'énergie et sans besoin critique. L'enfant hérite de la moyenne des traits de ses parents, dans l'état décrit.

Le mot consenti est chargé, et il faut le prendre au sérieux sans l'exagérer. Le consentement n'est pas une intention déclarée, ni une décision d'avoir une descendance : c'est une conséquence d'un niveau de confiance mutuel. Une entité ne veut pas se reproduire ; elle fait assez confiance à une autre, et la condition est remplie. C'est une manière de rattacher la reproduction à la même brique que le reste, sans mécanisme ad hoc.

La mort est une dissolution complète. Une entité dont l'énergie atteint zéro est retirée du monde, de la grille, des groupes et de la cognition, et un événement garde la trace. Aucun cadavre ne subsiste. La sélection n'est donc pas darwinienne au sens de l'âge, elle est énergétique : survivent les comportements soutenables, et le monde n'a pas de fin naturelle pour une entité, seulement des budgets.

Le retrait complet est une exigence de cohérence. Une entité morte ne doit pas continuer à apparaître dans un voisinage, dans un groupe ou dans une confiance. Cette rigueur évite les fantômes de simulation, ces artefacts où une entité supprimée influence encore les autres par un état mal purgé.

Le conflit, enfin, est livré mais inerte : les primitives d'attaque et de défense existent, elles infligent des dégâts d'énergie proportionnels à l'agressivité, et elles ne sont jamais produites par la délibération par défaut. Ce choix est délibéré. Un monde où des entités autonomes peuvent se nuire pose des questions éthiques que je ne veux pas traiter par inadvertance. La conflictualité est donc envisagée, non active, et le chapitre 27 expose la doctrine qui encadrerait sa réintroduction.

Deux choses ont été établies ici, et elles se tiennent. Un groupe n'est pas décidé : il est constaté, à partir d'une confiance réciproque et d'un contenu commun, et il se dissout dès que sa composition change. Et un message n'est pas seulement un signal : compris, il devient une croyance, avec une provenance qui permet de distinguer ce qu'une entité a vu de ce qu'elle a appris.

La réserve porte sur la durée. Rien ici n'établit qu'une structure collective tienne : un groupe mesuré à un tick peut disparaître au suivant, et c'est la règle, non l'exception. Rien n'établit non plus qu'un groupe soit une société, ni que les seuils retenus soient les bons. Ce que ce chapitre montre est un mécanisme de formation et de dissolution, pas une vie sociale durable.
