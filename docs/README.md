# Documentation LIVEX

> **Fait foi ailleurs.** Cette page décrit ; elle ne fixe pas les valeurs. [compteurs de tests](./governance/CHIFFRES-CANONIQUES.md) · [version du contrat SYNE↔PRISM](./prism/CONTRAT-VERSIONS.md) · [statut des portes](./governance/PORTES-G0-G8.md) · [empreintes et leur historique](./prism/DETERMINISM.md).

**Composant** : LIVEX (général)
**Statut** : [STABLE]
**Dernière mise à jour** : 15 novembre 2026
**Dépend de** : `ARCHITECTURE.md`, `NAMING_CONVENTIONS.md`

---

Cette page distingue les documents de référence actuels des spécifications
historiques conservées pour leur valeur d'archive.

## Par où commencer

| Vous voulez… | Lire… |
|:--|:--|
| Comprendre le projet | [`../README.md`](../README.md), puis [`presentation/VISION.md`](presentation/VISION.md) (essai) et [`presentation/FAQ.md`](presentation/FAQ.md) |
| Installer et lancer | [`installer/GUIDE-UTILISATEUR.md`](installer/GUIDE-UTILISATEUR.md), [`INSTALLATION.md`](INSTALLATION.md) |
| Vérifier une version ou un relevé | [`governance/LIVEX-CURRENT-STATUS.md`](governance/LIVEX-CURRENT-STATUS.md) |
| Contribuer | [`../CONTRIBUTING.md`](../CONTRIBUTING.md), [`NAMING_CONVENTIONS.md`](NAMING_CONVENTIONS.md) |
| **Modifier le code** | **[`MODIFIER-LE-CODE.md`](MODIFIER-LE-CODE.md)** — six recettes : clé SYNE, clé PRISM, observation, monde, capacité, mesure |
| Connaître les versions d'un contrat | [`prism/CONTRAT-VERSIONS.md`](prism/CONTRAT-VERSIONS.md) — les trois numéros, ce qu'ils couvrent, lequel est en vigueur |
| Vérifier la doc avant d'envoyer | [`RECETTE-LECTURE-A-FROID.md`](RECETTE-LECTURE-A-FROID.md) — protocole de lecture à froid, grille des sept points ; `python scripts/check_docs.py` vérifie les sept règles de source unique |
| Voir les capacités livrées mais éteintes | [`ETAT-DES-MODULES.md`](ETAT-DES-MODULES.md) — **`[DRAFT]`**, liste incomplète par construction, avec la méthode de vérification |

## Structure

```text
docs/
├── captures/         # Captures d'écran de présentation
├── presentation/     # Vision, FAQ, glossaire, périmètre éthique
├── governance/       # Feuille de route, état du dépôt, gitflow, plan de refonte
├── reviews/          # Revues transverses, risques et propositions de backlog
├── experiments/      # Protocoles préenregistrables des expériences E2/E5/E6/E7
├── adr/              # ADR transverses (filtre : Accepted + implémenté)
├── syne/  echos/  launcher/  prism/   # Documentation par composant
├── website/          # Site vitrine : architecture, pages, design, i18n, déploiement
└── installer/        # Installateur V1, code, tests, distributions et documentation
```

Les fichiers techniques transverses (`ARCHITECTURE.md`, `COMMUNICATION.md`,
`INSTALLATION.md`, `CI_CD.md`, `NAMING_CONVENTIONS.md`) vivent à la racine de
`docs/`. Les fichiers de gouvernance de haut niveau (CHANGELOG, VERSIONING,
CONTRIBUTING…) restent à la racine du dépôt.

## Vue générale

- [Architecture globale](ARCHITECTURE.md) — responsabilités des composants et
  cible d'architecture V2.
- [Contrats de communication](COMMUNICATION.md) — transports et cycle de
  contrôle.
- [Installation et démarrage](INSTALLATION.md) — pile SYNE/ECHOS, mock et
  projets Unreal.
- [Vision](presentation/VISION.md) · [Feuille de route](governance/ROADMAP.md) ·
  [Glossaire](presentation/GLOSSARY.md).
- [Revue des fondations SYNE/PRISM](reviews/REVUE-FONDATIONS-SYNE-PRISM.md) ·
  [Roadmap d’alignement](reviews/ROADMAP-ALIGNEMENT-LIVEX.md) ·
  [Backlog proposé](reviews/BACKLOG-REVUE-LIVEX.md) — revue d’alignement
- [Protocoles d’expérience](experiments/README.md) — préparation E2/E5/E6/E7; campagnes et tests à faire
  technique et scientifique; les tickets `REV-*` ne sont pas des issues GitHub.
- [Captures](captures/README.md) — captures d'écran de présentation.
- [Convention de nommage](NAMING_CONVENTIONS.md) — identifiants en anglais,
  commentaires en français, règles par langage (C#, Python, JS, C++/Unreal) et
  structure des commentaires dans le code.

## Documentation par composant

Le rôle de chaque composant est décrit une seule fois, dans [ARCHITECTURE.md](ARCHITECTURE.md) § 2. Cette page ne le répète pas : elle ouvre les portes.

- [SYNE](syne/README.md) — le moteur de cognition.
- [ECHOS](echos/README.md) — l'observatoire.
- [PRISM](prism/README.md) — le monde physique.
- [Launcher](launcher/README.md) — l'orchestrateur de la pile.
- [Installateur](installer/README.md) — l'installation et la maintenance.
- [syne-mock](../syne-mock/README.md) — l'outil de développement, hors pile.

## Site vitrine

Le site public (https://donovan-dev-web.github.io/LIVEX/) présente la release LIVEX 1.0.0
et la cible V2 en préparation, dont la refonte de PRISM. C'est un site statique
Astro documenté dans [`website/`](website/README.md) : architecture, pages,
design system, composants, multilinguisme FR/EN, données éditoriales, SEO,
accessibilité, déploiement et maintenance.

## LIVEX, PRISM V1 et PRISM V2 en cours

**LIVEX** (*Living Intelligent Virtual Ecosystem eXperience*) est le projet
complet. **PRISM V1** est le projet Unreal livré avec la release 1.0.0 ; il
intègre **PRISM-LDK** (*LIVEX Development Kit*), le plugin Unreal historique.
Cette architecture reste la référence pour la V1 et ses archives.

**PRISM V2** remplace l'architecture V1 par un noyau .NET headless qui porte
l'état physique du monde. Son host exécute déjà le tick, les actions et les
chaînes de contenu ; son contrat `1.0.0` échange commandes, observations,
événements et flux de lecture. La boucle couplée avec SYNE applique les
observations aux croyances et est reproductible : run R2 (50 agents × 5 000
ticks), reprise couplée bit-identique et run R3 (100 agents × 5 000 ticks,
porte G5). L'extraction de l'ancien monde SYNE est achevée et
`PrismWorldAdapter` est la seule implémentation de `IWorld`. Le viewer
Silk.NET/OpenGL est un client facultatif, **livré en P11 le 15 novembre 2026** :
modes client (`--connect`), embarqué et rejeu, atlas procédural, entités live,
inspecteur et sept calques, interventions journalisées désactivées par défaut.
Il porte le **plan de contrôle** de la session (Play/Pause/Stop/Quit relayés à
l'hôte, qui reste l'autorité) et le Launcher propose les modes **Hôte** et
**Viewer** ; aucun tick n'est exécuté avant **Play**. Relevé du 15 novembre :
Compteurs de tests : `governance/CHIFFRES-CANONIQUES.md` § 3. La clôture de P11 attend le relevé B8
et la validation graphique Linux.

Les documents de [`prism/`](prism/README.md) décrivent les fonctions V2
implémentées et les travaux restant à livrer. Pour l'état transversal courant,
consulter [`governance/LIVEX-CURRENT-STATUS.md`](governance/LIVEX-CURRENT-STATUS.md).
Le relevé détaillé [`ARCHIVES.md`](ARCHIVES.md)
reste la photographie de la release V1 au 31 octobre.

## Sources de vérité et limites du mock

- En V2, PRISM porte l'autorité du monde physique et SYNE la cognition ;
  l'extraction des systèmes physiques de SYNE est achevée, `Simulation.Core`
  ne contient plus de classe de monde et `PrismWorldAdapter` est la seule
  implémentation de `IWorld`. `prism/API_CONTRACTS.md` décrit le contrat
  `1.0.0` gelé.
- Les contrats V1 de SYNE restent applicables à la release 1.0.0 et aux
  documents explicitement historiques.
- `../syne-mock/` émule le transport et une partie du comportement pour permettre
  l'intégration V1 sans lancer le moteur complet. Il ne reproduit pas
  fidèlement les décisions, le pathfinding ni tous les systèmes sociaux de
  SYNE. Il ne doit pas servir à produire ou valider des résultats scientifiques.
- En cas de divergence entre un document général et le contrat du composant,
  la documentation détaillée et l'implémentation testée du composant priment.

## Archives

La monographie courante est un **livre daté** : l'édition arrêtée au 4 novembre
2026 ne fait pas foi pour les versions ni les chiffres. Consulter le
[statut transversal](governance/LIVEX-CURRENT-STATUS.md). Les corrections
passent par une nouvelle édition, jamais par une retouche chapitre par chapitre.

Les documents conservés pour l'historique sont listés dans [`ARCHIVES.md`](ARCHIVES.md) : chemin, date et raison de conservation. Cet index est la seule porte d'entrée vers les dossiers `archive/` ; les documents archivés ne portent pas de bandeau.

Les ADR d'origine restent consultables comme historique.
