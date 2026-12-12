# Cartographie de l'existant — `docs/monographie/`

**Objet** : inventaire de l'édition en cours du livre, fichier par fichier, avec son état de réutilisation.
**Base de travail** : worktree `D:\LIVEX-monographie`, branche `monographie/charte`, créée depuis `docs/maj` au commit `1eed14d` (« DOCS lot 14 : cinq corrections tranchées par le code »), le 12 décembre 2026.
**Règle** : aucun fichier du livre n'est modifié par ce document. La documentation du dépôt fait foi sur les faits.

---

## 1. Périmètre et méthode

`docs/monographie/` contient 73 fichiers Markdown. Ils se répartissent en cinq familles :

| Famille | Fichiers | Rôle |
| :-- | --: | :-- |
| Livre (liminaires, chapitres, annexes) | 65 | le texte de l'édition arrêtée au 4 novembre 2026 |
| Dossier de préparation | 2 | `EDITION-2-PREPARATION.md`, `REGISTRE-EDITION-2.md` |
| Brouillons de l'édition 2 | 5 | `edition-2/` : quatre chapitres réécrits et un README |
| Archive | 1 | `archive/LIVEX-Monographie_SnapV0-1.md` (5 411 lignes) |

Le livre compte **49 unités de chapitre** (45 chapitres numérotés et 4 ouvertures de partie), **3 liminaires**, **1 sommaire** et **12 annexes**. Il pèse environ **116 000 mots** hors archive.

Méthode d'évaluation, pour que le lecteur sache ce qui est constaté et ce qui est estimé :

- **Lu en entier** (21 fichiers) : note de l'auteur, avant-propos, conventions, sommaire, chapitres 1, 2, 2b, 3, 3b (jusqu'à 3b.8), 4, 4b, SYNE I, ouvertures SYNE et ECHOS, chapitres 12, 13, 15, 16, dossier de préparation, registre, README des brouillons.
- **Lu partiellement** : chapitres 11, 14, ECHOS II, ouverture Launcher, Launcher IV (début et sections sur l'état).
- **Évalué sur pièces** : tous les autres, par leur titre, leur plan, leur date de dernier commit, leur volume, et le diagnostic déjà consigné dans `EDITION-2-PREPARATION.md`.

Trois états, et trois seulement :

- **prêt** : le texte tient. Seules des corrections ponctuelles sont à faire (date, un mot, un chiffre).
- **partiel** : le fond est gardable, mais une partie est fausse, redondante ou incomplète.
- **périmé** : le cadre du fichier est faux, ou ses faits d'appui ne décrivent plus le système.

---

## 2. Vue d'ensemble

| Partie | Fichiers | Mots | Poids |
| :-- | --: | --: | --: |
| Liminaires (note, avant-propos, conventions, sommaire) | 4 | 5 183 | 4 % |
| Partie I, la question et ses fondements | 7 | 12 350 | 11 % |
| Partie II, SYNE | 13 | 35 839 | 31 % |
| Partie II, ECHOS | 9 | 18 691 | 16 % |
| Partie II, PRISM | 6 | 8 888 | 8 % |
| Partie II, Launcher et installateur | 7 | 9 878 | 8 % |
| Partie III, pratiques, preuves, limites | 6 | 9 461 | 8 % |
| Bibliographie | 1 | 711 | 1 % |
| Annexes | 12 | 14 959 | 13 % |

Deux déséquilibres se voient d'emblée. SYNE plus ECHOS font 47 % du livre, alors que le projet a déplacé l'autorité du monde vers PRISM. Et les liminaires, qui devraient être brefs, pèsent autant que toute la partie III.

Les dates de dernier commit s'échelonnent du **12 octobre** au **12 décembre 2026**. Vingt fichiers ont bougé le 12 décembre, dix-neuf le 5 décembre, vingt le 12 octobre. Un livre daté du 4 novembre porte donc des corrections de décembre dans ses marges, sans que son corps suive. C'est la source de la plupart des incohérences relevées plus bas.

---

## 3. Inventaire

### 3.1 Liminaires

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `00-NOTE-AUTEUR.md` | origine du projet, question, parcours de l'auteur | 25 | 10-12 | partiel : manque la réserve sur « société » et « culture » (registre M02) |
| `00-AVANT-PROPOS.md` | promesse de lecture, état décrit, contrat de lecture | 112 | 12-12 | partiel : récit d'origine redoublé avec la note, « temps réel », état daté de novembre |
| `00-CONVENTIONS.md` | cinq statuts, vocabulaire, typographie, formules, schémas, charpente | 73 | 12-05 | prêt : à compléter (indice, provenance à trois états, mots bannis) |
| `00-SOMMAIRE-GENERAL.md` | table des matières et note d'état | 147 | 12-12 | périmé : note de version interne, 13 annexes annoncées pour 12 fichiers, titres à suffixe `b` |

### 3.2 Partie I, la question et ses fondements

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `01-introduction.md` | la question exige un objet, trois promesses | 81 | 12-05 | prêt |
| `02-contexte-philosophie.md` | quatre limites des mondes scriptés, sept principes, émergence faible | 125 | 10-12 | prêt (une mention « état V0.1 » à corriger) |
| `02b-question-decomposee.md` | décomposition du terme à terme, grille d'exigences | 112 | 10-19 | prêt (deux mentions « état V0.1 ») |
| `03-fondements.md` | six lignées de recherche, dette par lignée | 106 | 10-12 | prêt |
| `03b-concepts-references.md` | concepts, formules, mise en garde, table des formules | 163 | 10-12 | partiel : redouble le chapitre 3 et la table de formules de l'annexe B |
| `04-approche-methodologique.md` | code prime, déterminisme, tests, campagnes, versionnage, CI | 92 | 12-12 | partiel : porte deux tableaux de compteurs de tests datés d'octobre |
| `04b-projet-vision-architecture.md` | vision, quatre responsabilités, architecture globale | 118 | 12-05 | périmé : décrit la V2 par annonce, pas par le fonctionnement livré ; un brouillon existe |

### 3.3 Partie II, SYNE

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `05-syne/README.md` | ouverture de partie, plan des douze visites, Charlie | 101 | 12-12 | partiel : « 708 réussites au 4 novembre » quand le chapitre 4 et le statut disent autre chose |
| `05-syne/01-monde-et-moteur.md` | espace, réserves, obstacles, rythmes, anatomie, budget | 159 | 12-05 | partiel : monde devenu historique, bandeau posé, note A0-2 solide ; un brouillon existe |
| `05-syne/02-agents-cognition.md` | le calcul complet de Charlie, de la perception à l'action | 207 | 10-19 | prêt : le meilleur chapitre du livre |
| `05-syne/03-boucle-simulation.md` | tick, ordre causal, ordonnanceur, niveau de détail | 142 | 10-19 | prêt |
| `05-syne/04-persistance.md` | deux formats, reprise exacte, migrations | 106 | 10-19 | prêt |
| `05-syne/05-contrats.md` | snapshots, événements, contrôle, compatibilité | 156 | 12-05 | périmé : contrat d'observabilité 0.5.0 contre 0.6.0 au statut |
| `05-syne/06-configuration.md` | fichiers, profils, flags, calibration | 110 | 12-05 | périmé : valeurs de calibration figées, à renvoyer à la source |
| `05-syne/07-systemes-collectifs.md` | groupes, confiance, territoires, saisons, naissance, mort, livres | 160 | 10-19 | prêt : aligner « groupe » sur la définition mesurée (M11) |
| `05-syne/08-communication.md` | pulsations, types, dégradation, confiance | 113 | 12-10 | prêt |
| `05-syne/09-traits-et-temperaments.md` | huit traits, plage et neutralité, modulateur, héritage | 138 | 10-12 | partiel : cinq mentions « V0.1 » |
| `05-syne/10-besoins-seuils-et-derive.md` | six manques, une énergie, seuils, états critiques | 109 | 10-19 | prêt |
| `05-syne/11-perception-memoire-et-croyances.md` | confiance perceptuelle, saillance, révision | 112 | 10-12 | prêt |
| `05-syne/12-la-formule-dutilite-et-le-risque.md` | utilité, risque, urgence, hystérésis, interruption | 147 | 10-19 | partiel : trois mentions « V0.1 » |

### 3.4 Partie II, ECHOS

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `06-echos/README.md` | ouverture de partie, trajet d'une donnée, état | 63 | 12-12 | partiel : deux compteurs de tests contradictoires dans le même fichier |
| `06-echos/01-architecture.md` | ingestion, stockage, agrégations, trous visibles | 109 | 12-05 | périmé : présente l'ingestion PRISM comme non branchée |
| `06-echos/02-metriques.md` | sept moteurs, score composite, provenance | 154 | 10-12 | périmé : titre et texte « score d'émergence » au lieu d'« indice » |
| `06-echos/03-analyse-causale.md` | chaîne de traçabilité, reconstruction, comparaison | 103 | 10-12 | prêt |
| `06-echos/04-api.md` | endpoints, lecture seule, profil de viabilité | 94 | 10-19 | prêt |
| `06-echos/05-les-outils-mathematiques-partages.md` | entropie, variance, pente, bornes | 130 | 10-12 | prêt |
| `06-echos/06-les-formules-des-metriques.md` | formules des sept familles | 214 | 10-12 | prêt |
| `06-echos/07-indice-de-viabilite-dynamique.md` | sept composantes, noyau géométrique, régimes | 306 | 10-19 | partiel : spécification non implémentée, poids disproportionné |
| `06-echos/08-composites-reproductibilite-et-causalite.md` | score, complexité, phénomènes, distance entre runs | 163 | 10-12 | prêt |

### 3.5 Partie II, PRISM

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `07-prism/README.md` | ouverture de partie, frontière V2 | 73 | 12-12 | partiel |
| `07-prism/01-projet-unreal.md` | PRISM V1, Unreal, hôte technique, échelle | 118 | 12-05 | prêt (repère historique assumé) |
| `07-prism/02-plugin-ldk.md` | plugin PRISM-LDK | 113 | 12-05 | prêt (repère historique) |
| `07-prism/03-echelle-cadence-et-transport.md` | échelle, cadence, transport V1 | 96 | 12-05 | prêt (repère historique) |
| `07-prism/04-flux-de-donnees-et-rendu.md` | instantané, projection, cadence de rendu | 79 | 12-05 | prêt (repère historique) |
| `07-prism/05-prism-v2.md` | PRISM V2, monde autoritaire, viewer | 132 | 12-05 | périmé : « en migration » ; un brouillon existe |

### 3.6 Partie II, Launcher et installateur

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `08-launcher/README.md` | ouverture de partie, état au 4 novembre | 49 | 12-12 | partiel |
| `08-launcher/01-orchestration.md` | orchestration, supervision, réseau | 129 | 10-12 | périmé : ne connaît pas les modes Hôte et Viewer ; un brouillon existe |
| `08-launcher/02-campagnes-livexp.md` | campagnes et format `.livexp` | 149 | 10-12 | périmé : format à vérifier contre le code, paquet scellé absent |
| `08-launcher/03-observabilite-et-supervision.md` | six niveaux, neuf états, contrat de santé | 96 | 10-12 | périmé : niveaux réellement livrés non distingués |
| `08-launcher/04-paquet-flux-et-reseau.md` | paquet, manifeste, un seul écrivain, réseau | 94 | 12-12 | partiel : deux mentions « V0.1 », topologie d'une seule machine |
| `09-installer.md` | frontière de distribution, cycle de vie, V1 vers V2 | 68 | 12-05 | périmé : PRISM y est de base, il est facultatif au manifeste |
| `09b-installer-exigences-et-parcours.md` | dix étapes, modes, atomicité | 73 | 10-12 | périmé : parcours réel non aligné |

### 3.7 Partie III, pratiques, preuves et limites

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `10-integration-systeme.md` | pile, contrats, boucle couplée, ECHOS, déterminisme | 144 | 12-05 | périmé : présente l'ingestion comme non branchée |
| `11-reproductibilite-determinisme.md` | générateur, empreintes, reprise, invariants | 110 | 10-12 | prêt |
| `12-experimentation.md` | six campagnes de mécanique, gabarit d'enquête | 106 | 10-19 | partiel : chiffres de campagne datés, et le livre doit dire qu'aucune campagne scientifique n'a eu lieu |
| `13-resultats-et-observables.md` | six familles d'observables, charge de la preuve | 100 | 10-19 | périmé : résultats présentés comme acquis, « score d'émergence » conservé |
| `14-limites-reelles.md` | neuf familles de limites | 105 | 12-05 | partiel : la liste des chantiers ouverts cite l'ingestion ECHOS comme à faire |
| `15-conclusion.md` | bilan, méthode, question posée à nouveau | 84 | 12-05 | périmé : conclut sur « temps réel » et sur des chantiers depuis franchis |
| `16-bibliographie.md` | dix sections, une dette par entrée | 81 | 10-12 | partiel : « installateur, spécification seule » est faux depuis la distribution V2 |

### 3.8 Annexes

| Fichier | Rôle | Lignes | Date | État |
| :-- | :-- | --: | :-- | :-- |
| `annexes/annexes-architecture-detaillee.md` | Annexe C, architecture détaillée | 88 | 12-05 | périmé : architecture V1 |
| `annexes/annexes-benchmarks-et-performances.md` | Annexe K, machine de référence, mesures | 84 | 10-19 | périmé : machine V0.1, chiffres dépassés |
| `annexes/annexes-chronologie.md` | Annexe G, chronologie du projet | 76 | 12-12 | partiel : période écoulée absente |
| `annexes/annexes-contrats.md` | Annexe A, contrats de transport | 111 | 10-19 | périmé : versions antérieures |
| `annexes/annexes-decisions-darchitecture.md` | Annexe F, ADR retenues | 99 | 12-05 | partiel : ADR postérieurs et ADR-015 révoquée |
| `annexes/annexes-du-prototype-a-la-version-decrite.md` | Annexe J, conservé, changé, abandonné | 69 | 10-12 | prêt |
| `annexes/annexes-feuille-de-route.md` | Annexe L, capacités livrées non activées, portes | 106 | 12-12 | périmé : état des portes faux depuis G2 à G5 |
| `annexes/annexes-glossaire.md` | Annexe E, glossaire du livre | 127 | 12-12 | prêt |
| `annexes/annexes-metrics.md` | Annexe B, dictionnaire des métriques | 125 | 10-12 | partiel : renommage « indice » à porter |
| `annexes/annexes-parametres-et-bases-de-donnees.md` | Annexe I, paramètres et schémas | 162 | 12-12 | périmé : valeurs figées, schéma SQLite 6 contre 9 |
| `annexes/annexes-questions-de-recherche.md` | Annexe H, questions détaillées | 68 | 10-12 | prêt |
| `annexes/annexes-schemas-reels.md` | Annexe D, schémas d'architecture | 205 | 12-05 | périmé : schéma de couplage du 4 novembre |

### 3.9 Hors livre

| Fichier | Rôle | Lignes | État |
| :-- | :-- | --: | :-- |
| `EDITION-2-PREPARATION.md` | dossier de préparation : carte, faits faux, ajouts, manques, ordre de rédaction | 194 | utile, à corriger (voir § 6) |
| `REGISTRE-EDITION-2.md` | registre M01 à M12 et termes abandonnés | 66 | utile, à tenir |
| `edition-2/README.md` + 4 chapitres | brouillons pour l'édition 2 | 18 + 243 | utile, non intégré |
| `archive/LIVEX-Monographie_SnapV0-1.md` | snapshot de conception d'origine | 5 411 | archive, ne pas toucher |

---

## 4. Comptages de structure

Mesures faites sur les 65 fichiers du livre :

| Élément | Nombre |
| :-- | --: |
| Sections de niveau 2 (`##`) | 471 |
| Sections de niveau 3 (`###`) | 25 |
| Tableaux | 114 |
| Schémas Mermaid | 42 |
| Blocs de code et de formule | 153 |
| Titres de clôture « ce que … apporte à la question directrice » | 50 |
| Clôtures « ne permet pas de conclure » | 42 |
| Blocs « pourquoi ce chapitre importe » | 35 |
| Questions directrices citées en entier | 3 |

Une charpente homogène est un acquis : un lecteur sait toujours où il se trouve. Mais la répétition mécanique produit l'effet inverse de celui cherché. Le lecteur lit trois fois la même conclusion par chapitre, et finit par sauter la fin, c'est-à-dire précisément l'endroit où le livre est le plus honnête.

---

## 5. Ce qui est réutilisable, et comment

**Réutilisable tel quel (26 fichiers).** Toute la partie I, sauf le chapitre 4b. Six chapitres de SYNE sur douze. Quatre chapitres de PRISM V1 sur cinq, à condition qu'ils restent datés comme histoire. Le chapitre 11. Trois annexes : glossaire, questions de recherche, du prototype à la version décrite. Le chapitre 02 est le modèle à suivre : il déroule un calcul complet, chiffré, situé, sans jargon.

**Reprenable avec un travail local (18 fichiers).** Le fond tient, mais il faut soit retirer un chiffre daté, soit remplacer un cadre, soit fusionner un doublon. C'est le cas des ouvertures de partie : elles sont bonnes et mal datées. C'est le cas des chapitres 12, 14 et 16 : justes dans leur propos, faux dans une ou deux listes.

**À refaire (21 fichiers).** Deux causes dominent. La première est le déplacement de l'autorité du monde vers PRISM : chapitres 4b, SYNE I, PRISM V, Launcher I à III, chapitre 10. La seconde est le décalage des chiffres : contrats, configuration, annexes A, D, I, K, L, chapitre 13, conclusion.

**À créer (2 chapitres).** Le monde en production et l'état réel des expériences, comme le dossier de préparation le prévoit.

---

## 6. Défauts de matière constatés

Douze écarts, avec leur preuve. Ils sont tous corrigeables, et aucun ne remet en cause la valeur du texte.

| # | Défaut | Preuve |
| --: | :-- | :-- |
| D1 | Deux numérotations d'annexes, et un compte faux | Le sommaire annonce les annexes A à L (12). Le dossier de préparation annonce « treize annexes » et les numérote A à M. Les fichiers sont 12 et portent les lettres A à L en tête. Le dossier invente donc une annexe M et redouble les schémas (D et M). |
| D2 | L'étiquette de version « V0.1 » survit dans un livre qui décrit SYNE 0.17.0 | 15 occurrences dans 7 fichiers : `02` (§ 2.7), `02b` (intro), `05-syne/09` (quatre lignes), `05-syne/12` (deux), `08-launcher/04` (deux), annexes benchmarks et décisions d'architecture. |
| D3 | Le bandeau d'édition ne couvre que 6 fichiers sur 65 | Présent dans l'avant-propos, le sommaire et les quatre ouvertures de partie. Cinq autres fichiers portent un « mise à jour » local. Les 54 restants n'annoncent aucune date. |
| D4 | « Temps réel » est présenté comme un attribut de la plateforme | Avant-propos § 3, chapitre 1 § 1.4, conclusion § 1. La décision M01 du registre l'interdit. Neuf autres occurrences sont légitimes : elles parlent d'un flux temps réel, pas de la promesse du projet. |
| D5 | « Score d'émergence » subsiste alors que le terme retenu est « indice d'émergence » | 14 occurrences dans 8 fichiers, dont le titre du chapitre ECHOS II. Le registre et l'annexe B demandent le renommage. |
| D6 | Un même fichier porte deux compteurs de tests et deux numéros de schéma | `06-echos/README.md` annonce 419 tests au 15 novembre dans son bandeau, puis 383 tests au 19 octobre dans sa section « État ». Il annonce un schéma SQLite 6, quand le statut courant décrit un schéma 9. |
| D7 | Le sommaire porte une note de version interne | « Depuis cette édition, l'arbre de travail est passé à SYNE 0.18.0 » : un livre figé ne suit pas l'arbre de travail. C'est l'entrée M07 du registre. |
| D8 | Les mêmes explications reviennent quatre fois | Les cinq statuts sont expliqués dans les conventions, l'avant-propos, le chapitre 2b et le registre. La question directrice est citée en entier trois fois. Les formules sont tabulées au chapitre 3b et dans l'annexe B. L'émergence faible est définie aux chapitres 2, 2b et 3b. |
| D9 | La charpente de fin de chapitre est devenue un tic | 50 clôtures « ce que ce chapitre apporte » pour 45 fichiers, 42 clôtures « ne permet pas de conclure », 35 blocs « pourquoi ce chapitre importe ». Trois paragraphes de synthèse se suivent parfois dans le même chapitre. |
| D10 | Des suffixes de travail sont promus en titres de chapitres | Chapitres 2b, 3b, 4b, 9b. Ce sont des numéros de lot, pas des numéros de livre. |
| D11 | Le chapitre de méthode porte des compteurs de tests | `04` cite un relevé du 12 octobre (1 258 tests) puis un du 18 octobre, avec un tableau de quatre suites. Le statut courant compte 2 178 tests au 29 novembre. Un chapitre de méthode ne devrait citer aucun compteur : il se périme à chaque lot. |
| D12 | Les renvois sortants supposent un lecteur en ligne | 13 cibles relatives uniques (`../governance/`, `../prism/`, `../../presentation/`). Un livre imprimé ou lu hors dépôt ne peut pas les suivre. |

Trois de ces défauts sont apparus après le 4 novembre, pendant la mise à jour documentaire de décembre : D2, D3 et D6. Ils ne viennent pas de l'auteur du livre, mais du fait que le dossier de préparation et le registre ont été ajoutés sans que le corps suive.

---

## 7. Écart avec le dossier `EDITION-2-PREPARATION.md`

Ce dossier existe, il est bon, et il ne faut pas le refaire. Il compte **33 chapitres justes, 6 périmés, 10 à réécrire** sur 49 unités. Ma cartographie est plus sévère, pour deux raisons.

1. **L'unité de compte diffère.** Le dossier compte 49 unités de chapitre. Je compte 65 fichiers, liminaires inclus. Une ouverture de partie peut être juste alors que ses chapitres sont périmés, et l'inverse.
2. **Quatre fichiers ont bougé depuis.** Les commits du 12 décembre ont ajouté des bandeaux et des renvois, ce qui rend certains chapitres honnêtes sans les rendre justes. `05-syne/01` en est l'exemple : le bandeau est exact, le corps reste une description du monde V1.

Deux corrections à porter au dossier, sans le réécrire :

- remplacer « treize annexes » par **douze**, et retirer la ligne M de son tableau ;
- vérifier ses lettres d'annexes : dans le livre, A désigne les contrats et C l'architecture ; dans le dossier, A désigne l'architecture et C les contrats.

---

## 8. Limites de cette cartographie

- L'état des fichiers non lus en entier est une évaluation, pas une vérification ligne à ligne. Elle s'appuie sur le plan, la date, le volume, le diagnostic du dossier existant, et les marqueurs périmés recherchés dans tout le corpus.
- Les dates sont celles du dernier commit sur `docs/maj`, pas celles de la rédaction. Un fichier peut avoir été écrit en octobre et corrigé en décembre.
- Je n'ai pas vérifié chaque chiffre contre le code. Ce contrôle appartient à la rédaction, chapitre par chapitre, et c'est la règle du projet : le code prime.
