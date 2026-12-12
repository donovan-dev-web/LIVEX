# ADR-010 : Production et publication des composants individuels

**Composant** : LIVEX (installateur)
**Statut** : [Accepted] — révisé le 12 décembre 2026
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : ADR-006, ADR-007, ADR-008
**Source Monographie** : —

---

## Contexte

La distribution assemblée (`livex-<version>-<rid>-<profil>`) installe les sept
composants d'un coup. Certains usages n'ont pas besoin de l'assembleur : une CI
de composant, un poste qui ne veut que l'hôte, un mainteneur qui remplace un
binaire. Il faut donc décider si chaque composant est **aussi** publié seul, et
comment cette publication s'articule avec le manifeste de distribution.

Contrainte vérifiable dans le dépôt : tout ce qui entre dans une distribution
est **construit depuis le dépôt**. Aucun actif produit ailleurs n'est accepté,
et `scripts/release/build_distribution.py` refuse un composant qui déclare une
acquisition `external`.

## Décision

### 1. Tous les composants sont construits dans le dépôt

| Composant | Produit par | Sortie |
| :-- | :-- | :-- |
| `launcher` | `dotnet publish` autonome par RID | racine installée |
| `syne` | `dotnet publish` autonome par RID | `components/syne/` |
| `echos` | assemblage CPython 3.12 + site-packages figés | `components/echos/` |
| `prism-host` | `dotnet publish` autonome par RID | `components/prism-host/` |
| `prism-viewer` | `dotnet publish` autonome par RID | `components/prism-viewer/` |
| `prism-content` | copie du pack `prism/content/minimal` | `components/prism-content/` |
| `resources` | `installer/build/assets` | `assets/` |

Aucun runner ou moteur externe n'est requis pour produire ces sorties : la CI
suffit, et une release se rejoue sur un poste de développement.

### 2. Chaque composant est aussi publié comme archive autonome

| Composant | Archive | Contenu |
| :-- | :-- | :-- |
| `launcher` | `launcher-<version>-<rid>.<ext>` | racine installée |
| `syne` | `syne-<version>-<rid>.<ext>` | `components/syne/` |
| `echos` | `echos-<version>-<rid>.<ext>` | `components/echos/` |
| `prism-host` | `prism-host-<version>-<rid>.<ext>` | `components/prism-host/` |
| `prism-viewer` | `prism-viewer-<version>-<rid>.<ext>` | `components/prism-viewer/` |
| `prism-content` | `prism-content-<version>-<rid>.<ext>` | `components/prism-content/` |
| documentation | `livex-docs-<version>.zip` | documents Markdown |

Ces archives servent un usage manuel et avancé ; seul l'actif de documentation
est consommé par l'installateur. Une archive de composant est **identique octet
pour octet** au sous-arbre correspondant de la charge utile d'un installateur :
même contenu, même empreinte.

### 3. Épinglage et ordre de publication

1. les versions sont figées une seule fois, dans `installer/build/components.json` ;
2. `scripts/release/check_versions.py` vérifie que les manifestes, `Directory.Build.props`,
   `package.json`, `CITATION.cff` et `CHANGELOG.md` portent ces valeurs ;
3. les composants PRISM V2 sont publiés par `scripts/release/publish_prism_v2.py`
   (`dotnet publish` autonome par RID), puis mesurés par `build_distribution.py` ;
4. la release `livex-<version>` est créée en pré-release et reçoit **tous** les
   actifs ;
5. chaque URL, taille et empreinte du manifeste publié est vérifiée avant le
   passage en stable.

L'ordre est contraignant : **épingler, publier, mesurer, vérifier, puis
publier la release**. Un actif publié n'est jamais remplacé : un contenu
modifié impose une nouvelle version (ADR-008 §7).

### 4. Ce qui n'est pas versionné

- aucun binaire ni archive n'est commité : les sorties sont reconstruites ;
- aucune archive n'est publiée sans être décrite dans le manifeste : une
  archive orpheline n'a pas d'empreinte vérifiable ;
- un composant absent de `installer/build/components.json` n'est pas publié.

### 5. Garde-fous

- `check_versions.py` échoue si une version diverge d'une source ;
- `build_distribution.py` échoue si une taille ou un SHA-256 ne correspond pas,
  si une URL ne pointe pas vers le tag courant, ou si un actif dépasse 1,9 GiB ;
- `python scripts/release/validate_manifests.py` vérifie la forme des manifestes
  de composant.

## Conséquences

### Positives

- Une CI de composant peut publier `prism-host` seul, sans reconstruire la
  distribution entière.
- L'utilisateur qui répare un composant récupère une archive de la même version,
  avec la même empreinte que dans la distribution.
- Aucune dépendance de production à un outil ou à un moteur installé sur un
  runner.

### Négatives

- Chaque release publie sept archives de plus que les quatre installateurs ; le
  nombre d'actifs et la vérification d'URL augmentent.
- La cohérence entre une archive de composant et la charge utile n'est garantie
  que par la mesure : c'est un contrôle de build, pas une propriété du format.

### Risques

- **Archive orpheline** : une archive publiée sans entrée de manifeste ne peut
  pas être vérifiée ; mitigation par le contrôle d'URL de `build_distribution.py`.
- **Divergence de version** : un composant publié avec une version différente du
  manifeste rend l'installation incohérente ; mitigation par `check_versions.py`.

## Alternatives considérées

- **Ne publier que la distribution assemblée** : plus simple, mais interdit toute
  réparation d'un composant isolé et toute publication ciblée.
- **Publier chaque composant sur son propre dépôt** : rejeté ; multiplie les
  sources de confiance alors que le manifeste est la seule autorité.
- **Laisser les binaires dans le dépôt** : rejeté ; le dépôt reste sans binaire,
  et une archive versionnée vieillit sans mesure.

## Validation / rejet

- Une release publiée contient les quatre installateurs, les sept archives de
  composant et `SHA256SUMS` ; chaque URL du manifeste répond.
- L'archive `prism-host` extraite dans une installation existante donne les
  mêmes empreintes que la charge utile.
- Une version modifiée dans un seul manifeste fait échouer `check_versions.py`.

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 29 octobre 2026 | Création | Plan V1 : publication individuelle des composants, épinglage et ordre de publication |
| 12 décembre 2026 | Révision | Sept composants, tous construits dans le dépôt ; l'ADR décrit la publication des archives de composants, plus aucune entrée produite ailleurs |
