# ADR-006 : Périmètre, nature et provenance des composants

**Composant** : LIVEX (installateur)
**Statut** : [Accepted] — révisé le 12 décembre 2026
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : ADR-003, ADR-008, ADR-010
**Source Monographie** : —
**Remplace** : les versions antérieures qui décrivaient un composant PRISM unique et un module de plugin séparé

---

## Contexte

La spécification de base (v0.2) distingue deux niveaux : des composants
obligatoires (Launcher, SYNE, ECHOS, contrats, ressources) et des composants
facultatifs, décochés par défaut. Depuis, PRISM V2 a été découpé en trois
binaires distincts — un hôte, un viewer, un pack de contenu — et `syne-mock` a
disparu du produit. La nomenclature de la base ne décrit donc plus ce que
l'installateur pose réellement.

Le manifeste `installer/build/components.json` est la source unique : il déclare
sept composants. Le présent ADR fixe leur niveau, leur provenance et leur
arborescence.

Elle exige aussi (§3.3) qu'une description visible prévienne l'utilisateur
lorsque **PRISM n'est pas sélectionné**, parce que des fonctionnalités du
produit disparaissent. Un avertissement de perte fonctionnelle n'a de sens que
si le composant concerné fait partie de l'installation de référence : c'est un
**composant de base**, que l'on peut désactiver, pas une extension lointaine.

## Décision

### 1. Trois niveaux, sept composants

| Niveau | Composants | Sélection | Provenance | Réseau |
| :-- | :-- | :-- | :-- | :-- |
| **Obligatoire** | `launcher`, `syne`, `echos`, `resources` | verrouillé | charge utile de la distribution | aucun |
| **Base PRISM** | `prism-host`, `prism-viewer`, `prism-content` | proposés, désactivables ; la dépendance est vérifiée | charge utile de la distribution | aucun |
| **Module facultatif** | documentation hors ligne | décoché par défaut | actif de la release, ou charge utile du profil `full` | requis, sauf profil `full` |

Les contrats et les ressources ne sont pas des composants au sens produit :
`resources` est une entrée de support, verrouillée, qui porte les icônes et les
mentions légales ; les contrats vivent dans `docs/` et `launcher/contracts/` et
ne sont pas installés comme composant.

### 2. PRISM : trois composants, trois artefacts

| Composant | Nature | Contenu installé | Contrat de composant |
| :-- | :-- | :-- | :-- |
| `prism-host` | hôte .NET headless, autorité du monde | `components/prism-host/` | `prism/component.json`, avec l'endpoint `readStream` |
| `prism-viewer` | client de lecture et rendu 3D (Silk.NET) | `components/prism-viewer/` | aucune : client facultatif |
| `prism-content` | pack de contenu minimal (recettes, gabarits, matériaux, croissance) | `components/prism-content/` | aucun : données |

Trois composants, pas un, parce que leurs cycles de vie et leurs artefacts
diffèrent : l'hôte est un service pilotable, le viewer une application graphique
que l'utilisateur ouvre, le pack de contenu une donnée versionnée à part. Les
réunir obligerait à installer un moteur graphique sur un serveur, ou à
réinstaller l'hôte pour corriger un paramètre de contenu.

Les dépendances sont portées par le manifeste : `prism-viewer` requiert
`prism-host`, `prism-host` requiert `prism-content`. L'installateur refuse une
sélection qui les viole.

### 3. Le module facultatif

| Module | Nature | Installation | Runtime requis sur le poste |
| :-- | :-- | :-- | :-- |
| **Documentation hors ligne** | archive ZIP de documents Markdown | `docs/` | aucun |

Règle : **la documentation** ne doit pas être copiée dans la publication du
Launcher (`Launcher.App.csproj`), sinon le module facultatif serait toujours
présent. Le Launcher fonctionne sans `docs/` (issue dédiée).

### 4. Aucune case sans artefact, aucun module fantôme

L'écran Composants est généré depuis le manifeste. Un module facultatif dont
l'actif n'est pas publié pour la plateforme est affiché **indisponible**, avec sa
raison, **sans case à cocher**. Les trois composants PRISM, embarqués, sont
toujours disponibles avec la distribution.

### 5. Arborescence installée

```text
<répertoire logiciel>/
├── livex-launcher[.exe]              # obligatoire, à la racine
├── livex-setup[.exe]
├── components/
│   ├── syne/                         # obligatoire
│   ├── echos/                        # obligatoire
│   ├── prism-host/                   # base PRISM
│   ├── prism-viewer/                 # base PRISM
│   └── prism-content/                # base PRISM
├── docs/                             # module facultatif
├── assets/
└── …
```

Écarts assumés avec l'arborescence fonctionnelle de la base (§4.1) :

| Base | Retenu | Motif |
| :-- | :-- | :-- |
| `LIVEX/Launcher/` | Launcher à la racine | `ManifestDetector` lit `BaseDirectory/components` ; un sous-répertoire casserait la détection |
| `Components/` | `components/` | casse identique à celle du code et des manifestes ; Linux est sensible à la casse |
| `Docs/`, `Assets/` | `docs/`, `assets/` | même convention que le reste du dépôt |

### 6. Publication individuelle des composants

Chaque composant est aussi publié comme **archive autonome**, en plus de sa
présence dans les installateurs (ADR-010) :

| Composant | Archive | Contenu |
| :-- | :-- | :-- |
| `launcher` | `launcher-<version>-<rid>.<ext>` | racine installée |
| `syne` | `syne-<version>-<rid>.<ext>` | `components/syne/` |
| `echos` | `echos-<version>-<rid>.<ext>` | `components/echos/` |
| `prism-host` | `prism-host-<version>-<rid>.<ext>` | `components/prism-host/` |
| `prism-viewer` | `prism-viewer-<version>-<rid>.<ext>` | `components/prism-viewer/` |
| `prism-content` | `prism-content-<version>-<rid>.<ext>` | `components/prism-content/` |
| Documentation | `livex-docs-<version>.zip` | documents Markdown |

Ces archives servent un usage manuel et avancé ; seule la documentation est
consommée par l'installateur.

## Conséquences

### Positives

- La hiérarchie correspond au produit : PRISM fait partie de l'installation de
  référence, sans être imposé, et chaque binaire peut être réparé seul.
- Le socle et PRISM s'installent **sans réseau** ; seul le module de
  documentation demande une connexion, et le profil `full` la supprime.
- Aucune promesse d'interface sans artefact : la disponibilité d'un module est
  une donnée du manifeste, vérifiée par un test.

### Négatives

- **Taille de la distribution** : elle embarque les trois composants PRISM. Le
  poids augmente pour tous les utilisateurs, y compris ceux qui les décochent.
  La taille est mesurée et publiée à chaque release.
- **Trois composants à tester** (présent, absent, corrompu, hors ligne) en plus
  des quatre autres.

### Risques

- **Pack de contenu absent alors que l'hôte est demandé** : la dépendance est
  déclarée au manifeste et vérifiée avant l'écriture ; mitigation par un test
  d'installation.
- **Désactivation massive de PRISM** : l'utilisateur choisit un produit sans
  rendu. Mitigation : avertissement explicite et récapitulatif qui rappelle la
  perte fonctionnelle.

## Alternatives considérées

- **Un seul composant PRISM** : rejeté ; il mêlerait un service headless, une
  application graphique et des données, et forcerait un moteur graphique sur un
  serveur.
- **Traiter PRISM comme un module téléchargé** : rejeté ; un composant de base
  doit être disponible hors ligne, sans dépendre de GitHub.
- **Rendre PRISM obligatoire** : rejeté ; la base le veut facultatif, avec
  avertissement, et une installation sans rendu doit rester possible.
- **Donner un `component.json` au viewer et au pack** : rejeté ; seul l'hôte
  expose un service de contrôle, et `ManifestDetector` n'a rien à détecter dans
  des données.

## Validation / rejet

- Installation standard avec les trois composants PRISM : les trois répertoires
  sont présents, l'hôte répond sur son endpoint de contrôle, aucune requête
  réseau.
- Installation avec PRISM décoché : message de perte fonctionnelle sur l'écran
  Composants et au récapitulatif ; installation réussie sans répertoire PRISM.
- `prism-viewer` coché seul : l'installateur réclame `prism-host`, qui réclame
  `prism-content`.
- Une release sans actif de documentation affiche le module indisponible, sans
  case, avec la raison, et n'empêche pas l'installation.

Réouverture si PRISM devient obligatoire, si un composant PRISM fusionne avec un
autre, ou si un module facultatif rejoint la base.

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 21 octobre 2026 | Création | Vérification de la faisabilité des composants facultatifs |
| 21 octobre 2026 | Révision | PRISM est un composant de base embarqué ; trois composants restent obligatoires ; la documentation est le module téléchargé |
| 21 octobre 2026 | Révision | PRISM est proposé et désactivable ; le décocher affiche l'avertissement §3.3 |
| 29 octobre 2026 | §7 ajouté | Plan V1 (ADR-010) : publication individuelle des composants |
| 12 décembre 2026 | Révision | PRISM est décrit comme trois composants (`prism-host`, `prism-viewer`, `prism-content`) ; la nomenclature passe à sept entrées et la documentation reste le seul module facultatif |
