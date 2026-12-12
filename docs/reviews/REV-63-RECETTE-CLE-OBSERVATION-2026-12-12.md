# REV-63 — La recette d'ajout d'une clé d'observation ne fait plus faire un mauvais geste

**Date** : 12 décembre 2026
**Composant** : LIVEX (documentation, contrat d'observation)
**Portée** : `docs/MODIFIER-LE-CODE.md` (R3), `docs/prism/API_CONTRACTS.md` (§ 5.1 et journal du contrat), `CHANGELOG.md`.
**Hors portée** : aucun code de simulation, aucun schéma modifié, aucun contrôle ajouté au garde-fou.
**Statut** : [VÉRIFIÉ — code lu, garde-fou et suites exécutés à cette date]

---

## 1. Le défaut

R3 disait qu'ajouter une clé demande **quatre gestes**, et que « sans les quatre, la clé est morte » : émettre, décrire au § 5.1, ajouter au schéma, consommer côté SYNE.

La pièce précédente a livré `self.lastToolUse` (PRISM-147) en **trois** gestes, avec une raison juste : la clé ne porte pas de `commandId`, donc SYNE ne peut pas rattacher l'outil à l'ordre qu'il a émis. Un consommateur aurait rangé « un outil a servi au tick N », que ni un planner, ni un désir, ni une priorité ne lit.

La doc décrivait donc une procédure qui n'est pas celle qu'on applique. La personne suivante aurait écrit du code mort pour obéir à la recette.

## 2. Ce que dit R3 après correction

- **Trois gestes obligatoires** : émettre dans `PerceptionSystem`, décrire dans `API_CONTRACTS.md` § 5.1, ajouter au schéma `observation-envelope.schema.json`.
- **Un quatrième geste conditionnel** : consommer côté SYNE. La condition est écrite (§ 3bis), en deux questions qui demandent deux « oui » :
  1. le fait manque-t-il à SYNE, ou est-il plus frais que sa source locale ? (sinon c'est un doublon : son ordre de déplacement, son temps) ;
  2. se rattache-t-il à un objet que SYNE connaît déjà ? (un identifiant qu'il a émis, une case crue, une entité perçue, un concept qu'il modélise)
- **L'exemple est `self.lastToolUse`** : trois gestes, et c'est le bon compte. La clé est émise (`AgentBody.LastToolUse`), décrite, au schéma, non consommée, parce que `{toolItemTypeId, tick}` ne permet pas de retrouver l'ordre SYNE correspondant.
- **Le contre-exemple** est `self.sheltered` + `self.shelterSiteId` + `self.fatigueRecoveryBonusPermille` : trois clés, un consommateur commun (croyance `structure-<siteId>`).
- La liste des fichiers de R3 étape 7 est marquée « conditionnel » et renvoie au § 3bis. La liste « Vérifier avant d'envoyer » ne demande plus qu'une clé soit « lue quelque part », mais qu'elle soit émise et décrite, la raison de non-consommation tenue au tableau.
- **Aucun contrôle automatique** n'est ajouté. `scripts/check_docs.py` compare des chemins, des renvois et des sources uniques ; comparer une promesse à un consommateur coûterait cher en CI et se tromperait souvent. Le tableau se tient à la main.

## 3. L'état des quatorze éléments

Tableau complet : `docs/MODIFIER-LE-CODE.md` § 3ter. Il porte l'émetteur, le consommateur SYNE réel et l'état de chaque élément.

| État | Nombre | Éléments |
| :-- | :-- | :-- |
| **Consommés** | **10** | `self.position`, `self.inventory[]`, `self.sheltered`, `self.shelterSiteId`, `self.fatigueRecoveryBonusPermille`, `changes[]` `Block`, `GroundItem`, `Agent` (dont `engagement`), `RegionSummary`, `ConstructionSite` |
| **Non consommés, avec raison** | **4** | `self.onPath` (doublon : SYNE a émis l'ordre), `self.night` (aucune règle de SYNE ne dépend du jour ou de la nuit), `self.masteries` (SYNE n'a aucune notion de maîtrise), `self.lastToolUse` (pas de `commandId`) |

Les quatre non consommés sont tous dans `self` ; les cinq genres d'entrée de `changes[]` sont tous consommés.

Une précision que le tableau écrit noir sur blanc : « consommé » veut dire « quelqu'un en fait quelque chose », pas « quelque chose en décide ». La croyance `activity` écrite depuis `engagement` est relue par `ContentionCost.FreshestOccupationAge` (une fonction testée, sans appelant de production) et par la console ; aucun planner, désir ni priorité ne la lit. C'est l'état assumé depuis REV-60.

## 4. Défaut réel trouvé en chemin

**`masteries` n'est pas trié par catégorie, et la doc le promettait.** `docs/prism/API_CONTRACTS.md` § 5.1 disait « `masteries` est `[{category, permille}]` trié par catégorie ». Le code ne trie pas : `MasterySystem.Snapshot()` (`prism/Prism.Core/Actions/MasterySystem.cs:88`) parcourt des dictionnaires, et `AgentLifecycleSystem.ObserveAgents` empile ces entrées dans l'ordre reçu, sans `OrderBy`. Aucun test ne fige un ordre trié, et aucun consommateur ne lit la clé.

Correction faite **dans le sens du code réel** : § 5.1 dit maintenant « dans l'ordre où le système de maîtrise les publie — aucun tri n'est garanti ». Le journal du contrat porte la ligne datée. Pas de changement de version : aucun champ n'est ajouté ni retiré, et la promesse retirée n'a jamais été tenue par le fil.

**Second défaut trouvé en chemin, dans la même recette.** R3 § 4 disait « le fil et le document ne sont pas au même numéro : `ProtocolVersion.Current` vaut `1.0.0`, le document est en `1.1.0`, c'est PRISM-144, encore ouverte ». C'est faux depuis PRISM-144 et PRISM-147 : `ProtocolVersion.Current` vaut `1.2.0` (`prism/Prism.Contracts/ProtocolVersion.cs:16`) et le document porte le même numéro en en-tête, au § 8 et au journal. La phrase est remplacée par la règle réelle : un seul numéro, écrit dans `CONTRAT-VERSIONS.md` et propagé dans le même changement.

Aucun autre défaut de la famille demandée : **aucune clé déclarée que rien n'émet** (les neuf de `self` ont une source nommée dans le tableau) et **aucune clé émise et décrite nulle part** (les neuf de `self` sont au § 5.1 et au schéma ; les cinq genres d'entrée sont décrits au § 5.1, et la forme d'une pile d'inventaire est dans `docs/prism/DATA_MODEL.md` § 5).

## 5. Ce qui n'a pas changé

- Aucun schéma. `docs/prism/schemas/*.json` est intact : la correction de `masteries` porte sur une promesse de prose, pas sur la forme du fil.
- Aucun code, donc aucune empreinte à re-mesurer.
- Aucun nouveau job de CI, aucun nouveau contrôle dans `scripts/check_docs.py`.

## 6. Contrôles

| Contrôle | Commande | Résultat |
| :-- | :-- | :-- |
| Garde-fou doc | `python scripts/check_docs.py` | code 0, « Aucun écart bloquant. 251 dette(s) » — inchangé |
| Suite PRISM | `dotnet test prism/Prism.sln -c Release` | 588 réussis, 0 échec |
| Suite SYNE | `dotnet test syne/Syne.sln -c Release` | 879 réussis, 0 échec |
| Arbre de travail | `git status --short` | propre après commit |
| PR | — | aucune |

## 7. Ce qui n'a pas été vérifié à la main

- Le rendu du tableau § 3ter dans un lecteur Markdown : la page n'a pas été ouverte dans un navigateur.
- Le comportement de `masteries` sur un vrai run couplé : la conclusion vient de la lecture du code (`Snapshot()` sans tri), pas d'une capture de trame.
