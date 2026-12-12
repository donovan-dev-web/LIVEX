# Chapitre 19. Sceller pour rejouer

L'émergence ne se proclame pas : elle s'archive. Ce chapitre décrit comment l'outil de session enchaîne des runs reproductibles, reprend une campagne interrompue, et scelle le tout dans un paquet déterministe, rouvrable des mois plus tard.

Le mot archive a ici un sens fort. Il ne s'agit pas de conserver une sortie pour mémoire, mais de constituer un objet qui rejoue. Une campagne archivée doit pouvoir être rouverte, comprise sans le logiciel qui l'a produite, et comparée à une autre. Le paquet est cet objet. Tout le chapitre décrit les propriétés qui le rendent rouvrable et reproductible, et les précautions qui l'empêchent de mentir.

**Pourquoi ce chapitre compte pour la question directrice.** Un résultat que je ne peux pas rouvrir ni rejouer n'est pas un résultat, c'est une anecdote. Le paquet est un bocal scellé : tout ce qui s'y est produit peut être rouvert, examiné, comparé. Il compte pour la question parce qu'il transforme une observation en objet partageable et vérifiable. Sans lui, une structure observée resterait une histoire que je raconte.

## 19.1 Campagne et run

Deux niveaux d'exécution organisent le travail.

Une **campagne** est un ensemble paramétré de runs, destiné à produire une analyse agrégée. C'est l'unité de partage et d'archivage. Un **run** est une exécution élémentaire, reproductible et autonome. C'est l'unité d'échec et de reprise.

Une campagne est entièrement décrite par un objet de définition, écrit dans le paquet au moment de sa création. Cet objet porte un identifiant, un titre, un profil d'exécution, la configuration du moteur, référencée ou incluse, le nombre de runs, l'horizon de ticks, la stratégie de dérivation des graines, la graine de base, la politique d'échec et une note libre.

| Champ de la définition | Rôle |
| :-- | :-- |
| identifiant | nom stable de la campagne |
| titre | libellé affichable |
| profil | profil d'exécution |
| configuration | moteur, référencé ou inclus |
| nombre de runs | effectif de la campagne |
| horizon de ticks | durée de chaque run |
| stratégie de graine | dérivation des graines |
| graine de base | point de départ |
| politique d'échec | comportement en cas d'échec |
| note | texte libre |

La séparation entre campagne et run découple l'unité de partage de l'unité d'échec. Si un run échoue, je le reprends sans perdre la campagne. Si une campagne est terminée, je la partage comme un tout. L'inverse obligerait à tout refaire pour une seule erreur, ou rendrait une campagne inséparable de ses runs.

## 19.2 L'exécution séquentielle

En version 0.1, les runs d'une campagne s'exécutent l'un après l'autre. Un seul moteur sert toute la campagne, un run n'est jamais lancé avant que le précédent soit terminé, l'ordre est stable, et chaque run reçoit une graine distincte.

La séquentialité est un choix, non une limite subie. Paralléliser des runs exigerait plusieurs moteurs, donc des ressources supérieures, et surtout une gestion soigneuse des ports, des bases d'analyse et des fichiers. Pour une première version, la simplicité prime : un run à la fois se reprend facilement et se diagnostique aisément. Je préfère annoncer une limite que je maîtrise plutôt que promettre une parallélisation non vérifiée.

## 19.3 Les graines ne sont jamais inventées

La reproductibilité d'une campagne repose sur des graines prévisibles et dérivables, jamais tirées au hasard à l'exécution.

La stratégie **dérivée** calcule la graine d'un run comme la graine de base augmentée du numéro de run. La stratégie **explicite** prend une liste de graines donnée dans la définition. La stratégie **dérivée par hachage** disperse largement les graines.

```text
dérivée     : graine(n) = graine_de_base + n
explicite   : graine(n) = liste[n]
dérivée_hash: graine(n) = hash(graine_de_base, n)
```

La stratégie dérivée est celle par défaut, et l'outil n'invente jamais de graine : une campagne sans stratégie explicite est refusée à la création. La relation entre campagne, numéro de run et graine est écrite dans les métadonnées du run, afin qu'un run isolé reste reproductible sans la campagne entière.

Cette règle est une garantie, pas une commodité. Si les graines étaient tirées au hasard au moment de l'exécution, deux campagnes identiques produiraient des résultats différents, et je ne pourrais plus comparer. Une campagne est donc, en puissance, un ensemble de trajectoires déterminées.

## 19.4 Le cycle de vie d'un run

Un run traverse plusieurs états : planifié, en cours, terminé, échoué ou annulé. En cas d'échec, une politique détermine la suite : réessayer puis passer, s'arrêter, ou continuer.

Reprendre une campagne interrompue ne rejoue pas les runs déjà terminés. La reprise s'appuie sur l'index des runs et sur le journal de campagne, jamais sur un balayage du disque. L'entrée d'un run repris est identique à celle du run d'origine, et le journal l'atteste.

Ce détail distingue une reprise d'une relance. Relancer tous les runs ferait perdre le travail accompli ; deviner un point d'arrêt en inspectant le disque rendrait la reprise fragile. En s'appuyant sur l'index et le journal, la reprise est déclarative : elle sait où elle en est parce que le journal le dit. Le journal devient la mémoire de la campagne.

## 19.5 Un paquet, deux natures

Le paquet `.livexp` est le format unique de données de l'outil de session. Il porte une campagne, ses runs, les artefacts qu'ils ont produits et les rapports qui en découlent.

Il a une double nature. Il est **vivant** pendant la campagne : écriture continue, en incrément, pour la reprise et la supervision. Il est **scellé** après la campagne : aucune écriture, immuable, pour le partage et l'archivage.

Cette double nature est la propriété structurante du format. Le paquet est à la fois un espace de travail durable pendant l'exécution et un artefact autonome après coup, sans conversion ni export. Une campagne interrompue laisse donc un paquet récupérable, non un fouillis de fichiers intermédiaires ; une campagne terminée laisse un paquet scellé, non une conversion à refaire.

Le conteneur est le format ZIP, avec l'extension `.livexp`, en variante ZIP64 obligatoire, parce qu'une campagne dépasse couramment quatre gigaoctets. La compression est le déflate par défaut, le stockage brut pour les entrées déjà compressées. Le conteneur est un choix d'implémentation : le format est la structure logique, et un lecteur doit pouvoir ouvrir un paquet sans dépendre du ZIP.

## 19.6 Ce que contient un paquet

Un paquet contient un manifeste, la définition de campagne, un journal d'exécution, une provenance, une description du monde engagé, une note de lecture, un dossier de runs et un dossier d'analyse.

Le **manifeste** est le point de commit : il porte l'identité, l'état, la version de schéma et l'inventaire. Il est écrit en dernier ; son absence à jour signifie que le paquet est récupérable plutôt que valide.

La **définition** décrit la campagne de façon déclarative. Le **journal** trace les transitions, une ligne par événement, en ajout seul. La **provenance** consigne qui, quand, avec quelles versions et sur quelle plateforme. La **description du monde** retient le monde engagé : empreinte du contenu, graine de base, stratégie et pack ; elle est absente d'une campagne sans monde, ce qui est un cas légitime et non un défaut.

Chaque **run** possède ses métadonnées, sa configuration résolue, ses données, ses journaux et ses empreintes. Pour un run couplé, les données contiennent le flux brut du monde et son résumé. L'**analyse** contient les résultats par run, l'analyse agrégée et le rapport de référence.

La **note de lecture** joue un rôle particulier : elle permet d'ouvrir le paquet sans l'outil de session. Un paquet doit rester compréhensible même si le logiciel qui l'a produit n'est plus disponible. Un lecteur qui ouvrirait ce paquet dans vingt ans devrait pouvoir comprendre ce qu'il contient, à quelles versions et dans quelles conditions, à partir de son seul contenu.

Le nom du rapport de référence est unique : il n'a qu'un seul emplacement, et le dossier des rapports ne contient que des copies volontaires. Sans cette règle, un même fichier aurait deux emplacements concurrents et aucune source de vérité.

## 19.7 Trois états, aucune ambiguïté

Le manifeste porte un état parmi trois : **vivant**, la campagne est en cours et l'écriture est attendue ; **scellé**, la campagne est terminée et le paquet est immuable ; **récupérable**, l'écriture a été interrompue et la reprise est possible, avec un contenu incomplet.

Trois états suffisent, et leur existence repose sur une idée simple : un paquet n'est jamais dans un état ambigu. Il est en cours, terminé, ou interrompu-récupérable. Jamais « peut-être terminé » ni « probablement valide ». Cette clarté permet à la reprise de savoir quoi faire sans deviner.

## 19.8 L'ordre d'écriture

À la fin de chaque run, l'ordre d'écriture est normatif : d'abord le répertoire du run avec ses métadonnées, sa configuration et ses données, puis ses empreintes, puis l'index des runs, puis le journal, puis le manifeste recompté.

Cet ordre rend la reprise sûre. En écrivant d'abord les données, puis les empreintes, puis l'index, puis le journal, puis le manifeste, un arrêt brutal laisse toujours un état cohérent : si le manifeste n'est pas à jour, la campagne n'est pas terminée, et le paquet est récupérable. Le manifeste est le point de commit, et tout ce qui précède reste valide même si tout s'arrête après.

Le **scellement** rend le paquet immuable : horodatage de fin, passage à l'état scellé, recalcul d'empreinte, figage du journal, et normalisation des entrées du conteneur. Un paquet scellé est en lecture seule ; toute tentative d'écriture est refusée avec sa cause.

## 19.9 Deux paquets identiques, octet pour octet

Un paquet scellé est déterministe : deux campagnes de contenu identique produisent deux paquets identiques octet pour octet. Plusieurs sources de non-déterminisme sont neutralisées : horodatages des entrées fixés à une valeur d'époque, permissions normalisées, ordre d'écriture imposé, identifiants de session absents, chemins absolus interdits, noms d'entrées dérivés et jamais horodatés, compression à niveau fixé.

Cette propriété est vérifiable par une comparaison de fichiers. Elle fait du paquet un support de reproductibilité au même titre que la graine. Si deux campagnes identiques produisaient des paquets différents, je devrais rouvrir chaque paquet et comparer champ par champ ; en rendant le paquet déterministe, je transforme une vérification coûteuse en une comparaison élémentaire.

C'est aussi pourquoi la configuration résolue exclut les valeurs de transport : port de contrôle, jeton de session, identifiant de corrélation, horodatages et chemins. Ces valeurs changent à chaque exécution, et les inscrire ferait diverger deux paquets d'une même campagne qui doivent rester identiques.

La configuration résolue enregistre les décisions de l'outil de session, non les réglages internes du moteur, qui restent la propriété du composant. La surcouche qu'elle contient n'est pas une reformulation de la campagne : c'est le document réellement écrit avant le lancement, produit par le même type que celui qui a été appliqué. Le paquet ne peut donc pas attester une surcouche différente de celle qui a tourné.

Le journal mérite un mot de format, parce qu'il est la mémoire de la campagne. Il est écrit en lignes, une ligne par événement, en ajout seul : aucune ligne n'est réécrite, aucune n'est supprimée. Ce choix rend le journal lisible par un simple défilement et robuste à une interruption, puisqu'une ligne partielle est la seule perte possible. Un format binaire compact serait plus petit et impossible à inspecter à l'œil ; pour un journal d'exécution, la lisibilité vaut mieux que la taille.

La note de lecture, elle, est rédigée à la création du paquet, et non après la campagne. C'est une décision contre-intuitive : une note de lecture semblerait devoir s'écrire à la fin, quand on sait ce qui s'est passé. Mais une campagne interrompue doit rester compréhensible, et une note écrite à la fin manquerait précisément dans ce cas. La note décrit donc ce que le paquet contient et comment l'ouvrir, pas ce que la campagne a démontré.

## 19.10 Version et ouverture

Le format porte un champ de version de schéma, obligatoire dans le manifeste et dans la configuration résolue. L'évolution additive ajoute des champs optionnels dans une même version majeure. Une suppression ou un changement de sens impose un incrément majeur. Un schéma supérieur à celui que le lecteur connaît produit un refus explicite, jamais une lecture approximative ; un schéma inférieur est lu en ignorant les champs inconnus.

Le numéro de version du format est indépendant de celui de l'outil de session. Cette indépendance est nécessaire, parce que les deux objets ne changent pas au même rythme.

L'ouverture suit l'état : un paquet scellé s'ouvre en lecture avec la garantie du scellement ; un paquet vivant s'ouvre en lecture avec un avertissement de campagne en cours ; un paquet récupérable s'ouvre avec une proposition de reprise ; un schéma inconnu est refusé avec la version requise et la version lue ; un paquet corrompu est refusé en nommant l'entrée fautive, ou lu partiellement avec un signalement.

## 19.11 La sécurité du conteneur

Le format intègre des contre-mesures : refus des chemins de traversée, plafond de taille décompressée et de ratio de compression contre les bombes de décompression, refus des entrées exécutables et des liens symboliques, verrou d'écriture exclusif, vérification du contrôle d'intégrité de chaque entrée, et absence de secret dans la configuration résolue.

L'absence de secret mérite une phrase. Un paquet d'archive est destiné à être partagé : il ne doit contenir aucun jeton, aucune clé, aucun mot de passe. Un format d'archive partageable doit être sûr à partager par construction, non par précaution ajoutée après coup.

Des limites sont déclarées, et je les cite avec leur date : soixante-cinq mille cinq cent trente-cinq runs par paquet, une taille d'entrée plafonnée à seize gibioctets depuis le 7 octobre 2026, un ratio de décompression plafonné à cent pour un (`docs/launcher/PACKAGE_FORMAT.md`, relevé du 30 septembre 2026, mis à jour le 7 octobre). Ces plafonds sont des garde-fous, non des optimums.

Deux sujets restent ouverts, et je ne les comble pas : le chiffrement et la signature du paquet. Aucun des deux n'est prévu dans cette version. Un paquet destiné au partage devrait sans doute être signé, mais la signature suppose une autorité de certification définie, et cette décision n'est pas prise.

## 19.12 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré comment une campagne enchaîne des runs reproductibles, comment elle se reprend sans rejouer, et comment elle se scelle dans un paquet déterministe. C'est par ce dispositif qu'une observation devient un objet archivé, partageable et rouvrable, plutôt qu'une anecdote d'écran.

Une nuance doit être tenue. Un paquet prouve qu'un run s'est déroulé, avec quelles versions et quelle graine. Il ne prouve pas que ce run réponde à la question. La preuve de bonne exécution et la preuve de résultat sont deux choses différentes, et ce chapitre ne fournit que la première.

## 19.13 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas qu'une campagne ait été conduite jusqu'à son terme. Aucun paquet scellé n'est cité ici comme preuve de résultat.
- Il ne donne aucune mesure de durée, de taille réelle ou de coût d'archivage. Ces valeurs dépendent de la campagne.
- Il ne décrit pas la parallélisation : elle est envisagée, pas livrée.
- Il ne règle pas la signature des paquets, qui reste ouverte.
- Il ne dit rien des campagnes qui échouent : la politique d'échec existe, son usage réel n'est pas mesuré ici.
