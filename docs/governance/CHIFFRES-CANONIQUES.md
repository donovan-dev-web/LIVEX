# Chiffres canoniques

**Objet** : point de vérité unique des valeurs publiées par LIVEX.
**Statut** : [SQUELETTE — CONTENU REMPLI AU LOT L4]
**Dépend de** : [`../README.md`](../README.md), [`LIVEX-CURRENT-STATUS.md`](LIVEX-CURRENT-STATUS.md), [`../LIRE-UNE-MESURE.md`](../LIRE-UNE-MESURE.md)

---

## 1. À quoi sert cette page

Le dépôt publie des valeurs : versions, compteurs de tests, couverture, performances, tailles d'artefacts. Ces valeurs apparaissent dans plusieurs documents. Quand elles divergent, le lecteur ne sait plus laquelle croire.

Cette page est le point de vérité unique. Elle porte **une ligne par valeur**, avec sa commande, sa source et sa date. Les autres documents renvoient ici au lieu de recopier la valeur.

**Qui la met à jour** : celui qui produit le relevé, dans le même changement que le relevé. Une valeur sans relevé n'entre pas ici.

**Règle** : une valeur, une commande, une source, une date. Si l'un des quatre manque, la ligne n'est pas publiable.

## 2. Table

Le contenu est rempli au lot L4. Les cellules vides sont volontaires : ce squelette fixe les colonnes avant que les valeurs n'arrivent.

| Composant | Valeur | Nature | Date du relevé | Commande | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| *exemple* | *—* | *compteur de tests* | *—* | *commande exacte exécutée* | *chemin du rapport* |

### Versions des composants

| Composant | Valeur | Nature | Date du relevé | Commande | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| | | | | | |

### Compteurs de tests

| Composant | Valeur | Nature | Date du relevé | Commande | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| | | | | | |

Un compteur de tests se lit avec sa date et son périmètre : suite complète, ou sous-ensemble. Un compteur sans périmètre n'est pas comparable.

### Couverture

| Composant | Valeur | Nature | Date du relevé | Commande | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| | | | | | |

### Performances

| Composant | Valeur | Nature | Date du relevé | Commande | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| | | | | | |

Une valeur de performance se lit avec son périmètre, sa provenance et sa dispersion. Voir [`../LIRE-UNE-MESURE.md`](../LIRE-UNE-MESURE.md).

### Tailles d'artefacts

| Composant | Valeur | Nature | Date du relevé | Commande | Source |
| :-- | :-- | :-- | :-- | :-- | :-- |
| | | | | | |

## 3. Ce que cette page refuse

- Une valeur recopiée d'un document sans commande : elle n'est pas vérifiable.
- Une valeur sans date : elle n'est pas datée, donc pas opposable.
- Une valeur ajustée à la main : elle vient d'un relevé ou elle n'existe pas.
- Une valeur de performance sans périmètre : voir la règle du mode d'emploi.

## Sources

- `README.md` — valeurs publiées en vitrine.
- `governance/LIVEX-CURRENT-STATUS.md` — état daté du projet.
- `LIRE-UNE-MESURE.md` — périmètres, dispersion et provenance.
- `prism/PERFORMANCE.md`, `syne/PERFORMANCE.md` — budgets et relevés de performance.
