# Plan de la prochaine édition — table des matières et état de préparation

**Objet** : la table des matières proposée pour l'édition 2, avec l'objectif, la longueur cible, les sources et l'état de préparation de chaque chapitre.
**Base** : `EDITION-2-CARTOGRAPHIE.md` et `EDITION-2-ANALYSE.md`.
**Règle** : ce plan organise le travail. Il n'écrit aucun chapitre. La charte (`EDITION-2-CHARTE-D-ECRITURE.md`) est validée depuis le 12 décembre 2026, et ses trois décisions du § 16 sont appliquées ici.
**Cible** : 28 chapitres, environ 100 000 mots, 4 liminaires, 9 annexes. L'édition 1 comptait 49 unités de chapitre pour 116 000 mots.

---

## 1. Ce que change ce plan

| Point | Édition 1 | Édition 2 | Raison |
| :-- | :-- | :-- | :-- |
| Unités de chapitre | 49, dont 4 ouvertures de partie | 28, sans ouverture de partie | une ouverture de partie redisait le plan ; le chapitre 1 de partie suffit |
| Chapitres à suffixe `b` | 4 (2b, 3b, 4b, 9b) | 0 | numérotation continue (R42) |
| Annexes | 12, 15 000 mots | 9, 10 600 mots | paramètres, schémas détaillés, benchmarks et feuille de route retournent au dépôt |
| Poids de SYNE et ECHOS | 47 % du livre | 35 % | le monde appartient à PRISM depuis la V2 |
| Chapitres à créer | 0 | 2 | le monde en production, l'état réel des expériences |
| Ouvertures de partie | 4 fichiers de 50 à 100 lignes | 4 paragraphes dans le premier chapitre de la partie | supprime un doublon de plan |

Trois choix structurent le plan.

1. **La V1 devient une histoire, la V2 devient le présent.** Un seul chapitre raconte PRISM V1 et Unreal, en fin de partie composants, comme un repère. Tout le reste décrit la V2.
2. **Le monde et la décision se séparent nettement.** PRISM porte le monde, SYNE porte la cognition. L'édition 1 décrivait le monde dans SYNE, ce qui n'est plus vrai et ce qui périme le chapitre.
3. **Les preuves ont leur partie.** Quatre chapitres, dans cet ordre : intégration, déterminisme, campagnes, état réel des expériences. L'édition 1 mêlait les résultats, les campagnes et les limites dans trois chapitres de tonalité différente.

---

## 2. Table des matières proposée

**Longueurs.** Le plancher est de 2 500 mots par chapitre, et la cible de 3 000 quand la matière existe (charte R49 à R54, décision du 12 décembre 2026). Aucun chapitre n'est gonflé pour atteindre un chiffre : 2 500 mots pleins valent mieux que 3 500 avec du souffle. Un chapitre qui dépasse 5 000 mots est deux chapitres.

Légende des états :

- **prêt** : le texte de l'édition 1 tient, avec des corrections ponctuelles.
- **source prête** : le chapitre est à écrire, mais toutes ses sources existent et sont datées.
- **brouillon** : un brouillon existe dans `edition-2/`.
- **à réécrire** : le cadre du chapitre est faux.
- **à créer** : le chapitre n'existe pas.
- **en attente** : le chapitre ne peut pas être écrit avant un fait extérieur (revue, livraison).

### Liminaires

| # | Chapitre | Objectif en une phrase | Longueur cible | Sources | État |
| --: | :-- | :-- | --: | :-- | :-- |
| — | Note de l'auteur | Dire d'où vient la question, en une page, sans raconter le projet deux fois. | 900 | `00-NOTE-AUTEUR.md`, `docs/presentation/VISION.md` | prêt, à raccourcir |
| — | Avant-propos | Poser la promesse de lecture, la date de l'édition et ce que le livre ne promet pas. | 2 000 | `00-AVANT-PROPOS.md`, `docs/presentation/PROMESSES-ET-LIMITES.md` | à réécrire (doublon avec la note, état daté) |
| — | Conventions de lecture | Fixer le vocabulaire, les cinq statuts, la typographie et la charpente d'un chapitre. | 1 200 | `00-CONVENTIONS.md`, `docs/presentation/GLOSSARY.md` | prêt, à compléter |
| — | Journal des éditions | Donner, en un tableau, la date et le cadre de chaque édition. | 200 | ce plan, `EDITION-2-PREPARATION.md` | à créer |

### Partie I — La question et ses fondements (17 000 mots)

| # | Chapitre | Objectif en une phrase | Longueur cible | Sources | État |
| --: | :-- | :-- | --: | :-- | :-- |
| 1 | La question qui exige un monde | Montrer pourquoi la question directrice ne se tranche pas en discutant, et pourquoi elle exige un objet construit. | 3 000 | `01-introduction.md`, `docs/presentation/VISION.md` | prêt |
| 2 | Pourquoi les mondes scriptés ne peuvent pas répondre | Établir les quatre limites qui justifient le projet, et les sept principes qui en découlent. | 3 000 | `02-contexte-philosophie.md`, `03-fondements.md` (principes) | prêt |
| 3 | Décomposer la question, terme à terme | Traduire chaque mot de la question en exigences testables, et dire ce qui est construit. | 3 000 | `02b-question-decomposee.md`, `docs/experiments/E1-COLONIES.md` | prêt |
| 4 | Six lignées, six dettes | Situer le projet dans six traditions, et nommer ce que chacune lui a laissé, y compris ses limites. | 3 000 | `03-fondements.md` + `03b-concepts-references.md` (fusion), `16-bibliographie.md` | prêt, à fusionner |
| 5 | La méthode : ne croire que ce qui se rejoue | Expliquer pourquoi le code prime, comment le déterminisme rend la comparaison possible, et ce qu'un test prouve. | 3 000 | `04-approche-methodologique.md`, `docs/CI_CD.md`, `docs/LIRE-UNE-MESURE.md`, `docs/RECETTE-LECTURE-A-FROID.md` | à réécrire (retirer les compteurs de tests) |

### Partie II — Le monde et la décision (26 500 mots)

| # | Chapitre | Objectif en une phrase | Longueur cible | Sources | État |
| --: | :-- | :-- | --: | :-- | :-- |
| 6 | Quatre responsabilités, quatre interdits | Montrer que la découpe du projet n'est pas une commodité d'ingénierie, mais une protection contre quatre tricheries. | 3 000 | `04b-projet-vision-architecture.md`, `edition-2/04b-projet-vision-architecture.md`, `docs/ARCHITECTURE.md`, `docs/prism/RESPONSIBILITIES.md` | brouillon |
| 7 | Le retrait d'Unreal : récit d'une décision | Garder la trace de l'architecture Unreal de la V1, comme fait historique daté. | 2 000 | `07-prism/01` à `04`, `docs/prism/archive/` | prêt, à condenser |
| 8 | Le monde et son métabolisme | Décrire un espace où les positions ont des conséquences, et distinguer le monde SYNE historique du monde PRISM actuel. | 3 000 | `05-syne/01-monde-et-moteur.md`, `docs/prism/WORLD_GENERATION.md`, `docs/prism/CONTENT_SPEC.md` | à réécrire |
| 9 | La décision d'un agent, de la perception à l'action | Dérouler un calcul complet, chiffre par chiffre, jusqu'à l'action choisie. | 3 000 | `05-syne/02-agents-cognition.md`, `05-syne/11-perception-memoire-et-croyances.md`, `05-syne/12-la-formule-dutilite-et-le-risque.md`, `docs/syne/COGNITIVE_ARCHITECTURE.md` | prêt, à assembler |
| 10 | Ce qui fait qu'un agent n'est pas un autre | Montrer comment huit traits et six besoins produisent des trajectoires singulières à partir de règles communes. | 3 000 | `05-syne/09-traits-et-temperaments.md`, `05-syne/10-besoins-seuils-et-derive.md` | prêt |
| 11 | Groupes, confiance et communication | Décrire les structures collectives et la parole qui les relie, sans jamais les prescrire. | 3 000 | `05-syne/07-systemes-collectifs.md`, `05-syne/08-communication.md`, `docs/syne/SOCIAL_NETWORK.md`, `docs/reviews/REV-02`, `REV-44` | prêt, à fusionner |
| 12 | La boucle, l'ordre causal et la reprise exacte | Montrer pourquoi l'ordre des étapes est ce qui rend la trajectoire reproductible, et comment un run reprend sans rupture. | 3 000 | `05-syne/03-boucle-simulation.md`, `05-syne/04-persistance.md`, `docs/syne/SIMULATION_LOOP.md`, `PERSISTENCE.md`, `TICK_QUANTITIES.md` | prêt, à fusionner |

### Partie III — Simuler, observer, archiver (28 000 mots)

| # | Chapitre | Objectif en une phrase | Longueur cible | Sources | État |
| --: | :-- | :-- | --: | :-- | :-- |
| 13 | PRISM V2 : le monde autoritaire | Décrire un monde physique qui appartient au moteur, et une cognition qui le reçoit par contrat. | 3 000 | `07-prism/05-prism-v2.md`, `edition-2/07-prism/05-prism-v2.md`, `docs/prism/ARCHITECTURE.md`, `API_CONTRACTS-2.0.0.md`, `DETERMINISM.md` | brouillon |
| 14 | Les contrats : ce que le monde dit aux autres | Décrire ce qu'un monde publie, sous quel contrat, et à quelles conditions ce contrat peut changer. | 3 000 | `05-syne/05-contrats.md`, `docs/syne/API_CONTRACTS.md`, `docs/prism/CONTRAT-VERSIONS.md` | à réécrire |
| 15 | Voir sans décider | Montrer que le rendu est un client, comment il se cadence, et ce qu'il ne peut pas faire. | 2 500 | `07-prism/04-flux-de-donnees-et-rendu.md`, `docs/prism/RENDERING_SPEC.md`, `docs/prism/G2-REPORT.md` | à réécrire |
| 16 | Le monde en production | Raconter les territoires, le journal du monde, la chaîne de fabrication et la récolte de pierre comme contraintes qui se voient dans les décisions. | 3 000 | `docs/prism/CONTENT_SPEC.md`, `ASSETS.md`, `DETERMINISM.md`, `docs/reviews/REV-43-*`, `REV-44`, `REV-47` | à créer |
| 17 | ECHOS : observer sans toucher | Montrer un observatoire qui mesure en aval, publie ses trous, et ne modifie jamais le monde. | 3 000 | `06-echos/01-architecture.md`, `06-echos/03-analyse-causale.md`, `06-echos/04-api.md`, `docs/echos/ARCHITECTURE.md`, `CAUSAL_ANALYSIS.md`, `LIMITATIONS.md` | à réécrire |
| 18 | Les métriques et l'indice d'émergence | Décrire sept familles de métriques, un indice composite et sa provenance, en refusant d'en faire une preuve. | 3 000 | `06-echos/02-metriques.md`, `05`, `06`, `07`, `08`, `docs/echos/METRICS_SPEC.md`, `EMERGENCE_INDICATORS.md`, `DYNAMIC_VIABILITY_INDEX.md` | à réécrire (renommage, fusion du DVI) |
| 19 | Le Launcher : orchestrer sans relayer | Montrer comment deux générations de session sont pilotées, supervisées et arrêtées, sans passer sur le chemin des données. | 3 000 | `08-launcher/01-orchestration.md`, `03-observabilite-et-supervision.md`, `edition-2/08-launcher/01-orchestration.md`, `docs/launcher/ARCHITECTURE.md`, `OBSERVABILITY.md` | brouillon |
| 20 | Sceller pour rejouer | Décrire le paquet `.livexp`, son manifeste, son scellement et ce qu'un paquet garantit. | 2 500 | `08-launcher/02-campagnes-livexp.md`, `04-paquet-flux-et-reseau.md`, `docs/launcher/PACKAGE_FORMAT.md`, `PACKAGING.md`, `NETWORK.md` | à réécrire |
| 21 | Distribuer sans promettre | Décrire un installateur qui installe un état livré, refuse l'ambiguïté et ne promet rien. | 2 000 | `09-installer.md`, `09b-installer-exigences-et-parcours.md`, `docs/installer/SPECIFICATION.md`, `COMPONENTS.md`, `installer/build/components.json` | à réécrire (fusion des deux chapitres) |

### Partie IV — Preuves, pratiques et limites (20 500 mots)

| # | Chapitre | Objectif en une phrase | Longueur cible | Sources | État |
| --: | :-- | :-- | --: | :-- | :-- |
| 22 | Intégrer deux moteurs sans confondre leurs rôles | Décrire la boucle couplée réellement livrée, du contrat au write-back des croyances, et ce qui reste ouvert. | 3 000 | `10-integration-systeme.md`, `docs/ARCHITECTURE.md`, `docs/COMMUNICATION.md`, `docs/DEMARRER-V2.md` | à réécrire |
| 23 | Reproductibilité et déterminisme | Montrer comment une promesse de bit à bit est tenue, vérifiée, et rompue volontairement quand il le faut. | 3 000 | `11-reproductibilite-determinisme.md`, `docs/syne/DETERMINISM.md`, `docs/prism/G3-CONTRACT-REPORT.md`, `G5-R3-REPORT.md` | prêt |
| 24 | Les campagnes comme enquêtes | Raconter six campagnes de mécanique comme des enquêtes, en publiant celles qui échouent. | 3 000 | `12-experimentation.md`, `docs/launcher/EXPERIMENTS.md`, `docs/echos/BENCHMARKS.md` | à réécrire (retirer les chiffres non datés) |
| 25 | L'état réel des expériences | Dire, sans détour, que l'expérience scientifique n'a pas été conduite, et ce qui manque pour l'exécuter. | 3 000 | `docs/experiments/EXECUTER-UN-PROTOCOLE.md`, `E1` à `E7`, `docs/governance/PORTES-G0-G8.md` | à créer |
| 26 | Ce que cette version permet d'observer | Décrire les six familles d'observables avec leur contexte et leur réserve, sans transformer une observation en conclusion. | 3 000 | `13-resultats-et-observables.md`, `docs/LIRE-UNE-MESURE.md`, `docs/echos/EMERGENCE_INDICATORS.md` | à réécrire |
| 27 | Limites réelles | Rassembler les limites de simulation, de méthode, de couverture et de provenance, et les choix éthiques. | 3 000 | `14-limites-reelles.md`, `docs/ETAT-DES-MODULES.md`, `docs/echos/LIMITATIONS.md`, `docs/presentation/ETHICS_AND_SCOPE.md` | à réécrire (liste des chantiers périmée) |
| 28 | La question, à nouveau | Conclure sur la question et sur la méthode, sans conclure sur un résultat qui n'existe pas. | 2 000 | `15-conclusion.md`, `docs/presentation/PROMESSES-ET-LIMITES.md` | à réécrire |

**Total des chapitres : 84 000 mots.** Avec les liminaires (4 300), les neuf annexes (10 600) et la bibliographie (800), l'édition 2 vise **environ 100 000 mots**. Ce total est un plafond de prudence, pas un objectif à atteindre : quatre chapitres de la partie I s'arrêtent entre 2 526 et 2 628 mots, faute de matière vérifiée au-delà.

---

## 3. Annexes retenues

Neuf annexes, et rien d'autre. Décision du propriétaire du 12 décembre 2026 (charte § 16, Q3) : une annexe ne reste que si elle sert le récit. Ce qui ne le sert pas reste au dépôt, et l'annexe I en donne l'adresse et la date de consultation (R69).

| Lettre | Annexe | Contenu | Longueur | Sources | État |
| :-- | :-- | :-- | --: | :-- | :-- |
| A | Contrats de transport | Contrat SYNE↔PRISM, flux d'observabilité, règles de compatibilité, avec leurs versions datées | 1 800 | `annexes-contrats.md`, `05-syne/05`, `docs/syne/API_CONTRACTS.md`, `docs/prism/API_CONTRACTS.md` | à réécrire (contrat 1.2.0) |
| B | Dictionnaire des métriques et des formules | Une fiche par métrique : nom, formule, grandeur mesurée, ce qu'elle ne mesure pas | 2 200 | `annexes-metrics.md`, `03b-concepts-references.md`, `06-echos/06`, `docs/echos/METRICS_DICTIONARY.md` | à réécrire (fusion, renommage) |
| C | Glossaire | Les mots du livre, définis une fois, avec leur statut quand il compte | 1 200 | `annexes-glossaire.md`, `docs/presentation/GLOSSARY.md` | prêt |
| D | Décisions d'architecture retenues | Les décisions qui tiennent encore, avec leur effet visible dans le livre | 1 000 | `annexes-decisions-darchitecture.md`, `docs/adr/`, `docs/prism/adr/` | à réécrire |
| E | Chronologie et généalogie | La ligne du temps, du prototype à la V2, et ce qui a été conservé, changé, abandonné | 1 200 | `annexes-chronologie.md`, `annexes-du-prototype-a-la-version-decrite.md` | à réécrire (fusion) |
| F | Questions de recherche | Les questions détaillées, leur protocole, leur état d'exécution | 800 | `annexes-questions-de-recherche.md`, `docs/experiments/` | prêt |
| G | Protocoles d'exécution | Ce qu'il faut pour rejouer une campagne, étape par étape, et ce qui manque à chaque étape | 1 000 | `docs/experiments/EXECUTER-UN-PROTOCOLE.md`, `E1` à `E7` | à créer |
| H | Vocabulaire abandonné et renommages | Les mots de l'édition 1 que l'édition 2 n'emploie plus, avec leur remplaçant | 600 | `REGISTRE-EDITION-2.md`, `docs/presentation/GLOSSARY.md` | à créer |
| I | Provenance des sources | Par chapitre, le document du dépôt consulté et sa date, avec son adresse | 800 | à constituer pendant la rédaction | à créer |

**Total des annexes : 10 600 mots.**

Ce qui sort du livre, et où le lecteur le trouve :

| Sortie | Où elle vit | Pourquoi elle sort |
| :-- | :-- | :-- |
| Paramètres et bases de données (`annexes-parametres-et-bases-de-donnees.md`) | `docs/syne/CONFIGURATION.md`, `docs/syne/DATA_MODEL.md` | des valeurs qui changent avec une version, pas avec une édition |
| Architecture détaillée et schémas (`annexes-architecture-detaillee.md`, `annexes-schemas-reels.md`) | `docs/prism/ARCHITECTURE.md`, `docs/COMMUNICATION.md` | un schéma redessiné sur le code périme au lot suivant |
| Benchmarks et performances (`annexes-benchmarks-et-performances.md`) | `prism/PERFORMANCE.md`, `docs/echos/BENCHMARKS.md` | ils attendent la clôture de la revue technique, et une édition n'attend pas |
| Feuille de route (`annexes-feuille-de-route.md`) | `docs/governance/ROADMAP.md`, `docs/governance/PORTES-G0-G8.md` | une édition ne promet pas de calendrier (R28) |

Chaque sortie est compensée par une ligne de l'annexe I, avec son chemin et sa date de consultation.

---

## 4. Correspondance avec l'édition 1

Pour retrouver la matière existante, et pour savoir ce qui est repris, fusionné ou perdu.

| Édition 1 | Édition 2 | Traitement |
| :-- | :-- | :-- |
| Note de l'auteur, avant-propos, conventions | liminaires | doublon supprimé, réserve « société » ajoutée |
| Sommaire général | table des matières | note de version interne retirée |
| 1, 2 | 1, 2 | repris |
| 2b | 3 | renuméroté, repris |
| 3, 3b | 4 | fusionnés |
| 4 | Six lignées, six dettes | repris, compteurs retirés |
| 4b | 6 | fusionné dans le chapitre 6 (passe B du 12 décembre 2026) |
| Ouverture SYNE | — | supprimée, son plan passe dans la table des matières |
| SYNE I | 7 | réécrit |
| SYNE II, XI, XII | 8 | fusionnés |
| SYNE IX, X | 9 | fusionnés |
| SYNE VII, VIII | 10 | fusionnés |
| SYNE III, IV | 11 | fusionnés |
| SYNE V | 12 | réécrit |
| Ouverture ECHOS | — | supprimée |
| 6-I, 6-IV | 16 | fusionnés, réécrits |
| 6-II, 6-V, 6-VI, 6-VII, 6-VIII | 17 | fusionnés, renommés |
| 6-III | 16 | fusionné |
| Ouverture PRISM, 7-V | 13 | réécrits (brouillon) |
| 7-IV | 14 | réécrit |
| 7-I à 7-III | 21 | condensés en un chapitre historique |
| Ouverture Launcher, 8-I, 8-III | 18 | réécrits (brouillon) |
| 8-II, 8-IV | 19 | fusionnés, réécrits |
| 9, 9b | 20 | fusionnés, réécrits |
| 10 | Ce qui fait qu'un agent n'est pas un autre | réécrit |
| 11 | Groupes, confiance et communication | repris |
| 12 | La boucle, l'ordre causal et la reprise exacte | repris, chiffres non datés retirés |
| — | 25 | créé |
| 13 | PRISM V2 : le monde autoritaire | réécrit |
| 14 | Les contrats : ce que le monde dit aux autres | réécrit |
| 15 | Voir sans décider | réécrit |
| 16 | Le monde en production | repris, entrée « installateur » corrigée |
| Annexes A, C, D | A, B | fusionnées |
| Annexes B, K (dictionnaire, benchmarks) | C, G | réorganisées |
| Annexes E, F, G, H, J | D, E, F, H | reprises ou fusionnées |
| Annexes I, L | — | sorties du livre, versées au dépôt |

Aucun contenu n'est supprimé sans destination : soit il est repris, soit il est versé au dépôt, soit il est déclaré périmé dans le registre.

---

## 5. Ordre de production

L'ordre suit la dépendance des faits, pas la numérotation.

| Vague | Chapitres | Ce qu'elle règle | Dépend de |
| --: | :-- | :-- | :-- |
| 1 | La question qui exige un monde | poser la date, la voix, la méthode ; rien à mesurer | validation de la charte |
| 2 | Pourquoi les mondes scriptés ne peuvent pas répondre | la partie I, déjà prête, à relire et fusionner | vague 1 |
| 3 | Décomposer la question, terme à terme | la V2 réelle : autorité du monde, contrats, intégration | clôture de la revue technique |
| 4 | Six lignées, six dettes | le monde en production et l'observation | vague 3 |
| 5 | La méthode : ne croire que ce qui se rejoue | les outils, du Launcher à l'installateur | vague 3 |
| 6 | Quatre responsabilités, quatre interdits | les preuves et les limites | vagues 3 et 4 |
| 7 | Le retrait d'Unreal : récit d'une décision | les matériaux et la provenance | toutes les vagues |

Ce qui attend un fait extérieur :

- **Annexe G et chapitre 26** : la clôture de la revue technique, et des valeurs arrêtées.
- **Chapitre 25** : rien. Il peut s'écrire maintenant, et c'est le plus utile à écrire tôt : il dit ce qui manque.
- **L'édition entière** : la livraison de la V2. Une édition datée annonce un état livré (R02).

---

## 6. Ce que ce plan ne fait pas

- Il ne fixe pas le contenu des chapitres à créer. Le chapitre 15 (monde en production) et le chapitre 25 (état des expériences) ont un objectif et des sources, pas un plan détaillé : ce plan s'écrit au moment de la rédaction, avec le code sous les yeux.
- Il ne rouvre pas les trois décisions du 12 décembre 2026 (charte § 16) : le « je », le constat au chapitre 25, neuf annexes. Les chapitres 12, 17 et 26 sont écrits sous ces contraintes, et non l'inverse.
- Il ne promet pas que le volume final sera celui annoncé. Les cibles sont des garde-fous : un chapitre qui dépasse 5 000 mots est deux chapitres, et un chapitre qui s'arrête à 2 500 mots pleins est un chapitre fini.

---

## 7. Risques du plan

| Risque | Signal | Réponse |
| :-- | :-- | :-- |
| Le plan redevient une documentation reliée | un chapitre sur trois est un tableau de paramètres | appliquer la règle de tri (analyse § 3) avant d'écrire |
| Les chapitres à créer prennent l'eau | le chapitre 15 accumule des demandes | le borner à quatre sujets : territoires, journal, fabrication, pierre |
| La fusion des chapitres SYNE perd le fil de Charlie | Charlie disparaît entre 8 et 9 | Charlie ouvre le chapitre 8 et revient au chapitre 10 |
| L'édition 2 paraît sur une V2 non livrée | une date d'édition annoncée trop tôt | R02, et pas de date avant la livraison |
| Les relecteurs corrigent le corps figé | des valeurs de décembre apparaissent dans le texte de mars | le registre, et rien d'autre |
