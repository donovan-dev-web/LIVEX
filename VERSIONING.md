# VERSIONING.md

**Composant** : LIVEX (général)
**Statut** : [STABLE]
**Dernière mise à jour** : 31 octobre 2026
**Dépend de** : —
**Source Monographie** : §7.1 (organisation du monorepo), Annexe J (roadmap V2)

---

## 1. Objectif

Ce document définit la politique de versionnement de LIVEX et de chacun de ses composants (SYNE, ECHOS, PRISM, Launcher, installateur). Il repose sur la **sémantique des versions (SemVer 2.0.0)** appliquée de manière **indépendante par composant**, doublée d'un marqueur de version **globale** pour les livraisons transverses.

## 2. Principe général

- Chaque composant (SYNE, ECHOS, PRISM, Launcher, installateur) est versionné **indépendamment** selon SemVer : `MAJOR.MINOR.PATCH`.
- Un **numéro global LIVEX** est publié lorsque les composants sont livrés ensemble (release assemblée). Il suit aussi SemVer mais son rythme est **transverse** (décidé au niveau du dépôt racine).
- Les dépendances inter-composants sont exprimées en **fourchettes SemVer compatibles** (`^`), jamais en versions exactes, sauf dans les contrats de compilation figés.

## 3. Définition des niveaux SemVer

Pour chaque composant appliquant SemVer :

| Niveau | Règle propre composant | Exemples |
| :-- | :-- | :-- |
| **MAJOR** | Changement **incompatible** d'API publique, de contrat de transport ou de format de persistance (sans migration fournie) | Suppression d'un endpoint, changement de schéma SQLite sans script de migration, changement du format `WorldSnapshot` |
| **MINOR** | Ajout **rétrocompatible** de fonctionnalité ; les anciens consommateurs continuent de fonctionner | Nouveau moteur de métriques ECHOS, nouveau type de message SYNE, nouvelle scène PRISM |
| **PATCH** | Correction de bug, optimisation interne, documentation ; aucune modification observable d'interface | Correction d'un calcul de santé, ajustement d'un coût d'action, typo dans un log |

Règles transverses :

- Version `0.x.y` : pendant la phase d'exploration (V0.1), un incrément de `x` est toléré pour un changement mineur, mais **tout contrat de transport ou de persistance cassé impose l'incrément de `x`** (pas de faux `MAJOR` avant la 1.0).
- Le **déterminisme bit-à-bit** (§2.3.4 de la Monographie) est un contrat : toute modification qui altère la trajectoire reproductible d'un run avec la même seed incrémente au minimum `MINOR` et impose la mise à jour de l'identifiant de version moteur (`engineVersion`) qui entre dans la définition d'un run.

## 4. Tags Git

| Préfixe | Portée | Exemple |
| :-- | :-- | :-- |
| `syne-v` | Moteur de simulation SYNE | `syne-v0.1.0` |
| `echos-v` | Système d'observation ECHOS | `echos-v0.2.1` |
| `prism-v` | Représentation PRISM | `prism-v0.1.0` |
| `livex-v` | Release globale assemblée | `livex-v0.1.0` |

- Le tag `livex-vX.Y.Z` référence l'ensemble des tags composants qui le composent (renseignés dans les notes de release).
- Les tags de composant sont posés sur le répertoire du composant ; le tag `livex-v` est posé sur la racine du dépôt.
- En V1, `prism-v1.0.0` hébergeait les entrées externes (PRISM V1 Windows/Linux et PRISM-LDK) consommées par la CI ; ces entrées sont retirées depuis le 12 décembre 2026. Les tags `syne-v` et `echos-v` sont facultatifs et ne sont pas posés pour la V1 : leurs versions sont consignées dans les notes de release.

## 5. Convention de branche

Le versionnement est déclenché par les évènements suivants :

- `MINOR`/`MAJOR` → fusion dans `develop` puis promotions successives des branches `release/` (cf. `docs/governance/GITFLOW.md`).
- `PATCH` → fusion directe (hotfix) dans `main` et `develop`.

## 6. Changelog

- Le fichier `CHANGELOG.md` de la racine et de chaque composant suit la convention **Keep a Changelog** : sections `[Unreleased]`, `[x.y.z] - AAAA-MM-JJ`.
- Les entrées sont regroupées en `Added`, `Changed`, `Deprecated`, `Removed`, `Fixed`, `Security`.
- Chaque entrée mineure/majeure référence les exigeabilités issues de la Monographie quand applicable (ex. « ajout du moteur `FeedbackLoopDetector` (Monographie §4.3.5) »).

## 7. Règles d'incrément en pratique

- Le projet est en pré-1.0 pour les composants : `MAJOR` reste à `0` pour SYNE, ECHOS et Launcher.
- Le jalon transverse `livex-v1.0.0` a été publié : le passage à 1.0 est un jalon global, les composants gardent leur SemVer propre.
- Toute libération composant visible publiquement incrémente au minimum `PATCH`.
- Le numéro global `livex-v` n'est pas posé à chaque incrément composant : il est réservé aux releases assemblées.

## 8. Versions de la release V1 et état de PRISM V2

> Le tableau ci-dessous consigne les versions publiées ou relevées pour la
> release V1. PRISM V2 est en développement : sa version de composant cible est
> `2.0.0`, distincte du contrat SYNE↔PRISM `1.0.0`, gelé mais pas encore livré
> dans une release LIVEX V2. Le [statut transversal](docs/governance/LIVEX-CURRENT-STATUS.md)
> donne l'état du travail au 15 novembre 2026.

| Composant / contrat | Version | Évolution |
| :-- | :-- | :-- |
| **Global LIVEX** | **1.0.0** | Release publique taguée `livex-v1.0.0`; installateur Windows/Linux, PRISM V1 et PRISM-LDK alors packagés — **retirés le 12 décembre 2026**. |
| **SYNE** | **0.17.0** | MINOR : calibration **B1** des défauts intégrés (ADR-016) — coût de déplacement 0,03, gains Eat/Drink 2,0/1,0, dérives social/curiosité abaissées, réserves 20 000 avec régénération nette, coûts de communication neutres ; stabilité 2500 ticks à 50 et 100 agents, goldens re-épinglés. (0.14.0 : jalon ADR cognitifs, drapeaux inerte — 0.13.0 : calibration D1, ADR-015) — **inchangée par ADR-017** (échelle temporelle : profil par défaut bit-à-bit identique) |
| Contrat d'observabilité (snapshot) | **0.5.0** | **ADR-017 (additif)** : `simulatedTimeSeconds` dans le snapshot ; description `world_initialized` 1.0 → **1.1** (`simulatedSecondsPerTick`, `metersPerUnit`) ; `/api/control/status` + `simulatedSecondsPerTick`. `simulatedTimeMinutes` (plancher entier, stockage ECHOS) inchangé. (0.3.0 : champs additifs sous drapeaux — 0.2.1 : champ `seed`) |
| Format `run_id` | `run-<seed>-<12hex>` | Seed explicite dans l'identifiant ; ECHOS ne dérive plus le seed de l'id (repli `_seed_of` conservé) |
| **ECHOS** (paquet Python) | **0.1.0** | Version du paquet `echos` (`echos/echos/__init__.py`) — pré-1.0, sans lien automatique avec le schéma de stockage |
| ECHOS (stockage/calibration) | schéma SQLite **v6** (donnée de la release V1) | Migration additive `mean_food`/`mean_water`, rapport de calibration par run avec bloc `viability` |
| **Launcher** | **0.1.0** | `launcher/Directory.Build.props` (`<Version>`) — statut produit V1 (`launcher/ROADMAP-V1.md`) ; manifeste `.livexp` versionné à part (`Launcher.Protocol`) |
| **PRISM V1 / PRISM-LDK (retirés le 12 décembre 2026)** | **1.0.0** | PRISM packagé Windows/Linux ; plugin Unreal `PrismLdk` 1.0.0 — plus distribués |
| **Installateur** | **1.0.0** | Installateur publié pour Windows et Linux |
| Présentation d'ECHOS | **retirée** (oct. 2026) | `echos-ui` supprimé (ADR-007) : la fenêtre d'analyse du Launcher consomme `outcome`/`extinctionTick` et `/api/compare?light=1` |

PRISM `1.0.0` et PRISM-LDK `1.0.0` désignaient la réalisation Unreal V1 de la
release publiée ; les deux sont retirés depuis le 12 décembre 2026. Le code PRISM V2 et son contrat ne doivent pas être confondus
avec ces versions : PRISM V2 vise `2.0.0`, tandis que le contrat d'échange
SYNE↔PRISM porte sa propre version `1.0.0`.

> **Développement courant (branche V2, 5 décembre 2026)** : SYNE est passé à
> **0.19.0** et son contrat d'observabilité à **0.6.0** ; ces versions ne sont
> **pas** celles de la release V1 ci-dessus et ne seront publiées qu'avec LIVEX
> `2.0.0`.

---

## 9. Publication d'une valeur

Une valeur publiée cite **sa date, sa source et la commande** qui la produit. Elle vit dans [`docs/governance/CHIFFRES-CANONIQUES.md`](docs/governance/CHIFFRES-CANONIQUES.md), et les autres pages y renvoient.

Aucune valeur ne se recopie d'un document vers un autre. Les écarts constatés dans ce dépôt viennent tous d'une recopie : une page annonçait une version, une autre page l'ancienne. Le remède n'est pas la vigilance, c'est le renvoi.

## Points restés ouverts dans ce document
- Les prochaines versions globales `livex-v` suivront les règles de release assemblée ci-dessus.
