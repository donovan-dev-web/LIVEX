# USER_INTERFACE.md — Interface du Launcher : fonction, écrans et pixels

**Composant** : LIVEX (Launcher)
**Statut** : [DRAFT]
**Non livré, d'où ce statut** : métriques détaillées des flux non exposées ; variantes UI/headless non publiées par les manifestes ; exécutables Windows non empaquetés ; écrans Monitoring et Documentation sans spécification pixel ; composition interne des écrans autres que l'accueil non écrite ; comportement sous 1280 px non spécifié.

**Version cible** : 0.1.0
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : `VISION.md`, `COMPONENTS.md`, `ARCHITECTURE.md`, `OBSERVABILITY.md`, `EXPERIMENTS.md`
**Source Monographie** : —

Ce document dit à la fois ce que l'interface permet et à quoi elle ressemble. La référence de production pour tout ce qui est visible est la maquette `maquettes/Interface futuriste du launcher LIVEX.png`, en 1536 × 1024.

---

## 1. Écran par écran : ce qui existe, ce qui manque

Neuf écrans, quatre modes de lancement. Le mode ne change pas d'écran : il change les composants demandés.

| Écran | Ce qui existe | Ce qui manque |
| :-- | :-- | :-- |
| **Accueil** | État des composants, actions démarrer/arrêter, section COMPOSANTS à trois cartes, tableau des expériences récentes. Spécifié au pixel (§7) | Rien de connu sur cette vue |
| **Expériences** | Liste des paquets `.livexp` connus et ouverture | Composition interne non écrite ; pas de spécification pixel |
| **Campagnes** | Paramètres (titre, simulation, runs, horizon, agents, graine), progression, annulation, reprise | Composition interne non écrite ; pas de spécification pixel |
| **Analyse** | Rapport d'émergence `analysis/emergence_report.md` du paquet ouvert, s'il existe | Composition interne non écrite ; pas de spécification pixel |
| **Rapports** | Même rapport, export Markdown du contenu original | Composition interne non écrite ; pas de spécification pixel |
| **Configuration** | Mode, profils, sélection de composants, installations et versions actives, ajout d'un dossier de composant à manifeste valide | Composition interne non écrite ; pas de spécification pixel |
| **Logs** | Journal de session, ouverture du dossier, export NDJSON, journaux de run d'un paquet | Composition interne non écrite ; pas de spécification pixel |
| **Monitoring** | Santé, PID, version, ressources locales échantillonnées | Métriques détaillées des flux non exposées ; pas de spécification pixel |
| **Documentation** | Documents Markdown distribués, rendus par le lecteur commun | Pas de spécification pixel |

La maquette historique montre sept entrées. Monitoring et Documentation ont été ajoutés pour le périmètre V1 : ils n'ont pas de coordonnées dans l'image.

### 1.1 Lecture d'ensemble

Ce qui est livré et stable : la structure de fenêtre (topbar, sidebar, contenu, colonne d'état, footer), les modes de lancement, le lecteur Markdown, les consoles de composant, la fenêtre d'analyse, la détection et la sélection des composants.

Ce qui manque pour lever `[DRAFT]` : les métriques de flux, les variantes UI/headless dans les manifestes, les exécutables Windows empaquetés, et la spécification pixel des huit écrans hors accueil.

## 2. Ce que l'interface doit et ne doit pas faire

| Elle doit | Elle ne doit pas |
| :-- | :-- |
| Montrer ce qui tourne, ce qui manque, ce qui est cassé | Calculer des résultats scientifiques |
| Permettre de démarrer et arrêter | Remplacer l'interface d'ECHOS, qui n'existe plus |
| Permettre de créer et suivre une campagne | Analyser une campagne |
| Donner accès aux journaux et aux diagnostics | Servir d'explorateur de fichiers |
| Rester lisible en un coup d'œil | Recomposer la pile à chaque session |

## 3. Organisation générale

Trois zones toujours visibles : sidebar à gauche, contenu au centre, colonne d'état à droite.

```text
┌───────────────┬────────────────────────────────┬──────────────┐
│  LIVEX        │  UN MONDE VIRTUEL   Mode [Std] │              │
│  ▌Accueil     │  Hero                          │ État système │
│   Expériences │  COMPOSANTS  ┌────┬────┬────┐  │ Ressources   │
│   Campagnes   │              │SYNE│ECHOS│PRISM│ │ Logs récents │
│   Analyse     │  Expériences └────┴────┴────┘  │              │
│   Rapports    │  ┌──────────────────────────┐  │              │
│   Configuration│ │ tableau                  │  │              │
│   Logs        │  └──────────────────────────┘  │              │
│   Monitoring  │                                │              │
│   Documentation│                               │              │
└───────────────┴────────────────────────────────┴──────────────┘
  LIVEX Launcher │ v0.3.0 │ Mode:Standard      ● Système prêt
```

| Zone | Rôle | Persistance |
| :-- | :-- | :-- |
| Barre de titre | Identité, mode, état global | Non |
| Sidebar | Navigation, identité en pied | Non |
| Contenu | Vue sélectionnée | Non |
| Colonne d'état | État du système, ressources, journaux | Non |
| Footer | Version, mode, disponibilité | Non |

La colonne d'état est toujours visible : l'état de la pile ne demande jamais une navigation.

### 3.1 Les trois rôles, et l'émulateur

La pile affiche trois rôles : SYNE, ECHOS, PRISM. `syne-mock` est détecté comme une installation distincte, mais il n'est pas une quatrième carte : c'est le mode « Émulé » du rôle SYNE. L'état du système regroupe le moteur réel et son émulateur sous une seule ligne SYNE ; les deux ne peuvent pas tourner ensemble.

La maquette ne comporte ni barre de composants ni barre de campagne dédiées : ces informations sont portées par la colonne d'état et par la section COMPOSANTS du contenu.

## 4. Modes de lancement

`Standard` est la valeur par défaut.

| Mode | Profil demandé | Comportement et limites |
| :-- | :-- | :-- |
| **Console** | Expérience (`syne` + `echos`) | Runs sans PRISM. La campagne tourne en arrière-plan de l'interface. Le scénario batch `reference` est sélectionné par défaut ; le pipeline de données vers ECHOS reste à valider. Adaptateurs headless ECHOS et syne-mock disponibles sous Linux. |
| **Standard** | Simulation seule par défaut | SYNE réel par défaut ; « Émulé » se choisit dans Configuration. Démarrage manuel des composants ou choix d'un profil. |
| **Développement** | SYNE émulé + `echos` | Impose l'émulation de SYNE et démarre les services Linux déclarés par manifeste, dont le contrôle HTTP et le WebSocket du mock. L'émulateur n'est pas un exécuteur de campagne `.livexp` compatible avec `ProcessRunExecutor`. |
| **Personnaliser** | Sélection explicite | Sélection des rôles par composant ; SYNE est une seule option avec « Réel / Émulé ». Les installations valides restent détectables et sélectionnables dans Configuration. |

Les manifestes réels du dépôt sont des adaptateurs Linux ; les exécutables Windows ne sont pas empaquetés. Le bouton « Ajouter un dossier de composant » inspecte `component.json`, refuse un manifeste invalide, une exécution absente ou un type inconnu, puis enregistre le dossier dans `~/.livex/components.registry`. L'installation active est mémorisée dans `~/.livex/active-components.json`.

La résolution affiche les composants manquants et refuse un profil non satisfaisable. L'intégration bout en bout est vérifiée avec les stubs du Launcher : cela ne prouve pas que SYNE, ECHOS ou `syne-mock` réels respectent le contrat. Voir `INTEGRATION_CONTRACT.md` et `ISSUES.md`.

### 4.1 Campagnes et rapports

Une campagne configure son titre, sa simulation, son nombre de runs, son horizon en ticks, son nombre initial d'agents et sa graine de base. Les graines sont dérivées de façon reproductible. Le Launcher affiche la progression, permet l'annulation et propose la reprise d'un paquet récupérable.

Le lecteur Markdown montre sans recalcul `analysis/emergence_report.md`. L'export écrit le Markdown original. L'absence de rapport est signalée.

| Règle du lecteur | Comportement |
| :-- | :-- |
| Technologie unique | Un seul composant de rendu sert le rapport et la documentation : `Markdown.Avalonia` |
| Source unique | Le lecteur affiche le fichier écrit par ECHOS |
| Fidélité | Toute présentation ajoutée est signalée comme telle |
| Navigation | Découpage par sections du rapport, de « Expérience » à « Reproductibilité » |
| Provenance | Chaque section affiche son horodatage et la version d'ECHOS |
| Absence | Jamais remplacée par une approximation locale |
| Documentation | Rendue par le même lecteur, sans interprétation ; ne remplace jamais un rapport |

Le Launcher ne calcule rien de scientifique, mais il sait afficher un résultat : `adr/ADR-003-analyse-propriete-de-echos.md`. ECHOS est un moteur sans interface (`adr/ADR-007-consoles-et-fenetre-analyse-natives.md`).

### 4.2 PRISM et le verrou d'immersion

Le Launcher n'héberge aucun rendu 3D : le viewer ouvre sa propre fenêtre, sans console. L'écran PRISM propose deux modes, figés pendant une session.

| Mode | Chaîne démarrée | Démarrage du run |
| :-- | :-- | :-- |
| **Hôte** | `prism-host` seul, monde préparé, horloge locale 20 ticks/s | immédiat |
| **Viewer** | `prism-host --prepare` → `syne --prism-standby` → `prism-viewer` | bouton **Play** |

En mode Viewer, le Launcher attend la readiness de l'hôte puis de SYNE avant d'ouvrir le viewer ; la pile reste au tick `-1` jusqu'à **Play**. Les boutons envoient `/control/play`, `/control/pause`, `/control/stop`, `/control/quit` au viewer, qui relaie à l'hôte — l'hôte reste l'autorité du monde. **Stop** termine le run et laisse le viewer ouvert ; **Arrêter** arrête viewer, SYNE puis hôte. Le profil `immersion-v2` a été retiré au profit de ces deux modes.

## 5. Mise en page de la zone de contenu

Le gabarit est le même pour toutes les vues : seule la zone centrale change.

```text
┌────────────────────────────────────────────────────────────┐
│  Bandeau — titre de la vue, actions à droite                │
├────────────────────────────────────────────────────────────┤
│   Contenu principal (liste, panneau, tableau, formulaire)   │
├────────────────────────────────────────────────────────────┤
│  Action primaire                    Actions contextuelles  │
└────────────────────────────────────────────────────────────┘
```

| Zone | Rôle | Règle |
| :-- | :-- | :-- |
| En-tête de vue | Titre et actions principales | Toujours présent |
| Contenu | Liste ou panneau principal | Occupe l'espace restant |
| Panneau de détail | Détail de la sélection | Masquable |
| Actions contextuelles | Actions sur la sélection | Cohérentes avec la sélection |

Sans sélection, le panneau de détail propose un contenu d'attente, jamais un vide. L'accueil empile deux panneaux dans ce gabarit : COMPOSANTS, puis dernières expériences. C'est le seul écran dont la composition est écrite.

### 5.1 Vues spécifiées par leur contenu

**Liste de composants.**

| Colonne | Contenu | Tri |
| :-- | :-- | :-- |
| Composant | Nom et type | Par type |
| Version | Version déclarée | Non trié |
| État | Pastille et libellé | Par gravité |
| Cause | Cause principale | Non trié |
| Uptime | Durée depuis le démarrage | Non trié |
| Actions | Démarrer, arrêter, suspendre | — |

La cause est toujours visible pour un état autre qu'**Inactif**. Une ligne en erreur sans cause lisible est un défaut de la vue.

**Liste de campagnes.**

| Colonne | Contenu |
| :-- | :-- |
| Campagne | Identifiant et titre |
| Paquet | Vivant, scellé, récupérable |
| Progression | Runs terminés sur total |
| Durée | Écoulée, estimation |
| État | En cours, terminée, interrompue, échouée |

Une campagne dont le paquet est scellé n'offre ni reprise, ni réexécution.

**Vue de progression.**

| Élément | Contenu |
| :-- | :-- |
| Progression globale | Runs terminés sur total, avec barre |
| Run en cours | Numéro, graine, horizon de ticks |
| Progression du run | Barre sur le tick courant |
| Durée | Écoulée, estimation de fin |
| Compteurs | Terminés, échoués, restants |
| Journal de campagne | Événements récents, en lecture |

L'estimation de fin est annoncée comme une estimation. Voir `EXPERIMENTS.md` §8.

## 6. Spécification pixel de l'accueil

### 6.1 Grille

```text
1536 × 1024
┌────────────────────────────────────────────────────────────┐ y=0
│  TOPBAR                                        85 px       │
├────────────┬──────────────────────────┬────────────────────┤ y=85
│  SIDEBAR   │  MAIN                    │  COLONNE DROITE    │
│  224 px    │  924 px                  │  322 px            │
├────────────┴──────────────────────────┴────────────────────┤ y=976
│  FOOTER                                         48 px      │
└────────────────────────────────────────────────────────────┘ y=1024
```

| Axe | Valeur |
| :-- | :-- |
| Colonnes | 222 px / 1fr / 321 px |
| Gouttière | 17 px |
| Padding gauche | 16 px |
| Padding droit | 19 px |
| Padding bas | 14 px |
| Rangées | 85 px / 1fr / 48 px |

Vérification : `16 + 222 + 17 + 924 + 17 + 321 + 19 = 1536`.

| Zone | x | y | largeur | hauteur |
| :-- | :-- | :-- | :-- | :-- |
| Topbar | 0 | 0 | 1536 | 85 |
| Sidebar | 16 | 85 | 222 | 877 |
| Main | 255 | 85 | 924 | 877 |
| Colonne droite | 1196 | 85 | 321 | 877 |
| Footer | 0 | 976 | 1536 | 48 |

Le hero remonte de 22 px dans la topbar (`margin-top: -22px`) et occupe y=63 à y=268.

### 6.2 Jetons de couleur

| Rôle | Valeur | Usage |
| :-- | :-- | :-- |
| Fond de page, bord | `#07090d` | Fond le plus éloigné |
| Fond de page, pic | `#141821` | Centre du dégradé, en haut |
| Fond de page, médian mesuré | `#071017` | Référence de la canvas |
| Panneau | `#0d1016` | Fond des cartes |
| Panneau, bas | `#0a0d12` | Bas des dégradés |
| Bordure | `#262b34` | Contours 1 px |
| Bordure interne | `#1a1e26` | Séparateurs de tableau |
| Bordure interne, logs | `#1c2028` | Séparateurs de journal |
| Or | `#e0a25a` | Accent, titres d'état |
| Or, dégradé | `#c98a3f` | Bouton primaire |
| Texte | `#e8e6e1` | Corps |
| Texte atténué | `#9aa0aa` | Libellés secondaires |
| Vert | `#2ecc71` | Démarré, « Système prêt » |
| Bleu | `#2d9bf0` | En cours, journal |
| Bleu, jauge | `#2d8fe6` → `#5cc4ff` | Remplissage des jauges |
| Violet | `#a04cf0` | Carte ECHOS |
| Cyan | `#1fa8e8` | Carte SYNE |
| Orange | `#f0902d` | Carte PRISM |

Les couleurs de texte viennent du prototype ; les kaléidoscopes de mesure sont bruités par le grain. Le PNG est plus sombre et plus saturé que le CSS, et il gagne.

### 6.3 Typographie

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
| Navigation | Inter | 14.5 px | 400 | — |

Les interlettrages larges des capitales sont la signature de l'image : ne pas les resserrer.

### 6.4 Rayons, bordures, espacements

| Élément | Rayon | Bordure |
| :-- | :-- | :-- |
| Grand panneau | 12 px | 1 px `#262b34` |
| Hero | 0 en haut-gauche, 12 en bas-droite | — |
| Carte de composant | 6 px | 1.5 px, couleur du composant |
| Bouton | 6 px | 1 px `#3a3f4a` |
| Sélecteur de mode | 8 px | 1 px `#262b34` |
| Pastille d'état | 5 à 14 px | 1 px, teinte à 25 % |
| Tableau | 8 px | 1 px `#262b34` |
| Jauge | 3 px | — |

Gouttière 17 px, entre blocs du main 15 px, marge interne de panneau 16 px.

### 6.5 Zones de l'accueil

| Zone | Bornes | Détail |
| :-- | :-- | :-- |
| Topbar | 0 → 1536, 85 px | Logo 34,14 en 62 × 56 ; « LIVEX » 121,22 ; « LAUNCHER » 119,54 ; séparateur ~279 ; cluster de droite ancré à 1517 |
| Sidebar | 16,85, 222 × 877 | Fond `#0d1016` → `#0a0c11` ; entrées de 51 px, gap icône 22 px, icône 26 × 26 ; pied ancré en bas, padding `0 20px 20px` |
| Hero | 255,63 → 1179,268 | 205 px de haut ; filet or x=279 ; « LIVEX » 319,125 ; deux phrases ancrées à 12 px du bas |
| Section COMPOSANTS | 255,282 → 1179,623 | Cartes SYNE 268/292, ECHOS 580/288, PRISM 887/280 ; gouttière 19 px ; pastille d'état à y=527 (26 px) ; boutons à y=577 (38 px) |
| Dernières expériences | 255,634 → 1179,962 | Tableau 270 → 1161 ; ligne de 33 px ; colonnes Nom 288/225, Date 514/193, Durée 707/152, Statut 859/200, Actions 1075 |
| Colonne droite | 1196, 321 | État du système 85→342 ; Ressources 357→553 ; Logs récents 568→960, seul panneau élastique ; gouttière 14 px |
| Footer | 0,976, 1536 × 48 | « LIVEX Launcher » 30,991 ; version 131,990 ; mode 190,991 ; « Système prêt » ancré à 1445 |

**Entrée de navigation sélectionnée** — trois signes cumulés, jamais la couleur seule : fond dégradé `#4a3822` → `#2a2119` à 80 %, filet gauche or de 3 px, texte blanc.

**Pastille d'état** — capsule de 26 px, rayon 14 px, pastille intérieure de 9 px : démarre en `rgba(30,60,45,.6)` avec texte vert et bordure verte à 25 % ; arrêté en gris translucide avec texte `#9da6b0`.

**Jauge de ressource** — 6 px de haut, rayon 3 px, fond `#2a2e37`, remplissage `#2d8fe6` → `#5cc4ff`, transition de largeur 0.8 s. Valeurs de la maquette : RAM 42 %, CPU 28 %, stockage 31 %.

### 6.6 États et interactions

| État | Déclencheur | Rendu attendu |
| :-- | :-- | :-- |
| Composant démarré | Cycle de vie | Pastille verte, bouton « Arrêter », PID affiché |
| Composant arrêté | Cycle de vie | Pastille grise, bouton « Démarrer », PID masqué |
| Démarrage refusé | Mode ne permettant pas PRISM | Entrée WARN avec la cause |
| Navigation | Clic sur une entrée | Une seule sélection, filet or à gauche |
| Jauges | Échantillonnage | Largeur animée sur 0.8 s, valeur textuelle mise à jour |
| Expérience en cours | Campagne active | Pastille bleue « En cours » |
| Système indisponible | Perte d'un composant | Pastille du footer au rouge, cause affichée |

Aucun changement d'état ne se signale par la couleur seule.

## 7. Principes visuels

| Principe | Application |
| :-- | :-- |
| L'état est visible en permanence | Colonne d'état et section COMPOSANTS toujours présentes |
| Une couleur par état | Vert, ambre, orange, rouge, gris, toujours avec un libellé |
| La couleur ne suffit jamais | Chaque état porte un texte |
| Densité d'outil | Information dense, sans espace superflu |
| Hiérarchie en trois niveaux | En-tête de vue, contenu, détail |
| Le décor ne porte jamais d'information | Halos, ombres et dégradés sont ambiants |
| Action destructive explicitée | Suppression, annulation et réinitialisation sont distinguées |
| Locus du verrouillage | Un cadenas avec son motif, à l'entrée du mode |

L'interface n'a aucun rendu temps réel : elle affiche des états et des progressions échantillonnées.

Deux formulations historiques ont été révisées après mesure de la maquette : les dégradés sont admis comme traitement de fond, jamais comme signal ; l'animation des jauges est une transition de valeur, pas une animation permanente.

## 8. États vides et cas limites

| Situation | Rendu attendu |
| :-- | :-- |
| Aucun composant installé | Explication et emplacement de recherche, pas une liste vide |
| Composant absent | Ligne présente, état **Absent**, emplacement attendu |
| Aucun profil enregistré | Profil par défaut proposé, liste des profils disponibles |
| Aucune campagne | Explication du mode, création en action principale |
| Paquet corrompu | Erreur de lecture explicite, aucune ouverture partielle |
| Campagne en cours | Bandeau persistant indiquant un paquet vivant |
| Composant en incidence | Bandeau d'alerte avec cause et action, non bloquant |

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

## 10. Fenêtres natives

Le Launcher est multi-fenêtre : consoles de composant et fenêtre d'analyse partagent sa composition et son cycle de vie (`adr/ADR-007-consoles-et-fenetre-analyse-natives.md`).

### 10.1 Consoles de logs, une par composant

| Règle | Comportement |
| :-- | :-- |
| Ouverture automatique | Chaque composant démarré ouvre sa console |
| Ouverture à la demande | Bouton « Console » sur la carte et dans Monitoring ; inactif si le composant est arrêté |
| Une fenêtre par instance | Rouvrir ramène au premier plan, sans doublon |
| Flux direct | Lecture toutes les 250 ms ; `stderr` en rouge, `stdout` en clair |
| Pause sans perte | La pause gèle l'affichage, pas la collecte |
| Filtres | Canaux `stdout` / `stderr` indépendants |
| Bornes | 5 000 lignes affichées, 2 000 par relevé, 20 000 conservées par instance |
| Aucune interprétation | Horodatage, canal, texte |
| Journaux | Bouton « Journaux » vers le dossier persistant de l'instance |
| Fermeture | Fermer la fenêtre principale arrête tout |

### 10.2 Fenêtre d'analyse

| Règle | Comportement |
| :-- | :-- |
| Déclencheur | Bouton dédié ; fenêtre indépendante, réductible, redimensionnable |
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
| Pilotage | Aucun : la fenêtre lit, elle ne commande pas |
| Vue web | Aucune webview, aucun navigateur embarqué, aucun secret en URL |

## 11. Localisation

| Élément | V0.1 |
| :-- | :-- |
| Langue de l'interface | Français, seule langue |
| Date et heure | Localisées, fuseau affiché |
| Nombres | Localisés, unité explicite |
| Textes des composants | Non traduits par le Launcher |
| Documentation | Français |

Aucune infrastructure de traduction n'est prévue en V0.1. Les chaînes sont centralisées pour qu'une deuxième langue s'ajoute sans refonte.

## 12. Écarts entre le PNG et le prototype HTML

Mesurés en rendant `maquettes/livex-launcher.html` à 1536 × 1024 dans Chrome headless, puis en comparant pixel à pixel.

| Écart | PNG | Prototype | Traitement |
| :-- | :-- | :-- | :-- |
| Hauteur du hero | 205 px | 185 px | PNG |
| Fond médian de la canvas | `#071017` | `#0d0f15` | PNG, plus sombre |
| Texture | Grain présent | Absente | PNG |
| Dégradé du footer | Ambre marqué | Presque neutre | PNG |

Le prototype est fidèle sur la structure — trois colonnes, gouttières, 85/48 px, hauteurs de panneaux — et faux sur le rendu. **Le PNG fait foi, pas le CSS.**

### 12.1 Ordre de reproduction

1. Grille et gouttières.
2. Bornes des zones : topbar 85, footer 48, corps 877.
3. Débordement du hero : 22 px vers le haut, arrondi asymétrique.
4. Palette : le fond en dégradé radial avant tout le reste.
5. Interlettrages des capitales Montserrat.
6. Pastilles et jauges : l'information d'état, jamais la décoration.
7. Grain, en dernier, et seulement s'il ne dégrade aucune lisibilité.

## 13. Points restés ouverts

- **Écrans non spécifiés.** Huit écrans sur neuf n'ont pas de coordonnées pixel. Monitoring et Documentation n'en ont aucune dans la maquette historique.
- **Variantes de composants.** SYNE réel/émulé est sélectionnable ; les manifestes réels ne déclarent pas de variantes UI/headless.
- **Panneau de mesures.** Forme et visibilité par défaut non tranchées. Voir `OBSERVABILITY.md` §10.
- **Journaux.** La navigation unifiée vers les journaux `stdout`/`stderr` de chaque run reste à spécifier.
- **Échelle de densité.** Aucun budget de lignes par vue n'est fixé.
- **Accessibilité et adaptativité.** Les exigences du §9 restent à vérifier sur l'application rendue.
- **Grain de fond.** Origine non établie : rendu, compression ou ajout en production. À décider s'il fait partie de l'identité visuelle.
- **Dégradé du footer.** Plus ambré dans le PNG que dans le prototype ; valeur cible non tranchée.
- **Redimensionnement.** Les largeurs fixes (222, 321, 134) supposent un seul gabarit ; le comportement sous 1280 px n'est pas spécifié.
- **Référence de production.** Le rendu du prototype ne correspond pas au PNG sur le fond, le hero et le grain : le PNG est retenu ici.

## 14. Références

- `VISION.md` — finalité, non-objectifs, égalité des modes
- `COMPONENTS.md` — états, causes, profils
- `OBSERVABILITY.md` — compte-rendus, alertes, métriques, niveaux L0 à L5
- `EXPERIMENTS.md` — campagnes, progression
- `INTEGRATION_CONTRACT.md` — contrat d'intégration des composants
- `adr/ADR-002-modes-analyse-et-immersion-de-poids-egal.md`
- `adr/ADR-003-analyse-propriete-de-echos.md`
- `adr/ADR-007-consoles-et-fenetre-analyse-natives.md`
- `maquettes/Interface futuriste du launcher LIVEX.png` — maquette de référence
- `maquettes/livex-launcher.html` — prototype, autoritaire pour le comportement
