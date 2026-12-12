# Annexe A. Contrats de transport

**État de cette annexe** : arrêtée au 12 décembre 2026. Elle décrit les contrats tels qu'ils sont datés dans le dépôt à cette date. Un contrat change avec une version, et cette annexe périme avec la sienne : le lecteur qui la consulte après une nouvelle version doit lire le contrat du composant, pas cette page.

**Ce que cette annexe donne** : les numéros de contrat en vigueur, la forme des messages, les règles de compatibilité, et les éléments d'état ajoutés depuis le gel. **Ce qu'elle ne donne pas** : les tables de champs complètes, les listes de codes et les exemples de charge utile. Ces éléments vivent dans les contrats du composant, et une copie de table dans un livre périme au premier ajout.

## A.1 Les numéros en vigueur

| Contrat | Version | Date | Portée |
| :-- | :-- | :-- | :-- |
| Observabilité SYNE | `0.9.0` | 12 décembre 2026 | forme des instantanés, des événements et du flux d'observations |
| Couplage SYNE ↔ PRISM | `1.0.0` | 12 décembre 2026 | poignée de main, tick, commandes, observations |
| Protocole PRISM sur le fil | `1.2.0` | 12 décembre 2026 | messages du monde, y compris les ajouts de `1.1.0` et de `1.2.0` |
| Description du monde | `1.1` | — | structure envoyée à l'initialisation |

Un quatrième numéro circule dans les documents : `2.0.0`, proposition non en vigueur. Il ne doit pas être lu comme un contrat actif. Une proposition qui n'est pas en vigueur ne s'applique à aucun message.

Les deux premiers numéros ne bougent pas ensemble. Le contrat d'observabilité de SYNE et le contrat de couplage ont des versions distinctes, et une phrase qui dirait « le contrat » sans préciser lequel serait ambiguë. Cette annexe les nomme toujours par leur portée.

## A.2 Contrat d'observabilité de SYNE, version 0.9.0

Le contrat d'observabilité décrit ce que SYNE publie vers l'extérieur : les instantanés, les événements et le flux d'observations. Il porte un numéro propre, et sa dernière mise à jour est datée du 12 décembre 2026.

**Initialisation.** Avant tout instantané, SYNE émet un message d'initialisation qui porte la version, la graine et la description du monde. La description versionnée contient les dimensions du monde, la taille de cellule et les obstacles initiaux. Une version de description `1.1` ajoute la durée simulée par tick et les règles de comparaison entre versions.

**Instantané.** Chaque instantané porte la version du contrat, la version du moteur et l'identifiant du run. La version du moteur identifie les règles du run ; la version du contrat identifie la forme du message. Confondre les deux rendrait deux runs incomparables sans que la cause de l'incompatibilité soit visible.

**Retraits datés.** La version `0.7.0`, datée du 11 décembre 2026, a retiré deux champs : le nombre de lectures dans les livres et le nombre de membres dans les territoires. Ces deux valeurs valaient la taille d'une collection déjà publiée, et un consommateur pouvait les recalculer. Aucun autre champ n'a été retiré dans cette version.

Ce retrait est instructif pour un lecteur de contrats. Un champ redondant n'est pas neutre : il peut diverger de la collection qu'il compte, et un consommateur qui lit le champ au lieu de la collection accepte une incohérence invisible. Retirer la redondance est une correction, pas une simplification cosmétique.

**Contrôle de disponibilité.** Le point de contrôle de disponibilité accepte une version de description de monde facultative et renvoie l'état, l'identifiant du run, le tick, l'effectif vivant, la graine, le nombre maximal de ticks, l'indicateur de monde préparé, la version du monde et le nombre maximal de ticks demandé. Un consommateur qui ne lit pas `worldPrepared` peut interroger un monde qui n'existe pas encore.

**Compatibilité.** Le champ de version de l'instantané permet à un consommateur de détecter un changement de forme. Un consommateur qui ignore cette version peut servir des champs décalés sans erreur visible ; c'est la raison d'être du champ.

## A.3 Contrat de couplage SYNE ↔ PRISM, version 1.0.0

Le contrat de couplage est le seul endroit où la cognition et le monde se parlent. Il est versionné séparément du contrat d'observabilité, en `1.0.0`, et sa dernière mise à jour est datée du 12 décembre 2026.

**Poignée de main.** Le monde annonce sa disponibilité avec la version du monde, une empreinte de contenu, les sites d'apparition, le calendrier et les paramètres. La cognition applique ensuite les observations et envoie ses commandes. Aucune commande n'est acceptée avant cette annonce.

**Le tick.** Chaque tick produit un résultat qui porte la version du protocole, le numéro de tick, les observations et les événements. Le résultat est la seule unité de temps partagée entre les deux composants.

**Pagination.** Quand un tick dépasse le plafond de réponse, le monde renvoie une enveloppe paginée : un index de page, un nombre de pages, un indicateur de complétude et un curseur facultatif, avec un morceau d'observations et d'événements. La pagination n'est pas un détail de transport : un consommateur qui ignore la dernière page observe un tick incomplet sans le savoir.

**Commandes.** Le contrat gèle vingt-deux sortes de commande en `1.0.0`. Les macro-actions ont leur propre vocabulaire : obtenir un objet, fabriquer, fabriquer en macro, cultiver, contribuer à un chantier. Il n'existe pas de commande de construction directe : la construction passe par l'ouverture d'un chantier, puis par des contributions. Les accords de type demande et offre restent internes à SYNE ; après acceptation, SYNE peut demander un transfert ou un règlement bilatéral au monde.

**Transferts.** Le transfert et l'échange ne transportent ni politique de prix ni valeur d'objet. L'échange est le point de règlement d'une offre acceptée côté cognition : les deux identifiants et les deux quantités sont explicites, les deux agents doivent être proches, et le destinataire doit avoir été perçu. Le noyau échange les deux inventaires en transaction tout-ou-rien : un manque, une capacité insuffisante ou un refus ne laisse aucun transfert partiel.

**Chantiers.** Avec un pack compilé, l'ouverture, la contribution et la définition d'accès sont appliquées de façon idempotente dans le tick. Chaque contribution apporte une unité de travail et débite atomiquement les matériaux dus au prorata. Une contribution refusée ne consomme rien. Les matériaux consommés, les matériaux manquants, la progression, les gabarits compilés et les blocs posés survivent au point de sauvegarde.

**Échec de macro.** Un pas franchi émet un événement d'étape avec le numéro de pas et la quantité acquise. Une macro qui n'aboutit pas est retirée, et l'échec porte un motif propre. Ce motif est indispensable : sans lui, une macro disparue se lirait comme une macro terminée.

## A.4 Règles de compatibilité

Quatre règles, et elles suffisent à lire tous les cas.

Une version majeure différente est refusée avec un code explicite. Le monde ne tente pas d'interpréter un message d'une autre majeure.

Un client d'une version mineure antérieure reste accepté : il reçoit les ajouts en plus et doit les ignorer. La compatibilité se juge sur la majeure, pas sur la mineure.

Un ajout de champ facultatif est une version mineure. Un changement de vocabulaire, de charge utile ou de sémantique est une version majeure, même en pré-release.

Deux numéros peuvent coexister pour un même protocole : celui du document et celui du fil. Depuis la correction de la dette de version, ils bougent ensemble.

## A.5 Ajouts datés depuis le gel

Le protocole a été gelé en `1.0.0` le 4 novembre 2026, avec vingt-deux sortes de commande. Trois ajouts l'ont fait progresser, tous en mode addition.

La version `1.1.0`, datée du 12 décembre 2026, ajoute un champ facultatif d'engagement dans l'entrée d'agent, et trois clés d'état de soi : le suivi de chemin, la nuit, et les maîtrises.

La version `1.2.0`, datée du même jour, ajoute un élément d'état de soi : le dernier usage d'outil. Aucun champ n'a été retiré ni renommé dans ces deux versions.

Une précision de lecture : les événements d'étape de macro et le motif d'échec ne sont pas des ajouts de `1.1.0`. Le monde les émettait déjà en `1.0.0`, et la documentation les a rattrapés. Un événement documenté plus tard n'est pas un événement nouveau.

## A.6 Une limite déclarée : l'accès de groupe

Un constat daté du 10 décembre 2026 mérite sa place dans une annexe de contrats, parce qu'il change ce qu'un message peut faire. Le noyau du monde stocke les règles d'accès de type groupe, mais l'hôte ne fournit jamais l'appartenance : la phase de perception transmet une appartenance nulle. Un droit de groupe est donc stocké et inerte. Seuls les droits par agent sont applicables en `1.0.0`.

La conséquence est directe : aucun consommateur ne doit fonder un comportement sur un droit de groupe. Le passage à des droits collectifs effectifs dépend d'une décision et d'un contrat majeur. Une annexe qui tairait ce point laisserait croire qu'un droit stocké est un droit appliqué.

Un mot sur ce que le contrat ne dit pas, et qui surprend souvent. Il ne dit pas ce que le monde doit faire : il dit comment le lui demander. Une commande acceptée peut n'avoir aucun effet observable si le pack ne contient pas l'objet visé, et ce n'est pas une violation de contrat. Le contrat protège la forme et la compatibilité ; il ne protège pas la pertinence.

Cette séparation explique une règle de lecture du chapitre 22. Un consommateur qui reçoit un refus explicite est dans le contrat ; un consommateur qui reçoit un succès sans effet observable doit chercher le contenu, pas le transport.

## A.7 Ce que l'annexe ne recopie pas, et pourquoi

Cette annexe ne recopie ni la table complète des champs, ni les codes d'erreur, ni les exemples de charge utile, ni les versions de contenu. Trois raisons.

Un livre daté ne peut pas suivre un contrat qui change. Une table de champs recopiée serait fausse à la première addition.

Une liste de codes sans son contexte d'émission invite à des lectures fausses : le même code peut signaler un refus attendu ou une panne.

Et les versions de contenu changent avec chaque pack compilé, alors que le contrat de transport ne change pas. Les mêler dans une même annexe brouillerait la distinction entre la forme d'un message et le contenu qu'il transporte.

Le lecteur qui a besoin de ces éléments les trouve dans les contrats de chaque composant, à leur date. Cette annexe lui donne le cadre, pas le détail.

## A.8 Ce que cette annexe ne permet pas de conclure

- Elle n'établit pas que les deux composants sont intégrés de bout en bout : elle décrit des contrats, et le chapitre 22 décrit l'intégration.
- Elle ne dit rien de la performance du transport : aucune mesure de débit n'est publiée ici.
- Elle ne garantit pas la compatibilité future : elle donne la règle, pas la promesse.
- Elle ne remplace pas la lecture d'un contrat avant un branchement.
