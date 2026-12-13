# Chapitre 24. Les campagnes comme enquêtes

Chaque campagne suit le même gabarit : contexte et question, options envisagées, décision et raisons, preuve, limites, suite. Ce chapitre raconte les campagnes menées, y compris celles qui ont échoué, car expérimenter consiste à instruire la question à charge réelle, scripts rejouables à l'appui.

Une campagne est ce qui distingue une observation d'une preuve. Observer, c'est regarder un run tourner ; mener une campagne, c'est poser une question précise, définir un protocole, exécuter plusieurs fois, et confronter le résultat à une attente. J'applique aux campagnes la même exigence qu'aux tests : elles doivent être rejouables par un script, et leurs conclusions doivent être bornées à ce qui a été mesuré.

**Pourquoi ce chapitre compte pour la question directrice.** Regarder un monde tourner n'apprend pas grand-chose ; lui poser une question précise, avec un protocole et une preuve, en apprend davantage. Les campagnes substituent à l'impression une méthode : mesurer, isoler, corriger, rejouer. Et elles comptent doublement parce qu'elles publient leurs échecs.

## 24.1 Le gabarit d'une enquête et de son verdict

Une campagne n'est pas une démonstration, c'est une question posée au système. Le gabarit comporte six éléments : le contexte et la question, les options envisagées, la décision et ses raisons, la preuve, les limites, la suite.

| Étape | Ce qu'elle apporte |
| :-- | :-- |
| Contexte et question | ce que je cherche |
| Options envisagées | ce qui aurait pu être fait |
| Décision et raisons | ce qui a été fait, et pourquoi |
| Preuve | ce qui a été mesuré, rejouable |
| Limites | ce que la preuve ne couvre pas |
| Suite | ce qui reste à faire |

Ce gabarit rend visible le raisonnement, pas seulement le résultat. Une campagne qui publierait uniquement sa conclusion serait dogmatique ; une campagne qui publie ses options et ses limites est discutable.

Une campagne qui prétend à un verdict, et non à une simple observation, doit fixer ses conditions avant le premier run. Le gabarit retenu comporte quatre exigences : le phénomène candidat, formulé sans référence au résultat attendu ; la définition des métriques et des seuils numériques avec leur direction ; les graines, la population, l'horizon et les bras, c'est-à-dire une référence et un contraste ; la logique de verdict et le nombre de graines qui doivent passer.

Le rapport publie ensuite la provenance de chaque métrique, mesurée, absente ou zéro observé, et le verdict avec les graines en échec. Toute condition qui échoue est publiée comme telle, et aucun seuil n'est retouché après observation.

Cette dernière règle est la plus difficile à tenir, et la plus importante. Il est toujours tentant, devant un résultat presque conforme, d'ajuster un seuil de quelques points. Un seuil déplacé après le run transforme une prédiction en description, et la description en récit.

## 24.2 La stabilisation : rendre le monde viable

La première campagne visait la survie, et la première question du projet n'était pas scientifique : elle était mécanique, le monde tient-il ? Cette question précède toutes les autres, parce qu'un monde qui meurt ne peut rien produire, et parce qu'un monde maintenu en vie artificiellement ne produirait que l'artefact de son maintien.

Il faut donc distinguer deux manières de faire tenir un monde. La première ajoute des règles qui forcent la survie, par exemple une énergie minimale garantie. La seconde ajuste les coûts pour que la survie soit possible sans être assurée. La première est plus simple et elle tue la question ; la seconde est plus difficile et elle la laisse ouverte. Les campagnes racontées ici appartiennent toutes à la seconde famille.

Le constat de départ était simple : le monde mourait.

Le diagnostic a isolé plusieurs causes. Une dégradation périodique annulait la régénération des réserves. Le déplacement, action majoritaire, coûtait plus que le revenu amorti des repas, ce qui faisait décroître l'énergie sans borne. Et deux besoins sans mécanisme de satisfaction franchissaient leur seuil en déclenchant des actions coûteuses en permanence.

La correction n'a pas écrit de comportement : elle a rendu viables les défauts eux-mêmes, par suppression de la dégradation par défaut, régénération nette, coût de déplacement abaissé, gains d'énergie ajoutés et dérives abaissées. Sur les runs de contrôle, la population s'est maintenue, l'énergie est restée bornée, et aucune extinction n'est survenue.

Une remarque sur la nature de cette correction. Elle n'a pas ajouté de règle de comportement : elle a changé des valeurs et supprimé un mécanisme de dégradation. C'est la différence entre calibrer et programmer. Programmer aurait consisté à écrire « si la faim dépasse un seuil, chercher de la nourriture » ; calibrer a consisté à rendre le coût du déplacement compatible avec le gain d'un repas. La première solution aurait produit le comportement attendu et supprimé la question ; la seconde a laissé la question ouverte et rendu la survie possible.

La limite est explicite : cette campagne établit une viabilité sur un horizon et un profil donnés. Elle ne prouve pas qu'un autre monde serait viable, ni que des phénomènes intéressants apparaîtront. Elle prouve que le monde ne meurt plus dans les conditions mesurées.

Une campagne a aussi besoin d'un bras de contrôle, et ce point est souvent réduit à une formalité. Sans contrôle, un effet observé n'est pas attribuable : la population a peut-être changé pour dix raisons simultanées. Le contrôle consiste à rejouer la même chose en retirant un mécanisme, et à regarder si le comportement disparaît. C'est la seule manière de transformer une corrélation en attribution.

## 24.3 L'enchaînement : comparer sans rouvrir le monde

Deux chemins d'enchaînement donnent les mêmes séries, et c'est le résultat de la deuxième campagne : comparer plusieurs populations ne demande pas de rouvrir le monde.

La réponse est l'enchaînement par réinitialisation : dans une session unique, plusieurs populations différentes sont exécutées par réinitialisation partielle, en conservant le serveur. Les séries obtenues sont identiques à celles du chemin classique, ce qui montre que la comparaison ne dépend pas de la manière d'enchaîner.

La limite porte sur un nombre de populations et de graines fixé. La campagne ne tranche pas la question ouverte du nombre de runs nécessaires pour conclure statistiquement.

## 24.4 La cadence, la pression et les essais de charge

La troisième campagne visait la résistance : que se passe-t-il quand un travailleur ralentit ou se fige, quand la connexion meurt ?

Le protocole a fait tourner le système en trois phases, régime nominal, travailleur gelé, reprise, à deux cadences demandées. Les observations sont nettes : la base reste figée au tick exact pendant le gel, le rattrapage se fait par lots, un retard apparaît entre la demande et l'exécution, des trous apparaissent à la cadence la plus élevée et disparaissent à la plus basse, et une reconnexion après mort violente se produit en une fraction de seconde.

Je ne recopie pas ces valeurs. Elles décrivent une machine, une version et un profil, et le document qui les porte est daté d'octobre 2026 ; les citer sans leur machine donnerait une fausse impression de généralité. Ce que je retiens est la leçon, qui ne dépend pas des chiffres : sous pression, l'honnêteté de l'instrument compte plus que la performance brute. Un trou visible vaut mieux qu'un trou recousu.

La quatrième campagne visait le débit. Le résultat est documenté et publié tel quel : à 100 agents, la pile tient environ 13,1 ticks par seconde, avec l'analyse à chaque tick ; au-delà, l'ingestion ECHOS, qui travaille sur un seul fil, borne la pile. Le relevé donne la machine (un poste de bureau, processeur Intel Core i7-8750H, 15,8 Go de mémoire, Windows 11, .NET 10.0.402), la version du moteur et le protocole (100 agents, en direct, analyse à chaque tick), et il date ses mesures du 19 octobre 2026.

Un essai de charge qui ne montre que ses réussites n'est pas un essai de charge. Publier qu'un système plafonne est désagréable ; c'est pourtant ce qui donne du crédit aux autres chiffres. Si je n'avais publié que les cas favorables, tous mes chiffres seraient suspects. En publiant le plafond, je prouve que je mesure au lieu de sélectionner.

Une deuxième leçon accompagne celle-là. Un plafond de débit n'est pas une propriété du moteur en général : il dépend de la structure de la perception, du nombre d'entités et de la machine. Le relevé d'essai de charge qui l'a mesuré indique ces trois éléments, et c'est ce qui le rend utilisable. Un plafond annoncé sans machine serait une rumeur. La valeur citée ne vaut donc que pour cette machine, cette version et ce protocole ; c'est à cette condition qu'elle se vérifie, et le lecteur qui veut la contester a de quoi ouvrir le relevé.

Une réserve de lecture s'impose : ces mesures ne concernent pas le monde de la V2. Elles portent sur le moteur historique, à une version et sur un poste. Le chapitre 27 les classe parmi les limites de provenance.

## 24.5 La validation sur une seconde plateforme

Porter la pile sur une seconde plateforme a révélé quatre défauts que les tests de la première ne voyaient pas : c'est le résultat de la cinquième campagne. Sur une machine réelle, la construction s'est faite sans avertissement, le parcours de bout en bout a fonctionné contre un moteur publié et une analyse réelle, et plusieurs travaux d'intégration sont passés au vert après correction de quatre défauts révélés par les premiers lancements.

Ce sont les premiers tests sur une nouvelle plateforme qui révèlent les défauts d'environnement, et non ceux qui passaient déjà sur l'ancienne. Les quatre défauts n'étaient pas de conception : c'étaient des hypothèses implicites sur la plateforme, un comportement d'interpréteur de commandes, un test qui supposait un autre système, un verrou qui ne se libérait pas, un seuil de débit trop optimiste. La portabilité se prouve en portant.

### Ce qu'une campagne ne peut pas faire

Une campagne ne peut pas établir ce qu'elle n'a pas mesuré. Cette phrase paraît une évidence, et elle est la source de la plupart des surinterprétations.

Trois cas reviennent. Une campagne de viabilité établit qu'une population survit, pas qu'elle vit quelque chose d'intéressant. Une campagne de comparaison établit que deux chemins donnent les mêmes séries, pas que les séries soient justes. Une campagne de portabilité établit qu'une pile fonctionne sur une seconde plateforme, pas que ses résultats soient généralisables.

La règle de lecture qui en découle est simple : je nomme toujours le critère qu'une campagne satisfait, et je m'interdis de le transformer en critère voisin. Une preuve de transport n'est pas une preuve de reproduction ; une preuve de reproduction n'est pas une preuve de phénomène ; et une preuve d'identité, c'est-à-dire deux séries qui se superposent, n'est pas une preuve de justesse.

## 24.6 La campagne d'octobre et son verdict

Une campagne distincte mérite d'être racontée, parce qu'elle est la seule qui ait produit un verdict avec contraste. Elle porte sur une question précise, avec des seuils figés avant le premier run, un bras de référence et un bras d'ablation, et elle est conservée dans un rapport pérenne daté d'octobre 2026.

Son résultat se lit en deux temps. La quête spatiale est confirmée par contraste : retirer le mécanisme supprime le comportement, le remettre le rétablit. Le cycle social n'est pas confirmé : le contraste ne produit pas l'effet attendu, et aucun seuil n'a été déplacé pour le sauver.

Le contraste a une forme précise qu'il faut décrire, parce qu'elle distingue une preuve d'une corrélation. Le bras de référence contient le mécanisme ; le bras d'ablation le retire ; tout le reste est identique, graines, population, horizon, surcouche. Si le comportement disparaît dans l'ablation et revient dans la référence, l'attribution est possible. Si le comportement persiste sans le mécanisme, alors le mécanisme n'est pas la cause, et le résultat est négatif.

Je souligne ce point parce qu'il est le seul endroit du texte où un mécanisme est confirmé par contraste. Ce n'est pourtant pas un résultat sur la question directrice : la quête spatiale est une conduite individuelle et la confirmation porte sur un mécanisme, pas sur une structure collective. Le cycle social, qui touche au collectif, n'a pas passé le contraste.

## 24.7 La reprise d'une campagne interrompue

Une campagne dure des heures, et elle est interrompue. La question de la reprise n'est donc pas théorique : elle décide si une nuit de calcul est perdue ou conservée.

La règle appliquée est déclarative. La reprise s'appuie sur l'index des runs et sur le journal de campagne, jamais sur un balayage du disque. Les runs terminés ne sont pas rejoués ; l'entrée d'un run repris est identique à celle du run d'origine, et le journal l'atteste.

Ce dispositif a une conséquence sur la lecture des résultats. Une campagne reprise n'est pas une nouvelle campagne : c'est la même, avec une interruption dans son journal. Si la reprise produisait une histoire différente, une campagne longue serait incomparable à elle-même selon qu'elle ait été interrompue ou non. C'est pourquoi la reprise doit être prouvée, et non seulement espérée.

La limite est celle du paquet : un paquet interrompu est récupérable, pas valide. La reprise restaure un état de travail, elle ne transforme pas un paquet incomplet en archive scellée.

## 24.8 Ce que ces campagnes ne prouvent pas, et ce qu'elles ont appris

Il faut être précis sur ce que ces enquêtes n'établissent pas. Elles établissent que le monde tient, que les comparaisons sont reproductibles, que l'instrument signale ses trous, que la plateforme est portable et qu'un mécanisme individuel réagit à son ablation.

Elles ne prouvent pas qu'un phénomène émergent intéressant apparaîtra, ni qu'un résultat observé soit autre chose qu'une conséquence des paramètres choisis. Ce sont des campagnes de mécanique : elles vérifient que la machine fonctionne. Elles ne sont pas des campagnes de phénomène.

Cette distinction est le cœur du chapitre. Une plateforme qui fonctionne est la condition d'une découverte, pas la découverte elle-même. Confondre les deux est l'erreur la plus flatteuse et la plus fréquente dans un projet de simulation.

Cinq leçons se dégagent, et elles sont toutes des leçons de méthode.

Mesurer avant d'affirmer. Isoler une cause avant de corriger. Assumer une correction par un changement de version et un recalcul d'empreinte. Publier les échecs. Refuser de présenter une intention comme une livraison.

Une sixième s'y ajoute, propre aux campagnes de verdict : figer les seuils avant le premier run, et ne jamais les déplacer après. Un projet qui respecte cette règle peut publier un résultat négatif sans se déshonorer ; un projet qui la viole ne peut plus publier de résultat positif crédible.

Ce chapitre a montré la méthode à l'œuvre, et il a montré autre chose : chacune de ces cinq campagnes aurait pu être racontée comme une réussite, et aucune ne l'est. Une campagne de viabilité établit qu'une population survit ; une campagne de comparaison, que deux chemins donnent les mêmes séries ; une campagne de portabilité, qu'une pile fonctionne ailleurs ; une campagne d'ablation, qu'un mécanisme est la cause d'un comportement. Aucune ne dit qu'un phénomène intéressant est apparu.

La réserve tient en trois phrases. Aucun des sept protocoles d'expérience n'a été exécuté, et le chapitre suivant le détaille. Aucun chiffre de débit, de latence ou de couverture n'est donné ici : ces valeurs dépendent d'une machine et d'une version, et plusieurs datent d'octobre 2026. Enfin, ces campagnes ne se comparent pas entre elles, parce que chaque preuve répond à son propre critère, et le nombre de runs nécessaires pour conclure statistiquement reste une question ouverte.
