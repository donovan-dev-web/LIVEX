# Revue des fondations LIVEX — SYNE, PRISM et trajectoire scientifique

**Périmètre** : code et documentation technique de SYNE, PRISM, ECHOS, Launcher et installateur. Le site et la monographie sont exclus.
**Nature** : revue d’alignement et de risques, sans modification des moteurs.
**Référence** : état du dépôt inspecté sur `review/projet-v2`; mesures PRISM jusqu’au 29 novembre 2026; cadrage propriétaire complété le 5 décembre 2026.

## Verdict exécutif

LIVEX possède de bonnes fondations d’ingénierie : séparation cognition/monde, contrat lockstep, ordre stable des agents, sauvegarde/reprise, empreintes de trajectoire, contrôles de conservation et une suite de tests conséquente. Le run R3 démontre une capacité réelle de SYNE à piloter des agents dans PRISM et à dériver des étapes de fabrication depuis un graphe de recettes.

**Le projet n’a toutefois pas encore démontré l’objectif formulé : une émergence collective endogène sur 100 à 500 agents.** Le chemin couplé n’exécute pas la plupart des mécanismes sociaux présents dans SYNE; aucun run couplé à 500 agents n’est fourni; et les expériences présentées ne prouvent ni une civilisation ni une coopération spontanée. Le débit headless doit être maximisé, mais le propriétaire ne retient pas de seuil minimal fixe de ticks/s. Il s’agit principalement d’un écart d’intégration et de validation, pas d’un manque de sophistication des modules pris séparément.

**Conclusion** : poursuivre la trajectoire, mais traiter l’achèvement du tick couplé, la mesure du budget global et les protocoles d’expérience comme des portes avant toute affirmation d’émergence. Les tests verts prouvent les comportements qu’ils couvrent; ils ne remplacent ni les expériences collectives ni la validation de viabilité.

## Cadrage confirmé par le propriétaire — 5 décembre 2026

- **Monde** : le modèle PRISM **2.5D par colonnes est accepté**; cavernes et surplombs ne sont pas un préalable de la roadmap actuelle.
- **Responsabilités** : SYNE porte cognition et mécanismes sociaux; PRISM reste l’unique autorité des effets physiques.
- **Déterminisme** : répétition exacte attendue pour un même build, seed, configuration, état initial et machine. Des écarts entre machines sont acceptables s’ils sont mesurés et documentés; la roadmap ne demandera pas le bit-à-bit interplateforme.
- **Capacité** : cible de 100 à 500 agents, campagnes de 10 000 ou 50 000 ticks selon l’expérience, et un mode ouvert sans horizon prédéfini.
- **Cadence** : débit maximal en headless, sans seuil fixe de 20 ticks/s; viewer accéléré, avec comme idéal une journée simulée en une heure réelle.
- **Persistance du mode ouvert** : sauvegarde/chargement/reprise manuels; pas d’autosave requis par le cadrage actuel.
- **Plateformes** : Windows prioritaire, Linux supporté.
- **Portefeuille scientifique** : les sept expériences de [`Expériences scientifiques LIVEX.txt`](../../docs/experiments/archive/experiences-scientifiques-livex.txt) sont dans la cible; traditions/transmission intergénérationnelle sont reportées à une phase ultérieure. Le propriétaire vise un résultat positif dans au moins une des cinq seeds par expérience prioritaire. Cette première découverte ne suffit pas à elle seule à soutenir une généralisation scientifique.

## Alignement avec l’objectif

| Exigence cible | État observé | Conclusion |
|---|---|---|
| SYNE détient la cognition; PRISM détient l’état physique | La séparation est explicite et l’extraction du monde SYNE est achevée. Le contrat emploie des ticks lockstep. | Bonne décision d’architecture; il reste à définir les frontières d’autorité pour communication, groupes et cycle de vie des agents dans le chemin couplé. |
| Comportements collectifs issus des règles initiales | SYNE autonome contient communication, groupes, naissances et mortalité. Le `StepCoupled` utilisé pour PRISM délibère agent par agent et exclut explicitement les systèmes sociaux et de population. | **Non démontré en couplage**; c’est le principal écart fonctionnel à la cible. |
| Monde voxel modifiable | PRISM V2 est un monde déterministe **2.5D** par colonnes, avec altitude, couches et surcharges modifiables; l’ADR-011 écarte cavernes et surplombs. | Compromis confirmé par le propriétaire pour la roadmap actuelle. |
| Déterminisme et traçabilité causale | PRISM utilise des calculs entiers; la cognition SYNE utilise des `double`. Les empreintes/reprises locales sont testées; les écarts entre machines sont acceptables mais doivent être documentés. | Exiger la répétabilité exacte sur une machine/configuration fixée; comparer Windows/Linux sans exiger des empreintes identiques. |
| 100–500 agents couplés | R3 : 100 agents × 5 000 ticks, deux empreintes identiques et 25 chaînes terminées. Aucun résultat couplé à 500 agents n’est fourni. | Capacité à 100 agents démontrée pour ce scénario; capacité cible 500 agents non démontrée. |
| Vitesse exploitable pour les campagnes | Les benchmarks existants montrent un débit faible et disparate selon le périmètre; le run 500 agents manque. | Maximiser et publier le débit à 100/500 agents; 20 ticks/s reste une référence historique, pas une porte ferme. |
| Preuve d’émergence collective | ECHOS qualifie son score composite et ses seuils d’exploratoires/non calibrés. Le propriétaire exige un résultat positif dans ≥1/5 seeds pour les expériences prioritaires. | Pas encore démontré. Chaque résultat positif doit reposer sur des métriques pré-définies et une répétition exacte de la seed; un second protocole indépendant est nécessaire avant une affirmation générale. |

### Ce que R3 prouve — et ne prouve pas

R3 est une preuve utile de répétabilité et de planification de recettes : 100 agents, 5 000 ticks, deux empreintes `855fdc2e1387e8d3`, 25 chaînes terminées par passe. Les objectifs de production sont toutefois fournis explicitement (`stone_pickaxe`, `chest`, `wooden_bucket`, `stone_hoe`, `furnace`). Les étapes ne sont pas codées à la main, ce qui valide le chaînage de recettes; le choix des objectifs ne constitue pas une émergence spontanée. Puisque `StepCoupled` ne fait pas tourner les mécanismes sociaux de SYNE, ce run ne démontre ni coopération, ni auto-organisation, ni civilisation.

La mesure de 8,4 ms attribuée au round-trip hôte dans le rapport R3 est en outre signalée par ses auteurs comme non rapprochée du benchmark B9 (environ 357 ms à 100 agents à cette date). Elle ne doit pas servir à déclarer le budget global tenu avant d’avoir harmonisé les périmètres de mesure.

## Constats de revue

### F-01 — Les mécanismes sociaux SYNE ne tournent pas dans le tick couplé

**Sévérité : bloquant pour l’objectif; confiance élevée.** `CognitionPipeline.StepCoupled` exécute les besoins, la délibération, puis la décroissance des croyances, de la mémoire spatiale et de la confiance. Son propre commentaire exclut communication, groupes, naissances, mortalité et régénération du chemin couplé. Cette exclusion est compréhensible pour éviter une seconde autorité physique, mais l’architecture ne précise pas encore comment les règles sociales et les changements de population participent au run PRISM.

**Impact** : le chemin exécuté n’est pas celui qui porte les mécanismes nécessaires à l’émergence annoncée. Il faut définir une autorité unique et un contrat de tick pour chaque mécanisme; ne pas simplement dupliquer dans SYNE des états physiques dont PRISM est propriétaire.

**Preuve** : [`CognitionPipeline.Coupled.cs`](../../syne/Simulation.Core/Cognition/CognitionPipeline.Coupled.cs), [`COMMUNICATION.md`](../COMMUNICATION.md), [`SOCIAL_NETWORK.md`](../syne/SOCIAL_NETWORK.md).

### F-02 — La phase d’arbitrage PRISM n’arbitre pas les conflits dans l’hôte

**Sévérité : élevée; confiance élevée.** L’hôte branche `WorldTickPhase.Arbitration` sur `WorldActionStateTickPhase`; son `Execute` ne fait que valider le contexte. `ConflictArbitrator.Resolve` existe et dispose de tests, mais aucune référence d’appel à l’hôte n’a été trouvée. `CommandDispatchPhase` traite ensuite les commandes dans leur ordre d’entrée.

**Impact** : le résultat de conflits entre agents peut dépendre de l’ordre du tableau fourni par l’appelant, plutôt que de la règle déterministe/équitable annoncée. Un comportement séquentiel peut être déterministe sans être neutre ni équitable.

**Preuve** : [`PrismHostRuntime.cs`](../../prism/Prism.Host/Hosting/PrismHostRuntime.cs), [`WorldActionStateTickPhase.cs`](../../prism/Prism.Host/Ticking/WorldActionStateTickPhase.cs), [`CommandDispatchPhase.cs`](../../prism/Prism.Host/Ticking/CommandDispatchPhase.cs), [`ConflictArbitrator.cs`](../../prism/Prism.Core/Simulation/ConflictArbitrator.cs), [`SIMULATION_LOOP.md`](../prism/SIMULATION_LOOP.md) §2–4.

### F-03 — La phase `RandomUpdates` est déclarée mais remplacée par un no-op

**Sévérité : élevée si l’écologie aléatoire fait partie du monde de référence; confiance élevée.** `PrismHostRuntime` ne branche pas `WorldTickPhase.RandomUpdates`; le cas tombe dans `NoOpWorldTickPhase`. Les systèmes `RandomTickProcessor` et `GrassSpreadSystem` existent et la documentation les décrit comme consommateurs des mises à jour aléatoires.

**Impact** : les expériences qui supposent la propagation d’herbe ou d’autres changements aléatoires ne testent pas nécessairement la simulation décrite. Soit la phase doit être connectée, soit elle doit être explicitement désactivée/retirée du contrat des profils.

**Preuve** : [`PrismHostRuntime.cs`](../../prism/Prism.Host/Hosting/PrismHostRuntime.cs), [`WorldTickPhase.cs`](../../prism/Prism.Host/Ticking/WorldTickPhase.cs), [`RandomTickProcessor.cs`](../../prism/Prism.Core/Time/RandomTickProcessor.cs), [`SIMULATION_LOOP.md`](../prism/SIMULATION_LOOP.md) §2 et §6.

### F-04 — Le débit end-to-end à 100–500 agents reste à caractériser et à maximiser

**Sévérité : élevée pour le coût des campagnes; confiance élevée qu’il manque une mesure 500-agent comparable.** Le benchmark B9 antérieur, mesuré sur trois runs, indique environ 357 ms de round-trip à 100 agents et 1 531 ms à 1 000 agents. L6 rapporte une baseline de 552 ms et 1 116 ms respectivement, avec seulement deux runs; ses comparaisons de performance sont qualifiées de non concluantes. Le scénario 500 agents n’a pas été rejoué dans L6. Le propriétaire privilégie désormais le débit maximal plutôt qu’un seuil fixe de ticks/s : les budgets PRISM restent des références diagnostiques, pas des critères d’acceptation.

**Impact** : les données actuelles ne permettent pas de prévoir le coût des campagnes 10k/50k sur toute la plage 100–500. Les mesures de SYNE seul (30,5 ms/tick en R3) ne représentent pas le coût total du moteur monde + transport. Mesurer et réduire ce coût reste important, sans transformer le débit en barrière artificielle indépendante des usages.

**Preuve** : [`PERFORMANCE.md`](../prism/PERFORMANCE.md), [`L6-REPORT.md`](../prism/L6-REPORT.md), [`G5-R3-REPORT.md`](../prism/G5-R3-REPORT.md).

### F-05 — Déterminisme exact à même machine; écarts intermachines à documenter

**Sévérité : moyenne; confiance élevée sur la portée retenue.** Les tests et rapports attestent des répétitions avec seed/config/version identiques. SYNE emploie des `double` dans les besoins, croyances et utilités; le bit-à-bit entre machines n’est pas établi. Le propriétaire accepte que les résultats diffèrent entre machines, à condition de les documenter.

**Impact** : chaque campagne doit figer machine, OS, build, seed, configuration et état initial; une reprise ou répétition sur la même machine/configuration doit rester identique. Windows/Linux doivent être testés comme plateformes supportées, sans exiger des empreintes croisées identiques; toute divergence connue doit être rapportée, pas masquée.

**Preuve** : [`DETERMINISM.md` SYNE](../syne/DETERMINISM.md), [`DETERMINISM.md` PRISM](../prism/DETERMINISM.md), PRISM-079 dans [`ISSUES.md`](../prism/ISSUES.md).

### F-06 — Le périmètre 2.5D est confirmé

**Sévérité : aucune dans le périmètre actuel; confiance élevée.** Le propriétaire confirme le modèle par colonnes et couches, sans tunnels, grottes, cavités ni surplombs. La roadmap peut désormais éviter de traiter la 3D libre comme une décision bloquante; l’ADR ne sera rouverte que si une expérience centrale en dépend.

**Preuve** : [`ADR-011-modele-25d.md`](../prism/adr/ADR-011-modele-25d.md) et cadrage propriétaire du 5 décembre 2026.

### F-07 — Les résultats de campagne ne démontrent pas une civilisation

**Sévérité : bloquant pour la preuve de l’objectif; confiance élevée.** Les chaînes R3 établissent l’exécution de tâches de fabrication; les buts sont fournis, et les systèmes sociaux ne tournent pas en couplage. Le propriétaire attend un résultat positif dans au moins une des cinq seeds par expérience prioritaire; ce résultat n’est pas encore établi. Les indicateurs ECHOS sont explicitement exploratoires, leurs poids et seuils ne sont pas calibrés.

**Impact** : un résultat positif est un objectif explicite, mais ne doit pas être encodé dans les règles ni mesuré uniquement par le score ECHOS. L’expérience 1 doit comparer une détection exogène des colonies par ECHOS à un traitement avec le `GroupSystem` générique; dans le premier bras, aucune étiquette de groupe ne doit revenir influencer SYNE. Une seed positive doit être reproductible exactement; généraliser exigera une confirmation indépendante.

**Preuve** : [`G5-R3-REPORT.md`](../prism/G5-R3-REPORT.md), [`EMERGENCE_INDICATORS.md`](../echos/EMERGENCE_INDICATORS.md), [`LIMITATIONS.md`](../echos/LIMITATIONS.md), PRISM-123…125 et ECHOS-130.

### F-08 — `PrismWorldAdapter` peut laisser sa grille spatiale périmée

**Sévérité : moyenne; confiance élevée.** Le constructeur prenant `spatialCellSize` délègue à un constructeur sans transmettre la valeur; `Grid` utilise toujours `10.0`. `AddEntity` inscrit l’entité dans la grille, mais `ApplyAgentStates` change directement sa position sans appeler `Grid.Move`.

**Impact** : `SpatialGrid.QueryCircle` peut interroger une cellule ancienne après synchronisation externe. Le défaut est latent dans `StepCoupled`, qui ne lance pas la perception locale; il devient observable si un appelant de l’adaptateur utilise la grille.

**Preuve** : [`PrismWorldAdapter.cs`](../../syne/Simulation.Core/World/PrismWorldAdapter.cs), [`SpatialGrid.cs`](../../syne/Simulation.Core/World/SpatialGrid.cs).

### F-09 — Sources de vérité documentaires incohérentes

**Sévérité : moyenne; confiance élevée.** Les docs de haut niveau n’ont pas partout rattrapé le code et l’état récent : `docs/ARCHITECTURE.md` décrit un installateur limité à une spécification et un arbre sans code; `docs/README.md` présente un état antérieur; la documentation du host présente les actions comme raccordées alors que des phases métier restent des no-op. Des pages composants portent des dates/statuts différents.

**Impact** : un lecteur ne peut pas toujours séparer « spécifié », « présent dans Core », « branché au host », « vérifié dans un run » et « validé scientifiquement ». Les états devraient utiliser ces niveaux distincts.

### F-10 — Le verrou ECHOS est désynchronisé de son manifeste

**Sévérité : faible à moyenne; confiance élevée.** `echos/pyproject.toml` déclare `pyarrow>=20,<26`, mais `echos/uv.lock` ne contient pas `pyarrow`. `uv run` a dû resynchroniser et modifier le lock pour exécuter l’environnement avant que le lockfile ne soit restauré à l’état initial.

**Impact** : les exécutions reproductibles par lock ne garantissent pas la dépendance de stockage effectivement déclarée; la validation locale peut modifier silencieusement le lock.

## Qualité et preuves d’ingénierie

**Points solides**

- Frontières de responsabilité bien comprises : PRISM est l’autorité physique, SYNE la cognition, ECHOS l’observateur.
- Tick lockstep, versionnage de contrat, idempotence, persistance/reprise et empreintes constituent une base adaptée à l’analyse causale.
- PRISM a des protections concrètes contre les régressions de trajectoire et des audits de conservation; le code de navigation et de perception a été optimisé par mesure.
- Les tests sont nombreux et les suites principales passent. Les écarts relevés portent surtout sur le raccordement des systèmes et les preuves de niveau produit/science, pas sur l’absence de tests unitaires.

**Réserves de validation locale**

| Suite exécutée | Résultat observé |
|---|---|
| `dotnet test Syne.sln --no-restore --configuration Release` (depuis `syne`) | 813 réussis |
| `dotnet test Prism.sln --no-restore --configuration Release` (depuis `prism`) | 539 réussis |
| `uv run --project . --extra dev pytest -q` (depuis `echos`) | Réussie avec couverture **91,44 %**; des tests d’intégration sont ignorés par leurs gardes d’environnement |
| `dotnet test launcher\Launcher.sln --no-restore --configuration Release --nologo` | Unit 181/181, Integration 20/20, E2E 35 réussis; 4 cas E2E échouent comme `$XunitDynamicSkip$` faute de `LIVEX_SYNE_PUBLISHED_ROOT`; code de sortie non nul |
| `dotnet test installer\Setup.sln --no-restore --configuration Release --nologo` | 120 réussis |

Le résultat Launcher est une **limite de configuration du test local**, pas une preuve d’une régression fonctionnelle; les quatre parcours exigent une publication SYNE réelle. En revanche, il empêche de considérer la validation bout en bout réelle comme passée dans cette exécution.

## Décisions recommandées

1. Définir les propriétaires et l’ordre causal des systèmes sociaux dans un tick SYNE↔PRISM; SYNE pilote les mécanismes sociaux et PRISM applique les conséquences physiques.
2. Brancher, ou déclarer explicitement inactives, les phases d’arbitrage et de mises à jour aléatoires.
3. Mesurer puis maximiser le round-trip complet à 100 et 500 agents, avec 10k/50k ticks selon l’expérience; séparer coût SYNE, tick PRISM et transport.
4. Garantir les répétitions exactes sur une machine/configuration fixée; publier les différences intermachines, Windows et Linux.
5. Construire le portefeuille des expériences selon les métriques du document fourni. Pour l’expérience 1, ablater le `GroupSystem`; viser un résultat positif sur au moins une seed parmi cinq, sans coder le résultat mesuré.
6. Livrer le mode ouvert avec sauvegarde/reprise manuelles et le viewer accéléré (idéal : 24 heures simulées en une heure réelle).

La séquence de travail et les tickets proposés sont dans la [roadmap d’alignement](ROADMAP-ALIGNEMENT-LIVEX.md) et le [backlog de revue](BACKLOG-REVUE-LIVEX.md).

## Note du 10 décembre 2026 — constats F-01 et F-03 périmés

**Nature** : note ajoutée après coup, sur constat de code daté. Le corps de la revue n’est pas réécrit ; les deux constats restent dans le texte comme trace de l’état du 5 décembre 2026.

- **F-01** : `CognitionPipeline.StepCoupled` appelle `StepSocialSystems(..., managePopulation: false)`, qui exécute la communication, les messages, les engagements et les groupes. Seules les naissances et la mortalité sont exclues. Le constat reste valable pour la population, pas pour la communication ni les groupes. REV-02 doit être relu avant exécution.
- **F-03** : `PrismHostRuntime` branche `RandomUpdatesTickPhase`. La phase est inactive seulement si le pack ne déclare pas `updates.randomTicksPerChunkPerTick` (ou les matériaux `grass`/`dirt`), et non parce que l’hôte la remplace par un no-op. REV-04 doit être relu avant exécution.

Preuve, portée et écarts numérotés : [REV-01 — contrat du tick](REV-01-CONTRAT-TICK-2026-12-10.md), écarts E14 et E15.
