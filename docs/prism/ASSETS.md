# ASSETS — Ressources du visualiseur PRISM

**Composant** : PRISM — visualiseur
**Statut** : [STABLE — ASSETS LIVRÉS]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`RENDERING_SPEC.md`](RENDERING_SPEC.md), [`PACKAGING.md`](PACKAGING.md)
**Source Monographie** : —

---

## 1. Ce qui est livré

Les ressources du visualiseur sont dans `prism/assets/`. Elles sont chargées au démarrage par `prism/Prism.Viewer/ViewerAssets.cs`, qui lit `assets/` par défaut ou le dossier passé à `--assets <dir>`.

| Fichier | Contenu | Chargé par |
| :-- | :-- | :-- |
| `prism/assets/textures/viewer-atlas.png` | Atlas 256 × 256 des tuiles de terrain et des objets | `prism/Prism.Viewer/ViewerAssets.cs`, `prism/Prism.Viewer/ViewerTextureAtlas.cs` |
| `prism/assets/config/terrain-palette.json` | Palette des matériaux de terrain | `prism/Prism.Viewer/ViewerAssets.cs`, `prism/Prism.Viewer/TerrainMeshBuilder.cs` |
| `prism/assets/config/agent-palette.json` | Couleurs des agents par espèce et par état | `prism/Prism.Viewer/ViewerAssets.cs`, `prism/Prism.Viewer/AgentVisualMeshBuilder.cs` |
| `prism/assets/fonts/hud-5x7.json` | Police du HUD en bitmap 5 × 7 | `prism/Prism.Viewer/ViewerAssets.cs`, `prism/Prism.Viewer/ViewerHudMeshBuilder.cs` |

Deux fichiers accompagnent le dossier sans être chargés par le code : `prism/assets/README.md` et `prism/assets/CREDITS.md`.

## 2. Règle de repli

Chaque fichier est facultatif. S'il manque ou s'il est invalide, `ViewerAssets.Load` écrit un avertissement sur la sortie d'erreur et le générateur procédural prend le relais. Un asset absent ne casse jamais le rendu ; il change son apparence.

## 3. Déposer un nouvel asset

1. Placer le fichier dans `prism/assets/<textures|config|fonts>/`.
2. Lire le fichier dans `prism/Prism.Viewer/ViewerAssets.cs`, dans la méthode de chargement du type concerné.
3. Consommer la valeur dans le constructeur de maillage concerné (`TerrainMeshBuilder`, `AgentVisualMeshBuilder`, `ViewerHudMeshBuilder`).
4. Ajouter un cas de repli procédural, pour que l'absence du fichier reste sans effet bloquant.
5. Ajouter un test dans `prism/Prism.Viewer.Tests` qui charge un dossier sans le fichier et vérifie le repli.

Le dossier `prism/assets/` est embarqué par `prism/scripts/publish.sh` et par `scripts/release/publish_prism_v2.py` ; son contenu part avec le binaire du viewer.

## 4. Format des fichiers

| Fichier | Format | Contraintes vérifiées par le code |
| :-- | :-- | :-- |
| `prism/assets/config/agent-palette.json` | objet JSON `nom → couleur` | objet obligatoire, couleur complète, bornes vérifiées (`prism/Prism.Viewer/ViewerAssets.cs:26`, `:56`, `:85`) |
| `prism/assets/config/terrain-palette.json` | objet JSON `matériau → couleur` | mêmes règles de lecture |
| `prism/assets/fonts/hud-5x7.json` | objet JSON de glyphes | police bitmap, taille fixe |
| `prism/assets/textures/viewer-atlas.png` | PNG 256 × 256 | décodé par `prism/Prism.Viewer/ViewerPng.cs`, sans dépendance externe |
