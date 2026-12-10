# REV-04 — Phase `RandomUpdates` et host (préparation)

**Document** : préparation de REV-04, ticket P1 du [backlog de revue](BACKLOG-REVUE-LIVEX.md)
**Statut** : préparation documentaire ; option B déjà prise (`updates.enabled` obligatoire dans le profil, démarrage refusé sans le drapeau) ; **aucun code, aucun test, aucun profil modifié**
**Date** : 10 décembre 2026
**Branche** : `review/projet-v2`
**Contrat de référence** : SYNE↔PRISM `2.0.0` — [pré-release, non en vigueur](../prism/API_CONTRACTS-2.0.0.md) (§3.3 D8, §16)
**Décisions amont** : [REV-01 — décisions du 10 décembre 2026](REV-01-CONTRAT-TICK-2026-12-10.md) (D8)
**Voir aussi** : [REV-03 — arbitrage des commandes](REV-03-ARBITRAGE-2026-12-10.md) (aucune dépendance)
**Dépend de** : REV-01 — **fait**
**Interdit** : tout recalage d'empreinte dorée. Il appartient à REV-39, en une seule passe (§8).

---

## 1. Objet et méthode

REV-04 demande de « raccorder la phase `RandomUpdates` au host ». Le titre suppose que la phase
n'est pas branchée. La lecture du code dit le contraire : **la phase est branchée et elle tourne**,
mais elle décide de tourner ou non à partir d'un paramètre qui peut manquer en silence. Le vrai
défaut n'est donc pas un branchement manquant : c'est une capacité **muette**.

Sources inspectées, au 10 décembre 2026 :

| Sujet | Source |
| :-- | :-- |
| Branchement de la phase P8 | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` (~1420-1433, ~1468) |
| Lecture du paramètre | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` (`ReadRandomTicksPerRegion`, ~1508-1526) |
| Phase elle-même | `prism/Prism.Host/Ticking/RandomUpdatesTickPhase.cs` |
| Sélection des colonnes et écriture | `prism/Prism.Core/Time/RandomTickProcessor.cs` |
| Propagation d'herbe | `prism/Prism.Core/World/GrassSpreadSystem.cs`, `prism/Prism.Content/GrassSpreadRuleRuntimeCompiler.cs` |
| Validation des paramètres | `prism/Prism.Content/ContentPackCompiler.cs` (~21-52, ~740-753, ~1175-1196) |
| Profils | `prism/content/*/params.json` (8 fichiers) |
| Refus au démarrage | `prism/Prism.Host/Hosting/PrismHostRuntime.cs` (`Prepare`, ~270-300), `HostLifecycleException` (~1650) |
| Empreinte de monde | `prism/Prism.Core/World/WorldGenerator.cs` (~117-129), `prism/Prism.Core/World/WorldGridHasher.cs` |
| Mode couplé | `syne/Simulation.Core/Configuration/CliArgs.cs` (`PrismContentDir`, `:44`), `syne/Simulation.Console/Program.cs` (`:347-352`) |
| Référence documentée | `docs/prism/MANUAL_RUN.md:80`, `docs/prism/G5-R3-PROCEDURE.md:141`, `docs/prism/G5-R3-REPORT.md:38`, `docs/prism/G3-CONTRACT-REPORT.md:37`, `docs/prism/PERF-P9-PROFILE.md:179` |
| Contrat | `docs/prism/API_CONTRACTS-2.0.0.md:105` (P8), `:118-120` (D8), `:396` (tableau des écarts), `:400-425` (§13) |
| Spécification de contenu | `docs/prism/CONTENT_SPEC.md` (table §7, §8 `:288`) |

Aucun test n'a été lancé, aucun build exécuté : ce document décrit ce que le code fait, lu.

---

## 2. Ce que la phase fait réellement

### 2.1 Branchement

`CreateWorldHost` construit la phase et la place dans l'ordre des phases :

- `randomTicksPerRegion = ReadRandomTicksPerRegion(compiledPack?.Parameters)` (`:1420`) ;
- la règle d'herbe n'est compilée que si le pack contient les matériaux `grass` **et** `dirt`
  (`:1421-1427`), sinon `grassSpreadRule` reste `null` ;
- `new RandomUpdatesTickPhase(generatedWorld?.Grid, generatedWorld?.Seed ?? 0,
  randomTicksPerRegion, grassSpreadRule)` (`:1429-1433`) ;
- `WorldTickPhase.RandomUpdates => randomUpdates` (`:1468`).

La phase est donc **branchée**, à sa place dans l'ordre P1…P12, sans phase de remplacement
(`NoOpWorldTickPhase` ne la couvre pas).

### 2.2 Ce qu'elle exécute

`RandomUpdatesTickPhase.Execute` (`RandomUpdatesTickPhase.cs:42-56`) sort immédiatement si
`_world is null`, si `_ticksPerRegion == 0` ou si `_grassSpreadRule is null`. Sinon elle appelle
`RandomTickProcessor.Execute(world, runSeed, tick, ticksPerRegion, GrassSpreadSystem.TrySpread)`,
avec `maxDegreeOfParallelism` laissé à sa valeur par défaut, **1**.

`RandomTickProcessor` (`RandomTickProcessor.cs:41-135`) :

- pour chaque région, tire un départ et un pas premier entre eux depuis
  `(runSeed, flux "randomTicks", tick, clé de région)`, ce qui donne des colonnes **sans doublon**
  dans la région (`:69-98`) ;
- `ticksPerRegion` échantillons par région et par tick, pas par monde ;
- les blocs produits sont écrits **après** la boucle, dans l'ordre des régions, à
  `z = surface + 1` de la colonne échantillonnée (`:105-124`) ;
- refuse `ticksPerRegion` supérieur à l'aire d'une région, à la construction comme à l'exécution.

`GrassSpreadSystem.TrySpread` (`GrassSpreadSystem.cs:26-96`) : la colonne doit être du **sol**
(`dirt`), sans bloc au-dessus, et le tirage `(runSeed, flux "grassSpread", tick, colonne)` doit
passer sous `ChancePermille` ; un voisin cardinal doit alors porter de l'**herbe** pour que la
colonne devienne de l'herbe.

### 2.3 Paramètres réellement lus

| Paramètre | Lecture | Si absent | Si invalide |
| :-- | :-- | :-- | :-- |
| `updates.randomTicksPerChunkPerTick` | `ReadRandomTicksPerRegion` (`:1508-1526`) | **0**, sans message | `InvalidOperationException` si non entier ou négatif |
| `updates.grassSpreadChancePermille` | `GrassSpreadRuleRuntimeCompiler.GetChancePermille` (`:37-58`) | **1000** (toute colonne éligible) | `InvalidOperationException` si non entier ; `ArgumentOutOfRangeException` hors 0…1000 |

Deux défauts différents coexistent donc pour la même capacité : `0` pour le nombre de ticks
aléatoires, `1000` pour la chance d'herbe. Le pack minimal déclare `100`, qui n'est le défaut
d'aucun des deux.

---

## 3. Est-ce que la phase tourne en mode couplé ?

**Oui, quand le host a un monde, et seulement alors.** La chaîne est la suivante :

1. `PrepareWorldRequest.ContentDirectory` est nul par défaut côté SYNE
   (`CliArgs.cs:44`, `string? PrismContentDir = null`).
2. Sans répertoire de contenu, `Prepare` ne compile aucun pack et ne génère aucun monde
   (`PrismHostRuntime.cs:278-300`) : `generatedWorld` reste `null`, donc `_world` est `null` et la
   phase sort à sa première ligne.
3. Avec `--prism-content-dir`, le monde est généré, le pack est compilé, et la phase tourne si le
   pack déclare `updates.randomTicksPerChunkPerTick > 0`.

Les runs couplés de référence passent bien un répertoire :
`--prism-content-dir <prism>/content/minimal`
(`G5-R3-PROCEDURE.md:141-142`, `G5-R3-REPORT.md:38-39`, `G3-CONTRACT-REPORT.md:37-38`,
`PERF-P9-PROFILE.md:179-180`). Dans ces runs, la phase **tourne** : 3 colonnes tirées par région
de 16 × 16 et par tick (`minimal/params.json:16`), soit 768 colonnes par tick sur 256 régions, et
une propagation d'herbe à 100 ‰ par colonne de sol éligible.

**Conclusion factuelle** : le même binaire, la même graine et le même profil peuvent produire un
run où la phase tourne et un run où elle ne tourne pas ; rien dans le flux ne le déclare. C'est
exactement le « piège d'interprétation » de la décision D8.

---

## 4. Les quatre silences à supprimer

| # | Silence | Ce qui se passe aujourd'hui | Effet |
| :-- | :-- | :-- | :-- |
| S1 | Pas de monde (`--prism-content-dir` absent) | phase sortante, aucun message | un run couplé peut n'avoir ni monde physique ni mises à jour |
| S2 | `updates.randomTicksPerChunkPerTick` absent | `0`, aucune erreur (`:1514-1516`) | capacité inactive sans trace |
| S3 | `updates.randomTicksPerChunkPerTick` = 0 | phase sortante (`RandomUpdatesTickPhase.cs:46`) | identique à S2, indistinguable |
| S4 | Matériaux `grass`/`dirt` absents du pack | règle nulle, phase sortante (`:1421-1427`) | un pack peut déclarer des ticks aléatoires et n'en exécuter aucun |

S4 est le plus discret : le pack **déclare** la capacité, le host l'ignore, et rien ne le dit.

---

## 5. Le refus au démarrage (option B, D8)

### 5.1 Où refuser

Au `Prepare`, après compilation du pack et **avant** la génération du monde, avec le mécanisme déjà
en place : `HostLifecycleException(code, message)` (`PrismHostRuntime.cs:~1650`), qui laisse le
host inactif et publie l'erreur. Le host ne doit pas passer à `Ready`.

### 5.2 Code et message attendus

Le contrat n'impose pas de code d'erreur (D8 dit seulement « le démarrage est refusé »). Proposition,
à valider par le propriétaire :

| Élément | Valeur proposée |
| :-- | :-- |
| Code | `capability_not_declared` |
| Message | `The content profile must declare 'updates.enabled' (0 or 1): a random-updates capability is never silently inactive.` |
| Second refus, si `enabled = 1` | `capability_parameter_missing` : `'updates.enabled' is 1 but 'updates.randomTicksPerChunkPerTick' is missing.` |
| Troisième refus, si `enabled = 1` et S4 | `capability_unsupported` : `'updates.enabled' is 1 but the pack defines no 'grass' and 'dirt' materials.` |

Les trois refus sont dans le même esprit : une capacité déclarée active doit avoir ses paramètres
et ses matériaux, et une capacité inactive doit être déclarée.

### 5.3 Forme du drapeau : un entier, pas un booléen

C'est le point que le contrat ne dit pas et qui bloque l'implémentation telle quelle.
`ContentPackCompiler` ne connaît que des **entiers** dans une table de plages
(`ContentPackCompiler.cs:21-52`) : une clé inconnue produit `params.key.unknown` (`:740-744`), une
valeur non numérique produit `params.value.integer.required` (`:747-752`). `"enabled": true` est
donc refusé aujourd'hui par le compilateur, avant même d'atteindre le host.

Deux formes possibles, à trancher :

| Forme | Coût | Effet |
| :-- | :-- | :-- |
| `"enabled": 0 ou 1` (plage 0…1) | une ligne dans `ParameterRanges` et une dans `ParameterObjects` déjà présente | aucun changement de type dans le compilateur ; le contrat doit dire « entier 0/1 » |
| `"enabled": true/false` | exception de type booléen dans `ValidateParameters`, un cas particulier par clé | plus lisible ; change la nature du validateur |
| Défaut implicite (`enabled` absent = 0) | nul | reproduit exactement le silence qu'on veut supprimer : **à écarter** |

---

## 6. Les profils existants et ce qu'ils devront déclarer

Les huit packs du dépôt déclarent déjà le bloc, à l'identique (`params.json:16`) :

| Pack | `updates` actuel | À ajouter |
| :-- | :-- | :-- |
| `minimal` | `randomTicksPerChunkPerTick: 3`, `grassSpreadChancePermille: 100` | `"enabled": 1` |
| `e2-trade-specialized` | idem | `"enabled": 1` |
| `e5-resilience` | idem | `"enabled": 1` |
| `e5-resilience-control` | idem | `"enabled": 1` |
| `e6-economy-scarce` | idem | `"enabled": 1` |
| `e6-economy-abundant` | idem | `"enabled": 1` |
| `e7-cooperation-conflict` | idem | `"enabled": 1` |
| `e7-cooperation-control` | idem | `"enabled": 1` |

Aucun pack n'a besoin de `"enabled": 0` : tous déclarent déjà des ticks aléatoires. Le contrôle
`e5-resilience-control` et `e7-cooperation-control` sont des contrôles **expérimentaux**, pas des
profils sans mises à jour ; ils gardent donc la capacité active.

Quatre fixtures de test écrivent un `params.json` **sans** `updates` et seraient refusées au
démarrage après le changement :

| Fixture | Ligne |
| :-- | :-- |
| `prism/Prism.Host.Tests/PrismHostRuntimeTests.cs` | `:713`, `:786`, `:887` |
| `prism/Prism.Host.Tests/ToolChainHostTests.cs` | `:148` |

Elles devront déclarer `"enabled": 0` (capacité inactive, donc assumée) ou `1` avec ses paramètres.
C'est un bon signe : le refus révèle quatre profils de test qui exerçaient aujourd'hui une
capacité muette.

---

## 7. Tests à écrire ou à étendre

| # | Test | Ce qu'il doit prouver | Où |
| :-- | :-- | :-- | :-- |
| T1 | Drapeau absent | `Prepare` lève `HostLifecycleException` avec le code retenu, le message nomme `updates.enabled`, le host reste inactif | `PrismHostRuntimeTests` |
| T2 | `enabled: 0` | démarrage accepté, aucun tick aléatoire : l'herbe ne bouge pas sur N ticks, quel que soit le tirage | `PrismHostRuntimeTests` |
| T3 | `enabled: 1` | la phase s'exécute : `RandomTickProcessor` est appelé, au moins un bloc change pour une graine et un monde choisis | test d'intégration host |
| T4 | Propagation pilotée par la graine | deux runs même graine : grille d'herbe identique ; deux graines : grilles différentes | `Prism.Core.Tests` (`GrassSpreadSystemTests`) |
| T5 | `enabled: 1` sans `randomTicksPerChunkPerTick` | refus explicite (S2), pas un `0` implicite | `PrismHostRuntimeTests` |
| T6 | `enabled: 1` sans `grass`/`dirt` | refus explicite (S4) | `PrismHostRuntimeTests` |
| T7 | Compilateur | `enabled` hors plage refusé ; clé inconnue toujours refusée ; un pack sans `updates` compile mais ne démarre pas | `Prism.Content.Tests` |
| T8 | Empreinte de phase | le monde après N ticks avec `enabled: 1` est identique à deux exécutions, et diffère de `enabled: 0` | `Prism.Core.Tests` / host |

Tests existants à étendre, sans les affaiblir : `GrassSpreadSystemTests` (séquentiel/parallèle),
`TimeSystemTests` (`RandomTickProcessor` séquentiel/parallèle), `WorldTickPhaseIntegrationTests`
(ordre des phases).

---

## 8. Empreintes : ce que ce changement recale, et ce qu'il ne recale pas

La question posée est directe : **ce changement ne recale aucune empreinte dorée — ou le
contraire ?** Réponse mesurée par lecture, en trois niveaux :

| Niveau | Effet | Preuve lue |
| :-- | :-- | :-- |
| Cellules du monde généré | **inchangées** : la génération tire sa graine de `seed` et de `attemptSeed`, jamais du contenu | `WorldGenerator.cs:66-72` (hash de métadonnées seulement à `:117-129`) |
| Comportement simulé (déplacements, inventaires, événements) | **inchangé** : aucun paramètre de la phase ne change de valeur, seul un drapeau de déclaration est ajouté | §6 |
| `contentHash` des huit packs | **change** : `ComputeContentHash` hache `params.json` canonique | `ContentPackCompiler.cs:1175-1196` |
| `checksum` publié (`WorldHash`) | **change** : le hash de monde inclut `ContentHash` | `PrismHostRuntime.cs:645-665`, `WorldGridHasher.ComputeWorldHash(..., ContentHash)` |
| Reprise de checkpoint | **refusée** avec un ancien pack : le `contentHash` est vérifié à `Prepare` et sert de clé | `PrismHostRuntime.cs:285-292`, `:448-468`, `:966-975` |
| Empreintes épinglées (R1 `70455f3b3b4068e6`, neuf de `DeterministicCampaignTests`) | **inchangées** : elles hachètent les événements et observations de tick, pas les trames `checksum` | `docs/prism/TESTING.md:54` |
| `793A8996297CF2562ABB112F638995BAD8D40CD843CE8CA4608712257F04AA82` (hash du pack minimal, cité dans cinq documents) | **devient faux** : il change dès qu'un fichier du pack change | `MANUAL_RUN.md:80` et les quatre autres citations |

Donc : **aucune empreinte de trajectoire ne bouge, mais l'identité du contenu et la valeur
`checksum` publiée bougent.** Or `DETERMINISM.md` §4 définit l'empreinte de « Run » comme la suite
des empreintes de monde aux ticks `k × checksumIntervalTicks` — et cette empreinte inclut
`ContentHash`. Deux lectures possibles, et c'est une décision :

- **Lecture stricte** : REV-04 recale l'empreinte de Run et le hash documenté → il rejoint la passe
  unique REV-39, conformément à la règle « aucun ticket ne recale seul ».
- **Lecture par comportement** : le comportement ne change pas ; seuls l'identité du pack et la
  valeur `checksum` changent, et le hash documenté s'actualise dans le même commit → REV-04 peut
  être validé sans attendre.

Le contrat actuel tranche dans le sens étroit : « Une empreinte dorée ne bouge que si le
comportement, le flux de commandes ou le flux d'événements change » (`:402-403`). Sous cette
définition, REV-04 **ne recale rien**. Mais la définition de `DETERMINISM.md` §4 est plus large que
celle du contrat : c'est une contradiction de définitions, signalée en §10 (Z1) et non corrigée.

Une variante éviterait tout : porter le drapeau **hors** du pack haché (option de profil côté
host). Elle contredit la décision D8 (« le profil déclare ») et n'est donc pas retenue ici ; elle
est mentionnée pour montrer que le coût du hash vient du choix de l'emplacement, pas du drapeau.

---

## 9. Critères d'acceptation

1. Un profil avec la capacité active exécute `RandomTickProcessor` **puis** son consommateur, et un
   test le prouve par un changement de bloc attribué à la phase (T3).
2. Un test piloté par la graine prouve la propagation d'herbe et son empreinte (T4, T8).
3. Un profil sans cette capacité le **déclare** (`enabled: 0`) et le host ne prétend pas que la
   phase est active (T2).
4. Le drapeau absent est refusé au démarrage, avec un code et un message qui nomment
   `updates.enabled` ; le host ne passe pas à `Ready` (T1).
5. Une capacité déclarée active sans son paramètre, ou sans ses matériaux, est refusée (T5, T6).
6. Aucun profil existant ne perd la capacité : les huit packs déclarent `enabled: 1`.
7. Aucun test existant n'est affaibli ; les quatre fixtures sans `updates` déclarent explicitement.
8. Aucun recalage d'empreinte n'est fait dans ce ticket ; si le propriétaire retient la lecture
   stricte du §8, la mise à jour du hash documenté et de la valeur `checksum` est portée par REV-39.
9. PRISM-040…045 sont vérifiés avant création du ticket (`docs/prism/ISSUES.md`).

---

## 10. Frictions et contradictions avec le contrat — signalées, non corrigées

**Z1 — Deux définitions de l'empreinte de run.**
`API_CONTRACTS-2.0.0.md:402-403` : une empreinte ne bouge que si le comportement, les commandes ou
les événements changent. `docs/prism/DETERMINISM.md:52` : l'empreinte de Run est la suite des
empreintes de **monde**, et l'empreinte de monde inclut `contentHash`. Un ajout de drapeau est donc
« sans effet » pour l'un et « recalage » pour l'autre (§8).

**Z2 — Le contrat dit que la phase dépend de `updates.enabled` ; le code la fait dépendre de
`updates.randomTicksPerChunkPerTick`.**
`API_CONTRACTS-2.0.0.md:118-120` et `:396` décrivent l'exigence D8 ; le code lit l'autre clé
(`PrismHostRuntime.cs:1508-1526`). Ce n'est pas une contradiction interne du contrat : c'est
l'écart que REV-04 doit fermer. Il est signalé parce que le texte est déjà écrit au présent.

**Z3 — Type du drapeau non spécifié, et incompatible avec le validateur actuel.**
Le contrat écrit `updates.enabled` sans type ; le compilateur n'accepte que des entiers
(`ContentPackCompiler.cs:21-52`, `:740-753`). Voir §5.3.

**Z4 — La table de `CONTENT_SPEC.md` nomme la clé sans son préfixe.**
La table §7 liste `randomTicksPerChunkPerTick` avec le défaut `3` ; la clé réelle est
`updates.randomTicksPerChunkPerTick` et son défaut dans le code est `0`, pas `3`. Les deux
informations sont fausses l'une sans l'autre.

**Z5 — `perChunk` dans le nom, `perRegion` dans le code.**
`ReadRandomTicksPerRegion`, `ticksPerRegion`, `RandomTickProcessor.Execute(..., ticksPerRegion, ...)`
appliquent le nombre **par région**. L'égalité n'est vraie que parce que la région vaut un chunk de
16 × 16 dans les packs actuels ; un pack avec une autre taille de région rendrait le nom faux.

**Z6 — Deux défauts pour la même capacité.**
`randomTicksPerChunkPerTick` absent vaut `0` ; `grassSpreadChancePermille` absent vaut `1000`
(`GrassSpreadRuleRuntimeCompiler.cs:37-58`), alors que la spécification annonce `100` pour le pack
minimal. Aucun des deux défauts n'est celui du pack livré.

**Z7 — Le mode couplé n'a pas de monde par défaut.**
`PrismContentDir` est nul par défaut (`CliArgs.cs:44`) et `Prepare` ne génère alors aucun monde
(`PrismHostRuntime.cs:278-300`). Le contrat P8 suppose un monde et des régions : il ne dit pas que
sans répertoire de contenu, P8 n'existe pas.

Ces sept points ne sont pas corrigés ici ; `API_CONTRACTS-2.0.0.md`, `CONTENT_SPEC.md` et
`DETERMINISM.md` ne sont pas modifiés.

---

## 11. Ce que ce document ne fait pas

- Il n'ajoute ni `updates.enabled` dans un pack, ni validation dans le host ou le compilateur.
- Il ne choisit pas le type du drapeau ni le code d'erreur : propositions en §5, décisions en §12.
- Il ne lance aucun test, aucun build ; le nombre de blocs changés par la phase n'est pas mesuré,
  seule sa mécanique est lue.
- Il ne recale aucune empreinte et ne met pas à jour le hash `793A…` cité dans cinq documents.
- Il ne corrige aucune des sept frictions du §10.

---

## 12. Points qui appartiennent à Donovan

| # | Point | Pourquoi il n'appartient pas à l'implémentation |
| :-- | :-- | :-- |
| D-a | Type du drapeau : entier `0|1`, booléen (avec exception dans le validateur), ou autre | le contrat écrit `updates.enabled` sans type ; le validateur n'accepte que des entiers |
| D-b | Code et message d'erreur du refus (§5.2) | le contrat impose le refus, pas son identité ; ECHOS et le Launcher lisent ces codes |
| D-c | Refuser aussi `enabled: 1` sans `grass`/`dirt` (S4) ou accepter une phase inerte déclarée | c'est une règle de contenu, pas de code |
| D-d | Lecture stricte ou par comportement de l'empreinte (§8) : REV-04 seul, ou REV-04 avec REV-39 | règle de recalage unique de REV-01 §10.2 |
| D-e | Qui met à jour `793A…` et les cinq documents qui le citent, et quand | référence de run publiée |
| D-f | Faut-il aligner Z4 (`CONTENT_SPEC.md`, clé sans préfixe) et Z5 (`perChunk` vs `perRegion`) | texte de spécification |
| D-g | Confirmer PRISM-040…045 comme tickets de référence | vérification GitHub, pas lecture de code |

---

## Mises à jour

| Date | Changement | Motif |
| :-- | :-- | :-- |
| 10 décembre 2026 | Préparation de REV-04 : phase déjà branchée, quatre silences, refus de démarrage, huit profils, effet sur les empreintes, sept frictions | REV-04 du backlog de revue |
