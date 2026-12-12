# Chapitre 23. Reproductibilité et déterminisme

Tout le livre repose sur une promesse : même graine, mêmes réglages, même version, même trajectoire, au bit près. Ce chapitre explique comment cette promesse est tenue, comment elle est vérifiée, et pourquoi elle est, avant d'être technique, un contrat moral.

Le déterminisme est le concept le plus important du texte et le plus facile à sous-estimer. À première vue, c'est une propriété d'ingénieur : des runs identiques produisent des résultats identiques. En réalité, c'est ce qui sépare une expérience d'une anecdote. Sans déterminisme, j'observerais des phénomènes sans pouvoir dire s'ils se reproduisent ; je ne pourrais pas comparer deux configurations ; je ne pourrais pas discuter d'une décision, puisque la même situation pourrait produire autre chose.

C'est aussi la condition de la question directrice. Deux expériences identiques qui ne donnent pas le même résultat n'apprennent rien. La question repose donc sur une promesse invisible : même graine, mêmes réglages, même version, même trajectoire. Cette promesse transforme une observation en fait, une comparaison en mesure, et une décision en objet discutable.

## 23.1 La définition, et ce qu'elle n'exige pas

Le déterminisme bit-à-bit signifie que deux exécutions identiques, à graine, configuration, version et état initial égaux, produisent exactement la même trajectoire : mêmes événements, mêmes décisions, mêmes états.

La définition ne dit pas que la trajectoire est immuable : elle dit qu'elle ne change pas sans cause. C'est une nuance que beaucoup de lecteurs manquent, et la section 23.6 montre comment le projet a fait évoluer la trajectoire de façon volontaire, versionnée et vérifiée.

Sans cette propriété, je ne peux pas distinguer une conséquence d'une règle d'un effet accidentel de l'aléatoire ou de l'ordre d'exécution. Et cette distinction est tout le travail : un monde où je ne peux pas l'établir produit des images, pas des observations.

### Un contrat moral

Le déterminisme a une dimension qui n'est pas technique, et je veux la nommer avant les mécanismes. Il oblige à assumer ce que j'ai réglé. Un monde non déterministe permet une excuse permanente : le résultat diffère, donc le réglage n'est peut-être pas en cause. Un monde déterministe supprime cette excuse. Si deux runs identiques divergent, c'est un défaut ; si deux runs différents divergent, c'est un effet, et il faut le décrire.

Cette exigence a un coût pour moi. Elle interdit de présenter un résultat comme une tendance quand il vient d'un run unique, et elle interdit de changer un réglage sans changer la version. En échange, elle donne au lecteur un moyen de contrôle : il peut refaire, et il doit retrouver la même chose.

Le déterminisme n'est donc pas seulement une propriété du logiciel, c'est une règle de conduite. Un texte qui décrit un monde reproductible sans jamais citer de graine ni de version ne respecte pas cette règle, même si son logiciel la respecte.

## 23.2 Les quatre piliers

Une exécution est reproductible si quatre éléments coïncident : la graine, un entier de soixante-quatre bits ; la configuration ; la version du moteur, qui identifie les règles ; et l'état initial.

| Pilier | Ce qu'il fixe | Pourquoi il compte |
| :-- | :-- | :-- |
| Graine | la suite pseudo-aléatoire | point de départ du hasard |
| Configuration | tous les paramètres | réglages du monde |
| Version moteur | les règles | deux versions ne sont pas comparables |
| État initial | les conditions de départ | d'où part le monde |

La version du moteur joue un rôle particulier : elle identifie les règles du run. Deux runs à graine et configuration identiques, mais à versions différentes, ne sont pas comparables, parce que les règles ont changé. C'est pourquoi la version figure dans chaque message : un observateur peut toujours vérifier qu'il compare ce qui est comparable.

Cette exigence a une conséquence pratique que je veux nommer : une comparaison entre deux runs de versions différentes n'est pas interdite, elle est simplement sans valeur d'identité. Elle peut montrer un effet du changement de règles, et c'est parfois utile ; elle ne peut pas prétendre que la différence vient d'un paramètre.

## 23.3 Le générateur et la restauration

Le moteur utilise un générateur unique et sérialisable, `xoshiro256**`, initialisé par `splitmix64` à partir de la graine. Il est rapide, sa qualité statistique est éprouvée, et son état tient en quatre mots de soixante-quatre bits, donc facilement sérialisable.

Une règle stricte l'accompagne : l'usage du générateur standard du cadre d'exécution est interdit. Deux raisons, et chacune suffirait. Son état interne n'est pas exposé de manière portable, donc je ne peux ni le sauvegarder ni le restaurer exactement. Et son algorithme peut changer d'une version du cadre à l'autre, ce qui ferait diverger deux runs identiques exécutés sur deux plateformes.

Interdire un générateur paraît excessif jusqu'à la première conséquence constatée. Un monde sauvegardé avec un générateur non sérialisable se reprend de façon plausible et fausse : les positions sont là, la suite pseudo-aléatoire ne l'est plus. La reprise produit alors une autre histoire, et rien ne le signale.

La reprise découle de la même exigence. L'état complet du générateur est sauvegardé à chaque sauvegarde. Une simulation sauvegardée, rechargée puis poursuivie, produit exactement les mêmes événements qu'une exécution ininterrompue.

Le choix de restaurer plutôt que de rejouer a une conséquence pratique considérable. Rejouer depuis le début pour atteindre un tick donné prendrait un temps proportionnel à ce tick, et deviendrait impraticable pour des runs longs. Restaurer l'état prend un temps constant. C'est ce qui rend la reprise utilisable dans une campagne dont les runs durent des centaines de milliers de ticks.

Le chapitre 12 a décrit ce que contient un instantané et ce qui est reconstruit. Je n'y reviens pas, sinon pour rappeler la règle : ce qui est dérivable est recalculé, ce qui ne l'est pas est sauvegardé.

## 23.4 L'ordre causal et le hasard dérivé

Les sous-systèmes s'exécutent dans un ordre causal strict, et aucune exécution parallèle ne doit introduire de non-déterminisme : une parallélisation de la perception, par exemple, doit rester déterministe par agrégation d'ordre fixe. La raison est arithmétique : une somme de nombres flottants dépend de l'ordre dans lequel les termes sont additionnés, et une réduction parallèle qui changerait d'ordre changerait les derniers bits du résultat. Fixer l'ordre de l'agrégation suffit donc à rendre la parallélisation compatible avec l'empreinte.

Là où un hasard est nécessaire, déplacement, incompréhension d'un message, tirage de conflit de priorités, mutation d'héritage, il est dérivé d'un hachage stable des identifiants et du tick, jamais du générateur global. Ce hachage produit une valeur qui ressemble à un tirage et qui est entièrement déterminée par ses entrées.

Deux conséquences en découlent, et la seconde est la plus importante. J'obtiens de la variété sans consommer le générateur, donc sans coupler les entités entre elles par le hasard. Et un ajout local, une entité de plus, un message de plus, ne décale pas la suite pseudo-aléatoire du monde entier. Un générateur global partagé aurait créé des couplages invisibles : l'entité qui tire un nombre déplace la suite de toutes les autres.

## 23.5 La vérification

Le déterminisme n'est pas affirmé, il est testé. Un test de reprise vérifie qu'un run relancé depuis une sauvegarde produit le même hachage qu'un run ininterrompu. Des empreintes de trajectoire détectent toute divergence. Des matrices de graines par configuration exécutent un jeu fixe de graines sur un horizon défini et comparent les empreintes. Une matrice ne prouve pas qu'un effet existe ; elle montre qu'il se répète sur les graines essayées, ce qui suffit à distinguer une règle d'une coïncidence.

Deux empreintes de référence sont épinglées par défaut : une empreinte de perception et une empreinte d'état complet. Toute altération bit-à-bit de la trajectoire change ces valeurs et fait échouer un test.

La distinction entre les deux empreintes n'est pas décorative. L'empreinte de perception couvre ce que les entités ont reçu ; l'empreinte d'état couvre tout, y compris les états internes. Une divergence peut donc apparaître dans l'une et pas dans l'autre, et cette asymétrie est une information : elle dit si l'écart est survenu dans l'observation ou dans l'état. Deux empreintes valent mieux qu'une, parce qu'elles localisent la faute au lieu de la signaler.

Le mécanisme le plus instructif est un test de régression qui vérifie deux choses à la fois : que deux runs identiques produisent le même résultat, et que deux graines différentes produisent des résultats différents. Sans la seconde vérification, un moteur figé, qui produirait toujours la même chose quelle que soit la graine, passerait le premier test sans être déterministe au sens utile. Le test s'assure donc que la graine a bien un effet, en plus de garantir que les mêmes entrées donnent le même résultat.

Je ne cite pas le contenu exact de ce test, ni sa graine, ni son effectif. Ces valeurs appartiennent au code de test et changeraient avec lui ; ce qui compte ici est la double assertion, qui est la propriété à retenir.

## 23.6 Les altérations volontaires et l'échelle temporelle

Le déterminisme n'exige pas l'immobilité. Le projet a volontairement changé la trajectoire lors de deux calibrations successives. Chaque changement a suivi trois gestes simultanés : incrémenter la version, mettre à jour la version diffusée, et recalculer les empreintes de référence dans la même validation que la décision. La cause du changement a été isolée et vérifiée.

La règle se formule ainsi :

```text
version inchangée   => trajectoire inchangée (même graine, même configuration)
trajectoire changée => version incrémentée ET empreintes recalculées
```

Cette règle transforme le déterminisme d'une contrainte en garde-fou. Il ne s'agit pas d'interdire tout changement, il s'agit d'interdire les changements invisibles. Un changement annoncé, versionné et vérifié à nouveau est légitime ; un changement silencieux ne l'est pas.

Ce point répond à une objection fréquente, et je la prends au sérieux. L'objection est prévisible : à quoi bon un déterminisme que le projet casse quand il le veut ? La réponse est que le déterminisme n'est pas une promesse d'immobilité, c'est une promesse de traçabilité. Un monde figé serait inutilisable, parce qu'aucune calibration ne serait possible. Un monde qui change sans le dire serait trompeur. Le projet choisit le changement tracé.

Un second levier mérite le même examen : l'échelle temporelle. Un cas particulier montre comment introduire de la liberté sans falsifier le passé. Le moteur dispose d'un levier d'échelle temporelle : la durée simulée par tick. Au ratio neutre, une minute simulée par tick, chaque opération retourne simplement sa valeur d'entrée : aucune arithmétique n'est appliquée, et la trajectoire de référence reste inchangée au bit près.

```text
R = (secondes simulées par tick) / 60        [ratio neutre : R = 1]
R = 1  => valeur inchangée (aucune arithmétique)
R ≠ 1  => les grandeurs de processus sont mises à l'échelle, les cadences restent en ticks
```

La distinction entre grandeurs de processus et cadences mécaniques n'est pas arbitraire. Un taux de faim se mesure en minutes simulées, donc il suit l'échelle. Une cadence de délibération, une sauvegarde, une portée se mesurent en ticks, donc elles ne suivent pas. Confondre les deux ferait dépendre la mécanique du réglage visuel, ce qui est exactement le genre de couplage que le projet refuse.

Une réserve accompagne ce levier, et elle est déclarée : à un ratio autre que neutre, la trajectoire change par construction, et les empreintes de référence ne valent plus. Le levier n'est donc pas un mode de comparaison, c'est un changement de rythme assumé.

## 23.7 Le déterminisme de bout en bout

Le déterminisme ne concerne pas que le moteur. L'observatoire produit des rapports déterministes : exports triés, absence d'horodatage d'émission, absence d'aléa. Deux lectures d'un run inchangé produisent un corps identique. La comparaison de deux runs s'appuie sur une empreinte de contenu canonique, et les méta-métriques de reproductibilité sont des fonctions pures, stables entre rejeux.

Le paquet décrit au chapitre 20 prolonge la chaîne : deux campagnes de contenu identique produisent deux paquets identiques octet pour octet. Le déterminisme devient donc une propriété de la chaîne complète : un run reproductible produit une série reproductible, qui produit un rapport reproductible, qui produit une archive reproductible.

Cette chaîne a une valeur pratique immédiate : une vérification coûteuse devient une comparaison de fichiers. Mais elle a aussi une valeur de lecture : si deux archives diffèrent, je sais que quelque chose a changé dans le monde ou dans les mesures, et je peux chercher quoi. Si les archives étaient opaques, la différence resterait invisible jusqu'à une recherche champ par champ.

## 23.8 Ce que le déterminisme ne couvre pas

Une liste de ce que la promesse ne couvre pas vaut mieux qu'une confiance implicite, et je la donne ici.

Le déterminisme ne couvre pas l'ordonnancement du système d'exploitation. Deux runs identiques peuvent prendre des durées différentes ; seule la trajectoire est identique, pas le temps de calcul. Il ne couvre pas l'horloge murale : aucune décision ne dépend de l'heure réelle, et c'est précisément pour cela qu'une pause ne change rien. Il ne couvre pas les entrées extérieures : une commande envoyée à la main pendant un run change la trajectoire, et c'est un changement d'entrée, non une rupture du déterminisme.

Il ne couvre pas non plus les versions. Deux versions différentes ne produisent pas la même trajectoire, et c'est voulu, comme la section 23.6 l'a montré. Il ne couvre pas un ratio temporel non neutre. Et il ne couvre pas la chaîne entière si un maillon n'est pas déterministe : un rapport qui porterait l'heure d'émission, un paquet qui contiendrait un jeton de session, et la chaîne serait rompue sans que le moteur soit en cause.

Cette liste a une utilité pratique : elle empêche de réclamer du déterminisme là où il ne peut pas exister, et elle désigne les endroits où il faut le défendre. Le moteur n'est pas le seul lieu de la promesse ; les outils qui l'entourent peuvent la rompre.

Ce chapitre a montré comment une promesse de reproductibilité se tient : quatre piliers, un générateur sérialisable, une restauration plutôt qu'un rejeu, un hasard dérivé de ses causes, des empreintes épinglées, et des changements volontaires tracés. C'est ce qui fait du dispositif un instrument : sans cette promesse, aucune comparaison d'expériences n'aurait de sens, et la question resterait une impression partagée. La règle du fait vérifié qui gouverne ce livre n'est pas une exigence de style ; elle est l'application du déterminisme à l'écriture, et elle en tire sa sévérité.

La réserve est double, et je la donne sans la diluer. Le déterminisme ne garantit pas les expériences : il en est la condition, et le chapitre 25 dit qu'aucune n'a été conduite. Et il ne couvre pas tout : ni l'ordonnancement du système, ni l'horloge murale, ni les entrées extérieures, ni les versions, ni un ratio temporel non neutre, ni la chaîne entière si un maillon n'est pas déterministe. Rien n'est dit ici du coût de cette rigueur, et aucun compte de tests n'est cité : ces comptes ne sont pas arrêtés pendant la revue, et je ne les cite pas.
