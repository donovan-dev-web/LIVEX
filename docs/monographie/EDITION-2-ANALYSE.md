# Analyse — à quoi sert ce livre, et ce qui ne va pas dans l'édition en cours

**Objet** : dire pour qui le livre est écrit, ce qu'il doit apporter, ce qui n'a pas sa place dans un livre, et ce qui ne tient pas dans l'édition arrêtée au 4 novembre 2026.
**Base** : `EDITION-2-CARTOGRAPHIE.md`, `EDITION-2-PREPARATION.md`, `REGISTRE-EDITION-2.md`, et la lecture du corpus.
**Règle** : cette analyse ne réécrit aucun chapitre.

---

## 1. Pour qui le livre est écrit

L'avant-propos annonce trois lecteurs : le curieux, le développeur, le lecteur scientifique. L'intention est juste, et elle ne suffit pas. Les trois lecteurs ne veulent pas la même chose, et le livre leur donne aujourd'hui le même texte, lu à trois vitesses.

| Lecteur | Ce qu'il vient chercher | Ce qu'il doit pouvoir faire en refermant | Ce qui le fait fuir |
| :-- | :-- | :-- | :-- |
| Le lecteur curieux, non technicien | une histoire de construction, une question tenue | raconter le projet à quelqu'un d'autre en trois minutes | les tableaux de paramètres, les versions de contrat, les compteurs de tests |
| Le développeur ou l'ingénieur | des mécanismes exacts, des valeurs, des contrats | retrouver un mécanisme et le vérifier dans le code | les précautions répétées, les rappels de méthode à chaque section |
| Le lecteur scientifique ou le pair exigeant | une méthode, des preuves, des limites | juger ce qui est établi et ce qui ne l'est pas | les promesses vagues, les chiffres sans source, les conclusions déguisées |

Un quatrième lecteur existe et n'est nommé nulle part : **Donovan lui-même, dans deux ans**. Le livre doit lui permettre de retrouver ce qu'il croyait, ce qu'il avait mesuré, et pourquoi il avait tranché ainsi. C'est l'usage le plus sûr d'un livre daté, et c'est celui qui justifie le plus de rigueur sur les dates.

Une conséquence pratique : il n'y a pas trois éditions à écrire. Il y a un texte principal lisible par le curieux, et des couches de précision que les deux autres lecteurs iront chercher. Cette hiérarchie existe déjà (le livre se lit « à deux vitesses », dit le chapitre des conventions). Elle est énoncée, pas réalisée : les tableaux de paramètres sont dans le fil, pas en marge.

---

## 2. Ce que le livre doit apporter qu'aucune autre page n'apporte

Le dépôt contient déjà tout : architecture, contrats, spécifications, ADR, protocoles, statuts, glossaire, site public. Un livre qui répète ces pages n'a aucune raison d'exister. Il en a une, et une seule, qu'il faut tenir.

**Le livre est le seul endroit où la chaîne complète est racontée d'un bout à l'autre, à une date donnée.**

Cette chaîne va de la question à la mesure, et elle ne se lit nulle part ailleurs en un seul tenant :

1. une question qui ne se tranche pas en discutant ;
2. des lois locales qui rendent la réponse possible sans la programmer ;
3. une décision d'agent, déroulée chiffre par chiffre, jusqu'à l'action ;
4. un instrument qui mesure sans toucher, avec sa provenance ;
5. des campagnes rejouables ;
6. l'aveu de ce qui n'est pas mesuré, à la date de l'édition.

Aucun document du dépôt ne porte cette chaîne. Les documents du dépôt portent chaque maillon, à jour, et c'est leur rôle. Le livre porte le trajet, et le prix payé pour le tenir : deux calibrations, un benchmark qui plafonne, un verdict non confirmé, une extraction de moteur qui a changé l'autorité du monde.

Trois choses en découlent, qui sont la valeur propre du livre :

- **La datation.** Un livre qui dit « au 4 novembre 2026, voici ce que je pouvais affirmer » rend service. Une documentation qui dit « actuellement » ne rend jamais ce service, parce qu'elle ne sait pas ce qu'elle affirmait hier.
- **La continuité du récit.** Le lecteur suit Charlie d'un chapitre à l'autre, voit une calibration changer une trajectoire, comprend pourquoi un zéro peut vouloir dire « l'instrument n'a rien vu ». Cette continuité est un travail d'écriture, impossible à obtenir par agrégation de pages.
- **L'aveu tenu dans la durée.** Ce que le projet a refusé, corrigé, abandonné. Un dépôt garde l'état courant et des archives ; il ne raconte pas la décision.

Ce que le livre n'apporte pas, et ne doit pas prétendre apporter : des procédures, des valeurs à jour, une vérité sur l'émergence.

---

## 3. Ce qui relève de la documentation et n'a pas sa place dans un livre

La règle de tri est simple, et elle vaut pour toute l'édition 2 :

> **Si une page devient fausse au prochain commit, elle appartient à la documentation. Elle n'entre dans le livre que comme fait daté, avec sa date et sa version.**

Application au corpus actuel :

| Énoncé présent dans le livre | Où il devrait vivre | Pourquoi |
| :-- | :-- | :-- |
| Compteurs de tests par suite, tableaux de couverture (chapitre 4) | statut transverse daté | faux au prochain lot ; le chapitre de méthode se périme pour rien |
| Versions de contrat et schémas de messages (SYNE V, annexes A et I) | contrats du composant | versions recopiées, donc périmées (0.5.0 contre 0.6.0 ; SQLite 6 contre 9) |
| Valeurs par défaut de calibration, tableaux de paramètres (SYNE I et VI, annexe I) | fichiers de configuration | une valeur change, le livre ment |
| Endpoints, codes HTTP, formes de réponse (ECHOS IV) | `API_REST.md` | documentation d'usage, sans valeur narrative |
| Parcours d'installation, dix étapes, modes d'exécution (chapitres 9 et 9b) | guide d'installation | procédure, pas récit ; deux chapitres pour cela |
| Texte des décisions d'architecture (annexe F) | ADR du dépôt | le livre doit dire la décision et son effet, pas la recopier |
| Schémas de transport, topologies réseau (annexe D) | `COMMUNICATION.md`, `launcher/NETWORK.md` | redessinés à chaque version |
| Liste des chantiers ouverts (annexe L, conclusion § 4) | feuille de route et portes | périmée dès la porte suivante |

À l'inverse, ce qui appartient au livre et ne se trouve que là : la question directrice et sa décomposition, les sept principes et ce qu'ils interdisent, la généalogie des six lignées, le refus argumenté du modèle opaque, la méthode comme contrat moral, le récit des calibrations, la leçon du benchmark qui plafonne, l'état honnête des expériences, les limites assumées, la conclusion qui ne conclut pas.

Une remarque sur la frontière. Un chiffre peut entrer dans le livre s'il est **un fait du récit** : « au 17 octobre, sur 3 graines et 2 500 ticks, aucune mort » raconte une calibration. Le même chiffre comme **état du système** n'a rien à y faire : « les suites comptent 813 réussites » n'est pas une phrase de livre, c'est une ligne de statut.

---

## 4. Les défauts de l'édition actuelle

### 4.1 Le livre ne sait pas quel état il décrit

C'est le défaut le plus grave, parce qu'il touche la promesse centrale. Le même ouvrage annonce deux versions et deux dates :

- le sommaire : « État décrit dans cette édition révisée, **datée du 4 novembre 2026** : SYNE **0.17.0** (contrat d'observabilité 0.5.0) » ;
- l'avant-propos : « Cette édition est mise à jour au 4 novembre 2026 » puis « **SYNE 0.18.0** … Les suites du 15 novembre 2026 comptent **813 réussites** » ;
- l'ouverture SYNE : « au relevé du 4 novembre, les suites SYNE comptaient **708 réussites** » ;
- l'avant-propos encore : « **487 tests** sont verts au 15 novembre » pour PRISM V2, quand le statut transverse daté du même jour en compte **525**.

Quatre affirmations, trois versions, deux dates, et un compteur qui contredit sa propre source. Le lecteur ne peut pas savoir ce qu'il lit. Aucune correction de style ne répare cela : il faut une règle de datation, et une seule date par édition.

### 4.2 Les répétitions

Le livre répète trois fois ce qu'il est, et deux fois ce qu'il démontre.

- **Les cinq statuts** sont expliqués en entier dans les conventions (§ 1), l'avant-propos (§ 3), le chapitre 2b et le registre. Quatre fois, presque dans les mêmes termes.
- **Le récit d'origine** est raconté dans la note de l'auteur, puis dans l'avant-propos § 1 : mêmes idées, mêmes mots (« développeur et infographiste 3D », « science-fiction », « LitRPG », « construire, expérimenter, observer »).
- **La question directrice** est citée en entier trois fois, et reformulée une dizaine d'autres.
- **L'émergence faible** est définie aux chapitres 2, 2b et 3b, avec la même chaîne causale et parfois les mêmes formules.
- **Les formules** sont tabulées au chapitre 3b § 7 et dans l'annexe B, avec la même colonne « grandeur mesurée ».
- **La fin de chapitre** se répète à l'intérieur d'un même chapitre : un bloc « pourquoi ce chapitre importe », une clôture « ce que ce chapitre apporte », une clôture « ce qu'il ne permet pas de conclure ». Trois synthèses pour un chapitre de cent lignes.

La cause est mécanique, et elle est bonne : la charpente a été posée pour empêcher la plaidoirie. Le remède n'est pas de la supprimer, c'est de la doser : une clôture par chapitre, une seule, et le « pourquoi ce chapitre importe » réservé aux chapitres où il apprend quelque chose.

### 4.3 Les promesses non tenues

Le livre promet trois choses au chapitre 1 § 1.5. Deux sont tenues, la troisième ne l'est pas.

- **Exhaustivité descriptive** : « Rien d'important n'est laissé de côté, et ce qui manque est nommé comme manquant. » Or deux chapitres manquent (le monde en production, l'état réel des expériences), l'ingestion PRISM est décrite comme à faire quand elle est branchée, le viewer est décrit dans son principe et non dans son usage. Le livre nomme bien des manques, mais il ne nomme pas ceux-là.
- **Traçabilité des affirmations** : « chaque chiffre vient d'une source ». Faux pour une partie des chiffres cités : « deux cent huit tests », « treize travaux d'intégration », « soixante et une fiches », « sept moteurs » sont donnés sans date ni source vérifiable. Et le compteur PRISM de l'avant-propos contredit sa propre référence.
- **Honnêteté sur les limites** : tenue. C'est la force du livre, et il faut la protéger.

Une quatrième promesse, implicite, est tenue et vaut d'être dite : **la charpente homogène**. Tous les chapitres se lisent de la même façon. Le prix est la répétition (§ 4.2), le bénéfice est réel.

### 4.4 Les chiffres périmés

Un livre daté a le droit d'être ancien. Il n'a pas le droit d'être faux sur sa propre date.

| Affirmation | Fait au même titre | Écart |
| :-- | :-- | :-- |
| Avant-propos : PRISM V2, 487 tests au 15 novembre | 525/525 au 15 novembre (statut transverse) | compteur faux à sa propre date |
| Sommaire : SYNE 0.17.0 | 0.18.0 au 15 novembre, et l'avant-propos le dit | version contradictoire |
| Ouverture SYNE : 708 réussites au 4 novembre | 813 au 15 novembre, cité au chapitre 4 | deux relevés pour une édition |
| ECHOS ouverture : 419 tests au 15 novembre, puis 383 au 19 octobre | 419 au 15 novembre | deux chiffres dans un fichier |
| Annexe I : schéma SQLite 6 | 9 (statut, lot P10) | schéma périmé |
| Chapitre 4 : couverture « 91,30 % » et « 90,55 % / 87,41 % » | 91,14 % au 15 novembre | trois mesures non datées au même endroit |
| Annexe K : machine de référence « V0.1, figée le 8 octobre » | mesures V2 de novembre sur une autre machine | machine et chiffres périmés |

Le défaut de méthode est net : ces valeurs ont été recopiées dans le livre au lieu d'être citées à leur source. Une valeur recopiée périme le livre à chaque commit ; une valeur datée et située le périme aussi, mais honnêtement.

### 4.5 Le ton inégal

Le livre contient de très bons passages, et il change de voix sans prévenir.

- Le chapitre 2 ouvre par « Entrez dans n'importe quel village d'un grand jeu de rôle » et tient une prose d'essai sur cent vingt lignes. Le chapitre SYNE VI est une liste de fichiers et de flags. L'annexe I est un tableau de paramètres. Le lecteur passe de l'un à l'autre sans transition de registre.
- Le « je » de l'auteur porte les liminaires et la partie I, puis disparaît : les chapitres de composants parlent au « on » et au « livre » (« le livre insiste », « le livre ne cache pas »), comme si un tiers écrivait. La conclusion revient au « je » implicite. Cette alternance n'est pas un choix, c'est un résidu de rédaction à plusieurs moments.
- La voix devient parfois défensive : « ce n'est pas de la modestie de façade », « il faut le dire lentement », « une dernière remarque, qui vaut avertissement », « mérite une explication, car elle est inhabituelle ». Ces phrases justifient l'écriture au lieu de servir le propos. Elles signalent une gêne : celle d'écrire un livre sur un résultat qui n'existe pas encore.
- Les tics de style reviennent : « il faut être précis », « mérite d'être souligné », « ce point mérite », « on peut le dire ainsi ». Chacun est acceptable une fois ; leur accumulation donne un texte qui se commente lui-même.

### 4.6 Le mélange entre vision et mesure

C'est le défaut le plus difficile à voir, et celui qui coûte le plus au livre.

- Le chapitre 13 s'intitule « Ce que cette version permet d'observer, prudemment », puis titre une section « Les sociétés » et écrit : « des sociétés en formation et en dissolution ». Plus loin, le même chapitre rappelle que « société » est une interprétation. Le titre de la section contredit sa propre mise en garde.
- Le chapitre ECHOS VII décrit en trois cents lignes un indice de viabilité dynamique à sept composantes. La spécification n'est pas implémentée, et le livre le dit dans une note. Un livre qui décrit longuement un objet absent consacre son épaisseur à une intention.
- Le chapitre 12 raconte six campagnes. Ce sont des campagnes de mécanique (le monde tient, la comparaison est reproductible), et le chapitre le dit excellemment. Mais il est titré « Les campagnes comme enquêtes », et le lecteur attend des enquêtes sur les phénomènes. Le glissement est dans le titre, pas dans le texte.
- La conclusion répond à « peut-on construire un environnement … ? » par un bilan de composants et une liste de chantiers. La question posée était scientifique ; la réponse est architecturale.

La cause est unique : le livre a été écrit pendant que le système changeait d'architecture et de statut scientifique. Il porte les deux états, sans toujours marquer lequel parle. C'est précisément ce que la charte doit interdire.

---

## 5. Cinq décisions de fond pour l'édition 2

Ces décisions ne sont pas des préférences de style. Chacune ferme une porte ouverte.

1. **Une édition, une date, un état.** La date de l'édition figure en tête de chaque fichier et dans le sommaire. Aucun chiffre postérieur ne peut entrer dans le corps : il va au registre. C'est la seule manière d'éviter le défaut § 4.1.
2. **Un livre plus court et plus dense.** De 49 unités à environ 28 chapitres. Le volume ne doit pas baisser par économie, mais par suppression des doublons et déplacement des tableaux vers les annexes. Un chapitre de livre fait 2 500 à 5 000 mots ; aujourd'hui, la moyenne est de 2 370 mots, mais l'écart va de 561 (installateur) à 3 738 (ECHOS VII). Cette dispersion montre que le découpage n'a pas de règle : c'est un sommaire de documents, pas une architecture de livre.
3. **La V1 devient une histoire, la V2 devient le présent.** Pas de récit alterné, pas de « en V1… en V2… » à chaque section. Une partie historique assumée, puis un présent unique. Le lecteur doit savoir dans quel monde il lit.
4. **Un seul niveau de preuve.** Chaque affirmation porteuse de conséquence a une preuve nommée : un test, un contrat, une campagne, un rapport daté. Les autres affirmations sont des interprétations, et le mot le dit. Le livre applique déjà cette règle ; il l'applique irrégulièrement.
5. **Le livre dit qu'il n'a pas de résultat, et il en fait une force.** L'édition 2 paraît sans expérience scientifique exécutée. Ce n'est pas un aveu à cacher en fin d'ouvrage : c'est la phrase qui doit ouvrir le chapitre des résultats. « À la date de cette édition, l'expérience n'a pas été conduite » est une information, pas une défaite.

---

## 6. Cinq risques de l'édition 2

| Risque | Signe qui l'annonce | Garde-fou |
| :-- | :-- | :-- |
| Le livre se périme encore | des chiffres postérieurs à la date, ajoutés « en passant » | la règle de datation, et le registre comme seule sortie |
| La forme promet plus que le fond | un titre ambitieux sur un contenu prudent (« Les sociétés ») | un titre qui nomme ce qui est mesuré, pas ce qu'on espère |
| Le livre devient de la documentation reliée | des tableaux de paramètres, des endpoints, des procédures | la règle de tri du § 3, appliquée chapitre par chapitre |
| Le livre se justifie au lieu de raconter | « ce n'est pas de la modestie de façade », « il faut le dire lentement » | supprimer toute phrase qui parle de l'écriture |
| Le lecteur abandonne | 116 000 mots, 49 chapitres, 500 sections | 28 chapitres, un fil suivi (Charlie, les calibrations), des annexes où aller chercher |

---

## 7. Ce que cette analyse ne tranche pas

Trois choix appartiennent à Donovan, et la charte les met en évidence plutôt que de les décider seule :

1. **Le « je » ou le « nous »** : un livre signé d'une seule personne peut tenir le « je » d'un bout à l'autre, ou parler au « nous » de l'atelier. Les deux sont défendables ; le mélange actuel ne l'est pas.
2. **La place de l'échec dans le récit** : l'édition 2 paraît sans expérience scientifique exécutée. Faut-il l'annoncer dès l'avant-propos, ou le laisser venir au chapitre des résultats ? Les deux sont honnêtes ; l'effet de lecture diffère.
3. **Le sort des annexes** : garder douze annexes exhaustives, ou en garder neuf et renvoyer le reste au dépôt. C'est un choix d'édition, pas de style, et il change le poids du livre.

Ces trois questions sont reprises en fin de charte, avec les conséquences de chaque réponse.
