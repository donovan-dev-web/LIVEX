# ROADMAP.md

**Composant** : LIVEX (Launcher)
**Statut** : [ROADMAP ACTIF — L0–L4 LIVRÉS, L5 LIVRÉ NON FRANCHI, L6/L7 OUVERTS]
**Dernière mise à jour** : 18 décembre 2026
**Dépend de** : `../governance/ROADMAP.md` (racine), `VISION.md`, `adr`
**Source Monographie** : —

---

## 1. Principes

- Road map **en ordre, sans dates**, conformément à la méthode de la racine : les
  jalons s'enchaînent par dépendance technique, et le calendrier dépend des
  validations intermédiaires.
- **Une porte, pas une date.** Chaque jalon est franchi lorsqu'une condition est
  vérifiable, jamais parce qu'une date est atteinte.
- **Le format d'abord.** Le paquet `.livexp` est validé avant toute introduction de
  la concurrence, conformément à `adr/ADR-005-execution-sequentielle-mono-espace.md`.
- Le mode Immersion est porté par `prism-host` V2. PRISM V2
  dispose d'une lane séparée (LAUNCHER-200/201/202) : host et viewer sont
  découvrables par manifeste et la session V2 est opérationnelle (modes
  Hôte/Viewer, run gaté jusqu'au Play, contrôles relayés à l'hôte). Le cycle de
  paquet `.livexp` et l'archivage du flux sont intégrés par les lots 3 et 7.
- **Refonte d'interface (18 décembre 2026)** : la cible d'interface est
  `USER_INTERFACE.md` (une seule action « Nouveau run », Bibliothèque, fiche Run,
  tiroir Panneau Système, fenêtre « Plan de run », barre de pile). Les décisions
  et les lots 0 à 9 sont dans `DECISIONS-INTERFACE-2026-12-18.md`. Les lots 0 à 9
  sont livrés (§6.10). Les mentions des quatre modes et des neuf écrans ci-dessous
  décrivent les jalons antérieurs et sont remplacées par cette cible.

## 2. Position dans la feuille de route du projet

Le Launcher est un composant transversal. Il s'insère après la consolidation des
contrats de SYNE et d'ECHOS, dont il dépend pour piloter, et il accompagne PRISM.

| Phase racine | Rapport au Launcher |
| :-- | :-- |
| **0 — Socle & gouvernance** | Utilise les conventions de versionnage et de publication |
| **1 — Cadrage général** | Consomme `../ARCHITECTURE.md` et `../COMMUNICATION.md` de la racine |
| **2 — Moteur (SYNE)** | Dépend du contrat d'observabilité pour piloter le moteur |
| **3 — Observation (ECHOS)** | Dépend du contrat de restitution pour collecter les artefacts |
| **4 — PRISM V2** | Intégration du host V2 suivie par LAUNCHER-200/201/202 |
| **5 — Consolidation** | Le Launcher devient le point d'entrée unique de LIVEX |

## 3. Les jalons

> **Relevé d’acceptation réelle (17–18/10/2026).** L’intégration Launcher a été vérifiée avec SYNE publié et ECHOS réel : les suites du 17/10 rapportent `Integration` 20/20 et `EndToEnd` 33/33 sur SYNE publié, avec un paquet `.livexp` scellé puis relu. Le relevé d’intégration du 18/10 couvre aussi la chaîne SYNE→ECHOS→Launcher et la correction des données absentes (utilité nullable, réserves sans position inventée, groupes natifs distingués des communautés ECHOS). Ces résultats répondent au critère de composants réels pour les parcours testés, mais ne ferment pas toutes les portes L4–L7 ni la livraison multi-plateforme. Sans `LIVEX_SYNE_PUBLISHED_ROOT`, quatre tests gatés peuvent être comptés à tort comme échecs par le runner : cette limite d’environnement demeure à corriger. Détail dans le [rapport d’acceptation pérenne](../governance/realignment/LAUNCHER-ACCEPTANCE-2026-10.md); la matrice et le plan Launcher V1 restent la référence du backlog.

> **État de réalisation observé :** les sections ci-dessous décrivent la cible
> et les portes de conception ; elles ne signifient pas que le jalon est livré.
> Au 8 octobre 2026 : L1 et L2 sont présents dans le code ; L3 est testé contre
> des composants simulés **et** contre SYNE publié (J2A accepté) ; L4 a ses
> parcours principaux (variantes UI/headless et validation complètes restent
> ouvertes, J4) ; **L5 est livré côté Launcher mais n'est PAS franchi** —
> arbitrage explicite du 08/10/2026 : la condition du §6.6 impose le scénario
> vert **contre un ECHOS réel**, et l'implémentation actuelle a été prouvée
> contre le banc de stubs (`CHANGELOG.md`, L5 → L7) — conformément à la règle
> « stub ≠ acceptation » de `../../launcher/ROADMAP-V1.md` §1 ; la preuve réelle
> relève du parcours J3 (étape 4) ; L6 dispose de
> `--check` complet mais pas encore des installateurs multiplateformes (étape
> 8) ; L7 reste verrouillé faute de PRISM conforme. La matrice factuelle
> et le plan d'exécution à jour sont dans
> [`../../launcher/V1-CAPABILITY-MATRIX.md`](../../launcher/V1-CAPABILITY-MATRIX.md)
> et [`../../launcher/ROADMAP-V1.md`](../../launcher/ROADMAP-V1.md).

| # | Jalon | Contenu | Livrables | Condition de franchissement |
| :-- | :-- | :-- | :-- | :-- |
| **L0** | Socle de conception | Vision, architecture, modèle de composants, contrat d'intégration, schémas JSON figés, ADR | `VISION.md`, `ARCHITECTURE.md`, `COMPONENTS.md`, `INTEGRATION_CONTRACT.md`, `adr/ADR-001` à `ADR-006` | Les six ADR sont écrites, cinq acceptées |
| **L1** | Format de paquet | Lecture, écriture, cycle de vie, sécurité, déterminisme | `Launcher.Package`, `PACKAGE_FORMAT.md` | Les dix propriétés de `TESTING.md` §5 sont vérifiées |
| **L2** | Orchestration sans interface | Machine à états, registre, résolution de profil, sondes | `Launcher.Domain`, `Launcher.Infrastructure` | Couverture du domaine ≥ 85 %, analyse statique verte |
| **L3** | Campagnes | Planification, dérivation des graines, politiques d'échec, reprise, scellement | `Launcher.Application`, `EXPERIMENTS.md` | Scénarios de bout en bout « campagne nominale » et « pause et reprise » verts |
| **L4** | Interface d'orchestration | Navigation par modes, vues, états vides, accessibilité | `Launcher.Presentation`, `USER_INTERFACE.md` | Tests d'interface de `TESTING.md` §10 verts, symétrie des modes vérifiée |
| **L5** | Session complète avec ECHOS | Détection, profil, demande d'analyse, **présentation du rapport d'émergence** | `PACKAGING.md`, session de bout en bout | Scénario « session complète » vert contre un ECHOS réel, rapport affiché conforme au fichier produit |
| **L6** | Livraison | Installation, premier démarrage, diagnostic, désinstallation | Installation Windows et Linux | `--check` correct sur les deux plateformes, cible de 72 h tenue |
| **L7** | Déverrouillage du mode Immersion | Intégration de PRISM selon ses exigences publiées | Mode Immersion sélectionnable | `INTEGRATION_CONTRACT.md` §11 satisfaite par `prism-host` V2 |

## 4. Portes de dépendance externe

Les jalons **L0 à L7** sont internes au Launcher. L'échelle s'écrit en L pour ne pas se confondre avec les portes PRISM G0 à G8 (voir [`../../docs/governance/PORTES-G0-G8.md`](../../docs/governance/PORTES-G0-G8.md)). Ces jalons décrivent le travail propre du Launcher.
Les **portes P1 à P5** sont externes : elles dépendent de l'état de SYNE, d'ECHOS ou
de la plateforme, et le Launcher ne peut pas les franchir seul.

| # | Porte | Condition | Bloque |
| :-- | :-- | :-- | :-- |
| **P1** | Protocole tranché, ou contrat minimal jugé suffisant | Décision n°28 arbitrée | Intégration des flux de données, L5 |
| **P2** | SYNE en mode batch | `--seed`, `--ticks`, `--export-dir`, sortie automatique | Les campagnes réelles, L3 |
| **P3** | ECHOS pilotable sans interface graphique | `AnalyzeRun`, `AnalyzeExperiment`, `GenerateReport` | Les rapports, L5 |
| **P4** | ECHOS validé sous Linux | Spike de l'exécutable et de son interface | Le format de paquet Linux, L6 |
| **P5** | Test de déterminisme réussi | Deux exécutions identiques donnent la même empreinte | Toute campagne à valeur scientifique |

**P2 est la porte la plus structurante.** Tant que SYNE ne sait pas tourner seul et
se terminer, le Launcher ne peut piloter qu'une simulation à la fois avec une
présence humaine. Cette capacité est un prérequis à demander, pas une dépendance
logique.

## 5. Spikes

Chaque spike est borné, répond à une question précise, et doit être lancé **avant**
que l'architecture ne dépende de sa réponse.

| # | Question | Décision impactée |
| :-- | :-- | :-- |
| **S1** | Avalonia : rendu, packaging et fenêtre sous Linux, Wayland et X11 | Faisabilité de l'interface sous Linux |
| **S2** | Arrêt propre d'un processus sans console sous Windows : HTTP ou signaux | `INTEGRATION_CONTRACT.md` §5 |
| **S3** | Job Object sous Windows, groupe de processus sous Linux : aucun orphelin après arrêt brutal du Launcher | Robustesse du confinement |
| **S4** | Surcoût de l'instrumentation sur la boucle de tick | `OBSERVABILITY.md` §9 |
| **S5** | Déterminisme : deux runs identiques donnent-ils la même empreinte, et quel écart entre Windows et Linux | Niveau de reproductibilité, P5 |
| **S6** | ECHOS, exécutable et API, sous Linux (plus d'interface — ADR-007) | P4, format de paquet |
| **S7** | YARP relaie-t-il le flux d'instantanés au débit réel de SYNE | Gateway, hors V0.1 |
| **S8** | **Remplacé** : consoles de logs et fenêtre d'analyse natives, ouvertes depuis le Launcher | `USER_INTERFACE.md` §10, ADR-007 |

S1, S3 et S5 doivent être lancés en premier : ce sont celles qui peuvent remettre en
cause l'architecture.

## 6. Contenu par jalon

### 6.1 L0 — Socle de conception

- Finalité, principes, non-objectifs, égalité des modes.
- Frontière contrôle et données, découpage en assembly, modèle de concurrence.
- Modèle de composant, manifeste, machine à états, profils.
- Exigences d'intégration imposées à tout composant piloté.
- Six décisions d'architecture consignées.

**Livrable notable** : la documentation qui gouverne le Launcher, dont l'essentiel
n'est pas encore implémenté. L0 est un jalon documentaire, et il est le premier
parce que les décisions de conception conditionnent le format.

### 6.2 L1 — Format de paquet

- Écriture en incrément, index central, ordre d'écriture normatif.
- Manifeste comme point de commit, reprise par `runs/index.json`.
- Scellement, refus d'écriture, normalisation pour le déterminisme.
- Contre-mesures de sécurité : chemins, ratio, exécutables, symlinks, concurrence.

**Portée testable sans composant** : l'ensemble du jalon est vérifiable sans
démarrer SYNE, ECHOS ni PRISM.

### 6.3 L2 — Orchestration sans interface

- Machine à états des composants, registre, transitions normatives.
- Lecture de manifeste, détection, résolution de profil, validation de capacités.
- Sondes de santé, compte-rendus, agrégation.
- Résolution des ports, registre réseau, refus hors boucle locale.

### 6.4 L3 — Campagnes

- Définition de campagne, dérivation des graines, politiques d'échec.
- Exécution séquentielle, progression, estimation.
- Reprise après incident, annulation, scellement.
- Collecte des artefacts par production, périmètre d'écriture disjoint.

### 6.5 L4 — Interface d'orchestration

- **Remplacé le 18 décembre 2026** : la cible n'est plus un sélecteur de quatre modes ni neuf écrans. Voir `USER_INTERFACE.md` et `DECISIONS-INTERFACE-2026-12-18.md` : une seule action « Nouveau run », un plan de run avec déroulement borné ou continu, une Bibliothèque, une fiche Run, un tiroir Panneau Système, une barre de pile.
- Cycle de vie des composants depuis le Panneau Système (pile, packs, installation, chemins).
- Rapport Markdown fidèle à ECHOS et documentation embarquée dans le même lecteur.
- Suivi d'état, causes, ressources locales et progression de run.

Le socle Avalonia et les parcours principaux sont implémentés. L'écran Logs
permet d'ouvrir un paquet, de consulter/exporter les journaux stdout/stderr de
ses runs ainsi que le journal de session. La configuration permet d'ajouter des
installations valides et de choisir l'installation/version active. L4 n'est
pas considéré terminé tant que les variantes UI/headless déclarées, les
parcours d'accessibilité, les états vides/erreur et le rendu visuel n'ont pas
été acceptés. Le mode Console est un profil de lancement, pas une preuve que les
composants réels fonctionnent sans interface.

### 6.6 L5 — Session complète

- Détection des composants réels, profil « Expérience », collecte des artefacts.
- Demande d'analyse à ECHOS, puis **affichage du rapport d'émergence** dans le
  Launcher, avec vérification de fidélité au fichier produit.
- Vérification que la campagne se déroule entièrement **sans** ouvrir l'interface
  web d'ECHOS.
- Vérification qu'un mode défaillant ne dégrade pas l'autre.

### 6.7 L6 — Livraison

- Arborescence d'installation, répertoire de données séparé.
- Parcours de premier démarrage, commande `--check`.
- Validation des cibles de performance, campagne de stabilité de 72 h.

### 6.8 L7 — Déverrouillage du mode Immersion

- Lecture du manifeste de PRISM, validation de ses exigences publiées.
- Cycle de vie de PRISM piloté comme tout autre composant.
- Retrait du verrou, la conception et l'interface étant déjà en place.

**État au 12 décembre 2026.** Le mode Immersion est porté par `prism-host` V2,
qui déclare les exigences de `INTEGRATION_CONTRACT.md` §11.1 à son manifeste
(§11.2) ; le jalon L7 se juge donc sur ce manifeste.

### 6.9 Session PRISM V2 (host + viewer) — état et travaux restants

**État au 5 décembre 2026.** Le parcours manuel Launcher → `prism-host` → SYNE → `Prism.Viewer`
a été exécuté depuis un bundle externe (`D:\LIVEX-e2e`, Launcher dans `core/launcher`,
composants dans `components/`) : les cinq composants sont détectés et valides, le viewer
signale la pile prête, Play démarre le run couplé et les ticks PRISM avancent. Le parcours
complet (défilement prolongé, pause/reprise, checkpoint) reste à rejouer sur ce build
(REV-21). Deux défauts de séance ont été corrigés : les boutons Play/Pause/Stop/Quitter étaient tous désactivés
(`CommandParameter` absent) et le rafraîchissement intégral des listes toutes les 800 ms
faisait crasher Avalonia en page défilée (ancre de `ScrollContentPresenter` retirée pendant
un arrange). Le détail et les preuves sont dans le `CHANGELOG.md` et le
[backlog de revue](../reviews/BACKLOG-REVUE-LIVEX.md).

**Reste à faire — rien ci-dessous n'est déclaré réalisé :**

1. Rejouer le parcours manuel complet (Démarrer → Play → défiler le journal et les cartes
   pendant au moins cinq minutes → Pause → reprise → Stop → Quitter) et confirmer l'absence
   de nouveau dump et de fermeture intempestive.
2. Vérifier l'arrêt propre de bout en bout : codes de sortie viewer/SYNE/host à 0, aucun
   processus orphelin, ports libérés, puis relance immédiate possible.
3. Rejouer une sauvegarde manuelle puis une reprise après arrêt complet, et comparer au run
   continu (porte R6, ticket REV-12).
4. Nettoyer le manifeste viewer : `endpoints.readStream` déclare encore un fournisseur avec
   `--connect`, ce qui produit `--connect <port>` avant l'URL réelle ; la dernière valeur
   gagne, mais le contrat reste ambigu (REV-22).
5. Mesurer la cadence réellement soutenue et séparer cadence de rendu et cadence des ticks
   (REV-13, porte R7) ; aucune mesure n'a été exécutée.
6. Rejouer les suites Launcher et le parcours réel après chaque republication du bundle ;
   les tests ciblés du 5 décembre ne valent que pour le build publié ce jour-là.

### 6.10 Refonte de l'interface (18 décembre 2026)

La refonte validée par Donovan le 18/12/2026 est découpée en lots 0 à 9, décrits dans
`DECISIONS-INTERFACE-2026-12-18.md` §3 : spécification datée (lot 0), contrat de
configuration moteur, reprise sûre (REV-12), archivage d'un run continu, modèle de plan,
fenêtre « Plan de run », coquille Bibliothèque / fiche Run / Panneau Système, exécution des
deux déroulements, résultats et analyse, finition et recette. **Les lots 0 à 9 sont livrés au
18 décembre 2026** : build Release 0/0, 209 tests unitaires Launcher verts, E2E gatés
`PlanLaunchRealEndToEndTests` 2/2. La recette visuelle et d'accessibilité en fenêtre réelle
reste à faire par Donovan ; la liste est dans `USER_INTERFACE.md` §13.

## 7. Définition de terminé pour V1

- [ ] Les vues et les deux déroulements de `USER_INTERFACE.md` (18 décembre 2026) sont documentés et testés selon leur contrat ; la ligne « quatre modes » est remplacée par la refonte.
- [x] Les journaux globaux, de session et de processus par run sont consultables et exportables depuis l'interface.
- [x] La configuration permet d'ajouter des installations valides et de choisir explicitement l'installation/version active d'un composant.
- [ ] La configuration permet de choisir les variantes UI/headless lorsque les composants les déclarent dans leurs manifestes.
- [ ] Le contrat d'intégration est respecté par les trois composants, checklist de `INTEGRATION_CONTRACT.md` §14.
- [ ] L'intégration continue est verte sous Windows et Linux.
- [ ] Aucun processus orphelin après arrêt brutal du Launcher.
- [ ] Une campagne interrompue reprend sans refaire les runs déjà terminés.
- [ ] L'état global est cohérent avec les règles d'agrégation, et sa cause est affichée.
- [ ] Les commandes de contrôle sont refusées sans jeton.
- [ ] Le test de déterminisme est réussi et les empreintes sont enregistrées.
- [ ] Monitoring activé et désactivé donnent des résultats identiques.
- [ ] Les schémas JSON sont validés au chargement, et un schéma inconnu est refusé.
- [ ] La visualisation du rapport d'émergence affiche le contenu produit par ECHOS.
- [ ] Les fenêtres d'observation (consoles, analyse) peuvent rester fermées pendant une campagne complète.

## 8. Hors V0.1

Ces éléments sont conçus et annoncés, et volontairement absents de la V0.1.

| Élément | Décision de référence | Condition de levée |
| :-- | :-- | :-- |
| **Exécution parallèle** | `ADR-005` | Besoin réel documenté |
| **Multi-espace** | `ADR-005` | Besoin réel documenté |
| **Accès à un poste distant** | `NETWORK.md` §3 (topologie T3) | Décision de sécurité |
| **Passerelle multi-composants** | `NETWORK.md` §4.3 | Décision de sécurité |
| **Chiffrement des paquets** | `PACKAGE_FORMAT.md` §11 | Besoin de confidentialité |
| **Signature des paquets** | `PACKAGE_FORMAT.md` §11 | Autorité de signature définie |
| **Installation par composant** | `PACKAGING.md` §12 | Modèle de sécurité |
| **macOS** | `ARCHITECTURE.md` §7 | Besoin fonctionnel |
| ~~**Thème sombre**~~ | `USER_INTERFACE.md` §8 | **Retiré le 18/12/2026** : la charte sombre or/graphite est conservée (décision 11). |
| **Seconde langue** | `USER_INTERFACE.md` §11 | Besoin d'utilisateur |

## 9. Dépendances externes

Le Launcher dépend de contrats, pas de livraisons. Il avance dès lors que les
contrats sont figés.

| Dépendance | Contrat mobilisé | Effet sur le Launcher |
| :-- | :-- | :-- |
| SYNE | Cycle `Prepare` → `Ready` → `Start`, observabilité WebSocket, contrôle HTTP | Sans ce contrat, aucun profil n'est satisfiable |
| ECHOS | Restitution d'artefacts par run et par campagne | Sans ce contrat, aucune collecte d'analyse |
| PRISM | Consommation des contrats du moteur, état de session, commandes de vol | Conditionne L7 uniquement |
| Projet | `../../VERSIONING.md`, `../COMMUNICATION.md` | Versionnage, transports, conventions |

Un changement de contrat côté composant est un **changement de version** du contrat,
et impose une adaptation du Launcher, non une adaptation rétroactive du composant.

## 10. Références

- `VISION.md` — finalité et non-objectifs
- `TESTING.md` — conditions de franchissement vérifiables
- `PACKAGE_FORMAT.md` — jalon L1
- `EXPERIMENTS.md` — jalon L3
- `adr` — décisions de conception

---

## Points restés ouverts dans ce document

- **Position exacte dans la phase racine.** Le Launcher est transversal et n'a pas
  sa propre phase racine. Il faut décider s'il mérite une phase dédiée dans
  `../governance/ROADMAP.md` ou s'il reste rattaché à la consolidation.
- **Granularité de L4.** L'interface d'orchestration est un jalon unique. Il faut
  vérifier qu'il n'est pas trop large pour servir de porte de franchissement.
- **Critère de L6.** La campagne de stabilité de 72 heures suppose un poste
  instrumenté, dont la disponibilité n'est pas acquise. Voir `TESTING.md` §11.
- **Antériorité de L5.** L5 dépend d'un ECHOS réel. Si ECHOS n'est pas disponible,
  L5 ne peut pas être franchi, et L6 s'en trouve bloqué. Il faut décider si L6 doit
  pouvoir être franchi avec un banc de composants simulés.
- **Jalon de la politique de redémarrage.** La décision est en attente
  (`OBSERVABILITY.md` §8). Elle doit être prise avant L3, où la gestion des incidents
  devient visible.
