# Plan de mise à jour de la documentation — 12 décembre 2026

**Statut** : [PILOTAGE — À EXÉCUTER PAR LOTS]
**Branche** : `docs/maj` (worktree `../LIVEX-docs`)
**Base** : commit `d961015`, branche de revue `review/projet-v2` non touchée
**Avancement** : L1 coché (26/26), L2 coché (15/15), L3 coché (10/10), L4a coché (13/22) le 12 décembre 2026. L4b attend la clôture de la revue technique ; L4-03 relève de la passe 3 (site).
**Portée** : documentation du dépôt (`docs/`, README racine, README de composant). Le site Astro et la monographie de fond sont hors de cette passe ; les lignes qui les concernent sont marquées `SITE (passe 3)` ou `MONOGRAPHIE (édition 2)`.

Ce fichier est la mémoire durable de la passe. Il remplace tout raisonnement gardé en mémoire. Une ligne = une action vérifiable. Une ligne sans case cochée est une action non faite.

---

## 0. Décisions acquises du propriétaire

Ces trois décisions bornent tout le reste. En cas de doute pendant l'exécution, elles tranchent.

**D1 — La voix officielle est celle du README.** Prudente, datée, qui désamorce la sur-promesse avant de décrire. `docs/presentation/VISION.md` garde son souffle mais devient un **essai séparé**, qui ne fait pas autorité : bandeau, renvoi au README pour les faits, suppression des affirmations non défendues. `ETHICS_AND_SCOPE.md` cesse de décrire la V1 comme la limite du projet.

**D2 — « Société » et « culture » sont un horizon, jamais un acquis.** Le vocabulaire décrit ce qui se mesure : groupes, communautés, formations. Les deux mots restent possibles seulement dans une phrase qui dit qu'ils ne sont pas encore mesurés.

**D3 — La monographie est un livre daté.** Elle se fige avec un bandeau global qui donne sa date et dit qu'elle ne fait pas foi pour les chiffres. Les corrections futures passent par une nouvelle édition, jamais par des retouches chapitre par chapitre. Les corrections repérées ci-dessous vont dans `docs/monographie/REGISTRE-EDITION-2.md`.

---

## 1. Règles d'exécution

1. **Ordre des lots** : L1 → L2 → L3 → L4. L4 est dernier parce que la revue technique change encore les valeurs.
2. **Un lot = une passe de relecture.** Ne pas mélanger deux lots dans une même relecture.
3. **Aucune valeur recopiée de mémoire.** En L4, lire la valeur à sa source (manifeste, code, JSON de relevé) et citer la commande dans le commit.
4. **Aucune réécriture complète.** On retire, on date, on renvoie. On ne rédige pas un document neuf quand une phrase suffit.
5. **Un chiffre = une source datée.** Toute valeur publiée cite sa source et sa date, ou pointe vers `docs/governance/CHIFFRES-CANONIQUES.md`.
6. **Le site n'est pas touché dans cette passe.** Les lignes `SITE (passe 3)` restent décochées.
7. **La monographie n'est pas retouchée.** Les lignes `MONOGRAPHIE (édition 2)` alimentent le registre, pas le corps du livre.

---

## L1 — Structure et voix

**Fichiers touchés** : `README.md` · `docs/README.md` · `docs/presentation/VISION.md` · `docs/presentation/ETHICS_AND_SCOPE.md` · `docs/launcher/VISION.md` · `docs/governance/LIVEX-STATUS.md` · `docs/governance/LIVEX-CURRENT-STATUS.md` · `docs/governance/PLAN-REFONTE-DOCUMENTATION.md` · `docs/prism/README.md` · `docs/prism/PRISM_SYNTHESIS.md` · `docs/adr/README.md` · `docs/echos/DYNAMIC_VIABILITY_INDEX.md` · `docs/monographie/00-SOMMAIRE-GENERAL.md` · `docs/monographie/00-AVANT-PROPOS.md` · `docs/monographie/05-syne/README.md` · `docs/monographie/06-echos/README.md` · `docs/monographie/07-prism/README.md` · `docs/monographie/08-launcher/README.md` · `docs/reviews/README.md` (créé) · `docs/seo/README.md` (créé) · `docs/monographie/REGISTRE-EDITION-2.md` (créé) · `Expériences scientifiques LIVEX.txt` · `docs/website/REVIEW-2026-10-21.md` · `docs/website/LIVEX_Strategie_de_communication.md` · `docs/governance/LIVEX_Strategie_de_communication_v1.md` · `docs/presentation/Monographie-Prototype-V01/LIVEX-Monographie_SnapV0-1.md`

- [x] **L1-01 · actualiser · `README.md`** — Ajouter sous le bandeau une ligne « Voix officielle du projet : ce README. Les essais et la monographie ne font pas foi pour les faits. » et remonter le lien « Installer » avant l'architecture. Raison : D1 et première page jugée trop lente. *(vitrine)*
- [x] **L1-02 · réécrire en tête · `docs/presentation/VISION.md`** — Passer le statut de `[STABLE]` à `[ESSAI — NE FAIT PAS AUTORITÉ]` et ajouter un bandeau de trois lignes : « Essai. Pour les faits, les versions et les chiffres, voir `README.md` et `governance/LIVEX-CURRENT-STATUS.md`. » Raison : D1. *(traite D1)*
- [x] **L1-03 · actualiser · `docs/presentation/VISION.md:14`** — Retirer « persistante, **temps réel** et observable » ; écrire « persistante, observable, rejouable ». Raison : le temps réel n'est défendu nulle part. *(traite V01)*
- [x] **L1-04 · actualiser · `docs/presentation/VISION.md:27`** — Remplacer « LIVEX est un **instrument valide** pour l'étude de l'émergence » par « LIVEX fournit un dispositif d'expérimentation ; il ne prouve pas l'émergence ». Raison : contredit le README:37. *(traite V02)*
- [x] **L1-05 · actualiser · `docs/presentation/VISION.md:34`** — Retirer « un monde qui vit, qui se groupe, **qui parle**, qui meurt » ; garder « qui se groupe, qui échange, qui meurt ». Raison : la communication est non langagière. *(traite V03)*
- [x] **L1-06 · réécrire · `docs/presentation/VISION.md:§5`** — Remplacer la section « Du prototype à la vision V0.1 » par un paragraphe daté renvoyant au statut courant ; retirer « 98 tests passants » et « attaque émergente à 100 entités » présentée comme acquise. Raison : chiffres morts et sur-promesse. *(traite V04, E13)*
- [x] **L1-07 · actualiser · `docs/presentation/ETHICS_AND_SCOPE.md:1.2`** — Remplacer « LLM uniquement via adapter optionnel » par « pas de LLM dans la boucle de décision ; un modèle apprenant serait une expérience séparée ». Raison : aucune implémentation, et cela contredit le hors-périmètre PRISM. *(traite V05)*
- [x] **L1-08 · réécrire · `docs/presentation/ETHICS_AND_SCOPE.md:§2.1`** — Remplacer la description « Monde 2D logique (500×500 en défaut), ressources = compteurs » par une limite en deux temps : monde SYNE V1, puis monde PRISM V2 2,5D. Raison : le document décrit la V1 comme la limite du projet. *(traite V06, D1)*
- [x] **L1-09 · créer un bandeau · `docs/monographie/00-SOMMAIRE-GENERAL.md` et `00-AVANT-PROPOS.md`** — Ajouter en tête : « Édition arrêtée au 4 novembre 2026. Livre daté : il ne fait pas foi pour les versions ni les chiffres. Voir README et statut courant. » Raison : D3. *(traite D3)*
- [x] **L1-10 · actualiser · les quatre README de partie** (`05-syne`, `06-echos`, `07-prism`, `08-launcher`) — Ajouter la même ligne de bandeau, sans toucher au corps. Raison : un lecteur entre par une partie, pas par le sommaire. *(traite D3)*
- [x] **L1-11 · créer · `docs/monographie/REGISTRE-EDITION-2.md`** — Ouvrir un registre des corrections à porter à la prochaine édition (voir L2-13, L4-19). Raison : D3 interdit la retouche en place. *(traite D3)*
- [x] **L1-12 · actualiser · `docs/README.md`** — Retirer l'entrée `codebase/` de l'arborescence et remplacer la phrase « La monographie est en cours de réalignement » par son statut réel de livre daté. Raison : la carte décrit un dossier absent et un état faux. *(traite E20, E21)*
- [x] **L1-13 · créer une section · `docs/README.md`** — Ajouter « Par où commencer » avec trois parcours : comprendre (présentation), lancer (installation), vérifier (statut + mesures). Raison : aucun parcours par public n'existe. *(manque)*
- [x] **L1-14 · créer · `docs/reviews/README.md`** — Index des 33 fichiers, groupés : fondations, REV-01 à 04, REV-40 à 56, mesures, backlog. Raison : dossier le plus actif sans entrée. *(navigation)*
- [x] **L1-15 · créer · `docs/seo/README.md`** — Index des 12 documents et de l'ordre de lecture. Raison : dossier sans entrée. *(navigation)*
- [x] **L1-16 · fusionner · `docs/governance/LIVEX-STATUS.md` → `LIVEX-CURRENT-STATUS.md`** — Garder le contenu V1 comme section « relevé de release V1 » du document d'état unique, puis archiver le fichier source avec un renvoi. Raison : deux documents de statut au nom voisin. *(structure)* — **Note d'exécution** : fait par renvoi. Le détail V1 reste en place, car le livre figé et plusieurs documents y renvoient. Le point d'entrée unique est `LIVEX-CURRENT-STATUS.md`, et `LIVEX-STATUS.md` porte désormais un bandeau d'archive.
- [x] **L1-17 · archiver · `docs/governance/PLAN-REFONTE-DOCUMENTATION.md`** — Déplacer vers `docs/governance/archive/` avec un bandeau : « Plan du 8 octobre 2026, partiellement exécuté, ne décrit pas la structure actuelle ». Raison : décrit une arborescence qui n'existe pas. *(structure)*
- [x] **L1-18 · fusionner · `docs/prism/PRISM_SYNTHESIS.md` → `docs/prism/README.md`** — Intégrer la page de synthèse comme section « En une page », corriger son dernier titre transformé en phrase, puis archiver le fichier. Raison : deux entrées pour un même contenu. *(structure)* — **Note d'exécution** : la fusion reprend la partie qualitative (Quoi/Pourquoi/Comment/Incertain) ; le bloc chiffré de la synthèse n'est pas reporté, il relève de L4.
- [x] **L1-19 · archiver · `docs/presentation/Monographie-Prototype-V01/LIVEX-Monographie_SnapV0-1.md`** — Conserver le PDF comme archive ; retirer le Markdown dupliqué et le signaler dans `docs/README.md`. Raison : le livre est déjà figé par D3. *(structure)*
- [x] **L1-20 · archiver · `Expériences scientifiques LIVEX.txt`** — Déplacer vers `docs/experiments/archive/` avec un renvoi vers les protocoles E1–E7. Raison : fichier non classé, remplacé par `docs/experiments/`. *(structure)*
- [x] **L1-21 · fusionner · `docs/governance/LIVEX_Strategie_de_communication_v1.md` et `docs/website/LIVEX_Strategie_de_communication.md`** — Garder un seul document actif, archiver l'autre avec renvoi. Raison : deux stratégies de communication. *(structure)* — **Note d'exécution** : la version active est celle de `governance/` ; la copie de `website/` est archivée et les renvois SEO pointent désormais vers la version active.
- [x] **L1-22 · archiver · `docs/website/REVIEW-2026-10-21.md`** — Déplacer vers `docs/website/archive/` avec bandeau. Raison : revue de site périmée, sans successeur. *(structure)*
- [x] **L1-23 · actualiser · `docs/adr/README.md`** — Déclarer que les ADR 005 à 009 portent sur la cognition SYNE et restent **actifs**, et non un filtre historique V0.1. Ne pas déplacer : les numéros collideraient avec `docs/syne/adr/`. Raison : le filtre annoncé contredit le contenu. *(structure)*
- [x] **L1-24 · actualiser · `docs/echos/DYNAMIC_VIABILITY_INDEX.md`** — Ajouter en tête : « Spécification non implémentée ; aucun moteur DVI n'existe dans le code ». Raison : `[DRAFT]` ne dit pas « non implémenté ». *(statut)*
- [x] **L1-25 · actualiser · `docs/prism/README.md`** — Ajouter `API_CONTRACTS-2.0.0.md` à la table des documents, avec la mention « proposition, non en vigueur ». Raison : contrat proposé invisible dans l'index. *(traite E26)*
- [x] **L1-26 · actualiser · `docs/launcher/VISION.md:§3`** — Retirer « Immersion : … temps réel, non reproductible » ; écrire « représentation d'une session, hors du périmètre de reproductibilité des runs ». Raison : le mot « non reproductible » contredit la promesse de déterminisme. *(traite V10)*

---

## L2 — Vocabulaire et cohérence

**Fichiers touchés** : `docs/presentation/GLOSSARY.md` · `docs/monographie/annexes/annexes-glossaire.md` · `docs/presentation/FAQ.md` · `docs/syne/VISION.md` · `docs/echos/VISION.md` · `docs/ARCHITECTURE.md` · `docs/launcher/README.md` · `docs/prism/README.md` · `docs/prism/VISION.md` · `docs/monographie/REGISTRE-EDITION-2.md` (créé en L1-11) · `docs/experiments/README.md`

- [x] **L2-01 · fusionner · `docs/presentation/GLOSSARY.md` + `docs/monographie/annexes/annexes-glossaire.md`** — Reporter dans le glossaire central les entrées utiles de l'annexe E, puis réduire l'annexe à un renvoi. Raison : deux glossaires valent zéro glossaire. *(vocabulaire)* — **Note d'exécution** : le glossaire central absorbe les entrées de méthode de l'annexe E et devient la référence. L'annexe garde sa formulation d'édition avec un bandeau, parce que D3 interdit de retoucher le livre.
- [x] **L2-02 · réécrire · `docs/presentation/GLOSSARY.md` entrée « Agent / Entité »** — Trancher : `agent` = l'être simulé de LIVEX ; `entité` = terme générique réservé au vocabulaire BDI. Ajouter une note : « `habitant` désigne les personnages des jeux critiqués, jamais les agents de LIVEX ». Raison : trois mots pour un objet. *(vocabulaire)* — Terme abandonné : `habitant` et `entité` seul, au profit de `agent`.
- [x] **L2-03 · actualiser · `docs/presentation/GLOSSARY.md` entrée « Groupe »** — Retirer « doté d'un leader » et reprendre la définition de l'annexe E (graphe de cohésion, au moins trois membres, jamais scripté). Raison : la définition actuelle réintroduit le leader que l'expérience E3 refuse. *(vocabulaire)* — Le groupe se mesure, il ne s'annonce pas : plus de leader prescrit.
- [x] **L2-04 · ajouter des entrées · `docs/presentation/GLOSSARY.md`** — Ajouter `campagne`, `session`, `profil` (et le renvoi depuis `scénario`), `métrique`, `score d'émergence`, `provenance`, `empreinte`. Raison : objets centraux non définis. *(vocabulaire)* — Terme abandonné : `scénario` au profit de `profil` pour un cas de test.
- [x] **L2-05 · ajouter une entrée · `docs/presentation/GLOSSARY.md`** — Ajouter « **Observabilité** : totale côté observateur (traces, snapshots, événements) ; partielle côté agent (perception locale). Les deux faces sont distinctes et ne se contredisent pas. » Raison : le terme de la vision n'est défini nulle part, seul son opposé l'est. *(vocabulaire)* — Observabilité scindée en deux faces : observateur (traces) et agent (perception partielle).
- [x] **L2-06 · ajouter une règle · `docs/presentation/GLOSSARY.md` entrées « Société » / « Culture »** — Définir les deux mots comme horizons non mesurés, avec la phrase type : « … n'est pas encore mesuré ». Raison : D2. *(traite V12, D2)* — `société` et `culture` déclarées non mesurées ; le mesurable est `groupe`, `communauté`, `transmission`.
- [x] **L2-07 · actualiser · `docs/syne/VISION.md:§3`** — Remplacer « le monde simulé est un plan 2D logique » par « en V1, le monde est un plan 2D logique ; en V2, le monde physique appartient à PRISM ». Raison : le document de composant décrit la V1 comme l'état du projet. *(traite V08)* — Le plan 2D devient un fait de V1 ; en V2 le monde appartient à PRISM.
- [x] **L2-08 · actualiser · `docs/syne/VISION.md:§4`** — Retirer « instrument scientifique validable » et « jalon 160+ tests » ; renvoyer aux objectifs mesurés du README. Raison : ambition datée présentée dans un document `[STABLE]`. *(traite V07)* — La promesse de validation devient une exigence de rejeu ; le compte de tests est retiré.
- [x] **L2-09 · actualiser · `docs/echos/VISION.md:§2`** — Ramener « Les dix dimensions d'observation » au périmètre réellement mesuré (moteurs et indicateurs publiés), et déplacer les dimensions non mesurées en « pistes ». Raison : promesse de périmètre supérieure à l'instrument. *(traite V09, E17)* — Les dix dimensions redeviennent un programme de recherche, pas un inventaire de mesures.
- [x] **L2-10 · normaliser · `docs/prism/README.md`, `docs/prism/VISION.md`** — Écrire `porte` pour G0–G8 et `jalon` pour les phases et livraisons ; supprimer les « jalon G4 » et « porte P11 ». Raison : deux mots pour deux choses différentes, employés l'un pour l'autre. *(vocabulaire)* — Terme abandonné : `jalon` au profit de `porte`.
- [x] **L2-11 · actualiser · `docs/ARCHITECTURE.md:§2`** — Déclarer cette section description canonique des rôles ; dans `README.md` et `docs/README.md`, réduire les tableaux de rôles à des renvois. Raison : le rôle des composants est raconté cinq fois, chaque fois différemment. *(structure)* — ARCHITECTURE § 2 déclaré canonique et `docs/README.md` réduit à des renvois. Le tableau du README reste : c'est la vue d'ensemble de la vitrine, et il renvoie désormais à ARCHITECTURE pour le détail.
- [x] **L2-12 · actualiser · `docs/ARCHITECTURE.md:65`** — Retirer « L'ingestion PRISM n'est pas encore intégrée au cycle de production » ; renvoyer au statut daté. Raison : sous-estime une capacité livrée. *(traite V16, E24)* — Phrase périmée remplacée par un renvoi à l'état daté.
- [x] **L2-13 · actualiser · `docs/launcher/README.md:26`** — Remplacer « le cycle complet … reste à intégrer » par l'état réel des modes Hôte/Viewer, avec renvoi au statut. Raison : sous-estime une capacité livrée. *(traite V17, E23)* — Le Launcher ne redit plus l'état d'intégration : il décrit ce qui marche et renvoie au statut.
- [x] **L2-14 · consigner · `docs/monographie/REGISTRE-EDITION-2.md`** — Inscrire les corrections de la monographie : « temps réel » (avant-propos, conclusion), « société/culture » (note de l'auteur), sous-estimation de l'ingestion ECHOS (ch. 1), du packaging et de l'orchestration (ch. 14, 15), et les emplois de « habitants » pour les agents de LIVEX (4b, 05-syne/01). Raison : D3 interdit la retouche en place. *(traite V11, V12, V13, V14, V15)* — Registre complété par la section 5 « Termes abandonnés ».
- [x] **L2-15 · actualiser · `docs/presentation/FAQ.md:§7`** — Présenter les objectifs de charge comme « cibles datées, non atteintes à ce jour », avec renvoi au document de mesures ; retirer la formulation d'objectif sans statut. Raison : une cible présentée comme un acquis. *(traite V18)* — Chiffres retirés ; la FAQ renvoie aux cibles et au relevé daté.

---

## L3 — Contenu manquant

**Fichiers touchés** : `docs/LIRE-UNE-MESURE.md` (créé) · `docs/governance/PORTES-G0-G8.md` (créé) · `docs/DEMARRER-V2.md` (créé) · `docs/presentation/PROMESSES-ET-LIMITES.md` (créé) · `docs/ETAT-DES-MODULES.md` (créé) · `docs/governance/CHIFFRES-CANONIQUES.md` (créé) · `docs/experiments/EXECUTER-UN-PROTOCOLE.md` (créé) · `docs/experiments/README.md` · `docs/INSTALLATION.md` · `docs/prism/README.md` · `README.md` · `docs/README.md`

- [x] **L3-01 · créer · `docs/LIRE-UNE-MESURE.md`** — Définir : périmètres (tick hôte, round-trip, décision SYNE), médiane, p95, erreur-type, seuil de variance, provenance d'un relevé, et la règle « un budget se lit sur son périmètre ». Raison : ces définitions n'existent que dans un JSON de relevé. *(manque)* — Page neuve : `docs/LIRE-UNE-MESURE.md`, périmètres nommés comme dans `prism/PERFORMANCE.md`.
- [x] **L3-02 · créer · `docs/governance/PORTES-G0-G8.md`** — Registre unique : définition, critère, date, preuve, statut de chaque porte. Raison : les portes sont définies, rapportées et contredites dans trois dossiers. *(manque)* — Registre neuf : `docs/governance/PORTES-G0-G8.md`. Il signale que trois échelles de portes coexistent (PRISM, Launcher, ECHOS) et que plusieurs critères ne sont pas écrits.
- [x] **L3-03 · créer · `docs/DEMARRER-V2.md`** — Mode d'emploi de la pile 2.0 installée : Launcher, modes Hôte/Viewer, Play/Pause/Stop, viewer facultatif, et ce qui reste non validé (graphique Linux, B8). Raison : aucun mode d'emploi pour un utilisateur de la release. *(manque)* — Page neuve : `docs/DEMARRER-V2.md`, du diagnostic à la session pilotée, avec ce qui reste non validé.
- [x] **L3-04 · créer · `docs/presentation/PROMESSES-ET-LIMITES.md`** — Page « ce qui est vrai, ce qui est faux, ce qui n'est pas mesuré » : temps réel, intelligence, apprentissage, société, LLM, échelle. Raison : la FAQ ne couvre pas les promesses qui font douter. *(manque)* — Page neuve : `docs/presentation/PROMESSES-ET-LIMITES.md` — vrai, faux, non mesuré, source par sujet.
- [x] **L3-05 · créer · `docs/ETAT-DES-MODULES.md`** — Lister les capacités livrées mais désactivées par défaut et l'effet de leur activation. Raison : l'information n'existe que dans un chapitre de la monographie figée. *(manque)* — Page neuve : `docs/ETAT-DES-MODULES.md`. Liste établie à partir des mentions « désactivé par défaut » du dépôt ; elle n'est pas exhaustive et le dit.
- [x] **L3-06 · créer · `docs/governance/CHIFFRES-CANONIQUES.md`** — Squelette d'une table unique : composant, version, compteur, date, commande, source. Contenu rempli en L4. Raison : aucun point de vérité unique pour les chiffres. *(manque)* — Squelette neuf : `docs/governance/CHIFFRES-CANONIQUES.md`, tables vides. Le contenu est renvoyé au lot L4.
- [x] **L3-07 · créer · `docs/experiments/EXECUTER-UN-PROTOCOLE.md`** — Décrire ce qui manque pour qu'un protocole soit exécutable, et l'état de chaque pack. Raison : les protocoles sont publiés mais non exécutables. *(manque)* — Page neuve : `docs/experiments/EXECUTER-UN-PROTOCOLE.md` — conditions à remplir et état de chaque protocole.
- [x] **L3-08 · actualiser · `docs/experiments/README.md`** — Ajouter en tête un bandeau « Aucun run exécuté ; protocoles non exécutables en l'état » et un renvoi vers L3-07. Raison : la règle est enterrée au milieu du document. *(manque)* — Bandeau « aucun run exécuté, protocoles non exécutables » en tête de `docs/experiments/README.md`, avec renvoi.
- [x] **L3-09 · actualiser · `docs/INSTALLATION.md`** — Ajouter une section « Pile 2.0 » renvoyant à `DEMARRER-V2.md`, et retirer la description du viewer comme « aperçu autonome seulement ». Raison : le guide de démarrage ignore la pile que le README met en avant. *(manque)* — Section « Pile 2.0 » ajoutée dans `docs/INSTALLATION.md` ; la phrase du viewer « aperçu autonome » est remplacée par le lancement depuis le Launcher.
- [x] **L3-10 · actualiser · `docs/prism/README.md`** — Ajouter un index des rapports de porte, des benchmarks et du registre G0–G8. Raison : dossier de 32 documents sans carte des preuves. *(navigation)* — Section « Carte des preuves » ajoutée dans `docs/prism/README.md` : rapports de porte, benchmarks, profils de mesure, démarrage manuel.

---

## L4 — Chiffres et versions (dernier)

**Fichiers touchés** : `docs/governance/CHIFFRES-CANONIQUES.md` · `README.md` · `docs/INSTALLATION.md` · `docs/ARCHITECTURE.md` · `docs/VERSIONING.md` · `docs/echos/README.md` · `docs/prism/README.md` · `docs/prism/VISION.md` · `docs/prism/TESTING.md` · `docs/prism/ROADMAP.md` · `docs/prism/PERFORMANCE.md` · `docs/README.md` · `docs/governance/LIVEX-CURRENT-STATUS.md` · `docs/syne/PERFORMANCE.md` · `docs/monographie/annexes/annexes-chronologie.md` · `docs/installer/README.md` · `docs/monographie/REGISTRE-EDITION-2.md` · `site/src/pages/technique/index.astro` · `syne.astro` · `site/src/data/claims.ts` · `site/public/llms.txt` *(SITE, passe 3)*

Règle du lot : ne recopier aucune valeur ici. Lire la source, citer la commande, dater.

- [x] **L4-01 · actualiser · `README.md:55,118,256`, `docs/INSTALLATION.md:18`, `docs/echos/README.md:14`** — Remplacer `0.18.0` par la version de `syne/component.json`, et citer le manifeste en source. Raison : version périmée dans trois documents. *(traite E01)* — SYNE 0.18.0 → 0.19.0 dans le README, l'installation et le README ECHOS ; source : `syne/component.json`.
- [x] **L4-02 · actualiser · `docs/ARCHITECTURE.md:105`, `docs/INSTALLATION.md:18`** — Remplacer `contrat 0.6.0` par la valeur de `ObservabilityContract.Version`, et citer le fichier. Raison : trois bumps additifs non répercutés. *(traite E02)* — Contrat d'observabilité 0.6.0 → 0.9.0 ; source : `ObservabilityContract.cs` (constante `Version`).
- [ ] **L4-03 · actualiser (SITE, passe 3) · `site/src/pages/technique/index.astro`, `technique/syne.astro`, `site/public/llms.txt`, `site/src/data/claims.ts`** — Aligner versions et total de tests sur `CHIFFRES-CANONIQUES.md` ; corriger la mention « source : LIVEX-CURRENT-STATUS §2 » qui ne soutient pas le chiffre affiché. Raison : le site cite une source qui le contredit. *(traite E18, E05)* — **Passe 3 (site vitrine) : hors de ce lot.**
- [x] **L4-04 · actualiser · `README.md:56`, `docs/prism/VISION.md:4`, `docs/prism/TESTING.md:4`, `docs/README.md:94`** — Remplacer le compte PRISM par celui du relevé de `CHIFFRES-CANONIQUES.md` ; renvoyer à la date. Raison : compte antérieur au dernier lot de tests. *(traite E03)* — Comptes PRISM ramenés à un renvoi daté : `README.md`, `docs/prism/VISION.md`, `docs/prism/TESTING.md` pointent vers `CHIFFRES-CANONIQUES.md`.
- [x] **L4-05 · actualiser · `docs/echos/README.md:7`** — Aligner le badge de tests sur le chiffre du corps du document (ligne 17), et faire du corps la source. Raison : le badge et le texte du même fichier diffèrent. *(traite E04)* — Badge ECHOS aligné sur le corps du document (419, relevé du 15/11).
- [x] **L4-06 · actualiser · `README.md:17`, `docs/prism/TESTING.md:4,178`** — Remplacer le total projet `2 164` par la somme du document d'état, et pointer vers `CHIFFRES-CANONIQUES.md`. Raison : total d'une passe antérieure. *(traite E05)* — Total 2 164 retiré ; le badge du README porte le relevé daté et renvoie à `CHIFFRES-CANONIQUES.md`.
- [x] **L4-07 · actualiser · `docs/prism/ROADMAP.md:36`** — Remplacer `2 157 / 20 ignorés` par le total du document d'état, ou supprimer la ligne et renvoyer. Raison : troisième valeur pour la même grandeur. *(traite E06)* — La valeur 2 157 n'est plus dans la feuille de route : elle ne subsiste que dans le journal daté du 15/11, qui ne se réécrit pas. Aucune modification nécessaire.
- [x] **L4-08 · actualiser · `docs/VERSIONING.md:§8`, `docs/INSTALLATION.md:14`** — Marquer `schéma SQLite v6` comme donnée de la release V1, et renvoyer à `echos/echos/storage/sqlite.py` pour l'arbre courant. Raison : valeur V1 lue comme valeur actuelle. *(traite E07)* — Schéma SQLite v6 marqué comme donnée de la release V1 dans `VERSIONING.md` §8.
- [ ] **L4-09 · actualiser · `README.md:67,206`, `docs/governance/LIVEX-CURRENT-STATUS.md`** — Remplacer le chiffre de tick à 100 agents présenté comme état courant par la dernière mesure datée, avec son JSON et son périmètre. Raison : mesure antérieure aux optimisations. *(traite E08)* — **L4b : attend la clôture de la revue.**
- [ ] **L4-10 · actualiser · `README.md:207`** — Retirer « 850 ms — dernière mesure valide » et renvoyer au relevé le plus récent conservé. Raison : qualification « dernière » devenue fausse. *(traite E09)* — **L4b : attend la clôture de la revue.**
- [ ] **L4-11 · actualiser · `docs/prism/PERFORMANCE.md:33,57,75,92,107,185`** — Pour chaque relevé cité et absent de `benchmarks/` : soit ajouter le JSON, soit marquer « relevé non conservé, chiffres non rejouables ». Raison : six renvois morts. *(traite E10)* — **L4b : attend la clôture de la revue.**
- [ ] **L4-12 · actualiser · `docs/prism/PERFORMANCE.md:23`** — Remplacer « SYNE seul ≥ 505 t/s à 1 000 entités » par le chiffre de `docs/syne/PERFORMANCE.md §9.2`, qui révoque explicitement le 505. Raison : chiffre retiré par son propre document. *(traite E11)* — **L4b : attend la clôture de la revue.**
- [ ] **L4-13 · actualiser · `README.md:196`** — Aligner le débit à 1 000 agents sur `docs/syne/PERFORMANCE.md §9.2`, ou supprimer la ligne et renvoyer. Raison : deux valeurs pour la même mesure. *(traite E12)* — **L4b : attend la clôture de la revue.**
- [x] **L4-14 · actualiser · `docs/presentation/FAQ.md:86-87`** — Remplacer « moteur 0.15.0, contrat 0.4.0 » par les versions courantes lues à la source. Raison : versions de deux jalons en retard. *(traite E14)* — FAQ : moteur 0.15.0 et contrat snapshot 0.4.0 → 0.19.0 et 0.9.0.
- [ ] **L4-15 · actualiser · `docs/monographie/annexes/annexes-chronologie.md:41`** — Marquer la ligne comme relevé d'époque, ou renvoyer au statut ; ne pas retoucher le corps. Raison : compteurs V1 anciens, et D3 fige le livre. *(traite E15)* — **L4b : attend la clôture de la revue.**
- [ ] **L4-16 · actualiser · `README.md:67`** — Retirer « le levier identifié est la suppression des recherches de chemin rejouées (PRISM-143) » ; écrire que ce levier a été mesuré et retiré, avec renvoi au rapport. Raison : levier abandonné présenté comme piste. *(traite E16)* — **L4b : attend la clôture de la revue.**
- [x] **L4-17 · actualiser · `docs/installer/README.md:14,84,89`** — Décrire PRISM comme composant facultatif conformément à `installer/build/components.json`, et non comme « composant de base coché par défaut ». Raison : le manifeste fait foi et dit l'inverse. *(traite E19)* — PRISM décrit comme composant facultatif au manifeste (`mandatory: false`), proposé coché par défaut ; l'arbitrage produit reste cité.
- [x] **L4-18 · actualiser · `docs/prism/README.md:4`** — Réécrire la ligne de statut : P11 livrée, G2 franchie, G6 ouverte ; supprimer « INSTALLATEUR OUVERT » et « G2 ET G6 OUVERTES ». Raison : l'en-tête contredit le corps du même document. *(traite E22)* — En-tête PRISM réécrit : P11 livrée, G2 à G5 franchies, G1 ouverte non bloquante, G6 bloquante, G7 et G8 non exécutables, G0 à reconduire.
- [x] **L4-19 · consigner · `docs/monographie/REGISTRE-EDITION-2.md`** — Inscrire les deux notes de version internes au livre (sommaire et chapitre des contrats) et leur remplacement par le renvoi au statut. Raison : D3 interdit la retouche. *(traite E25)* — Registre de l'édition 2 : section 6 sur les notes de version internes au livre.
- [x] **L4-20 · remplir · `docs/governance/CHIFFRES-CANONIQUES.md`** — Renseigner la table (versions, compteurs, dates, commandes) et faire pointer les badges du README vers ce fichier. Raison : point de vérité unique. *(manque)* — Table remplie : versions figées avec source et commande, comptes de tests du dernier relevé archivé, date de lecture 12/12/2026.
- [x] **L4-21 · actualiser · `docs/VERSIONING.md`** — Ajouter la règle : « toute valeur publiée cite sa date et la commande du relevé ; aucune valeur recopiée d'un autre document ». Raison : les écarts viennent tous d'une recopie. *(règle)* — `VERSIONING.md` §9 : une valeur publiée cite sa date, sa source et sa commande ; aucune recopie entre documents.
- [ ] **L4-22 · vérifier · ensemble du corpus** — Contrôle final : aucune page ne publie un chiffre sans date ni renvoi à `CHIFFRES-CANONIQUES.md`. Commande de contrôle dans la section 4. Raison : empêcher le retour des écarts. *(contrôle)* — **L4b : attend la clôture de la revue.**

---

## 2. Traçabilité des 26 écarts

| Écart | Ligne(s) | Écart | Ligne(s) |
|:--|:--|:--|:--|
| E01 version SYNE | L4-01 | E14 contrat du mock | L4-14 |
| E02 contrat d'observabilité | L4-02 | E15 compteurs chronologie | L4-15 |
| E03 compte PRISM | L4-04 | E16 levier PRISM-143 | L4-16 |
| E04 badge ECHOS | L4-05 | E17 « dix dimensions » | L2-09 |
| E05 total projet 2 164 | L4-06, L4-03 | E18 versions du site | L4-03 |
| E06 total 2 157 | L4-07 | E19 PRISM facultatif | L4-17 |
| E07 SQLite v6 | L4-08 | E20 `docs/codebase/` | L1-12 |
| E08 tick 100 agents | L4-09 | E21 monographie « en cours » | L1-12 |
| E09 « dernière mesure » 850 | L4-10 | E22 en-tête PRISM | L4-18 |
| E10 six JSON absents | L4-11 | E23 Launcher à intégrer | L2-13 |
| E11 505 t/s | L4-12 | E24 ingestion non branchée | L2-12 |
| E12 2,9 t/s | L4-13 | E25 versions dans le livre | L4-19 |
| E13 « 98 tests » | L1-06 | E26 contrat 2.0.0 non indexé | L1-25 |

## 3. Traçabilité des 18 passages

| Passage | Ligne | Passage | Ligne |
|:--|:--|:--|:--|
| V01 temps réel (VISION) | L1-03 | V10 temps réel (Launcher) | L1-26 |
| V02 instrument valide | L1-04 | V11 temps réel (avant-propos) | L2-14 |
| V03 « qui parle » | L1-05 | V12 société/culture (note) | L2-14, L2-06 |
| V04 98 tests + attaque | L1-06 | V13 ECHOS non branchée | L2-14 |
| V05 adaptateur LLM | L1-07 | V14 ingestion « reste » | L2-14 |
| V06 monde 2D 500×500 | L1-08 | V15 temps réel + Launcher (conclusion) | L2-14 |
| V07 instrument validable (SYNE) | L2-08 | V16 ingestion (ARCHITECTURE) | L2-12 |
| V08 plan 2D logique (SYNE) | L2-07 | V17 cycle Launcher | L2-13 |
| V09 dix dimensions (ECHOS) | L2-09 | V18 objectifs sans date (FAQ) | L2-15 |

## 4. Contrôle de complétude

```bash
# 1. Toutes les cases du plan
grep -c '^- \[ \]' docs/governance/PLAN-MAJ-DOCUMENTATION-2026-12-12.md

# 2. Aucun écart ni passage orphelin (chaque identifiant doit apparaître dans une ligne de lot)
for id in E01 E02 E03 E04 E05 E06 E07 E08 E09 E10 E11 E12 E13 E14 E15 E16 E17 E18 E19 E20 E21 E22 E23 E24 E25 E26; do
  grep -q "$id" docs/governance/PLAN-MAJ-DOCUMENTATION-2026-12-12.md || echo "ORPHELIN $id"
done
for id in V01 V02 V03 V04 V05 V06 V07 V08 V09 V10 V11 V12 V13 V14 V15 V16 V17 V18; do
  grep -q "$id" docs/governance/PLAN-MAJ-DOCUMENTATION-2026-12-12.md || echo "ORPHELIN $id"
done

# 3. Aucun chiffre publié sans source (après L4)
grep -rn "ms/tick\|t/s\|tests" README.md docs --include=*.md | grep -v "CHIFFRES-CANONIQUES" | grep -v "PLAN-MAJ" | head
```

## 5. Hors périmètre de cette passe

- Le site Astro (passe 3) : seules les lignes `SITE` sont planifiées.
- Le corps de la monographie (édition 2) : seules les lignes `REGISTRE-EDITION-2` sont planifiées.
- Les ADR : aucune décision d'architecture n'est réécrite.
- Les chiffres eux-mêmes : ils sont lus à la source, jamais décidés ici.

## 6. Termes abandonnés

| Terme retiré | Terme retenu | Raison | Appliqué |
|---|---|---|---|
| habitant | agent | Personnages scriptés que le projet critique, pas des agents autonomes. | Registre de l'édition 2, § 5 |
| entité, seul | agent | Terme générique réservé aux définitions abstraites (BDI, ontologie). | Glossaire, entrée `Agent (entité)` |
| scénario, pour un cas de test | profil | « Scénario » désigne un récit prescrit ; un cas de test est un profil. | Glossaire, entrée `Profil` |
| jalon | porte | Une seule échelle de décision ; « jalon » servait aussi pour de simples passages. | `prism/VISION.md`, `prism/README.md` |
| société, culture, comme acquis | groupe, communauté, transmission | Non mesurés : horizon de recherche. | Glossaire, entrées `Société` et `Culture` |

Ces cinq termes restent dans les documents figés et dans les journaux (monographie, `CHANGELOG.md`, revues datées). Aucun n'est réécrit rétroactivement.

Portée limitée pour `jalon` : ECHOS l'emploie pour ses phases de développement (« jalon ph6 »). Ce sens reste admis ; seul l'emploi de « jalon » pour une **porte de décision** est banni.

## 7. Réponses du propriétaire sur le vocabulaire (12 décembre 2026)

Les cinq questions du lot L2 sont tranchées. Elles sont appliquées dans `docs/presentation/GLOSSARY.md`.

1. **Entité** — terme générique, admis seulement dans les définitions abstraites (BDI, ontologie) et interdit ailleurs. Il reste au vocabulaire, avec cet usage restreint.
2. **Monde et simulation** — deux entrées distinctes. Le monde est l'espace voxel tenu par PRISM ; la simulation est l'exécution complète, avec ses agents et son tick.
3. **Campagne et session** — une campagne peut vivre sur plusieurs sessions. La campagne est l'ensemble des runs avec graines, paramètres et cadre d'expérience ; la session est l'exécution lancée et observée, côté Launcher et viewer.
4. **Score d'émergence** — devient **indice d'émergence**, aligné sur l'indice de viabilité dynamique. Le renommage est appliqué aux documents courants ; les noms de code (`EmergenceScore`, champs d'API) ne changent pas.
5. **Communauté** — définie comme un ensemble de **groupes persistants**, ce que E1 Colonies mesure ; si la mesure ne soutient pas le mot, le mot reste un horizon.

## 8. Voix et règle d'édition (12 décembre 2026)

- `docs/presentation/VISION.md` est le **document de cadrage** du propriétaire : il présente l'idée, les objectifs et la direction. Il peut affirmer un cap et parler au futur. Il ne peut pas présenter un souhait comme un résultat.
- La monographie est un **livre figé et daté, réécrit par éditions**. Son bandeau dit l'édition, la primauté de la documentation du dépôt pour l'état courant, et la prochaine édition à la livraison de la V2. Ce n'est pas un avertissement de péremption.
- « Société » et « culture » restent un **horizon de recherche** issu de l'émergence comportementale, jamais un fait mesurable aujourd'hui.

## 9. Questions ouvertes au propriétaire (12 décembre 2026)

1. **Pack E1 Colonies** : le pack `livex_e1_colonies` n'existe pas et le bloc `groups.coPresenceTrust` manque dans ses surcouches. C'est un blocage d'expérience, pas de documentation. Rien n'a été créé ici.
2. **`livex-launcher --check`** : la commande n'a jamais été exécutée dans cette passe. Aucune sortie réelle n'est citée ; le mode d'emploi décrit ce qu'elle est censée faire. À lancer sur une machine propre.
3. **Critère de clôture de G1** : il reste à écrire si le budget est révisé par décision.
