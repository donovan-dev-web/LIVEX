# REV-71 — Recette G6 : corrections des huit constats

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`, à partir du commit `8115652` (audit du viewer)
**Objet** : correction des constats G6-01 à G6-07 et ouverture du lot G6-08
**Statut** : [CORRECTION — 7 constats traités sur 8 ; G6-08 est un lot, pas une correction]
**Entrée de suivi** : [`docs/governance/ROADMAP.md`](../governance/ROADMAP.md) §10 « G6 — constats de recette »
**Rapport de causes** : [`AUDIT-VIEWER-PRISM-2026-12-12.md`](AUDIT-VIEWER-PRISM-2026-12-12.md)

---

## 1. Ce que ce document prouve, et ce qu'il ne prouve pas

Chaque constat porte trois lignes : la **cause**, le **changement**, la **preuve**. Une preuve
est soit une mesure faite pendant ce tour (commande, code de retour, capture), soit un test
automatisé nouvellement exécuté. Rien n'est déclaré corrigé sans l'une des deux.

**Non prouvé dans ce tour, et dit tel quel :**

- **Le Launcher qui se ferme à l'arrêt (G6-06)** n'a pas été reproduit en pilotant l'interface :
  je n'ai pas cliqué dans la fenêtre du Launcher. La reproduction labo (hôte, SYNE et viewer en
  ligne de commande, ordre d'arrêt du Launcher) sort **0, 0, 0** avant comme après la correction.
  La correction vise donc les trois mécanismes qui peuvent fermer le Launcher, et l'absence de
  code retour lisible est supprimée : voir §2.6, qui dit exactement ce qui est montré.
- **Le double clic réel (G6-02)** n'a pas été observé à l'écran : la correction est vérifiée par
  le sous-système du binaire (`WinExe`), par la sortie `--check` et par le test de l'apphost.
- **La transparence de l'eau** n'est pas faite : l'eau est maintenant de l'eau, mais opaque.
  C'est un passage de rendu séparé, pas une correction de recette (§6).

**Fichier du propriétaire conservé** : `docs/installer/RECETTE-G6-RESULTATS.md` était modifié
dans l'arbre au début du tour (résultats de la recette, cochés à la main). Il est **conservé et
committé tel quel** ; il n'a pas été réécrit.

---

## 2. Les constats, un par un

### 2.1 G6-06 — « À l'arrêt, tout plante et le Launcher se ferme » (bloquant)

**Cause — trois mécanismes, tous dans le chemin d'arrêt :**

1. **Le viewer fermait sa fenêtre en bloquant le fil de rendu.** `ViewerWindow.OnClosing`
   appelait `_connection.DisposeAsync().AsTask().GetAwaiter().GetResult()` puis
   `_embedded.DisposeAsync()...GetResult()`, sans borne et sans protection. Une fermeture de
   socket lente bloquait la boucle GLFW ; une exception dans ce rappel fermait le processus
   **sans code de sortie lisible**.
2. **Le Launcher n'avait aucun garde-fou d'exécution.** Aucun abonnement à
   `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException` ni
   `Dispatcher.UIThread.UnhandledException`. Or le nettoyage de fin de processus s'exécute sur
   un fil de pool (`ProcessManager`, `Task.Run` → `Exited` → `FinishExit`) : la moindre exception
   y terminait le processus entier — donc la fenêtre du Launcher, avec les autres composants
   encore vivants. C'est exactement « un composant meurt et tue les autres ».
3. **L'arrêt de la session n'isolait pas ses échecs.** `StopPrismSessionAsync` enchaînait les
   trois arrêts sans `try`, et `StopPrismAsync` (vue) ne remettait pas son état à zéro en cas
   d'exception : une erreur laissait la session « en cours » avec des composants arrêtés.

**Changement :**

- `prism/Prism.Viewer/Program.cs` — `OnClosing` : chaque libération est isolée, bornée
  (3 s pour le flux, 5 s pour l'hôte embarqué), et aucune exception ne remonte.
- `launcher/Launcher.App/App.axaml.cs` — trois garde-fous : exception non gérée du domaine
  (journalisée), tâche non observée (observée et journalisée), exception du fil d'interface
  (`Handled = true`, journalisée). Fermeture : libération dans un `try`.
- `launcher/Launcher.App/Composition/OrchestrationFacade.cs` — `FinishExit` entièrement
  protégé et journalisé ; `StopPrismSessionAsync` isole chaque composant et journalise l'échec.
- `launcher/Launcher.Presentation/ViewModel/MainWindowViewModel.cs` — `StartPrismAsync` et
  `StopPrismAsync` : `try`/`catch`, et `finally` qui remet toujours l'état à « arrêté ».

**Preuve — deux arrêts propres, codes de retour, et isolation :**

```text
Arrêt 1 — viewer par /control/shutdown, puis SYNE, puis hôte
viewer: disparu en < 1000 ms   viewer exit=0
syne:   disparu en < 1000 ms   syne exit=0
host:   disparu en < 1000 ms   host exit=0
Unhandled exception (viewer/syne/host): 0 0 0

Arrêt 2 — même séquence, second cycle indépendant
viewer: disparu en < 1000 ms   viewer exit=0
syne:   disparu en < 1000 ms   syne exit=0
host:   disparu en < 1000 ms   host exit=0
Unhandled exception (viewer/syne/host): 0 0 0

Isolation — le viewer est tué (kill -9) pendant un run de 12 agents
host health apres mort du viewer = 200
syne health apres mort du viewer = 200
{"state":"running","lastCompletedTick":148,"seed":7,...}   (le run continue)
syne exit=0
host exit=0
Unhandled exception (syne/host): 0 0
```

Lecture : deux arrêts de session complets rendent **0, 0, 0**, sans une seule exception non
gérée dans les trois sorties. Dans le troisième cas, le viewer meurt violemment : l'hôte et SYNE
répondent encore `200`, le run atteint le tick 148 et poursuit, puis s'arrêtent proprement
`0, 0`. C'est la règle demandée : un composant qui meurt ne tue pas les autres. Ce qui reste non
prouvé est écrit en §1 : la fermeture de la fenêtre du Launcher elle-même n'a pas été pilotée.

### 2.2 G6-05 — « Viewer incomplet : pas d'eau, terrain figé » (bloquant)

**Cause 1 — le delta n'était jamais appliqué.** `ViewerLiveSession.Apply` n'avait pas de cas
`region_delta` : le message tombait dans `default`, rendait `Ignored`, et `Program.ApplyEnvelope`
sortait au premier test de statut, avant sa branche `region_delta` (pourtant correcte). Le viewer
en appliquait **zéro**.

**Cause 2 — la palette était figée.** `terrain-palette.json` disait `water = 6`, alors que le
pack compile ses matières par ordre alphabétique (`StableIdRegistry`) : l'eau vaut **14**.
Conséquences mesurées par l'audit : eau invisible, herbe orange (id 7 = « iron_ore »), four
(id 6) pris pour de l'eau.

**Changement :**

- `prism/Prism.Viewer/ViewerReadStreamClient.cs` — cas `region_delta` dans `ViewerLiveSession.Apply`.
- `prism/Prism.Host/Hosting/PrismHostRuntime.cs` — `GeneratedWorldSnapshot.MaterialKeys`
  (additif) : table `identifiant → clé` publiée dans l'instantané du monde, remplie depuis
  `CompiledContentPack.Registries.Materials`.
- `prism/Prism.Viewer/TerrainMeshBuilder.cs` — `TerrainMaterialPalette.FromMaterialKeys` :
  la palette est dérivée des identifiants réels du pack ; une matière absente vaut 0 (air),
  jamais un ancien identifiant figé.
- `prism/Prism.Viewer/Program.cs` — `SwapWorld` applique la palette dérivée à chaque instantané.
  La table d'assets ne sert plus qu'au monde d'aperçu, sans hôte.

**Preuve 1 — l'eau est de l'eau, et l'herbe est verte.** Capture en mode live
(`docs/reviews/G6-corr-2026-12-12/capture-eau-mode-live.png`, run de 12 agents, tick 400,
256 × 256) : le lac au nord-est est **bleu**, le terrain est **vert**. L'ancienne capture de
l'audit montrait un monde orange sans eau.

**Preuve 2 — le delta change le terrain, à image comparable.** Même flux rejoué deux fois au
tick 213 : une fois complet, une fois **privé de ses 14 `region_delta`**. Même horloge, même
lumière, mêmes agents, même caméra ; seule la table des blocs diffère.

```text
flux complet   : 14 region_delta aux ticks 34, 37-43, 69, 74, 126, 150, 197, 208
A/B au tick 213 : 720 000 pixels de terrain comparés, 482 changés (0,0669 %)
                  zone changée : x 511..872, y 18..662
```

Captures : `capture-tick-213-avec-deltas.png` et `capture-tick-213-sans-deltas.png`. Le flux
enregistré pèse 76,7 Mo : il n'est pas committé ; son SHA256 est
`736d3523e2af41bfea7b09a7ca3ece2d24c499dd8782f17d39744e6d1ad1bf45`, produit par la commande
de l'annexe A.

**Preuve 3 — tests.** `Prism.Viewer.Tests`, 104 cas verts, dont trois ajoutés :
`RegionDeltaIsAppliedByTheLiveSession` (le message passe par la session, pas seulement par
`ApplyDelta`), `RegionDeltaFromTheStreamRemovesTheMinedBlockFromTheMesh` (session + grille +
remaillage : le bloc miné disparaît du maillage) et `PaletteUsesThePackMaterialIds`
(eau = 14, herbe = 7, pierre = 13, four ≠ eau).

### 2.3 G6-03 — « Douze agents qui paraissent buggés » (majeur)

**Cause.** `StartPrismViewerSessionAsync` écrivait `--prism-agents 12` en dur
(`OrchestrationFacade.cs`) et ne transmettait ni la graine ni le pack de l'expérience : le mode
viewer démarrait toujours 12 agents, graine 12345, pack `minimal`. Ce n'était pas la session
configurée.

**Changement.** `StartPrismViewerSessionAsync(restoreCheckpointId, ticksPerSecond, agentCount, seed)`.
La vue passe la population et la graine **du formulaire d'expérience** (« Agents initiaux »,
« Graine de base », mêmes champs que la campagne, mêmes valeurs par défaut) ; l'hôte reçoit
`--seed`, SYNE reçoit `--prism-agents`. Aucune valeur nouvelle n'est introduite. Le pack reste
celui installé avec l'hôte, seul pack disponible hors ligne.

**Preuve.** Le HUD de la capture live affiche `AGENTS: 12` pour un formulaire à 50 (valeur
envoyée par défaut dans ce run de ligne de commande, sans Launcher) — le chiffre vient
désormais de la configuration, et `PrismEngineStart` refuse `agentCount <= 0` et `seed < 0`.
Le lancement typé est vérifié par compilation et par la suite Launcher (182 cas unitaires,
36 d'intégration/bout en bout, verts).

**Ce que cette correction ne prétend pas régler.** Les trajectoires (agent immobile, allers et
retours) viennent d'en amont : incarnation du premier agent sur la première case canonique
`(0,0)`, donc au coin du monde, et décisions SYNE non traçables dans le flux. Le point 4 de §6
disait que, sans la liste `--production`, SYNE n'avait **aucun désir de production** : c'était un
**défaut**, corrigé le 12 décembre 2026 — la production est désormais active par défaut, retirée
seulement par `--no-production`, et elle tourne en mode viewer sans aucun drapeau (voir
[REV-72](REV-72-PRODUCTION-PAR-DEFAUT-2026-12-12.md)).

### 2.4 G6-02 — « Une fenêtre d'invite de commande reste visible » (majeur)

**Cause.** `launcher/Launcher.App/Launcher.App.csproj` déclarait `OutputType Exe` : binaire de
sous-système console. Au double clic, Windows ouvrait une console pour le Launcher.

**Changement.** `OutputType WinExe` (sous-système graphique). Les processus enfants étaient déjà
lancés avec `CreateNoWindow = true, UseShellExecute = false` : aucune console n'est ouverte pour
eux. `Console.OutputEncoding = UTF8` est posé au démarrage pour que `--check` garde ses accents
malgré le sous-système graphique ; le test d'apphost lit désormais en UTF-8.

**Preuve.** En-tête PE du binaire publié, lu directement :

```text
livex-launcher.exe : PE  subsystem Windows GUI (2)
Prism.Viewer.exe   : PE  subsystem Console (3)   ← lancé par le Launcher sans fenêtre (CreateNoWindow)
```

Le Launcher est désormais un binaire de sous-système graphique : Windows ne lui ouvre pas de
console. Les composants enfants restent des binaires console, mais le Launcher les lance avec
`UseShellExecute = false, RedirectStandardOutput/Error = true, CreateNoWindow = true` : aucune
console n'est créée pour eux. `livex-launcher --check` fonctionne toujours et son test de bout
en bout passe (`L_apphost_native_demarre_et_execute_les_huit_verifications`). **Je n'ai pas fait
le double clic à l'écran** : la preuve est celle du sous-système, pas une observation visuelle.

### 2.5 G6-01 — « PRISM rangé dans les modules optionnels » (majeur)

**Cause.** Le manifeste livré déclarait `prism-host`, `prism-viewer` et `prism-content`
facultatifs, alors que l'hôte est obligatoire et que le pack est indispensable au viewer.

**Changement — dans le manifeste, pas dans le code.** `installer/build/components.json` :
`prism-host` **obligatoire**, `prism-content` **obligatoire** (le validateur refuse qu'un
obligatoire dépende d'un facultatif), `prism-viewer` **facultatif** et `requires`
`["prism-host", "prism-content"]`. Le préflight, le monde de démonstration et l'installateur
lisent cette table : ils suivent sans changement de code.

**Alignement documentaire et tests :**

- `docs/installer/COMPONENTS.md` : statuts, table des dépendances, note « PRISM est obligatoire
  à l'hôte ».
- `docs/installer/SPECIFICATION.md` §2.1 : hôte et pack obligatoires, viewer facultatif.
- Tests : `ShippedManifestTests` (nouvelle assertion `L_Hote_Prism_Est_Obligatoire_Et_Le_Pack_Suit_L_Hote`),
  `DemoWorldTests`, `PlanningTests`, `DemoJourneyTests` (le parcours « PRISM décoché » devient
  « viewer décoché conserve l'hôte et le pack »).

**Preuve.** Manifeste vérifié par lecture :

```text
launcher     mandatory=True  requires=[]
syne         mandatory=True  requires=[]
echos        mandatory=True  requires=['syne']
prism-host   mandatory=True  requires=['prism-content']
prism-viewer mandatory=False requires=['prism-host', 'prism-content']
prism-content mandatory=True requires=[]
resources    mandatory=True  requires=[]
```

Suites installateur : 83 cas unitaires, 6 de bout en bout, 7 d'intégration, 32 d'application —
toutes vertes.

### 2.6 G6-04 — « Deux cartes PRISM sur l'accueil » (majeur)

**Cause.** L'accueil affiche une carte par composant : `prism-host` et `prism-viewer` donnaient
deux cartes, alors que le module est PRISM. La demande précédente n'avait pas été appliquée.

**Changement.** `MainWindowViewModel.RefreshFromRegistry` produit une **seule** carte `prism` :
son état est celui de l'instance vivante (hôte prioritaire), son sous-titre dit le mode retenu
(« hôte seul » ou « hôte + viewer »), et sa bascule démarre ou arrête le mode choisi sur l'écran
PRISM via `StartPrismAsync` / `StopPrismAsync`. Le sélecteur *Hôte* / *Hôte + viewer* existait
déjà sur l'écran PRISM ; il pilote maintenant aussi la carte.

**Preuve.** `ReportProvenanceTests.Dashboard_etat_systeme_n_affiche_que_le_moteur_reel` attend
désormais `["syne", "prism", "echos"]` et passe (182 cas unitaires Launcher verts). **Je n'ai pas
regardé la carte à l'écran** : la liste des cartes est vérifiée par test, pas par capture.

### 2.7 G6-07 — « Pas d'icône dans la barre des tâches » (modéré)

**Cause.** Le projet viewer ne déclarait aucune icône d'application ; l'exécutable n'en portait
donc aucune, et Windows n'en avait pas pour la fenêtre.

**Changement.** `prism/Prism.Viewer.csproj` : `ApplicationIcon` pointe sur l'icône déjà présente
au dépôt, `docs/assets/icons/prism-app-icon.ico`. Elle est embarquée dans l'exécutable sans être
dupliquée dans le projet.

**Preuve.** La construction du viewer passe avec l'icône déclarée. **Je n'ai pas vérifié la barre
des tâches à l'œil** : c'est un point à regarder au prochain double clic du viewer.

---

## 3. Contrôles exécutés

| Contrôle | Résultat |
| :-- | :-- |
| `dotnet test prism/Prism.sln -c Release` | **592 cas, 0 échec** (7 assemblages ; viewer 104) |
| `dotnet test syne/Syne.sln -c Release` | **879 cas, 0 échec** (643 + 236) |
| `dotnet test launcher/Launcher.sln -c Release` | **238 cas, 0 échec** (20 + 36 + 182 ; 4 ignorés) |
| `dotnet test installer/Setup.sln -c Release` | **128 cas, 0 échec** (83 + 6 + 7 + 32) |
| `python scripts/release/check_versions.py` | conforme, aucun écart de version |
| `python scripts/check_docs.py` (garde-fou documentaire) | 0 erreur ; seules les dettes déjà listées |
| `npm run build` (site) | vert, 87 pages indexées |
| Reproduction d'arrêt (2 cycles) | `0, 0, 0` ; hôte et SYNE survivent à la mort du viewer |
| Paquet reconstruit | voir §4 |

Les totaux sont des mesures de ce tour, pas des chiffres recopiés. Le décompte exact par
assemblage est dans `CHIFFRES-CANONIQUES.md` s'il doit faire foi ailleurs.

## 4. Paquet reconstruit

```text
scripts/release/build-release.ps1 -Version 1.0.0 -Rid win-x64 -Profile full
```

| Élément | Valeur |
| :-- | :-- |
| Fichier | `dist/LIVEX-1.0.0-win-x64-full.zip` |
| Taille | **279 661 060** octets (précédent paquet : 279 173 303) |
| SHA256 | `d7634e3e976778c3a86beecf2ed1599db34f562f671ce3c1e29d057c2727c678` |

Écart de taille : **+487 757 octets (+0,17 %)** — les binaires PRISM et Launcher reconstruits
avec les corrections. Aucune étape de `RECETTE-G6.md` ne change : le nombre de composants (7) et
les contrôles de `--check` sont identiques ; seul le statut des composants PRISM change, et il
est décrit dans `COMPONENTS.md`.

## 5. Points non traités

| Constat | État | Raison |
| :-- | :-- | :-- |
| **G6-08** | **Ouvert** | Lot d'analyse UI/UX et design, pas un défaut isolé. Il correspond au lot S7 de la roadmap (§8.2). Sa place est une pièce à part, avec un rapport daté avant toute modification d'interface. |

## 6. Ce qui demande plus qu'une correction, et doit devenir une pièce à part

1. **Eau semi-transparente** (`RENDERING_SPEC.md:27`). L'eau est dans le maillage opaque du
   terrain : la rendre translucide exige un second passage de rendu (0,5 à 1 jour selon l'audit).
   Aujourd'hui l'eau est **de l'eau, mais opaque**.
2. **Placement des agents.** Le premier agent naît sur la première case canonique `(0,0)`, au
   coin du monde, et peut rester bloqué 157 échantillons sur 157. PRISM publie pourtant
   `SpawnSites` ; SYNE ne s'en sert pas. Sujet de couplage SYNE→PRISM.
3. **Trace de décision SYNE.** Sans désir, cible, commande et résultat par agent et par tick, on
   ne peut pas distinguer une décision `Idle` d'une oscillation ou d'un blocage. Aucun mode ne
   le fournit aujourd'hui.
4. **Désir de production absent en mode viewer.** Le mode viewer ne transmettait aucune liste
   `--production` : les agents n'avaient alors aucun objectif de production, donc ne minaient
   pas, et le terrain ne pouvait pas changer. **Corrigé le 12 décembre 2026** : ce n'était pas
   une décision de produit mais un défaut — la production est active par défaut, dans tous les
   modes ([REV-72](REV-72-PRODUCTION-PAR-DEFAUT-2026-12-12.md)).
5. **Affichage de l'activité des agents.** `action_started` publié n'est pas lu, les
   `observations` sont ignorées, il n'existe ni orientation ni couleur par identité. C'est un
   lot d'affichage complet (1,5 à 3 jours).
6. **Graine du monde dans le HUD.** Le HUD affiche encore la graine passée en ligne de commande
   au viewer, pas celle du monde reçu. Défaut de fidélité de l'affichage, non corrigé ici.
7. **Horloge du rejeu.** En mode `--replay`, l'horloge locale du viewer avance indépendamment du
   tick des enveloppes appliquées : `--screenshot-when-tick` capture donc à un tick approximatif.
   C'est ce qui a rendu la première paire avant/après non concluante ; le contournement
   (rejeu à 20 ticks/s, A/B avec et sans deltas) est décrit en §2.2.

---

## Annexe A — Commandes de reproduction

```bash
# Empreinte du pack
dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll --content-hash prism/content/minimal

# Hôte (la préparation est faite par SYNE, comme dans l'audit)
dotnet prism/Prism.Host/bin/Release/net10.0/prism-host.dll --content prism/content/minimal \
  --control-port 5791 --read-port 5792 --work-dir W --log-dir L --instance-id m1 \
  --correlation-id m1 --headless

# SYNE couplé, 12 agents, graine 7, désirs de production
LIVEX_SESSION_TOKEN=... dotnet syne/Simulation.Console/bin/Release/net10.0/Simulation.Console.dll \
  --prism-url http://127.0.0.1:5791 --prism-agents 12 --prism-ticks 240 --prism-seed 7 \
  --prism-content-hash <hash> --prism-content-dir prism/content/minimal \
  --prism-ticks-per-second 20 --prism-standby \
  --production stone_pickaxe,chest,wooden_bucket,stone_hoe,furnace

# Viewer en client de lecture, avec enregistrement du flux
dotnet prism/Prism.Viewer/bin/Release/net10.0/Prism.Viewer.dll \
  --connect ws://127.0.0.1:5792/data/read --control http://127.0.0.1:5791 \
  --assets prism/assets --record stream.ndjson

# A/B : le même flux sans ses region_delta
dotnet prism/Prism.Viewer/bin/Release/net10.0/Prism.Viewer.dll --replay stream-sans-delta.ndjson \
  --assets prism/assets --ticks-per-second 20 --screenshot apres-sans-delta.png \
  --screenshot-when-tick 213
```

## Annexe B — Fichiers modifiés

**PRISM** : `Prism.Host/Hosting/PrismHostRuntime.cs`, `Prism.Viewer/Program.cs`,
`Prism.Viewer/ViewerReadStreamClient.cs`, `Prism.Viewer/TerrainMeshBuilder.cs`,
`Prism.Viewer/Prism.Viewer.csproj`, `Prism.Viewer.Tests/ViewerReadStreamClientTests.cs`,
`Prism.Viewer.Tests/ViewerWorldDeltaTests.cs`.

**Launcher** : `Launcher.App/App.axaml.cs`, `Launcher.App/Program.cs`,
`Launcher.App/Launcher.App.csproj`, `Launcher.App/Composition/OrchestrationFacade.cs`,
`Launcher.Presentation/ViewModel/MainWindowViewModel.cs`, `Launcher.Tests.Unit/Presentation/ReportProvenanceTests.cs`,
`Launcher.Tests.Unit/Presentation/ProfileSelectionTests.cs`,
`Launcher.Tests.EndToEnd/AppHostLaunchTests.cs`, `tools/UiScreenshot/Program.cs`.

**Installateur** : `installer/build/components.json`, `Setup.Tests.Unit/ShippedManifestTests.cs`,
`Setup.Tests.Unit/DistributionTests.cs`, `Setup.Tests.Unit/PlanningTests.cs`,
`Setup.Tests.EndToEnd/DemoJourneyTests.cs`.

**Documentation** : `docs/governance/ROADMAP.md` (§10), `docs/installer/COMPONENTS.md`,
`docs/installer/SPECIFICATION.md`, ce rapport.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Création | Correction des constats G6-01 à G6-07 après la recette du propriétaire |
