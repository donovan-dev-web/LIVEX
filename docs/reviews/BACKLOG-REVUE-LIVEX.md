# Backlog proposé — alignement et validation LIVEX

**Statut** : propositions issues de la revue; aucun ticket GitHub n’a été créé.
**Dernière mise à jour** : 10 décembre 2026.
**Identifiants** : alias locaux `REV-*`, à remplacer par les identifiants du dépôt après vérification des doublons.
**Référence d’ordre** : [roadmap d’alignement](ROADMAP-ALIGNEMENT-LIVEX.md).
**Phase 1 — réalisation** : tous les critères de code, d’intégration, de profil et de préparation ci-dessous; les campagnes scientifiques sont exclues.
**Phase 2 — campagnes** : autre agent IA, après handoff et validation des portes R5/R6.
**Branche (prérequis dur)** : toutes les phases restantes font partie de la revue de consolidation et restent sur la branche `review/projet-v2`. La branche ne se pousse pas, et **PR vers develop uniquement après clôture de la revue de consolidation** : aucun point de ce backlog n'ouvre de PR vers `develop`.

## Note — refonte ECHOS V3 (décision du 10 décembre 2026)

Toute la partie **analyse ECHOS est mise de côté pour la V2**. Une refonte complète d'ECHOS est
prévue en V3, et la V2 recentre la priorité sur les capacités SYNE↔PRISM et sur l'activation de
tous les modules ensemble.

Conséquence sur ce backlog :

- **REV-50** (inférence de colonies) et **REV-53** (métrique d'influence) ne sont plus des
  bloquants P1 ; ils passent en « différé — refonte ECHOS V3 ».
- Les tickets de capacité (production, échanges, territoires, engagements, couplage) restent en
  priorité : sans eux, la V3 n'aurait rien à analyser.

Ce que la V2 doit continuer d'émettre pour que l'analyse V3 reste possible :

| À émettre | Pourquoi |
| :-- | :-- |
| Position et trajectoire par agent et par tick | colonies (proximité, stabilité), réorganisation, territoires |
| Trace de décision : tick, agent, `DesireKind`, cible, issue | influence, chaînes causales, causalité des bascules |
| Événements sociaux : émission, réception, portée, changement de confiance | coopération, groupes, alliances |
| Inventaire et chaîne de production par agent, étape et issue | économie, spécialisation, inégalité de stocks |
| Règlements d'échange et transferts | commerce, confiance, division du travail |
| Perturbation appliquée avec son tick et sa nature | résilience, retour à la normale |
| Identité du run : graine, `contentHash`, version du moteur, tick de départ | comparaison, reproductibilité, premier tick de divergence |

Rien de tout cela ne demande un calcul nouveau côté V2 : ces flux existent ou sont nommés par
REV-46. La règle est de ne pas les retirer faute d'usage immédiat, et de ne pas les rendre
silencieux en attendant la V3.

## Tickets proposés

| ID provisoire | Priorité | Sujet | Dépendances | Critères d’acceptation |
|---|---:|---|---|---|
| REV-01 | P0 | Fixer les autorités et le contrat causal du tick SYNE↔PRISM | — | Table normative des phases, états possédés, commandes, observations et événements; SYNE détient cognition et mécanismes sociaux, PRISM l’autorité physique; décisions explicites pour communication, croyances et groupes; changements de population cadrés pour la phase traditions ultérieure; exemples et contrat versionnés. Le 2.5D par colonnes est le périmètre accepté, sans ticket de revalidation. |
| REV-02 | P0 | Exécuter les mécanismes collectifs choisis dans le mode couplé | REV-01 | Les systèmes sociaux sélectionnés tournent réellement en couplage; test à plusieurs agents prouvant qu’une information reçue peut changer une décision ultérieure; les effets physiques passent par PRISM; répétitions de même seed identiques. Aucun recalage d’empreintes dans ce ticket : il appartient à REV-39. |
| REV-03 | P1 | Raccorder ou redéfinir l’arbitrage des commandes PRISM | REV-01 | Ordre canonique `(agentId, commandId, kind)` est appliqué en phase host; sémantique séquentielle explicitement sans promesse d’équité; test de permutation d’entrée; conflits (bloc, station, conteneur) vérifient gagnant, motif du perdant et conservation avant de choisir tout arbitrage de revendications. Vérifier le lien avec PRISM-055 avant création (confirmé le 10 décembre 2026 ; vérification GitHub à la création du ticket). Décisions du 10 décembre 2026 : option B (statu quo + enregistrement de chaque conflit, sans changement de trajectoire) ; biais d'identifiant écrit dans le contrat avec sa distribution observée ; randomisation de l'ordre d'incarnation et des identifiants dans les protocoles E1 à E7 (règle portée par REV-08) ; `station_busy` corrigé dans le texte ; compteur d'actions différées écrasées ; une case par agent documentée. Détail : `docs/reviews/REV-03-ARBITRAGE-2026-12-10.md` §10. L'option C/D n'entre dans REV-39 que si une expérience l'exige. Aucun recalage d’empreintes dans ce ticket : il appartient à REV-39. |
| REV-04 | P1 | Raccorder la phase `RandomUpdates` au host | REV-01 | Profil activant les mises à jour aléatoires exécute `RandomTickProcessor` puis ses consommateurs; test de propagation d’herbe piloté par seed et empreinte; profil sans cette capacité la déclare désactivée et n’affirme pas que la phase est active. Vérifier PRISM-040…045 (confirmés le 10 décembre 2026 ; vérification GitHub à la création du ticket). Décisions du 10 décembre 2026 : `updates.enabled` entier 0/1 obligatoire, refus au démarrage avec le code stable `updates.required` nommant fichier et clé, refus de `enabled: 1` sans `grass`/`dirt`, empreinte lue par le comportement (`DETERMINISM.md` §4 corrigé), clé renommée `updates.randomTicksPerRegionPerTick`, `793A…` actualisé une seule fois en REV-39, quatre fixtures de test déclarent le drapeau. Détail : `docs/reviews/REV-04-RANDOMUPDATES-2026-12-10.md` §12. Aucun recalage d’empreintes dans ce ticket : il appartient à REV-39. |
| REV-05 | P0 | Mesurer et maximiser le débit end-to-end à 100 et 500 agents | REV-01 | Harnais mesure séparément SYNE, tick PRISM, échange et round-trip; résultats 100/500 avec warm-up, au moins trois runs, médiane/p95/variance et provenance; aucun seuil fixe de ticks/s; comparer aux références historiques sans les traiter comme portes; empreintes comparées à la baseline; G1 à 1 000 reste rapportée séparément. Réutiliser PRISM-106 et les optimisations existantes sans doublonner leurs tickets. |
| REV-06 | P1 | Maintenir l’index spatial de `PrismWorldAdapter` | — | Le constructeur respecte `spatialCellSize`; après `ApplyAgentStates`, les requêtes de grille ne retrouvent pas l’agent dans l’ancienne cellule et le retrouvent dans la nouvelle; ajout/suppression et mouvements répétés restent cohérents. |
| REV-07 | P1 | Garantir le déterminisme local du couplage et documenter les écarts | REV-01 | Même build, machine, seed, configuration et état initial produisent des empreintes identiques; campagnes Windows prioritaires et Linux supportées; aucune égalité bit-à-bit intermachine exigée, mais toute divergence est attribuée au premier tick/champ et archivée. La reprise après sauvegarde manuelle est validée dans REV-12. Lier à PRISM-079 sans reprendre son exigence interplateforme comme porte. |
| REV-08 | P0 avant toute campagne scientifique | Préparer les protocoles, profils et exports | REV-01, REV-02 | Hypothèses, variables, métriques, seuils positifs quantitatifs, contrôles et exclusions préenregistrables; profils et ablations disponibles; cinq seeds et horizons définis, sans les exécuter en phase 1; exports bruts, provenance, paramètres et rapports validés par fixtures synthétiques; aucun score ECHOS exploratoire utilisé seul comme preuve. La cible exploratoire phase 2 est ≥1 résultat positif sur 5; toute confirmation et interprétation sont explicitement réservées à l’autre agent. Réutiliser PRISM-123…125 et ECHOS-130. |
| REV-09 | P1 | Réconcilier métriques, périmètres et rapports de performance | REV-05 | Écart entre round-trip R3 et B9 expliqué par mesures instrumentées comparables; budgets attachés au bon périmètre; les rapports historiques sont conservés comme tels et la baseline courante nomme son protocole; les mesures avec variance trop élevée sont qualifiées non concluantes. |
| REV-10 | P2 | Fiabiliser la chaîne de tests réels et de distribution V2 | REV-05, REV-07 | Tests Launcher conditionnels exécutés contre SYNE publié et retours environnementaux classés en skips reconnus; campagne real-components Launcher/ECHOS réussie; installation V2 sur machine propre Windows (prioritaire) et recette Linux supportée; paquet archive config, content hash, version, seed, empreintes et flux analytique. Vérifier LAUNCHER-202/INSTALLER-200 avant création. |
| REV-11 | P2 | Aligner les sources de vérité documentaires et le verrou ECHOS | — | Docs racine distinguent code existant, phase host branchée, test local et validation scientifique; dates/statuts contradictoires résolus; `uv.lock` contient toutes les dépendances de `pyproject.toml` et une vérification `uv lock --check` est propre. |
| REV-12 | P1 | Permettre le mode ouvert avec sauvegarde et reprise manuelles | REV-01, REV-07 | Simulation sans horizon prédéfini; sauvegarde atomique déclenchée par l’utilisateur de l’état PRISM, cognitif/social SYNE, RNG, tick, configuration, versions, `contentHash`, observations du dernier tick et curseurs; manifeste de commit écrit après les deux côtés; identifiants immuables; chargement/reprise sans double commande ou événement; mauvais tick/hash, manifeste absent/désaligné, checkpoint partiel ou observation altérée refusés explicitement; état repris identique au run continu sur la même machine; erreurs explicites; pas d’autosave requis. La vérification complète après arrêt/redémarrage est différée à l’agent de validation. |
| REV-13 | P2 | Rendre la vitesse du viewer configurable et mesurable | REV-05 | Contrôle utilisateur de vitesse; cadence de rendu distincte de celle des ticks et du mode headless; objectif idéal vérifié d’une journée simulée en une heure réelle (480 ticks/jour = 8 ticks/minute dans le profil courant); mesure publiée si la cible n’est pas soutenue. |
| REV-14 | P1 | Préparer le profil et le protocole E1 — Colonies | REV-02, REV-07, REV-08 | Profil nourriture/eau distribuées, communication désactivée; deux bras : (A) sans `GroupSystem`, ECHOS infère les colonies sans réinjecter les labels dans SYNE; (B) `GroupSystem` générique. Définir « groupe stable », durée, taille, contrôles et exclusions; configurer l’horizon 10 000 ticks et cinq seeds; tests synthétiques du calcul/export. Aucun run scientifique en phase 1. |
| REV-15 | P1 | Préparer le profil et le protocole E2 — Commerce | REV-02, REV-05, REV-07, REV-08 | Configurer les zones aux ressources différentes; spécialisation par expériences, sans règle « faire du commerce » ni monnaie codée; définir échange spontané, flux et dépendance mutuelle; horizon 50 000 ticks et cinq seeds; tester les métriques/exports sur fixtures. Aucun run scientifique en phase 1. |
| REV-16 | P1 | Préparer le profil et le protocole E3 — Hiérarchies | REV-02, REV-07, REV-08 | Agents identiques au départ; définir calculs de centralité, influence et interactions depuis le graphe observé, sans champ leader imposé comme preuve; seuils et contrôles prédéfinis; horizon 10 000 ticks et cinq seeds; tests synthétiques des indicateurs. Aucun run scientifique en phase 1. |
| REV-17 | P3 — phase ultérieure | Préparer le protocole E4 — Traditions | REV-02, REV-07, REV-08 | Dépend des mécanismes de population/transmission intergénérationnelle; spécifier méthodes, diffusion, persistance, contrôles, horizon 50 000 ticks et cinq seeds quand le cycle de vie sera disponible. Ne bloque pas la phase 1 prioritaire; aucune campagne. |
| REV-18 | P1 | Préparer le profil et le protocole E5 — Résilience | REV-02, REV-05, REV-07, REV-08 | Profil d’état initial stable et perturbation contrôlée (sécheresse, retrait de ressource ou catastrophe); définir mortalité, vitesse de réorganisation, nouveaux comportements et contrôle sans perturbation; horizon 50 000 ticks et cinq seeds; fixtures pour métriques/exports. Aucun run scientifique en phase 1. |
| REV-19 | P1 | Préparer le profil et le protocole E6 — Économie | REV-02, REV-05, REV-07, REV-08 | Ressources rares, besoins variés et stockage, sans monnaie/valeur d’échange prescrite; définir rareté, circulation, concentration et contrôle sans rareté; horizon 50 000 ticks et cinq seeds; fixtures pour métriques/exports. Aucun run scientifique en phase 1. |
| REV-20 | P1 | Préparer le profil et le protocole E7 — Coopération/conflit | REV-02, REV-05, REV-07, REV-08 | Deux groupes isolés puis ouverture contrôlée d’un corridor; définir échanges, conflits, alliances et contrôle avant/après; horizon 10 000 ticks et cinq seeds; fixtures pour métriques/exports. Aucun run scientifique en phase 1. |
| REV-21 | P1 | Revalider le parcours viewer manuel Launcher→PRISM→SYNE→Viewer après les correctifs du 5 décembre | REV-12, REV-13 | Play, Pause, reprise, Stop et Quitter effectifs depuis l'interface; journal et cartes mis à jour sans reconstruction de liste; défilement continu d'au moins cinq minutes sans exception de layout ni dump; arrêt viewer/SYNE/host code 0, aucun orphelin, ports libérés; preuves consignées (journal de session, liste des dumps, codes de sortie). Le ticket ne peut être clos que par une session humaine réelle, pas par les seuls tests unitaires. |
| REV-22 | P2 | Supprimer le double `--connect` du manifeste viewer | — | `endpoints.readStream` du viewer déclare un fournisseur tout en recevant l'URL du host; la commande observée ne contient plus qu'un seul `--connect` ni d'argument avant l'URL; un test de résolution vérifie la commande pour les modes Hôte et Viewer; aucune régression du démarrage viewer. |
| REV-39 | P0 | Recaler les empreintes dorées en une seule passe | REV-01, REV-02, REV-03, REV-04 | Une seule passe de recalage pour tous les changements de comportement de la revue : correctifs C1 (double décroissance des croyances et de la confiance) et C2 (trait de vitesse non transmis à l’incarnation), correctif C3 (portée de communication ramenée à 50 blocs, valeur du contrat écrit, décidée le 10 décembre 2026), alignement de C4 (22 kinds dans le code, 21 annoncés) ; si l’option B d’arbitrage de D5 est un jour retenue, elle entre dans la même passe, comme la sémantique de `Aller` de D6. Une seule nouvelle référence, datée et documentée, avec la liste des motifs et le premier tick de divergence par rapport à l’ancienne ; aucun ticket ne recale seul ses empreintes. Points d'identité ajoutés le 10 décembre 2026 : mise à jour unique du `contentHash` documenté (`793A…` → `4001351F…`, onze documents et deux scripts) et du renommage de clé `updates.randomTicksPerRegionPerTick` dans les huit packs — identité seulement, aucune trajectoire (REV-04, V5/V6) ; les rapports antérieurs restent cités comme tels. Écart constaté dans le code le 10 décembre 2026, puis clos le même jour : la règle « une case par agent » n'est pas tenue par `AgentLifecycleSystem.TryMoveOneStep` (graphe de blocs seulement, aucune lecture de la position des autres agents) ; décision du propriétaire : le partage de case est une propriété assumée du monde (Q-08, ADR-010), l'occupation exclusive se limite aux blocs (`agent_in_cell`) et aux stations (`station_busy`), et ce point ne recale aucune empreinte (REV-03, R6). Règle complète : `docs/reviews/REV-01-CONTRAT-TICK-2026-12-10.md` §10.2. |

| REV-40 | P1 | Créer le profil de simulation complète `full` et mesurer ce qui manque | REV-01, REV-39 | Constat du 10 décembre 2026 : le profil de référence laisse à faux `Book`, `Commitment`, `Inventory`, `Production`, `Planner`, `Plans`, `Territory`, `Season`, `Salience`, `Knowledge`, `Instrumental` et `communication.relayEnabled`. La vision du projet veut qu'une simulation complète active tous les modules ; un module faux par défaut est un réglage à activer, pas la référence. Créer un profil `full` qui active tout ; vérifier qu'il démarre et tourne un horizon court sans erreur ; documenter ce qui casse ou ce qui s'éteint tout seul, avec le tick et le message exacts ; dire ce qui manque pour que « tous les modules actifs » soit une configuration réelle (module sans effet, dépendance absente, interaction non testée). Le profil est nouveau : aucune empreinte existante ne change, et aucun recalage n'appartient à ce ticket. Priorité P1 : il conditionne la phase de campagne. **État constaté le 10 décembre 2026** : profil créé (`configs/simulation/full.json`), 500 ticks autonomes en code 0 et reproductibles (`0x18d6930bba9e13dd`), 10 ticks couplés OK et 240 déplacements contre 0 pour la référence ; en autonome, `books`, `territories`, `obstacles`, `world.events`, `plans`, `commitments` et `planner` ne laissent aucune trace, `Produce` se déclare exécuté sans effet, et aucun agent ne bouge (déplacement délégué à PRISM depuis SYNE-220 3c) ; en couplé, `source_not_found` = 15 et 0 chaîne de production terminée sur le pack minimal, et l'horizon 500 n'est pas atteint (74 ticks en 295 s, 2,7 à 7,8 s par tick après ~40 ticks). **Reste à faire** : traiter le coût croissant du tick couplé (P1), fournir une source pour l'objectif de production (P1), ouvrir un chemin d'action pour les livres, alimenter l'appartenance aux territoires, émettre des événements pour `plans`/`planner`/`commitments`/`instrumental`, distinguer « exécuté avec effet » de « exécuté sans effet », et mesurer à 500 agents. Rapport : `docs/reviews/REV-40-PROFIL-COMPLET-2026-12-10.md`. |
| REV-41 | P1 | Auditer les modules inertes du profil complet | REV-40 | Pour chaque module qui ne laisse aucune trace : ce qui le déclencherait, pourquoi cela ne se produit jamais, si c'est un défaut ou une inactivité décidée (preuve documentaire à l'appui), le coût de le rendre vivant et l'effet sur les empreintes. Répond aussi à trois questions : cause commune (la délégation du monde à PRISM depuis SYNE-220 3c), part respective du profil et du moteur, ordre de correction le plus court. Lecture seule, aucun correctif. Conclusion : quatre modules s'expliquent par la délégation, six ont des causes distinctes ; le moteur n'expose pas ce qu'il faut pour cinq d'entre eux et le contenu manque pour un. Rapport : `docs/reviews/REV-41-AUDIT-MODULES-INERTES-2026-12-10.md`. |
| REV-42 | P1 | Maîtriser le coût du tick couplé pour atteindre les horizons de campagne | REV-40, REV-41 | Le profil complet couplé passe de 100–200 ms à 2,7–7,8 s par tick après une quarantaine de ticks (74 ticks en 295 s, charge utile 719 Ko/tick) ; avec `--export-stream`, ~7 s par tick dès le début. Mesurer la cause (commandes et cibles refusées accumulées, croyances, sérialisation), puis ramener le coût à un niveau qui permet 500 ticks et les horizons E1/E2/E5/E6 de 50 000 ticks. Aucun changement de trajectoire exigé : la preuve est un run couplé complet qui termine au même checksum. Bloque la campagne : tant que l'horizon n'est pas atteint, aucun protocole ne s'exécute. |
| REV-43 | P1 | Fournir une source aux objectifs de production | REV-40, REV-41 | Audit du 10 décembre 2026 : la chaîne casse à l'action, pas au contenu. Désir, objectif et recettes sont branchés et alimentés (`stone_pickaxe` ← `craft_stone_pickaxe` ← `stone_head` + `handle` ← `stone` + `plank` ← `log`, station `workbench`). Trois coupures chaînées : (1) `GatherProductionCommand` part en `ObtenirObjet { item, quantity }` **sans `hint`** (`PrismProductionCommandMapper.cs:52-57`), l'hôte ne choisit que parmi les sources perçues au dispatch (`MacroPerceptionCompiler`) et rend `source_not_found` (`MacroActionSystem.cs:248`) ; (2) la prospection force `z = 0` (`Program.cs:735`) alors que la pierre est enterrée, donc l'agent arrive en surface et ne perçoit rien ; (3) un `CraftProductionCommand` à station est silencieusement sauté quand `stationCells` est vide (`Program.cs:926-931`). Critère : une chaîne terminée en couplé, graine fixe, sans `source_not_found`. **État au 10 décembre 2026** : le bois est récolté (84), la planche et l'établi sont fabriqués (167), la pierre reste à **0 prélèvement** avec 87 refus « sur place sans perception ». Écartés avec preuve : règle d'exposition à huit directions, alignement du pré-test de perception, modification de pack (non appliquée). Reprise : départager les hypothèses A (`selfFeet` fausse le classement) et B (bloc absent du volume de perception) par une sonde PRISM unique au dispatch, puis choisir entre adjacence en colonne (voie 1) et perception des blocs vus récemment (voie 2, recommandée). **Point de reprise : `docs/reviews/REV-43-ETAT-2026-12-10.md`.** **Sonde du 11 décembre 2026 : les deux hypothèses sont réfutées** — les positions concordent (83/85 des refus avec l'agent sur la case d'approche, mesuré par PRISM) et le minerai adjacent est dans la vue 59 fois sur 59. La cause est ailleurs : aucune case `stone` n'existe à côté d'une case d'approche (0 sur 85), parce que la table des gisements ne lit que les surcharges et que la pierre du sous-sol n'en est pas une ; la famille `Mineral` envoie en plus une demande de `stone` vers une veine de minerai. Voie recommandée : affleurement de pierre par zone d'apparition (surcharges, donc gisements), plus un indice par objet. Détails : `docs/reviews/REV-43-SONDE-PIERRE-2026-12-11.md`. **Affleurement livré le 11 décembre 2026** : le pack minimal déclare `world.stoneOutcrops` (neuf blocs `stone` en surcharge près de la zone d'apparition) et SYNE vise un gisement par objet et non par famille. Mesure : gisements minéraux 35 → 44, refus (b) 87 → 10, pierre **minée** (1 pierre portée au tick 499) mais **0 prélèvement terminé** : neuf blocs pour cent agents, et la macro rend `not_perceived` au lieu de reprendre une autre source (27 refus). Empreintes recalées : `contentHash` `50A19489…DABC`, trois empreintes de monde, neuf dorées ; R1 inchangée. Suite proposée : plus de pierre par zone, puis reprise de la macro. Détails : `docs/reviews/REV-43-AFFLEUREMENT-2026-12-11.md`. **Second passage du 11 décembre 2026** : affleurement porté à 7 × 7 (seize blocs) et distance minimale en Chebyshev (4) — un centre en diagonale recouvrait la case d'apparition et l'agent naissait dans la pierre ; la macro reprend désormais une autre source perçue au lieu d'abandonner (`not_perceived` 27 → 0). Mesure : gisements minéraux 48, `log` 85, fabrications 170, refus (a) 7 / (b) 14, deux pierres minées, **aucune récolte de pierre terminée** — l'étape en demande deux et chaque agent n'en obtient qu'une. Empreintes recalées : `contentHash` `603EBB24…E9E1`, trois de monde, neuf dorées ; R1 inchangée. Prochaine piste : densité de l'affleurement ou quantité demandée par l'étape. Détails : `docs/reviews/REV-43-REPRISE-2026-12-11.md`. **Troisième passage du 11 décembre 2026** : le plan tranche — une prise porte **une unité**, et l'étape se répète jusqu'à la quantité demandée, sans toucher au monde. Première récolte de pierre terminée (`stone` 0 → 2 unités, `log` 85, fabrications 170, chaînes 0, refus (a) 7 / (b) 14) ; aucune empreinte ne bouge, ni `contentHash`, ni les trois de monde, ni les neuf dorées, ni l'empreinte couplée `a9726c172c197cf7` (deux exécutions identiques). Reste : les blocs d'un affleurement sont à pas de 2, et rien ne fait marcher l'agent jusqu'au bloc suivant (`source_not_found` 21, aucun agent ne porte deux pierres). Prochaine piste : faire avancer l'agent vers le bloc suivant du même affleurement. Détails : `docs/reviews/REV-43-UNITE-PAR-PRISE-2026-12-11.md`. **Quatrième passage du 11 décembre 2026 — résultat négatif** : deux variantes de plan (exclure la case d'approche occupée, partout puis pour l'affleurement seul) ont été mesurées puis annulées — `log` 85 → 45 dans la première, `stone` 2 → 0 dans les deux. Le verrou restant est **la perception du bloc d'affleurement depuis sa propre case d'approche** : 14 refus « sur place, sans perception » sur 26 agents arrivés à l'étape, 2 unités prélevées, 0 agent portant deux pierres, 0 chaîne. Le monde n'a pas bougé (empreinte couplée `a9726c172c197cf7`, `contentHash` `603EBB24…B16EE9E1`). **Décision de propriétaire requise** : instrumenter la perception au tick du refus, revoir la case d'approche choisie par `PrismResourceSites.Build`, ou toucher au contrat SYNE↔PRISM. Détails : `docs/reviews/REV-43-DERNIER-VERROU-2026-12-11.md`. Détails : `REV-43-AUDIT-CHAINE-PRODUCTION-2026-12-10.md`, `REV-43-CORRECTIF-2026-12-10.md`, `REV-43-PIERRE-2026-12-10.md`, `REV-43-PERCEPTION-2026-12-10.md`. Bloque E6. |
| REV-44 | P2 | Câbler le layout des territoires dans la fabrique | REV-41 | `PrismWorldAdapter.ApplyConfiguredLayout` n'a que des appelants de test ; `SimulationFactory.Build` ne l'appelle jamais, donc `world.territories` ne crée aucune zone dans un run réel. Appeler le layout avant la population, prouver par un test que la zone existe et que l'appartenance apparaît quand un agent y entre. Aucune décision d'agent ne change (BL-19). Empreintes : référence inchangée, réglage faux par défaut. |
| REV-45 | P2 | Implémenter le layout des obstacles | REV-41 | `PrismWorldAdapter.Obstacles` rend une liste vide en dur et `ReplaceObstacles` est un corps vide sans appelant ; `world.obstacleLayout` n'est lu que par le validateur, alors que le commentaire de `SimulationFactory.Populate` affirme que le layout est appliqué avant les entités. Implémenter le placement, refuser un agent dans un obstacle, et prouver la neutralité quand `world.obstacles` est faux. Empreintes : référence inchangée. |
| REV-46 | P2 | Tracer plans, planner et engagements | REV-41 | Trois modules actifs ne laissent aucune trace : impossible de distinguer « aucun déclencheur » de « effet sans observabilité ». Émettre un événement à la construction, l'invalidation et l'usage d'un plan, et à la création, l'échéance et le bris d'un engagement. Le flux change, l'état non : checksums inchangés. |
| REV-47 | P3 | Trancher `world.events` | REV-41 | La clé est lue, validée, documentée dans `SYSTEMS_SPEC.md` et n'a aucun consommateur : aucun type d'événement de monde n'existe. Décider : implémenter des événements déterministes et tirés par graine, ou retirer la clé et son attente du profil. Tant que la décision n'est pas prise, le profil `full` ne doit pas prétendre l'activer. |
| REV-48 | P1 | Auditer la cohérence : les sept expériences peuvent-elles produire un résultat ? | REV-40, REV-41 | Pour E1 à E7 : modules à activer, pack et son état, métriques ECHOS, configuration ; chaque prérequis reçoit un verdict vérifié dans le code (opérationnel, inerte, absent, jamais exercé ensemble) ; chaque expérience reçoit un verdict (exécutable, après correction nommée, impossible). Répond à la question des îlots : combinaisons jamais exécutées ensemble et contradictions entre protocoles et profils. Conclusion : aucune expérience n'est exécutable aujourd'hui ; REV-42 bloque cinq d'entre elles, E1 et E6 ont des manques nommés, E4 reste un report assumé. Rapport : `docs/reviews/REV-48-AUDIT-COHERENCE-2026-12-10.md`. |
| REV-49 | P1 | Créer le pack PRISM à ressources distribuées pour E1 | REV-48 | `livex_e1_colonies` n'existe pas : au moins six zones séparées de plus de 50 blocs, eau et nourriture renouvelable par zone, sites d'apparition dispersés, aucun chemin direct entre zones, `updates` déclaré, aucun champ de colonie ou de chef. Compiler le pack, mesurer son `contentHash`, ne pas toucher aux sept packs existants. Bloque E1 entièrement. |
| REV-50 | Différé (refonte ECHOS V3) | Inférer les colonies dans ECHOS | REV-48 | Aucun calcul de colonie n'existe dans `echos/echos/analysis/`. Implémenter le graphe de proximité (R = 20 blocs), la composante minimale (5 agents), la durée (1 000 ticks) et la stabilité par Jaccard, avec fixtures synthétiques. Les seuils restent ceux du protocole E1, provisoires. Bloque E1 entièrement. |
| REV-51 | P1 | Activer les mécanismes d'échange dans la surcouche E2 | REV-48 | `TryCreateTradeOffer` exige `agents.actions.plans.enabled` et `agents.actions.inventory.enabled`, faux dans `e2-trade-specialized.json` : aucune offre ne peut naître. Activer les deux, vérifier le seuil de confiance de 0,5, et prouver une offre suivie d'un règlement `Echanger`. Bloque E2 entièrement. |
| REV-52 | P1 | Activer production et inventaire dans la surcouche E6 | REV-48, REV-43 | La surcouche E6 laisse `production` et `inventory` à faux alors que le protocole s'appuie sur le stockage et la circulation. Activer les deux avec un objectif dont la source existe dans le pack de rareté, et prouver une chaîne terminée. Bloque E6 avec REV-43. |
| REV-53 | Différé (refonte ECHOS V3) | Calculer l'influence entre agents dans ECHOS | REV-48 | La règle de décision de E3 repose sur `influence_share`, absent d'ECHOS. Implémenter le suivi de décision (même `DesireKind` dans les W ticks qui suivent une décision d'un pair), le Gini d'influence, la profondeur et le test de permutation. Fixtures synthétiques, seuils ceux du protocole E3. Bloque E3 entièrement. |
| REV-54 | P2 | Observer les alliances dans E7 | REV-48 | `commitments` et `territories` sont faux dans la surcouche E7 : une alliance n'est aujourd'hui qu'une confiance élevée. Activer les engagements (durée, bris) et tracer la constitution et la rupture d'alliance sans nouveau mécanisme de décision. E7 peut tourner sans ce point, mais ne mesure pas les alliances. |
| REV-55 | P1 | Trancher REV-42 après mesure : borner le déplacement ou écarter les cibles refusées | REV-42 | Mesure du 10 décembre 2026, graine 7, 100 agents, profil complet, 60 ticks : l'appel PRISM passe de 16 ms/tick (ticks 20-29) à 3 689 ms/tick (ticks 50-59) alors que le corps de réponse baisse de 1 799 à 522 Ko/tick et que la cognition reste sous 55 ms. La croissance est dans les écritures `agent N Move` : 147 écritures au-dessus de 50 ms entre les ticks 40 et 59, 350-373 ms chacune, aucune avant le tick 40. Alléger l'observation ne peut donc pas atteindre 500 ticks. Deux voies possibles, toutes deux changeant une empreinte épinglée : borner la recherche de chemin par `Move`, ou écarter avant envoi les cibles non perçues qui produisent `path_not_found`. Décision du propriétaire requise avant toute modification. Rapport : `docs/reviews/REV-42-MESURE-2026-12-10.md`. |
| REV-56 | Fait | Borner la recherche de chemin par déplacement | REV-42, REV-55 | `MoveSearchNodes` : `1 024 + 64 × distance` nœuds, plafonné au monde, appliqué aux trois recherches de déplacement. Mesure : 500 ticks couplés en 78,3 s, maximum 218 ms au tick 100, 0 recherche en fin de run. Avant : 3 689 ms/tick, 500 ticks inatteignables. Trois empreintes dorées du bot `random` re-épinglées avec leur cause (`DETERMINISM.md`, `TESTING.md`, `ISSUES.md`). Couplé identique sur deux exécutions (`8e888796483be6ce`). La règle « cible non perçue » a été implémentée puis retirée : elle refuse des commandes d'un tick en avance sur la perception et ne réduit pas le coût. Suites PRISM 576/576, SYNE 871/871. Rapport : `docs/reviews/REV-42-CORRECTIF-2026-12-10.md`. |

## Phase de réveil — site publié (REV-23 et suivants)

Relevé du 9 décembre 2026 : le site publié (https://donovan-dev-web.github.io/LIVEX/) contredit le dépôt sur plusieurs pages. Le détail page par page, avec les valeurs de référence datées, est dans [LIVEX — corrections du site publié](CORRECTIONS-SITE-2026-12-09.md). Écart noté le 10 décembre 2026 (REV-39, hors périmètre de la passe) : le site publié cite encore l'ancien `contentHash` du pack minimal (`793A…`) et les anciennes empreintes dorées ; leur mise à jour appartient à cette phase site, pas à la passe de recalage.

Ces points sont **différés et viennent en dernier** : ils ne démarrent qu'après validation des tâches en cours, clôture de la revue de consolidation de la V2 et achèvement de la phase de nettoyage (REV-31 à REV-38). La correction du site ne se fait qu'une fois tout le reste validé (décision D1). Ces points étendent le périmètre de ce backlog au site pour cette seule phase ; l'exclusion ci-dessous reste valable pour la revue de fondations, et aucun ticket GitHub n'est créé.

| ID provisoire | Priorité | Sujet | Dépendances | Critères d’acceptation |
|---|---:|---|---|---|
| REV-23 | P1 | Remettre l’accueil du site en accord avec le dépôt | Revue de consolidation V2 close; phase de nettoyage terminée (REV-31 à REV-38) | Bandeau, bloc statistiques et légende de la figure 1 portent les valeurs datées du 9 décembre 2026, avec la date visible à côté du chiffre; libellés d’autorité alignés sur « cognition SYNE · décide / monde physique PRISM · exécute / analyse ECHOS · observe ». Corrections 1 à 3. |
| REV-24 | P1 | Aligner la page État du projet sur le relevé daté | REV-23 (même source de chiffres) | Branche et commit réels distingués de la V1 publiée; table des tests remplacée, installateur déclaré non rejoué ou rejoué; G2 franchie le 29/11/2026 et G6 ouverte; dernier run CI vert daté; un seul fichier de statut canonique, l’autre aligné et non lié (choix à trancher à l’ouverture de la phase site); « fichiers suivis » redaté ou retiré. Corrections 4 à 9. |
| REV-25 | P1 | Aligner la page Résultats sur le relevé daté | REV-23 | Total et mention d’échec corrigés; table par composant à jour; couverture SYNE signalée comme mesure ancienne (19/10/2026) à côté du chiffre ECHOS récent; run CI daté; trois premières lignes des affirmations vérifiées mises à jour avec leurs dates. Corrections 10 à 14. |
| REV-26 | P2 | Aligner la page Feuille de route sur l’état réel | REV-23 | Nombre de tests du socle P0–P11 mis à jour, P11 maintenue ouverte; G2 franchie le 29/11/2026 et G6 ouverte dans la section Launcher; compteur de tests Launcher à jour. Corrections 15 à 17. |
| REV-27 | P2 | Réparer le journal publié | REV-24, REV-25 | Entrée datée sur la passe de revue de consolidation; les trois titres en note de version (P11, G5, relevé B8) reçoivent une phrase d’entrée en langage courant ou sont renommés; doublons Launcher et ECHOS fusionnés ou liés à une page canonique; « les articles arrivent progressivement » remplacé par un état daté ou retiré. Corrections 18 à 21. |
| REV-28 | P3 | Trancher la version anglaise du site | REV-27 | Décision consignée : soit trois articles phares traduits et revus, soit renvoi au FR assumé partout, y compris sur l’accueil EN et dans `llms.txt`; aucune page EN ne laisse croire à un journal lisible en anglais sans article. Correction 22. Décision à prendre à l’ouverture de la phase site, pas avant. |
| REV-29 | P1 | Faire venir les compteurs d’un seul fichier de données et dater chaque relevé | REV-23, REV-24, REV-25, REV-26 | Les compteurs ne sont plus écrits en dur dans les pages mais lus dans le fichier de données du site qui porte déjà la version et les états; chaque compteur affiche la date du relevé sans exception; passe de cohérence finale : aucun chiffre du site ne contredit un chiffre du dépôt. Corrections 23 à 25. |
| REV-30 | P1 | Mesurer et vérifier avant publication | REV-29 | Suites complètes exécutées après correction du test de version (SYNE, PRISM, ECHOS, Launcher, installateur) et résultats datés consignés; installateur rejoué ou absence déclarée; build du site et vérification avant publication; l’échec reproductible du 9 décembre 2026 est corrigé ou publié comme « 1 échec connu » avec sa cause. Section 9 du relevé. |

Les lots de travail correspondants sont décrits dans la section 9 de la [roadmap racine](../governance/ROADMAP.md), qui est la dernière étape du document. Aucun de ces points ne modifie une page tant que la revue de consolidation de la V2 et la phase de nettoyage ne sont pas closes; aucun chiffre ne peut être publié sans source interne datée. Les pages dont le contenu Unreal, PRISM-LDK ou `syne-mock` est retiré le sont au lot REV-36, avant cette phase.

## Phase de nettoyage — Unreal, PRISM-LDK et syne-mock (REV-31 et suivants)

Décisions du propriétaire du 9 décembre 2026 : « le mock n'est plus utile » ; « la version Unreal sera supprimée, donc PRISM-LDK également » ; le Launcher ne pilote qu'un mode de démarrage ; `full` = « SYNE + ECHOS + PRISM (host + viewer) + Launcher » ; « le module s'appelle PRISM ». L'inventaire factuel, les décisions D1 à D5 et les lots sont dans la section 8 de la [roadmap racine](../governance/ROADMAP.md). Ces points viennent **avant** la phase de réveil du site (REV-23 à REV-30), qui est la dernière. Aucun retrait n'est exécuté par l'inscription de ces points ; la suppression de `stash@{0}` appartient au seul REV-32, preuve à l'appui.

| ID provisoire | Priorité | Sujet | Dépendances | Critères d’acceptation |
|---|---:|---|---|---|
| REV-31 | P1 | Retirer `syne-mock` du dépôt, de la CI, de l’installateur et des scripts | D3 | Dossier `syne-mock/` (29 fichiers) et son manifeste retirés; 3 jobs CI supprimés (CI à 12 jobs) et détection de changements nettoyée; staging `build-release.sh`/`.ps1` et lectures de version de `check_versions.py` retirés; entrée `components.json` retirée; 53 cas npm et 1 test ECHOS supprimés; 8 cas Launcher réécrits sur les stubs SYNE; le mode « Émulé » et les libellés « mock » disparaissent de l’interface; total projet remesuré et redaté. Lot S1 du §8. |
| REV-32 | P1 | Retirer PRISM Unreal et PRISM-LDK des manifestes, scripts et textes actifs | D2, D3 | Entrées `prism` et `prism-ldk` de `components.json` et les 3 entrées de `external-inputs.json` (983,6 Mo) retirées; `package_prism.py`, lecture `.uplugin` de `check_versions.py`, branches `external` de `build_distribution.py` et `check_assets.py` retirées; posture pilotée et textes Unreal du Launcher retirés; 8 cas de test supprimés ou remplacés; commentaires SYNE « accusé Unreal » reformulés ou endpoint déclaré hérité; le run couplé V2 conserve son empreinte de référence. Aucun source Unreal dans l’arbre : rien à supprimer du plugin lui-même. `stash@{0}` « wip ldk » est abandonné et supprimé dans ce lot, après consignation des 23 fichiers qu’il contient; `stash@{1}` reste intact. Lot S2. |
| REV-33 | P1 | Ramener l’interface du Launcher à un module PRISM, piloté par un mode de démarrage | REV-32, REV-37 | Une seule entrée PRISM dans l’interface, nommée PRISM; sélecteur de mode avec « Headless » par défaut (`prism-host` seul, pour les simulations) et « Viewer » (`prism-host` puis `prism-viewer` pour le rendu); `prism-host` et `prism-viewer` restent deux composants distincts, avec leurs manifestes, exécutables et entrées d’installation; aucune fusion en un seul exécutable et aucun alias d’identifiant; la configuration de lancement ne change pas l’identité du module; verrou de l’écran Expériences et reprise par checkpoint conservés; 10 cas Launcher adaptés, plus un cas qui prouve que le mode par défaut ne démarre que `prism-host`. Lot S3. |
| REV-34 | P2 | Aligner manifestes, profils d’installation et chaîne de release | REV-31, REV-32, D4 | Profil `core` inchangé dans sa structure : socle Launcher + SYNE + ECHOS, modules PRISM V2 à la demande, sans PRISM Unreal, LDK ni mock; profil `full` = Launcher + SYNE + ECHOS + PRISM (host + viewer) embarqués, le pack `prism-content` restant avec l’hôte (confirmé); les deux profils mesurés (`build_distribution.py`, `check_assets.py` et `publish_prism_v2.py` sans entrée externe PRISM V1 ni LDK); installation `core` et installation `full` vérifiées sur Windows; `livex-launcher --check` signale exactement les composants restants; tests installateur (DistributionTests, PlanningTests, InstallerEngineTests, AppSessionTests) mis à jour. Lot S4. |
| REV-35 | P2 | Mettre à jour les notices et la licence | REV-31, REV-32 | `NOTICE` et `THIRD-PARTY-NOTICES.md` sans `syne-mock`, sans section « Ancien projet Unreal PRISM » et sans `LicenseRef-EpicGames`; §1 des notices ne garde que les polices; page licence et mentions légales FR/EN sans mention Epic Games; dépendances des composants restants toujours déclarées (Avalonia, Silk.NET, CPython, wheels). Notices corrigées ici et une seule fois : la phase site (REV-23 à REV-30) vient après et ne les retouche que pour les chiffres (D1). Lot S5. |
| REV-36 | P2 | Mettre à jour la documentation et le site après retrait | REV-31, REV-32, REV-35, D1 | Documents actifs de `docs/` sans Unreal, PRISM-LDK ni `syne-mock` comme composants; chapitres de monographie `07-prism/01` et `02` marqués historiques ou retirés, sans réécrire l’histoire; 5 articles du site marqués historiques (date de retrait visible) ou archivés; `llms.txt`, `claims.ts` et `monograph.ts` alignés; `docs/installer/COMPONENTS.md`, `docs/launcher/COMPONENTS.md` et `USER_INTERFACE.md` décrivent un module PRISM et deux modes de démarrage, avec `prism-host` et `prism-viewer` comme deux composants; build du site sans erreur. Les pages touchées ici ne sont plus modifiées ensuite que pour leurs chiffres. Lot S6. |
| REV-37 | P2 | Produire le rapport d’analyse UI/UX du Launcher | — | Livrable documentaire daté `docs/launcher/ANALYSE-UI-UX-<date>.md` : parcours (démarrage, session headless, session viewer, campagne, analyse, arrêt), neuf écrans et quatre modes, incohérences (terminologie, états, verrous, doubles saisies), propositions classées par valeur et coût. Chaque constat cite l’écran, la preuve et la date. **Aucune modification d’interface dans ce point** : ce n’est pas un chantier de refonte. À lancer avant l’implémentation de REV-33. Lot S7. |
| REV-38 | P1 | Vérifier et mesurer après retrait | REV-31 à REV-36 | Suites complètes remesurées et datées après chaque lot (SYNE, PRISM, ECHOS, Launcher, installateur); CI à 12 jobs verts; installation `core` sur machine propre Windows; build du site; total projet et fichiers suivis redatés dans `LIVEX-CURRENT-STATUS.md`; aucun total recalculé à la main. Sortie de la section 8; la section 9 (site) ne s'ouvre qu'après. |

Résultat attendu des retraits, à confirmer par mesure et non par calcul : le total projet perd 53 cas `syne-mock` et 8 cas Unreal/LDK, et les fichiers cités par les documents de statut baissent. Ces chiffres ne doivent pas être annoncés avant la remesure de REV-38.

## État de réalisation — orchestration PRISM/ECHOS

- Le Launcher démarre maintenant un hôte PRISM isolé pour chaque run couplé et transmet à ECHOS le flux de lecture, l’identité analytique, la graine du monde et l’empreinte du pack.
- ECHOS expose l’état de cette ingestion; après l’arrêt de PRISM, le Launcher attend la fin de l’ingestion et de l’analyse avant l’archivage. Un échec est journalisé sans convertir un run moteur réussi en échec.
- Pour chaque run couplé, le paquet `.livexp` archive les indicateurs ECHOS et le flux de lecture PRISM paginé (JSONL) avec son résumé; l’export vérifie l’identité, le curseur, l’instantané initial, les séquences et la dernière séquence annoncée.
- Les runs couplés peuvent conserver le même monde PRISM, ou dériver les graines de monde par `graine de base + index de run`; le plan est archivé dans `world.json` et la graine effective dans chaque `config.resolved.json`.
- PRISM accepte les champs `initialResources` du pack pour placer des piles d'objets reproductibles dans des aires du monde. Les piles sont dans l'état d'entités et les checkpoints, avec fraîcheur et stock initial du ledger de conservation. Cela prépare les mondes différenciés d'E2/E6, mais ne termine pas REV-15/REV-19 ni leurs profils, contrôles et critères.
- SYNE accepte maintenant `agents.traitRanges` pour configurer les plages d'initialisation des huit traits; une plage fixe permet de créer des agents identiques sur les traits dans les deux voies de construction (CLI et serveur de contrôle). Cela lève un préalable technique d'E3, sans terminer le profil, le protocole ni l'analyse de centralité/influence.
- Des surcouches réutilisables existent dans `configs/simulation/experiments/` : E1 avec GroupSystem neutralisé ou actif (communication entièrement coupée dans les deux bras), et E3 avec traits initiaux neutres identiques. Ce sont des surcouches moteur seulement : le monde PRISM à ressources distribuées pour E1, la provenance complète en paquet, les critères quantitatifs et les analyses ECHOS restent à réaliser; aucune campagne n'a été exécutée.
- PRISM accepte `Echanger` pour régler une offre acceptée côté SYNE. Les deux objets et quantités sont explicites; l'échange est atomique, exige un destinataire perçu et retourne l'`offerId`. Le protocole BDI bilatéral (formation offre surplus/besoin, acceptation selon l'utilité propre, création de la commande après acceptation) et son archivage restent à intégrer; REV-15 et R1 ne sont donc pas clos.
- La route ECHOS, le contrat HTTP Launcher/ECHOS et le build Launcher ont des validations techniques ciblées. Cela ne valide pas encore le cycle de vie contre les binaires PRISM/SYNE publiés.
- Les profils de campagne E1–E7, leurs mondes/ablations et exports synthétiques ne sont pas déclarés terminés par ce raccordement. E4 reste différée; aucune campagne ni mesure scientifique n’a été exécutée.

Vérifications techniques exécutées pour ce raccordement :

- `dotnet build launcher\Launcher.App\Launcher.App.csproj --no-restore --nologo` — réussi, 0 avertissement, 0 erreur.
- `dotnet test launcher\Launcher.Tests.EndToEnd\Launcher.Tests.EndToEnd.csproj --no-restore --nologo --filter "FullyQualifiedName~EchosAnalysisServiceTests"` — réussi, 9 tests; inclut l'archivage paginé et le refus des lacunes, instantanés initiaux absents et pages vides annoncées non terminées.
- `dotnet test launcher\Launcher.Tests.Unit\Launcher.Tests.Unit.csproj --no-restore --nologo --filter "FullyQualifiedName~CampaignRunnerTests"` — réussi, 18 tests; inclut l'archivage des fichiers de données retournés par l'analyse.
- `dotnet test launcher\Launcher.Tests.Unit\Launcher.Tests.Unit.csproj --no-restore --nologo --filter "FullyQualifiedName~CampaignRunnerTests|FullyQualifiedName~RunEngineProfileTests|FullyQualifiedName~ProfileSelectionTests|FullyQualifiedName~ReportProvenanceTests"` — réussi, 57 tests.
- `dotnet build launcher\Launcher.App\Launcher.App.csproj --no-restore --nologo` — réussi, 0 avertissement, 0 erreur (option de stratégie de graine PRISM).
- `dotnet test launcher\Launcher.Tests.Unit\Launcher.Tests.Unit.csproj --no-restore --nologo --filter "FullyQualifiedName~CampaignRunnerTests|FullyQualifiedName~RunEngineProfileTests|FullyQualifiedName~ProfileSelectionTests|FullyQualifiedName~LivexPackagePropertyTests"` — réussi, 56 tests.
- `.\echos\.venv\Scripts\python.exe -m pytest -o addopts= echos\echos\tests\test_prism_stream_wiring.py echos\echos\tests\test_prism_ingestion.py -q` — réussi, 15 tests.
- `dotnet test prism\Prism.Core.Tests\Prism.Core.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~InitialGroundResourceGeneratorTests"` — réussi, 2 tests; placement stable, unicité spatiale, terrain obstrué et refus d'une aire insuffisante.
- `dotnet test prism\Prism.Content.Tests\Prism.Content.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~WorldGenerationConfigCompilerTests"` — réussi, 9 tests; compilation et refus des définitions invalides.
- `dotnet test prism\Prism.Host.Tests\Prism.Host.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~HostSeedsConfiguredInitialResourcesAndRestoresThemFromCheckpoint"` — réussi, 1 test; présence dans l'instantané, checkpoint, restauration et audit de conservation.
- `dotnet test prism\Prism.Core.Tests\Prism.Core.Tests.csproj --no-restore --nologo` — réussi, 256 tests.
- `dotnet test prism\Prism.Content.Tests\Prism.Content.Tests.csproj --no-restore --nologo` — réussi, 63 tests.
- `dotnet test prism\Prism.Host.Tests\Prism.Host.Tests.csproj --no-restore --nologo` — réussi, 83 tests.
- `dotnet build prism\Prism.Viewer\Prism.Viewer.csproj --no-restore --nologo` — réussi, 0 avertissement, 0 erreur.

Vérifications techniques du réglage des traits initiaux SYNE :

- `dotnet test syne\Simulation.Core.Tests\Simulation.Core.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~ScientificProfileOverlayTests|FullyQualifiedName~CommunicationSystemTests|FullyQualifiedName~AgentTemplateCompilerTests"` — réussi, 24 tests; inclut la preuve que les plafonds émission/réception à zéro empêchent les échanges.
- `dotnet test syne\Simulation.Console.Tests\Simulation.Console.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~SimulationFactoryInitialTraitsTests"` — réussi, 1 test.
- `dotnet test syne\Simulation.Core.Tests\Simulation.Core.Tests.csproj --no-restore --nologo` — réussi, 622 tests.
- `dotnet test syne\Simulation.Console.Tests\Simulation.Console.Tests.csproj --no-restore --nologo` — réussi, 224 tests.
- `git diff --check` — réussi, aucune erreur d'espacement.

### Mode ouvert, cadence réglable et verrou ECHOS (5 décembre 2026)

- **REV-13 — contrôle de vitesse** : le run couplé expose `POST /api/control/speed`
  (`{ ticksPerSecond }`, 0–1000) même en mode `healthOnly`; la boucle relit la cadence
  à chaque tick, donc un réglage s'applique à la frontière suivante sans interrompre
  le tick en cours ni modifier l'ordre des décisions ou les empreintes. Le Launcher
  ajoute un champ « Cadence (ticks/s) » et un bouton d'application dans le panneau
  viewer. La cadence de démarrage reste `--prism-ticks-per-second`.
- **REV-13 — non réalisé, à faire** : cadence de rendu distincte de la cadence des
  ticks, mesure de la vitesse réellement soutenue et vérification de la cible
  8 ticks/minute (480 ticks/jour en une heure réelle). Aucune mesure n'a été exécutée.
- **REV-11 — verrou ECHOS** : `uv lock` a été régénéré; `pyarrow` (25.0.1) figure
  désormais dans `echos/uv.lock` et `uv lock --check` est propre.

### Préparation E2/E5/E6/E7 — profils, mondes et protocoles (5 décembre 2026)

- PRISM accepte des **perturbations exogènes planifiées** dans `params.json` (`fill`/`clear`,
  aire et plage verticale, matériau, tick). Elles sont appliquées une seule fois dans la phase des
  mises à jour programmées, dans l'ordre `(tick, id)`, émettent `perturbation_applied`, ne touchent
  pas au ledger de matière et persistent dans les checkpoints. Cela fournit la sécheresse d'E5 et
  le mur/corridor d'E7 sans donner l'autorité de la perturbation à SYNE ni aux agents.
- Sept packs PRISM existent sous `prism/content/` : `livex_e2_trade`, `livex_e5_resilience` et son
  contrôle, `livex_e6_economy` et son contrôle abondant, `livex_e7_cooperation` et son contrôle
  sans barrière. Les `contentHash` sont mesurés et consignés dans les protocoles.
- Quatre surcouches SYNE et une ablation (`e2-trade-no-communication.json`) sont ajoutées dans
  `configs/simulation/experiments/`.
- Quatre protocoles préenregistrables sont rédigés dans `docs/experiments/` (E2, E5, E6, E7) :
  hypothèse, variables, métriques et sources, contrôles/ablations, cinq graines, horizons, commandes,
  exports, rejeu et **liste explicite des travaux à faire**.
- **Non réalisé, à faire** : tests et fixtures synthétiques des métriques/exports, seuils
  numériques préenregistrés, exécution des campagnes, mesures de débit ou de cadence, vérification
  de l'isolement réel d'E7 et du retrait complet de l'eau d'E5, déploiement des packs non minimaux
  par la chaîne de publication. Ces éléments ne sont pas déclarés réalisés par cette préparation.
- E1 et E3 disposent de surcouches mais pas encore de protocole rédigé; E4 reste différée.

Vérifications techniques du règlement atomique d'échange PRISM :

- `dotnet test prism\Prism.Core.Tests\Prism.Core.Tests.csproj --no-restore --nologo --filter "FullyQualifiedName~ExchangeActionSystemTests"` — réussi, 4 tests; échanges réussis, items inconnus/identiques, refus et échec de capacité sans mutation partielle.
- `dotnet test prism\Prism.Contracts.Tests\Prism.Contracts.Tests.csproj --no-restore --nologo` — réussi, 24 tests; validation de forme et synchronisation avec le schéma.
- `dotnet build prism\Prism.Host\Prism.Host.csproj --no-restore --nologo` — réussi, 0 avertissement, 0 erreur.
- `git diff --check` — réussi.

Ces tests couvrent la fusion JSON partielle, la validation des plages, l'identité des traits sous plage fixe, la fabrique de population et la conservation des valeurs par défaut. Aucun run scientifique n'a été exécuté.

Vérifications techniques de la préparation E2/E5/E6/E7 :

- `dotnet build prism/Prism.Host/Prism.Host.csproj --no-restore --nologo` — réussi, 0 avertissement, 0 erreur.
- `dotnet run --project prism/Prism.Host --no-build -- --content-hash prism/content/<pack>` pour les sept packs — chaque pack compile; hash consigné.
- Aucun test unitaire, aucune fixture, aucune campagne, aucune mesure n'a été exécuté pour cette préparation : ces travaux sont marqués **à faire**.

### Parcours manuel Launcher → PRISM → SYNE → Viewer (5 décembre 2026)

**Réalisé et vérifié en conditions réelles**

- **Bouton Play** : les six actions viewer étaient liées sans `CommandParameter` à des
  `RelayCommand<string>` dont `CanExecute` exige `parameter is T`; elles restaient donc
  désactivées même viewer prêt. Les paramètres `play`, `pause`, `run-stop`, `quit`, `save`
  et `speed` sont fournis dans `MainWindow.axaml`, sans changer la sémantique de
  `RelayCommand<T>`.
- **Crash de défilement** : le rafraîchissement de 800 ms vidait `Logs` et `Components`,
  retirant l'ancre de `ScrollContentPresenter` pendant un arrange. Le dump
  `livex-launcher.exe.18728.dmp` donne la pile `LayoutManager.ExecuteArrangePass` →
  `ScrollContentPresenter.ArrangeWithAnchoring` → `VirtualizingStackPanel.ArrangeOverride`
  et une `InvalidOperationException` (message absent du dump).
  `MainWindowViewModel.RefreshFromRegistry` synchronise maintenant les deux collections
  sur place (`SyncLogs`, `SyncComponents`) : réutilisation des lignes, notification
  seulement si la valeur change, aucune suppression d'élément au milieu de la liste.
- **Bundle externe** : `D:\LIVEX-e2e` contient le Launcher, `prism-host`, SYNE,
  `Prism.Viewer`, `content/minimal`, les manifestes externes validés au schéma v1 et les
  dossiers `run/`. Smoke test headless antérieur : 20/20 ticks, empreinte
  `e2572c3eb29b171d`, hash `4001351FC64C28AE03E83289960963684096ECFBAB926FA024FAF4CC57A5DF4F`,
  4 agents. `livex-launcher --check` : 5 composants détectés, 5 valides.
- **Session réelle** : après republication du Launcher, Play démarre SYNE (pilotage du run),
  `POST /data/tick` répond 200, les ticks PRISM avancent; viewer et SYNE se sont arrêtés
  avec le code 0 et aucun nouveau dump n'a été produit.

**À reprendre plus tard — tâches détaillées**

1. Rejouer le parcours manuel : lancer `core/launcher/livex-launcher.exe`, **Démarrer**,
   attendre le message « pile prête » du viewer, **Play**, faire défiler le journal et les
   cartes pendant au moins cinq minutes, **Pause**, reprendre, **Stop**, puis **Quitter**.
2. Pendant ce parcours, surveiller `%LOCALAPPDATA%\CrashDumps` : aucun nouveau
   `livex-launcher.exe.*.dmp` ne doit apparaître, et le journal de session ne doit
   contenir aucune exception non gérée.
3. Après arrêt : vérifier les codes de sortie viewer/SYNE/host (0), l'absence de processus
   orphelin (`ps -W`) et la libération des ports; relancer immédiatement pour vérifier
   qu'aucun verrou ne subsiste.
4. Enchaîner une sauvegarde manuelle, un arrêt complet, une reprise et la comparaison au run
   continu (REV-12, porte R6) : mêmes empreintes, aucune commande/observation du tick de
   sauvegarde rejouée.
5. Mesurer la cadence soutenue et séparer cadence de rendu et cadence des ticks (REV-13,
   porte R7); aucune mesure n'a été exécutée à ce jour.
6. Nettoyer le manifeste viewer (REV-22) : `endpoints.readStream` ajoute encore
   `--connect <port>` avant l'URL réelle; la dernière valeur gagne, mais le contrat doit
   être rendu non ambigu.

**Limites de l'état actuel — à ne pas présenter comme validé**

- L'interface n'a pas pu être cliquée par l'agent (automatisation d'applications non
  autorisée pour ce projet). Le Play a été observé par ses effets (SYNE, ticks, journaux),
  pas par une capture d'écran; l'absence de crash sur plusieurs minutes reste à confirmer
  par une session humaine.
- La cause du crash est établie par la pile d'appel et le mécanisme de rafraîchissement,
  pas par le message d'exception, absent du dump.
- Aucun test de charge, aucune mesure de cadence et aucune campagne scientifique n'ont été
  exécutés.

Vérifications techniques du correctif (build publié le 5 décembre 2026) :

- `dotnet build launcher\Launcher.App\Launcher.App.csproj --no-restore --nologo` — réussi, 0 avertissement, 0 erreur.
- `dotnet test launcher\Launcher.Tests.Unit\Launcher.Tests.Unit.csproj --no-restore --nologo --filter "FullyQualifiedName~ProfileSelectionTests|FullyQualifiedName~ReportProvenanceTests"` — réussi, 31 tests.
- `dotnet publish launcher\Launcher.App\Launcher.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o D:\LIVEX-e2e\core\launcher` — code de sortie 0.
- `D:\LIVEX-e2e\core\launcher\livex-launcher.exe --check` — 5 composants détectés, 5 valides, aucun conflit de ports.

## Liens aux travaux existants

Ces sujets sont déjà partiellement suivis et ne doivent pas être dupliqués sans triage :

- **Déterminisme** : PRISM-079 (rejeu interplateforme).
- **Performance** : PRISM-104…109, PRISM-119, PRISM-141…143; PRISM-106 fournit le harnais. Les conclusions L6 indiquent que le pathfinding n’est plus l’unique poste à optimiser.
- **Expériences** : PRISM-120…125 et ECHOS-130 sont reportées après l’implémentation complète.
- **Intégration produit** : ECHOS-120…123; LAUNCHER-200…202; INSTALLER-200.
- **Arbitrage et random ticks** : PRISM-055 et PRISM-040…045 existent dans les docs de composants et sont confirmés le 10 décembre 2026 (REV-03 R7, REV-04 V7), mais la revue doit vérifier leur statut GitHub réel et leur critère d’intégration au host.
- **Anti-triche / observabilité** : SYNE-081/082 sont des références à trier selon le périmètre de R1/R5.

## Ordre suggéré

1. REV-01 est cadré; trier les tickets existants, puis implémenter REV-02. Le périmètre 2.5D est accepté et ne requiert pas de ticket.
2. REV-03/04 et REV-06 en parallèle une fois le contrat de tick fixé.
3. REV-05 et REV-09 : établir la baseline 100/500 puis profiler les postes dominants, sans condition de débit fixe.
4. REV-07 et REV-08 : garantir le rejeu local puis finaliser les protocoles et seuils avant les campagnes.
5. Préparer REV-14/16 d’abord (colonies et hiérarchies, 10k); puis REV-15/18/19 (commerce, résilience, économie, 50k) et REV-20 (corridor, 10k). REV-17 est reporté jusqu’aux mécanismes de transmission intergénérationnelle.
6. REV-12/13 et REV-10/11 : mode ouvert, viewer, intégration et distribution Windows prioritaire/Linux supporté; REV-21/22 ferment le parcours manuel et le manifeste viewer; produire le handoff phase 2.
7. **Phase de nettoyage d'abord** : REV-37 (rapport UI/UX, sans modification), puis REV-31 et REV-32 (retraits et tests, avec suppression de `stash@{0}` preuve à l'appui), REV-33 (module PRISM, deux composants, deux modes de démarrage), REV-34 (profils `core` et `full`), REV-35 et REV-36 (notices, documentation et contenu du site), puis REV-38 (remesure et vérification).
8. **Phase de réveil du site, en dernier** : une fois tout le reste validé, REV-23 à REV-26 (pages), puis REV-27/28 (journal et version anglaise), puis REV-29 (source unique des compteurs) et REV-30 (mesures et vérification avant publication).

**Règle de branche (prérequis dur)** : ces huit étapes restent sur la branche `review/projet-v2`. Aucun push de la branche, aucune PR vers `develop` avant la clôture de la revue de consolidation : **PR vers develop uniquement après clôture de la revue de consolidation**.

## Exclusions

- Aucun ticket GitHub réel n’a été créé.
- Aucune PR vers `develop` n’est ouverte par ces points : **PR vers develop uniquement après clôture de la revue de consolidation**; la branche `review/projet-v2` n’est pas poussée avant cette clôture.
- Les optimisations déjà mesurées ne sont pas proposées à nouveau comme des tickets neufs.
- Le site et la monographie sont hors du périmètre de la revue. Deux exceptions : la phase de réveil (REV-23 à REV-30), qui traite le site publié, et la phase de nettoyage (REV-31 à REV-38), qui traite les retraits et la documentation associée, toutes deux sans étendre la revue de fondations.
- Aucun retrait n’est exécuté par l’inscription de ces points : les décisions sont prises (D1 à D5, section 8 de la roadmap). La suppression de `stash@{0}` appartient au seul REV-32, avec la liste de son contenu consignée avant le `drop`.
- Les archives déjà publiées sur GitHub (artefacts PRISM V1 et LDK) ne sont pas un point de ce backlog ni de la roadmap : **Donovan les traite manuellement**, hors périmètre.
- Le seuil d’au moins un résultat positif sur cinq seeds est une cible exploratoire, non une garantie de résultat; les résultats nuls restent publiables et valides.
- Chaque protocole doit fixer ses métriques et seuils avant le run; aucun seuil numérique d’émergence n’est inventé dans ce backlog.
- La phase 1 ne lance aucune campagne scientifique; l’autre agent reçoit les protocoles, configurations, seeds, commandes, exports et critères après validation du handoff.
- La liste de validations différées, ses commandes, prérequis et preuves attendues se trouve dans la section **Plan de validation différée — autre agent** de la [roadmap](ROADMAP-ALIGNEMENT-LIVEX.md). Aucune de ces validations ne doit être déclarée réalisée sur la seule base de son ajout au plan.
