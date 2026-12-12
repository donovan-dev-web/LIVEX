# Charte d'écriture, de style et de mise en page — monographie LIVEX

**Objet** : les règles d'écriture de la prochaine édition du livre. Cette charte est faite pour être suivie par quelqu'un d'autre que son auteur.
**Portée** : tous les fichiers du livre (liminaires, chapitres, annexes). Elle ne s'applique pas à la documentation du dépôt, qui a ses propres conventions.
**Version** : 1.2, 12 décembre 2026. La version 1.2 rétablit la forme citée de la question directrice et interdit deux mots de méthode (R21 bis et R22 bis).
**Statut** : validée par Donovan le 12 décembre 2026. Les trois questions du § 16 y sont devenues des décisions, et la rédaction est ouverte.
**Ce qu'elle ne fait pas** : elle ne décide pas du contenu du livre. Elle décide de la voix, du cadre et de la forme.

---

## 0. Comment se servir de cette charte

Chaque règle porte un numéro (`R01`, `R02`…). Un désaccord en rédaction se tranche par un numéro, pas par un avis. Deux cas seulement permettent de s'écarter d'une règle : la règle est matériellement inapplicable, ou elle produit une phrase fausse. Dans les deux cas, la note de rédaction dit laquelle et pourquoi.

Trois principes priment sur toutes les règles, et les règles ne sont que leur mise en œuvre :

1. **Le fait d'abord.** Une phrase qui n'est pas vérifiable ne s'écrit pas, ou s'écrit comme interprétation.
2. **Un livre daté.** Le livre ne suit pas le dépôt. Il décrit un état, à une date, et il n'en bouge plus.
3. **Le lecteur n'est pas un juge à convaincre.** Il est quelqu'un qui veut comprendre et vérifier. On ne le persuade pas, on l'informe.

---

## 1. Le livre et son statut

### R01. Le livre est un objet figé, daté, réédité
Une édition ne se corrige pas au fil de l'eau. Toute correction utile va au registre, et s'applique en une passe, à l'édition suivante.

| Juste | Faux |
| :-- | :-- |
| Édition 2, arrêtée au 12 décembre 2026. Les corrections des mois suivants figurent au registre de l'édition 3. | Édition 2, mise à jour au 15 novembre, puis au 4 décembre, puis au 12 décembre. |

**Pourquoi.** Le livre en cours porte aujourd'hui trois dates et deux versions de SYNE, parce que son corps a été corrigé sans être réédité. C'est le défaut le plus coûteux de l'édition 1.

### R02. Une édition annonce un état livré, jamais un état espéré
On ne date pas une édition sur une version qui n'est pas livrée.

| Juste | Faux |
| :-- | :-- |
| Édition 2, arrêtée à la livraison de la V2. | Édition 2, à paraître avec la V2, qui sera livrée au printemps. |

### R03. La documentation du dépôt fait foi sur les faits
Le livre cite sa source, il ne la remplace pas. En cas de désaccord entre le livre et le dépôt, le dépôt a raison, et le livre le dit dans la phrase qui porte le fait.

| Juste | Faux |
| :-- | :-- |
| Le contrat d'observabilité est en 0.6.0 à cette date (source : contrat du composant, 15 novembre 2026). | Le contrat d'observabilité est en 0.5.0. |

### R04. Le livre ne recopie pas l'état du dépôt
Un compteur, une version, un schéma recopiés se périment au commit suivant.

| Juste | Faux |
| :-- | :-- |
| Les suites du moteur comptaient 813 réussites au 15 novembre 2026, relevé publié au statut transverse. | Les suites du moteur comptent 813 réussites. |

### R05. Ce qui entre dans le livre est un fait du récit, pas un état du système
Un chiffre peut entrer s'il raconte un moment. Il n'entre pas s'il décrit l'état courant d'un composant.

| Juste | Faux |
| :-- | :-- |
| Au 17 octobre, sur trois graines et 2 500 ticks, aucune entité n'est morte : la calibration avait rendu le monde viable. | Le projet totalise 2 178 tests réussis, 16 ignorés, 4 cas dynamiques. |

---

## 2. Les lecteurs et la vitesse de lecture

### R06. Trois lecteurs, un texte, deux vitesses
Le fil principal se lit sans connaissance technique. La précision vit dans les couches basses du texte : tableaux, formules, encadrés, annexes. Un lecteur qui saute ces couches comprend l'essentiel.

| Juste | Faux |
| :-- | :-- |
| Se déplacer coûte de l'énergie, quelle que soit la distance. Le détail du coût forfaitaire est dans le tableau ci-dessous. | Le coût de déplacement vaut 0,03 par tick de déplacement, indépendamment de la distance parcourue et du trait de vitesse. |

### R07. Rien d'indispensable dans un tableau, une formule ou un schéma
Le fil doit tenir sans eux.

| Juste | Faux |
| :-- | :-- |
| Les quatre réserves s'épuisent à des rythmes différents, et l'eau manque avant la nourriture. Le tableau donne les valeurs. | Les réserves sont décrites dans le tableau suivant, qui commande toute la suite du chapitre. |

### R08. Un exemple avant une définition
Le lecteur comprend mieux un cas que son nom.

| Juste | Faux |
| :-- | :-- |
| Charlie a faim. Il pourrait manger, mais son voisin lui parle. Il choisit de manger : son urgence dépasse le bénéfice social. C'est ce qu'on appelle ici la sélection par utilité. | La sélection par utilité désigne le mécanisme par lequel une entité choisit l'action de plus fort score, selon la formule présentée ci-après. |

### R09. Pas de prérequis caché
Un chapitre ne suppose pas qu'on ait lu le précédent. Il rappelle en une phrase ce dont il a besoin.

| Juste | Faux |
| :-- | :-- |
| Le monde est un plan fini, et les réserves y sont partagées (chapitre 8). Ici, ces réserves cessent de suffire. | Comme on l'a vu, les réserves sont partagées. On peut donc passer à la suite. |

---

## 3. La voix et le ton

### R10. Raconter, ne pas plaider
On décrit un mécanisme, une mesure, un échec. On ne vante pas le projet.

| Juste | Faux |
| :-- | :-- |
| Le benchmark plafonne à mille entités : six ticks par seconde au lieu des dix attendus. | LIVEX repousse les limites de la simulation multi-agents. |

### R11. Aucun superlatif sur son propre travail
Les mots « exhaustif », « unique », « rigoureux », « innovant », « ambitieux », « remarquable » sont interdits quand ils qualifient le livre ou le projet.

| Juste | Faux |
| :-- | :-- |
| Ce livre décrit les mécanismes du système et nomme ce qu'il ne couvre pas. | Cette monographie exhaustive et rigoureuse propose une approche unique. |

### R12. Le fait désagréable vient avant son explication
On énonce, puis on explique. On n'atténue pas d'abord.

| Juste | Faux |
| :-- | :-- |
| Deux tests de bout en bout échouent sur une assertion de collecte. Voici pourquoi, et ce que cela ne remet pas en cause. | Les tests passent dans leur très grande majorité, et les deux cas restants relèvent d'un environnement particulier. |

### R13. L'auteur ne parle pas de son écriture
Les phrases qui commentent l'écriture sont supprimées.

| Juste | Faux |
| :-- | :-- |
| Cette règle étonne : une simulation qui ne tire jamais au sort. | Il faut le dire lentement, car cette règle étonne. Ce n'est pas de la modestie de façade. |

### R14. Pas d'ironie, pas de second degré, pas d'emphase typographique
Le gras sert à nommer, l'italique à citer. Ni l'un ni l'autre ne sert à insister.

| Juste | Faux |
| :-- | :-- |
| Le monde est mort avant le tick 2 000. | Le monde était **littéralement** mort avant le tick 2 000 ! |

### R15. Les temps : présent pour le mécanisme, passé composé pour le fait daté
Le mécanisme est vrai dans la version décrite. Le fait est arrivé à une date.

| Juste | Faux |
| :-- | :-- |
| Une entité affamée émet une intention de quête. Le 17 octobre, la quête s'est appuyée sur un dépôt connu dans 100 % des cas. | Une entité affamée émettait une intention de quête, et en octobre la quête s'appuyait sur un dépôt. |

### R16. Le composant agit, il ne pense pas
Aucun anthropomorphisme sur le code. Un composant reçoit, calcule, publie. Il ne « sait » pas, ne « veut » pas, ne « décide » pas de son propre chef.

| Juste | Faux |
| :-- | :-- |
| ECHOS reçoit le flux et publie une lecture. | ECHOS sait ce que le monde produit et choisit quoi montrer. |

### R17. On ne qualifie pas un résultat d'intéressant
C'est au lecteur de le juger. On dit ce qui a été mesuré.

| Juste | Faux |
| :-- | :-- |
| Le groupe s'est formé au tick 1 204, avec sept membres, et s'est dissous au tick 1 380. | Un résultat fascinant : un groupe s'est formé puis a disparu, comme une société miniature. |

---

## 4. « je », « nous », « on », « vous »

### R18. Un seul porteur, et c'est le « je »
Le porteur est le « je », tranché par Donovan le 12 décembre 2026 (§ 16, Q1). Le choix se fait une fois, dans l'avant-propos, et ne change plus. Aucune exception : ni « nous », ni « on », ni « le livre » comme sujet, ni mélange avec le « je » des liminaires et le « on » des chapitres de composants de l'édition 1.

| Juste | Faux |
| :-- | :-- |
| J'ai supprimé la dégradation périodique. Le chapitre suivant montre ce que cela a changé. | Nous avons supprimé la dégradation périodique. On verra au chapitre suivant ce que cela a changé, car le livre insiste sur ce point. |

### R19. « je » désigne l'auteur et ses décisions
Il porte le récit d'atelier : un choix, un doute, une erreur corrigée. Il ne porte jamais un fait technique.

| Juste | Faux |
| :-- | :-- |
| J'ai choisi le cercle pour les obstacles, parce que le test de ligne de vue y est exact. | Je mesure 813 tests réussis. |

### R20. « nous » est interdit
Le porteur est unique (R18). « Nous » ne désigne ni une équipe, ni un atelier, ni le lecteur associé à l'auteur. Pour l'auteur, j'écris « je » ; pour un fait, le sujet de la phrase est la chose.

| Juste | Faux |
| :-- | :-- |
| Le chapitre 12 montre pourquoi cette mesure ne suffit pas. | Nous verrons au chapitre 12 pourquoi cette mesure ne suffit pas. |

### R21. « on » est interdit quand il désigne l'auteur
Il ne reste toléré que dans un sens strictement impersonnel, et il vaut mieux l'éviter.

| Juste | Faux |
| :-- | :-- |
| La calibration a supprimé la dégradation. | On a supprimé la dégradation, puis on a mesuré. |

**Exception unique, décidée par le propriétaire le 12 décembre 2026.** La question directrice garde sa forme citée, mot pour mot : « Peut-on construire un environnement virtuel régi par des lois fondamentales, au sein duquel des entités autonomes peuvent produire des comportements et des structures qui n'ont pas été explicitement programmés ? » Son « peut-on » et son « au sein duquel » font partie de la citation. Ils ne se réécrivent jamais, pas même pour retirer un « on ». Toute autre occurrence reste soumise à R20 et à R21.

### R22. « le livre » ne parle pas de lui-même
Le livre ne se met pas en scène comme un personnage. Depuis le 12 décembre 2026, la règle est étendue : « le livre » n'est jamais le sujet d'une phrase (§ 16, Q1). Un renvoi interne se fait par le numéro du chapitre, de la section ou de l'annexe.

| Juste | Faux |
| :-- | :-- |
| Cette mesure appelle une réserve : elle porte sur un profil. | Le livre insiste ici, et ne cache pas ce point. |

### R21 bis. « arbitrage » ne décrit pas ce que fait une entité

Le mot est interdit pour décrire une décision d'entité. Un arbitrage suppose un arbitre, donc un contrôleur qui tranche à la place du monde. Ce projet n'a pas de contrôleur : l'entité évalue des actions candidates, pèse leurs scores et choisit selon l'état du monde et ses croyances. J'écris ce qui se passe.

| Juste | Faux |
| :-- | :-- |
| L'entité pèse les actions candidates et choisit la mieux notée. | L'entité arbitre entre deux objectifs. |
| La cohésion entre dans le calcul du lien. | La cohésion entre dans l'arbitrage du lien. |

### R22 bis. « pilotage » ne décrit pas ce que fait une entité

Même raison, même interdit. Le pilotage suppose un pilote qui commande. Une entité n'est pas pilotée : elle décide. Le mot reste permis pour la conduite d'une session, d'un run ou d'un paquet, jamais pour une entité.

| Juste | Faux |
| :-- | :-- |
| Le Launcher contrôle la session : démarrer, suspendre, arrêter. | Le Launcher pilote les agents. |
| L'entité choisit son action. | L'entité est pilotée par sa faim. |

### R23. « vous » sert au contrat de lecture, deux fois au plus
Une adresse directe au moment de poser une attente ou de la clore. Pas ailleurs.

| Juste | Faux |
| :-- | :-- |
| Si, en refermant ce livre, vous savez reformuler le projet et trouver ses preuves, le contrat est tenu. | Vous allez voir, c'est plus simple que vous ne le pensez. |

---

## 5. Parler de ce qui n'est pas mesuré

### R24. Un statut par affirmation, et un seul
Cinq statuts : disponible, expérimental, en développement, envisagé, hors périmètre. Une phrase porte un statut. Elle n'en porte jamais deux.

| Juste | Faux |
| :-- | :-- |
| Les saisons sont livrées et désactivées par défaut (expérimental). | Les saisons sont disponibles, mais en développement, et pourraient être envisagées. |

### R25. Les verbes sont réservés
« mesure », « observe », « atteste », « vérifie » pour ce qui a une preuve. « vise », « rend possible », « devrait » pour le reste. « prouve », « démontre », « établit » exigent une preuve nommée dans la même page.

| Juste | Faux |
| :-- | :-- |
| Le déterminisme établit que deux runs identiques suivent la même trajectoire ; le test d'empreinte le vérifie. | Le déterminisme prouve que le monde est scientifique. |

### R26. Ni « société », ni « culture », ni « intelligence », ni « conscience » comme résultat
Ces mots désignent des objets d'interprétation, jamais des produits du moteur. Quand ils servent, la phrase dit qu'il s'agit d'une lecture.

| Juste | Faux |
| :-- | :-- |
| Ce que l'instrument compte, ce sont des groupes, des liens et des dissolutions. Parler de société est une lecture de ces faits. | Le monde a produit une société stable pendant deux mille ticks. |

### R27. Trois états de provenance, jamais deux
Une valeur est mesurée, absente, ou un zéro observé. Le livre ne laisse jamais croire qu'une mesure absente est un zéro.

| Juste | Faux |
| :-- | :-- |
| Aucune décision ne visait un dépôt dans ce profil : la mesure de distance est absente, non nulle. | La distance aux dépôts est de zéro dans ce profil. |

### R28. Une capacité absente se dit absente, avec sa raison
Pas de « bientôt », pas de calendrier, pas de « prochainement ». La raison remplace la date.

| Juste | Faux |
| :-- | :-- |
| Le viewer n'est pas encore une session live : il consomme des messages, il ne pilote pas le monde. | Le viewer live arrivera dans une prochaine version. |

### R29. Une capacité livrée mais désactivée se dit désactivée
Avec la raison de la désactivation, et ce qu'elle changerait si on l'activait.

| Juste | Faux |
| :-- | :-- |
| Les saisons sont livrées et désactivées par défaut, pour préserver la trajectoire de référence. Activées, elles ne modifient que la régénération et des événements. | Les saisons enrichissent le monde. |

### R30. Une image ne prouve rien
Une capture, une animation, un rendu servent à voir. La phrase qui les accompagne le rappelle.

| Juste | Faux |
| :-- | :-- |
| Cette carte de densité montre la convergence au tick 1 800. Elle ne prouve pas qu'elle soit voulue. | La capture montre bien que les agents se rassemblent spontanément. |

### R31. Une absence de détection n'est pas une absence
L'instrument peut ne pas voir. Le livre distingue les deux.

| Juste | Faux |
| :-- | :-- |
| Aucun cycle n'a été mesuré sur cette fenêtre. Cela ne dit pas qu'il n'existe pas. | Aucun cycle n'apparaît : le mécanisme ne fonctionne pas. |

### R32. L'absence de résultat est une information, jamais une gêne
Elle s'écrit comme un fait, à sa place, sans précaution oratoire.

| Juste | Faux |
| :-- | :-- |
| À la date de cette édition, l'expérience n'a pas été conduite. Ce chapitre décrit le protocole et ce qui manque pour l'exécuter. | Nous n'avons malheureusement pas encore pu réaliser les expériences, mais tout est prêt. |

---

## 6. Les chiffres et leur datation

### R33. Un chiffre porte quatre éléments
Sa valeur, sa date, la version du système, et son contexte (profil, graine, effectif, durée). S'il manque un élément, le chiffre ne s'écrit pas.

| Juste | Faux |
| :-- | :-- |
| 67,1 % des décisions d'eau visent le dépôt 1, sur le run de référence (graine 12345, 2 500 ticks, SYNE 0.17.0). | 67,1 % des agents se concentrent sur une seule source. |

### R34. Un chiffre de récit ne côtoie pas un compteur d'état
Les deux ne se lisent pas de la même façon. Les séparer, ou mettre le compteur en annexe.

| Juste | Faux |
| :-- | :-- |
| La calibration ramène la population à son niveau initial sur trois graines. | La calibration ramène la population à son niveau initial, et les suites comptent 813 réussites. |

### R35. Pas de total composite
On n'additionne pas des compteurs pris à des dates différentes, ni des composants différents.

| Juste | Faux |
| :-- | :-- |
| SYNE : 813 réussites au 15 novembre. PRISM : 525 au même jour, dans une autre suite. | Le projet totalise 1 338 tests réussis. |

### R36. Une mesure de campagne porte sa dispersion
Une moyenne sans variance, sans erreur-type ou sans nombre de graines n'est pas une mesure.

| Juste | Faux |
| :-- | :-- |
| Tick médian 431,5 ms, erreur-type 5,15 % sur deux passes : la perception, elle, dépasse 14 %, donc ce poste n'est pas concluant. | Le tick dure 431 ms. |

### R37. Les empreintes s'écrivent en entier, en chasse fixe
Seize caractères hexadécimaux. Une troncature se dit.

| Juste | Faux |
| :-- | :-- |
| Empreinte `855fdc2e1387e8d3`, reproduite deux fois. | Empreinte 855fd… |

### R38. Une valeur par défaut se donne avec sa source
Elle vient d'un fichier de configuration, d'un contrat ou du code. Pas de mémoire.

| Juste | Faux |
| :-- | :-- |
| Le coût de déplacement vaut 0,03 d'énergie par tick (option du moteur, version décrite). | Le déplacement coûte environ 0,03. |

### R39. Un chiffre périmé ne se corrige pas en passant
Il se retire, ou il se date. Une correction déposée dans un corps figé crée une deuxième date dans le livre.

| Juste | Faux |
| :-- | :-- |
| (Édition 2) Les suites comptaient 708 réussites au 4 novembre 2026. | (Édition 1, corrigée) Les suites comptent 708 réussites, puis 813 au 15 novembre. |

### R40. Les nombres s'écrivent comme en français
Espace insécable pour les milliers, virgule décimale, pas plus d'une décimale pour un pourcentage, unité après le nombre.

| Juste | Faux |
| :-- | :-- |
| 1 258 tests, 91,1 % de couverture, 500 unités de côté. | 1258 tests, 91.30% de couverture, 500 unités. |

### R41. Une grandeur approximative se dit approximative
« environ », « de l'ordre de », « à un ordre près ». Jamais un faux chiffre exact.

| Juste | Faux |
| :-- | :-- |
| La reconnexion reprend en environ une demi-seconde. | La reconnexion reprend en 0,48 seconde. |

---

## 7. Les titres et la numérotation

### R42. Numérotation entière et continue
Pas de suffixe alphabétique. Les chapitres 2b, 3b, 4b, 9b de l'édition 1 deviennent des chapitres numérotés.

| Juste | Faux |
| :-- | :-- |
| Chapitre 3. Décomposer la question, terme à terme | Chapitre 2b. Décomposer la question, terme à terme |

### R43. Un titre annonce ce que le chapitre établit
Pas ce qu'on espère, pas une notion vague, pas une question.

| Juste | Faux |
| :-- | :-- |
| Chapitre 21. Ce que les groupes mesurés permettent d'affirmer | Chapitre 21. Les sociétés |

### R44. Une seule interrogation dans tout le livre
La question directrice, avec son point d'interrogation. Les autres titres sont des énoncés.

| Juste | Faux |
| :-- | :-- |
| Chapitre 5. Pourquoi les mondes scriptés ne peuvent pas répondre | Chapitre 5. Les mondes scriptés peuvent-ils répondre ? |

### R45. La forme longue est limitée
« N. Sujet : ce qu'il établit » est autorisé pour un titre sur trois au plus. Au-delà, le livre devient un sommaire de phrases.

| Juste | Faux |
| :-- | :-- |
| Chapitre 9. La boucle de simulation | Chapitre 9. La boucle de simulation : le tick, l'ordre causal, l'ordonnanceur, le niveau de détail, et pourquoi cela compte pour la question |

### R46. Casse et composants
Majuscule au premier mot seulement. Les acronymes de composants restent en capitales, uniformément : **LIVEX**, **SYNE**, **ECHOS**, **PRISM**, **PRISM-LDK**.

| Juste | Faux |
| :-- | :-- |
| Le Launcher archive la campagne, et ECHOS la mesure. | Le launcher archive la campagne, et Echos la mesure. |

### R47. Pas d'indication de chantier dans un titre
Ni « à créer », ni « provisoire », ni « brouillon », ni « à réécrire ».

| Juste | Faux |
| :-- | :-- |
| Chapitre 24. Le monde en production | Chapitre 10b. Le monde en production (à créer) |

### R48. Les sections portent un numéro et un titre court
Deux niveaux au plus dans le corps : `## N.N` et `### Titre court`. Pas de quatrième niveau.

| Juste | Faux |
| :-- | :-- |
| ## 12.3 Les territoires | ## 12.3.1 Définition du territoire considéré comme objet social mesuré |

---

## 8. La longueur et le rythme

### R49. Un chapitre fait 2 500 à 5 000 mots
Cible : 3 500. En dessous, le chapitre est une page de documentation. Au-dessus, c'est deux chapitres.

| Juste | Faux |
| :-- | :-- |
| Chapitre de 3 400 mots, six sections. | Chapitre de 561 mots (installateur, édition 1) : c'est une page de documentation, pas un chapitre. |

### R50. Le découpage suit l'argument, pas un compte
Une section porte une idée et va jusqu'au bout de cette idée. Le nombre de sections n'est pas plafonné : il suit ce que le chapitre démontre. Une section qui devient trop longue pour être lue d'un trait se coupe, à l'endroit où l'argument change de question. Ordre de grandeur, sans valeur imposée : la plupart des sections du livre tiennent entre 150 et 500 mots, et quelques-unes tiennent en un paragraphe.

| Juste | Faux |
| :-- | :-- |
| Un chapitre de 2 650 mots en huit sections, dont trois de moins de 200 mots : chaque section porte une étape de la démonstration. | Un chapitre coupé en huit sections égales, dont deux séparent une idée de sa conséquence pour équilibrer les longueurs. |

**Correction du 12 décembre 2026.** Cette règle portait deux plafonds qui ne pouvaient pas être vrais ensemble : 900 mots dans son titre, 1 200 dans son texte. Elle imposait aussi huit sections au plus. Le livre l'a démentie : 116 sections sur 225 font moins de 300 mots, et un chapitre de 2 650 mots coupé en huit sections donne 330 mots de moyenne. Une longueur de section ne peut pas tenir sur un livre dont les sections suivent l'argument. La règle est remplacée, pas corrigée : le découpage suit le raisonnement, et le nombre de sections n'est pas plafonné.

### R51. Un paragraphe fait trois à six phrases
Un paragraphe, une idée. Les paragraphes de dix phrases se coupent.

| Juste | Faux |
| :-- | :-- |
| Deux paragraphes : le constat, puis sa limite. | Un paragraphe de douze phrases qui contient le constat, la limite, l'exemple et la transition. |

### R52. Une phrase fait vingt-cinq mots en moyenne
Quarante mots au maximum. Au-delà, on coupe.

| Juste | Faux |
| :-- | :-- |
| Le monde est fini. On y bute. C'est ce qui force la cohabitation, donc les rencontres. | Le monde étant fini et borné par un clamp, et cette finitude n'étant pas une limite technique mais un choix, il en résulte une pression de cohabitation qui produit les rencontres dont naîtront les structures collectives que le livre examine ensuite. |

### R53. Un chapitre, une question, une démonstration, une limite
Trois sections au minimum, dans cet ordre : ce que le chapitre demande, ce qu'il montre, ce qu'il ne montre pas.

| Juste | Faux |
| :-- | :-- |
| Le chapitre demande comment le monde contraint. Il montre quatre réserves. Il conclut qu'une contrainte n'est pas un ordre. | Le chapitre raconte le monde, la cognition, la boucle et la persistance. |

### R54. Une seule clôture par chapitre, en deux paragraphes, 150 mots au plus
Un paragraphe sur l'apport, un sur la limite. Pas de troisième synthèse, pas de bloc séparé.

| Juste | Faux |
| :-- | :-- |
| « Ce qu'il apporte » (2 phrases). « Ce qu'il ne permet pas de conclure » (3 puces courtes). | Un bloc « pourquoi ce chapitre importe », puis un « ce que ce chapitre apporte », puis un « ce qu'il ne permet pas de conclure ». |

### R55. Pas de rappel de méthode à chaque section
La méthode a son chapitre. Elle revient quand un mécanisme l'exige, pas comme précaution.

| Juste | Faux |
| :-- | :-- |
| Cette valeur est un défaut du moteur à la version décrite. | Rappelons une fois encore que le code prime et que tout chiffre doit être daté, comme le veut la méthode du projet. |

---

## 9. Les encadrés

### R56. Quatre encadrés, quatre usages, aucun autre
Chaque type a un rôle fixe et une forme fixe. Un encadré n'est jamais du contenu principal déguisé.

| Type | Usage | Longueur |
| :-- | :-- | :-- |
| **Repère de version** | en tête de chapitre, quand le chapitre décrit un état historique | 3 lignes |
| **Instantané daté** | ce que le chapitre affirmait à la date de l'édition, quand le dépôt a bougé depuis | 4 lignes |
| **Note de conformité** | l'accord entre le chapitre et le code, à une date, avec les tests qui le constatent | 10 lignes |
| **Avertissement de méthode** | une règle de lecture qui évite une erreur d'interprétation | 5 lignes |
| Juste | Faux |
| :-- | :-- |
| Un avertissement de méthode en tête du chapitre des métriques, quatre lignes, daté. | Un encadré sans type, sans date, qui corrige un paragraphe et en annonce un autre. |

### R57. L'encadré annonce son type et sa date
Première ligne : le type en gras. Deuxième ou dernière ligne : la date.

| Juste | Faux |
| :-- | :-- |
| **Repère de version.** Ce chapitre décrit le monde de SYNE 0.17.0, utilisé en mode autonome V1. | Note : ce chapitre est un peu ancien. |

### R58. Un encadré par section au plus, et il ne remplace pas un paragraphe
S'il faut deux encadrés pour tenir une idée, l'idée appartient au corps du texte.

| Juste | Faux |
| :-- | :-- |
| Un repère de version en tête de chapitre, puis du texte. | Trois encadrés dans la même section, chacun corrigeant le précédent. |

---

## 10. Les schémas

### R59. Un schéma montre une structure ou un flux, jamais une preuve
La légende dit ce qu'il montre, et ce qu'il ne montre pas.

| Juste | Faux |
| :-- | :-- |
| Figure 4. La boucle couplée : commandes, observations, application aux croyances. Elle ne montre pas la répartition des coûts par étape. | Figure 4. La boucle couplée, qui démontre la viabilité de l'architecture. |

### R60. Les libellés sont sans accents
Contrainte de rendu Mermaid : les libellés de nœuds restent en ASCII. Les accents sont dans la légende, qui est en français.

| Juste | Faux |
| :-- | :-- |
| `A["reserves partagees"]` avec, en légende, « les réserves partagées ». | `A["reserves partagées"]` |

### R61. Un schéma par chapitre, deux pour un chapitre d'architecture
Un schéma qui ne se lit pas en dix secondes est un schéma raté.

| Juste | Faux |
| :-- | :-- |
| Un schéma de flux par chapitre, quatre dans le chapitre d'architecture. | Quarante-deux schémas dans le livre, dont deux par chapitre technique. |

### R62. Les traits ont un sens fixe
Trait plein : capacité livrée. Trait pointillé : capacité incomplète ou dévelopment. Le sens est rappelé en légende à chaque figure, pas seulement une fois dans le livre.

| Juste | Faux |
| :-- | :-- |
| « Trait pointillé : raccordement incomplet à cette date. » | Aucune légende ; le lecteur devine. |

### R63. Pas de capture d'écran comme argument
Une capture illustre un état de l'interface, avec sa version. Elle ne prouve jamais un comportement.

| Juste | Faux |
| :-- | :-- |
| Viewer, session du 15 novembre 2026 : le monde reste au tick -1 jusqu'à Play. | La capture montre que le viewer fonctionne. |

---

## 11. Les tableaux

### R64. Un tableau pour comparer, pas pour ranger
Trois colonnes utiles, sept lignes au plus dans le corps. Au-delà, le tableau va en annexe.

| Juste | Faux |
| :-- | :-- |
| Un tableau de comparaison « avant calibration / après calibration », quatre lignes. | Un tableau de dix-huit paramètres au milieu d'un chapitre narratif. |

### R65. Chaque colonne a un titre qui dit son unité
Pas de colonne « valeur » sans unité ni date.

| Juste | Faux |
| :-- | :-- |
| Régénération par tick, en unités | Valeur |

### R66. Un tableau ne remplace pas une phrase
Le texte dit ce que le tableau établit, avant ou après.

| Juste | Faux |
| :-- | :-- |
| L'eau manque avant la nourriture : sa régénération est deux fois plus lente. (Tableau des réserves.) | Voir le tableau ci-dessous. |

---

## 12. Les notes et les renvois

### R67. Pas de note de bas de page
Le livre est en Markdown. Une précision qui ne tient pas dans la phrase devient un encadré typé, ou disparaît.

| Juste | Faux |
| :-- | :-- |
| **Avertissement de méthode.** Ce chiffre vient d'un profil localisé, non du profil global. | ¹ Voir la note 12. |

### R68. Un renvoi interne se fait par chapitre et section, pas par chemin
Le livre ne renvoie pas à un fichier du dépôt dans son corps.

| Juste | Faux |
| :-- | :-- |
| Le détail du contrat figure au chapitre 16 et à l'annexe A. | Le détail figure dans `../governance/LIVEX-CURRENT-STATUS.md`. |

### R69. Les sources du dépôt vont dans une annexe de provenance
Une annexe unique liste, par chapitre, les documents du dépôt consultés et leur date. C'est là que vivent les chemins.

| Juste | Faux |
| :-- | :-- |
| Annexe I. Provenance : chapitre 17, `docs/echos/METRICS_DICTIONARY.md`, consulté le 12 décembre 2026. | Un lien de dépôt au milieu de chaque phrase. |

### R70. Une référence à un document interne se date
Un document interne change. La date le rend citable.

| Juste | Faux |
| :-- | :-- |
| Selon le rapport G5, daté du 14 novembre 2026. | Selon le rapport G5. |

---

## 13. Remerciements et bibliographie

### R71. Les remerciements nomment, et disent quoi
Cent cinquante mots au plus. Une personne, un apport. Pas de liste de remerciements vagues, pas de remerciement à des entités.

| Juste | Faux |
| :-- | :-- |
| À X, qui a relu le chapitre des métriques et signalé une confusion entre émission et réception. | À tous ceux qui ont cru en ce projet. |

### R72. Les remerciements disent aussi ce que le livre doit à ses contradicteurs
Un projet seul se trompe plus longtemps. Le livre nomme qui l'a contredit utilement.

| Juste | Faux |
| :-- | :-- |
| À Y, dont l'objection sur la surinterprétation du score a conduit à la définition à cinq critères. | Merci à tous pour votre soutien. |

### R73. Une référence bibliographique porte sa dette
Auteur, année, titre, puis une phrase qui dit ce que le projet en a pris. Pas de bibliographie décorative.

| Juste | Faux |
| :-- | :-- |
| Epstein et Axtell (1996), *Sugarscape*. Dette : la preuve qu'un environnement contraint suffit à faire naître du social. | Epstein, J. et Axtell, R. (1996). *Sugarscape*. |

### R74. Toute référence citée dans le corps figure en bibliographie, et l'inverse
Pas de référence orpheline, pas de citation sans entrée.

| Juste | Faux |
| :-- | :-- |
| Six lignées citées au chapitre 5, six sections en bibliographie. | Une bibliographie de dix sections, et deux auteurs cités dans le corps qui n'y figurent pas. |

### R75. Aucune référence ne sert de preuve
Une source situe, elle ne valide pas. La phrase qui introduit la bibliographie le dit, et le livre ne s'en écarte jamais.

| Juste | Faux |
| :-- | :-- |
| La référence à *Sugarscape* situe le projet, elle ne valide pas ses résultats. | Comme l'ont montré Epstein et Axtell, les structures sociales émergent. |

### R76. Les outils ne sont pas des références
.NET, Unreal, FastAPI, SQLite sont des instruments. Ils se nomment dans le texte, avec leur version quand elle compte, pas dans la bibliographie.

| Juste | Faux |
| :-- | :-- |
| Le moteur est écrit en C# sur .NET, SDK épinglé à la version 10.0.400. | [1] Microsoft .NET. *Documentation officielle*. |

---

## 14. Les versions du livre et la date d'édition

### R77. Une édition a un numéro entier et une date
Format : « Édition 2, arrêtée au 1er mars 2027 ». Jamais « v2.1 », jamais « édition révisée ».

| Juste | Faux |
| :-- | :-- |
| Édition 2, arrêtée au 1er mars 2027. | Édition 2 révisée, mise à jour au 15 novembre 2026. |

### R78. L'en-tête d'édition est le même dans les 42 fichiers
Trois lignes, en tête de fichier, avant le titre : édition, date, règle de priorité du dépôt.

| Juste | Faux |
| :-- | :-- |
| Trois lignes identiques partout. | Six fichiers avec un bandeau, cinq avec un « mise à jour », cinquante-quatre sans rien. |

### R79. Ce qui déclenche une édition
Deux cas : la livraison d'une version majeure du système décrit, ou une année écoulée. Rien d'autre.

| Juste | Faux |
| :-- | :-- |
| Une édition par livraison majeure, et une par an au maximum. | Une édition à chaque lot documentaire. |

### R80. Ce qui ne déclenche pas une édition
Une correction de chiffre, un renommage, une amélioration de phrase. Cela va au registre.

| Juste | Faux |
| :-- | :-- |
| Le renommage « score » vers « indice » est enregistré pour l'édition 3. | Le renommage a été appliqué dans le corps de l'édition 2 déjà publiée. |

### R81. Le journal des éditions est un tableau unique
Date, version du système décrite, ce qui a changé de cadre. Une ligne par édition.

| Juste | Faux |
| :-- | :-- |
| `Édition 2 | 12 décembre 2026 | host 2.0.0-preview.1 | la V1 devient une histoire, la V2 devient le présent` | Trois paragraphes d'historique dispersés dans les liminaires. |

### R82. Une édition close est archivée, jamais supprimée
L'édition 1 reste lisible en l'état, dans `archive/`. Un lecteur doit pouvoir lire ce que le projet affirmait au 4 novembre 2026.

| Juste | Faux |
| :-- | :-- |
| `archive/` contient l'édition 1 intégrale, datée. | L'édition 1 est supprimée, ses meilleurs passages repris dans l'édition 2. |

### R83. La date de l'édition figure dans le texte, pas seulement dans les métadonnées
Un lecteur qui imprime le livre doit lire la date.

| Juste | Faux |
| :-- | :-- |
| Avant-propos : « Cette édition est arrêtée au 12 décembre 2026. » | La date figure dans l'en-tête du fichier et dans l'historique Git. |

---

## 15. Contrôle avant livraison d'une édition

Douze vérifications, dans cet ordre. Une seule réponse « non » bloque la livraison.

| # | Vérification | Critère |
| --: | :-- | :-- |
| 1 | Une seule date d'édition dans tout le livre | recherche de « mise à jour au » : zéro occurrence |
| 2 | Une seule version du système par composant | aucune version contradictoire entre deux fichiers |
| 3 | Aucun chiffre postérieur à la date | contrôle par recherche de dates |
| 4 | Chaque chiffre porteur de conséquence a sa source | audit par chapitre |
| 5 | Aucun compteur de tests dans le corps | zéro, sauf comme fait daté de campagne |
| 6 | Un seul porteur de voix, le « je » | zéro « nous », zéro « on » d'auteur, zéro « le livre » sujet (R18 à R22) |
| 7 | Titres conformes à R42 à R47 | numérotation continue, pas de suffixe, une interrogation |
| 8 | Longueurs conformes à R49 à R54 | chapitres entre 2 500 et 5 000 mots |
| 9 | Chaque encadré est typé et daté | R57 |
| 10 | Chaque schéma a sa légende et son « ce qu'il ne montre pas » | R59 |
| 11 | Bibliographie et remerciements conformes | R71 à R76 |
| 12 | Journal des éditions à jour | une ligne pour l'édition livrée |

---

## 16. Trois décisions prises par le propriétaire

Le 12 décembre 2026, Donovan a tranché les trois questions que la charte laissait ouvertes. Elles changent le livre, pas seulement son style. La rédaction suit ces décisions sans exception, et une règle qui les contredirait serait corrigée, pas contournée.

### Q1. Un seul porteur : le « je »

**Décision.** Le porteur est le « je », d'un bout à l'autre. L'auteur assume le livre à la première personne.

**Raison du propriétaire.** C'est sa voix, et il assume ce qu'elle dit. Un livre écrit à plusieurs voix ne dit plus qui a décidé quoi.

**Conséquence dans le texte.** La question directrice garde sa forme d'origine, citée mot pour mot, « peut-on » compris (R21, exception). R18 s'applique au « je », sans exception : plus de « nous » (R20), plus de « on » (R21), plus de « le livre » comme sujet (R22). Les 44 chapitres repris de l'édition 1 passent par une reprise de voix, chapitre par chapitre, avant d'entrer dans l'édition 2.

### Q2. L'absence de résultat s'annonce à la fin, au chapitre des résultats

**Décision.** Le constat d'absence figure au chapitre des résultats (chapitre 25), jamais dans l'avant-propos.

**Raison du propriétaire.** Le résultat évolue au fil du projet : ce n'est qu'un constat au moment de l'édition. L'annoncer au début ferait perdre l'intérêt au lecteur. Placé à la fin, il garde le lecteur intéressé, donne envie de suivre l'évolution, et crée du suspense sur des résultats qui pourraient finir par être validés.

**Conséquence dans le texte.** Si l'absence n'est pas dite tôt, rien ne doit être promis tôt. Aucune phrase de l'avant-propos ni des premiers chapitres ne laisse entendre qu'une découverte arrive : R28 reste entier, et le suspense porte sur le dispositif et la méthode, jamais sur une annonce implicite de résultat. La phrase exacte de R32, « À la date de cette édition, l'expérience n'a pas été conduite », figure telle quelle au chapitre 25, et à sa place.

### Q3. Neuf annexes, uniquement ce qui sert le livre

**Décision.** L'option B. Le livre garde neuf annexes et renvoie le reste au dépôt : les paramètres, les schémas détaillés et les benchmarks passent par l'annexe de provenance (R69).

**Raison du propriétaire.** Une annexe qui ne sert pas le récit alourdit le livre et périme avec le dépôt.

**Conséquence dans le texte.** Chaque annexe a un état daté, aucune ne recopie une valeur sans date (R38), et l'annexe de provenance existe et donne, par chapitre, le document consulté et sa date (R69). La liste des neuf annexes et leurs cibles de longueur vivent dans `EDITION-2-PLAN.md` § 3.

---

## 17. Ce qui reste ouvert après validation

La charte ne dit pas quel chapitre raconte quoi. C'est le rôle du plan (`EDITION-2-PLAN.md`). Elle ne dit pas non plus quels faits sont vrais : c'est le rôle de la documentation du dépôt. Elle dit comment écrire, et comment ne pas mentir en écrivant.

---

## 18. Le livre imprimé

**Ajout du 12 décembre 2026, décision du propriétaire.** La monographie est destinée au papier : elle sera rédigée, mise en page et imprimée comme un livre. Les règles suivantes découlent de cette destination, et elles s'appliquent à partir de maintenant. Elles ne remplacent pas les règles précédentes : elles les rendent vérifiables sur une page imprimée.

La règle qui les résume : **le livre doit se tenir seul entre deux couvertures**. Ce qui vit à l'écran reste dans la documentation du dépôt.

**Numérotation corrigée le 12 décembre 2026.** Les onze règles qui suivent portaient les numéros R78 à R88, déjà employés par la section 14 : un numéro ne pouvait plus trancher un désaccord, contrairement à la règle 0. Elles prennent donc les numéros R89 à R99, et la section 14 garde les siens.

### R89. Format, marges et miroir de page

Format livre de 15,6 × 23,4 cm, marges de 2,2 cm côté reliure, 1,8 cm côté extérieur, 2,0 cm en tête et 2,2 cm en pied. La marge de reliure est plus large parce que la couture mange la page. Aucun texte ne descend dans la marge.

| Juste | Faux |
| :-- | :-- |
| Un bloc de texte de 11,6 cm de large, marge intérieure réservée à la reliure. | Un texte pleine page qui disparaît dans la couture. |

### R90. Longueur de ligne tenable

Entre 60 et 75 signes par ligne. Une ligne plus longue fatigue l'œil ; une ligne plus courte hache les phrases. Un tableau qui dépasse la largeur du miroir se coupe en deux tableaux ou passe en annexe.

| Juste | Faux |
| :-- | :-- |
| Des paragraphes de 65 signes, sur une seule colonne. | Un tableau de neuf colonnes réduit à 6 points pour tenir en page. |

### R91. Aucun renvoi qui n'existe qu'à l'écran

Interdits dans le livre : « cliquez », « voir le lien ci-dessus », « ci-dessous en ligne », une adresse web présentée comme un bouton, et une référence qui suppose une infobulle. Un renvoi se fait par chapitre, section ou annexe.

| Juste | Faux |
| :-- | :-- |
| Le détail du contrat figure à l'annexe A, section A.4. | Cliquez sur le lien du contrat pour voir les règles de compatibilité. |

### R92. Les adresses de dépôt vivent dans l'annexe de provenance

Un chemin de fichier n'apparaît que dans l'annexe I, en texte, jamais comme lien. Un livre imprimé ne peut pas suivre un lien ; il peut citer une adresse stable et sa date.

| Juste | Faux |
| :-- | :-- |
| Annexe I. `docs/echos/METRICS_DICTIONARY.md`, consulté le 12 décembre 2026. | Voir https://… pour la liste des métriques. |

### R93. Schémas lisibles en noir et blanc

Un schéma doit rester lisible sans couleur : la couleur ne porte jamais un sens à elle seule. Traits différenciés par leur forme, libellés à 8 points au moins, épaisseur de trait à 0,5 point au moins, contraste suffisant pour une impression en niveaux de gris.

| Juste | Faux |
| :-- | :-- |
| Trait plein pour une capacité livrée, trait pointillé pour une capacité incomplète, rappelés en légende. | Une différence de rouge et de vert pour distinguer deux flux. |

### R94. Table des matières et pagination pensées pour le volume

Table des matières à deux niveaux : parties et chapitres. Liminaires paginés en chiffres romains, corps en chiffres arabes à partir du chapitre 1. Chaque chapitre commence en page impaire. Aucune section ne s'ouvre en bas de page sans au moins trois lignes de texte derrière elle.

| Juste | Faux |
| :-- | :-- |
| Chapitre 12 en page 187, section 12.1 en page 188. | Un titre de chapitre en dernière ligne d'une page, texte à la suivante. |

### R95. Les notes ne dépendent d'aucune infobulle

Pas de note conditionnée à un survol, pas d'infobulle, pas de note de bas de page (R67). Une précision qui ne tient pas dans la phrase devient un encadré typé et daté (R57), ou une entrée d'annexe. Une note qui exigerait un écran n'est pas une note.

| Juste | Faux |
| :-- | :-- |
| **Avertissement de méthode.** Ce chiffre vient d'un profil localisé, non du profil global. | (i) Survolez l'icône pour lire la réserve. |

### R96. Tableaux et unités sur papier

Chaque colonne porte son unité et sa date (R65). Un tableau du corps ne dépasse pas sept lignes et trois colonnes utiles (R64) ; au-delà, il va en annexe. Une ligne de tableau ne se coupe pas entre deux pages : l'en-tête se répète.

| Juste | Faux |
| :-- | :-- |
| Quatre lignes de comparaison, en-tête répété sur la page suivante. | Un tableau de dix-huit paramètres au milieu d'un chapitre, coupé par la reliure. |

### R97. Le livre se comprend sans le dépôt

Aucune phrase ne fait dépendre la compréhension d'un document non imprimé. Le dépôt sert à vérifier, pas à compléter. Un renvoi au dépôt est une provenance, jamais une condition de lecture.

| Juste | Faux |
| :-- | :-- |
| Les règles de compatibilité sont données à l'annexe A ; le contrat du composant les détaille. | Les règles de compatibilité sont dans le fichier des contrats. |

### R98. Épreuve sur page imprimée

Avant livraison, le texte est relu sur une page imprimée, pas seulement à l'écran : coupures de mots, lignes veuves et orphelines, titres isolés, tableaux coupés, schémas illisibles en niveaux de gris. Une épreuve qui n'a pas été faite n'est pas une épreuve.

| Juste | Faux |
| :-- | :-- |
| Épreuve du chapitre 17 sur papier, annotations sur les coupures fautives. | Relecture à l'écran, validation au format PDF. |

### R99. Ce qui vit à l'écran reste au dépôt

Tout ce qui dépend d'un écran — captures d'interface, liens, outils interactifs, valeurs de configuration — vit dans la documentation du dépôt et n'entre pas dans le livre. Une capture peut illustrer un état, avec sa version (R63) ; elle ne remplace jamais une phrase.

| Juste | Faux |
| :-- | :-- |
| Le visualiseur affiche une carte du monde ; la légende dit ce qu'elle ne montre pas. | Une capture d'écran cliquable renvoyant à la démonstration en ligne. |
