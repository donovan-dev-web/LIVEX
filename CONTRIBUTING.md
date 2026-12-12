# CONTRIBUTING.md

**Composant** : LIVEX (général)
**Statut** : [STABLE]
**Dernière mise à jour** : 19 octobre 2026
**Dépend de** : `docs/governance/GITFLOW.md`, `VERSIONING.md`, `docs/CI_CD.md`, `docs/NAMING_CONVENTIONS.md`, `docs/governance/*`

---

## 1. Principe

Même en développement solo, ces conventions servent au « futur toi » et à d'éventuels contributeurs. Elles sont volontairement légères mais **opposables** (les PR qui les violent sont refusées).

## 2. Prérequis

- Lire `README.md`, `docs/presentation/VISION.md` et `docs/ARCHITECTURE.md`.
- Comprendre les composants LIVEX : SYNE (`syne/`), ECHOS (`echos/`), PRISM V2 (`prism/`, hôte .NET headless et viewer facultatif) et le Launcher.
- PRISM V1 (projet Unreal) et son plugin PRISM-LDK ont été retirés le 12 décembre 2026 : il n'existe plus ni `prism/LDK/`, ni `.uplugin`, ni plugin à compiler.
- Ne jamais modifier un **contrat de transport** sans relire `docs/COMMUNICATION.md` et `docs/docs-*/API_CONTRACTS.md`/`API_REST.md`/`TRANSPORT_API.md`.

## 3. Workflow Git

Suivre `docs/governance/GITFLOW.md` :
- Branches `feature/<composant>-<sujet>`, `fix/<composant>-<sujet>`, `docs/<composant>-<sujet>`.
- Commit conventionnel : `feat(syne): ...`, `fix(echos): ...`, `docs(prism): ...`.
- PR vers `develop` (squash), releases par `release/<composant>-vX.Y.Z`.

## 4. Avant d'ouvrir une PR — checklist

- [ ] Issue référencée et rattachée à un composant + une phase de roadmap (`docs/governance/ISSUES.md`).
- [ ] Tests : nouveaux tests unitaires pour toute fonctionnalité ; **le déterminisme de SYNE n'est jamais cassé**.
- [ ] Couverture maintenue ≥ 80 % sur le composant touché.
- [ ] Documentation mise à jour (doc des composants + `CHANGELOG.md` + docs). **Une PR qui modifie le comportement sans MAJ de doc est refusée.**
- [ ] Style : respecter `docs/NAMING_CONVENTIONS.md` (identifiants en anglais, commentaires en français, règles par langage) et les outils du langage (C# .editorconfig / lint TS / format python black, etc. — cf. `docs/CI_CD.md`).
- [ ] Pour les changements Launcher, exécuter `dotnet test launcher/Launcher.sln` et vérifier que les deux modes de démarrage, headless et viewer, restent couverts.
- [ ] Pour un changement PRISM, exécuter `dotnet test prism/Prism.sln`. Aucun plugin Unreal n'existe plus dans le projet.
- [ ] Le contrat de transport n'est modifié que selon `VERSIONING.md` (evol adhesion `MINOR`, breaking `MAJOR`).

## 5. Revue

- Solo : **auto-revue documentée** (relire le diff à tête reposée, décrire les points vérifiés dans la PR).
- Contributions externes : au minimum 1 reviewer, sinon pas de merge.
- Règle : pas de merge direct sur `main`, protection de branches.

## 6. Signalement de bugs

- Ouvrir une issue avec le template `bug_report.md` (`.github/ISSUE_TEMPLATE/`).
- Pour un bug de déterminisme SYNE : toujours fournir seed + config + version moteur (reproductibilité exigée).

## 7. Définition de « fini »

| Critère | Définition |
| :-- | :-- |
| Code | Implémenté + testé (unitaire + intégration) |
| Déterminisme | Vérifié (checksums, `BitIdenticalPersistenceTest`) |
| Doc | Docs du composant + CHANGELOG à jour |
| CI | `.github/workflows/ci.yml` vert |
| Périmètre | Pas de `[OUVERT]` introduits sans trace dans `docs/governance/ROADMAP.md` |

---

## 8. Licence des contributions

En proposant une contribution (code, documentation, schéma), vous acceptez qu'elle soit distribuée sous la licence du dépôt, GNU GPL v3.0 ou ultérieure (`GPL-3.0-or-later`), sans condition supplémentaire. Cette clause couvre SYNE, ECHOS, PRISM V2, le Launcher et le site vitrine. Le projet Unreal PRISM, retiré le 12 décembre 2026, ne reçoit plus de contribution. Une contribution ne peut pas introduire de dépendance ou de fichier dont la licence serait incompatible avec la GPLv3 ; tout composant tiers ajouté doit être déclaré dans `THIRD-PARTY-NOTICES.md`.

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 8 octobre 2026 | Référence à `docs/NAMING_CONVENTIONS.md` (dépendance + checklist PR) | Formalisation des conventions de nommage |
| 17 septembre 2026 | Création | — |
