# Rapport de porte G2 — mondes dorés `WorldGenVersion 2` (29 novembre 2026)

**Composant** : PRISM
**Porte** : G2 — « Le monde généré est-il reproductible et jouable ? »
**Lot** : L5 du [`plan d'implémentation du 15 novembre 2026`](../governance/IMPLEMENTATION-PLAN-2026-11-15.md)
> **Valeurs déplacées depuis.** Les empreintes de ce rapport valent pour le 29 novembre 2026. Deux correctifs de décembre les ont déplacées ; les valeurs courantes sont dans [`G2-RECALAGE-2026-12-12.md`](G2-RECALAGE-2026-12-12.md). Ce rapport n'est pas réécrit.

**Statut** : **franchie** — trois graines épinglées, génération reproductible, jouabilité vérifiée
**Matériel / build** : Windows x64, .NET SDK 10.0.404, configuration `Release`, pack minimal `256 × 256 × 64`, contenu `4001351FC64C28AE03E83289960963684096ECFBAB926FA024FAF4CC57A5DF4F`

---

## 1. Ce que la porte demande

| Critère (§4 de `ROADMAP.md`) | État au 29 novembre 2026 |
| :-- | :-- |
| Mondes dorés sur 3 graines | ✅ empreintes `WorldGenVersion 2` épinglées (graines 12345, 424242, 999) |
| Empreintes identiques Windows/Linux | ✅ vérifié **structurellement** : la matrice CI `prism-dotnet` exécute la même suite sous `ubuntu-latest` et `windows-latest` ; la mesure locale n'a été produite que sous Windows (voir §5) |
| Contrôles de jouabilité passent | ✅ chaque graine trouve ses sites d'apparition à la **première** tentative, avec arbres, minerais et eau |
| Viewer v0 montre le monde | ✅ PRISM-038 (viewer livré, P11) |

## 2. Méthode

Le monde n'est plus généré par une configuration synthétique de test mais par **le pack réellement livré** :

1. `ContentPackCompiler.CompileDirectory(prism/content/minimal)` compile le pack minimal.
2. `WorldGenerationConfigCompiler.Compile` en dérive une `WorldGenerationConfig` et pose `WorldGenVersion = 2`.
3. `WorldGenerator.Generate(seed, config)` génère le monde et calcule `WorldHash` (FNV-1a sur l'état canonique : grille, zones, sites d'apparition, version de génération, graine, tentative, hash de contenu).

Le test `prism/Prism.Content.Tests/WorldV2FingerprintTests.cs` (3 tests) épingle les empreintes et vérifie la reproductibilité. Il est exécuté par la matrice CI sous **Windows et Linux**, ce qui fait de l'identité interplateforme une vérification continue et non une relecture.

## 3. Résultats — graines de référence, pack minimal

| Graine | Empreinte (décimal) | Empreinte (hex) | Tentative | Sites | Arbres | Blocs de minerai | Blocs d'eau |
| --: | --: | :-- | --: | --: | --: | --: | --: |
| 12 345 | `4997822281498007506` | `0x455bd4e2ab3897d2` | 0 | 1 | 274 | 606 486 | 3 079 |
| 424 242 | `8232604890241212821` | `0x724016878af8a195` | 0 | 1 | 347 | 655 316 | 11 945 |
| 999 | `15669372783538311224` | `0xd974cb86d7f99038` | 0 | 1 | 304 | 629 488 | 13 451 |

Relevé du 29 novembre 2026. Les trois empreintes sont distinctes : la graine participe bien à l'identité du monde, et non seulement au terrain.

## 4. Reproductibilité et jouabilité vérifiées

- **Reproductibilité intra-build** : chaque graine est générée deux fois ; empreinte, sites d'apparition, compteurs de minerai, d'eau et arbres sont identiques (test `WorldV2GenerationIsReproducibleWithinTheSameBuild`).
- **Jouabilité** : `Attempt = 0` pour les trois graines — aucune tentative de graine dérivée n'a été nécessaire, donc les planchers de ressources (`world.resources.below_floor`) et la sélection de sites sont satisfaits du premier coup, et chaque monde expose un site d'apparition utilisable.
- **Cohérence de contenu** : l'empreinte est calculée avec le `contentHash` du pack compilé ; un contenu différent produit une empreinte différente (`ReferenceWorldSeedsProduceGoldenHashes` couvre déjà cette propriété sur la configuration synthétique).

## 5. Limites assumées

- La mesure a été produite **sous Windows uniquement**. L'identité Linux n'est pas mesurée ici : elle est vérifiée par la matrice CI `prism-dotnet` (`.github/workflows/ci.yml`, `os: [ubuntu-latest, windows-latest]`), qui rejoue ces empreintes à chaque modification de PRISM. Aucun relevé Linux local n'est revendiqué.
- Les empreintes `WorldGenVersion 1` de `Prism.Core.Tests/DeterministicCoreTests.cs` (`ReferenceWorldSeedsProduceGoldenHashes`) **restent valides et inchangées** : elles couvrent une configuration synthétique 32 × 32, alors que le lot L5 épingle le monde du pack livré. Aucun pin existant n'a été déplacé.
- Le hash dépend de la version de génération : toute modification de `worldGenVersion` ou du générateur invalide ces trois valeurs, et doit les re-épingler dans la même PR (§2 des règles de `ISSUES.md`).

## 6. Reproduction

```bash
cd prism
dotnet test Prism.Content.Tests/Prism.Content.Tests.csproj -c Release \
  --filter "FullyQualifiedName~WorldV2FingerprintTests"
```

Relevé complet du lot : `dotnet test prism/Prism.sln -c Release` → **528 réussis / 0 échec** (Architecture 8, Core 242, Contracts 23, Content 54, Viewer 100, Bots 23, Host 78).

## 7. Conséquence

PRISM-037 est close, **G2 est franchie**, le lot **L5** est clos : la feuille de route ne porte plus, côté P3, que des extensions hors périmètre V2. Les prochains lots du plan sont **L6** (performance de l'hôte, PRISM-143 → G1) et **L8/G6** (recette d'installation réelle).
