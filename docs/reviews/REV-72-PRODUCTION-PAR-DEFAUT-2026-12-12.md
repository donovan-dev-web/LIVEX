# REV-72 — La production par défaut, et la règle de la pile complète

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2`
**Objet** : la production est une capacité de la pile par défaut ; le drapeau devient une
**désactivation** explicite
**Statut** : [CORRIGÉ — production par défaut, vérifiée en mode viewer]

---

## 1. La règle

> Par défaut, toute la pile fonctionne : tous les modules activés, toutes les capacités en place,
> y compris la production. Les drapeaux servent uniquement à **désactiver** une capacité pour
> tester une procédure précise, sous forme d'ablation par rapport à la pile complète. La
> configuration de référence est la pile complète, jamais une configuration appauvrie.

Cette règle du propriétaire remplace la doctrine antérieure du « pin de référence » pour la
production, qui tenait la section éteinte tant qu'un flag ne l'allumait pas.

## 2. Le défaut corrigé

**Cause.** `ProductionSettings.Enabled` valait `false` et `--production <objets>` était le seul
chemin qui l'allumait. Le mode viewer du Launcher ne transmet aucune liste d'objectifs : la
production restait donc éteinte, les agents ne minaient pas et le terrain ne pouvait pas changer.

**Changement.**

| Fichier | Changement |
| :-- | :-- |
| `syne/Simulation.Core/Configuration/ProductionSettings.cs` | `Enabled = true` et `Goals = ["stone_pickaxe"]` par défaut (l'objectif des campagnes R1) |
| `syne/Simulation.Core/Configuration/CliArgs.cs` | nouveau drapeau **`--no-production`** (sans valeur) ; `--production` et `--no-production` s'excluent ; texte d'usage mis à jour |
| `syne/Simulation.Console/Program.cs` | `--no-production` retire la capacité et vide ses objectifs ; `--production` ne fait que choisir les objectifs ; message du mode couplé précisé quand aucun pack n'est fourni |
| `syne/Simulation.Core/Cognition/CognitionPipeline.cs` | le désir n'est formé que si un **graphe de recettes** existe : le pack de contenu en mode couplé, les recettes d'`agents.knowledge` en local |
| `syne/Simulation.Core/Cognition/ProductionDesires.cs` | documentation alignée (active par défaut, retirée par drapeau) |

**Pourquoi le garde-fou des recettes.** En local, `agents.knowledge` n'est pas encore activé par
défaut : sans recette, un désir de production serait un vœu pieux, et les agents délaisseraient
leurs besoins pour un objectif impossible. Le désir n'est donc formé que là où il peut aboutir.
La trajectoire locale par défaut reste donc **inchangée** : les deux tests de pin de perception et
d'intention qui ont échoué au premier essai repassent sans modification.

## 3. Preuve — la production tourne sans aucun drapeau, en mode viewer

Run de 12 agents, pack minimal, hôte + SYNE en attente + viewer en client de lecture, **aucun
`--production`** ; second run identique avec `--no-production`.

```text
defaut (aucun drapeau)
  SYNE — production : 12 recette(s), 1 objectif(s) [stone_pickaxe].
  region_delta = 9        (ticks 34, 37, 38, … ; 498 tick_result)
  kinds = {checksum: 4, entity_snapshot: 475, metrics: 4, region_delta: 9, tick_result: 498, world_snapshot: 1}

--no-production
  aucune ligne de production dans la sortie SYNE
  region_delta = 0        (599 tick_result)
  kinds = {checksum: 5, entity_snapshot: 529, metrics: 5, tick_result: 599, world_snapshot: 1}
```

Le minerai est donc bien retiré du monde par défaut (14 × … des `region_delta`, publiés par
l'hôte), et `--no-production` rend le run identique à l'ancien comportement (zéro delta). Les
deux arrêts de session rendent `0, 0, 0`.

**Tests.** 886 cas SYNE verts (646 `Simulation.Core.Tests`, 240 `Simulation.Console.Tests`),
dont quatre nouveaux : `SansDrapeau_LaProduction_EstActive_AvecLObjectifDeReference`,
`NoProduction_RetireLaCapacite_EtVideSesObjectifs`,
`Production_ChoisitLesObjectifs_SansChangerLeDrapeau`,
`LaConfigurationParDefaut_PasseLeValidateur`, plus `NoProduction_IsARemovalFlag_WithoutValue`,
`ProductionAndNoProduction_AreMutuallyExclusive` et `HelpUsage_DocumentsProduction_AndItsRemovalFlag`
côté analyse des arguments.

## 4. Ce que j'ai trouvé de la même famille

**Dans le code de lancement** : `OrchestrationFacade` passe `--simulation reference` au moteur pour
les runs de la pile. Ce drapeau **ne change aucune option** (`ApplyCliOverrides` l'ignore ; il n'est
que validé contre les scénarios connus) : ce n'est donc pas un appauvrissement. Le mode viewer, lui,
ne passe aucun drapeau de capacité : il hérite maintenant de la pile complète pour la production.

**Dans SYNE, sections encore éteintes par défaut** — même famille, non appliquées ici :

| Section | Défaut | Effet si on l'allume par défaut |
| :-- | :-- | :-- |
| `agents.knowledge` | `enabled: false` | injecte des recettes dans les croyances ; change la trajectoire |
| `agents.planner` | `enabled: false` | planificateur actif ; change la trajectoire |
| `agents.actions.plans` | `false` | bibliothèque de plans (D3) |
| `agents.actions.inventory` | `false` | `take`/`give`/`trade` opèrent sur un inventaire |
| `agents.actions.salience` | `false` | contrôle de saillance (D2) |
| `agents.actions.commitments` | `false` | engagements (D5) |
| `agents.desires.instrumental` | `false` | sécurité alimentaire (SYNE-222) |
| `world.events` | `false` | événements de monde |
| `world.obstacles` | `false` | obstacles configurables |
| `world.seasons` | `false` | cycle des saisons |
| `world.territories` | `false` | suivi du territoire |
| `world.books` | `false` | livres et recettes lues |
| `groups.coPresenceTrust` | `false` | bonus de co-présence |
| `communication.relayEnabled` | `false` | relais entité-à-entité |

Chacune change la trajectoire calibrée du scénario de référence : les allumer appartient à un
**lot de recalibration** (profil complet, empreintes à refaire), pas à cette correction. Elles sont
signalées ici pour que la règle soit appliquée partout, avec sa preuve.

## 5. Documentation alignée

- `syne/Simulation.Core/Configuration/CliArgs.cs` : texte d'usage (`--no-production`, production
  active par défaut, `--production` = choix des objectifs).
- `docs/syne/CONFIGURATION.md` : nouvelle section 6.16 (clés de production, défauts, règle de la
  pile complète, garde-fou des recettes).
- `docs/reviews/REV-71-…` : le point 4 de §6 et la réserve du §2.3 disent désormais que c'était un
  défaut, corrigé ici.

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 12 décembre 2026 | Création | Décision du propriétaire : la pile complète est la référence, la production est active par défaut |
