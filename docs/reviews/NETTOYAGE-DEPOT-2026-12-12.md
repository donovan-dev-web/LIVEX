# Nettoyage du dépôt — inventaire puis suppression

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2` — aucune PR
**Contexte** : préparation de la publication de la V2. Chaque élément conservé doit se justifier
vis-à-vis de la V2 ; chaque suppression ci-dessous s'appuie sur une recherche, jamais sur une
impression de vétusté.

---

## 1. Résultat en une ligne

**Rien n'a été supprimé côté suivi par git, et c'est le résultat de la recherche, pas un abandon :** le
dépôt ne contient aucun artefact de build suivi, aucune sauvegarde, aucune page en double, aucun test
mort. **Le vrai poids mort était local et non suivi : 8,86 Go de sorties de compilation, de caches et
de staging de publication, supprimés** (544 dossiers). Un ajout de `.gitignore` ferme trois trous que
seul le gitignore global de la machine du propriétaire couvrait.

## 2. Preuves après nettoyage

Tout est mesuré sur l'arbre nettoyé, `bin/` et `obj/` supprimés :

| Contrôle | Commande | Résultat |
| :-- | :-- | :-- |
| Reconstruction depuis zéro, PRISM | `dotnet build prism/Prism.sln -c Release` | code 0 |
| Reconstruction depuis zéro, SYNE | `dotnet build syne/Syne.sln -c Release` | code 0 |
| Reconstruction depuis zéro, Launcher | `dotnet build launcher/Launcher.sln -c Release` | code 0 |
| Reconstruction depuis zéro, Installer | `dotnet build installer/Setup.sln -c Release` | code 0 |
| Suite PRISM | `dotnet test prism/Prism.sln -c Release` | **582/582** (9 + 25 + 266 + 100 + 63 + 24 + 95) |
| Suite SYNE | `dotnet test syne/Syne.sln -c Release` | **879/879** (643 + 236) |
| Garde-fou documentaire | `python scripts/check_docs.py` | `Aucun écart bloquant. 255 dette(s) signalée(s) hors pages normatives.` code 0 |

Aucune suppression n'a cassé la compilation ni une suite : les quatre solutions se reconstruisent
depuis un arbre sans `bin` ni `obj`, et les deux suites gardent leur compte d'avant le nettoyage.

## 3. Groupe 1 — suppression sûre (faite)

### 3.1 Local, non suivi par git : 8 861 Mo sur 544 dossiers

Aucun de ces chemins n'est suivi (`git ls-files` n'en rend aucun), et `.gitignore` les couvre déjà
pour la plupart. Chacun se régénère par une commande connue.

| Catégorie | Poids | Dossiers | Régénération |
| :-- | --: | --: | :-- |
| `dist/` (staging de publication, dont `win-x64`, `win-x64-full`, `staging`, un zip 1.0.0) | 4 601,2 Mo | 1 | script de publication du dépôt |
| `**/bin/` (sorties de compilation des quatre solutions) | 3 607,3 Mo | 4 | `dotnet build` |
| `prism/build/` (dossiers d'exécution et journaux de mesure, `cap-*`, `bench-*`, `adr`) | 302,4 Mo | 1 | relancer l'hôte |
| `node_modules/` (`site/`, `syne-mock/`) | 209,8 Mo | 2 | `npm ci` |
| `**/obj/` (intermédiaires) | 63,2 Mo | — | `dotnet build` |
| `__pycache__/` (dont ceux de `echos/.venv`) | 60,4 Mo | 520 | exécution Python |
| `**/TestResults/` (rapports de test `.trx`) | 9,7 Mo | 2 | `dotnet test` |
| `site/dist/`, `site/.astro/` (site compilé, cache Astro) | 7,4 Mo | 2 | `npm run build` |
| `.pytest_cache/` (racine et `echos/`) | ~0 Mo | 2 | `pytest` |

**Conservé volontairement côté local, non suivi :**

- `echos/.venv/` (environnement Python de développement) — le supprimer obligerait à réinstaller les
  dépendances pour lire ou exécuter ECHOS ; il ne contient rien d'unique, mais ce n'est pas un déchet.
- `echos/data/benchmarks/` (265 Mo) — jeu de données de mesure, non reproductible par une commande du
  dépôt. Classé **à décider** (§ 4.4), pas supprimé.
- `.agentsroom/`, `.freebuff/`, `.cloud-attachments/`, `.seo-team.env` — outils de travail locaux,
  désormais couverts par `.gitignore` (§ 5).

### 3.2 Suivi par git : aucun fichier

Les cinq recherches ci-dessous rendent zéro candidat. Chacune est reproductible telle quelle.

| Recherche | Ce qu'elle cherche | Résultat |
| :-- | :-- | :-- |
| `git ls-files \| grep -E '(^\|/)(bin\|obj\|node_modules\|__pycache__\|\.vs\|artifacts\|\.pytest_cache\|TestResults)/'` | sorties de build suivies par erreur | **0** |
| `git ls-files \| grep -E '\.(orig\|bak\|rej\|swp\|tmp)$\|~$'` | restes de fusion, sauvegardes | **0** |
| `git ls-files \| grep -E '\.(trx\|coverage\|nupkg\|zip)$'` | rapports et paquets suivis | **0** |
| empreinte MD5 de tous les fichiers suivis, regroupée | pages ou fichiers identiques (doublons) | 41 groupes, **tous légitimes** (copies de `LICENSE`, `0000-template.md` par composant, packs de contenu PRISM qui partagent `food.json`/`tags.json`, copies d'icônes entre `installer/` et `launcher/`, captures dupliquées entre `docs/` et `site/`) |
| `grep -rn "Skip *=" --include=*.cs` + `grep -rn "^\s*//\s*\[Fact"` | tests désactivés | **0 test commenté** ; 4 `Skip` conditionnels légitimes (plateforme, variable d'environnement absente) |
| `stat` sur les 1 763 fichiers suivis | fichiers vides ou presque vides | 4 fichiers sous 40 octets, **tous nécessaires** : `site/public/.nojekyll` (obligatoire pour GitHub Pages), `launcher/contracts/requirements-validation.txt` (épinglage `jsonschema==4.23.0` lu par la CI), deux `.csproj` de trois lignes (projets sans fichier propre, tout vient du glob) |
| `git ls-files --others --exclude-standard` | non suivi et non ignoré (le vrai signe d'un `.gitignore` incomplet) | **0** |

Les fichiers de test et les jeux de données ont été vérifiés un par un : chacun des 14 fixtures ECHOS
(`echos/echos/tests/fixtures/*`, `golden/*`) est nommé par au moins un test ; les 8 packs
`prism/content/e*` sont cités par au moins un fichier hors d'eux-mêmes. Aucun jeu de données orphelin.

**Conclusion de ce groupe** : le dépôt suivi est propre. Il n'y a pas eu de commit de suppression,
parce qu'il n'y avait rien à supprimer sans casser une référence. Le poids récupéré est donc
entièrement local.

## 4. Groupe 2 — à décider par le propriétaire (rien n'a été touché)

Chaque entrée ci-dessous est **référencée au moins une fois**, donc hors du droit de suppression
automatique. La recommandation est donnée, la décision revient au propriétaire.

### 4.1 `github_issues/` — 10 fichiers, 44 Ko

Brouillons d'issues en français (`FR_ADR_CREATION_ISSUE.md`, `FR_NOMMAGE_FICHIERS.md`,
`plan_routage.md`, `versionnement_convention.md`, …) écrits avant l'ouverture du dépôt sur GitHub.
**Référence trouvée** : une seule, `docs/governance/ROADMAP.md:114`, et c'est un **comptage
statistique** (« 107 fichiers mentionnent PRISM-LDK … `github_issues` 2 »), pas un renvoi vers un
contenu. Aucun script, aucune CI, aucun code ne les lit.
**Recommandation** : supprimer le dossier. Les conventions qu'il décrit vivent dans
`docs/governance/GITFLOW.md`, `NAMING_CONVENTIONS.md` et les modèles `.github/ISSUE_TEMPLATE/`. Si le
comptage de `ROADMAP.md` est réécrit en même temps, la référence disparaît.

### 4.2 `docs/assets/icons/` — 15 fichiers, 2,3 Mo

Icônes de marque (LIVEX, PRISM, `.livexp`) en PNG, SVG et ICO. **Référence trouvée** : une seule,
`docs/installer/adr/ADR-009-association-fichiers-livexp.md:25` (« Le projet dispose par ailleurs des
icônes définitives (`docs/assets/icons/`) »). Les exécutables utilisent **leurs propres copies** :
`installer/Setup.App/Assets/` et `launcher/Launcher.App/Assets/`, octet pour octet identiques pour six
d'entre elles.
**Recommandation** : garder tant que l'ADR les cite, ou déplacer la phrase de l'ADR vers
`installer/Setup.App/Assets/` et supprimer la copie documentaire. Ne pas supprimer d'abord : l'ADR
deviendrait un renvoi mort.

### 4.3 `docs/prism/schemas/tick-request.schema.json` — identifiant de version périmé

Le fichier n'est pas mort : `tick-result.schema.json:15` le cite et le jeu de cinq schémas
(`command-envelope`, `event-envelope`, `observation-envelope`, `tick-request`, `tick-result`) est
cohérent. Mais son `$id` annonce `https://livex.dev/schemas/prism/1.0.0/tick-request.schema.json`
alors que les quatre autres sont en `1.1.0` et que le contrat est en `1.1.0`.
**Recommandation** : passer le `$id` en `1.1.0` (les champs requis n'ont pas changé). C'est une
correction de version, pas un nettoyage — à faire dans une pièce dédiée, avec le garde-fou.

### 4.4 `echos/data/benchmarks/` — 265 Mo, non suivi

Jeu de données de mesure local, ignoré par `echos/data/` et reconstitué par aucune commande du dépôt
trouvée dans `docs/echos/`.
**Recommandation** : garder si le propriétaire compte refaire les mesures ; sinon le supprimer pour
récupérer 265 Mo. Hors dépôt : cela ne change pas ce qui est publié.

### 4.5 `syne-mock/` — 31 fichiers suivis

Mock Node.js de SYNE. `docs/prism/TESTING.md:171` écrit « Le mock Node.js de SYNE ne sert plus »,
mais la CI lui consacre un job (`syne_mock` dans `.github/workflows/ci.yml`) et 81 fichiers suivis le
nomment (docs, site, `README.md`).
**Recommandation** : le retirer de la V2 demande de toucher la CI et 81 fichiers citants à la fois —
hors du périmètre de ce nettoyage, et c'est une décision de périmètre, pas de propreté.

## 5. Groupe 3 — à garder, avec la raison

- `docs/prism/schemas/*.json` : contrat machine-lisible du tick, cité par `MODIFIER-LE-CODE.md` et
  par `tick-result`. **Publiable, donc conservé** (seule la version de `tick-request` est à revoir, § 4.3).
- `docs/website/templates/article-template.md` : seul document décrivant le frontmatter attendu par
  `site/src/content/actualites/*` (titre, description, date, tags, `draft`). Aucun renvoi, mais c'est
  l'outil de rédaction du site — sans lui, le format se réinvente à chaque article.
- `prism/content/e2…e7/` : packs des expériences nommées, chacun cité par un fichier d'expérience ou
  de doc. Les doublons `food.json`, `tags.json` sont **voulus** (packs autonomes).
- `installer/build/` : entrées de packaging suivies (`components.json`, `external-inputs.json`,
  assets) ; ce n'est pas une sortie de build malgré le nom.
- `prism/Prism.Benchmarks/` : dans `Prism.sln` et cité par six pages de benchmarks ; un banc d'essai
  vivant, pas un harnais abandonné.
- `docs/website/archive/`, `docs/prism/archive/`, `docs/governance/archive/` : pages d'archive
  citées par `docs/ARCHIVES.md` — c'est de l'histoire assumée.
- `docs/reviews/*.md`, ADR, `CHANGELOG.md`, monographie : hors périmètre par consigne.
- `site/public/.nojekyll`, `launcher/contracts/requirements-validation.txt`, `.csproj` de trois
  lignes : nécessaires (voir § 3.2).

## 6. Hors périmètre, non touché

Archives GitHub PRISM V1 et LDK (le propriétaire les retire lui-même) ; tous les ADR, y compris
`ADR-009` qui cite les icônes ; les rapports de revue datés et `CHANGELOG.md` ; la monographie ; et
tout fichier dont la suppression aurait demandé de réécrire du code ou de la CI (`syne-mock`, § 4.5).

## 7. `.gitignore` complété

Trois trous réels : `.freebuff/`, `.agentsroom/` (seuls quatre motifs par fichier étaient couverts) et
`.cloud-attachments/` n'étaient ignorés que par le fichier `~/.gitignore_global` du propriétaire — un
clone neuf les voyait en non suivi. Ajout aussi des motifs de propreté qui manquaient : `*.trx`,
`*.orig`, `*.rej`, `*.bak`, `coverage/`, `_ReSharper*/`, `.dotCover/`, `site/.astro/`.

## 8. Ce que ce document ne prouve pas

- Il ne prouve pas qu'aucun fichier suivi n'est **utile ailleurs** : il prouve qu'aucun n'est ni
  généré, ni vide, ni dupliqué, ni désactivé, ni sans référence. Un fichier peut être référencé et
  pourtant obsolète ; ce tri-là relève du contenu, pas d'une recherche.
- Les 255 dettes « hors pages normatives » du garde-fou sont le niveau d'avant ce nettoyage. Elles
  n'ont pas bougé, donc ce nettoyage n'en a ni créé ni résolu.
- Le gain de 8,86 Go est un gain de **disque local** ; le dépôt publié pèse exactement ce qu'il
  pesait (1 763 fichiers suivis, zéro suppression).
