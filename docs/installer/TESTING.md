# TESTING — Tests de l'installateur

**Composant** : LIVEX (installateur)
**Statut** : [STABLE — JOB CI `installer-dotnet`]
**Dernière mise à jour** : 18 décembre 2026
**Dépend de** : [`SPECIFICATION.md`](SPECIFICATION.md), [`ARCHITECTURE.md`](ARCHITECTURE.md)
**Source unique des composants** : `installer/build/components.json`

---

## 1. Fait à connaître avant de lire

Le job `installer-dotnet` de `.github/workflows/ci.yml` construit et teste `Setup.Tests.Unit` quand le chemin `installer/` change. Les autres projets de test restent lancés à la main.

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

## 6. Job CI `installer-dotnet`

Le job `installer-dotnet` est déclenché par `changes` quand `installer/` est modifié. Il s'exécute sur `ubuntu-latest` : restauration, build Release avec `--warnaserror` et tests unitaires de `Setup.Tests.Unit` (dont `ShippedManifestTests`). Mesure locale du 18 décembre 2026 : 5,9 s pour les tests unitaires (84/84) ; le job complet reste sous une minute. Les résultats sont déposés dans l'artefact `installer-test-results`. Les projets d'intégration, de bout en bout et d'application restent hors du job pour garder son temps d'exécution court.
