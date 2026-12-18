# USER_INTERFACE.md — Interface du Launcher : fonction, écrans et repères visuels

**Composant** : LIVEX (Launcher)
**Statut** : [ACTIF — implémenté (lots 0 à 9 livrés)]
**Version cible** : 0.1.0
**Dernière mise à jour** : 18 décembre 2026
**Dépend de** : `VISION.md`, `COMPONENTS.md`, `ARCHITECTURE.md`, `OBSERVABILITY.md`, `EXPERIMENTS.md`, `PACKAGE_FORMAT.md`
**Décisions** : [`DECISIONS-INTERFACE-2026-12-18.md`](DECISIONS-INTERFACE-2026-12-18.md) — validées par Donovan le 18/12/2026.
**Audit d'origine** : [`../reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md`](../reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md).

Ce document décrit l'interface du Launcher. Il remplace la description des neuf écrans et des quatre modes de lancement. Le §12 dit ce qui est livré et le §13 liste les points de recette manuelle restants.

---

## 1. Objet et règles

Le Launcher est le point d'entrée unique de LIVEX. Il orchestre, archive et restitue les travaux conduits avec SYNE, ECHOS et PRISM. Il ne calcule ni résultat scientifique, ni rendu, ni comportement d'agent.

### 1.1 Ce que l'interface doit faire

| Elle doit | Elle ne doit pas |
| :-- | :-- |
| Montrer ce qui tourne, ce qui manque, ce qui est cassé, avec la cause | Calculer des résultats scientifiques |
| Permettre de régler un run sans écrire de JSON | Remplacer l'interface d'ECHOS, qui n'existe plus |
| Lancer un run, le suivre, l'arrêter proprement | Analyser un run ou produire un rapport |
| Retrouver un résultat, un rapport, un checkpoint | Servir d'explorateur de fichiers |
| Rendre chaque run reproductible et observable | Recomposer la pile à chaque session |

### 1.2 Règles du projet qui s'imposent à l'interface

- **Déterminisme bit à bit et reproductibilité** : même graine, même pack (`contentHash`), même configuration résolue donnent le même résultat. La configuration résolue et les graines sont archivées avec le run.
- **Tout est observable et analysable** : chaque run laisse une trace lisible et analysable. ECHOS fait autorité sur l'analyse (`adr/ADR-003-analyse-propriete-de-echos.md`).
- **Les agents sont des agents SYNE dans un monde PRISM** : le monde physique appartient à PRISM, la cognition à SYNE. Le couplage est le mode normal ; un run sans PRISM reste un mode de compatibilité signalé.
- **Composants remplaçables** : chaque composant est détecté par son manifeste ; l'état réel est affiché.
- **Le Launcher ne calcule rien** : il demande, présente et archive.

### 1.3 Ce qui n'est pas une règle

Le découpage en neuf écrans, les quatre modes de lancement (Console, Standard, Développement, Personnaliser), les profils, la colonne d'état permanente, le hero sur chaque écran et la séparation « Hôte / Viewer » présentée comme deux modes sont des héritages d'interface. Ils disparaissent. Les décisions correspondantes sont dans `DECISIONS-INTERFACE-2026-12-18.md`.

---

## 2. Structure générale

L'interface tourne autour d'un seul objet : **le run**. Un run porte un plan (les réglages), un déroulement, des traces, un résultat et, pour un run continu, des checkpoints.

Trois zones fixes et deux fenêtres :

```text
┌ LIVEX  Launcher        [ + Nouveau run ]          ● Pile prête ▾   ─ □ × ┐
│                                                                          │
│  VUE PRINCIPALE : Bibliothèque  ou  fiche Run                            │
│                                                                          │
│                                                                          │
├──────────────────────────────────────────────────────────────────────────┤
│ Barre de pile :  SYNE ●   PRISM ●   ECHOS ●   Viewer ●   [ Système ▴ ]  │
└──────────────────────────────────────────────────────────────────────────┘
   Tiroir Panneau Système (s'ouvre depuis la barre de pile, sans quitter la vue)
   Fenêtre « Plan de run » (s'ouvre par « Nouveau run »)
   Fenêtre externe du viewer PRISM (rendu du monde)
```

| Élément | Rôle |
| :-- | :-- |
| **Barre supérieure** | Marque, bouton unique **Nouveau run**, état global de la pile avec cause, commandes de fenêtre. |
| **Bibliothèque** | Vue d'ouverture. Tous les runs, dans tous les états. |
| **Fiche Run** | Détail d'un run : suivi, commandes, résultat, rapport, configuration, checkpoints, journaux. |
| **Barre de pile** | Toujours visible en bas : quatre pastilles (SYNE, PRISM, ECHOS, Viewer), chacune avec libellé et couleur. Un clic ouvre le Panneau Système. |
| **Panneau Système** | Tiroir : pile, packs PRISM, installation et chemins, journal de session, documentation. |
| **Plan de run** | Fenêtre de configuration d'un run, avant lancement ou enregistrée comme plan. |
| **Viewer PRISM** | Fenêtre externe existante. Le Launcher ne l'héberge pas. |

Il n'y a plus de barre latérale de navigation, ni de colonne d'état permanente à droite. L'état de la pile reste visible par la barre de pile.

### 2.1 Les deux déroulements

Un run a l'un des deux déroulements suivants. Le déroulement est un réglage du plan, pas un produit distinct.

| Déroulement | Nature | Sortie | Commandes de suivi |
| :-- | :-- | :-- | :-- |
| **Borné · headless** | N runs × T ticks, sans viewer, sans intervention | Un paquet `.livexp` scellé, un rapport d'émergence ECHOS | Annuler |
| **Continu · visible** | Session sans durée fixe, avec le viewer PRISM ouvert | Un paquet `.livexp` scellé à l'arrêt du run, des checkpoints | Play, Pause, Arrêter le run, Arrêter la session, Enregistrer un checkpoint, Reprendre |

Un run borné n'ouvre jamais le viewer. Un run continu exige le viewer. Les deux déroulements partagent les mêmes réglages de population, de monde, de cognition et de ressources.

### 2.2 Action unique « Nouveau run »

Un seul bouton primaire lance la création d'un run : **Nouveau run**, dans la barre supérieure et dans la Bibliothèque. Il ouvre la fenêtre « Plan de run ». Le choix du déroulement se fait dans cette fenêtre.

---

## 3. Fenêtre « Plan de run »

Fenêtre modale d'environ 920 × 720, ouverte par **Nouveau run** ou par **Réutiliser ce plan** depuis une fiche Run. Un plan peut être enregistré sans être lancé, puis rechargé.

```text
┌ Plan de run ───────────────────────────────────────────────────────────────┐
│ Nom : [ Récolte de pierre — graine 42        ]                             │
│ Déroulement :  ( ● Borné · headless )   ( ○ Continu · visible )            │
│                                                                           │
│ [ Rechercher un paramètre… ]                             Essentiel | Tout │
│                                                                           │
│ ▾ Identité et sortie                                                      │
│     Nom · Notes · dossier d'archive (lecture seule)                       │
│ ▸ Population             agents, graine, traits                            │
│ ▸ Déroulement            runs, ticks/run, cadence  (ou cadence maximale,  │
│                          reprise, sauvegarde automatique)                 │
│ ▸ Monde                  pack PRISM (id, version, empreinte), graine du   │
│                          monde, scénario SYNE, paramètres du pack (lecture)│
│ ▸ Cognition et société   modules actifs, désirs et objectifs, besoins,    │
│                          communication, groupes, reproduction, saisons    │
│ ▸ Ressources             eau, nourriture, bois, minerai, gisements,       │
│                          régénération                                      │
│ ▸ Avancé                 chaque clé SYNE réelle, en clair                 │
│                                                                           │
│ ✓ Valide · 50 agents · 1 000 ticks · 10 t/s · pack livex_minimal 0.1.0    │
│   graine 42 · configuration résolue consultable                           │
│                                                                           │
│ [ Annuler ]  [ Enregistrer le plan ]  [ Voir la config résolue ]  [ Lancer ] │
└───────────────────────────────────────────────────────────────────────────┘
```

### 3.1 Niveaux d'affichage

| Niveau | Contenu |
| :-- | :-- |
| **Essentiel** | Identité (nom, notes) ; Déroulement ; Population (agents, graine) ; Monde (pack PRISM, graine du monde, couplage PRISM) ; Borné (runs, ticks par run, cadence) ou Continu (cadence maximale, reprise, sauvegarde). |
| **Tout** | Toutes les sections dépliées, y compris les clés avancées du moteur. |

Un champ de recherche filtre les paramètres par nom ou par clé. Aucune clé du moteur n'est réservée au JSON : chaque paramètre exposé par SYNE ou PRISM est atteignable dans le formulaire.

### 3.2 Sections et clés réelles

| Section | Contenu | Clés ou arguments réels |
| :-- | :-- | :-- |
| **Identité et sortie** | Nom, notes, dossier d'archive (lecture seule) | `ExperimentDefinition.Title`, `Notes` ; racine des paquets |
| **Population** | Agents, graine, traits | `agents.initialCount`, `random.seed`, `agents.traits`, `agents.traitRanges` ; `--prism-agents`, `--seed`, `--prism-seed` |
| **Déroulement** | Borné : runs, ticks par run, cadence, politique d'échec, stratégie de graines. Continu : cadence maximale, reprise (nouveau monde ou checkpoint), sauvegarde automatique | `ExperimentDefinition.RunCount`, `Ticks`, `TicksPerSecond`, `FailurePolicy`, `MaxRetries`, `SeedStrategy`, `ExplicitSeeds` ; `simulation.ticksPerSecond`, `simulation.maxTicks` ; `--prism-ticks-per-second`, `--prism-restore-checkpoint` |
| **Monde** | Pack PRISM (identifiant, version, empreinte), graine du monde, couplage PRISM, scénario SYNE, paramètres du pack en lecture seule | `pack.json` (`id`, `version`), `contentHash`, `world.seed`, `world.seedStrategy`, `world.packId`, `world.packVersion` ; `--simulation reference`, `--prism-content-dir` ; `params.json` du pack |
| **Cognition et société** | Modules actifs, désirs et objectifs, besoins, actions, communication, groupes, reproduction, saisons, territoires | `agents.knowledge.enabled`, `agents.planner.enabled`, `agents.actions.plans.enabled`, `agents.actions.inventory.enabled`, `agents.actions.salience.enabled`, `agents.actions.commitments.enabled`, `agents.desires.instrumental.enabled`, `agents.desires.production.enabled`, `agents.desires.production.goals`, `agents.needs.*`, `agents.actions.*`, `communication.*`, `groups.*`, `reproduction.*`, `world.seasons.*`, `world.territories.*` ; `--disable`, `--production`, `--no-production` |
| **Ressources** | Eau, nourriture, bois, minerai, gisements, régénération | `resources.localized`, `resources.nodesPerType`, `resources.nodeInitialAmount`, `resources.nodeCapacity`, `resources.nodeRegenerationRate`, `resources.interactionRadius`, `resources.food.*`, `resources.water.*`, `resources.wood.*`, `resources.mineral.*` |
| **Avancé** | Chaque clé SYNE réelle, en clair ; cadence et sauvegarde PRISM | `simulation.*`, `random.*`, `world.metersPerUnit`, `world.externalWorld`, `agents.perception.*`, `agents.memory.*`, `agents.beliefs.*`, `agents.trust.*`, `agents.pathfinding.*`, `agents.life.*`, `agents.inheritance.*`, `agents.deliberation.*`, `agents.interruption.*` ; options de l'hôte PRISM |

Les paramètres du monde PRISM (`params.json` : `world.size`, `regionSize`, `time.dayLengthTicks`, `seasonLengthDays`, `growth`, `mining`, `food`, `updates.*`, `initialResources`) sont **scellés dans l'empreinte du pack**. Ils s'affichent en lecture seule avec la mention correspondante. Changer le monde demande un autre pack, pas une surcouche par run.

### 3.3 Validation et configuration résolue

- La validation se fait au fil de la saisie, avec les mêmes règles que `SimulationOptionsValidator` (commande de validation SYNE, lot 1).
- Chaque erreur nomme le champ, la règle et la valeur fautive.
- Un bouton désactivé affiche toujours sa cause à côté.
- **Voir la config résolue** montre la configuration complète qui sera transmise au moteur (surcouche SYNE, arguments, monde PRISM). Elle est consultable, jamais obligatoire à éditer.
- Le plan est enregistré dans l'espace de travail et peut être rechargé par **Nouveau run**.

### 3.4 Reprise d'un checkpoint

Quand le déroulement est **Continu** et que la reprise est choisie :

- Les champs qui viennent du checkpoint sont **verrouillés** et affichent leur valeur d'origine : population, graine, monde (pack, empreinte, graine du monde). Le moteur utilise le snapshot ; l'interface ne laisse pas croire qu'un autre réglage serait appliqué.
- Si le pack installé ne correspond plus au pack du checkpoint (identifiant, version ou `contentHash`), le lancement est **refusé** avec la cause écrite : pack attendu, empreinte attendue, empreinte trouvée. Aucune conversion n'est proposée.
- La reprise n'est proposée que lorsque la preuve de reprise bit-à-bit est close (REV-12, lot 2). D'ici là, les checkpoints sont listés et la reprise est indisponible avec sa cause.

---

## 4. Bibliothèque (vue d'ouverture)

```text
┌ LIVEX  Launcher        [ + Nouveau run ]          ● Pile prête ▾   ─ □ × ┐
│                                                                          │
│ Runs        Tout | En cours | Terminés | Récupérables | Checkpoints      │
│ ──────────────────────────────────────────────────────────────────────── │
│ ● EN COURS  Récolte de pierre — graine 42       Continu · tick 1 248    │
│             50 agents · livex_minimal · Ouvrir la fiche                 │
│ ──────────────────────────────────────────────────────────────────────── │
│ ✔ TERMINÉ   E1 groupes génériques — run 3      Borné · 2 000 ticks     │
│             50 agents · rapport disponible · empreinte 0x6b93…          │
│ ──────────────────────────────────────────────────────────────────────── │
│ ⏸ INTERROMPU  Test viewer 1                    Continu · 3 checkpoints │
│             50 agents · [ Reprendre depuis sim-02 ]                     │
│                                                                          │
│ Barre de pile :  SYNE ●   PRISM ●   ECHOS ●   Viewer ●   [ Système ▴ ]  │
└──────────────────────────────────────────────────────────────────────────┘
```

| Élément | Contenu |
| :-- | :-- |
| **Ligne de run** | Nom, état (libellé et couleur), déroulement, durée ou tick courant, agents, pack, empreinte ou dernier checkpoint, date. |
| **Filtres** | Tout, En cours, Terminés, Récupérables, Checkpoints. |
| **États** | En cours, En pause, Terminé, Interrompu, Récupérable, Échoué. Un état n'est jamais signalé par la couleur seule. |
| **Récupérable** | Paquet interrompu ou checkpoint abandonné. La ligne propose **Reprendre**. |
| **Clic sur une ligne** | Ouvre la fiche Run dans la même fenêtre. |
| **Checkpoints** | Le filtre remonte tous les checkpoints connus, avec leur run et leur date. |

### 4.1 États vides et cas limites

| Situation | Rendu attendu |
| :-- | :-- |
| Aucun run | Explication en une phrase et bouton **Nouveau run**. |
| Aucun composant installé | Bandeau avec la cause et la marche à suivre : Panneau Système → Installation → Ajouter un dossier de composant, ou `livex-launcher --check`. |
| Composant absent | Ligne présente dans le Panneau Système, état **Absent**, emplacement attendu, cause. |
| Paquet corrompu | Ligne présente avec l'état **Illisible** et la cause ; aucune ouverture partielle. |
| Run en cours | Ligne en tête de liste et pastille dans la barre de pile. |
| ECHOS absent | Le rapport n'est pas produit ; la cause est écrite dans l'onglet Rapport. |

---

## 5. Fiche Run

```text
┌ ← Bibliothèque     Récolte de pierre — graine 42     [ … ]  ( ⋯ )        │
│ Continu · En cours · tick 1 248 · 50 agents · 0,1333 tick/s · 00:14:22  │
│  [ ⏸ Pause ] [ ▶ Play ] [ ⏹ Arrêter le run ] [ ⏹ Arrêter la session ]   │
│  Checkpoint : [ sim-03 ] [ Enregistrer ]   Cadence : [ 0.1333 ] [ OK ]  │
│                                                                          │
│  [ Résumé ]  [ Rapport ]  [ Configuration ]  [ Checkpoints ]  [ Journaux]│
└──────────────────────────────────────────────────────────────────────────┘
```

### 5.1 En-tête et commandes

- **En-tête** : nom, déroulement, état, tick ou progression, agents, cadence, durée écoulée.
- **Run borné** : progression (run k/n, tick), bouton **Annuler**. Pas de Pause ni de Checkpoint.
- **Run continu** : **Play**, **Pause**, **Arrêter le run**, **Arrêter la session**, champ de cadence à chaud, champ d'identifiant de checkpoint et **Enregistrer**.
- **Portées d'arrêt** : **Arrêter le run** termine le run et scelle ses traces ; **Arrêter la session** arrête le viewer, puis SYNE, puis l'hôte PRISM. Les deux actions sont libellées et regroupées par portée.
- **Fermeture du viewer** : si la fenêtre du viewer est fermée pendant un run, l'état est mis à jour et la cause est affichée ; la session ne reste pas dans un état « en cours » sans issue.
- **Pendant un démarrage ou un arrêt** : les commandes concernées sont désactivées et l'attente est affichée. Un second clic ne produit pas de faux échec.

### 5.2 Onglets

| Onglet | Contenu |
| :-- | :-- |
| **Résumé** | Nom, run-id, statut, déroulement, graine, population, pack, tick final, flux archivé (présent/absent avec cause), empreinte, date de fin, disponibilité du rapport ou cause d'absence. Actions : **Ouvrir l'analyse**, **Ouvrir le dossier**, **Exporter** ; **Ouvrir l'analyse** est désactivé avec sa cause quand le run ne porte ni flux, ni rapport, ni journal. |
| **Rapport** | Rendu Markdown de `analysis/emergence_report.md` produit par ECHOS, avec provenance quand le paquet en porte. Un rapport absent est affiché avec sa cause (run arrêté `Annule`, run échoué, ou run terminé sans rapport produit par ECHOS) ; jamais d'approximation locale. |
| **Configuration** | Plan tel qu'exécuté et configuration résolue. Bouton **Réutiliser ce plan** (rouvre le Plan de run prérempli). |
| **Checkpoints** | Liste des checkpoints du run : identifiant, tick, date, type (manuel, automatique, arrêt), empreinte. Bouton **Reprendre** par ligne, avec les règles du §3.4. |
| **Journaux** | Journal du run et journaux des composants, avec export. |

### 5.3 Rapport et fenêtre d'analyse

- Le rapport est lu depuis le paquet, sans recalcul.
- Un paquet sans rapport affiche son absence avec la cause : run arrêté (`Annule`), run échoué, ou run terminé sans rapport produit par ECHOS ; la fiche garde les autres onglets lisibles.
- Un paquet corrompu affiche « lecture du paquet impossible : … » et la fenêtre d'analyse donne la même cause au lieu d'un écran blanc.
- **Fenêtre d'analyse intégrée (lot 8)** : ouverte par **Ouvrir l'analyse** depuis la fiche, elle lit uniquement l'archive `.livexp` ou le dossier local du run — `runs/<run>/data/stream.jsonl` en flux, les journaux du run et le rapport — sans ingestion ni appel à ECHOS. Elle montre la courbe de population publiée (`aliveCount` par instantané, sans interpolation), les instantanés en tableau (tick, population, agents, actions, temps simulé), les événements marquants du flux (issue et cause), le dernier état publié des agents, les causes d'échec/émergence comptées telles quelles (actions du snapshot et événements), le rapport et les journaux (extrait de fin, lignes, troncature ou illisibilité éventuelle). Un flux vide, absent, incomplet ou avec lignes illisibles affiche sa cause ; les données valides restent lues. Une archive `Annule` scellée à l'arrêt reste analysable.
- L'ancienne fenêtre d'analyse alimentée par l'API REST d'ECHOS (§10.2) n'est plus ouverte par la coquille ; la fenêtre intégrée du §5.3 est le seul parcours d'analyse depuis la fiche Run.

---

## 6. Panneau Système (tiroir)

Ouvert depuis la barre de pile ou l'état global de la barre supérieure. Il ne remplace jamais la vue en cours.

```text
┌ Système ─────────────────────────────────────────────── ✕ ┐
│ PILE                                                      │
│  SYNE  0.x  ● Prêt  PID 1234  [ Journal ] [ Arrêter ]     │
│  PRISM 0.x  ● Prêt  PID 1235  [ Journal ] [ Arrêter ]     │
│  ECHOS 0.x  ○ Absent — cause : installation non trouvée   │
│  Viewer     ● Ouvert                                     │
│  [ Démarrer la pile ]  [ Tout arrêter ]                   │
│                                                           │
│ PACKS PRISM                                               │
│  livex_minimal 0.1.0 · empreinte ab12… · [ Détails ]      │
│                                                           │
│ INSTALLATION                                              │
│  Composants détectés, ajouter un dossier de composant,   │
│  chemins : données, paquets, workspace, checkpoints       │
│  (lecture seule, [ Ouvrir le dossier ])                   │
│                                                           │
│ JOURNAL DE SESSION  [ Ouvrir ] [ Exporter ]               │
│ DOCUMENTATION       [ Ouvrir ]                            │
└───────────────────────────────────────────────────────────┘
```

| Bloc | Contenu |
| :-- | :-- |
| **Pile** | Quatre rôles : SYNE, PRISM, ECHOS, Viewer. Pour chacun : version, état, PID, cause si l'état n'est pas « Prêt », bouton Journal, bouton Arrêter. Démarrage et arrêt de composants isolés pour le diagnostic. |
| **Packs PRISM** | Packs installés : identifiant, version, `contentHash`, détail des paramètres du pack en lecture seule. |
| **Installation** | Composants détectés, ajout d'un dossier de composant (inspection de `component.json`), chemins de données en lecture seule avec **Ouvrir le dossier**. |
| **Journal de session** | Dernières entrées, ouverture du dossier, export NDJSON. |
| **Documentation** | Documents Markdown embarqués, rendus par le lecteur commun. |

Les erreurs d'installation et de journal sont affichées dans leur propre bloc, jamais dans un statut partagé.

---

## 7. Règles transverses

### 7.1 Chemins fixes

Les chemins sont posés par l'installateur et ne se choisissent pas par run :

| Chemin | Origine |
| :-- | :-- |
| Racine des données | `LIVEX_DATA`, puis `.livex-install.json`, puis défaut de la plateforme (`WorkspaceLayout.UserDataRoot`) |
| Espace de travail | `WorkspaceRoot()` |
| Paquets `.livexp` | `<racine des données>/packages` |
| Checkpoints | `<espace de travail>/checkpoints/prism` et `<espace de travail>/checkpoints/syne` |
| Journaux | Dossier de journaux de l'installation |

Ils sont affichés dans le Panneau Système, avec **Ouvrir le dossier**. Un export se fait par copie d'un fichier.

### 7.2 Sauvegarde et reprise

| Règle | Comportement |
| :-- | :-- |
| Sauvegarde manuelle | Champ d'identifiant de checkpoint + **Enregistrer** dans la fiche Run. L'identifiant est immuable. |
| Sauvegarde automatique | Par défaut toutes les 500 ticks, 3 checkpoints conservés, checkpoint à l'arrêt. Intervalle et rétention réglables dans le plan, section Avancé. |
| Statut de sauvegarde | L'interface affiche le résultat réel (écrit ou échoué avec la cause), pas seulement la demande. |
| Reprise | Depuis l'onglet Checkpoints ou la Bibliothèque. Redémarre la session sur le checkpoint. Refusée si le pack ou son empreinte a changé, avec cause écrite. |
| Preuve | La reprise n'est activée qu'une fois la preuve bit-à-bit après arrêt complet et redémarrage close (REV-12). |

### 7.3 Fermeture et instance unique

- Fermer la fenêtre principale pendant une session l'arrête proprement et scelle le paquet avant fermeture, sans dialogue modal.
- Un second lancement du Launcher ne doit pas ouvrir une seconde instance ; le message visible ou le retour au premier plan restent à vérifier en recette manuelle (§13).
- La version affichée en pied vient de l'assemblage, jamais d'une valeur codée en dur.

### 7.4 Erreurs et causes

- Chaque bouton désactivé porte sa cause à portée de main.
- Chaque état autre que « Prêt » ou « Terminé » porte une cause lisible.
- Un échec de démarrage affiche la cause et l'étape en cours ; les composants déjà démarrés sont arrêtés dans l'ordre inverse.
- Aucun changement d'état ne se signale par la couleur seule.

---

## 8. Charte visuelle conservée

La charte sombre or/graphite est conservée (décision 11 du 18/12/2026). La structure est refaite ; les jetons ci-dessous restent la référence.

### 8.1 Jetons de couleur

| Rôle | Valeur | Usage |
| :-- | :-- | :-- |
| Fond de page, bord | `#07090d` | Fond le plus éloigné |
| Fond de page, pic | `#141821` | Centre du dégradé, en haut |
| Panneau | `#0d1016` | Fond des cartes |
| Panneau, bas | `#0a0d12` | Bas des dégradés |
| Bordure | `#262b34` | Contours 1 px |
| Bordure interne | `#1a1e26` | Séparateurs de tableau |
| Or | `#e0a25a` | Accent, titres d'état |
| Or, dégradé | `#c98a3f` | Bouton primaire |
| Texte | `#e8e6e1` | Corps |
| Texte atténué | `#9aa0aa` | Libellés secondaires |
| Vert | `#2ecc71` | Démarré, prêt |
| Bleu | `#2d9bf0` | En cours, journal |
| Bleu, jauge | `#2d8fe6` → `#5cc4ff` | Remplissage des jauges |
| Violet | `#a04cf0` | ECHOS |
| Cyan | `#1fa8e8` | SYNE |
| Orange | `#f0902d` | PRISM |

### 8.2 Typographie

| Usage | Police | Taille | Graisse | Interlettrage |
| :-- | :-- | :-- | :-- | :-- |
| Marque principale | Montserrat | 29 px | 500 | 0.34 em |
| Sous-marque | Montserrat | 11 px | 500 | 0.42 em |
| Surtitre | Montserrat | 10 px | 500 | 0.28 em |
| Titre de section | Inter | 15 px | 400 | — |
| Titre de composant | Montserrat | 17 px | 600 | 0.14 em |
| Corps | Inter | 12.5 px | 400 | — |
| Corps atténué | Inter | 12 px | 400 | — |
| Petit | Inter | 11.5 px | 400 | — |

Les interlettrages larges des capitales sont la signature de l'image : ne pas les resserrer.

### 8.3 Rayons, bordures, espacements

| Élément | Rayon | Bordure |
| :-- | :-- | :-- |
| Grand panneau | 12 px | 1 px `#262b34` |
| Carte de composant | 6 px | 1.5 px, couleur du composant |
| Bouton | 6 px | 1 px `#3a3f4a` |
| Pastille d'état | 5 à 14 px | 1 px, teinte à 25 % |
| Tableau | 8 px | 1 px `#262b34` |
| Jauge | 3 px | — |

Gouttière 17 px, marge interne de panneau 16 px.

### 8.4 Principes visuels

| Principe | Application |
| :-- | :-- |
| L'état est visible en permanence | Barre de pile en bas et état global dans la barre supérieure |
| Une couleur par état | Vert, ambre, orange, rouge, gris, toujours avec un libellé |
| La couleur ne suffit jamais | Chaque état porte un texte |
| Densité d'outil | Information dense, sans espace superflu |
| Le décor ne porte jamais d'information | Halos, ombres et dégradés sont ambiants |
| Action destructive explicitée | Arrêter le run, Arrêter la session, Annuler et Supprimer sont distingués |
| Pas de mensonge visuel | Une valeur absente s'affiche « — » ; un rapport absent n'est jamais approximé |

L'interface n'a aucun rendu temps réel : elle affiche des états et des progressions échantillonnées. La structure (Bibliothèque, fiche Run, tiroir, fenêtre « Plan de run ») est implémentée ; le contrôle visuel à 1280 × 720 et aux échelles Windows 125 %/150 % reste un point de recette manuelle (§13).

---

## 9. Accessibilité

| Exigence | Contenu |
| :-- | :-- |
| Navigation au clavier | Toutes les actions sans souris |
| Contrastes | Conformes pour les textes d'état et les libellés |
| Libellés explicites | Aucun état signalé par la couleur seule |
| Lecture d'écran | Chaque contrôle porte un rôle et un libellé |
| Taille de texte | Utilisable jusqu'à 200 % de zoom |
| Mouvement | Aucune animation indispensable à la compréhension |
| Focus visible | Indicateur permanent sur le contrôle actif |
| Ordre de tabulation | Suit l'ordre visuel, sans piège de focus |

---

## 10. Fenêtres natives

Le Launcher est multi-fenêtre : consoles de composant et fenêtre d'analyse partagent sa composition et son cycle de vie (`adr/ADR-007-consoles-et-fenetre-analyse-natives.md`).

### 10.1 Consoles de logs, une par composant

| Règle | Comportement |
| :-- | :-- |
| Ouverture automatique | Chaque composant démarré ouvre sa console, sauf le viewer |
| Ouverture à la demande | Bouton Journal dans le Panneau Système ; inactif si le composant est arrêté, avec la cause |
| Une fenêtre par instance | Rouvrir ramène au premier plan, sans doublon |
| Flux direct | Lecture toutes les 250 ms ; `stderr` en rouge, `stdout` en clair |
| Pause sans perte | La pause gèle l'affichage, pas la collecte |
| Filtres | Canaux `stdout` / `stderr` indépendants |
| Bornes | 5 000 lignes affichées, 2 000 par relevé, 20 000 conservées par instance |
| Aucune interprétation | Horodatage, canal, texte |
| Journaux | Bouton vers le dossier persistant de l'instance |
| Fermeture | Fermer la fenêtre principale arrête tout, après confirmation si un run tourne |

### 10.2 Fenêtre d'analyse ECHOS historique

Cette fenêtre n'est plus ouverte depuis la coquille ; le parcours d'analyse est la fenêtre intégrée du §5.3 (lecture de l'archive sans ECHOS). Le descriptif ci-dessous reste celui du composant et de ses tests de ViewModel.

| Règle | Comportement |
| :-- | :-- |
| Déclencheur | Bouton dans l'onglet Résumé ou Rapport ; fenêtre indépendante, réductible, redimensionnable |
| Source unique | API REST d'ECHOS sondée chaque seconde ; aucune donnée produite localement |
| Sous-écrans | Viabilité, Comportements, Statistiques exactes, Comparer, Relations et groupes, Monde observé, Entités, Chaîne causale |
| Parcours | « Viabilité » par défaut : la survie du run avant toute courbe |
| Graphiques | Courbes LiveCharts2 en ticks réels, panneaux par unité ; radar et histogramme retirés (ADR-007) |
| Relecture | Curseur de tick, lecture/pause, précédent/suivant, retour au direct, vitesse sans effet sur SYNE |
| Viabilité | Chiffres de `GET /api/runs/{id}/viability` : populations, premier tick nul, ticks manquants, conservation, pente d'énergie |
| État du run | « terminé — extinction observée au tick N », « aucune extinction observée jusqu'au tick N », « incomplet : N tick(s) manquant(s) » ; ECHOS ne distingue pas « en cours » d'« interrompu » |
| Comparaison | `GET /api/experiments/summary` : contexte de contrôle et dispersion publiée ; refus avec moins de 2 runs, plafond de 6 |
| Mesures | Libellés, unité, plage, fenêtre, statut et avertissement viennent du catalogue ECHOS (`GET /api/metrics/catalog`) |
| Phénomènes | « signal selon la règle X » avec valeur observée et seuil ; une liste vide n'est pas une absence |
| Monde 2D | Description publiée et entités du tick demandé (`GET /api/world`) ; une réserve agrégée par type reste listée et n'est pas projetée sur la carte |
| Chaîne causale | `GET /api/runs/{id}/causal-chains/{agent}`, une étape par couche, profondeur 1 à 7 ; la boucle est signalée par ECHOS seul |
| Fiche d'entité | Communauté publiée par ECHOS, distincte des groupes natifs SYNE (`GET /api/runs/{id}/native-groups`), avec l'âge de l'observation |
| Marqueurs d'événements | Une ligne par tick portant un événement (`GET /api/runs/{id}/events`), bornée à 16 marqueurs |
| Outil de distribution | Intervalles explicites de 2 à 12 classes, effectif publié par intervalle, `null` et `measured = false` exclus et comptés |
| Provenance | Chaque valeur vient d'un champ de la réponse ; aucun calcul local (ADR-003) |
| Lacunes | Trous de série et ticks manquants affichés ; « non mesuré » n'est jamais rendu `0` |
| Absence explicite | ECHOS injoignable : l'état est affiché, jamais une approximation |
| Lecture seule | La fenêtre lit, elle ne commande pas |
| Vue web | Aucune webview, aucun navigateur embarqué, aucun secret en URL |

---

## 11. Localisation

| Élément | V0.1 |
| :-- | :-- |
| Langue de l'interface | Français, seule langue |
| Date et heure | Localisées, fuseau affiché |
| Nombres | Localisés, unité explicite |
| Textes des composants | Non traduits par le Launcher |
| Documentation | Français |

Aucune infrastructure de traduction n'est prévue en V0.1. Les chaînes sont centralisées pour qu'une deuxième langue s'ajoute sans refonte.

---

## 12. État de réalisation

La cible est implémentée par les lots 0 à 9. Le tableau ci-dessous dit ce qui est livré et ce qui reste en recette manuelle.

| Élément de la cible | État au 18 décembre 2026 | Lot |
| :-- | :-- | :-- |
| Spécification datée et décisions | Fait (ce document et `DECISIONS-INTERFACE-2026-12-18.md`) | 0 |
| Validation d'un plan avant lancement (`--validate-config`) | Fait : préflight de la fenêtre « Plan de run » (SYNE, pack, empreinte, surcouche) avec causes lisibles | 1, 7 |
| Surcouche `--config` et `--prism-seed` en mode continu | Fait : transmis à SYNE au lancement continu depuis le plan | 1, 7 |
| Contrat « plan de run » | Fait : `RunPlan`, `RunPlanDraft`, `RunPlanDraftStore` confiné à `<espace>/plans/` | 1, 4 |
| Preuve de reprise bit-à-bit (REV-12) | Partiel : identité verrouillée et garde-fou dans la coquille ; preuve manuelle bit-à-bit non rejouée | 2 |
| Liste des checkpoints et statut fiable de sauvegarde | Fait : checkpoints listés depuis PRISM et statut de sauvegarde lisible dans la fiche | 2 |
| Options de sauvegarde automatique PRISM (intervalle, rétention) | Fait : portées par le plan de run | 2, 4 |
| Archive `.livexp` d'un run continu | Fait : archive scellée à l'arrêt (remplacement atomique sur reprise, même identité) | 3, 7 |
| Modèle de plan et service de configuration | Fait : modèle, validation, brouillons, configuration résolue | 4 |
| Fenêtre « Plan de run » | Fait : création, chargement/sauvegarde des brouillons, reprise verrouillée ; refus d'un plan corrompu avec cause | 5, 9 |
| Bibliothèque, fiche Run, barre de pile, Panneau Système | Fait : nouvelle coquille ; l'ancien `MainWindowViewModel` et ses neuf écrans sont supprimés | 6, 9 |
| Exécution des deux déroulements depuis le plan | Fait : `RunBoundedAsync` (headless, archive, annulation) et `StartContinuousAsync` (hôte PRISM + SYNE + viewer, contrôles Play/Pause/arrêt/checkpoint/cadence), préflight avec causes, reprise même identité/archive, lancements réels vérifiés en E2E gaté | 7 |
| Résultats et analyse dans la fiche Run | Fait : fiche complète (identité, déroulement, graine, population, pack, tick final, statut, flux, rapport présent ou absent avec cause) ; fenêtre d'analyse intégrée lisant le flux archivé, les journaux et le rapport sans ECHOS (courbe de population, instantanés, événements, agents, causes, journaux) ; archive `Annule` et flux vide/incomplet expliqués | 8 |
| Finition, accessibilité, recette | Fait côté code : code mort retiré, causes visibles, libellés clarifiés, focus clavier stylé ; recette manuelle en fenêtre réelle restante (§13) | 9 |
| Détection des composants, ajout d'un dossier, chemins | Existe (Panneau Système, `WorkspaceLayout`) | — |
| Rapport d'émergence et fenêtre d'analyse | Rapport lu depuis le paquet dans la fiche et la fenêtre d'analyse intégrée (lot 8) ; l'ancienne fenêtre ECHOS n'est plus ouverte par la coquille | 8 |
| Journaux de session et de run, export | Existent (Panneau Système, journaux du run dans la fiche et l'analyse) | — |
| Consoles de composant, arrêt ordonné, processus enfants | Existent | — |
| Packs PRISM : liste et `contentHash` | Fait : packs listés par PRISM et empreinte comparée au préflight | 1, 7 |

---

## 13. Recette et points restés ouverts

### 13.1 Vérifications faites le 18 décembre 2026 (lot 9)

- Build Release complète `Launcher.sln` : 0 avertissement, 0 erreur.
- Tests unitaires Launcher : 209/209 verts (245 cas avant le lot 9, moins 38 cas historiques de l'ancien interface, plus 2 tests de confinement/reprise).
- E2E gatés `PlanLaunchRealEndToEndTests` : 2/2 verts.
- E2E `SessionCompleteEndToEndTests` (migré vers `RunSheetReader`) : 2/2 verts avec le staging.

### 13.2 Recette manuelle restante pour Donovan (vraie fenêtre)

Aucune mesure visuelle ou d'accessibilité n'a été inventée : ces points n'ont pas été vérifiés sans fenêtre graphique.

- **Mise en page et accessibilité** : rendu à 1280 × 720, à 125 % et 150 % d'échelle Windows ; absence de texte tronqué ou de bouton hors cadre ; navigation clavier complète (Tab, Entrée, Échap, flèches) et focus visible ; contraste de la charte sombre or/graphite sur textes d'état, libellés et boutons désactivés.
- **Onglet Résumé et `RunAnalysisWindow`** : rendu de la fiche complète et de la fenêtre d'analyse intégrée, y compris la courbe, les tableaux et les journaux.
- **Bouton « Ouvrir l'analyse »** : actif quand une archive lisible est sélectionnée, grisé avec sa cause visible sinon.
- **Run `Annule`** : paquet scellé à l'annulation, fiche lisible et analyse possible avec la cause affichée.
- **Flux vide ou incomplet** : cause explicite, aucun écran blanc ni exception.
- **Paquet corrompu** : refus propre, cause lisible, bouton d'analyse grisé avec sa cause.
- **Fermeture de la fenêtre « Plan de run »** : comportement attendu pendant la saisie ou un chargement (pas de perte silencieuse).
- **Fiche Run active** : Play/Pause, Arrêter, checkpoint manuel et cadence à chaud, avec cause des boutons grisés.
- **Bouton « Reprendre »** : actif avec reprise valide, grisé avec sa cause sinon ; reprise d'un plan incomplet ou corrompu refusée avec message.
- **Fermeture de la fenêtre principale pendant une session continue** : arrêt propre et paquet scellé.
- **Fermeture du viewer PRISM pendant un run** : comportement de la pile à confirmer.
- **Deuxième lancement** : vérifier que le message visible ou le retour au premier plan fonctionne.

### 13.3 Limites connues

- **Durée réelle de démarrage d'une session continue** : l'attente de disponibilité de SYNE est fixée à 3 minutes dans le code ; le rendu de l'attente reste à valider en fenêtre réelle.
- **Ancienne fenêtre d'analyse ECHOS** : elle n'est plus ouverte depuis la coquille ; son ViewModel et ses tests restent présents, sa suppression n'entre pas dans le lot 9.
- **Référence de production visuelle** : la maquette `maquettes/livex-launcher.html` décrit l'ancienne structure ; elle reste un repère de charte, pas de disposition.

---

## 14. Références

- `DECISIONS-INTERFACE-2026-12-18.md` — décisions validées et manques moteur
- `../reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md` — audit G6-08 (22 constats)
- `VISION.md` — finalité, non-objectifs
- `COMPONENTS.md` — états, causes, composants
- `OBSERVABILITY.md` — compte-rendus, alertes, métriques, niveaux L0 à L5
- `EXPERIMENTS.md` — campagnes, runs, progression
- `PACKAGE_FORMAT.md` — format `.livexp`
- `INTEGRATION_CONTRACT.md` — contrat d'intégration des composants
- `adr/ADR-003-analyse-propriete-de-echos.md`
- `adr/ADR-007-consoles-et-fenetre-analyse-natives.md`
