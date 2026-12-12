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
| **`1.0.0`** | Le gel du 4 novembre 2026 : 22 kinds de commande, les payloads, les événements et la compatibilité MAJOR/MINOR | `prism/Prism.Contracts/ProtocolVersion.cs:12` — plus en vigueur | **Non** — remplacée par la `1.1.0` le 12 décembre 2026 (PRISM-144) |
| **`1.1.0`** | Le même gel, plus deux additions du 12 décembre 2026 : le champ facultatif `engagement` de l'entrée d'agent (REV-58) et les clés `onPath`, `night`, `masteries` de `self` (PRISM-145). Aucun champ retiré, aucun renommé | `prism/Prism.Contracts/ProtocolVersion.cs:12` — `ProtocolVersion.Current = new(1, 1, 0)` ; `docs/prism/API_CONTRACTS.md` (en-tête et § 8) | **Oui, sur le fil et dans ce document** |
| **`2.0.0`** | La proposition de rupture : nouvelle forme des messages, activation en un seul changement | `docs/prism/API_CONTRACTS-2.0.0.md` | **Non** — proposition, non en vigueur (§ 1 du document, et `ProtocolVersion.Current` reste `1.1.0` jusqu'à l'activation § 15) |

## 2. Aucune dette d'alignement

**PRISM-144 est fermé le 12 décembre 2026** : `ProtocolVersion.Current` vaut `1.1.0`, la valeur que ce document et
[`API_CONTRACTS.md`](API_CONTRACTS.md) portent. Le fil, le document et les tests de compatibilité disent le même
numéro. Un client `1.0.0` reste accepté (même MAJOR) ; il reçoit les ajouts en plus et doit les ignorer.

Deux éléments documentés le 12 décembre 2026 ne sont **pas** des additions de la `1.1.0` : l'événement
`macro_step_completed` et le motif d'échec `macro_stalled`. Le host `1.0.0` les émettait déjà
(`prism/Prism.Host/Ticking/MacroActionTickPhase.cs`) ; la documentation les a rattrapés. Les compter comme une
addition de version aurait été une erreur de comptabilité, pas une correction.

Un prochain ajout de champ suivra la règle du § 3 et donnera `1.2.0`. Si un troisième numéro apparaît un jour,
cette page et le ticket d'alignement sont les deux endroits à mettre à jour.

## 3. Règle pour une addition

| Type de changement | Numéro | Preuve attendue |
| :-- | :-- | :-- |
| Champ facultatif ajouté, rien de retiré | MINOR (`1.1.0` → `1.2.0`) | `Prism.Contracts.Tests` vert, matrice de commandes à jour |
| Kind de commande ajouté | MINOR, avec son cas de matrice | `prism/Prism.Host.Tests/CommandMatrixContractTests.cs` |
| Champ retiré ou renommé, sémantique changée | MAJOR en pré-release | `API_CONTRACTS.md`, tests de compatibilité, note de migration |

Le détail des règles est dans `docs/prism/API_CONTRACTS.md` § 8. Les recettes de modification correspondantes sont dans [`../MODIFIER-LE-CODE.md`](../MODIFIER-LE-CODE.md), recette R3.
