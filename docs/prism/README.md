# PRISM — Perceptual Rendering & Interactive Simulation Module (V2)

> **Fait foi ailleurs.** Cette page décrit ; elle ne fixe pas les valeurs. [compteurs de tests](../governance/CHIFFRES-CANONIQUES.md) · [version du contrat SYNE↔PRISM](./CONTRAT-VERSIONS.md) · [statut des portes](../governance/PORTES-G0-G8.md) · [empreintes et leur historique](./DETERMINISM.md).

**Composant** : PRISM
**Statut** : [IMPLÉMENTATION EN COURS — P0–P9 CLÔTRÉES, P10 EN COURS, P11 (VIEWER) LIVRÉE ; PORTES : G0 À RECONDUIRE, G2 À G5 FRANCHIES, G1 OUVERTE NON BLOQUANTE, G6 BLOQUANTE, G7 ET G8 NON EXÉCUTABLES ; P12/P13 REPORTÉES ; registre : [`../governance/PORTES-G0-G8.md`](../governance/PORTES-G0-G8.md)]
**Version cible** : PRISM `2.0.0` — consomme et produit le contrat SYNE↔PRISM `1.0.0` (voir [`API_CONTRACTS.md`](API_CONTRACTS.md))
**Implémentation visée** : .NET (C#), noyau headless `Prism.Core` + hôte `Prism.Host` + visualiseur `Prism.Viewer` (Silk.NET / OpenGL)
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`VISION.md`](VISION.md), [`ARCHITECTURE.md`](ARCHITECTURE.md), [`RESPONSIBILITIES.md`](RESPONSIBILITIES.md)
**Source Monographie** : —

---

> **Lecture obligatoire avant tout.** Ce dossier décrit PRISM **V2**, une refonte de scope. Il remplace la documentation de PRISM V1 (projet Unreal + plugin PRISM-LDK, livré en `1.0.0`), **retiré du projet le 12 décembre 2026** : le projet Unreal, son plugin et leurs paquets ne sont plus maintenus et ne sont plus distribués. Les textes V1 encore présents dans le dépôt (ADR, rapports datés, monographie) sont des références historiques. La simulation V2 est en cours d'implémentation ; consulter la roadmap et le backlog pour l'état réel des phases et les validations différées.

**État d'avancement :** les phases P0–P9 sont clôturées (P9 le 15 novembre 2026), P10 est amorcé et **P11 (viewer) est livrée le 15 novembre 2026** (PRISM-110 à PRISM-118) : noyau du monde (P2–P6), hôte headless, contrat et persistance (P7), structures et chantiers (P8), adaptateurs SYNE/ECHOS (P9–P10) et viewer complet (P11), pilotable depuis le Launcher (Play/Pause/Stop/Quit relayés à l'hôte, aucun tick avant Play). La matrice contractuelle PRISM-078 couvre les 21 kinds sur les trois liaisons ; les bots, le cycle jour/nuit, l'atlas procédural, les entités live, les sept calques, les modes client/embarqué/rejeu et les interventions journalisées sont en place. **Tests : voir [`../governance/CHIFFRES-CANONIQUES.md`](../governance/CHIFFRES-CANONIQUES.md) § 3.** **G2** ([`G2-REPORT.md`](G2-REPORT.md), empreintes de monde `WorldGenVersion 2` épinglées et rapport daté), G3, G4 (5 chaînes jouées par les bots, audit de conservation vert, [`G4-R1-REPORT.md`](G4-R1-REPORT.md)) et G5 ([`G5-R3-REPORT.md`](G5-R3-REPORT.md)) sont franchies ; **G0 est à reconduire** (rapport de porte disparu, voir [`../governance/PORTES-G0-G8.md`](../governance/PORTES-G0-G8.md)) ; G1 reste ouverte mais **non bloquante**, G6 attend ECHOS/Launcher/Installateur, et P12–P13 (calibrage, rapport, livraison) sont **reportées après l'implémentation complète**. Le suivi détaillé est dans [`ROADMAP.md`](ROADMAP.md), [`ISSUES.md`](ISSUES.md) et le plan d'implémentation [`../governance/IMPLEMENTATION-PLAN-2026-11-15.md`](../governance/IMPLEMENTATION-PLAN-2026-11-15.md).

## Rôle en une phrase

PRISM V2 est **l'autorité du monde** : un monde voxel borné, déterministe, piloté par des données, qui porte la matière, l'espace, le temps physique, la navigation et les structures. SYNE ne conserve que la **cognition des agents** ; ECHOS observe les deux.

## Ce qui change par rapport à V1

| Sujet | PRISM V1 (Unreal, `1.0.0`) | PRISM V2 (voxel, `2.0.0`) |
| :-- | :-- | :-- |
| Rôle | Rendu d'une représentation logique ; jamais co-auteur | Autorité de l'état du monde, de l'espace et de la matière |
| Sens du flux | SYNE → PRISM (lecture) + commandes HTTP de contrôle | SYNE ↔ PRISM bidirectionnel : commandes, observations, événements |
| Technologie | Unreal Engine 5.8, C++ mince + Blueprint | .NET, noyau sans dépendance graphique ; rendu Silk.NET OpenGL optionnel |
| Exécution | Nécessite le moteur de rendu | **Headless par défaut** ; le visualiseur est un client de lecture |
| Monde | Grille logique 2D + obstacles disques (dans SYNE) | Monde de colonnes 2.5D 256 × 256, régions horizontales 16², altitude et couches décrites par des données |
| Ressources | Réserves globales (`Food`, `Water`, `Wood`, `Mineral`) | Objets physiques, inventaires, conteneurs, chaînes de production |
| Échelle SYNE↔moteur | `k`, TPS, cellules World Partition (ADR-003) | Supprimée : 1 bloc = 1 m, aucune conversion |

## En une page

**Quoi.** PRISM V2 est le composant de LIVEX qui porte le **monde** : un monde borné
2.5D décrit par des **données** (matériaux, objets, recettes, gabarits). Les agents
(SYNE) émettent des intentions ; PRISM les exécute sur plusieurs ticks et renvoie
observations et événements.

**Pourquoi.** Enrichir ce que les agents peuvent faire (extraction, outils,
agriculture, stockage, construction), créer des raisons structurelles de coopérer,
alléger SYNE du monde, et donner à LIVEX une identité visuelle.

**Comment.** .NET : noyau headless sans dépendance graphique, hôte avec contrôle HTTP
et pas de verrouillage par tick, visualiseur Silk.NET OpenGL facultatif. Arithmétique
entière et hasard à compteur pour un déterminisme bit-à-bit.

**Ce qui est incertain.** Le budget réel du modèle 2.5D (porte G1) et l'émergence de
la coopération (porte G7, résultat négatif possible et publiable).

Pour l'état daté (phases, portes, compteurs), voir le
[statut transversal](../governance/LIVEX-CURRENT-STATUS.md) et [`ROADMAP.md`](ROADMAP.md).

## Documents

| Document | Rôle |
| :-- | :-- |
| [`VISION.md`](VISION.md) | Objectifs, principes, périmètre et hors-périmètre |
| *Synthèse d'une page* | Voir § [En une page](#en-une-page) ci-dessus |
| [`ARCHITECTURE.md`](ARCHITECTURE.md) | Projets .NET, couches, threads, flux, dépendances |
| [`RESPONSIBILITIES.md`](RESPONSIBILITIES.md) | Répartition SYNE / PRISM / ECHOS / Launcher et plan d'extraction du monde de SYNE |
| [`DATA_MODEL.md`](DATA_MODEL.md) | Grille, chunks, blocs, objets, inventaires, agents physiques, structures |
| [`WORLD_GENERATION.md`](WORLD_GENERATION.md) | Génération par seed : bruit entier, couches, zones, filons |
| [`SIMULATION_LOOP.md`](SIMULATION_LOOP.md) | Tick, ordre d'exécution, mises à jour programmées/aléatoires, conflits, calendrier |
| [`CONTENT_SPEC.md`](CONTENT_SPEC.md) | Format des fichiers de données, contenu minimal, paramètres de calibrage |
| [`SYSTEMS_SPEC.md`](SYSTEMS_SPEC.md) | Chaînes de production, structures, chantiers, propriété, coopération |
| [`AGENT_INTERFACE.md`](AGENT_INTERFACE.md) | Impact sur les agents BDI : croyances, planification, macro-actions, savoir des recettes |
| [`API_CONTRACTS.md`](API_CONTRACTS.md) | Contrat d'interface SYNE↔PRISM et flux de lecture — **version en vigueur** |
| [`API_CONTRACTS-2.0.0.md`](API_CONTRACTS-2.0.0.md) | Proposition de contrat `2.0.0` — **non en vigueur** ; la version gelée reste la référence |
| [`DETERMINISM.md`](DETERMINISM.md) | Arithmétique entière, flux de hasard, empreintes, vérifications |
| [`PERSISTENCE.md`](PERSISTENCE.md) | Points de reprise, format des chunks, reprise bit-à-bit |
| [`CONFIGURATION.md`](CONFIGURATION.md) | Clés de configuration et profils |
| [`PERFORMANCE.md`](PERFORMANCE.md) | Budgets, cibles, benchmarks à écrire en premier |
| [`RENDERING_SPEC.md`](RENDERING_SPEC.md) | Visualiseur Silk.NET, identité visuelle, interaction |
| [`ASSETS.md`](ASSETS.md) | Éléments graphiques à produire : atlas, palettes, gabarits voxel, police, captures — noms, emplacements, formats, intégration |
| [`TESTING.md`](TESTING.md) | Plan de test et de calibrage, ablations, critères de viabilité |
| [`PACKAGING.md`](PACKAGING.md) | Publication, manifestes Launcher, installateur |
| [`ROADMAP.md`](ROADMAP.md) | Feuille de route de bout en bout (phases, portes de décision, risques) |
| [`ISSUES.md`](ISSUES.md) | Backlog complet prêt pour GitHub/Kanban |
| [`CHANGELOG.md`](CHANGELOG.md) | Historique de cette documentation |
| [`adr/`](adr/README.md) | Décisions d'architecture (ADR-004 à ADR-010 pour la V2) |

## Où lire quoi

- **Comprendre le pourquoi** : `VISION.md`, § « En une page » ci-dessus, `adr/ADR-004`.
- **Implémenter le noyau** : `DATA_MODEL.md`, `SIMULATION_LOOP.md`, `DETERMINISM.md`, `CONTENT_SPEC.md`.
- **Implémenter le côté agent (SYNE)** : `API_CONTRACTS.md`, `AGENT_INTERFACE.md`, `RESPONSIBILITIES.md` §4.
- **Planifier** : `ROADMAP.md`, `ISSUES.md`, `PERFORMANCE.md`.

## Carte des preuves

Chaque affirmation de ce dossier renvoie à une preuve exécutable ou à un relevé. Cette table dit où elle vit ; le registre des portes dit ce qu'elles décident.

| Preuve | Fichier | Ce qu'elle établit |
| :-- | :-- | :-- |
| Portes G0 à G8 | [`../governance/PORTES-G0-G8.md`](../governance/PORTES-G0-G8.md) | critère, preuve et statut de chaque porte |
| G2 — génération | [`G2-REPORT.md`](G2-REPORT.md) | empreintes de monde épinglées |
| G3 — contrat | [`G3-CONTRACT-REPORT.md`](G3-CONTRACT-REPORT.md) | contrat gelé et rejeu couplé |
| G4 — chaînes de production | [`G4-R1-REPORT.md`](G4-R1-REPORT.md) | chaînes jouées par les bots, audit de conservation |
| G5 — extraction du monde | [`G5-R3-PROCEDURE.md`](G5-R3-PROCEDURE.md), [`G5-R3-REPORT.md`](G5-R3-REPORT.md) | procédure et résultat de la mesure |
| G1 et navigation | [`L6-REPORT.md`](L6-REPORT.md) | mesure du levier de navigation, décision de retrait |
| Budgets et profils | [`PERFORMANCE.md`](PERFORMANCE.md), [`PERF-P9-PROFILE.md`](PERF-P9-PROFILE.md) | périmètres, budgets, profil de mesure |
| Benchmarks ciblés | [`benchmarks/`](benchmarks/) | protocoles B1 à B6 et relevés couplés |
| Lancer sans le Launcher | [`MANUAL_RUN.md`](MANUAL_RUN.md) | recette de démarrage manuel |

Les valeurs de ces preuves ne sont pas recopiées ici. Elles se lisent dans les fichiers, avec leur périmètre et leur provenance.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 15 novembre 2026 | Statut, compteurs de tests, portes (G5 franchie, G1 non bloquante, G2 quasi couverte, G6 ouverte), identifiants ECHOS V2 (`ECHOS-120…123` / `ECHOS-130`) et lien vers le plan d'implémentation alignés sur l'arbre de travail | Checkup du 15 novembre 2026 et exécution des suites |
| 3 novembre 2026 | Statut et état d'avancement alignés sur les socles P0–P11 | Audit de cohérence avec le code |
| 2 novembre 2026 | Début d'implémentation P0/G0 et ajout du suivi | PRISM V2 |
| 1er novembre 2026 | Création | Refonte de scope V2 (monde voxel autoritaire) |
