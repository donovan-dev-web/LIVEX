# REV-68 — Fusion de la monographie, édition 2

**Date** : 12 décembre 2026
**Composant** : documentation (monographie, édition 2) ; dépôt entier pour les contrôles
**Décision du propriétaire** : la monographie est validée et fermée ; la mise en page sort du périmètre, le livre sera composé le jour de l'impression.
**Statut** : [VÉRIFIÉ — fusion faite, deux conflits tranchés, sept contrôles repassés, aucune régression]

---

## 1. La fusion

`monographie/charte` entre dans `review/projet-v2` par un commit de fusion `66687f9`, depuis le worktree principal (`D:\LIVEX`), pas depuis `D:\LIVEX-monographie`.

| Élément | Valeur |
| :-- | :-- |
| Commits fusionnés | 15 (`6fff66c` → `d9f1783`) |
| Fichiers | 56 (5 988 insertions, 255 suppressions) |
| Base de fusion | `1eed14d`, la tête de `docs/maj` |
| Conflits | 2, tous deux `modify/delete` |

Le livre arrive complet : 28 chapitres, 9 annexes, bibliographie, avant-propos, conventions de lecture, sommaire, journal des éditions, et les quatre documents de travail (cartographie, analyse, charte, plan).

### Les deux conflits

**`04b-projet-vision-architecture.md`** — supprimé par la branche (le chapitre 4b a été fusionné dans le chapitre 6), modifié par nous (REV-66 avait retiré la mention Unreal de son tableau). Résolution : la suppression est acceptée, et **la correction est reportée dans le chapitre 6**, à l'endroit exact où le tableau a atterri :

```text
| PRISM | représentation du monde simulé | monde .NET autoritaire, rendu facultatif | … |
```

La version d'origine disait « représentation Unreal, via PRISM-LDK ». La correction de REV-66 tient donc toujours, dans le chapitre qui porte désormais le tableau.

**`07-prism/05-prism-v2.md`** — supprimé par la branche (le chapitre est devenu le chapitre 13), modifié par nous (même purge). Résolution : la suppression est acceptée sans report, parce que le chapitre 13 porte déjà le fait, et mieux : sa section 13.9 date le retrait des paquets Unreal et de l'entrée de greffon au 12 décembre 2026, et écrit noir sur blanc que décrire un rendu Unreal au présent serait faux. La correction de REV-66 y est couverte ; la recopier aurait ajouté une redite.

Aucun conflit de contenu : les deux branches ne se disputaient que ces deux fichiers, et la branche ne touche ni le code, ni le site, ni l'installateur.

## 2. Les trois points de relecture tranchés

### 22.3 — la forme « version 0.1 »

**Déjà tranché par la fusion, dans le bon sens.** La relecture signalait « La version 0.1 cible Windows et Linux » là où l'avant-propos écrit « Launcher 0.1.0 ». Le chapitre a changé de numéro (22 → 19) et la phrase est désormais : « La version 0.1.0 cible Windows et Linux ; macOS n'est pas prévu. » Vérification faite sur tout le livre : plus aucune version de composant n'est écrite sans son troisième chiffre. Rien à corriger.

### 24.4 — la réserve de débit sans valeur

**Tranché en citant la valeur, avec sa machine, sa version et son protocole.** Le chapitre affirmait un plafond sans le chiffrer, puis assumait l'absence : « une valeur de débit recopiée sans sa machine et sans sa version promet plus qu'elle ne prouve ». Une réserve qui ne cite rien ne se vérifie pas ; le lecteur ne peut que croire.

Le relevé qui porte la mesure est `docs/governance/LIVEX-PERFORMANCE-2026-10.md` (§ 5, mesures du 19 octobre 2026). Le chapitre dit maintenant :

> à 100 agents, la pile SYNE et ECHOS tient environ 13,1 ticks par seconde, analyse à chaque tick ; au-delà, l'ingestion ECHOS, mono-thread, borne la pile. Le relevé donne la machine (un poste de bureau, Intel Core i7-8750H, 15,8 Go, Windows 11, .NET 10.0.402), la version du moteur et le protocole (100 agents, en direct, analyse à chaque tick), et il date ses mesures du 19 octobre 2026.

**Un fait du livre était faux, et il est corrigé** : le chapitre attribuait le plafond à « un goulot dans la perception ». Le relevé nomme l'ingestion ECHOS, mono-thread, avec l'analyse à chaque tick. La règle R03 de la charte donne raison au dépôt sur le livre ; le texte suit le relevé. La leçon est conservée, et la phrase qui assumait l'absence est remplacée par celle qui dit à quelles conditions la valeur se vérifie.

L'annexe I reçoit la source, avec sa date : `docs/governance/LIVEX-PERFORMANCE-2026-10.md`, 19 octobre 2026, cité.

### 19.11 — le couple de dates

**Tranché en gardant une seule date, celle du fait cité.** La section (devenue 20.11 après renumérotation) citait sa source avec deux dates : « relevé du 30 septembre 2026, mis à jour le 7 octobre 2026 ». La charte interdit qu'une même version porte deux dates — c'est le défaut qu'elle cite comme le plus coûteux de l'édition 1.

Le fait qui compte est le relèvement du plafond d'entrée de 4 à 16 Gio, daté du 7 octobre 2026 dans `docs/launcher/PACKAGE_FORMAT.md`. La citation devient : « (annexe I, relevé du 7 octobre 2026) », et l'annexe I porte cette date pour le chapitre 20.

**Un défaut du dépôt, déclaré et non corrigé** : l'en-tête de `PACKAGE_FORMAT.md` dit « Dernière mise à jour : 30 septembre 2026 » alors que son propre tableau porte un fait du 7 octobre 2026. C'est l'origine du couple de dates. Le corriger est une modification de documentation hors périmètre de cette fusion ; le livre, lui, ne porte plus qu'une date.

### Ce qui n'est pas figé

La date du livre et le journal des éditions ne sont pas touchés. Le journal garde sa ligne « Édition 2, 12 décembre 2026 » telle que la branche l'a écrite ; aucune date d'arrêt n'est ajoutée, aucune mention d'impression n'est posée. C'est l'affaire du jour de l'impression.

## 3. Les sept contrôles après fusion

| Contrôle | Résultat |
| :-- | :-- |
| PRISM (`prism/Prism.sln`) | **588** réussis, 0 échec (9 + 25 + 268 + 100 + 63 + 24 + 99) |
| SYNE (`syne/Syne.sln`) | **879** réussis, 0 échec (643 + 236) |
| Launcher (`launcher/Launcher.sln`) | **238** réussis, 4 ignorés, 0 échec (20 + 36 + 182) |
| Installateur (`installer/Setup.sln`) | **121** réussis, 0 échec (76 + 7 + 32 + 6) |
| `check_versions.py` | code 0 |
| `scripts/check_docs.py` | code 0, aucun écart bloquant, 250 dettes |
| Site (`cd site && npm run build`) | code 0, 88 URL au sitemap |

La fusion ne touche aucun fichier de code : ces sept contrôles sont là pour le prouver, pas pour corriger. Aucun n'a bougé par rapport à REV-67.

## 4. Les neuf tests de PRISM : ils n'ont jamais disparu

**Réponse courte : aucun test n'a été supprimé ni déplacé. Le chiffre 579 de REV-67 était une erreur de comptage de ma part, pas une perte.**

La cause est précise. Dans REV-67, la commande de contrôle était :

```bash
dotnet test prism/Prism.sln -c Release --nologo -v q | grep -E "Échoué!|Réussi!" | tail -6
```

`Prism.sln` contient **sept** projets de test, pas six. `tail -6` a coupé la première ligne de la sortie, celle de `Prism.Architecture.Tests`, et j'ai additionné les six lignes restantes : 25 + 268 + 100 + 63 + 24 + 99 = 579. La ligne coupée portait 9 tests. 579 + 9 = 588, le chiffre de REV-65 et de REV-66, qui était juste.

Les neuf tests sont ceux de `prism/Prism.Architecture.Tests` :

| Fichier | Test | Cas |
| :-- | :-- | :-- |
| `ManifestTests.cs` | `ViewerManifestDeclaresASingleConnectArgument` | 1 |
| `WorldArchitectureTests.cs` | `CoreHasNoExternalOrProjectReferences` | 1 |
| `WorldArchitectureTests.cs` | `CoreDoesNotReferenceGraphicsLibraries` | 1 |
| `WorldArchitectureTests.cs` | `DeterminismGuardDetectsForbiddenTypesAndClockAccess` | 5 (`InlineData` : `float`, `double`, `DateTime.Now`, `DateTime.UtcNow`, `Random`) |
| `WorldArchitectureTests.cs` | `CoreSourcesPassDeterminismGuard` | 1 |

Ce sont les gardes d'architecture : le noyau PRISM ne référence ni projet ni bibliothèque graphique, le manifeste du viewer ne déclare qu'un argument de connexion, et le garde-fou de déterminisme attrape les types interdits et l'accès à l'horloge. Ils tournent, ils passent, et ils n'ont pas bougé : `git diff 003f081..HEAD -- prism/Prism.Architecture.Tests prism/Prism.sln` est vide. Le seul fichier de PRISM modifié depuis REV-65 est `TickPayloadCeilingTests.cs`, et c'est un renommage de méthode privée (`RunRealWorld` → `RunOnRealWorld`), sans effet sur le nombre de cas.

**Ce qui est corrigé dans la méthode** : la commande de contrôle de ce tour ne tronque plus la sortie (`tail -8`), et le tableau ci-dessus donne les sept lignes. Le chiffre de référence de PRISM est **588**, et il l'a toujours été.
