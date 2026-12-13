# Préparation de l'édition 2

**Objet** : dossier de préparation de la prochaine édition de la monographie.
**Règle** : le livre est figé et daté, réécrit par éditions. L'édition en cours reste intacte ; rien de ce dossier ne modifie un chapitre.
**Décision** : la documentation du dépôt fait foi pour l'état courant. La prochaine édition paraîtra à la livraison de la V2.
**Sources** : les chemins cités dans chaque section. Aucune valeur n'est recopiée ici : les chiffres se lisent dans [`../governance/CHIFFRES-CANONIQUES.md`](../governance/CHIFFRES-CANONIQUES.md).

---

## 1. La carte du livre

Quarante-neuf chapitres existent : quarante-cinq chapitres numérotés et quatre ouvertures de partie. Deux chapitres sont à créer. Une ligne par chapitre, pas plus.

Sur ces quarante-neuf : **trente-trois justes**, **six périmés**, **dix à réécrire**. Aucun n'est à supprimer : l'histoire de la V1 reste utile, à condition d'être datée. Les treize annexes ont leur propre tableau, plus bas.

États : **juste** (le texte tient), **périmé** (des faits ont bougé), **à réécrire** (le cadre du chapitre est faux), **à créer**.

### Liminaires

| Chapitre | État | Ce qu'il devra dire |
| :-- | :-- | :-- |
| Avant-propos | juste | Garder la promesse de lecture ; remplacer la note d'état par un renvoi au statut daté. |
| Note de l'auteur | juste | Garder la question ; ajouter la réserve sur société et culture (registre M02). |
| Conventions de lecture | juste | Ajouter « indice » à la liste des mots fixés. |
| Sommaire général | périmé | Retirer la note de version interne ; renvoyer au statut (registre M07). |

### Partie I — la question et ses fondements

| Chapitre | État | Ce qu'il devra dire |
| :-- | :-- | :-- |
| 1. Introduction | juste | Inchangé, hors renvoi à l'édition. |
| 2. Mondes scriptés | juste | Inchangé. |
| 2b. Question décomposée | juste | Inchangé. |
| 3. Six lignées | juste | Ajouter les références parues depuis, sans réécrire. |
| 3b. Concepts et références | juste | Inchangé. |
| 4. Méthode | juste | Inchangé ; c'est le chapitre qui fonde le refus des chiffres sans source. |
| 4b. Vision et architecture | à réécrire | Décrire la V2 réelle : PRISM autorité du monde, SYNE cognition, Launcher orchestration. |

### Partie II — les composants

| Chapitre | État | Ce qu'il devra dire |
| :-- | :-- | :-- |
| 5. SYNE (ouverture) | juste | Garder ; le récit du monde autonome devient un fait de V1. |
| 5-I. La terre et son métabolisme | à réécrire | Le monde et ses ressources ont quitté SYNE : raconter l'extraction et ce qui reste. |
| 5-II. Décision de l'agent | juste | Inchangé ; ajouter l'instrumentation nouvelle. |
| 5-III. Boucle de simulation | juste | Inchangé. |
| 5-IV. Persistance | juste | Inchangé. |
| 5-V. Contrats | périmé | Écrire le contrat d'observabilité courant, daté, et renvoyer au code. |
| 5-VI. Configuration | périmé | Renvoyer aux fichiers de configuration ; ne plus figer de valeurs de calibration. |
| 5-VII. Systèmes collectifs | juste | Aligner « groupe » sur la définition mesurée, sans leader prescrit. |
| 5-VIII. Communication | juste | Inchangé ; signaler le relais désactivé par défaut. |
| 5-IX. Traits | juste | Remplacer « habitants » par « agents » (registre M10). |
| 5-X. Besoins et dérive | juste | Inchangé. |
| 5-XI. Perception et croyances | juste | Inchangé. |
| 5-XII. Utilité et risque | juste | Inchangé. |
| 6. ECHOS (ouverture) | juste | Inchangé. |
| 6-I. Architecture et ingestion | juste | Ajouter l'ingestion PRISM branchée. |
| 6-II. Métriques | périmé | Écrire « indice d'émergence », pas « score ». |
| 6-III. Analyse causale | juste | Inchangé. |
| 6-IV. API | juste | Inchangé. |
| 6-V. Outils mathématiques | juste | Inchangé. |
| 6-VI. Formules des métriques | juste | Inchangé. |
| 6-VII. Indice de viabilité | juste | Dire que la spécification n'est pas encore implémentée. |
| 6-VIII. Composites et causalité | juste | Inchangé. |
| 7. PRISM (ouverture) | juste | Garder la V1 comme histoire, la V2 comme présent. |
| 7-I. Projet Unreal | juste | Repère historique, à garder tel quel. |
| 7-II. Plugin LDK | juste | Repère historique. |
| 7-III. Échelle et transport | juste | Repère historique. |
| 7-IV. Flux et rendu | juste | Repère historique. |
| 7-V. PRISM V2 | à réécrire | Décrire la session réelle : modes Hôte et Viewer, pilotage, viewer facultatif. |
| 8. Launcher (ouverture) | juste | Inchangé. |
| 8-I. Orchestration | à réécrire | Décrire la session V2 pilotée, plus le « reste à intégrer ». |
| 8-II. Campagnes et `.livexp` | périmé | Vérifier le format contre le code ; ajouter le paquet scellé. |
| 8-III. Observabilité | à réécrire | Décrire les niveaux réellement livrés, et la supervision V2. |
| 8-IV. Paquet, flux, réseau | à réécrire | Aligner sur les manifestes et le transport actuels. |

### Partie III — pratiques, preuves et limites

| Chapitre | État | Ce qu'il devra dire |
| :-- | :-- | :-- |
| 9. Installateur | à réécrire | PRISM y est facultatif au manifeste, proposé coché par défaut. |
| 9b. Exigences et parcours | périmé | Aligner sur le manifeste et sur le parcours réel. |
| 10. Intégration système | périmé | L'ingestion PRISM est branchée ; décrire le cycle réel. |
| 10b. Le monde en production (à créer) | à créer | Territoires, journal du monde, chaîne de fabrication, récolte de pierre. |
| 11. Reproductibilité | juste | Inchangé ; les empreintes citées se lisent à la source. |
| 12. Campagnes comme enquêtes | à réécrire | Écrire qu'aucune campagne scientifique n'a eu lieu ; décrire le protocole, pas un résultat. |
| 12b. L'état réel des expériences (à créer) | à créer | Ce qui manque pour exécuter E1 à E7, et pourquoi le livre ne conclut pas. |
| 13. Résultats et observables | à réécrire | Retirer tout résultat présenté comme acquis ; ne garder que ce qui est mesuré et daté. |
| 14. Limites réelles | juste | Ajouter les limites nouvelles : portes sans preuve, protocoles non exécutables. |
| 15. Conclusion | à réécrire | Conclure sur la question, pas sur un résultat qui n'existe pas. |
| 16. Bibliographie | juste | Ajouter les références parues depuis l'édition. |

### Annexes

| Annexe | État | Ce qu'elle devra dire |
| :-- | :-- | :-- |
| A. Architecture détaillée | périmé | Aligner sur la V2. |
| B. Dictionnaire des métriques | juste | Renommer l'indice d'émergence. |
| C. Contrats | périmé | Versions et schémas courants, lus à la source. |
| D. Schémas d'architecture | périmé | Le schéma du couplage date du 4 novembre. |
| E. Glossaire | juste | Le glossaire du dépôt fait foi ; l'annexe garde la formulation d'édition. |
| F. Chronologie | périmé | Ajouter la période écoulée, marquer les relevés d'époque. |
| G. Benchmarks et performances | à réécrire | Attendre la clôture de la revue technique. |
| H. Questions de recherche | juste | Inchangé. |
| I. Paramètres et bases | périmé | Renvoyer aux fichiers ; ne pas figer de valeurs. |
| J. Décisions d'architecture | juste | Ajouter les ADR postérieures. |
| K. Du prototype à la version décrite | juste | Inchangé. |
| L. Feuille de route | périmé | Réécrire l'état des portes et des expériences. |
| M. Schémas réels | périmé | Redessiner sur le code. |

---

## 2. Ce qui est faux aujourd'hui

Aucune valeur n'est recopiée : la colonne « fait réel » dit quoi lire, et où. Le registre de l'édition (`REGISTRE-EDITION-2.md`) porte les entrées M01 à M12 ; cette table les range par chapitre.

| Chapitre | Affirmation du livre | Fait réel | Source |
| :-- | :-- | :-- | :-- |
| 4b, 5-I | SYNE porte le monde ; PRISM le représente | En V2, PRISM est l'autorité du monde et SYNE garde la cognition | `docs/prism/README.md`, `docs/prism/RESPONSIBILITIES.md` |
| 5-V | Le contrat d'observabilité est à une version antérieure | Le contrat a été étendu plusieurs fois depuis ; la valeur courante est dans le code | `syne/Simulation.Core/Observability/ObservabilityContract.cs` |
| 5-VI, annexe I | Valeurs de calibration figées | Les défauts ont changé depuis l'édition | `docs/syne/CONFIGURATION.md` |
| 6-II | « score d'émergence » | Le mot retenu est « indice d'émergence » | `docs/presentation/GLOSSARY.md` |
| 7-V, 15 | Le cycle d'orchestration V2 reste à intégrer | La session V2 se pilote en modes Hôte et Viewer | `docs/launcher/README.md`, `docs/governance/PORTES-G0-G8.md` |
| 8-I | Le Launcher ne connaît pas encore PRISM V2 | Il reconnaît son manifeste et pilote la session | `docs/launcher/README.md` |
| 9, 9b | PRISM est un composant de base | Il est facultatif au manifeste, proposé coché par défaut | `installer/build/components.json` |
| 10 | L'ingestion PRISM n'est pas branchée | Elle est branchée et appelée par le cycle de production | `docs/ARCHITECTURE.md` |
| 12, 13 | Des campagnes et des résultats sont présentés | Aucune expérience E1 à E7 n'a été exécutée | `docs/experiments/EXECUTER-UN-PROTOCOLE.md` |
| 14, avant-propos | « en temps réel » | Le projet ne promet pas le temps réel | `README.md`, `docs/presentation/VISION.md` |
| 5-IX, 4b | « habitants » pour les agents | Le mot est réservé aux mondes scriptés | `docs/presentation/GLOSSARY.md` |
| 7-V, 8-III | L'état de la V2 est celui du 4 novembre | Les portes G2 à G5 sont franchies, G6 est bloquante | `docs/governance/PORTES-G0-G8.md` |

---

## 3. Ce que l'édition 2 doit ajouter

Ce qui s'est passé depuis l'édition et mérite une place dans un livre. Une ligne par sujet.

| Sujet | Ce que le chapitre devra raconter | Source |
| :-- | :-- | :-- |
| La V2 couplée | Deux moteurs, un contrat : PRISM tient le monde, SYNE décide, ECHOS observe. Raconter la séparation, pas seulement l'annoncer. | `docs/prism/README.md`, `docs/ARCHITECTURE.md` |
| Les territoires | Comment un espace devient un objet social mesuré, et ce que le modèle ne dit pas encore. | `docs/prism/DETERMINISM.md`, `docs/reviews/REV-40-PROFIL-COMPLET-2026-12-10.md` |
| Les observations allégées | Pourquoi le flux a été resserré : le coût d'un snapshot complet, et ce qu'on perd en le réduisant. | `docs/reviews/REV-47-WORLD-EVENTS-2026-12-11.md`, `docs/prism/TESTING.md` |
| Le journal du monde | `world.events` : ce qu'un événement dit de plus qu'un état, et comment il se rejoue. | `docs/prism/DETERMINISM.md`, `docs/reviews/REV-47-WORLD-EVENTS-2026-12-11.md` |
| La chaîne de fabrication | Des mains à l'outil, de l'outil à la structure : la chaîne comme raison structurelle de coopérer. | `docs/prism/CONTENT_SPEC.md`, `docs/prism/G4-R1-REPORT.md` |
| La récolte de pierre | Un matériau, trois paliers d'outils, une contrainte qui se voit dans les décisions des agents. | `docs/prism/CONTENT_SPEC.md`, `docs/prism/ASSETS.md` |
| L'état réel des expériences | Des protocoles écrits, aucun run exécuté : pourquoi c'est un état honnête, et ce qui manque. | `docs/experiments/EXECUTER-UN-PROTOCOLE.md` |
| Les modules éteints | Des capacités livrées et désactivées : ce que le livre doit dire d'un mécanisme présent mais inerte. | `docs/ETAT-DES-MODULES.md` |

---

## 4. Ce qu'elle ne peut pas écrire encore

Le livre ne raconte pas un résultat qui n'a pas eu lieu. Il le dit sans gêne : c'est une édition, pas une promesse.

| Ce qui manque | Pourquoi le livre ne peut pas l'écrire |
| :-- | :-- |
| Les expériences E1 à E7 | Aucun run scientifique n'a été exécuté ; les protocoles ne sont pas exécutables en l'état (`docs/experiments/EXECUTER-UN-PROTOCOLE.md`). |
| La porte G0 | La preuve de la revue croisée a disparu ; la porte est à reconduire (`docs/governance/PORTES-G0-G8.md`). |
| La porte G6 | Aucune session réelle archivée, aucune recette sur machine propre ; la porte est bloquante. |
| Les portes G7 et G8 | Sans protocoles exécutables, G7 ne peut pas conclure ; G8 dépend de G6 et G7. |
| Les performances et les empreintes | La revue technique les déplace encore ; le livre attend des valeurs arrêtées. |
| Une conclusion sur l'émergence | Elle demanderait les expériences ci-dessus. Le chapitre 15 conclura sur la question, pas sur un résultat. |

Formulation à reprendre dans le livre : « à la date de cette édition, l'expérience n'a pas été conduite ». Ce n'est pas un aveu, c'est une information.

---

## 5. Le plan de rédaction

L'ordre suit la dépendance des faits, pas l'ordre des chapitres.

1. **D'abord le cadre** : avant-propos, sommaire, conventions. Poser la date de l'édition et la règle « la documentation du dépôt fait foi ». Rien à mesurer.
2. **Ensuite les chapitres de méthode** (1 à 4, 11) : ils ne dépendent pas de l'état du code. Les relire, pas les réécrire.
3. **Puis la V2** (4b, 5-I, 5-V, 6-I, 7-V, 8-I, 8-IV, 10) : c'est le cœur du travail. Chaque affirmation se vérifie dans le code ou dans un manifeste.
4. **Puis le monde en production** (10b, à créer) : territoires, journal, fabrication, pierre.
5. **Puis les preuves** (12, 12b à créer, 13) : écrire ce qui a été mesuré, et surtout ce qui ne l'a pas été.
6. **Enfin les finales** (14, 15, 16) et les annexes.

Ce qui attend la clôture de la revue technique : le chapitre 13, l'annexe G (benchmarks) et toute valeur de performance ou d'empreinte. Le reste peut s'écrire avant.

Ce qui attend la livraison de la V2 : l'édition elle-même. Une édition datée annonce une version livrée ; elle ne précède pas sa livraison.

---

## 6. Brouillons en cours

Les quatre premiers chapitres réécrits vivent dans [`edition-2/`](edition-2/README.md). Ce sont des brouillons, pas des chapitres : le livre daté reste intact.

## 7. Contrôle de ce dossier

- Aucun chapitre du livre n'a été modifié.
- Aucune valeur n'est recopiée : chaque ligne renvoie à une source.
- Aucune promesse n'est ajoutée : la section 4 liste ce qui manque.
- Les états de la section 1 se comptent : voir la phrase d'ouverture et le tableau des annexes.
