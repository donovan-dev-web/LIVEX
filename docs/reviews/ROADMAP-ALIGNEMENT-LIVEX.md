# Roadmap d’alignement LIVEX vers l’émergence collective

**Périmètre** : SYNE, PRISM, ECHOS, Launcher et installateur.
**Principe** : portes de sortie mesurables, sans dates. Cette roadmap complète les roadmaps composants; elle ne les remplace pas.
**Cadrage propriétaire** : complété le 5 décembre 2026 à partir des réponses de cadrage et de [`Expériences scientifiques LIVEX.txt`](../../docs/experiments/archive/experiences-scientifiques-livex.txt).

## Orientation

L’objectif n’est pas de maximiser le nombre de fonctionnalités, mais de rendre vérifiable la chaîne suivante :

> règles initiales et configuration → décisions BDI → commandes concurrentes → monde physique → observations → croyances/mémoires → comportements collectifs → traces et analyses reproductibles.

Chaque porte doit séparer clairement **spécifié**, **implémenté**, **branché**, **testé** et **démontré en campagne**. La validation d’un composant isolé ne franchit pas à elle seule une porte de la chaîne.

## Phases du programme

### Phase 1 — Réalisation

Implémenter et intégrer les mécanismes SYNE↔PRISM, les garanties de rejeu et de reprise, les profils d’expérience, les métriques et la chaîne de livraison. Les tests unitaires, d’intégration et les fixtures synthétiques sont autorisés pour valider le code. **Aucune campagne scientifique ni conclusion empirique n’est lancée dans cette phase.**

La phase se termine quand les portes d’implémentation ci-dessous sont satisfaites et qu’un paquet de handoff contient les profils, protocoles préenregistrables, données attendues, formats et commandes permettant à un autre agent d’exécuter les campagnes.

### Phase 2 — Campagnes scientifiques

Cette phase sera conduite ultérieurement par un autre agent IA. Elle exécutera les expériences décrites dans le portefeuille, sur les seeds et horizons retenus, puis analysera les résultats. Le résultat positif visé dans au moins une des cinq seeds prioritaires est un **objectif de découverte**, jamais une condition d’acceptation du code ni une raison de modifier les règles ou seuils après observation.

## Portes de réalisation (phase 1)

### R0 — Cadrage confirmé

**Décisions retenues**
- **Monde** : le 2.5D par colonnes est accepté; un volume 3D libre n’est pas requis pour la roadmap actuelle.
- **Responsabilités** : SYNE détient cognition et règles sociales; PRISM demeure l’unique autorité des effets physiques.
- **Reproductibilité** : répétition exacte attendue pour un même build, seed, configuration, état initial et machine. Les différences entre machines sont acceptables si elles sont mesurées et documentées; pas d’exigence d’empreinte identique entre Windows et Linux.
- **Échelle** : 100–500 agents. Le headless vise le débit maximal, sans seuil minimal fixe de ticks/s; le débit et les percentiles sont publiés à chaque campagne.
- **Campagnes bornées** : 10 000 ou 50 000 ticks selon l’expérience.
- **Mode ouvert** : pas d’horizon prédéfini; sauvegarde, chargement et reprise manuels sont disponibles; aucun autosave supplémentaire n’est exigé. Les checkpoints automatiques PRISM déjà présents peuvent rester configurables.
- **Viewer** : simulation accélérée et configurable; objectif idéal d’une journée simulée (jour + nuit) par heure réelle. Avec 480 ticks/jour, cela représente 8 ticks/minute, soit environ un tick toutes les 7,5 secondes; le ratio est recalculé si la configuration du calendrier change. La cadence de rendu reste indépendante.
- **Plateformes** : Windows prioritaire, Linux supporté.
- **Phénomènes visés** : colonies, commerce, hiérarchies, traditions, résilience, économie et coopération/conflit. Traditions et transmission intergénérationnelle sont une phase ultérieure.
- **Résultat positif** : visé dans au moins une des cinq seeds par expérience prioritaire. Cette première occurrence est une porte de découverte, pas une preuve suffisante pour une généralisation scientifique.

**Sortie** : le cadrage est accepté; les métriques et seuils spécifiques restent à préenregistrer pour chaque expérience. Un indice composite ECHOS ne constitue jamais, à lui seul, une preuve.

### R1 — Compléter et spécifier la boucle couplée

**Objectif** : une exécution SYNE↔PRISM couvre les mécanismes nécessaires sans dupliquer l’autorité.

**Travaux**
- Écrire la table normative du tick : état d’entrée, acteur propriétaire, phase, événements/commandes produits, observations retournées.
- Raccorder dans SYNE communication, coopération, spécialisation, décisions de groupe et institutions comme mécanismes sociaux; PRISM applique les conséquences physiques convenues.
- Définir les échanges commerciaux comme une capacité générique, sans programmer une monnaie, une valeur des objets ou un résultat économique ciblé.
- Définir les transitions de population uniquement au niveau requis pour la phase « traditions », qui est reportée.
- Établir des tests d’intégration multi-agent sur les mécanismes sociaux choisis, pas uniquement sur le contrat de messages.

**Porte** : au moins un scénario multi-agent où une information échangée modifie ultérieurement croyances/décisions, avec causalité et empreinte rejouables; les effets physiques ont un propriétaire unique.

### R2 — Rendre l’ordonnancement du monde fidèle au contrat

**Objectif** : toute phase annoncée est réellement exécutée ou explicitement déclarée inactive dans le profil.

**Travaux**
- Raccorder l’arbitrage aux revendications concurrentes ou supprimer l’affirmation d’arbitrage et définir une sémantique séquentielle normative.
- Raccorder `RandomUpdates` à `RandomTickProcessor`/`GrassSpreadSystem` pour les profils concernés; sinon, désactiver la capacité dans le contrat et les rapports.
- Ajouter des tests de bout en bout de conflits, conservation et ordre canonique.

**Porte** : permuter l’ordre d’arrivée des commandes concurrentes ne change pas les gagnants/résultats quand la politique est déclarée neutre à l’ordre; les graines contrôlent les mises à jour aléatoires; les empreintes et événements restent reproductibles.

### R3 — Maximiser et mesurer la capacité end-to-end

**Objectif** : prouver la capacité à 100–500 agents en incluant cognition, hôte, transport, perception et persistance réellement activée.

**Travaux**
- Stabiliser un harnais qui sépare coût SYNE, PRISM, sérialisation/transport et round-trip.
- Exécuter 100 et 500 agents sur les horizons de 10k/50k et modes monde pertinents; ne pas extrapoler une mesure à 100 ou 1 000 agents vers la charge 500.
- Publier médiane, p95, allocations, pause GC, variance, environnement, commits, versions, configuration, seed et empreintes.
- Profilage avant toute optimisation; les pistes actuelles incluent perception, macros, transport et allocations, pas seulement le pathfinding.
- Le seuil historique PRISM de 20 ticks/s à 100 agents reste un repère de comparaison, pas une condition de passage. Augmenter le débit headless autant que possible et publier les gains et limites.

**Porte** : résultats fiables et comparables à 100 et 500 agents; débit, p95 et incertitude publiés; toute optimisation conserve la trajectoire dans un rejeu sur la même machine/build/configuration. Aucun seuil fixe de ticks/s n’est exigé par le cadrage propriétaire.

### R4 — Garantir la répétabilité locale et documenter les écarts

**Objectif** : assurer la répétabilité exacte dans un environnement fixé et rendre les variations entre machines auditables.

**Travaux**
- Épingler empreintes monde, état cognitif, événements et commandes pour le même seed/config/version.
- Répéter sur la même machine un run avec le même build, seed, configuration et état initial; le résultat attendu est bit-à-bit identique.
- Exécuter sous Windows et Linux en tant que plateformes supportées, mais documenter les écarts entre machines/OS plutôt que d’exiger des empreintes croisées identiques; conserver la provenance et le premier tick divergent.
- Tester reprise après sauvegarde manuelle vs run continu, avec les systèmes sociaux activés.
- Traiter l’ordre de commande, l’ordre de parcours des collections et la cadence de checkpoints comme entrées contrôlées.

**Porte** : répétitions et reprises sur la même machine identiques; campagnes Windows/Linux décrites avec leurs paramètres et écarts observés; chaque divergence est détectable, attribuée et archivée.

### R5 — Préparer les protocoles scientifiques sans lancer les campagnes

**Objectif** : rendre chaque expérience exécutable et interprétable sans produire de résultat scientifique dans la phase 1.

**Travaux**
- Spécifier par expérience l’hypothèse, variables indépendantes, métriques, définition quantitative d’un résultat positif, contrôles, exclusions, graines et horizon.
- Implémenter et versionner les profils reproductibles et les ablations nécessaires, sans encoder le résultat recherché dans les règles.
- Implémenter les exports de données brutes, provenance, métriques et rapports requis pour analyse par l’agent de phase 2.
- Tester les calculs et rapports sur des fixtures synthétiques dont les résultats attendus sont connus; ces tests techniques ne sont pas des campagnes.
- Garder les indicateurs ECHOS exploratoires jusqu’au calibrage et à la validation externe; distinguer explicitement hypothèse, mesure et interprétation.

**Porte** : chaque expérience prioritaire peut être lancée par configuration, ses critères sont définis avant toute observation, ses ablations sont disponibles et ses données sont exportables avec provenance. Aucune affirmation d’émergence n’est produite en phase 1.

#### Portefeuille d’expériences

| Expérience | Protocole et observables visés | Horizon cible | Phase |
|---|---|---:|---|
| **E1 — Colonies** | Ressources distribuées, communication désactivée; groupes, taille moyenne et persistance mesurés. Comparer un bras sans `GroupSystem` actif où ECHOS infère les communautés sans réinjection, à un bras avec détection générique des groupes. | 10 000 ticks | Prioritaire |
| **E2 — Commerce** | Zones riches en ressources différentes; spécialisation issue des expériences; échanges, flux et dépendance mutuelle mesurés sans monnaie programmée. | 50 000 ticks | Prioritaire |
| **E3 — Hiérarchies** | Agents identiques au départ; centralité et influence inférées depuis les interactions, sans traiter un champ `leader` programmé comme preuve en soi. | 10 000 ticks | Prioritaire |
| **E4 — Traditions** | Plusieurs méthodes pour un même problème; diffusion et persistance d’une stratégie entre générations. Requiert les systèmes de population/transmission, reportés à une étape ultérieure. | 50 000 ticks | Phase ultérieure |
| **E5 — Résilience** | État stable puis sécheresse, retrait de ressource ou catastrophe; mortalité, réorganisation et nouveaux comportements mesurés. | 50 000 ticks | Prioritaire |
| **E6 — Économie** | Ressources rares, besoins variés et stockage; rareté, circulation et concentration mesurées; un objet peut acquérir une valeur d’échange sans monnaie codée. | 50 000 ticks | Prioritaire |
| **E7 — Coopération/conflit** | Deux groupes isolés puis ouverture d’un corridor; échanges, conflits et alliances mesurés. | 10 000 ticks | Prioritaire |

Chaque expérience définit avant exécution ses seuils opérationnels (p. ex. « groupe stable », « échange spontané », « centralité ») et les ablations permettant de vérifier que le résultat n’est pas directement induit par le mécanisme qu’il prétend mesurer. Le succès positif attendu est au moins une seed sur cinq; cette fréquence est un seuil de découverte, pas une estimation robuste de prévalence.

**Préparation technique en cours (phase 1).** PRISM accepte maintenant des champs `initialResources`
dans `params.json` : item et quantité validés, aire rectangulaire en colonnes, nombre de piles,
placement reproductible sur cases libres, fraîcheur issue du pack, persistance en checkpoint et
prise en compte dans le stock initial du ledger. Cette capacité fournit un mécanisme général pour
préparer des ressources spatialement différenciées (notamment E2/E6); elle ne définit pas encore
les profils complets, contrôles, perturbations et protocoles de ces expériences. Aucune campagne
ni mesure scientifique n'a été exécutée.

**Avancement d’implémentation (5 décembre 2026).** Les surcouches SYNE E1/E3
existent et sont validées par des tests de configuration; les expériences restent
à compléter côté monde, protocoles et exports. Pour les capacités génériques
d’échange attendues avant E2, PRISM expose maintenant `Echanger` avec items et
quantités explicites et règlement atomique tout-ou-rien après acceptation SYNE.
SYNE implémente maintenant la politique BDI de surplus/besoin, l'offre ciblée,
l'acceptation/refus, le write-back `Echanger` et la persistance des négociations
en cours. La campagne E2, ses mesures, son protocole scientifique complet et la
validation de bout en bout après redémarrage restent différés. Aucun run
scientifique, test de campagne ou mesure n'a été réalisé.

**Préparation E2/E5/E6/E7 (5 décembre 2026).** PRISM expose des perturbations exogènes
planifiées (`fill`/`clear` dans `params.json`, appliquées une fois au tick déclaré, ordre
`(tick, id)`, événement `perturbation_applied`, blocs persistés dans les checkpoints et ledger de
matière inchangé). Sept packs de monde existent : commerce à zones complémentaires, résilience
avec sécheresse contrôlée et son contrôle, économie rare et son contrôle abondant,
coopération/conflit avec mur d'isolement puis corridor et son contrôle sans barrière. Quatre
surcouches SYNE et une ablation de communication les accompagnent. Les protocoles
préenregistrables correspondants sont dans [`docs/experiments/`](../experiments/README.md), avec
hypothèses, variables, métriques, contrôles, cinq graines, horizons, commandes, exports et rejeu.
**Restent à faire, et ne sont pas revendiqués** : tests et fixtures synthétiques, seuils
numériques préenregistrés, exécution des campagnes, mesures, validation de l'isolement d'E7 et du
retrait complet de l'eau d'E5, et déploiement des packs non minimaux par la publication. E1/E3
sont encore sans protocole; E4 reste différée.

#### Handoff vers la phase 2

Le paquet destiné à l’autre agent IA doit contenir, par expérience : profil et version, hypothèse et critères préenregistrés, contrôle/ablation, cinq seeds, horizon, commandes exactes, manifeste de données, schéma des métriques et procédure de rejeu. L’agent rapporte les résultats nuls comme positifs, rejoue les seeds positives sur la même machine et ne généralise pas sans confirmation indépendante. Les campagnes commencent seulement après la validation de la porte R5 et de la reprise R6.

### R6 — Mode ouvert et persistance manuelle

**Objectif** : lancer une simulation sans horizon prédéfini, la laisser tourner, puis la sauvegarder, charger et reprendre manuellement.

**Travaux**
- Établir un chemin de sauvegarde manuelle sûr et atomique du couplage complet : monde, état cognitif/social, RNG, tick, configuration, versions et curseurs d’événements.
- Reprendre au tick suivant, sans double application de commande/événement; comparer à une exécution ininterrompue sur la même machine/build.
- Rendre explicites les commandes pause, sauvegarde, chargement, reprise et arrêt dans le Launcher; afficher les erreurs de sauvegarde/restauration.
- Aucun nouvel autosave n’est requis; conserver les checkpoints automatiques PRISM existants s’ils sont configurés et expliquer clairement le comportement effectif à l’utilisateur.

**Porte** : run sans limite de ticks déclaré, sauvegarde déclenchée par l’utilisateur, chargement et reprise bit-identiques au run continu dans le périmètre de déterminisme retenu.

### R7 — Viewer et chaîne de livraison

**Objectif** : expérience interactive accélérée et campagnes archivées sur Windows, avec support Linux.

**Travaux**
- Pour le viewer, viser une journée simulée (24 h, jour + nuit) en une heure réelle, à vitesse configurable. Avec le profil actuel de 480 ticks/jour, cela correspond à 8 ticks/minute; la mesure doit confirmer la cadence réellement soutenue.
- Garder cadence de rendu et cadence des ticks distinctes; le viewer ne doit pas devenir l’autorité du monde ni ralentir les campagnes headless.
- Exécuter Launcher contre composants réels publiés; faire compter les prérequis manquants comme des skips, non comme des faux échecs.
- Archiver par run la config complète, content hash, versions, seed, empreintes, flux PRISM et rapport ECHOS.
- Vérifier l’installation V2 en priorité sur Windows et maintenir une recette de support Linux.

**Porte** : campagnes techniques/configuration et sauvegarde testées sans prétention scientifique; le viewer atteint la vitesse cible ou publie clairement son écart; installation Windows vérifiée et recette Linux supportée. Les campagnes scientifiques restent réservées à la phase 2.

**État (5 décembre 2026)** : la cadence du run couplé est réglable pendant le run
(`POST /api/control/speed` côté SYNE, champ « Cadence » du Launcher) et prend effet au
tick suivant sans changer les empreintes. Le parcours manuel Launcher→PRISM→SYNE→Viewer
a été corrigé : les boutons Play/Pause/Stop/Quitter étaient tous désactivés faute de
`CommandParameter`, et le rafraîchissement intégral des listes toutes les 800 ms faisait
crasher Avalonia en page défilée (ancre de `ScrollContentPresenter` retirée pendant un
arrange). Les listes sont désormais mises à jour sur place. Restent **à faire** :
rejouer le parcours manuel sur plusieurs minutes et consigner l'absence de dump (REV-21),
mesurer la cadence réellement soutenue, vérifier la cible 8 ticks/minute, séparer cadence
de rendu et cadence des ticks, nettoyer le double `--connect` du viewer (REV-22), et
établir la recette de distribution Windows/Linux. Aucune mesure n'a été exécutée.

## Priorisation

1. **R0 est cadrée**. **R1** : rendre exécutables les mécanismes sociaux sous l’autorité SYNE et établir une expérience multi-agent causale.
2. **R2** : corriger l’écart entre phase promise et phase exécutée.
3. **R3 en parallèle** : produire une baseline fiable à 100/500 puis maximiser le débit sans inventer de minimum.
4. **R4–R5** : garantir la répétition locale, puis préparer profils, métriques, contrôles et exports sans exécuter de campagne.
5. **R6–R7** : implémenter reprise manuelle, viewer accéléré et livraison Windows/Linux; produire le handoff.
6. **Phase 2 (autre agent)** : exécuter les campagnes prioritaires et différer E4 jusqu’à disponibilité du cycle de vie/transmission.

## Risques à suivre

| Risque | Indicateur précoce | Réponse |
|---|---|---|
| Mécanismes sociaux non exécutés en couplage | Aucun scénario où un message d’un agent modifie une décision ultérieure d’un autre | Bloquer les affirmations d’émergence; terminer R1 |
| Ordre d’entrée déterminant les conflits | Résultat différent après permutation des commandes d’un même tick | Intégrer la politique normative en R2 |
| Optimisation guidée par mauvais goulot | Mesures non rapprochables ou changement de poste dominant | Refaire profil end-to-end et publier l’incertitude |
| Mesure de groupe circulaire | Les groupes observés proviennent uniquement du champ `groups[]` produit par SYNE | Comparer l’inférence ECHOS sans `GroupSystem` actif à la détection générique avec ablation |
| Résultat positif sur une seed surinterprété | Une occurrence est présentée comme une loi générale | Rejouer la seed et exiger une confirmation indépendante avant généralisation |
| Métrique confondue avec phénomène | Résultat favorable seulement sur EmergenceScore | Ablations, métriques indépendantes et publication de la provenance |
| Écarts entre machines mal interprétés | Seeds/configs/builds différents comparés comme s’ils étaient équivalents | Épingler provenance, documenter premier tick divergent et comparer à périmètre égal |

Les tickets d’exécution proposés, leurs dépendances et leurs critères d’acceptation sont dans le [backlog de revue](BACKLOG-REVUE-LIVEX.md). Les portes existantes PRISM G1/G7–G8 et les tickets composants cités doivent être conservés comme références plutôt que recréés sous un nouvel identifiant.

## Plan de validation différée — autre agent

**Aucun test, benchmark, mesure de cadence ou campagne n’est à lancer pendant l’implémentation.** L’agent chargé ultérieurement de la validation exécute les commandes ci-dessous après gel du code, consigne la commande exacte, l’environnement, le résultat et les artefacts. Un test unitaire vert ne remplace pas une porte d’intégration; les tests techniques ne sont pas des campagnes scientifiques.

| Tâche à réaliser | Commande / procédure | Prérequis | Critère et preuve à consigner |
|---|---|---|---|
| Valider le build UI et le XAML Launcher | `dotnet build launcher\Launcher.App\Launcher.App.csproj` | SDK .NET du dépôt | Build sans erreur; noter les avertissements. |
| Exécuter tous les tests SYNE | `dotnet test syne\Syne.sln` | SDK .NET; poste au repos pour les tests de performance | Aucun échec; conserver le résumé par projet. Refaire isolément tout seuil temporel qui aurait été affecté par la charge concurrente. |
| Exécuter tous les tests PRISM | `dotnet test prism\Prism.sln` | SDK .NET | Aucun échec; conserver le résumé par projet. |
| Exécuter tous les tests Launcher | `dotnet test launcher\Launcher.sln` | SDK .NET | Aucun échec; les cas réels sans prérequis doivent apparaître comme ignorés, pas comme échecs. |
| Vérifier le contrat causal des checkpoints | `dotnet test syne\Simulation.Console.Tests\Simulation.Console.Tests.csproj --filter "FullyQualifiedName~CoupledCheckpointStoreTests|FullyQualifiedName~PrismCoupledRunnerTests"` | SDK .NET | Round-trip des observations, rejet des snapshots altérés/désalignés et observations fournies à la première décision après restauration. |
| Vérifier le passage des profils de campagne | `dotnet test launcher\Launcher.Tests.Unit\Launcher.Tests.Unit.csproj --filter "FullyQualifiedName~RunEngineProfileTests|FullyQualifiedName~CampaignRunnerTests|FullyQualifiedName~ReportProvenanceTests"` | SDK .NET | La configuration JSON incluse traverse définition → campagne → run → fichier moteur; agents/cadence effectifs supplantent les valeurs contradictoires et sont attestés dans `config.resolved.json`. |
| Vérifier le refus des clés SYNE inconnues | `dotnet test syne\Simulation.Core.Tests\Simulation.Core.Tests.csproj --filter "FullyQualifiedName~ConfigLoaderMergeJsonTests"` | SDK .NET | Une faute de frappe ou clé inconnue est explicitement rejetée; une surcouche partielle valide continue de préserver les clés omises. |
| Vérifier l'immuabilité des checkpoints PRISM manuels | `dotnet test prism\Prism.Host.Tests\Prism.Host.Tests.csproj --filter "FullyQualifiedName~WorldCheckpointStoreTests"` | SDK .NET | Une réutilisation d'ID manuel est refusée sans remplacer le tick/état antérieur; les mises à jour de checkpoint automatique restent compatibles avec la rétention. |
| Vérifier le curseur SYNE (tick et PRNG) | `dotnet test syne\Simulation.Core.Tests\Simulation.Core.Tests.csproj --filter "FullyQualifiedName~CognitionOnlySnapshotTests"` | SDK .NET | Après restauration, état PRNG et tick SYNE égaux au snapshot; configuration/version incompatibles refusées avant la modification de la cognition. |
| Vérifier une reprise couplée complète | Ajouter/exécuter un scénario Launcher↔SYNE↔PRISM : lancer un run déterministe, sauvegarder manuellement après le tick T, arrêter les processus, relancer depuis les dossiers stables, reprendre à T+1; comparer au run continu | Build identique; même machine, seed, profil, `contentHash`; paire de checkpoints valide | Même tick, commandes, événements, état cognitif et empreintes PRISM/SYNE; aucune commande/observation du tick T rejouée. Archiver les deux flux et le premier champ divergent en cas d’écart. |
| Vérifier les checkpoints incomplets et la provenance | Rejouer la reprise avec SYNE absent/corrompu, mauvais tick, mauvais `contentHash`, manifeste absent/désaligné, identifiant déjà utilisé/invalide, observations altérées et écriture PRISM/SYNE partielle | Fixtures de checkpoint; aucun composant scientifique requis | Refus explicite; aucune reprise partielle présentée comme réussie; aucun chemin hors du dossier de checkpoint n’est écrit. |
| Vérifier les tests Launcher contre composants réels | `dotnet test launcher\Launcher.Tests.EndToEnd\Launcher.Tests.EndToEnd.csproj` | `LIVEX_SYNE_PUBLISHED_ROOT` vers un SYNE publié; pour J3, `LIVEX_ECHOS_ROOT` installé avec son `.venv` | Les cas sans prérequis sont ignorés; avec prérequis, les tests de campagne technique réelle passent. Ces tests de logiciel ne constituent pas une campagne scientifique. |
| Mesurer capacité end-to-end à 100 et 500 agents | Utiliser le harnais PRISM-106 et les profils de validation; exécuter warm-up puis au moins trois répétitions par taille/profil, sans lancer plusieurs suites en concurrence | Build/version/configuration figés; même poste; 100 et 500 agents; horizons techniques 10 000 et 50 000 ticks; persistance activée puis désactivée | Rapporter médiane, p95, variance, allocations/GC, coûts SYNE/PRISM/transport/persistance, versions, seed et empreintes; aucun seuil fixe de ticks/s n’est un critère d’acceptation. |
| Mesurer la cadence réelle du Viewer | Démarrer le profil viewer, mesurer sur une fenêtre assez longue les ticks achevés par temps réel avec rendu connecté; comparer au mode headless | Profil calendrier documentant 480 ticks/jour; même machine et build | Cible idéale : 8 ticks/minute (une journée simulée par heure); publier la cadence soutenue, le coût de rendu et l’écart; la cadence de rendu ne doit pas modifier l’empreinte de simulation. |
| Vérifier le parcours viewer manuel après correction des commandes et du rafraîchissement | Lancer le bundle externe, Démarrer, attendre la readiness, Play, faire défiler journal et cartes pendant au moins cinq minutes, Pause, reprendre, Stop, Quitter; relever les codes de sortie et la liste des dumps | Bundle publié avec manifestes complets; aucun autre run concurrent | Play/Pause/reprise/Stop effectifs; aucune exception de layout ni nouveau dump; arrêt code 0 sans processus orphelin; preuves consignées (journal de session, dumps, codes). |
| Vérifier la distribution | Installer sur une machine Windows propre; refaire la recette de démarrage/arrêt/reprise sur Linux supporté | Paquets release et manifestes complets | Installation, mise à jour, désinstallation et lancement vérifiés; versions et journaux archivés. |

Les étapes de performance et de cadence sont des **mesures techniques**, pas des expériences d’émergence. Les campagnes E1–E7, leurs seeds scientifiques et toute interprétation sont exclusivement réservées à la phase 2.
