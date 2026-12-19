# RUN_PLAN.md — Contrat « plan de run » (lot 1)

**Composant** : LIVEX (Launcher) / SYNE / PRISM
**Statut** : [STABLE] — lot 1 du 18 décembre 2026
**Version de schéma** : `1`
**Objets** : `Launcher.Protocol.Model.RunPlan`, `RunPlanFields`, `RunPlanEngine`

---

## 1. Objet

Le plan de run est la **configuration résolue d'un run** : identité, population,
monde, déroulement, graine, cadence, sauvegarde et sorties. Il est :

- **la source unique de la fenêtre « Plan de run »** (lot 5) : le catalogue
  `RunPlanFields` porte la clé, la section, le libellé lisible, le type, la valeur
  par défaut et les bornes de chaque champ ;
- **la source de ce que le moteur reçoit** : `RunPlan.EngineConfigOverlay()` produit
  la surcouche JSON passée à SYNE par `--config`, et les champs de premier niveau
  donnent les arguments CLI (voir §5) ;
- **archivé lisible** dans le `.livexp`, dans
  `runs/RUN-nnnn/config.resolved.json`, bloc `runPlan` (voir §6).

Il ne contient aucune valeur de transport (port, jeton, identifiant de
corrélation, horodatage, chemin de travail) : deux plans identiques produisent le
même document octet pour octet.

## 2. Structure

```json
{
  "schema": 1,
  "identity": { "name": "...", "notes": "..." },
  "population": { "agents": 50, "seed": 0 },
  "world": {
    "coupled": true,
    "packId": "livex_minimal",
    "packVersion": "0.1.0",
    "contentHash": "...",
    "seed": 0,
    "seedStrategy": "fixed"
  },
  "execution": {
    "kind": "bounded",
    "runCount": 1,
    "ticksPerRun": 1000,
    "ticksPerSecond": 1000,
    "failurePolicy": "continue",
    "maxRetries": 1,
    "seedStrategy": "derived",
    "explicitSeeds": null,
    "maxTicksPerSecond": 1.0,
    "restoreCheckpointId": null,
    "autoSave": {
      "enabled": true,
      "everyTicks": 500,
      "retain": 3,
      "checkpointOnStop": true
    }
  },
  "outputs": {
    "archiveDirectory": null,
    "archiveFormat": "livexp",
    "emergenceReport": true,
    "runLogs": true
  },
  "configOverlay": null
}
```

### 2.1 Déroulements

| `execution.kind` | Nature | Champs actifs |
| :-- | :-- | :-- |
| `bounded` | Borné · headless : N runs × T ticks, sans viewer | `runCount`, `ticksPerRun`, `ticksPerSecond`, `failurePolicy`, `maxRetries`, `seedStrategy`, `explicitSeeds` |
| `continuous` | Continu · visible : session sans durée fixe, avec le viewer PRISM | `maxTicksPerSecond`, `restoreCheckpointId`, `autoSave` |

Un run borné n'ouvre jamais le viewer. Un run continu exige le viewer.
`configOverlay` porte les clés SYNE avancées (besoins, modules, ressources,
actions, communication, groupes, reproduction, saisons, territoires…) ; les
champs de premier niveau du plan sont autoritaires et écrasent la surcouche sur
leurs propres clés (`agents.initialCount`, `random.seed`, `world.externalWorld`,
`simulation.maxTicks`, `simulation.ticksPerSecond` en borné).

## 3. Champs, valeurs par défaut, bornes et libellés

Catalogue machine : `RunPlanFields.All` (`Launcher.Protocol.Model.RunPlanFields`).

| Clé | Section | Libellé | Type | Défaut | Bornes / valeurs | Essentiel |
| :-- | :-- | :-- | :-- | :-- | :-- | :--: |
| `identity.name` | Identité et sortie | Nom | string | `""` | non vide | oui |
| `identity.notes` | Identité et sortie | Notes | string | `null` | — | oui |
| `outputs.archiveDirectory` | Identité et sortie | Dossier d'archive | path | `null` | lecture seule (posé par l'installateur) | oui |
| `population.agents` | Population | Agents | integer | `50` | `[1, 100000]` | oui |
| `population.seed` | Population | Graine | integer | `0` | `[0, 9223372036854775807]` | oui |
| `world.coupled` | Monde | Couplage PRISM | boolean | `true` | — | oui |
| `world.packId` | Monde | Pack PRISM | string | `livex_minimal` | requis si couplé | oui |
| `world.packVersion` | Monde | Version du pack | string | `0.1.0` | — | oui |
| `world.contentHash` | Monde | Empreinte du pack | hex | `null` | lecture seule (catalogue PRISM) | oui |
| `world.seed` | Monde | Graine du monde | integer | `0` | `[0, 9223372036854775807]` | oui |
| `world.seedStrategy` | Monde | Stratégie de graine du monde | enum | `fixed` | `fixed`, `derived` | oui |
| `execution.kind` | Déroulement | Déroulement | enum | `bounded` | `bounded`, `continuous` | oui |
| `execution.runCount` | Déroulement | Runs | integer | `1` | `[1, 65535]` | oui |
| `execution.ticksPerRun` | Déroulement | Ticks par run | integer | `1000` | `>= 1` | oui |
| `execution.ticksPerSecond` | Déroulement | Cadence | integer | `1000` | `[1, 100000]` t/s | oui |
| `execution.failurePolicy` | Déroulement | Politique d'échec | enum | `continue` | `continue`, `stop`, `retry`, `tolerate` | non |
| `execution.maxRetries` | Déroulement | Tentatives maximales | integer | `1` | `>= 1` | non |
| `execution.seedStrategy` | Déroulement | Stratégie de graines | enum | `derived` | `derived`, `explicit`, `derivedHashed`, `random` | non |
| `execution.explicitSeeds` | Déroulement | Graines explicites | list | `null` | au moins `runCount` si `explicit` | non |
| `execution.maxTicksPerSecond` | Déroulement | Cadence maximale | number | `1.0` | `]0, 1000]` t/s | oui |
| `identity.runId` | Identité et sortie | Run-id | string | `null` | conservé à la reprise (lecture seule) | non |
| `execution.restoreCheckpointId` | Déroulement | Reprise (checkpoint) | string | `null` | identifiant `[A-Za-z0-9][A-Za-z0-9._-]{0,127}` | oui |
| `resume.active` | Déroulement | Reprise active | boolean | `false` | — | non |
| `resume.originCheckpointId` | Déroulement | Checkpoint d'origine | string | `null` | requis si `resume.active` | non |
| `resume.originRunId` / `resume.originName` | Déroulement | Identité d'origine | string | `null` | lecture seule | non |
| `execution.autoSave.enabled` | Déroulement | Sauvegarde automatique | boolean | `true` | — | oui |
| `execution.autoSave.everyTicks` | Déroulement | Intervalle de sauvegarde | integer | `500` | `[1, 10 000 000]` ticks | non |
| `execution.autoSave.retain` | Déroulement | Checkpoints conservés | integer | `3` | `[1, 1 000]` | non |
| `execution.autoSave.checkpointOnStop` | Déroulement | Checkpoint à l'arrêt | boolean | `true` | — | non |
| `outputs.archiveFormat` | Sorties | Format d'archive | enum | `livexp` | `livexp` (lecture seule) | non |
| `outputs.emergenceReport` | Sorties | Rapport d'émergence ECHOS | boolean | `true` | — | non |
| `outputs.runLogs` | Sorties | Journaux du run | boolean | `true` | — | non |
| `configOverlay` | Avancé | Surcouche SYNE (JSON) | object | `null` | objet JSON | non |

### 3.0 Identité et reprise (décision 10)

Un run qui reprend garde la **même identité** : `identity.runId`, `identity.name`,
son dossier de run et son `.livexp`. `RunPlan.TryEnterResume(origin, checkpointId)`
refuse les champs verrouillés modifiés et rend les causes, sans jamais créer un
nouveau run :

| Champ verrouillé | Champs comparés | Cause rendue |
| :-- | :-- | :-- |
| graine | `population.seed` | `population.seed : champ verrouillé « graine » — …` |
| monde | `world.coupled`, `world.seed` | `world.seed : champ verrouillé « monde » — …` |
| pack | `world.packId`, `world.packVersion`, `world.contentHash` | `world.contentHash : pack modifié — pack attendu …, empreinte attendue …, empreinte trouvée …` |
| population | `population.agents` | `population.agents : champ verrouillé « population » — …` |
| identité | `identity.runId`, `identity.name` | `identity.runId : champ verrouillé « identité » — …` |

Quand la reprise est acceptée, le plan porte `resume = { active: true,
originCheckpointId, originRunId, originName }`. Côté moteur, SYNE relit le
manifeste du checkpoint **avant** restauration et refuse avec la même cause écrite
(graine explicite différente, population différente, pack modifié, configuration
différente), code de sortie 2.

### 3.1 Validation

`RunPlan.Validate(installedPacks?)` rend une liste d'erreurs nommées par champ
(chemin JSON complet : `population.agents`, `execution.maxTicksPerSecond`,
`world.packId`…). Quand la liste des packs installés est fournie (issue de
`prism-host --list-packs`, §4), elle ajoute :

- **pack absent** : `world.packId : pack absent — pack « … » version « … » n'est pas installé.` ;
- **pack modifié** : `world.contentHash : pack modifié — pack attendu …, empreinte attendue …, empreinte trouvée ….`
  (règle de refus de reprise, décision 10 du 18/12/2026).

## 4. Commandes de support (lot 1)

### 4.1 Validation sans run — `syne --validate-config <fichier.json>`

```
dotnet Simulation.Console.dll --validate-config plan.json [--simulation reference] [flags CLI]
```

- Code de sortie **0** : configuration valide, message `Configuration valide.` sur stdout ;
- Code de sortie **2** : configuration invalide ou fichier illisible, erreurs nommées
  par champ sur stderr (`agents.initialCount : type invalide …`,
  `communication.relayEnabeld : clé inconnue.`, `simulation.ticksPerSecond : doit être > 0 …`) ;
- **aucun run n'est démarré**, aucun dossier de travail ni résultat n'est créé ;
- les flags CLI éventuels (`--simulation`, `--max-ticks`, `--seed`, `--disable`,
  `--production`…) sont appliqués avant la validation finale ;
- `--validate-config` et `--config` ne se combinent pas.

### 4.2 Liste des packs — `prism-host --list-packs <racine-du-contenu>`

```
prism-host --list-packs content/
```

Imprime un JSON `livex.prism.packs.v1` :

```json
{
  "schema": "livex.prism.packs.v1",
  "packs": [
    {
      "id": "livex_minimal",
      "version": "0.1.0",
      "directory": "…/content/minimal",
      "contentHash": "0E29A101…",
      "valid": true,
      "errors": []
    }
  ]
}
```

- Chaque pack est compilé à la demande, **sans lancer de monde ni de simulation** ;
- un pack invalide reste listé avec `valid: false`, `contentHash: null` et ses
  erreurs (`code`, `path`, `message`) ;
- ordre déterministe par chemin relatif ; code 2 si la racine n'existe pas ;
- l'empreinte est la même que `prism-host --content-hash <dossier>` et que celle
  vérifiée par PRISM à la reprise : deux appels successifs donnent la même valeur
  tant que le pack n'a pas changé.

## 5. Résolution vers le moteur et règles de priorité

Ordre de résolution de la configuration SYNE :

1. **défauts intégrés** ou profil explicite `--simulation reference` ;
2. **surcouche `--config`** (fichier JSON partiel) — en mode plan, c'est
   `RunPlan.EngineConfigOverlay()` ;
3. **flags CLI**, prioritaires sur la surcouche.

Règles de priorité écrites (mode couplé et mode continu) :

| Grandeur | Priorité (de la plus forte à la plus faible) | Argument |
| :-- | :-- | :-- |
| Population initiale | `--prism-agents` > `agents.initialCount` de la configuration résolue | `--prism-agents` n'est pas requis : sans lui, SYNE prend `agents.initialCount` du plan |
| Graine SYNE (couplé) | `--prism-seed` > graine restaurée du checkpoint > `random.seed` de la configuration résolue (défaut du profil : `12345`) | plus aucune retombée silencieuse sur `1` |
| Graine du monde PRISM | `world.seed` du plan, passé par `--prism-seed` à SYNE et par `--seed` à l'hôte PRISM | un run continu transmet aussi `--prism-seed` |
| Horizons | `--prism-ticks` (borné couplé) / `--max-ticks` (borné) ; le continu n'a pas d'horizon fixe | — |
| Cadence | borné : `simulation.ticksPerSecond` / `execution.ticksPerSecond` ; continu : `execution.maxTicksPerSecond` par `--prism-ticks-per-second` | réglable à chaud via la surface de contrôle SYNE |

En mode continu (session viewer), le Launcher transmet désormais à SYNE :
`--config <surcouche>` et `--prism-seed <graine>`, en plus de
`--prism-agents`, `--prism-content-dir`, `--prism-standby`,
`--prism-checkpoint-dir` et `--prism-ticks-per-second`.

Arguments associés au plan (rappel) :

| Champ du plan | Argument / clé transmise |
| :-- | :-- |
| `population.agents` | `agents.initialCount` (surcouche) et `--prism-agents` |
| `population.seed` | `random.seed` (surcouche) et `--seed` |
| `world.coupled` | `world.externalWorld` (surcouche), `--prism-url`, `--prism-content-hash`, `--prism-content-dir` |
| `world.seed` | `--prism-seed` (SYNE), `--seed` (hôte PRISM) |
| `world.packId` / `world.packVersion` | sélection du dossier de pack ; `--prism-content-hash` porte `world.contentHash` |
| `execution.kind = bounded` | `--headless`, `--max-ticks` / `--prism-ticks`, `--ticks`, `simulation.maxTicks`, `simulation.ticksPerSecond`, `--prism-ticks-per-second` |
| `execution.autoSave.*` | `--checkpoint-enabled`, `--checkpoint-interval`, `--checkpoint-retain`, `--checkpoint-on-stop` (hôte PRISM, `ToHostArguments()`) |

### 5.1 Liste et statut des checkpoints (lot 2)

`GET /api/control/checkpoints` (Bearer) sur SYNE couplé renvoie
`livex.syne.checkpoints.v1` : `latest` (plus grand tick complet),
`checkpoints[]` (`checkpointId`, `tick`, `savedAtUtc`, `sizeBytes`,
`fingerprint`, `contentHash`, `runId`, `seed`, `agents`, `packId`,
`packVersion`, `origin`, `complete`, `error`), `saveStatus` (dernière sauvegarde
manuelle : `idle`/`queued`/`running`/`succeeded`/`failed` + `error`),
`lastAutomaticSave`. Un snapshot orphelin est listé `complete: false` et n'est
jamais `latest`. Le Launcher lit cette route par
`OrchestrationFacade.ListPrismCheckpointsAsync()` ; le `POST /api/control/checkpoint`
202 renvoie `state: queued` et `statusUrl: /api/control/checkpoints`.
| `execution.kind = continuous` | `--prism-standby`, `--prism-restore-checkpoint`, `--prism-ticks-per-second`, options de sauvegarde PRISM (lot 2) |

## 6. Archive

À chaque run achevé, `runs/RUN-nnnn/config.resolved.json` porte le bloc
`runPlan` produit par `RunEngineProfile.BuildRunPlan(spec, definition)` : le
paquet `.livexp` est donc lisible sans le Launcher et sans relire le code. Le
document reste déterministe pour un même run.

## 7. Exemple documenté

[`examples/run-plan.example.json`](examples/run-plan.example.json) : run borné
couplé, 50 agents, graine SYNE 42, monde `livex_minimal` 0.1.0 graine 42, 1 run
de 2 500 ticks à 10 t/s, sauvegarde automatique par défaut, rapport ECHOS
demandé, surcouche SYNE limitée à deux besoins.

## 8. Lancement réel depuis le plan (lot 7)

La fenêtre « Plan de run » émet une `RunPlanLaunchRequest` ; la coquille
(`LauncherShellViewModel.AcceptLaunchRequestAsync`) la confie à
`OrchestrationFacade.RunBoundedAsync` ou `StartContinuousAsync`. Avant tout
démarrage, le préflight refuse avec une cause lisible : plan invalide
(`RunPlan.Validate()`), composant absent (`syne`, `prism-host` si couplé,
`prism-viewer` si continu), pack absent/invalide/modifié (via
`prism-host --list-packs`, empreinte comparée à `world.contentHash`), surcouche
refusée par `syne --validate-config <temp> --simulation reference`. Aucun
processus n'est laissé à moitié lancé.

- **Borné headless** : conversion du plan en `ExperimentDefinition`
  (`RunPlanExecutionMapper.ToExperimentDefinition`) avec un identifiant de
  campagne unique `RUN-<horodatage>-<suffixe>`, exécution réelle par
  `CampaignRunner` + `ProcessRunExecutor` (SYNE + hôte PRISM, sans viewer),
  progression relayée (`tick N/T`), annulation par `StopBoundedAsync` (paquet
  récupérable), puis archive `.livexp` scellée dans la Bibliothèque.
- **Continu visible** : hôte PRISM `--prepare` (`--seed world.seed`,
  `--content <pack>`, sauvegarde du plan), SYNE `--prism-standby`
  (`--seed population.seed`, `--prism-seed world.seed`, `--config`, cadence
  `maxTicksPerSecond`), puis viewer. La fiche du run expose Play/Pause
  (relais viewer → hôte PRISM), Arrêter le run, Arrêter la session, checkpoint
  manuel, cadence à chaud, avec la cause de chaque bouton indisponible.
- **Reprise** : depuis la fiche Run ou la Bibliothèque, activée seulement si
  REV-12 est clos, le run est arrêté et récupérable, un checkpoint est
  disponible, le pack n'a pas changé et graine/population/pack sont connus
  (sinon cause par ligne). Le plan de reprise conserve `analyticalRunId`,
  `experimentId` et `RUN-0001` : même dossier `workspace/runs/<id>`, même
  archive `.livexp` (scellée dans un temporaire puis remplacée atomiquement).
- **Cohérence** : la barre de pile et le Panneau Système suivent les processus
  réels ; Bibliothèque et fiche sont rafraîchies après lancement, arrêt ou
  reprise.

## 9. Résultats et analyse dans la fiche Run (lot 8)

Une fois un run terminé ou archivé (borné ou continu, y compris `Annule` scellé à
l'arrêt), la fiche Run se suffit à elle-même : tout ce qu'elle montre vient du
paquet `.livexp` ou de l'index local de la Bibliothèque.

### 9.1 Ce que montre la fiche

| Élément | Source réelle |
| :-- | :-- |
| Nom, run-id, identité | `runs/index.json`, `runs/<run>/run.json`, `runPlan.identity` de `config.resolved.json` |
| Déroulement et statut | `run.json` (`mode`, `status`, `cause`), `runPlan.execution.kind` |
| Graine, population, pack, empreinte | `run.json`, `runPlan`, `world.json` ; pack comparé aux packs installés |
| Tick final | plus grand tick des checkpoints, tick du flux `data/stream.jsonl` ou `ticksPerRun - 1` si `Termine` ; jamais inventé sinon (`—`) |
| Flux archivé | présence de `runs/<run>/data/stream.jsonl` et sa taille, ou cause d'absence |
| Rapport d'émergence | `analysis/emergence_report.md` lu depuis le paquet, affiché tel quel |
| Rapport absent | cause écrite : run arrêté (`Annule`), run échoué, ou paquet sans entrée rapport (ECHOS n'a pas produit de rapport) ; le reste de la fiche reste lisible |
| Confirmation / checkpoints / journaux | onglets existants (lots 2, 4, 7) |

La nouvelle mise en page de l'onglet Résumé ajoute Nom, Déroulement, Pack,
Tick final, Flux archivé, Rapport d'émergence, empreinte et date de fin. Le
bouton **Ouvrir l'analyse** est actif seulement si le run porte au moins un flux,
un rapport ou un journal ; sinon sa cause est écrite.

### 9.2 Ce que montre la fenêtre d'analyse intégrée

`RunAnalysisReader` lit l'archive `.livexp` (ou le dossier local du run) sans
nouvelle ingestion et sans dépendance à ECHOS :

- **Flux** : `runs/<run>/data/stream.jsonl` lu ligne à ligne ; comptes des trames,
  instantanés (`snapshot`), `tick_summary`, événements, premier et dernier tick,
  version moteur et graine du flux.
- **Courbe de population** : un point par instantané publié (`aliveCount`), en
  tick réel, sans interpolation ; au-delà de 2 000 instantanés, échantillonnage
  déterministe (pas affiché) en conservant premier et dernier points.
- **Tableau des ticks** : tick, population (`aliveCount`), agents, actions, temps
  simulé publié.
- **Événements marquants** : faits publiés du flux (naissances, morts, groupes,
  saisons, territoires, actions bloquées, changements de plan motivés), avec tick,
  type, agent, cible, action, issue et cause ; les traces par agent
  (`decision_made`, `production_engagement`) et messages courants ne saturent pas
  la liste ; au-delà de 500 événements, la troncature est écrite.
- **Agents** : dernier état publié par le dernier instantané contenant `agents`
  (énergie, faim, soif, fatigue, action, intention) et plage de ticks observée.
- **Causes d'échec et d'émergence** : comptes des faits publiés (actions du
  snapshot et événements avec cause ou issue bloquée), avec première et dernière
  occurrence ; aucun libellé n'est déduit.
- **Rapport et journaux** : rapport lu dans l'archive ou cause d'absence ;
  journaux du run avec nombre de lignes, taille et extrait de fin (40 dernières
  lignes par défaut, lecture plafonnée à 2 Mio avec cause de troncature).
- **États dégradés** : flux absent, vide, incomplet (dernière ligne tronquée),
  lignes illisibles (comptées et ignorées) ou paquet illisible affichent chacun
  leur cause ; les trames valides restent présentées, sans écran blanc ni erreur
  brute.

### 9.3 Limites

- Aucun contrôle visuel de la nouvelle fiche ni de la fenêtre d'analyse n'a été
  fait sans fenêtre graphique réelle ; la compilation XAML et les tests unitaires
  couvrent les modèles et ViewModels, pas le rendu.
- L'échantillonnage de courbe borne l'affichage : la liste des ticks affiche les
  points conservés, pas l'exhaustivité des instantanés au-delà de la borne.
- L'analyse ne remplace pas ECHOS pour l'analyse scientifique : elle restitue
  les faits publiés dans l'archive, sans calcul ni interprétation.
- L'ancienne fenêtre d'analyse ECHOS est retirée ; la fenêtre intégrée décrite
  ci-dessus est le seul parcours d'analyse.
