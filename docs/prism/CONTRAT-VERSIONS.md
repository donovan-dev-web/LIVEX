# CONTRAT-VERSIONS — Les numéros du contrat SYNE↔PRISM

**Composant** : PRISM
**Statut** : [STABLE — TABLE DE VÉRITÉ DES VERSIONS]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`API_CONTRACTS.md`](API_CONTRACTS.md), [`API_CONTRACTS-2.0.0.md`](API_CONTRACTS-2.0.0.md), [`ISSUES.md`](ISSUES.md)

---

## 1. Trois numéros, une seule page

**Cette page est la seule autorité sur la version du contrat SYNE↔PRISM.** Une autre page qui donne un numéro différent se trompe et se corrige ici.

Le contrat SYNE↔PRISM porte trois numéros différents à la fois. Cette page les sépare, ligne par ligne. Quand une autre page donne un numéro, c'est celui-ci qui fait foi.

| Version | Ce qu'elle couvre | Où elle est écrite | En vigueur ? |
| :-- | :-- | :-- | :-- |
| **`1.0.0`** | Le gel du 4 novembre 2026 : 22 kinds de commande, les payloads, les événements et la compatibilité MAJOR/MINOR. C'est ce que le fil annonce aujourd'hui | `prism/Prism.Contracts/ProtocolVersion.cs:7` — `ProtocolVersion.Current = new(1, 0, 0)` | **Oui, sur le fil** |
| **`1.1.0`** | Le même gel, plus deux additions du 12 décembre 2026 : l'événement `macro_step_completed` et le motif d'échec `macro_stalled`. Aucun champ retiré, aucun renommé | `docs/prism/API_CONTRACTS.md` (en-tête et § 8) | **Oui, pour la documentation et le host** — le host émet déjà les deux additions |
| **`2.0.0`** | La proposition de rupture : nouvelle forme des messages, activation en un seul changement | `docs/prism/API_CONTRACTS-2.0.0.md` | **Non** — proposition, non en vigueur (§ 1 du document, et `ProtocolVersion.Current` reste `1.0.0` jusqu'à l'activation § 15) |

## 2. La seule dette d'alignement

`ProtocolVersion.Current` vaut `1.0.0` alors que le host émet des éléments du contrat `1.1.0`. Un client qui se fie au numéro du fil ne sait pas que `macro_step_completed` existe.

Cette dette a un seul ticket : **PRISM-144** (`docs/prism/ISSUES.md`), « Aligner la version du fil sur le contrat `1.1.0` ». Critère écrit : `ProtocolVersion.Current` et les tests de compatibilité passent à `1.1.0` dans le même changement.

Aucun autre ticket ne traite l'alignement des versions du contrat. Un ajout de champ ne bumpe pas `ProtocolVersion.Current` tout seul : PRISM-144 est un changement unique, qui aligne le fil sur la version du document — **`1.1.0`**, celle que `docs/prism/API_CONTRACTS.md` porte déjà avec `macro_step_completed` et `macro_stalled` — avec ses tests de compatibilité. Un prochain ajout de champ suivra la règle du § 3 et donnera `1.2.0`. Si un troisième numéro apparaît un jour, cette page et PRISM-144 sont les deux endroits à mettre à jour.

## 3. Règle pour une addition

| Type de changement | Numéro | Preuve attendue |
| :-- | :-- | :-- |
| Champ facultatif ajouté, rien de retiré | MINOR (`1.1.0` → `1.2.0`) | `Prism.Contracts.Tests` vert, matrice de commandes à jour |
| Kind de commande ajouté | MINOR, avec son cas de matrice | `prism/Prism.Host.Tests/CommandMatrixContractTests.cs` |
| Champ retiré ou renommé, sémantique changée | MAJOR en pré-release | `API_CONTRACTS.md`, tests de compatibilité, note de migration |

Le détail des règles est dans `docs/prism/API_CONTRACTS.md` § 8. Les recettes de modification correspondantes sont dans [`../MODIFIER-LE-CODE.md`](../MODIFIER-LE-CODE.md), recette R3.
