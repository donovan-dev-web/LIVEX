# Relecture éditoriale de l'édition 2 — rapport

**Date du rapport** : 12 décembre 2026.
**Objet** : la relecture éditoriale complète de la monographie LIVEX, édition 2, dans le worktree `D:\LIVEX-relecture`, branche `relecture/edition-2`, tirée de `monographie/charte`.
**Ce que j'ai lu** : les quatre liminaires, les vingt-huit chapitres, le chapitre 4b, les neuf annexes, la bibliographie, la charte et le plan. Rien du corps du livre n'a été modifié.
**Ce que j'ai contrôlé par script** : espaces avant `: ; ! ?`, espaces insécables, guillemets, marques du web, chemins de fichiers, pronoms de la voix, longueur des phrases, nombre de sections, taille des tableaux, encadrés, formes des nombres, occurrences des termes flottants.
**Comment les citations ont été vérifiées** : chaque passage cité dans ce rapport a été recherché caractère par caractère dans les fichiers de l'édition 2. Une citation absente du corpus est signalée par `[citation modifiée par la mise en forme]`, et elle est alors donnée entre guillemets simples.

## Comment lire ce rapport

Trois gravités, et une seule définition chacune.

- **Bloquant** : le lecteur ne comprend pas, ou le texte est faux. À corriger avant la mise en page.
- **Gênant** : il lit mal, il bute, il relit. À corriger dans la passe de correction.
- **Cosmétique** : il ne s'en aperçoit pas, mais la page imprimée le montre.

Chaque point donne la citation, le défaut, la gravité et une réécriture en une ou deux phrases. Les réécritures ne changent aucun chiffre et ne touchent jamais la question directrice.

**Trois avertissements de lecture.**

1. La question directrice n'est reformulée nulle part dans ce rapport. Quand je la cite, je la cite.
2. Aucun chiffre n'est ajouté ni corrigé. Quand deux valeurs s'opposent, je nomme l'opposition et je laisse la décision à l'auteur.
3. Les mots « arbitrage » et « pilotage » ne servent jamais à décrire la direction d'une entité. Le contrôle de ce point est donné au § T3.

---

## Les six points à traiter avant toute mise en page

Six défauts coûtent plus que tous les autres, et quatre sont systémiques.

1. **Le livre ne se tient pas seul entre deux couvertures.** Le corps porte des chemins de dépôt dans vingt-deux fichiers, alors que l'annexe I affirme le contraire. C'est la règle R86, et c'est la plus coûteuse pour un livre imprimé. (§ T1, § I.1.)
2. **Le contrat de couplage a deux versions selon les pages.** L'avant-propos dit 1.2.0 pour SYNE↔PRISM, l'annexe A dit 1.0.0 pour le couplage et 1.2.0 pour le protocole. (§ L1.)
3. **Le chapitre 4b n'est pas un chapitre et se présente comme un brouillon.** Titre « Chapitre 4b », bandeau « non figé », mille cent soixante-dix-sept mots. (§ 4b.1.)
4. **La question directrice est reformulée deux fois au chapitre 28, dont une fois entre guillemets.** C'est l'interdit absolu du propriétaire. (§ 28.1.)
5. **Chaque chapitre se termine par le même couple de sections, et vingt-trois chapitres ouvrent sur le même encadré non typé.** Le livre se lit alors comme un formulaire rempli, non comme un récit conduit. (§ T4.)
6. **Les chapitres 8 et 9 publient le même tableau, la même anecdote et le même paragraphe.** Le lecteur croit à un copier-coller, et il a raison. (§ 9.1.)

---

## Section d'ensemble : l'arc, l'ordre, le fil

Les points qui suivent, chapitre par chapitre, regardent un chapitre à la fois. Ils ne disent pas si le livre retient son lecteur. C'est la question de cette section, et elle se juge sur quatre choses : l'arc, l'ordre, le fil, et ce qui manque pour tenir. Elle se termine par trois recommandations ordonnées, et par un point que je ne tranche pas.

### S1. L'arc est tendu jusqu'au chapitre 11, plat du 12 au 22, retendu à partir de 23.

**Bloquant**, récit.

> une fois le dispositif construit, il peut donner une réponse décevante, et le dispositif ne permet pas de la maquiller

Au début, le lecteur cherche une réponse à une question qu'il ne peut pas trancher en discutant. À la fin, il sait trois choses : l'instrument existe, l'expérience n'a pas été conduite, et la question reste ouverte. Entre les deux, le trajet est tendu tant que le livre répond à des questions que le lecteur se pose. Il l'est au chapitre 1 (pourquoi construire un monde ?), au chapitre 2 (pourquoi les mondes scriptés échouent ?), aux chapitres 8 à 11 (comment une entité décide, comment un groupe se forme, comment un run se reprend).

Il cesse de l'être au chapitre 12. À partir de là, le livre répond aux questions du projet : comment transporter un message, comment versionner un contrat, comment sceller un paquet, comment installer un logiciel. Le lecteur n'a aucun enjeu dans ces questions, parce qu'il ne sait pas encore qu'il y aura des campagnes à archiver. Les campagnes n'arrivent qu'au chapitre 24.

Le bloc concerné va du chapitre 12 au chapitre 22 : onze chapitres, près de 28 400 mots, plus d'un tiers du livre. C'est là que le lecteur pose le livre, et le lieu précis est le chapitre 19, à la troisième page du format de paquet.

La preuve que le sujet n'est pas la longueur : dans ce bloc, les chapitres qui se lisent le mieux sont ceux qui portent une histoire ou un conflit. Le chapitre 21, le retrait d'Unreal, se lit d'un trait, parce qu'il raconte une décision et ses conséquences. Le chapitre 14 tient par son interdit, le chapitre 16 par sa règle. Les chapitres 19 et 20, qui décrivent un format et un parcours, ne tiennent par rien.

L'arc n'est donc pas plat : il est interrompu. Le livre raconte une enquête, puis il fait visiter les locaux, puis il reprend l'enquête. Le lecteur qui saute les chapitres 12 et 18 à 22 ne perd aucun fait nécessaire à la suite ; c'est la définition d'un bloc qui n'appartient pas au trajet, quel que soit son intérêt propre.

### S2. L'ordre est celui de l'architecture, pas celui de la lecture.

**Bloquant**, structure.

Le plan donne la preuve lui-même. Sa section 5 ordonne la production par dépendance des faits, et elle commence par le chapitre 13, puis par 6, 7, 12 et 22. L'ordre imprimé est 6, 7, 12, 13, 22. Ce n'est pas l'ordre de production, et ce n'est pas non plus l'ordre des questions : c'est l'ordre de la carte des composants, décider, simuler, mesurer, montrer, archiver.

Quatre mouvements, du plus sûr au plus discutable.

1. **Le chapitre 21 arrive trop tard.** Le chapitre 1 annonce que la V1 est une histoire et que la V2 est le présent. Le lecteur se demande donc, pendant seize chapitres, pourquoi la première génération a disparu. Le chapitre 21 répond, et il répond bien. Sa place est après le chapitre 6, qui pose les quatre responsabilités, ou en tête du chapitre 13, qui décrit le monde qui l'a remplacée.
2. **La paire 12 et 13 est inversée.** Le chapitre 12 décrit ce que le monde publie, sous quel contrat et à quelle version. Le monde lui-même est décrit au chapitre 13. Le lecteur reçoit la forme d'un message avant de savoir ce qu'est le monde qui l'émet, et il doit tenir en mémoire une liste de champs sans objet. Inverser les deux ne coûte qu'un renvoi.
3. **Le chapitre 4b n'a pas de place.** Il double le chapitre 6 sur les quatre responsabilités, et il arrive avant que le monde existe. Sa matière appartient au chapitre 6.
4. **Le chapitre 5 arrive tôt, et c'est défendable.** La méthode précède les mécanismes, ce qui est un choix classique et cohérent avec la charte. Le prix est que le chapitre 23 la répète. Garder 5 et alléger 23 est préférable à l'inverse, parce que le lecteur a besoin de la règle avant de lire les faits qu'elle gouverne.

### S3. Le fil conducteur n'existe pas.

**Bloquant**, récit.

> Charlie disparaît entre 8 et 9

C'est le risque nommé par le plan, dans son tableau de la section 7, et il s'est réalisé. Charlie apparaît huit fois, dans un seul fichier, le chapitre 8. Il ne revient ni au chapitre 10, ni ailleurs. Le second fil possible, un run de référence, n'existe pas davantage : aucune graine chiffrée n'est citée dans tout le livre. Le lecteur n'a donc aucun objet à suivre d'un chapitre à l'autre. Chaque chapitre fabrique son exemple et le referme.

Ce qui pourrait servir de fil est déjà écrit : Charlie, et le profil de référence. Quatre apparitions suffiraient, et elles sont toutes possibles sans ajouter un fait ni un chiffre.

- Le chapitre 8 ouvre sur Charlie et son calcul de décision : c'est déjà le cas.
- Le chapitre 10 le retrouve au moment où un groupe se forme et se dissout : le mécanisme du chapitre s'incarne alors dans un cas que le lecteur connaît.
- Le chapitre 17 le retrouve dans la trace, comme entité dont la décision est comptée : il montre ce que l'indice ne dit pas de lui.
- Le chapitre 26 le retrouve dans ce que l'instrument permet de voir : il montre la différence entre suivre une entité et mesurer une population.

Une contrainte à respecter : le livre ne publie aucune série, donc le fil doit rester qualitatif et ne jamais porter un chiffre. Un même agent repris quatre fois vaut mieux qu'un exemple neuf par chapitre, parce qu'il permet au lecteur de comparer ce qu'il a compris d'un chapitre à l'autre.

Le fil casse à trois endroits : au chapitre 9, où Charlie disparaît et où le chapitre parle de traits ; aux chapitres 12 à 22, où le vocabulaire devient celui des composants ; aux chapitres 27 et 28, où il n'y a plus aucun personnage.

### S4. La tension sur le résultat est désamorcée trop tôt.

**Gênant**, récit.

> Je ne promets aucun résultat.

La charte veut que le constat d'absence arrive au chapitre 25, et que rien ne le laisse deviner avant. L'avant-propos fait mieux que ne rien laisser deviner : il le dit. La phrase ferme la question avant qu'elle soit ouverte, et elle range le livre dans la catégorie des bilans honnêtes, où le lecteur n'attend plus de surprise. La tension posée au chapitre 1, celle d'un dispositif qui peut décevoir, ne revient qu'au chapitre 24, et elle revient sous forme de constat.

Ce n'est pas une contradiction avec la charte, c'est son effet pervers. Annoncer l'absence tôt protège de la fausse promesse et coûte le suspense, alors que la décision du propriétaire voulait garder les deux.

*Réécriture* : garder la phrase, et ajouter dans la même page ce qui la rend supportable : « Ce que je promets, c'est que le lecteur saura, à la fin, ce qui a été mesuré et ce qui ne l'a pas été. » La question reste ouverte, et le lecteur a une raison de tourner les pages.

### S5. Ce que le livre réexplique, et ce qu'il suppose connu.

**Gênant**, récit.

Huit objets reviennent plus souvent que leur fonction ne l'exige.

| Objet répété | Où | Où il devrait vivre |
| :-- | :-- | :-- |
| les quatre responsabilités | avant-propos, chapitres 1, 6, 28, annexe D | chapitre 6 |
| le déterminisme et ses quatre piliers | chapitres 5, 11, 23, 24, 28 | chapitre 23 |
| le refus du modèle opaque | chapitres 1, 2, 4, 27 | chapitre 2 |
| les leçons de méthode | chapitres 24 et 28 | chapitre 24 |
| les deux périodes, V1 et V2 | avant-propos et chapitre 1 | avant-propos |
| le village scripté | chapitres 1 et 2 | chapitre 2 |
| les six besoins | chapitres 8 et 9 | chapitre 8 |
| les phrases désagréables | avant-propos et chapitre 5 | chapitre 5 |

À l'inverse, six choses sont supposées connues sans avoir été expliquées : « porte », employé au chapitre 25 et jamais défini ; « empreinte dorée », employé au chapitre 7 puis au chapitre 23 ; « surcouche », employé au chapitre 19 puis partout ; « P10 » et « P11 », employés au chapitre 6 ; « ACL », employé une seule fois au chapitre 6 ; « fixtures », employé quatorze fois au chapitre 25. Le glossaire ne contient aucun de ces six termes.

### S6. Ce qui manque pour tenir un lecteur.

**Gênant**, récit.

Trois manques, et un seul est un manque de matière.

1. **L'enjeu n'est jamais posé.** Le livre ne dit nulle part ce que changerait une réponse négative. La phrase qui le dit le mieux est à la dernière page : « Si rien n'apparaît, ce sera un résultat, non un silence. » C'est la meilleure idée du livre, et elle arrive trop tard pour porter le lecteur.
2. **Une question est posée trop tard.** Pourquoi la V1 a-t-elle disparu ? Le lecteur se la pose dès le chapitre 1, et il obtient la réponse au chapitre 21.
3. **Deux chapitres n'ajoutent rien au trajet.** Le chapitre 4b double le chapitre 6, et la section 9.6 double le chapitre 8. Les retirer raccourcit le livre de près de 1 800 mots sans perte de fait.

### S7. Aucune page de partie, et quatre liminaires au même numéro.

**Gênant**, structure.

Le livre est en quatre parties, et aucun fichier ne porte un titre de partie. Les parties n'existent que dans le schéma de l'avant-propos et dans le plan. La règle R83 demande pourtant une table des matières à deux niveaux, parties et chapitres : elle ne peut pas être composée sans pages de partie. Le lecteur, lui, passe du chapitre 12 au chapitre 13 sans savoir qu'il change de partie, alors que c'est précisément là que son intérêt baisse.

Les quatre liminaires portent tous le numéro 00, dans l'ordre alphabétique du système de fichiers : avant-propos, conventions, journal, note de l'auteur. Le plan, lui, donne un autre ordre : note de l'auteur, avant-propos, conventions, journal. Aucun des deux n'est déclaré dans le livre. Le lecteur peut donc rencontrer les conventions avant la note qui porte la question, et le journal avant l'avant-propos.

*Réécriture* : quatre pages de partie de trois lignes, et une numérotation des liminaires qui fixe leur ordre une fois pour toutes.

### Le point que je ne tranche pas : les deux reformulations de la question directrice

Ce point est déjà compté au § 28.1. Je le reprends ici parce qu'il demande une décision, et parce que la décision n'est pas la mienne. La question directrice est citée trois fois mot pour mot : note de l'auteur, chapitre 1, chapitre 28. Elle est reformulée deux fois, au chapitre 28, et l'une des deux reformulations est entre guillemets.

**Reformulation A**, dans l'ouverture du chapitre 28, entre guillemets :

> peut-on construire un environnement où des comportements non programmés apparaissent, et le démontrer honnêtement ?

Ce qu'elle change au sens. Elle retire « au sein duquel des entités autonomes peuvent produire » : la condition d'autonomie, qui est l'objet des chapitres 3 et 8, disparaît. Elle retire « structures ». Elle ajoute « et le démontrer honnêtement », qui est une obligation faite à l'auteur et que la question d'origine ne contient pas. Et elle transforme l'objet de la question, des lois fondamentales, en résultat, des comportements qui apparaissent. La question devient une question sur la démonstration, non sur le monde.

**Reformulation B**, section 28.7, sans guillemets, comme si c'était la question :

> Un environnement virtuel régi par des lois fondamentales peut-il abriter des entités autonomes qui produisent des comportements et des structures non programmés ?

Ce qu'elle change au sens. « Peut-on construire » devient « peut-il abriter » : l'acte de construction, qui est tout le projet, sort de la question. « Au sein duquel des entités autonomes peuvent produire » devient « qui produisent » : la possibilité devient un fait accompli, au présent, sans modal. Et surtout, « qui n'ont pas été explicitement programmés » devient « non programmés ». Le mot « explicitement » porte toute la nuance du projet : une règle n'écrit pas le comportement, mais le comportement reste produit par des règles. Sans lui, la question demande des comportements que rien n'a programmés, ce qui est plus fort, et faux au regard de la définition donnée au chapitre 3 puis reprise au chapitre 28.

Mon avis, sans réécriture : les deux reformulations reviennent à la forme citée, et A est la plus coûteuse des deux, parce qu'elle met une version de l'auteur entre guillemets. Si le propriétaire veut garder une paraphrase, elle doit sortir des guillemets et se présenter comme une reformulation assumée.

### Trois recommandations, dans cet ordre

**1. Réordonner, avant toute autre correction.** Remonter le chapitre 21 après le chapitre 6, inverser les chapitres 12 et 13, fusionner 4b dans 6, et ajouter quatre pages de partie. C'est la recommandation qui change le plus de choses pour le moins de mots écrits : elle déplace des blocs existants et n'ajoute que quatre titres. Elle vient en premier parce que les autres corrections se jugent ensuite sur un livre qui se lit dans le bon ordre.

**2. Nouer le fil.** Faire de Charlie et du profil de référence le cas suivi du livre : quatre apparitions, aux chapitres 8, 10, 17 et 26, sans un chiffre. Supprimer la redite de 9.6 et le chapitre 4b, qui cassent le fil en changeant de sujet. Cette recommandation vient en second parce qu'elle ne demande aucun fait nouveau : tout le matériau existe déjà.

**3. Remonter l'enjeu d'une page.** Déplacer au chapitre 1, ou au chapitre 2, l'idée que l'absence de résultat serait elle-même un résultat, et laisser le chapitre 28 la rappeler au lieu de la révéler. Cette recommandation vient en dernier parce qu'elle dépend des deux autres : un enjeu posé trop tôt ne tient que si l'ordre et le fil donnent au lecteur de quoi attendre.

---

## Liminaires

### Avant-propos

**L1. Le contrat de couplage est daté de deux versions différentes.** — **Bloquant**, terminologie et fait.

> Le **contrat SYNE↔PRISM** est en 1.2.0 sur le fil et dans son document (source : `docs/prism/CONTRAT-VERSIONS.md`, 12 décembre 2026).

L'annexe A sépare deux contrats et deux numéros : le couplage SYNE↔PRISM en `1.0.0`, le protocole PRISM sur le fil en `1.2.0`. L'annexe A prévient même qu'une phrase qui dirait « le contrat » sans préciser lequel serait ambiguë. L'avant-propos fait exactement cette phrase ambiguë, et le chapitre 5 la répète dans son tableau des versions.
*Réécriture* : « Le protocole PRISM sur le fil est en 1.2.0 ; le contrat de couplage SYNE↔PRISM, distinct, est en 1.0.0 (annexe A). »

**L2. Le registre est proposé comme destination d'une correction, dans un livre imprimé.** — **Gênant**, papier.

> Les corrections utiles vont au registre de l'édition, `REGISTRE-EDITION-2.md`, et s'appliquent en une passe.

Le lecteur de papier ne peut pas ouvrir ce fichier. La règle R86 interdit de faire dépendre la lecture d'un document non imprimé ; ici la phrase ne bloque pas la compréhension, mais elle adresse au lecteur une instruction inexécutable, en tête du livre.
*Réécriture* : « Les corrections utiles sont consignées, et s'appliquent en une passe à l'édition suivante. »

**L3. La section 6 est un état du dépôt, pas un fait du récit.** — **Gênant**, frontière livre/documentation.

> **SYNE 0.19.0** porte la cognition, avec le contrat d'observabilité 0.9.0 (sources : `syne/component.json` et `syne/Simulation.Core/Observability/ObservabilityContract.cs`, lus le 12 décembre 2026).

Six puces de versions, chacune avec un chemin et une date de lecture : c'est un tableau de bord de composants, exactement ce que la charte R04 et R34 écartent du corps. Le lecteur de livre n'a besoin que d'une chose : la V2 est le présent, la V1 une histoire datée.
*Réécriture* : garder une phrase sur les deux périodes, et renvoyer les numéros à l'annexe I ; le détail des versions appartient au journal des éditions.

**L4. Le livre s'appelle « ce texte » et jamais « ce livre ».** — **Gênant**, terminologie.

> Ce texte n'est ni une plaidoirie, ni une publicité, ni un rapport technique.

L'avant-propos emploie « ce texte » cinq fois, la note de l'auteur parle de « ces pages », le chapitre 27 de « ce texte », et la charte de « livre ». Un objet, quatre noms. Le titre de la couverture annonce « monographie ».
*Réécriture* : choisir un mot, l'employer partout ; je propose « ce livre » au corps et « cette monographie » seulement en métadonnées.

### Note de l'auteur

**L5. La dernière ligne change de registre.** — **Cosmétique**, ton et voix.

> **Bienvenue dans LIVEX.**

C'est la seule adresse au lecteur de ce genre dans le livre, et elle arrive après une page tenue au « je ». Elle fait carte de visite là où le reste fait récit.
*Réécriture* : supprimer la ligne, ou la remplacer par une phrase qui appartient au propos : « Ce livre raconte comment cette question est devenue un dispositif. »

### Conventions de lecture

**L6. Une convention déclarée fixe ne tient pas plus loin que le chapitre 11.** — **Gênant**, cohérence.

> **Tick** : l'unité de temps discrète de la simulation. Un tick vaut une minute simulée (source : `docs/LIRE-UNE-MESURE.md`, § 3bis).

Les conventions annoncent des règles « fixes d'un bout à l'autre ». Le chapitre 11 oppose ensuite deux calendriers, et l'annexe E tranche : deux calendriers, jamais convertis. La définition donnée ici comme unique est donc celle d'un seul calendrier, sans le dire.
*Réécriture* : « Un tick est l'unité de temps discrète ; sa durée simulée dépend du calendrier employé, et le chapitre 11 distingue les deux. »

### Journal des éditions

**L7. Le journal est le seul liminaire sans voix, et c'est normal.** — **Cosmétique**, récit. Le tableau à deux lignes fait son travail. Rien à signaler, sinon que la première ligne de la colonne « Version décrite » mêle une release et un texte (« LIVEX 1.0.0 (release fondée sur SYNE 0.17.0 ; texte écrit sur SYNE 0.18.0) »), ce qui demande au lecteur de savoir ce qu'est une release.
*Réécriture* : « LIVEX 1.0.0, SYNE 0.17.0 livré, texte écrit sur SYNE 0.18.0 ».

---

## Chapitre 1. La question qui exige un monde

**1.1. Le chapitre 2 raconte deux fois la même chose que la section 1.2.** — **Gênant**, récit.

> Un groupe qui se forme là où le script l'a prévu ne prouve rien.

La section 1.2 ouvre sur le village scripté, puis le chapitre 2 ouvre sur le même village, avec la même phrase sur le groupe qui se forme à l'endroit prévu. Le lecteur qui enchaîne les deux chapitres relit le même argument à vingt pages d'intervalle, avec des mots presque identiques.
*Réécriture* : garder l'anecdote du village au chapitre 2, et faire de 1.2 une annonce d'une phrase : « Le chapitre 2 montre, limite par limite, pourquoi un monde scripté ne peut pas répondre. »

**1.2. Deux paragraphes identiques à l'avant-propos.** — **Gênant**, répétition.

> Deux périodes cohabitent donc dans ce texte, et il faut le dire d'emblée.

L'avant-propos § 6 et le chapitre 1 § 1.5 donnent le même paragraphe, mot pour mot, sur la V1 histoire et la V2 présent. Le second n'ajoute qu'une phrase.
*Réécriture* : supprimer le paragraphe du chapitre 1 et renvoyer : « Les deux périodes du livre sont posées dans l'avant-propos ; ici, je ne retiens que ce que la bascule change pour la question. »

**1.3. Le schéma porte un libellé accentué.** — **Cosmétique**, papier (R60).

> M["Un monde, des lois, aucun scénario"]

La règle R60 veut des libellés de nœuds en ASCII, les accents vivant dans la légende. Un seul nœud du livre porte un accent, et c'est celui-ci, dans le premier schéma que le lecteur rencontre.
*Réécriture* : `M["Un monde, des lois, aucun scenario"]`, avec « scénario » accentué dans la légende.

**1.4. La clôture est double, et elle est numérotée.** — **Gênant**, récit (voir § T4). Les sections 1.7 et 1.8 forment deux sections de titre, avec quatre puces, là où la charte R54 demande une clôture en deux paragraphes. Ce défaut est identique dans les vingt-huit chapitres ; je ne le répète pas ailleurs, sauf quand le contenu de la clôture est faux.

---

## Chapitre 2. Pourquoi les mondes scriptés ne peuvent pas répondre

**2.1. L'auteur commente son écriture.** — **Gênant**, ton et voix (R13).

> Une conséquence suit, et elle est inconfortable pour l'écriture d'un livre comme celui-ci : une croyance fausse n'est pas une erreur du système, c'est un état normal du système.

La phrase parle du livre au moment où elle devrait parler du système. Le fait est fort : une croyance fausse est un état normal. Il n'a pas besoin qu'on annonce sa difficulté d'écriture.
*Réécriture* : « Une conséquence suit, et elle surprend : une croyance fausse n'est pas une erreur du système, c'est un état normal du système. »

**2.2. Le lecteur est pris à partie deux fois, hors du contrat de lecture.** — **Gênant**, ton et voix (R23).

> Entrez dans n'importe quel village d'un grand jeu de rôle.

L'impératif d'ouverture et « Fermez l'écran, le village cesse d'exister » adressent au lecteur un geste, alors que la charte réserve l'adresse directe à deux moments du contrat de lecture. Le « je » du livre cède ici la place à un présentateur.
*Réécriture* : « J'entre dans n'importe quel village d'un grand jeu de rôle, et j'y vois la même chose. »

**2.3. Un nombre échappe à la règle des nombres.** — **Cosmétique**, faute (R40).

> Aucune règle du type « au tick 1000, créer un événement »

C'est la seule occurrence de nombre à quatre chiffres sans espace insécable dans tout le livre. La même règle est citée au chapitre 3 sous la forme « au tick mille ».
*Réécriture* : « au tick 1 000 », ou « au tick mille » comme au chapitre 3, mais pas les deux.

**2.4. Une source de dépôt termine la liste des limites.** — **Gênant**, papier (R81).

> Il ne garantit pas que les sept principes tiennent à l'échelle : plusieurs supposent une population et des durées encore modestes, et la performance du tick de l'hôte n'est pas tenue à cent agents à la date de cette édition (source : `docs/governance/LIVEX-CURRENT-STATUS.md`, § G1).

La limite est réelle et bien dite. La parenthèse, elle, renvoie à un fichier et à une section interne chiffrée, que le lecteur de papier ne peut ni ouvrir ni comprendre.
*Réécriture* : « ... n'est pas tenue à cent agents à la date de cette édition (annexe I). »

---

## Chapitre 3. Décomposer la question, terme à terme

**3.1. Le chapitre renvoie au chapitre 5 au passé, et le chapitre 5 ne dit pas cela.** — **Bloquant**, récit.

> Les deux défauts sont différents, et le chapitre 5 a montré qu'ils ne se corrigent pas de la même manière.

Le chapitre 5 vient après, et il ne traite pas de la correction d'une chaîne causale incomplète contre un événement trivial : il traite de ce qu'un test prouve et de la lecture d'une mesure. Le lecteur reçoit un renvoi vers un texte qu'il n'a pas lu, au passé, et qui ne contient pas l'argument annoncé.
*Réécriture* : « Les deux défauts sont différents, et le chapitre 5 montre qu'ils ne se corrigent pas de la même manière », après avoir vérifié que le chapitre 5 le montre, ou supprimer le renvoi.

**3.2. Le chapitre annonce sa propre règle d'écriture.** — **Gênant**, ton et voix (R13).

> Une règle d'écriture s'applique ici. Les valeurs citées sont les valeurs par défaut du code à la version décrite.

La règle est utile ; sa mise en scène ne l'est pas. Elle installe le procédé qui reviendra dans chaque chapitre technique : annoncer qu'on va être rigoureux, puis l'être.
*Réécriture* : « Les valeurs citées ici sont les valeurs par défaut du code à la version décrite, et une valeur non vérifiée reste sans chiffre. »

**3.3. Le terme réservé « score composite » sert ici dans un sens générique.** — **Gênant**, terminologie.

> Un score composite, un visuel ou une scène isolée restent des illustrations, jamais des preuves.

L'annexe C définit l'« indice d'émergence » comme un indicateur composite nommé, et l'annexe H demande de remplacer « score composite » par « indice d'émergence ». Ici, « un score composite » désigne n'importe quel agrégat, pas l'objet du chapitre 17. Le mot devient flottant avant même que l'objet soit présenté.
*Réécriture* : « Un indicateur agrégé, un visuel ou une scène isolée restent des illustrations, jamais des preuves. »

**3.4. Une colonne de tableau renvoie à un chemin.** — **Gênant**, papier (R81).

> | Environnement virtuel | configuration du monde et tests du contenu | chapitre 7, et `docs/prism/CONTENT_SPEC.md` |

La colonne « Où elle se lit » est une bonne idée : elle transforme une promesse en engagement. Elle perd sa valeur sur papier dès qu'elle contient un chemin, et elle contredit sa propre promesse, qui est de dire où lire dans le livre.
*Réécriture* : « chapitre 7 », et la ligne correspondante de l'annexe I porte le chemin.

**3.5. La question directrice est reprise en tête, en minuscule et sous une étiquette.** — **Cosmétique**, faute de citation.

> **Question : peut-on construire un environnement virtuel régi par des lois fondamentales, au sein duquel des entités autonomes peuvent produire des comportements et des structures qui n'ont pas été explicitement programmés ?**

Les mots sont intacts, et je ne les touche pas. Mais la forme citée perd sa capitale initiale et reçoit une étiquette « Question : ». Une citation de l'auteur se reconnaît à sa forme ; deux formes pour la même citation affaiblissent la règle qui la protège.
*Réécriture* : « **Question directrice.** Peut-on construire... », sans rien changer au reste.

---

## Chapitre 4. Six lignées, six dettes

**4.1. Le chapitre se défend d'être un catalogue et en est un.** — **Gênant**, récit.

> Ma question n'est pas née seule. Elle s'inscrit dans six lignées que je raconte ici non comme un catalogue, mais comme les six réponses partielles dont LIVEX tente la synthèse.

Les six sections suivent le même moule : un paragraphe d'histoire de la discipline, puis « **Ce dont LIVEX hérite** », « **Ce que LIVEX y ajoute** », « **La dette** ». Six fois. Le contenu est bon, le rythme est celui d'une fiche produit, et la phrase d'ouverture promet le contraire.
*Réécriture* : varier la charpente d'une lignée sur deux, ou remplacer l'annonce par ce que le chapitre fait vraiment : « Six traditions ont laissé une dette, et je les prends dans l'ordre où le projet les a rencontrées. »

**4.2. Une référence citée dans le corps manque à la bibliographie.** — **Gênant**, faute (R74).

> les fourmis artificielles et l'optimisation par colonies de fourmis de Dorigo (1992)

La bibliographie ne contient que Bonabeau, Dorigo et Theraulaz (1999). « Dorigo (1992) » est une référence orpheline, et la règle R74 interdit exactement cela.
*Réécriture* : « l'optimisation par colonies de fourmis, que Dorigo a formalisée en 1992 et que Bonabeau, Dorigo et Theraulaz ont synthétisée en 1999 », avec l'entrée 1999 seule en bibliographie.

**4.3. Le mot « communaliste » n'existe pas pour un partage de stock.** — **Gênant**, faute de vocabulaire (voir § 7.1).

---

## Chapitre 4b. Le projet : pour construire ainsi, vision et architecture

**4b.1. Le fichier est un brouillon, et il le dit, dans un livre daté.** — **Bloquant**, structure.

> **Brouillon de l'édition 2 — non figé.** Ce texte prépare la prochaine édition ; il n'est pas publié et ne remplace pas le chapitre de l'édition datée.

Le titre est « Chapitre 4b », ce que la charte R42 interdit explicitement : « Pas de suffixe alphabétique. Les chapitres 2b, 3b, 4b, 9b de l'édition 1 deviennent des chapitres numérotés. » Le bandeau annonce un texte non publié, en tête d'un livre arrêté au 12 décembre 2026. Imprimé tel quel, le livre s'ouvre sur l'aveu qu'un de ses chapitres n'en est pas un.
*Réécriture* : intégrer la matière au chapitre 6, qui traite les quatre responsabilités, et supprimer le fichier ; à défaut, renuméroter et retirer le bandeau.

**4b.2. Le chapitre fait moins de la moitié du plancher.** — **Gênant**, récit (R49).

> Pourquoi quatre composants plutôt qu'un seul programme ? Pourquoi séparer décider, mesurer, montrer et archiver ?

Mille cent soixante-dix-sept mots, contre un plancher de deux mille cinq cents. Le texte est une page d'architecture, et il double le chapitre 6 sur son sujet : les quatre responsabilités et les tricheries qu'elles ferment.
*Réécriture* : fusionner avec le chapitre 6, qui est déjà écrit sur le même argument.

---

## Chapitre 5. La méthode : ne croire que ce qui se rejoue

**5.1. Le livre se compare à une brochure.** — **Gênant**, ton et voix (R11).

> C'est le prix de la crédibilité, et c'est aussi ce qui distingue ce texte d'une brochure.

La phrase vante le livre au lieu de décrire la méthode. La charte interdit les superlatifs sur son propre travail, et « ce qui distingue ce texte d'une brochure » en est un, appliqué au texte.
*Réécriture* : « C'est le prix de la crédibilité : chaque affirmation doit pouvoir être défendue. »

**5.2. Le tableau des versions du contrat contredit l'annexe A.** — **Bloquant**, fait (voir § L1).

> | `1.2.0` | la 1.1.0 plus l'élément `lastToolUse` de `self` | oui, sur le fil et dans le document |

La ligne est juste pour le protocole PRISM sur le fil, et fausse pour le contrat de couplage, que l'annexe A date en `1.0.0`. Le tableau s'intitule pourtant « le contrat SYNE↔PRISM ».
*Réécriture* : intituler la colonne « Protocole PRISM sur le fil », et donner le couplage à part.

**5.3. Dix sections pour un chapitre.** — **Gênant**, récit (R50, voir § T4).

---

## Chapitre 6. Quatre responsabilités, quatre interdits

**6.1. Un mot qui n'existe pas porte l'argument central.** — **Bloquant**, faute.

> C'est ce qui interdit les scripts de scénario, et donc ce qui rend la question instruisible.

« Instruisible » n'est pas un mot français ; il apparaît trois fois, aux chapitres 3 et 6. Il tombe ici sur la phrase qui énonce l'interdit fondateur du chapitre.
*Réécriture* : « C'est ce qui interdit les scripts de scénario, et donc ce qui rend la question instruisable. »

**6.2. Des codes de porte internes servent de repères de date.** — **Gênant**, formulation.

> Depuis la P11, le viewer porte le plan de contrôle de la session

« P10 », « P11 » sont des portes de projet. Le lecteur de livre ne sait pas ce qu'est une porte, et la charte ne définit nulle part ce mot, qui revient aux chapitres 25 et 27.
*Réécriture* : « Depuis le 15 novembre 2026, le viewer porte le plan de contrôle de la session », et la porte reste à l'annexe E.

**6.3. La transition de partie arrive avant les limites du chapitre.** — **Gênant**, récit.

> La partie II ouvre le monde. Le chapitre 7 commence par la terre et son métabolisme

Le lecteur lit « on passe à la suite », puis reçoit encore des puces de limites. L'ordre devient apport, passage, limite, alors que la charte R54 veut apport puis limite, et que le passage appartient à la dernière ligne.
*Réécriture* : déplacer ce paragraphe après la dernière puce de limites.

---

## Chapitre 7. Le monde et son métabolisme

**7.1. « Communaliste » décrit une doctrine, pas une comptabilité.** — **Gênant**, terminologie.

> Le modèle était communaliste par construction : ce que l'un consommait, l'autre ne le consommait pas.

Le mot fait entendre un choix politique là où le texte décrit un stock partagé. Le glossaire appelle cela une réserve partagée.
*Réécriture* : « Le modèle était commun par construction : ce que l'un consommait, l'autre ne le consommait pas. »

**7.2. La même phrase est écrite deux fois dans la même section.** — **Gênant**, formulation.

> C'est ce qui autorise une empreinte dorée, et c'est aussi ce qui rend l'explication possible : un agent réagit à l'état du tick précédent, jamais à un état modifié en cours de route par un voisin.

Quatre paragraphes plus loin, la même proposition revient sous la forme « Une entité qui réagit à ce qu'elle perçoit réagit à l'état du tick précédent, jamais à un état modifié en cours de route par un voisin ». Le lecteur cherche la nuance, et il n'y en a pas.
*Réécriture* : garder la première occurrence et remplacer la seconde par sa conséquence, qui n'est pas dite : ce que cela interdit dans l'ordre des écritures.

**7.3. « Empreinte dorée » n'est défini nulle part.** — **Gênant**, formulation.

> C'est ce qui autorise une empreinte dorée

Le terme vient de l'anglais *golden hash*, et il n'apparaît ni au glossaire ni à l'annexe B. Il revient au chapitre 23 comme un acquis.
*Réécriture* : « une empreinte de référence, épinglée dans les tests », et employer la même expression partout.

---

## Chapitre 8. La décision d'un agent, de la perception à l'action

**8.1. « Hystérésis » est féminin, et la faute est en gras.** — **Gênant**, faute.

> Un **hystérésis** empêche le vacillement

La faute tombe au moment où le texte nomme un garde-fou, dans un paragraphe mis en valeur.
*Réécriture* : « Une **hystérésis** empêche le vacillement ».

**8.2. La première phrase du chapitre abandonne le « je ».** — **Gênant**, ton et voix (R18, R20).

> Prenons un agent, Charlie.

C'est la phrase qui installe le porteur du chapitre, et elle est au pluriel, dans un livre qui n'a aucun « nous » par ailleurs. Le « je » revient trois lignes plus loin.
*Réécriture* : « Je prends un agent, Charlie. »

**8.3. Le chapitre 9 refait ce chapitre.** — **Bloquant**, récit (voir § 9.1).

---

## Chapitre 9. Ce qui fait qu'un agent n'est pas un autre

**9.1. Une section entière est publiée deux fois, à l'identique.** — **Bloquant**, récit.

> L'histoire de la calibration du besoin social mérite d'être racontée, parce qu'elle illustre une erreur de méthode que je veux éviter dans tout le texte.

La section 9.6 et la section 8.x portent le même titre, « Les six besoins, et le piège de l'exutoire manquant », publient le même tableau de six besoins et racontent la même calibration, presque mot pour mot. Le paragraphe sur deux agents placés dans une situation identique est lui aussi répété.
*Réécriture* : garder le tableau et l'anecdote au chapitre 8, et ouvrir 9.6 par « Les six besoins et leur calibration sont au chapitre 8 ; je ne retiens ici que ce que l'héritage en fait. »

**9.2. Le livre devient un mode d'emploi du code, avec numéros de ligne.** — **Gênant**, papier (R81).

> (`syne/Simulation.Core/Configuration/AgentSettings.cs`, ligne 19)

Un chemin et un numéro de ligne, dans un livre imprimé, sont faux à la première modification du fichier, et inutilisables pour un lecteur qui n'a pas le dépôt. Le procédé revient plusieurs fois dans le chapitre.
*Réécriture* : « le pessimisme n'existe qu'à titre de valeur par défaut dans la configuration des agents », le fichier allant à l'annexe I.

**9.3. Deux paragraphes démontrent la même borne.** — **Gênant**, formulation.

> La borne basse empêche un trait de devenir un multiplicateur négatif, qui inverserait le sens d'une action ; la borne haute limite le levier d'un seul trait, ce qui évite qu'une entité extrême écrase la population.

L'argument des deux bornes est donné, puis redonné deux paragraphes plus loin. Le second passage n'ajoute rien, et il donne au chapitre l'air de tourner.
*Réécriture* : garder le premier passage, et employer le second à ce qui manque : le rôle de la valeur neutre.

---

## Chapitre 10. Groupes, confiance et communication

**10.1. Un anglicisme non défini porte un titre de section.** — **Gênant**, terminologie.

> ## 10.4 Le cycle de vie et le churn

« Churn » n'est ni français ni défini, et il est dans le titre : le lecteur non spécialiste saute la section. Le mot revient trois fois dans le corps.
*Réécriture* : « Le cycle de vie et le renouvellement des groupes », et « Ce renouvellement est mesuré, pas provoqué. »

**10.2. « Communauté » prend un troisième sens.** — **Gênant**, terminologie.

> Un groupe est une communauté de sens, et cette exigence relie les groupes aux croyances et à la communication.

Le glossaire réserve « communauté » aux groupes persistants mesurés par le graphe de confiance. Ici, le mot désigne un sens partagé, ce qui contredit la définition et brouille la distinction que le chapitre 26 construit.
*Réécriture* : « Un groupe est un ensemble qui partage un sens, et cette exigence relie les groupes aux croyances et à la communication. »

**10.3. La formule d'annonce revient à chaque section.** — **Gênant**, ton et voix.

> Cette brutalité étonne au premier regard : pourquoi ne pas ajouter ou retirer un membre ?

« Étonne », « porte plus loin qu'elle n'en a l'air », « mérite d'être racontée », « vaut d'être appuyée » : la tournure revient dans les chapitres 7 à 11, et elle commente l'effet du texte au lieu de décrire le mécanisme. C'est le tic le plus visible du livre.
*Réécriture* : « La règle est plus radicale qu'elle n'en a l'air : un simple départ dissout le groupe entier. »

---

## Chapitre 11. La boucle, l'ordre causal et la reprise

**11.1. Le rapport entre temps réel et temps simulé ne suit pas de ses deux prémisses.** — **Bloquant**, fait.

> L'unité de temps est le tick. Par défaut, un tick vaut une minute simulée, et le moteur avance à dix ticks par seconde réelle, soit un rapport de un à dix entre le temps réel et le temps simulé

Un tick vaut une minute simulée, et le moteur avance de dix ticks par seconde réelle : ces deux valeurs ne donnent pas un rapport de un à dix entre temps réel et temps simulé, mais un rapport qui tient compte des soixante secondes d'une minute. Le « soit » est faux, et cette phrase est la définition du temps dans tout le livre. Je ne propose pas de valeur : la phrase doit être recomposée à partir de ses deux prémisses.
*Réécriture* : « Par défaut, un tick vaut une minute simulée, et le moteur avance à dix ticks par seconde réelle. » Le rapport se déduit, ou il est supprimé.

**11.2. Deux calendriers coexistent sans renvoi vers l'annexe qui les explique.** — **Gênant**, récit.

> soit un tick d'hôte ne vaut pas une minute, soit la journée du monde n'est pas de vingt-quatre heures

Le passage est honnête, et c'est un des meilleurs du livre : il refuse de trancher à la place des documents. Mais le lecteur reste avec une arithmétique qui ne tombe pas juste, et l'annexe E § E.6, qui résout la question en séparant deux calendriers, n'est pas citée ici.
*Réécriture* : ajouter une phrase, sans changer un chiffre : « L'annexe E sépare les deux calendriers ; le livre ne les convertit jamais l'un en l'autre. »

**11.3. Un tableau de quinze lignes arrête le récit.** — **Gênant**, papier (R64, R85).

> La boucle de référence compte quinze étapes, dans un ordre causal strict.

Quinze lignes au milieu du chapitre, pour trois colonnes : c'est le plus gros tableau du livre, et il sera coupé par la reliure. La charte plafonne un tableau du corps à sept lignes.
*Réécriture* : cinq blocs dans le corps (percevoir, croire, décider, agir, clore), et les quinze étapes à l'annexe G.

**11.4. Le livre demande au lecteur d'aller chercher un test dans un dépôt.** — **Gênant**, papier (R86).

> Le nom du test existe dans le corpus et je le cite pour que le lecteur puisse le retrouver

« Le corpus » et « retrouver » supposent un lecteur devant un dépôt. Sur papier, la phrase est une invitation impossible, et elle est écrite comme un service rendu.
*Réécriture* : « Un test de reprise constate cette égalité ; la revue technique n'a pas publié de compte arrêté à cette date. »

---

## Chapitre 12. Les contrats

**12.1. La section 12.2 ouvre sur une fiche de spécification.** — **Gênant**, frontière livre/documentation.

> sur le port 5180 par défaut, en JSON textuel encodé en UTF-8, en notation camelCase

Deux transports, deux ports, un encodage, une casse de clé : le lecteur de livre n'a pas besoin de ces valeurs pour comprendre pourquoi l'observation et le contrôle sont séparés. Il en a besoin pour configurer un client, ce qui est un geste de documentation.
*Réécriture* : « Deux canaux séparent l'observation du contrôle : l'un pousse l'état, l'autre reçoit les ordres. Les ports et l'encodage appartiennent au contrat, décrit à l'annexe A. »

**12.2. Une élision manquante dans la phrase qui énonce la règle de compatibilité.** — **Gênant**, faute.

> Puisque un ajout est compatible, un composant peut évoluer sans forcer ses clients à changer en même temps.

« Puisque » s'élide devant une voyelle. La faute est isolée, mais elle tombe dans la phrase la plus lue du chapitre.
*Réécriture* : « Puisqu'un ajout est compatible, un composant peut évoluer sans forcer ses clients à changer en même temps. »

**12.3. Un tableau de quatorze événements dans le corps.** — **Gênant**, papier (R64, R85).

> La liste rassemble ceux que la version décrite émet ou peut émettre.

Quatorze lignes, trois colonnes, au milieu d'un chapitre narratif. C'est le catalogue que la charte veut en annexe.
*Réécriture* : trois événements retenus dans le corps, un par usage, et la liste complète à l'annexe A.

---

## Chapitre 13. PRISM V2 : le monde autoritaire

**13.1. La première phrase qui décrit le monde ne se construit pas.** — **Gênant**, formulation.

> Le monde est une grille horizontale bornée de colonnes en deux dimensions et demie.

« Bornée de colonnes » ne se construit pas, et le nombre de colonnes n'arrive qu'une page plus loin. C'est la phrase qui présente l'objet du chapitre.
*Réécriture* : « Le monde est une grille bornée, sur deux dimensions et demie : chaque colonne porte une altitude et des couches. »

**13.2. Deux clôtures pour un chapitre.** — **Gênant**, récit (R54).

> Ce que ce chapitre ne permet pas d'affirmer : qu'un monde ainsi réglé produise de la coopération.

La section 13.10 conclut sur ce qu'elle n'affirme pas, puis la section 13.11 reprend la même liste en cinq puces. Le lecteur lit deux fois la même réserve et ne sait plus laquelle fait foi.
*Réécriture* : garder 13.11 comme seule clôture, et réduire 13.10 à l'apport.

---

## Chapitre 14. Voir sans décider

**14.1. Le gras d'insistance revient.** — **Gênant**, ton et voix (R14).

> Elle **adoucit** les trajectoires : une entité qui change de direction brusquement apparaîtra en courbe.

Trois mots de la même section sont en gras pour insister, non pour nommer. La charte réserve le gras à la nomination et cite l'emphase typographique comme interdite.
*Réécriture* : retirer les gras d'insistance, et garder le gras pour les noms de composants.

**14.2. Un commentaire s'insère au milieu d'une énumération annoncée.** — **Gênant**, récit.

> Chacun de ces interdits a une application concrète, et il vaut mieux la nommer que la laisser à l'interprétation.

La section annonce trois interdits, donne le premier, insère ce paragraphe, puis donne les deux autres. Le lecteur croit l'énumération finie.
*Réécriture* : placer le paragraphe après les trois interdits.

---

## Chapitre 15. Le monde en production

**15.1. Le texte renvoie à un tableau qui n'existe pas.** — **Bloquant**, récit.

> La durabilité complète ce tableau.

Le fichier du chapitre 15 ne contient aucun tableau. Le lecteur qui tourne la page pour le trouver ne trouve rien, et il perd le fil de la section sur l'usure des outils.
*Réécriture* : « L'usure s'ajoute à ces contraintes : un outil s'use à l'usage, et le pack déclare cette limite. »

**15.2. L'auteur négocie avec son plan, devant le lecteur.** — **Gênant**, ton et voix (R13).

> Cette honnêteté a un coût narratif. Le plan promettait un récit de territoires ; je livre un dispositif vide et daté.

Le lecteur n'a jamais vu le plan, et il assiste à un règlement de comptes entre l'auteur et son sommaire. Le fait, lui, est fort : le dispositif existe et ne produit aucune conduite.
*Réécriture* : « Sur le profil de référence, la seule zone déclarée ne porte aucun membre. Le dispositif existe, et il ne produit encore aucune conduite. »

**15.3. Le exact et l'approximatif se suivent dans la même énumération.** — **Cosmétique**, formulation.

> Le pack minimal décrit dix-sept blocs, dont deux techniques, une vingtaine d'objets, huit gabarits de construction et quatorze étiquettes

Trois comptes exacts encadrent « une vingtaine », alors que la phrase suivante affirme que ces valeurs sont datées et vérifiées. Le lecteur ne sait plus si le contenu est arrêté ou estimé.
*Réécriture* : « Le pack minimal décrit un petit jeu de blocs, d'objets, de gabarits et d'étiquettes, tous datés à la source. »

---

## Chapitre 16. ECHOS : observer sans toucher

**16.1. La pile technique est décrite sans un seul nom.** — **Gênant**, frontière livre/documentation.

> La pile repose sur Python : un service d'interface, des bibliothèques de calcul numérique et de manipulation tabulaire, une bibliothèque de graphes pour le réseau de relations, et un stockage qui combine une base relationnelle pour les agrégations et un format colonnaire pour les séries lourdes.

C'est une phrase de documentation qui a perdu ses noms propres. Ni la bibliothèque, ni la base, ni le format ne sont nommés : le lecteur qui veut vérifier ne peut pas, et le lecteur qui veut comprendre n'apprend rien de plus que « c'est du Python ».
*Réécriture* : « La pile est écrite en Python, avec des bibliothèques de calcul, de graphes et un stockage mixte. Le détail des dépendances appartient au dépôt. »

**16.2. Un chemin de dossier et une note absente du livre.** — **Gênant**, papier (R81).

> les deux chemins restent distincts (`docs/monographie`, note de mise à jour du 4 novembre 2026 sur le chapitre d'architecture de l'observatoire)

Le chemin ne sert même pas de provenance : il désigne un dossier, sans document, et renvoie à une note que le livre ne contient pas. Sur papier, la parenthèse est une impasse.
*Réécriture* : « Les deux chemins restent distincts : la voie PRISM ingère, elle n'alimente pas encore l'analyse. »

---

## Chapitre 17. Les métriques et l'indice d'émergence

**17.1. L'objet annoncé par le titre n'est jamais nommé comme le titre le nomme.** — **Bloquant**, terminologie.

> Ce chapitre décrit les sept familles de métriques, le catalogue qui les nomme, le score composite qui les rassemble

Le titre dit « indice d'émergence » ; l'annexe C définit « indice d'émergence » ; l'annexe H demande le remplacement de « score composite ». Le corps dit « score composite » à chaque occurrence, la section 17.6 s'intitule « Le score composite », la ligne du tableau 17.1 dit « Indicateurs d'émergence », et la section 17.8 ajoute un troisième objet, l'indice de viabilité dynamique. Le lecteur qui cherche l'indice annoncé n'en trouve aucun sous ce nom.
*Réécriture* : « ... le catalogue qui les nomme, l'indice d'émergence qui les rassemble ... », en réservant « score » aux utilités d'action.

**17.2. Le texte se commente lui-même, et c'est l'exemple de la charte.** — **Gênant**, ton et voix (R13).

> Ce passage est l'un des plus importants du texte, et il mérite d'être lu lentement.

La charte donne cette figure comme contre-exemple, presque mot pour mot : « Il faut le dire lentement, car cette règle étonne. » La phrase suivante ajoute que le lecteur « doit y voir une garantie », ce qui déplace le propos du nom des métriques vers la vertu de l'auteur.
*Réécriture* : supprimer la phrase et laisser le paragraphe commencer par « Appeler émergence ce qui n'est qu'une mesure est la tentation la plus fréquente. »

**17.3. Le catalogue remplace le raisonnement sur deux pages.** — **Gênant**, frontière livre/documentation.

> entropie des triplets de croyances observés, entropie normalisée, part des croyances hors de la valeur majoritaire, variance des confiances

La section 17.4 énumère toutes les métriques, famille par famille, sans en relier une seule à une décision, à un échec ou à une lecture. C'est le catalogue de l'annexe B recopié dans le corps.
*Réécriture* : « La diversité cognitive mesure la dispersion des croyances et des objectifs ; la propagation, la circulation des messages. L'annexe B donne la liste et la formule de chaque métrique. »

**17.4. « Deux qualités » pour trois propriétés.** — **Gênant**, faute.

> Ces poids sont vérifiés à la source (`docs/echos/EMERGENCE_INDICATORS.md`, et l'inventaire des métriques), et deux qualités les rendent lisibles.

Trois qualités suivent : la somme vaut un, les poids sont déclarés hérités, et ils sont publiés. Le lecteur qui compte bute, et la parenthèse ajoute un chemin de fichier dans le corps.
*Réécriture* : « Ces poids viennent de la source citée, et trois propriétés les rendent lisibles. »

---

## Chapitre 18. Le Launcher : orchestrer sans relayer

**18.1. La règle d'agrégation ne couvre pas ses propres cas.** — **Bloquant**, récit.

> La règle est le pire état parmi les composants requis, adouci pour les optionnels.

Le tableau qui suit donne quatre cas, et aucun ne traite « requis actif avec un optionnel dégradé ou arrêté ». Le lecteur qui applique la règle ne trouve pas sa ligne, et il ne sait pas si l'optionnel dégradé fait basculer l'état global.
*Réécriture* : « L'état global suit le composant requis le plus dégradé ; pour les optionnels, seuls l'échec et l'injoignabilité comptent », puis ajouter la ligne manquante au tableau.

**18.2. Six niveaux, neuf états, cinq points d'entrée, quatre cas, à la suite.** — **Gênant**, frontière livre/documentation.

> Neuf états décrivent un composant, et deux distinctions évitent les confusions les plus fréquentes.

Quatre catalogues se suivent dans les sections 18.4 à 18.7, et le chapitre devient une table de référence. Seuls deux états portent le raisonnement : dégradé et injoignable.
*Réécriture* : garder ces deux états dans le corps, résumer les neuf en une phrase, et envoyer la liste au dépôt.

---

## Chapitre 19. Sceller pour rejouer

**19.1. La définition d'une campagne devient un schéma de fichier.** — **Gênant**, frontière livre/documentation.

> Une campagne est entièrement décrite par un objet de définition, écrit dans le paquet au moment de sa création.

La phrase annonce un tableau de dix champs, qui est un schéma de fichier et non un fait du récit. Dix lignes dépassent la limite de sept, et rien dans ces champs ne sert l'argument.
*Réécriture* : « Une campagne est décrite par une définition écrite dans le paquet à sa création : profil, configuration, nombre de runs, horizon, graines. Le détail des champs reste au dépôt, et l'annexe I en donne l'adresse. »

**19.2. Un nombre de cinq chiffres écrit en lettres, et un chemin dans la même phrase.** — **Gênant**, formulation et papier.

> soixante-cinq mille cinq cent trente-cinq runs par paquet

Le lecteur ne lit pas ce nombre d'un coup d'œil, alors que le reste du livre écrit les grands nombres en chiffres. La phrase porte en plus un chemin de dépôt, interdit hors annexe I.
*Réécriture* : « 65 535 runs par paquet » — la valeur est déjà dans la phrase, il suffit de changer sa forme — et la source à l'annexe I.

**19.3. Cinq cas dans une seule phrase.** — **Gênant**, formulation.

> L'ouverture suit l'état : un paquet scellé s'ouvre en lecture avec la garantie du scellement ; un paquet vivant s'ouvre en lecture avec un avertissement de campagne en cours

La phrase enchaîne cinq cas séparés par des points-virgules, sur une soixantaine de mots. Le lecteur perd le fil avant le troisième.
*Réécriture* : couper en deux phrases, une pour l'ouverture normale, une pour les cas de refus.

---

## Chapitre 20. Distribuer sans promettre

**20.1. Une même version porte deux dates.** — **Bloquant**, faute de datation (R01, R02).

> (`docs/installer/SPECIFICATION.md`, version 1.0, mise à jour du 31 octobre 2026 et du 12 décembre 2026)

Une version 1.0 avec deux dates de mise à jour : le lecteur ne sait plus quel état de la spécification est décrit, et la charte interdit qu'une même version porte deux dates. C'est le défaut que la charte cite comme le plus coûteux de l'édition 1.
*Réécriture* : « (spécification de l'installateur, version 1.0, consultée le 12 décembre 2026 ; première rédaction au 31 octobre 2026) ».

**20.2. Le parcours d'installation pas à pas.** — **Gênant**, frontière livre/documentation.

> Le parcours d'installation comporte huit étapes : accueil, langue, licence, composants, chemins, récapitulatif, installation, résultat.

Personne n'installe depuis un chapitre imprimé, et les huit étapes noient les deux faits qui comptent : le refus du succès partiel et la validation des chemins.
*Réécriture* : « Le parcours valide les chemins à la saisie et refuse de présenter une installation partielle comme réussie. Les huit étapes sont décrites dans la spécification. »

**20.3. Six codes de sortie en prose, avec un anglicisme.** — **Gênant**, frontière livre/documentation.

> L'installateur expose des modes non interactifs, et leurs codes de sortie sont documentés : zéro pour un succès, un pour une erreur d'usage, deux pour un préflight en échec

Six codes énumérés dans une phrase, et « préflight » employé comme un mot français, sans définition.
*Réécriture* : « Les modes non interactifs rendent un code distinct par issue, ce qui permet à un script de distinguer « déjà installé » d'« échec ». Les codes sont dans la spécification. »

---

## Chapitre 21. Le retrait d'Unreal

**21.1. « Remise de version » ne veut rien dire pour un lecteur.** — **Bloquant**, terminologie.

> Le sort d'un travail en cours conservé dans une remise de version appartient au propriétaire : il n'a pas été supprimé, et son contenu est consigné.

C'est un calque de *git stash*. Le mot revient trois fois dans le chapitre, et le livre parle partout ailleurs de dépôt et de versionnage. Le lecteur qui ne connaît pas l'outil ne voit pas de quoi il s'agit, au moment où le chapitre explique ce qui a été conservé.
*Réécriture* : « Un travail en cours, laissé de côté dans le versionnage du code, n'a pas été supprimé : son contenu est consigné, et son sort appartient au propriétaire. »

**21.2. La décision fondatrice est attribuée à un tiers.** — **Gênant**, ton et voix (R18).

> Le 12 décembre 2026, le propriétaire du projet a tranché en une phrase : « Unreal on supprime. »

Le livre parle au « je », et la décision la plus lourde du chapitre est attribuée à un personnage dont le lien avec l'auteur n'est jamais dit. Le lecteur ne sait pas qui décide, ni pourquoi le narrateur rapporte cette phrase au lieu de l'assumer.
*Réécriture* : « Le 12 décembre 2026, j'ai tranché en une phrase : « Unreal on supprime. » »

**21.3. « Ordre de grandeur » annonce une approximation, puis donne trois comptes exacts.** — **Gênant**, formulation.

> Le coût se mesure en mentions, et le relevé du 12 décembre 2026 en donne l'ordre de grandeur : cent quarante-six fichiers nommaient Unreal

Le lecteur doit convertir cent quarante-six, puis cent vingt-huit, puis quatre-vingt-trois, et la phrase qu'il lit lui a annoncé une approximation.
*Réécriture* : « Le relevé du 12 décembre 2026 compte 146 fichiers nommant Unreal, 128 nommant le greffon et 9 nommant la licence ; 83 pages vivantes ont reçu une phrase de retrait. »

---

## Chapitre 22. Intégrer deux moteurs sans confondre leurs rôles

**22.1. « Commande » et « commandement » pour le même objet.** — **Gênant**, terminologie.

> Un commandement n'est pas une animation : c'est une demande d'opération sur l'état, qui réussit ou échoue.

Le même paragraphe parle des « commandes du tick suivant », et le chapitre 18 du « flux de commandement ». Deux mots pour un objet, dans deux chapitres voisins.
*Réécriture* : « Une commande n'est pas une animation : c'est une demande d'opération sur l'état, qui réussit ou échoue. »

**22.2. L'affirmation la plus forte du chapitre ne porte ni date ni rapport.** — **Gênant**, récit.

> Le couplage a fait l'objet de preuves mécaniques de longue durée : des campagnes de plusieurs milliers de ticks, rejouées sur plusieurs hôtes, comparées par empreinte, avec une reprise partagée entre les deux moteurs.

C'est la preuve centrale du chapitre, et elle est la moins datée : ni version, ni rapport, ni date. Les faits plus petits sont datés ailleurs, ce qui rend l'écart visible.
*Réécriture* : nommer le rapport et sa date dans la phrase, comme le chapitre le fait pour la migration.

**22.3. La version du Launcher perd un chiffre.** — **Cosmétique**, terminologie.

> La version 0.1 cible Windows et Linux ; macOS n'est pas prévu.

L'avant-propos nomme « Launcher 0.1.0 ». Deux formes pour une version, dans deux chapitres voisins.
*Réécriture* : « La version 0.1.0 du Launcher cible Windows et Linux ; macOS n'est pas prévu. »

---

## Chapitre 23. Reproductibilité et déterminisme

**23.1. « Empreintes dorées » n'est défini nulle part.** — **Gênant**, formulation.

> Deux empreintes dorées sont épinglées par défaut : une empreinte de perception et une empreinte d'état complet.

Le terme est un calque, et il arrive ici comme un acquis, après une première apparition au chapitre 7. Un lecteur qui cherche « dorée » au glossaire ne trouve rien.
*Réécriture* : « Deux empreintes de référence sont épinglées par défaut », et la même expression partout.

**23.2. Le renvoi interne change de forme.** — **Cosmétique**, terminologie.

> comme le § 23.7 l'a montré

Le livre renvoie partout par « chapitre N » et par « section N.N ». Ici et deux fois ailleurs, il renvoie par « § », qui est une forme de documentation.
*Réécriture* : « comme la section 23.7 l'a montré ».

**23.3. Douze sections pour un chapitre qui en annonce une démonstration.** — **Gênant**, récit (R50, voir § T4).

---

## Chapitre 24. Les campagnes comme enquêtes

**24.1. Un tiers de la section 24.2 appartient à la section 24.3, et une sous-section de 24.7 parle d'autre chose.** — **Gênant**, récit.

> Il faut donc distinguer deux manières de faire tenir un monde. La première ajoute des règles qui forcent la survie, par exemple une énergie minimale garantie.

La section 24.2 s'intitule « Le gabarit de verdict » et se termine par une discussion sur la survie, que la section 24.3 reprend aussitôt. Plus loin, la section 24.7 s'intitule « La validation sur une seconde plateforme » et contient une sous-section « Ce qu'une campagne ne peut pas faire ». Le lecteur lit deux fois la même matière, et il cherche le lien entre un titre et son contenu.
*Réécriture* : déplacer le passage sur la survie au début de 24.3, et faire de « Ce qu'une campagne ne peut pas faire » une section à part entière.

**24.2. Le plafond de débit est affirmé sans valeur, donc invérifiable.** — **Gênant**, récit.

> le système tient à certaines populations et plafonne au-delà, à cause d'un goulot dans la perception

La charte donne l'exemple inverse comme juste : « Le benchmark plafonne à mille entités : six ticks par seconde au lieu des dix attendus. » Ici le fait est présent, et sa valeur manque : le lecteur ne peut pas savoir où le système plafonne, donc il ne peut pas contester. Le chapitre dit pourtant que le document indique la machine, la version et le protocole.
*Réécriture* : citer la population et la cadence mesurées, avec la machine et la date, ou dire explicitement que le relevé ne les publie pas.

**24.3. Cinq campagnes, cinq fois la même entrée en matière.** — **Gênant**, récit.

> La troisième campagne visait la résistance

« La première campagne visait la survie », « la deuxième visait la comparaison », « la troisième visait la résistance » : le moule est régulier, et il rend les cinq enquêtes interchangeables. Le lecteur ne retient pas laquelle a échoué.
*Réécriture* : ouvrir deux campagnes sur cinq par leur résultat, et non par leur rang.

---

## Chapitre 25. L'état réel des expériences

**25.1. Le tableau des manques est un carnet de chantier.** — **Gênant**, frontière livre/documentation.

> E1, colonies | protocole rédigé, surcouches de référence et de contrôle écrites, hypothèse et métriques posées | le pack d'expérience n'existe pas, un bloc de confiance de co-présence est absent des deux surcouches, et il manque les fixtures d'inférence, les seuils et les packs de contrôle

Sept lignes de trois colonnes, dont chaque cellule est une liste de pièces manquantes. C'est un tableau de suivi de projet, et il occupe la place centrale du chapitre. La charte R64 et R85 plafonnent un tableau du corps à sept lignes ; celui-ci est à la limite, mais sa densité le rend illisible en page.
*Réécriture* : garder trois exemples (E1, E4, E5) dans le corps, et renvoyer le tableau complet à l'annexe G.

**25.2. Le mot « porte » n'est jamais défini.** — **Gênant**, formulation.

> Deux portes du registre commandent cet état, et je les nomme sans les commenter.

Le mot vient du vocabulaire de projet, et il désigne ici des jalons de décision. L'annexe H indique même que « jalon » a été remplacé par « porte », mais le livre ne définit pas le mot retenu. Le lecteur rencontre « la porte de la livraison orchestrée » sans savoir ce qu'elle est.
*Réécriture* : « Deux étapes de décision du projet commandent cet état », et une phrase de définition à la première occurrence.

**25.3. Le chapitre juge sa propre écriture, trois fois.** — **Gênant**, ton et voix (R13).

> C'est la formulation la plus sèche de ce chapitre, et la plus exacte.

La même figure revient avec « Cette phrase est la plus utile que ce chapitre puisse laisser » et « C'est peu, et c'est vérifiable, ce qui vaut mieux qu'une promesse généreuse et invérifiable ». Le contenu est juste ; l'auto-évaluation ne l'est pas.
*Réécriture* : supprimer les trois commentaires, et laisser les phrases se défendre seules.

**25.4. Un pourcentage en lettres.** — **Cosmétique**, formulation.

> Un protocole prêt à quatre-vingt-dix pour cent est un protocole non exécutable

Le reste du livre écrit les pourcentages en chiffres. Celui-ci est écrit en mots, et il porte un argument.
*Réécriture* : « Un protocole prêt à 90 % est un protocole non exécutable ».

---

## Chapitre 26. Ce que cette version permet d'observer

**26.1. Une faute d'accord au début d'un paragraphe.** — **Gênant**, faute.

> Un observation publiée par tick donne une trajectoire fine ; une observation résumée à intervalle régulier donne une tendance.

« Observation » est féminin. La faute est visible, et elle ouvre un paragraphe qui explique la granularité de tout le chapitre.
*Réécriture* : « Une observation publiée par tick donne une trajectoire fine ; une observation résumée à intervalle régulier donne une tendance. »

**26.2. Le chapitre garde le mot que l'annexe H dit de corriger.** — **Bloquant**, terminologie (voir § 17.1).

> Le statut du score mérite d'être répété avec sa date. Le score composite demeure exploratoire

Le titre de la section 26.7 est « Les métriques et le score », et trois phrases du même paragraphe emploient « score » pour l'indice. L'annexe H déclare l'écart au lieu de le corriger, ce qui est honnête et ne règle pas la lecture : le livre emploie deux mots pour un objet, et l'un des deux est interdit par son propre glossaire.
*Réécriture* : « Le statut de l'indice mérite d'être répété avec sa date. L'indice d'émergence demeure exploratoire ».

**26.3. Un paragraphe de quatorze phrases.** — **Gênant**, formulation (R51).

> Cette règle a une conséquence sur les rapports. Un rapport qui affiche côte à côte une densité instantanée et une cohésion agrégée sur une journée ne ment pas, mais il invite à une comparaison qui n'a pas de sens.

Le paragraphe contient la règle, son exemple, sa conséquence sur les rapports, la définition de la fenêtre, une comparaison avec le tableau qui persuade, et une maxime finale. La charte demande trois à six phrases par paragraphe, une idée par paragraphe.
*Réécriture* : couper en trois paragraphes : la règle, l'exemple du rapport, la conclusion sur la fenêtre.

**26.4. Une liste de neuf objets avec un nombre en lettres.** — **Cosmétique**, formulation.

> sept familles, un score composite normalisé avec ses contributions publiées, une complexité bornée, des phénomènes signalés avec un avertissement, une provenance qui distingue l'absence de mesure du zéro observé, un catalogue de soixante et une fiches

Neuf éléments dans une phrase, et « soixante et une » écrit en mots. Le lecteur ne retient pas la liste, et le chiffre ne se lit pas.
*Réécriture* : deux phrases, et « 61 fiches ».

---

## Chapitre 27. Limites réelles

**27.1. Le livre se justifie d'employer des noms de fichiers.** — **Bloquant**, papier (R81, R86).

> C'est l'une des raisons pour lesquelles ce texte décrit les mécanismes avec leurs noms de fichiers, au risque d'être aride.

La phrase défend explicitement la pratique que la charte interdit et que l'annexe I déclare absente du corps. Elle transforme un défaut de mise en page en choix assumé, et elle donne au lecteur l'idée que le livre est fait pour être lu devant un dépôt.
*Réécriture* : « C'est l'une des raisons pour lesquelles ce livre décrit les mécanismes avec précision, au risque d'être aride », puis déplacer les chemins à l'annexe I.

**27.2. La formule que la charte donne comme fausse.** — **Gênant**, ton et voix.

> Ce cadrage n'est pas de la modestie de façade.

La charte cite exactement « Ce n'est pas de la modestie de façade » comme phrase à supprimer. Le chapitre 28 en donne une variante, « non par fausse modestie ».
*Réécriture* : supprimer la phrase ; le cadrage se défend par son contenu.

**27.3. La liste des limites est une liste de catégories, pas de faits.** — **Cosmétique**, récit.

> Ce chapitre rassemble les limites du projet, classées par nature : ce que le dispositif n'est pas, les limites de simulation, de méthode, de technique, de couverture de preuve, de provenance, et les questions éthiques.

Sept catégories annoncées en une phrase, puis sept sections. Le lecteur sait ce qui vient, et il perd l'effet de découverte. Le chapitre fonctionne malgré tout, parce que chaque limite est située.
*Réécriture* : annoncer les trois limites les plus coûteuses, et laisser les autres venir.

---

## Chapitre 28. La question, à nouveau

**28.1. La question directrice est reformulée deux fois, dont une fois entre guillemets.** — **Bloquant**, interdit absolu.

> La question n'était pas « peut-on construire un système impressionnant ? ». Elle était « peut-on construire un environnement où des comportements non programmés apparaissent, et le démontrer honnêtement ? ».

La seconde citation n'est pas la question directrice : c'est une reformulation placée entre guillemets, comme si elle était citée. Le procédé est plus grave qu'une paraphrase nue, parce qu'il fait passer une version de l'auteur pour une citation de l'auteur. La section 28.7 en donne une troisième forme : « Un environnement virtuel régi par des lois fondamentales peut-il abriter des entités autonomes qui produisent des comportements et des structures non programmés ? » Je ne réécris aucune de ces phrases : la décision appartient au propriétaire. Je constate que la règle R44 (une seule interrogation dans le livre) et l'exception de R21 (forme citée, mot pour mot) sont toutes deux hors de tenue.
*Réécriture proposée, sans toucher à la question* : remplacer la citation fautive par une phrase qui ne cite pas : « La question n'était pas de construire un système impressionnant, mais de produire des comportements non écrits et de le démontrer honnêtement. » Pour 28.7, reprendre la citation exacte, ou écrire « La question, dans sa forme citée, n'appelle pas encore de réponse. »

**28.2. Le chapitre classe quatre chantiers avant de les nommer.** — **Bloquant**, récit.

> Ces quatre chantiers ne sont pas de même nature, et je les classe pour éviter une lecture uniforme. Le premier est un raccordement de mesure : il ne change pas le monde, il change ce que je sais de lui.

La phrase est dans la section 28.3, intitulée « Ce que cette version permet d'observer ». Les quatre chantiers ne sont nommés qu'à la section 28.4. Le lecteur lit le commentaire d'une liste qu'il n'a pas vue, et il cherche en arrière.
*Réécriture* : déplacer ce paragraphe au début de 28.4, après la liste des quatre chantiers.

**28.3. Une liste de six familles est commentée avant d'exister.** — **Gênant**, récit.

> Il faut mesurer ce que cette liste vaut. Six familles d'observables, ce n'est pas six découvertes.

« Cette liste » ne renvoie à rien dans la section 28.2, qui vient d'énumérer trois dispositifs. Les six familles sont décrites au chapitre 26 et reprises en 28.3. Même défaut d'assemblage que 28.2.
*Réécriture* : déplacer le paragraphe après l'énumération des six familles, en 28.3.

**28.4. Le « je » cède la place au « texte ».** — **Gênant**, ton et voix (R22).

> Le texte se termine donc sans réponse, et ce n'est pas une coquetterie.

Le livre ne parle pas de lui-même comme d'un personnage : c'est la règle R22. Ici, « le texte » devient le sujet qui se termine, qui publie ses réserves et qui offre un état. La dernière section du livre est celle où la voix se perd le plus.
*Réécriture* : « Je termine donc sans réponse, et ce n'est pas une coquetterie. »

**28.5. La conclusion nie la modestie en la nommant.** — **Gênant**, ton et voix.

> Je refuse ce ton, non par fausse modestie, mais parce qu'un bilan triomphal trahirait la question.

La charte donne « Ce n'est pas de la modestie de façade » comme phrase à supprimer. C'est la même construction, avec le même effet : elle parle de la posture de l'auteur au lieu de la question.
*Réécriture* : « Je refuse ce ton, parce qu'un bilan triomphal trahirait la question. »

---

## Annexes

**A.1. Le tableau annonce trois numéros et en donne quatre.** — **Gênant**, faute.

> ## A.1 Les trois numéros en vigueur

Le tableau contient quatre lignes : observabilité, couplage, protocole, description du monde. Une cinquième version, `2.0.0`, est mentionnée juste après comme proposition. Le titre et le contenu ne comptent pas la même chose, et le lecteur qui vérifie les versions du livre commence ici.
*Réécriture* : « Les numéros en vigueur », sans cardinal.

**B.1. L'annexe des métriques emploie le mot que le glossaire refuse.** — **Gênant**, terminologie.

> ## B.7 Le score d'émergence

Le titre de la section est « Le score d'émergence », et le corps dit « Le score composite est un indicateur exploratoire ». L'annexe B est le document où le lecteur cherche la définition de l'indice ; il y trouve le mot abandonné.
*Réécriture* : « B.7 L'indice d'émergence », et « L'indice d'émergence est un indicateur exploratoire ».

**D.1. L'annexe D prend « le livre » pour sujet quatorze fois.** — **Gênant**, ton et voix (R22).

> Elle explique aussi pourquoi le livre parle de protocole et non d'interface.

C'est la règle R22 : « le livre » n'est jamais le sujet d'une phrase. L'annexe D est le fichier où l'écart est le plus dense, avec quatorze occurrences, suivi de l'annexe E (six).
*Réécriture* : « Elle explique aussi pourquoi l'annexe parle de protocole et non d'interface. »

**E.1. La chronologie donne le couplage en 1.0.0, l'avant-propos en 1.2.0.** — **Bloquant**, fait (voir § L1).

> Contrats d'observabilité 0.9.0, de couplage 1.0.0 et de protocole 1.2.0

L'annexe E est juste, et c'est l'avant-propos qui ne l'est pas. Les deux pages se contredisent à quatre pages d'intervalle, sur un numéro que le livre cite comme un fait daté.
*Réécriture* : aucune dans l'annexe ; corriger l'avant-propos, le chapitre 5 et le chapitre 22.

**E.2. L'annexe E résout la question du chapitre 11, mais aucun renvoi ne le dit.** — **Gênant**, récit.

> Le projet connaît deux calendriers, et le livre ne convertit jamais l'un en l'autre.

C'est la phrase qui manque au chapitre 11. Le lecteur qui s'arrête au chapitre 11 reste avec deux calendriers incompatibles ; celui qui va jusqu'à l'annexe E trouve la réponse, sans avoir été prévenu qu'elle existait.
*Réécriture* : ajouter le renvoi au chapitre 11, comme proposé en 11.2.

**H.1. L'annexe H déclare deux chapitres fautifs, et il y en a quatre.** — **Gênant**, terminologie.

> Deux chapitres de cette édition emploient encore « score composite » : le chapitre 17 et le chapitre 26.

Le chapitre 3 emploie « Un score composite » dans un sens générique, et l'annexe B intitule sa section B.7 « Le score d'émergence ». La liste des écarts est donc incomplète, dans l'annexe qui est censée les tenir.
*Réécriture* : ajouter le chapitre 3 et l'annexe B à la liste, ou traiter les quatre occurrences d'un coup.

**I.1. L'annexe I affirme que le corps ne porte pas de chemins, et le corps en porte.** — **Bloquant**, papier (R81).

> C'est ici que vivent les chemins ; le corps du livre n'en porte pas.

Vingt-deux fichiers du corps portent au moins un chemin de dépôt, et plusieurs chapitres en portent plus de dix. L'annexe qui rend le livre imprimable est contredite par le livre lui-même, et c'est le contrôle le plus facile à faire avant impression.
*Réécriture* : aucune dans l'annexe ; c'est le corps qui doit être nettoyé, et l'annexe I qui doit rester seule à porter les adresses.

---

## Bibliographie

**Bibl.1. La bibliographie n'est pas dans le dossier du livre.** — **Bloquant**, structure.

> # Bibliographie

Le fichier `docs/monographie/edition-2/` contient quatre liminaires, vingt-huit chapitres, un chapitre 4b et neuf annexes, mais aucune bibliographie. Le texte de la bibliographie est dans `docs/monographie/EDITION-2-BIBLIOGRAPHIE.md`, hors du dossier que la mise en page assemblera. Le plan prévoit pourtant une bibliographie de huit cents mots, et la note de l'auteur la cite comme un élément du livre.
*Réécriture* : déplacer le fichier dans `edition-2/`, sous un nom qui prend sa place dans l'ordre du volume, et l'ajouter à la table des matières.

**Bibl.2. « Instrument » et « artifice » : le titre de Langton est en anglais dans un texte français.** — **Cosmétique**, formulation.

> Langton, C. (1987), l'Artificial Life comme programme de recherche.

L'article devant un titre anglais ne se construit pas. Le reste de la bibliographie donne les titres anglais en italique sans article.
*Réécriture* : « Langton, C. (1987), *Artificial Life*, le programme de recherche qu'il a nommé. »

---

## Section transversale

### T1. Les chemins de dépôt dans le corps (R81, R86). Le défaut le plus coûteux.

Vingt-cinq fichiers du corps portent au moins un chemin, sur les quarante et un que compte le livre hors annexe I. Les plus denses sont le chapitre 6, le chapitre 7 et l'avant-propos, avec respectivement douze, neuf et neuf occurrences. Le procédé prend trois formes : la source en parenthèse après un fait, le renvoi de méthode, et la justification explicite du chapitre 27.

> Le détail du contrat figure au chapitre 16 et à l'annexe A.

La charte donne cette phrase comme juste, et le livre ne l'écrit presque jamais. La conséquence est double. Sur papier, le lecteur rencontre des adresses qu'il ne peut pas suivre. Et le livre perd la forme qui le distingue d'une documentation : un renvoi interne.

*Réécriture de méthode* : une passe systématique qui remplace chaque `(source : `docs/...`)` par `(annexe I)`, et qui déplace la ligne correspondante dans l'annexe I si elle n'y est pas déjà. L'annexe I existe et couvre déjà les vingt-huit chapitres : le travail est un remplacement, pas une recherche.

### T2. « Score composite » contre « indice d'émergence ». Le défaut de terminologie le plus visible.

Le glossaire (annexe C) définit « Indice d'émergence ». L'annexe H demande le remplacement et déclare deux chapitres fautifs. Le relevé complet donne quatre lieux : le chapitre 17 (titre de section, ouverture, tableau, deux paragraphes), le chapitre 26 (titre de section et trois phrases), le chapitre 3 (emploi générique), et l'annexe B (titre B.7 et corps).

Le défaut n'est pas seulement lexical. Le titre du chapitre 17 annonce « l'indice d'émergence », et le chapitre ne l'emploie jamais sous ce nom. Le lecteur qui cherche l'objet annoncé conclut qu'il n'existe pas, ou qu'il est l'indice de viabilité dynamique présenté en 17.8, qui est un autre objet.

*Décision à prendre* : appliquer le remplacement partout, ou annoncer l'écart dès la première page du chapitre 17. L'annexe H a choisi la seconde solution ; elle ne suffit pas, parce que le titre reste faux pour un lecteur qui ne lit pas les annexes.

### T3. « Arbitrage » et « pilotage » : contrôle négatif.

J'ai cherché les deux mots dans tout le livre, avec leurs dérivés.

- **« Arbitrage »** : aucune occurrence appliquée à une entité. Le mot apparaît deux fois comme « arbitré en silence », à l'avant-propos, et trois fois comme « arbitraire », qui est un autre mot. La règle R21 bis est tenue.
- **« Pilotage » et « pilote »** : aucune occurrence appliquée à une entité. Les emplois concernent une session, un run ou un viewer : « la session V2 se pilote depuis le Launcher », « un viewer livré mais pas encore piloté depuis le Launcher ». La règle R22 bis est tenue.

Le contrôle est donc négatif, et je le signale comme tel : c'est le seul des trois interdits absolus qui ne demande aucun travail.

### T4. La formule de clôture et l'encadré non typé. Le défaut de rythme le plus coûteux.

Deux observations mesurables.

1. **Chaque chapitre se termine par deux sections numérotées**, « Ce que ce chapitre apporte à la question directrice » et « Ce que ce chapitre ne permet pas encore de conclure ». La seconde porte quatre à cinq puces. La charte R54 demande une clôture en deux paragraphes, cent cinquante mots, sans bloc séparé. Le livre fait l'inverse, vingt-huit fois.
2. **Vingt-trois chapitres ouvrent sur le même encadré non typé**, « **Pourquoi ce chapitre compte pour la question directrice.** », qui n'appartient à aucun des quatre types d'encadré de R56.

> **Pourquoi ce chapitre compte pour la question directrice.** Une réponse à une question de recherche n'a de valeur que si elle peut être vérifiée.

Vingt-six chapitres sur vingt-huit dépassent aussi le plafond de huit sections de R50 : le chapitre 18 en compte quatorze, les chapitres 19, 20 et 24 en comptent treize. Le lecteur apprend en trois chapitres que tout chapitre commence par une justification, se découpe en une douzaine de sections et finit par deux listes. Il lit alors un formulaire, et il saute les deux extrémités. C'est exactement ce que la charte appelle « un sommaire de phrases ».

*Réécriture de méthode* : supprimer l'encadré d'ouverture dans les chapitres où il ne porte pas un fait, et fondre les deux sections de clôture en un paragraphe, selon R54.

### T5. Des blocs ont atterri une section trop tôt.

Le défaut est net aux chapitres 24, 25 et 28, et il est visible ailleurs.

- Chapitre 28 : les quatre chantiers sont classés (28.3) avant d'être nommés (28.4), et six familles d'observables sont commentées avant d'être listées.
- Chapitre 24 : la discussion sur la survie termine la section du gabarit de verdict, puis la section suivante la reprend.
- Chapitre 28 encore : l'objection philosophique sur le déterminisme est logée dans la section sur le retrait d'Unreal.
- Chapitre 14 : un commentaire coupe une énumération en deux.
- Chapitre 13 : la section 13.10 conclut, la 13.11 conclut à nouveau.

Ce n'est pas un défaut de rédaction mais d'assemblage : les paragraphes ont été déplacés par blocs, et certains ont changé de section sans changer de place. Le lecteur décroche à chaque fois au même endroit : quand un commentaire précède son objet.

### T6. Les nombres : chiffres et lettres.

Le livre écrit les grands nombres en chiffres dans la majorité des cas, et en lettres dans cinq passages : « tick 1000 » (chapitre 2, sans espace), « tick douze cents » (26.1), « soixante-cinq mille cinq cent trente-cinq » (19), « cent quarante-six » et suivants (21), « soixante et une » (26), « quatre-vingt-dix pour cent » (25). Deux de ces passages portent un argument, et le lecteur doit convertir pour suivre.

*Réécriture de méthode* : une règle unique, chiffres à partir de quatre chiffres, espace insécable pour les milliers, et une passe de conversion sur les cinq passages.

### T7. La progression d'ensemble : un livre qui avance, mais qui se répète aux jointures.

La progression est réelle. La partie I pose la question et la méthode, la partie II construit le monde et la décision, la partie III outille, la partie IV prouve et borne. Le chapitre 25 arrive à sa place et fait ce que la charte lui demande. Le chapitre 28 ne conclut pas sur un résultat, et c'est cohérent avec le chapitre 25.

Les répétitions, elles, sont concentrées aux jointures, là où deux chapitres ont été écrits séparément.

- Chapitre 1 et chapitre 2 : le village scripté, deux fois, avec la même conclusion.
- Chapitre 1 et avant-propos : le paragraphe sur les deux périodes, mot pour mot.
- Chapitre 8 et chapitre 9 : le tableau des six besoins, l'anecdote de calibration, le paragraphe sur la diversité.
- Chapitre 5 et avant-propos : la liste des phrases désagréables, deux fois.
- Chapitre 24 et chapitre 28 : la liste des leçons de méthode, presque mot pour mot.

> Mesurer avant d'affirmer. Isoler une cause avant de corriger. Assumer une correction par un changement de version et un recalcul d'empreinte. Publier les échecs. Refuser de présenter une intention comme une livraison.

Cette liste est au chapitre 24, section 24.11, et au chapitre 28, section 28.5. La seconde version ajoute une phrase et se présente comme une découverte.

*Réécriture de méthode* : traiter les cinq doublons un par un, en gardant la version du chapitre le plus avancé, et remplacer l'autre par un renvoi d'une phrase.

### T8. Les titres et la numérotation.

- Le chapitre 4b garde un suffixe alphabétique, interdit par R42.
- Le titre du chapitre 28, « La question, à nouveau », n'annonce pas ce que le chapitre établit, ce que R43 demande.
- Le titre du chapitre 17 annonce « l'indice d'émergence », que le chapitre n'emploie pas.
- Trois titres de section sont en anglais ou à moitié : « Le cycle de vie et le churn » (10.4), « Le score d'émergence » (B.7), « Les métriques et le score » (26.7).

### T9. Ce que le livre répète sans nécessité.

Trois objets reviennent plus souvent que leur fonction ne l'exige.

1. **La promesse de déterminisme**, réexpliquée aux chapitres 5, 11, 23, 24 et 28, avec chaque fois les mêmes quatre piliers. Le chapitre 23 est celui qui la porte ; les autres peuvent y renvoyer.
2. **La liste des quatre responsabilités**, donnée à l'identique à l'avant-propos, aux chapitres 1, 6, 28 et dans l'annexe D. Le chapitre 6 est celui qui la construit.
3. **Le refus du modèle opaque**, argumenté aux chapitres 1, 2, 4 et 27. Le chapitre 2 le fait le mieux, et le chapitre 4 le résume déjà correctement en une phrase.

### T10. Le papier (R78 à R88).

| Règle | Ce que j'ai vérifié | Résultat |
| :-- | :-- | :-- |
| R78, marges et miroir | aucun fichier de mise en page dans le dossier | non vérifiable à ce stade |
| R79, longueur de ligne | dépend du gabarit | non vérifiable à ce stade |
| R80, renvois d'écran | « cliquez », « lien », URL, « survol », infobulle | aucun « cliquez », aucun lien, aucune URL. Une seule occurrence de « ci-dessus », au chapitre 21. **Tenue.** |
| R81, chemins limités à l'annexe I | chemins dans le corps | **non tenue**, vingt-deux fichiers, et l'annexe I affirme le contraire |
| R82, schémas lisibles en noir et blanc | schémas Mermaid, couleurs | non vérifiable sans rendu ; deux schémas à libellés accentués (chapitres 1 et 4) |
| R83, table des matières et pagination | pas de fichier de sommaire paginé | non vérifiable à ce stade |
| R84, notes sans infobulle | notes de bas de page, infobulles | aucune note de bas de page, aucune infobulle. **Tenue.** |
| R85, tableaux du corps | lignes et colonnes | **non tenue** : chapitre 11 (15 étapes), chapitre 12 (14 événements), chapitre 25 (11 conditions), chapitre 19 (10 champs), chapitre 18 (9 états), chapitre 9 (8 traits) |
| R86, le livre sans le dépôt | phrases qui dépendent d'un document non imprimé | **non tenue** : chapitre 11 § 11.7, chapitre 27 § 27.3, avant-propos, et l'annexe I contredite |
| R87, épreuve sur page imprimée | pas d'épreuve | **non faite**, donc non vérifiable |
| R88, ce qui vit à l'écran reste au dépôt | captures, liens, valeurs de configuration | **presque tenue** : aucune capture, mais des valeurs et des chemins ; trois brouillons traînent dans le dossier du livre |

**Deux défauts dans la charte elle-même.**

1. **Les numéros R78 à R83 servent deux fois.** La section 14 les emploie pour l'en-tête d'édition, les déclencheurs, le journal et l'archive ; la section 18 les emploie pour les marges, la longueur de ligne, les renvois d'écran et les adresses. Un désaccord ne peut donc plus se trancher par un numéro, ce qui est la règle 0 de la charte. Les onze règles du papier devraient commencer à R89.
2. **R78 parle de « 65 fichiers ».** Le livre en compte quarante-deux : quatre liminaires, vingt-huit chapitres, neuf annexes, et le fichier de présentation. Le chiffre vient de l'édition 1, et il rend la règle invérifiable.

**Trois brouillons dans le dossier du livre.** Les fichiers `05-syne/01-monde-et-moteur.md`, `07-prism/05-prism-v2.md` et `08-launcher/01-orchestration.md` sont rangés dans `edition-2/`. Le fichier de présentation dit qu'ils ne sont pas des chapitres du livre, et c'est exact. Mais ils portent l'ancienne voix (« On pourrait le croire central », « le livre doit les distinguer »), et une mise en page automatique les prendrait pour des chapitres. Un dossier de livre imprimé ne devrait contenir que le livre.

### T11. La longueur des chapitres.

Vingt et un chapitres sur vingt-huit tiennent entre 2 500 et 2 633 mots, dont onze entre 2 500 et 2 519. Sept dépassent : les chapitres 5 (2 985), 8 (2 811), 10 (3 237), 11 (3 278), 12 (2 717), 17 (2 726) et 18 (2 685). Le chapitre 4b fait 1 177 mots.

Cette régularité est un signal. Elle dit que les chapitres ont été écrits au métronome, jusqu'au plancher, et non selon la matière. Le lecteur ne s'en plaint pas ; le livre, lui, n'a pas de respiration : aucun chapitre court, aucun chapitre long, aucun temps fort. Une monographie imprimée se souvient de ses chapitres par leur rythme.

---

## La langue française

Cette section contrôle trois choses : le sens des phrases, le statut des mots anglais, et la définition des acronymes. Elle ne traduit rien et ne réécrit aucune phrase du livre.

### F1. « Société » est employé comme un observable, dans un titre et dans une liste.

**Bloquant**, sens.

> ## 26.5 Les sociétés en formation

Le glossaire réserve « société » à une interprétation, et la doctrine est répétée trois fois : au chapitre 3, au chapitre 26 dans le corps de la même section, et à l'annexe C. Le titre de la section annonce pourtant des sociétés, et le corps dit que le mot est une lecture. Le lecteur qui lit le titre puis le paragraphe reçoit deux consignes contraires, dans la même page.

Le défaut se répète au chapitre 28, dans la liste de ce que la version permet d'observer :

> des espaces, des sociétés en formation et en dissolution

Une société n'est pas un observable. Ce qui est observable, ce sont des groupes, des liens, des dissolutions, et le chapitre 26 le dit correctement deux paragraphes plus loin.

*Réécriture* : « 26.5 Les groupes en formation et en dissolution », et, au chapitre 28, « des groupes qui se forment et se dissolvent ».

### F2. Les sigles des composants sont définis après leur premier emploi.

**Gênant**, sens.

> - Les acronymes désignent les composants : **LIVEX** (*Living Intelligent Virtual Ecosystem eXperience*), **SYNE** (*Systems & Emergent Network Engine*)

Les quatre sigles du projet sont définis une seule fois, dans les conventions de lecture. Or l'avant-propos, qui vient avant dans l'ordre du plan, emploie LIVEX, SYNE, ECHOS et PRISM sans les développer : « SYNE 0.19.0 porte la cognition ». Le lecteur rencontre quatre noms propres de composants avant de savoir ce qu'ils désignent, et le renvoi vers les conventions n'existe pas.

| Sigle | Première apparition | Définition | Écart |
| :-- | :-- | :-- | :-- |
| LIVEX | avant-propos | conventions de lecture | un liminaire plus loin |
| SYNE | avant-propos | conventions de lecture | un liminaire plus loin |
| ECHOS | avant-propos | conventions de lecture | un liminaire plus loin |
| PRISM | avant-propos | conventions de lecture | un liminaire plus loin |
| PRISM-LDK | conventions de lecture | conventions de lecture | aucun |
| BDI | chapitre 3 | chapitre 4 | un chapitre trop tard |
| ACL | chapitre 6 | jamais | aucune définition |

*Réécriture* : développer les quatre sigles à leur première apparition dans l'avant-propos, et laisser les conventions rappeler la liste. Pour BDI, développer au chapitre 3, ou remplacer par « architecture croyances, désirs, intentions » jusqu'au chapitre 4.

### F3. BDI est employé un chapitre avant d'être développé.

**Gênant**, sens.

> Les architectures BDI, proposées par Rao et Georgeff en 1995, organisent le raisonnement en trois composantes

Le chapitre 3 nomme BDI et donne ses trois composantes, mais il ne dit pas ce que le sigle signifie. Le développement arrive au chapitre 4 : « L'architecture BDI (*Beliefs, Desires, Intentions*) est un modèle cognitif ». Le lecteur qui ne connaît pas le sigle lit deux chapitres avec un mot opaque, alors que le mot est le cadre de toute la cognition du projet.

*Réécriture* : « Les architectures BDI (*Beliefs, Desires, Intentions*), proposées par Rao et Georgeff en 1995, organisent le raisonnement en trois composantes ».

### F4. « ACL » apparaît une fois, sans définition.

**Gênant**, sens.

> Une ACL inerte, une ingestion branchée mais pas encore analysée

Le sigle n'est défini nulle part, et il n'apparaît qu'une fois. Le lecteur qui veut comprendre l'exemple doit deviner qu'il s'agit d'un droit d'accès, ce que l'annexe A explique sans jamais employer le sigle.

*Réécriture* : « Un droit d'accès stocké mais inerte », et l'exemple se comprend sans glossaire.

### F5. Le même objet porte quatre noms.

**Gênant**, sens.

> ## 1.3 Le modèle opaque, écarté au cœur du monde

> ## 2.4 L'IA opaque et ses quatre limites

Le refusé porte quatre noms dans le livre : « modèle opaque » (chapitres 1, 4, 27), « IA opaque » (titre de la section 2.4), « modèle de langage » (chapitre 2), et « agents génératifs » (chapitres 2 et 4). Ce ne sont pas des synonymes : un modèle de langage n'est pas un agent, et un agent génératif est un système qui emploie un modèle. Le chapitre 2 distingue d'ailleurs les deux, puis le chapitre 4 les confond.

*Réécriture* : un seul terme pour l'objet refusé, « modèle de langage », et « agents génératifs » réservé à la lignée de recherche décrite au chapitre 4.

### F6. « Texte complet » contredit l'avant-propos.

**Gênant**, sens.

> Ce chapitre pourrait sembler contredire l'ambition d'un texte complet

L'avant-propos dit l'inverse, et il le dit au futur du lecteur : « Je ne promets pas non plus que le texte soit complet. » Le chapitre 27 se présente donc comme le complément d'une ambition que le livre a explicitement refusée. Ce n'est pas une nuance : c'est une promesse que le livre s'était interdite, réintroduite à la page des limites.

*Réécriture* : « Ce chapitre pourrait sembler contredire l'ambition d'un texte qui décrit un dispositif ».

### F7. « Prouver » est employé pour des campagnes, sans preuve nommée.

**Gênant**, sens.

> Elles prouvent que le monde tient, que les comparaisons sont reproductibles

La règle R25 réserve « prouve » à une preuve nommée dans la même page, et le chapitre 24 vient précisément d'expliquer qu'une campagne établit une propriété bornée. Le verbe contredit la thèse du chapitre.

*Réécriture* : « Elles établissent que le monde tient, que les comparaisons sont reproductibles ».

### F8. Les mots anglais : quatorze à traduire, vingt légitimes.

**Gênant**, sens et langue.

Le livre emploie des mots anglais de trois façons : comme noms officiels, comme termes du projet, et comme emprunts non nécessaires. Les deux premières sont légitimes. La troisième ne l'est pas, et elle atteint son maximum dans le chapitre 25, où « fixtures » revient quatorze fois sans être défini.

| Mot | Occurrences | Statut |
| :-- | --: | :-- |
| tick | très fréquent | **légitime** : terme du projet, défini au glossaire |
| run | très fréquent | **légitime** : terme du projet, défini au glossaire |
| pack, pack de contenu | fréquent | **légitime** : terme du projet, défini au glossaire |
| chunk | rare | **légitime** : terme du projet, défini au glossaire avec « région » |
| Launcher, Viewer | fréquent | **légitime** : noms de composants |
| PRISM-LDK, syne-mock, .livexp | rare | **légitime** : noms officiels ou extension |
| .NET, JSON, UTF-8, CSV, HTTP, WebSocket, SHA-256, GitHub Actions | rare | **légitime** : noms officiels de technologies |
| xoshiro256**, splitmix64 | rare | **légitime** : noms d'algorithmes, en chasse fixe |
| camelCase | une fois | **légitime** en chasse fixe, à ne pas employer en prose |
| release | 10 | **à traduire** : « version publiée », que le livre emploie déjà |
| benchmark | 4 | **à traduire** : « mesure de débit » ou « essai de charge » |
| snapshot | 5 | **à traduire** : le glossaire dit « instantané » |
| endpoint | 2 | **à traduire** : « point de publication » |
| fixtures | 14 | **à traduire** : « jeux de données de test » |
| préflight | 2 | **à traduire** : « vérification préalable » |
| commit | 3 | **à traduire** : « validation », sauf dans le code |
| force-push | 1 | **à traduire** : « poussée forcée » |
| shell | 2 | **à traduire** : « interpréteur de commandes » |
| build | 3 | **à traduire** : « construction » |
| hash | 5 | **à traduire** : « hachage », que le livre emploie déjà |
| mock | 8, dont le nom `syne-mock` | **à traduire** : le livre dit aussi « émulateur » |
| churn | 3 | **à traduire** : « renouvellement » |
| pipeline | 4 | **à traduire** : « chaîne de traitement » |

Deux remarques sur l'usage. « Mock » et « émulateur » désignent le même objet, et le livre emploie les deux dans deux chapitres voisins. « Hash » et « hachage » coexistent dans le même chapitre 11, et jusque dans un bloc de code : « dérivée_hash ».

### F9. Une triple négation demande deux lectures.

**Gênant**, sens.

> La définition ne dit pas que la trajectoire ne change jamais.

La phrase est exacte et coûteuse : trois négations enchaînées, au moment où le chapitre pose sa définition. Le lecteur doit la relire pour vérifier qu'il a compris l'inverse de ce qu'il croit.

*Réécriture* : « La définition ne dit pas que la trajectoire est immuable : elle dit qu'elle ne change pas sans cause. »

### F10. Le sigle LIVEX est reconstitué après coup.

**Cosmétique**, sens.

> **LIVEX** (*Living Intelligent Virtual Ecosystem eXperience*)

La capitale interne de « eXperience » signale un sigle fabriqué pour les lettres, non un nom d'origine. Un lecteur le remarque, et il en tire une conclusion juste : le nom a été choisi avant le sigle.

*Réécriture* : présenter LIVEX comme un nom, et donner le développement comme une explication : « LIVEX, nom du projet, développé en *Living Intelligent Virtual Ecosystem eXperience* ».

### F11. « Valider » veut dire deux choses dans la même phrase.

**Cosmétique**, sens.

> l'observatoire peut valider et conserver le flux de lecture

« Valider » peut signifier vérifier la conformité ou accepter. Le chapitre 16 parle d'un flux que l'observatoire accepte et archive, non d'un flux qu'il certifie.

*Réécriture* : « l'observatoire peut accepter et conserver le flux de lecture ».

---

## Compte des points par gravité

| Gravité | Nombre |
| :-- | --: |
| Bloquant | 24 |
| Gênant | 88 |
| Cosmétique | 14 |
| **Total** | **126** |

Répartition des vingt-quatre bloquants : quatre faits ou valeurs (contrat de couplage en deux versions, deux dates pour une version, calcul du rapport temps réel, règle d'agrégation du chapitre 18) ; deux renvois faux (tableau absent du chapitre 15, chapitre 5 cité au passé) ; quatre défauts de structure ou d'assemblage (chapitre 4b, redite des chapitres 8 et 9, deux erreurs d'ordre au chapitre 28) ; quatre défauts de terminologie (indice et score, deux fois, remise de version, instruisible) ; quatre défauts de papier (chemins du corps, phrase du chapitre 27, contradiction de l'annexe I, bibliographie hors du livre) ; un interdit absolu (question reformulée) ; un mot employé à contresens (« communaliste ») ; et quatre défauts d'ensemble, nouveaux dans cette version du rapport (l'arc interrompu, l'ordre de l'architecture, le fil absent, et « société » employé comme observable).

## Les trois défauts les plus coûteux pour la lecture

1. **Les chemins de dépôt dans le corps.** C'est le seul défaut qui change la nature de l'objet : avec eux, le livre est une documentation reliée ; sans eux, c'est un livre. Il touche vingt-deux fichiers, il est contredit par l'annexe I, et il est défendu par une phrase du chapitre 27.
2. **Deux versions pour un même contrat, et deux noms pour un même indice.** Le lecteur qui vérifie — et ce livre demande de vérifier — trouve deux valeurs pour le contrat de couplage et deux noms pour l'objet du chapitre 17. Ces deux défauts attaquent la seule promesse que le livre fait vraiment : ce qu'il avance est vérifiable.
3. **La formule de clôture et les redites aux jointures.** Vingt-huit clôtures identiques, vingt-trois encadrés identiques, et cinq blocs répétés d'un chapitre à l'autre. C'est ce qui fait décrocher : le lecteur sait déjà ce qu'il va lire, et il a raison.

## Les chapitres qui demandent le plus de travail

Par ordre décroissant.

1. **Chapitre 28** (5 points, dont 2 bloquants). Il faut reprendre l'ordre des sections, retirer la reformulation de la question, et rendre la voix au « je ». C'est la dernière impression du lecteur, et c'est la plus abîmée.
2. **Chapitre 17** (4 points, dont 1 bloquant). Le renommage, le catalogue à réduire de deux pages, et les commentaires d'auteur à retirer.
3. **Chapitre 27** (3 points, dont 1 bloquant). La phrase qui défend les chemins doit disparaître, et elle commande le nettoyage de tout le livre.
4. **Chapitre 9** (3 points, dont 1 bloquant). La section dupliquée avec le chapitre 8 doit être supprimée ou renvoyée.
5. **Chapitre 4b** (2 points, dont 1 bloquant). À fusionner avec le chapitre 6, ou à renuméroter et compléter.
6. **Chapitres 11 (4 points), 15, 20 et 21** (3 points chacun, dont 1 bloquant). Chacun porte un défaut isolé mais coûteux : un calcul, un tableau absent, une double date, un mot incompréhensible.

Les chapitres 2, 4, 7, 10, 13, 14, 16, 19, 22 et 26 demandent une passe de correction, sans refonte. Les chapitres 1, 5, 12, 18, 23, 24 et 25 demandent une passe de coupe. Le chapitre 6 et le chapitre 3 demandent une vérification de leurs renvois.

## Ce que je n'ai pas pu juger faute d'épreuve sur papier

1. **La longueur de ligne et les marges** (R78, R79). Sans gabarit, je ne peux pas dire si un paragraphe fait soixante ou quatre-vingt-cinq signes. Les paragraphes du chapitre 26 sont les plus longs ; ils seront les premiers à poser problème.
2. **Les coupures de mots, les veuves et les orphelines** (R87). Les tableaux de quinze, quatorze et onze lignes seront coupés ; je ne peux pas dire où, ni si l'en-tête sera répété.
3. **La lisibilité des schémas en niveaux de gris** (R82). Les schémas Mermaid du livre distinguent des flux par la forme, pas par la couleur, ce qui est le bon choix. Je n'ai pas pu vérifier le rendu, ni la taille des libellés une fois réduits à la largeur du miroir.
4. **Les espaces insécables.** Le livre n'en contient aucune, ni avant `: ; ! ?`, ni dans les milliers. À l'écran, cela ne se voit pas ; sur papier, un deux-points peut commencer une ligne, et un nombre peut se couper en deux. C'est le seul défaut typographique que je n'ai pas pu constater, et il est certain.
5. **Les guillemets français.** Ils sont corrects partout dans le corps. Les guillemets droits qui restent sont dans les libellés Mermaid, où ils sont du code, et non de la typographie.
6. **La pagination et la table des matières** (R83). Aucun fichier assemblé ne permet de dire si chaque chapitre commence en page impaire.
7. **Le rendu des formules.** Les blocs de formule sont en texte brut, alignés par des espaces. Sur papier, l'alignement tiendra ou ne tiendra pas selon la police à chasse fixe choisie.

---

*Rapport établi en lecture seule sur les chapitres. Aucun chapitre de l'édition 2 n'a été modifié. La seule écriture de ce worktree est ce rapport.*
