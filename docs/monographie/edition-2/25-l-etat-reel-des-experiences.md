# Chapitre 25. L'état réel des expériences

À la date de cette édition, l'expérience n'a pas été conduite. Ce chapitre décrit le protocole et ce qui manque pour l'exécuter.

**Pourquoi ce chapitre compte pour la question directrice.** La question demande une réponse, et une réponse honnête commence par l'état de la preuve. Ce chapitre est celui où je dis ce qui existe : des protocoles écrits, des surcouches de configuration, un instrument reproductible, et aucune exécution scientifique. Sans ce chapitre, tout ce qui précède pourrait être lu comme la préparation d'une annonce. Avec lui, la lecture est fixée : le dispositif est prêt par parties, et l'expérience n'a pas eu lieu.

## 25.1 Un protocole publié n'est pas une expérience

La distinction est écrite dans la procédure d'exécution, et je la reprends mot pour mot dans son esprit : un protocole dit ce que je veux tester, avec quels profils et quelles métriques. Une expérience dit la même chose, plus les seuils figés avant le premier run, les packs compilés, les preuves de provenance et les archives. Tant que ces pièces manquent, le protocole reste un plan.

Cette différence paraît formelle. Elle est décisive. Un protocole écrit après coup décrit ce qui a été trouvé ; un protocole figé avant le premier run prédit ce qui est cherché. Seul le second peut être contredit, et seule une affirmation contredisable est une affirmation scientifique.

La procédure ajoute une phrase que je cite comme un fait : la bibliothèque est en phase de préparation, et aucun run scientifique, aucune mesure et aucun test de campagne n'a été exécuté (`docs/experiments/EXECUTER-UN-PROTOCOLE.md`, en-tête).

Une remarque de vocabulaire, avant la liste. Le mot expérience désigne ici un acte précis : un run exécuté dans des conditions figées, avec des seuils écrits d'avance et une provenance archivée. Ce n'est pas le sens courant, où une expérience peut être un essai. Un essai n'a pas de seuils, et il ne peut donc pas être contredit ; il informe celui qui le fait, pas celui qui le lit.

Cette exigence a un coût élevé, et elle explique pourquoi rien n'a encore été exécuté. Il aurait été possible de lancer un run, de regarder les courbes, et d'appeler cela une expérience. Le résultat aurait été un récit, pas une preuve, et le texte aurait gagné une apparence de résultat sans gagner un fait.

## 25.2 Les sept protocoles

Sept protocoles sont prévus, numérotés de E1 à E7. Six sont rédigés. Le quatrième n'existe pas encore, faute de mécanismes.

| Protocole | Ce qui existe | Ce qui manque avant le premier run |
| :-- | :-- | :-- |
| E1, colonies | protocole rédigé, surcouches de référence et de contrôle écrites, hypothèse et métriques posées | le pack d'expérience n'existe pas, un bloc de confiance de co-présence est absent des deux surcouches, et il manque les fixtures d'inférence, les seuils et les packs de contrôle |
| E2, commerce | profil et protocole préparés, ablation sans communication déclarée | fixtures des compteurs d'offres, d'acceptations et de règlements, champs confirmés, seuils, pack de contrôle à monde symétrique, et vérification du calcul de spécialisation |
| E3, hiérarchies | protocole rédigé, profil à traits initiaux identiques | fixtures de centralité et d'influence, test de permutation et graine d'analyse, champs de liens de confiance, seuils |
| E4 | rien : elle attend les mécanismes de population et de transmission intergénérationnelle | tout |
| E5, résilience | profil et protocole préparés, perturbation et contrôle déclarés | test de l'application unique de la perturbation au tick et à la reprise, fixtures de mortalité, de déplacement et de réorganisation, seuils, et vérification qu'un retrait d'eau ne laisse pas de source résiduelle |
| E6, économie | profil et protocole préparés, contrôle abondant déclaré | fixtures de circulation, de concentration et de récurrence, export des stocks par détenteur, seuils, et vérification que le contrôle abondant ne sature pas les inventaires |
| E7, coopération et conflit | profil et protocole préparés, bras de contrôle libre et ablation de communication | vérification du mur et du corridor, répartition d'apparition des entités des deux côtés, fixtures des métriques croisées et des graphes d'alliance, seuils |

Tableau issu de `docs/experiments/EXECUTER-UN-PROTOCOLE.md`, section d'état par protocole. Tous les protocoles partagent la même dernière ligne : campagne et mesures.

Une remarque sur la numérotation, parce qu'elle surprend. E4 n'a pas de document, et le tableau la place entre E3 et E5 sans la remplir. Ce n'est pas un oubli de rédaction : le protocole dépend de mécanismes qui n'existent pas encore, la population et la transmission entre générations. Écrire un protocole dont l'objet n'existe pas produirait un document creux, et un document creux donnerait l'impression que sept expériences sont prêtes.

Cette table dit une chose simple : six protocoles sur sept sont pensés, aucun n'est armé. Les manques ne sont pas de la rédaction, ils sont matériels. Il manque des packs, des blocs de configuration, des fixtures de test et des seuils.

## 25.3 Les onze conditions à remplir

La procédure énumère onze conditions obligatoires, et une seule manquante suffit à rendre un protocole non exécutable. Je les résume avec leur raison, parce que c'est la liste la plus utile de ce chapitre.

| Condition | Pourquoi |
| :-- | :-- |
| seuils de décision figés | un seuil écrit après le run n'est pas une preuve |
| pack du monde compilé et déployé | un pack absent ou ambigu fait échouer le run explicitement |
| empreinte de contenu mesurée et consignée | deux packs différents ne se comparent pas |
| surcouches de configuration à jour | un bloc absent change la trajectoire |
| champs de métriques confirmés | un champ supposé n'est pas un champ mesuré |
| fixtures synthétiques des calculs | un calcul non testé ne produit pas un résultat publiable |
| bras de contrôle disponibles | sans contrôle, un effet n'est pas attribuable |
| commandes de lancement vérifiées | un protocole se lance par une campagne, pas à la main |
| provenance archivée par run | un chiffre sans provenance n'est pas vérifiable |
| rejeu préparé | même machine, même construction, même profil, même graine, même empreinte |
| analyse de campagne et rapport | une série sans rapport agrégé n'est pas lisible |

Une condition mérite d'être isolée, parce qu'elle est la plus souvent négligée : les champs de métriques confirmés. Un protocole qui suppose un champ absent produit une série vide, et une série vide se lit comme un zéro. La procédure exige donc un run technique court, hors campagne, pour vérifier que chaque champ attendu existe réellement. Ce run n'est pas une expérience, c'est une vérification de contrat.

Ces onze conditions ont un point commun : aucune n'est une formalité. Chacune répond à une manière connue de produire un faux résultat. Des seuils déplacés, un pack différent sans le savoir, un champ qui n'existe pas, un calcul non testé, un contraste absent, une provenance manquante, un rejeu impossible : chaque condition ferme une porte.

Une question pratique se pose alors : pourquoi publier des protocoles qui ne sont pas exécutables ? La réponse tient en trois points. Un protocole écrit rend les manques visibles, et un manque visible se traite. Il permet à un tiers de contester la question avant qu'elle soit chère à instruire. Et il empêche une dérive fréquente : choisir la question après avoir vu les courbes.

Le prix de cette publication est une apparence d'inachèvement. Un lecteur pressé lira six protocoles et zéro résultat comme un échec. Un lecteur attentif y lira un état de préparation, avec ses manques nommés, ce qui est plus utile qu'une annonce.

## 25.4 Ce que l'absence d'exécution n'est pas

Trois précisions évitent trois contresens.

L'absence d'exécution n'est pas l'absence de dispositif. Le paquet scellé existe, la reprise exacte existe, la comparaison de runs existe, l'observatoire publie ses trous, le déterminisme est vérifié. Ce qui manque est l'acte scientifique, pas l'instrument.

L'absence d'exécution n'est pas un résultat négatif. Un résultat négatif dit qu'un effet attendu n'a pas été observé, avec un protocole et des seuils. Ici, rien n'a été mesuré dans les conditions requises. Les deux situations ne se confondent pas, et un texte qui les confondrait gagnerait une fausse autorité.

L'absence d'exécution n'annonce rien. Elle ne dit pas que l'expérience échouera, elle ne dit pas qu'elle réussira, et elle ne donne aucune date. Un protocole prêt à quatre-vingt-dix pour cent est un protocole non exécutable, et cette phrase est tout ce que je peux écrire.

## 25.5 Ce que la campagne d'octobre établit, et ce qu'elle n'établit pas

Une campagne d'un autre protocole a été conduite en octobre 2026, et elle a produit un verdict avec contraste. Elle confirme un mécanisme individuel, la quête spatiale, et elle ne confirme pas le cycle social attendu.

Ce résultat ne comble pas l'absence décrite ici, pour trois raisons. Il porte sur un protocole antérieur, distinct des sept protocoles. Il porte sur un mécanisme, non sur une structure collective. Et il n'a pas été rejoué dans les conditions des protocoles actuels, avec leurs packs et leurs surcouches.

La distinction entre les deux protocoles tient à trois éléments vérifiables. Le protocole d'octobre avait ses seuils figés avant le premier run, ses bras et son rapport pérenne. Les sept protocoles actuels n'ont ni pack, ni seuils, ni fixtures. Et le protocole d'octobre portait sur un mécanisme individuel, alors que les sept protocoles portent sur des phénomènes collectifs.

Je le cite donc comme une preuve de méthode, pas comme une réponse. Le chapitre 24 a raconté cette campagne et son verdict ; le présent chapitre constate seulement qu'elle ne remplace aucune des sept expériences.

## 25.6 Ce qui manque, en une phrase par chantier

Quatre chantiers restent ouverts au-delà des protocoles eux-mêmes, et la procédure les nomme.

La chaîne de publication des packs d'expérience n'est décrite que pour le pack minimal : les autres packs n'ont pas de chemin de déploiement écrit. L'analyse de campagne n'a jamais été exercée sur une campagne réelle, donc la procédure de rapport reste théorique. Le rôle qui valide les seuils n'est pas nommé, alors que la procédure suppose qu'ils deviennent définitifs avant le premier run. Enfin, le traitement d'un run interrompu dans une campagne qui continuerait après échec n'est pas spécifié au-delà d'une politique déclarée.

Ces quatre points ne sont pas des détails de plomberie. Le troisième est le plus gênant : sans responsable des seuils, la règle « seuils figés avant le premier run » n'a pas d'exécutant.

Un protocole non exécutable a pourtant une valeur, et je veux la nommer avant de conclure à l'échec. Il rend la question publique. Un lecteur peut lire E1 et dire : votre hypothèse de colonies n'est pas mesurable avec ces métriques. Cette objection aurait coûté très cher après trois semaines de runs ; elle coûte une heure avant.

Le protocole est donc un instrument de discussion, pas seulement un plan d'exécution. C'est aussi une raison de ne pas les retirer du dépôt : un protocole effacé ne peut plus être contesté. Un protocole conservé avec ses manques datés reste une pièce disponible, que le lecteur peut comparer à ce qui existe aujourd'hui. Sa valeur est celle d'un état de préparation, publié à sa date, et non celle d'une promesse. C'est peu, et c'est vérifiable, ce qui vaut mieux qu'une promesse généreuse et invérifiable.

## 25.7 À quelles conditions un résultat serait publiable

La procédure énonce cinq conditions, et je les reprends parce qu'elles définissent ce que ce texte publierait le jour où l'expérience existerait.

Un résultat est publiable quand les seuils ont été figés avant le premier run et recopiés tels quels dans le paquet scellé ; quand la provenance complète accompagne chaque run ; quand le rejeu redonne la même trajectoire, ou que la divergence est expliquée ; quand le rapport de campagne sépare les métriques indépendantes de l'indice composite ; et quand un résultat nul est publié comme un résultat.

Ces cinq conditions dessinent aussi ce que le lecteur peut exiger. Devant un résultat annoncé, il peut demander : où sont les seuils, quand ont-ils été figés, où est la provenance, où est le rejeu, où est le résultat négatif s'il y en a un. Un texte qui ne répond pas à ces cinq questions ne publie pas un résultat, il publie une impression.

La dernière condition est celle qui coûte le plus, et c'est celle qui protège. Un projet qui ne publierait que ses résultats positifs ne serait pas un projet scientifique, il serait une vitrine.

## 25.8 Les portes qui commandent l'exécution

Deux portes du registre commandent cet état, et je les nomme sans les commenter.

La porte de la livraison orchestrée est bloquante : il manque une session réelle archivée et une recette sur machine propre. La porte de l'expérience n'est pas exécutable aujourd'hui, faute de protocole exécutable ; sans protocole, il n'y a rien à conclure (`docs/governance/PORTES-G0-G8.md`, critères relus le 12 décembre 2026).

C'est la formulation la plus sèche de ce chapitre, et la plus exacte. Une porte qui n'est pas exécutable ne se franchit pas par une phrase.

Une dernière précision porte sur le mot prêt. Six protocoles sont dits rédigés, et ce mot ne signifie pas prêts. Un protocole rédigé a une question, un profil et des métriques ; il lui manque les pièces qui rendent un run publiable. Dire « prêt » serait donc faux, et c'est pourquoi ce chapitre ne l'écrit pas.

La même rigueur s'applique au dispositif. L'instrument est prêt par parties : le paquet, la reprise et la comparaison existent ; le raccordement de l'observatoire et la campagne archivée de bout en bout manquent. Une partie prête n'est pas un tout prêt, et un tout presque prêt n'est pas exécutable. Cette phrase est la plus utile que ce chapitre puisse laisser : elle nomme exactement l'état du dispositif, à la date de cette édition, sans l'embellir ni le noircir.

## 25.9 Ce que ce chapitre apporte à la question directrice

Ce chapitre a établi l'état de la preuve : sept protocoles prévus, six rédigés, aucun armé ; onze conditions obligatoires, dont plusieurs dépendent de pièces qui n'existent pas ; un instrument complet par parties ; une campagne antérieure qui confirme un mécanisme individuel et laisse le collectif non confirmé.

La question directrice reste donc ouverte, non par prudence de rédaction, mais parce que la pièce qui pourrait la fermer n'a pas été produite. C'est l'état du travail, et il n'y a rien à ajouter.

## 25.10 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas que l'expérience échouera. Il constate qu'elle n'a pas été conduite.
- Il ne donne aucune date, aucun calendrier et aucun ordre de priorité entre les sept protocoles.
- Il ne remplace pas les protocoles eux-mêmes : le lecteur qui veut les détails les trouve dans le dépôt, à leur date.
- Il ne compte pas les manques en jours de travail. Un manque nommé n'est pas un manque chiffré.
- Il ne prétend pas que six protocoles rédigés vaillent six protocoles armés.
