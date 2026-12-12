# REV-66 — Dernières traces de la voie abandonnée retirées

**Date** : 12 décembre 2026
**Composant** : tout le dépôt (installateur, documentation, site, Launcher, monographie)
**Décision du propriétaire** : « rien de tout cela ne mérite de rester dans le dépôt », l'archive disque de Donovan existe.
**Statut** : [VÉRIFIÉ — suppressions faites, suites et préflight repassés ; la découpe des composants est expliquée, pas modifiée]

---

## 1. Ce qui a été supprimé

### Le stash

`stash@{0}` « On release/1.0.0: wip ldk » est **supprimé**. C'était le commit `12990c1` et **23 fichiers**, tous sous `prism/LDK/` et `prism/LDK_Package/` (un `.uplugin`, 13 fichiers de paquet, 9 fichiers de plugin, un `.cpp`, un `.h`, une icône).

```text
Dropped stash@{0} (12990c1ff1f41c2084343bc978e8d37233a345dd)
```

Après l'opération, `git stash list` ne rend qu'une entrée : `stash@{0}: On replace-main-with-develop: !!GitHub_Desktop<replace-main-with-develop>`. C'est une sauvegarde GitHub Desktop sans rapport avec la voie abandonnée ; elle reste. Aucun autre stash ne traîne.

**À savoir, sans détour** : `git stash drop` détache le commit, il ne l'efface pas. Les objets de `12990c1` restent dans le dépôt local comme objets non rattachés jusqu'au ramassage automatique (`gc.pruneExpire`, deux semaines par défaut). Un `git fsck` en compte 125, dont ce commit, et beaucoup sont antérieurs. Si l'effacement immédiat est voulu, il faut lancer un ramassage agressif — je ne l'ai pas fait, c'est une opération sans retour sur tout le dépôt.

### Le composant fictif `prism` et le scénario `PrismAbsent`

Le monde de démonstration de l'assistant ne propose plus ni l'un ni l'autre :

| Fichier | Ce qui part |
| :-- | :-- |
| `installer/Setup.Core/Simulation/DemoScenario.cs` | la valeur `PrismAbsent` |
| `installer/Setup.Core/Simulation/DemoWorld.cs` | le composant `prism`, le drapeau `prismAvailable`, le descripteur `Unavailable` devenu inutile ; la sélection par défaut ne garde que les obligatoires |
| `installer/Setup.App/CommandLine/AppOptions.cs` | les noms `prism`, `prism-absent`, `sans-prism` |
| `installer/Setup.App/ViewModels/WizardViewModel.cs` | le libellé, la propriété `IsDemoPrismAbsent`, la commande `prism` |
| `installer/Setup.App/MainWindow.axaml` | le bouton radio « PRISM indisponible » |
| `installer/Setup.App/Resources/Strings.resx`, `Strings.en.resx` | la ressource `demoScenarioPrism` |
| `installer/Setup.Tests.Unit/DistributionTests.cs` | les cas `prism` et `PrismAbsent` |
| `installer/Setup.Tests.App/CommandLineTests.cs`, `AppSessionTests.cs` | les cas `prism`, `sans-prism`, la sélection `prism` |

**Deux tests ne sont pas supprimés, ils sont réécrits** :

- `DistributionTests.Prism_Est_Selectionne_Par_Defaut` devient `Documentation_N_est_Pas_Selectionnee_Par_Defaut`, sur le facultatif qui reste.
- `PlanningTests.Retirer_Prism_Supprime_Ses_Fichiers...` devient `Retirer_Un_Composant_Facultatif_Supprime_Ses_Fichiers...`, sur un facultatif livrable construit dans le test : le manifeste de démonstration n'a plus de facultatif avec des fichiers.
- `InstallerEngineTests.Plan_Avertit_Sur_Un_Composant_Indisponible_Selectionne` **garde son objet** : il marque maintenant `docs` comme `unavailable` dans le manifeste. L'avertissement reste testé.

**Constat sur les scénarios équivalents** : `git grep -n "PrismAbsent\|prism-absent\|sans-prism"` sur le dépôt (hors REV-64) rend zéro. Le mot `unavailable` subsiste dans l'installateur, mais seulement comme **genre d'acquisition** prévu par le manifeste (`payload`, `bundled-archive`, `release-asset`, `unavailable`) : validateur, avertissements, plan de maintenance, code de sortie 6. Aucun scénario ni fixture ne suppose l'absence de PRISM.

### Les fichiers supprimés

**Treize fichiers**, dont **636 lignes de texte** :

| Fichier | Lignes |
| :-- | --: |
| `docs/monographie/07-prism/01-projet-unreal.md` | 118 |
| `docs/monographie/07-prism/02-plugin-ldk.md` | 113 |
| `site/src/content/actualites/prism-ldk-v0-1-0-kit-de-developpement-unreal.md` | 100 |
| `site/src/content/actualites/prism-unreal-et-plugin-prism-ldk.md` | 70 |
| `site/src/content/actualites/prism-rendu-et-consommation-des-contrats.md` | 62 |
| `site/src/content/actualites/monde-logique-et-representation-procedurale.md` | 50 |
| `site/src/content/actualites/prism-et-prism-ldk-deux-roles-une-frontiere.md` | 38 |
| `site/src/content/actualites/prism-1-0-0-rendu-et-prism-ldk.md` | 26 |
| `docs/assets/icons/prism-unreal-splash.svg` | 44 |
| `docs/governance/realignment/PRISM-ACCEPTANCE-2026-10.md` | 15 |
| `docs/launcher/maquettes/Interface futuriste du launcher LIVEX.png` | binaire |
| `docs/assets/icons/prism-unreal-splash.png`, `prism-LDK_splash.png` | binaires |

Deux de ces suppressions méritent une phrase :

- **La maquette PNG** portait en pixels un libellé qui nommait l'ancien moteur. On ne repeint pas une capture sans mentir : elle part. `maquettes/livex-launcher.html` devient la seule maquette de référence, et les trois pages qui la citaient (`docs/launcher/README.md`, `docs/launcher/USER_INTERFACE.md`, `launcher/README.md`) pointent maintenant dessus.
- **Les deux articles du site** « monde logique » et « rendu et consommation des contrats » ne sont pas nommés d'après la voie abandonnée, mais toute leur démonstration portait sur elle (Blueprints, NavMesh, PCG, faits mesurés sur le plugin). Ils partent aussi.

Au total : **174 fichiers modifiés, +744 / −1 794 lignes**, suppressions comprises.

## 2. Le compte final des mentions

Commande lancée, à la racine du dépôt :

```bash
git grep -inE "unreal|epic ?games|epicgames|prism[-_]?ldk|LicenseRef-EpicGames|\bLDK\b"
```

Résultat : **51 lignes dans 3 fichiers**, tous des traces datées du retrait : le journal et le rapport que le propriétaire a désignés, plus ce rapport-ci qui doit nommer les fichiers supprimés.

| Fichier | Lignes | Statut |
| :-- | --: | :-- |
| `CHANGELOG.md` | 13 | le récit daté du retrait |
| `docs/reviews/REV-64-RETRAIT-UNREAL-LDK-2026-12-12.md` | 26 | le rapport daté du retrait |
| `docs/reviews/REV-66-PURGE-DERNIERES-TRACES-2026-12-12.md` | 12 | ce rapport : noms des fichiers supprimés, nom du stash, commande de recherche |

Hors ces trois traces, **zéro ligne** : le contrôle ci-dessous exclut les trois fichiers et rend 0.

```bash
git grep -inE "unreal|epic ?games|prism[-_]?ldk|\bLDK\b" \
    -- ':!CHANGELOG.md' ':!docs/reviews/REV-6*' | wc -l
```

**Zéro occurrence** dans `LICENSE`, `NOTICE`, `THIRD-PARTY-NOTICES.md`, `CITATION.cff`, les `README`, la documentation, le site et les métadonnées de composants. Contrôle des **noms de fichiers** : `git ls-files | grep -iE "unreal|ldk"` ne rend que le rapport REV-64.

## 3. Les sept composants de l'installateur

`installer/build/components.json` déclare sept entrées. Voici ce qu'elles sont, ce qu'elles livrent, d'où elles viennent et ce que l'installateur en fait.

| # | Identifiant | Version | Rôle réel | Livré comment | Manifeste | Installateur |
| :-- | :-- | :-- | :-- | :-- | :-- | :-- |
| 1 | `launcher` | 0.1.0 | Point d'entrée : orchestration et interface | Application Avalonia compilée, de `launcher/` | Aucun | Obligatoire, `core/launcher`, fichiers légaux exclus (ils viennent avec `resources`) |
| 2 | `syne` | 0.19.0 | Moteur de simulation, mode headless | `Simulation.Console` par runtime | `syne/component.json` (points de contrôle et d'observation, capacités) | Obligatoire, `components/syne` |
| 3 | `echos` | 0.1.0 | Observation et analyse | Lanceur de script + runtime Python | `echos/component.json` (consomme le flux de `prism-host`, en facultatif) | Obligatoire, `components/echos`, `requires: syne` |
| 4 | `prism-host` | 2.0.0-preview.1 | Autorité du monde V2 : préparation, ticks, flux de lecture, API de contrôle | `prism-host` compilé, de `prism/Prism.Host` | `prism/component.json` | Facultatif, `components/prism-host`, `requires: prism-content` |
| 5 | `prism-viewer` | 2.0.0-preview.1 | Client de lecture et rendu 3D | `Prism.Viewer` compilé + ses actifs, de `prism/Prism.Viewer` | `prism/viewer.component.json`, copié en `component.json` au staging | Facultatif, `components/prism-viewer`, `requires: prism-host` |
| 6 | `prism-content` | 0.1.0 | Pack de contenu minimal : recettes, gabarits, matériaux, croissance | Dossier de données `prism/content/minimal` | Aucun | Facultatif, `components/prism-content` |
| 7 | `resources` | 1.0.0 | Icônes et ressources partagées, `LICENSE` et `NOTICE` | `installer/build/assets` | Aucun | **Obligatoire**, `assets` |

**Est-ce que la découpe est vraie ?** Oui, pour l'essentiel. Les sept entrées ne sont pas sept fonctionnalités : ce sont **quatre unités de produit** et leur infrastructure.

- Quatre unités que l'utilisateur reconnaît : **Launcher, SYNE, ECHOS, PRISM**. C'est la liste que Donovan attend.
- PRISM se livre en **trois pièces réellement séparées** : un hôte natif qui tourne sans interface, un viewer natif qui tourne sans hôte (il rend un flux enregistré), et un **pack de données** de version distincte (0.1.0 contre 2.0.0-preview.1), requis par l'hôte et lu par le viewer. Trois processus et une donnée ne se rangent pas dans une seule entrée : le hôte démarre sans le viewer, le viewer s'installe sans contenu.
- `resources` n'est pas un composant du produit : c'est l'**infrastructure partagée** (icônes, `LICENSE`, `NOTICE`). Il est obligatoire et installé dans `assets`. Le séparer évite de dupliquer les fichiers légaux dans chaque composant — c'est déjà ce que fait la distribution : les fichiers légaux sont exclus du composant `launcher`.
- Les dépendances sont **réellement contrôlées** par l'installateur : `requires` est validé et un composant dont une dépendance manque est refusé (`InstallerEngine` lignes 237-239, 367, 392).

**Deux choses ne vont pas, et je ne les ai pas changées** :

1. **Le monde de démonstration est une troisième liste.** L'assistant déroule un manifeste fictif (`DemoWorld`) qui n'a jamais décrit la même chose que `components.json` : il a `contracts` et `docs`, qui ne sont pas des composants livrés, et il n'a ni `prism-host`, ni `prism-viewer`, ni `prism-content`. Après le retrait du `prism` fictif, il passe de 7 à **6 entrées** et **ne montre plus PRISM du tout** — alors que PRISM est une brique du produit. C'est l'écart le plus gênant que cette pièce a mis au jour.
2. **Le préflight ne vérifie pas la vraie liste.** `installer/Setup.App -- --check` annonce « manifest: 6 composants » et précise « monde fictif : aucun contrôle réel n'a été effectué ». Le « 7 composants » que j'ai rapporté dans REV-64 et REV-65 était donc **celui du monde fictif**, qui valait 7 par coïncidence avant le retrait du `prism` fictif. Le seul contrôle réel des 7 entrées est `scripts/release/check_versions.py`, qui passe.

**Conclusion.** La découpe en sept est juste : elle suit les binaires et les données tels qu'ils sont compilés et lancés, pas une idéologie de découpage. Ce qu'il faudrait faire, et qui reste à décider :

- **Aligner le monde de démonstration sur la liste réelle** — même sept entrées, mêmes noms, et une seule fiction : les fichiers et les empreintes. Sinon l'assistant montre un produit qui n'existe pas.
- **Faire vérifier la vraie liste par le préflight** : lire `installer/build/components.json` et ses manifestes, et garder le monde fictif pour la démonstration de l'interface seulement.
- Facultatif : renommer `resources` en « socle légal et ressources » dans les textes, pour qu'on ne le lise pas comme un composant choisi.

Je n'ai touché à aucune de ces trois choses : c'est une décision de propriétaire, pas un correctif.

## 4. Le site

Six articles supprimés, mentions retirées des sept autres, des dix-neuf pages `.astro` bilingues, de `monograph.ts` et de `llms.txt`. Le bandeau daté ajouté lors du retrait disparaît partout : le site ne raconte plus ce retrait.

```bash
cd site && npm run build
```

Code **0** ; **87 pages** indexées (93 avant), sitemap à **88 URL** (94 avant). Aucun lien mort vers un article supprimé. Le champ `notice` reste déclaré dans `site/src/content.config.ts` et plus aucun article ne l'utilise : c'est une configuration, je n'y ai pas touché.

## 5. Contrôles

| Contrôle | Résultat |
| :-- | :-- |
| Suite PRISM | **588** réussis, 0 échec |
| Suite SYNE | **879** réussis (643 + 236), 0 échec |
| Tests du Launcher | **238** réussis (182 + 20 + 36 dont 4 ignorés), 0 échec |
| Tests de l'installateur | **115** réussis (70 + 7 + 32 + 6), 0 échec |
| Préflight installateur | `PREFLIGHT_OK`, `manifest: 6 composants` (monde fictif, voir § 3) |
| Versions des composants | `check_versions.py` code 0 |
| Build du site | code 0, 87 pages, 88 URL |
| Garde-fou doc | code 0, « Aucun écart bloquant », **250 dettes** (252 avant) |

**Deux tests de l'installateur ont cassé avec la suppression, et je les ai réparés, pas désactivés** : ils lisaient le composant `prism` fictif (`MaintenancePlannerTests`, `UnattendedResponsesTests`). Voir § 1.

## 6. Ce qui reste ouvert

1. **Le monde de démonstration** ne décrit pas la liste réelle des composants (§ 3).
2. **Le préflight** valide le monde fictif, pas le manifeste livré (§ 3).
3. **Le ramassage des objets non rattachés** n'a pas été lancé : le commit du stash reste récupérable localement pendant la fenêtre de rétention de git (§ 1).
4. `scripts/g6-viewer-session.py` et la preuve G6 restent en l'état ; la recette d'installation sur machine propre n'est toujours pas faite.
