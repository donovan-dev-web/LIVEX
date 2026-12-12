# TESTING — Tests de l'installateur

**Composant** : LIVEX (installateur)
**Statut** : [STABLE — TESTS LOCAUX ; AUCUN JOB CI]
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`SPECIFICATION.md`](SPECIFICATION.md), [`ARCHITECTURE.md`](ARCHITECTURE.md)
**Source unique des composants** : `installer/build/components.json`

---

## 1. Fait à connaître avant de lire

**Aucun job de CI ne construit ni ne teste l'installateur.** `.github/workflows/ci.yml` ne contient aucune occurrence de `installer` : ni build, ni tests. Les tests décrits ici se lancent à la main. C'est un manque, pas un choix documenté.

## 2. Projets de test

| Projet | Chemin | Ce qu'il couvre |
| :-- | :-- | :-- |
| Unitaire | `installer/Setup.Tests.Unit` | moteur d'installation, planification, distribution, version, réponses sans surveillance |
| Intégration | `installer/Setup.Tests.Integration` | parcours d'installation complet sur un système de fichiers temporaire |
| Bout en bout | `installer/Setup.Tests.EndToEnd` | parcours de démonstration de bout en bout |
| Application | `installer/Setup.Tests.App` | ligne de commande et session d'application |
| Support | `installer/Setup.Tests.Support` | doublures et moteur de test partagés (pas un projet de test à exécuter seul) |

Ces projets utilisent xUnit. Aucune bibliothèque de doublures externe n'est référencée : les doublures sont dans `installer/Setup.Tests.Support/TestDoubles.cs`.

## 3. Lancer les tests

Depuis la racine du dépôt :

```bash
dotnet test installer/Setup.sln --configuration Release
```

Un seul projet :

```bash
dotnet test installer/Setup.Tests.Unit --configuration Release
```

Le résultat attendu est zéro échec. Aucun de ces tests n'a besoin d'élévation : ils écrivent sous `HKCU` et dans un dossier temporaire.

## 4. Ce que les tests ne couvrent pas

- L'installation réelle d'un paquet signé sur une machine propre : c'est la recette manuelle de [`RELEASE_AND_UPDATE.md`](RELEASE_AND_UPDATE.md).
- Les parcours graphiques Windows et Linux : ils demandent une session graphique, absente d'un runner headless.
- La désinstallation sur une machine ayant déjà une version installée.

## 5. Recette manuelle

| Étape | Commande | Attendu |
| :-- | :-- | :-- |
| Diagnostic | `dotnet run --project installer/Setup.App -- --check` | état des composants détectés, sans écriture |
| Installation sans surveillance | `dotnet run --project installer/Setup.App -- --unattended --profile core` | pose les composants du profil `core` |
| Réparation | `--repair` | remet en état un composant incomplet |
| Désinstallation | `--uninstall` | retire les fichiers inventoriés, les raccourcis et les entrées système |

Les options exactes et leurs effets sont dans [`COMMANDES.md`](COMMANDES.md).

## 6. Ce qu'il faudrait pour un job de CI

Un job `installer-dotnet` qui restaure `installer/Setup.sln`, construit en Release avec `--warnaserror` et lance `dotnet test`. La proposition est consignée dans [`../reviews/AUDIT-DOC-CODE-2026-12-12.md`](../reviews/AUDIT-DOC-CODE-2026-12-12.md) §17. Tant qu'il n'existe pas, ce document ne doit pas laisser croire que les tests tournent ailleurs qu'en local.
