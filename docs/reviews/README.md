# Revues et backlog — index

**Composant** : LIVEX (général)
**Statut** : index de journal
**Dernière mise à jour** : 18 décembre 2026

Ce dossier est un **journal de travail**, pas une documentation de référence. Les documents datent une mesure, une décision ou un correctif. Ils ne font pas foi pour l'état courant : le [statut transversal](../governance/LIVEX-CURRENT-STATUS.md) et le [plan de mise à jour](../governance/PLAN-MAJ-DOCUMENTATION-2026-12-12.md) font foi.

Les identifiants `REV-*` sont des alias locaux. Aucun ticket GitHub n'a été créé à partir de ce dossier.

## Points ouverts

| Sujet | Document | État |
| :-- | :-- | :-- |
| Mesures attendues avant de conclure | [`REV-MESURES-EN-ATTENTE-2026-12-12.md`](REV-MESURES-EN-ATTENTE-2026-12-12.md) | ouvert |
| Audit documentation / code | [`AUDIT-DOC-CODE-2026-12-12.md`](AUDIT-DOC-CODE-2026-12-12.md) | 66 écarts consignés, correction par lots en cours |
| Audit UI/UX du Launcher (G6-08) | [`AUDIT-UI-UX-LAUNCHER-2026-12-18.md`](AUDIT-UI-UX-LAUNCHER-2026-12-18.md) | 22 constats ; repris par la refonte validée le 18/12/2026 |
| Backlog de revue | [`BACKLOG-REVUE-LIVEX.md`](BACKLOG-REVUE-LIVEX.md) | propositions, aucun ticket GitHub créé |

**Cette page ne fait pas foi.** Une revue date une observation ; elle ne fixe ni l'état d'un composant, ni le statut d'une porte. Pour cela : [`../governance/LIVEX-CURRENT-STATUS.md`](../governance/LIVEX-CURRENT-STATUS.md) et [`../governance/PORTES-G0-G8.md`](../governance/PORTES-G0-G8.md). Une revue n'est jamais recopiée dans une page de référence : la page de référence cite le fait, la revue garde la trace.

## Ordre de lecture

1. [Revue des fondations](REVUE-FONDATIONS-SYNE-PRISM.md) — ce que le projet peut démontrer.
2. [Roadmap d'alignement](ROADMAP-ALIGNEMENT-LIVEX.md) — l'ordre des chantiers.
3. [Backlog](BACKLOG-REVUE-LIVEX.md) — les tickets proposés et leurs critères.

## Contrat et fondations techniques

| Document | Sujet |
|:--|:--|
| [REV-01](REV-01-CONTRAT-TICK-2026-12-10.md) | Autorités et contrat causal du tick SYNE↔PRISM |
| [REV-02](REV-02-MECANISMES-COLLECTIFS-2026-12-10.md) | Mécanismes collectifs en mode couplé |
| [REV-03](REV-03-ARBITRAGE-2026-12-10.md) | Arbitrage des commandes PRISM |
| [REV-04](REV-04-RANDOMUPDATES-2026-12-10.md) | Phase `RandomUpdates` et hôte |

## Profil complet et modules

| Document | Sujet |
|:--|:--|
| [REV-40](REV-40-PROFIL-COMPLET-2026-12-10.md) | Profil de simulation complète |
| [REV-41](REV-41-AUDIT-MODULES-INERTES-2026-12-10.md) | Audit des modules inertes |
| [REV-48](REV-48-AUDIT-COHERENCE-2026-12-10.md) | Les sept expériences peuvent-elles produire un résultat |

## Chaîne de production et pierre

| Document | Sujet |
|:--|:--|
| [REV-42 — mesure](REV-42-MESURE-2026-12-10.md) | Coût croissant du tick couplé |
| [REV-42 — correctif](REV-42-CORRECTIF-2026-12-10.md) | Correctif du coût croissant |
| [REV-43 — état](REV-43-ETAT-2026-12-10.md) | État au 10 décembre 2026 |
| [REV-43 — audit](REV-43-AUDIT-CHAINE-PRODUCTION-2026-12-10.md) | Audit de la chaîne de production |
| [REV-43 — correctif](REV-43-CORRECTIF-2026-12-10.md) | Correctif de la chaîne de production |
| [REV-43 — perception](REV-43-PERCEPTION-2026-12-10.md) | Alignement de la règle de perception |
| [REV-43 — pierre](REV-43-PIERRE-2026-12-10.md) | Prélèvement de pierre : deux causes |
| [REV-43 — affleurement](REV-43-AFFLEUREMENT-2026-12-11.md) | Affleurement de pierre et indice par objet |
| [REV-43 — dernier verrou](REV-43-DERNIER-VERROU-2026-12-11.md) | Résultat négatif |
| [REV-43 — diagnostic](REV-43-DIAGNOSTIC-PERCEPTION-2026-12-11.md) | Diagnostic de la perception au refus |
| [REV-43 — macro abandon](REV-43-ETUDE-MACRO-ABANDON-2026-12-11.md) | Abandon explicite d'une macro-action |
| [REV-43 — indice par agent](REV-43-INDICE-PAR-AGENT-2026-12-11.md) | Indice d'échec par agent |
| [REV-43 — reprise](REV-43-REPRISE-2026-12-11.md) | Affleurement élargi et reprise de macro |
| [REV-43 — sonde](REV-43-SONDE-PIERRE-2026-12-11.md) | Sonde de diagnostic sur la pierre |
| [REV-43 — unité par prise](REV-43-UNITE-PAR-PRISE-2026-12-11.md) | Une unité par prise |
| [REV-44](REV-44-TERRITOIRES-CABLES-2026-12-11.md) | Territoires câblés |
| [REV-45](REV-45-OBSTACLES-2026-12-11.md) | Obstacles |
| [REV-46](REV-46-TRACES-PLANS-2026-12-11.md) | Traces des plans et des engagements |
| [REV-47](REV-47-WORLD-EVENTS-2026-12-11.md) | `world.events` : journal du monde |
| [REV-50](REV-50-ALLEGEMENT-EMISSIONS-2026-12-11.md) | Allègement des émissions |
| [REV-56](REV-56-MACRO-PIERRE-DEROULEMENT-2026-12-12.md) | Déroulement des macros de récolte de pierre |

## Mesures, site et divers

| Document | Sujet |
|:--|:--|
| [REV-65](REV-65-PREUVE-G6-SESSION-AUTOMATISEE-2026-12-12.md) | Preuve G6 : session viewer automatisée, avec captures |
| [Mesures en attente](REV-MESURES-EN-ATTENTE-2026-12-12.md) | REV-05, REV-07, REV-09 : relevé commun et verdicts |
| [Corrections du site](CORRECTIONS-SITE-2026-12-09.md) | Corrections du site publié |
