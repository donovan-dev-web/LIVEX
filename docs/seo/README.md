# SEO du site — index

**Composant** : LIVEX (site vitrine)
**Statut** : dossier de travail (une passe SEO)
**Dernière mise à jour** : 12 décembre 2026

Ce dossier conserve la passe SEO du site : brief, recherche, mots-clés, plan de pages et journal d'implémentation. Ce n'est pas une documentation de référence sur le produit. Les affirmations produit se vérifient dans le [`README.md`](../../README.md) et le [statut transversal](../governance/LIVEX-CURRENT-STATUS.md).

Le site lui-même est documenté dans [`../website/`](../website/README.md). Les pages `.astro` ne sont pas décrites ici.

## Ordre de lecture

| Étape | Document | Contenu |
|:--|:--|:--|
| 1 | [Brief](00-brief.md) | Cadrage : offre, publics, objectifs, contraintes |
| 2 | [Plan de recherche](01-research-plan.md) | Questions et méthode |
| 3 | [Marché et SERP](02-market-serp.md) | Concurrents réels et intentions |
| 4 | [Mots-clés](03-keywords.md) | Clusters et incertitudes de volume |
| 5 | [Audit technique](04-technical-audit.md) | État technique du site |
| 6 | [Synthèse](05-research-synthesis.md) | Ce que la recherche permet de conclure |
| 7 | [Stratégie](06-strategy.md) | Arbitrages et priorités |
| 8 | [Plan de pages](07-page-plan.md) | Page, intention, mot-clé |
| 9 | [Copy deck](08-copy-deck.md) | Textes de référence par page |
| 10 | [Localisation](09-i18n.md) | FR et EN |
| 11 | [Spécification UX](10-ux-spec.md) | Structures et composants |
| 12 | [Journal](11-implementation-log.md) | Ce qui a été livré |

## Données

- [`keyword-map.csv`](keyword-map.csv) — correspondance mot-clé → page.
- [`urls.txt`](urls.txt) — liste d'URL du site.

## Règle

Un document SEO ne crée pas un fait produit. Si une page doit afficher une version, un compteur ou une capacité, la valeur vient de `docs/governance/CHIFFRES-CANONIQUES.md` et la formulation suit la voix du `README.md`.
