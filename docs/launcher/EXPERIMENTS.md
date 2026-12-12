# EXPERIMENTS.md

**Composant** : LIVEX (Launcher)
**Statut** : [STABLE]
**Dernière mise à jour** : 5 décembre 2026
**Dépend de** : `PACKAGE_FORMAT.md`, `COMPONENTS.md`, `adr/ADR-003-analyse-propriete-de-echos.md`
**Source Monographie** : —

---

## 1. Objet

Ce document spécifie comment le Launcher **planifie, exécute, supervise, reprend et
archive** une campagne, c'est-à-dire une suite de runs reproductibles.

Le Launcher orchestre des exécutions. Il ne produit aucun résultat : l'analyse d'un
run et d'une campagne appartient à ECHOS. Le rôle du Launcher se limite à
**demander, attendre, collecter et archiver**.

## 2. Deux niveaux d'exécution

| Niveau | Définition | Propriétaire |
| :-- | :-- | :-- |
| **Campagne** | Ensemble paramétré de runs, destiné à produire une analyse agrégée | Launcher |
| **Run** | Une exécution élémentaire, reproductible et autonome | Launcher |

Un run est l'unité d'échec et de reprise. Une campagne est l'unité de partage et
d'archivage.

```mermaid
flowchart TB
    CAMP[Campagne<br/>calibration-saison-3] --> R1[RUN-0001<br/>graine 1001]
    CAMP --> R2[RUN-0002<br/>graine 1002]
    CAMP --> R3[RUN-0003<br/>graine 1003]
    CAMP --> RN[RUN-nnnn<br/>graine 1+n]
    R1 --> A1[Artefacts du run]
    A1 --> AGG[Analyse de campagne<br/>ECHOS]
    R2 --> A2[Artefacts du run]
    A2 --> AGG
    R3 --> A3[Artefacts du run]
    A3 --> AGG
    RN --> AN[Artefacts du run]
    AN --> AGG
    AGG --> PKG[Paquet .livexp scellé]
```

## 3. Définition d'une campagne

Une campagne est entièrement décrite par un objet `experiment.json`, écrit dans le
paquet au moment de sa création.

| Champ | Rôle | Exemple |
| :-- | :-- | :-- |
| `id` | Identifiant stable de la campagne | `calibration-saison-3` |
| `title` | Libellé affichable | `Calibration saison 3` |
| `profile` | Profil d'exécution | `analyse` |
| `config` | Surcouche JSON partielle incluse dans la définition | `{"communication":{"relayEnabled":false}}` |
| `runCount` | Nombre de runs | `12` |
| `ticks` | Horizon de ticks par run | `5000` |
| `seedStrategy` | Stratégie de dérivation des graines | `derived` |
| `baseSeed` | Graine de base | `1000` |
| `failurePolicy` | Comportement en cas d'échec | `continue` |
| `world` | Monde PRISM engagé (optionnel) | graine, empreinte du pack, identifiant/version |
| `notes` | Note libre de l'utilisateur | texte |

La définition est **complète et autosuffisante** : le fichier suffit à rejouer la
campagne, sans leLauncher, si le moteur et les composants sont disponibles.
`config` est un objet JSON embarqué (pas un chemin de fichier) et est archivé dans
`experiment.json`. Le Launcher le transmet comme surcouche partielle. Les champs
`agents.initialCount` et `simulation.ticksPerSecond` sont contrôlés par les champs
de campagne et remplacés par leurs valeurs effectives; le moteur fusionne ensuite
la surcouche sur ses valeurs par défaut et valide le résultat avant le run. Les
autres propriétés restent à la charge du schéma SYNE.

Des surcouches expérimentales partielles réutilisables sont fournies dans
`configs/simulation/experiments/` :

- `e1-colonies-no-group-system.json` et
  `e1-colonies-generic-group-system.json` forment les deux bras E1. Tous deux
  coupent l'émission et la réception (`maxSendsPerTick` et `maxReceivesPerTick`
  à zéro) ainsi que le relais; seul `groups.enabled` diffère.
- `e3-identical-initial-traits.json` fixe les huit traits initiaux à leur valeur
  neutre. Il ne prescrit aucun leader.

Ces fichiers sont des surcouches SYNE uniquement : le JSON doit être incorporé
dans `config` (le chemin du fichier n'est pas transmis au moteur). Pour E1, la
distribution spatiale des ressources doit être préparée séparément dans le pack
PRISM. Les surcouches ne règlent pas l'horizon, le nombre de runs ou les graines;
ces paramètres et les critères de mesure restent à fixer dans le protocole avant
toute campagne. Elles ne constituent pas des résultats scientifiques.

Les expériences E2, E5, E6 et E7 disposent en plus d'un protocole de
préenregistrement et d'un pack PRISM dédié :

| Expérience | Surcouche SYNE | Pack PRISM (`packId`) |
| :-- | :-- | :-- |
| E2 — Commerce | `e2-trade-specialized.json` (ablation `e2-trade-no-communication.json`) | `livex_e2_trade` |
| E5 — Résilience | `e5-resilience.json` | `livex_e5_resilience` (contrôle `livex_e5_resilience_control`) |
| E6 — Économie | `e6-economy-scarce.json` | `livex_e6_economy` (contrôle `livex_e6_economy_abundant`) |
| E7 — Coopération/conflit | `e7-cooperation-conflict.json` | `livex_e7_cooperation` (contrôle `livex_e7_cooperation_control`) |

Un run couplé sélectionne le pack par `world.packId` et `world.packVersion` sous
le répertoire `content/` de l'installation de `prism-host`; un pack absent ou
ambigu fait échouer le run explicitement. Les protocoles, seuils à figer,
contrôles, exports et procédures de rejeu sont dans
[`docs/experiments/`](../experiments/README.md). Les tests, seuils numériques,
campagnes et mesures restent **à faire** : aucun run scientifique n'est lancé.

Quand `world` est présent, il déclare le `contentHash` du pack compilé par PRISM,
la graine indépendante de génération du monde et, facultativement, l'identité du
pack :

```json
{
  "contentHash": "0123456789abcdef",
  "seed": 42,
  "seedStrategy": "fixed",
  "packId": "livex_minimal",
  "packVersion": "0.1.0"
}
```

`seedStrategy` vaut `fixed` par défaut : chaque run réutilise le même monde, ce qui
isole les variations de graine SYNE. Avec `derived`, la graine PRISM du run est
`seed + indexDuRun` (index à partir de zéro), ce qui produit une séquence de mondes
reproductible. `world.json` archive la graine de base et sa stratégie; le
`config.resolved.json` de chaque run archive la graine PRISM effectivement transmise
à l'hôte et à ECHOS. Les graines hors de la plage des entiers 64 bits sont refusées
avant la création de campagne.

Le formulaire Launcher exige une empreinte hexadécimale de 16 à 128 caractères.
L'empreinte de l'exemple ci-dessus illustre uniquement le format : elle doit être
remplacée par celle du pack réellement installé.
L'hôte PRISM vérifie l'empreinte en compilant le pack avant de préparer le monde;
un hash incohérent fait échouer le run explicitement. Les chemins locaux du pack
ne sont pas archivés : le replay retrouve le pack par son identifiant/version dans
l'installation et refuse les correspondances absentes ou ambiguës.

Pour un run couplé, le Launcher démarre l'ingestion du flux de lecture PRISM dans
ECHOS avec l'identité analytique du run, la graine du monde et l'empreinte du pack.
Après l'arrêt de l'hôte PRISM, il attend la fin de l'ingestion et de l'analyse du
flux avant de poursuivre l'archivage. ECHOS reste un observateur : une indisponibilité
ou un échec d'ingestion est consigné, mais ne transforme pas un run moteur réussi en
échec; les journaux et artefacts PRISM locaux restent conservés.
À l'archivage, le paquet `.livexp` conserve également, sous `runs/<runId>/data/`,
le flux de lecture ECHOS au format JSONL (`prism-read.jsonl`) et son résumé
(`prism-read-summary.json`). Le Launcher parcourt toutes les pages et refuse
d'archiver un flux dont l'identité, le curseur, les séquences, l'instantané initial
ou la dernière séquence ne concordent pas avec le résumé ECHOS. Cette conservation
de données brutes est un artefact de provenance, pas un résultat scientifique.

## 4. Exécution séquentielle

En V0.1, les runs d'une campagne s'exécutent **l'un après l'autre**.

| Règle | Justification |
| :-- | :-- |
| **Un run à la fois** | Les runs ne se chevauchent pas |
| **Instances isolées** | Quand `world` est défini, un hôte PRISM dédié est lancé et arrêté pour chaque run |
| **Pas de chevauchement** | Un run n'est jamais lancé tant que le précédent n'est pas terminé |
| **Ordre stable** | Les runs sont numérotés et exécutés dans l'ordre numérique |
| **Pas de partage de graine** | Chaque run a une graine distincte |

La séquentialité n'est pas une limite de conception mais un choix de la V0.1,
tranché dans `adr/ADR-005-execution-sequentielle-mono-espace.md`. La
parallélisation est prévue : elle introduira un ordonnancement par slots et des
granularités de reprise plus fines.

## 5. Dérivation des graines

La reproductibilité d'une campagne repose sur des graines **prévisibles et
dérivables**, jamais tirées au hasard à l'exécution.

| Stratégie | Règle | Usage |
| :-- | :-- | :-- |
| `derived` | `graine(n) = baseSeed + n` | Campagnes de calibration systématiques |
| `explicit` | Liste de graines donnée dans la définition | Campagnes reprenant un jeu connu |
| `derived-hashed` | `graine(n) = hash(baseSeed, n)` | Campagnes nécessitant une dispersion large |

La stratégie `derived` est celle de la V0.1 par défaut. Le Launcher n'invente
jamais de graine : une campagne sans stratégie explicite est refusée à la
création.

La relation entre campagne, numéro de run et graine est écrite dans
`run.json`, afin qu'un run isolé reste reproductible sans la campagne entière.

## 6. Cycle de vie d'un run

```mermaid
stateDiagram-v2
    [*] --> Planifié : création de la campagne
    Planifié --> EnCours : moteur prêt
    EnCours --> Terminé : horizon de ticks atteint
    EnCours --> Échoué : incident du composant
    EnCours --> Annulé : demande utilisateur
    Échoué --> EnCours : reprise selon la politique
    Terminé --> [*]
    Échoué --> [*]
    Annulé --> [*]
```

| État | Signification | Écriture dans le paquet |
| :-- | :-- | :-- |
| **Planifié** | Créé, non encore lancé | Entrée dans `runs/index.json` |
| **En cours** | Exécution en cours | Entrée mise à jour au fil de l'eau |
| **Terminé** | Horizon de ticks atteint | Métadonnées, artefacts, empreintes |
| **Échoué** | Incident du composant | Métadonnées, cause, journaux |
| **Annulé** | Arrêt demandé par l'utilisateur | Métadonnées, cause |

Un run **Terminé** est un run dont le moteur a confirmé avoir atteint son horizon.
Un run **Échoué** conserve l'ensemble de ses journaux, même incomplets : le
diagnostic d'un échec fait partie du paquet.

## 7. Politiques d'échec

| Politique | Comportement | Usage |
| :-- | :-- | :-- |
| `stop` | Le premier échec interrompt la campagne | Campagnes où tout run doit réussir |
| `continue` | La campagne se poursuit, les échecs sont consignés | Campagnes exploratoires, usage par défaut |
| `retry` | Un échec est réessayé jusqu'à `maxRetries` | Pannes intermittentes attendues |
| `tolerate` | L'échec est attendu et ne produit pas d'incident | Tests de robustesse deliberés |

En `continue` et `tolerate`, la campagne se termine malgré les échecs, et le
manifeste porte `runsFailed` non nul. Le scellement reste possible : un paquet
scellé peut contenir des runs échoués, à condition que le manifeste le dise.

## 8. Progression et estimation

Le Launcher expose la progression d'une campagne, sans rien calculer sur les
résultats.

| Information | Source | Usage |
| :-- | :-- | :-- |
| Runs terminés / total | `runs/index.json` | Progression globale |
| Run en cours | Registre | Identification du run actif |
| Progression du run en cours | Tic de simulation rapporté par le moteur | Barre d'avancement |
| Durée écoulée | Horloge du Launcher | Contexte |
| Durée moyenne par run | Historique de la campagne | Estimation de fin |

La progression du run vient de `GET /api/control/status` sur le port de contrôle du
moteur (`tick`, `maxTicks`, `aliveCount`, `state`), sondé par le Launcher toutes les
200 ms pendant l'exécution. La sonde est *best-effort* : un moteur qui n'expose pas
cette route laisse la barre vide et n'entrave en rien le run — c'est l'affichage qui
est conditionnel, jamais l'exécution.

**Aucun pourcentage n'est affiché sans horizon.** Si le moteur ne rapporte pas
`maxTicks`, l'interface montre le tic atteint et le nombre d'agents vivants, pas un
ratio : une barre à 0 % pour un moteur muet afficherait une progression inexistante.

L'estimation de fin est une **moyenne des runs terminés**, jamais une
extrapolation scientifique. Le Launcher n'a pas qualité pour estimer un résultat.

## 9. Reprise après incident

La reprise s'appuie sur `runs/index.json`, jamais sur l'examen des répertoires.

```mermaid
sequenceDiagram
    participant U as Utilisateur
    participant L as Launcher
    participant P as Paquet
    participant S as SYNE
    U ->> L: Rouvre la campagne
    L ->> P: Lit manifest.json
    P --> L: state = recoverable
    L ->> P: Lit runs/index.json
    P --> L: 5 terminés, 7 restants
    L ->> S: Prépare le run 0006
    S --> L: world_initialized
    L ->> S: Start
    S --> L: Horizon atteint
    L ->> P: Écrit run.json, artefacts, empreintes
    L ->> P: Met à jour index, journal, manifeste
```

| Règle | Comportement |
| :-- | :-- |
| **Source de vérité** | `runs/index.json` fait foi. Un répertoire sans entrée d'index est ignoré. |
| **Aucune reprise de run réussi** | Un run **Terminé** n'est jamais rejoué. |
| **Reprise d'un run interrompu** | Un run **En cours** au moment de l'incident est relancé depuis le début, avec la même graine. |
| **Reprise d'un run échoué** | Un run **Échoué** est rejoué seulement si la politique le prévoit. |
| **Traçabilité** | La reprise ajoute une entrée au journal, avec le motif et la liste des runs rejoués. |
| **Graine conservée** | Un run rejoué utilise exactement la même graine et la même configuration. |

## 10. Annulation

| Étape | Action |
| :-- | :-- |
| Demande | L'utilisateur demande l'arrêt de la campagne |
| Propagation | Le Launcher demande l'arrêt du run en cours, puis du moteur |
| Attente | Le Launcher laisse le composant terminer proprement, jusqu'au délai d'arrêt |
| Écriture | Le run interrompu passe à **Annulé**, avec la cause et les journaux conservés |
| Décision | L'utilisateur choisit de reprendre la campagne ou de la sceller |

Une annulation ne supprime rien. Un paquet annulé est un paquet valide, scellable,
qui documente une campagne interrompue.

## 11. Collecte des artefacts

Le Launcher collecte, il ne produit pas.

| Étape | Rôle |
| :-- | :-- |
| **Demande** | Le Launcher demande à ECHOS l'analyse du run terminé |
| **Attend** | Le Launcher attend la fin de l'analyse, sans l'accélérer ni l'inspecter |
| **Collecte** | Le Launcher reçoit les artefacts et vérifie leur présence et leur empreinte |
| **Classe** | Le Launcher range les artefacts selon la structure du paquet |
| **Archive** | Le Launcher écrit les empreintes et met à jour le manifeste |

Pour un run couplé, l'hôte PRISM est arrêté proprement après SYNE et avant la
collecte. Le paquet inclut alors le flux SYNE et les artefacts PRISM écrits dans
`data/prism/` (dont le checkpoint de fin de run), ainsi que les journaux des deux
processus. Le manifeste enregistre les versions de SYNE et de `prism-host`.

Le Launcher **ne lit pas le contenu scientifique** des artefacts. Il vérifie leur
intégrité, leur provenance et leur rattachement à un run, rien de plus. Toute
interprétation d'un résultat est hors périmètre, conformément à
`adr/ADR-003-analyse-propriete-de-echos.md`.

**Délais** (mesurés le 07/10/2026 sur un flux réel) : l'ingestion d'un run de
2500 ticks × 50 agents (2,34 Gio) prend environ **5 min 30 s** côté ECHOS — de
l'ordre de 11 min pour 100 agents. Les appels d'analyse (`ingest/run`,
`analysis/run`, `analysis/experiment`, `analysis/report`) sont donc budgétés à
**30 min** chacun ; les appels ordinaires (santé, état) restent à 30 s. Sans ce
budget, l'ancien plafond de 30 s coupait l'ingestion et le rapport de campagne
n'était jamais produit. Le reste des appels vit dans `EchosAnalysisService`.

## 12. Reproductibilité d'une campagne

Une campagne est reproductible si, et seulement si :

| Condition | Vérifiable par |
| :-- | :-- |
| La graine de chaque run est écrite | `run.json` |
| La configuration effective est écrite | `config.resolved.json`, sans valeur implicite |
| Les versions des composants sont écrites | `manifest.json` |
| La plateforme et l'environnement sont décrits | `provenance.json` |
| L'ordre d'exécution est inscrit | `journal.ndjson` |

`config.resolved.json` porte les trois niveaux qui pourraient diverger — ce
que la condition ci-dessus exclut précisément :

| Bloc | Contenu |
| :-- | :-- |
| `campaign` | la définition demandée par l'opérateur |
| `run` | les paramètres résolus du run : `runId`, tentative, **graine dérivée**, `ticks`, `agentCount`, `simulation` |
| `engine` | ce que le Launcher a transmis : la surcouche `configOverlay`, le mode `headless`/`autoStart`/`exportStream`, l'identité analytique et, si couplé, l'identité, la graine et le hash du monde PRISM |

La surcouche écrite dans `launcher-config.json` et celle archivée dans
`config.resolved.json` sont produites par le même type (`RunEngineProfile`) à partir
du `RunSpec`, qui porte aussi la surcouche incluse dans la définition : le paquet ne
peut donc pas attester une surcouche différente de celle qui a été appliquée. Il
s'agit du JSON partiel transmis, pas d'une expansion de tous les défauts internes
du moteur; la graine, le nombre d'agents et la cadence effectifs sont aussi archivés
dans les blocs `run` et `engine.configOverlay`.

Les valeurs de transport — port de contrôle, jeton de session, identifiant de
corrélation, horodatages, chemins — sont **délibérément absentes** : elles varient
à chaque exécution, et les inscrire rendrait deux runs de la même campagne
différents là où le paquet se compare octet pour octet. Elles ne sont pas de la
configuration.

Ce document n'a pas qualité pour décrire les réglages internes du moteur : ceux-ci
restent la propriété du composant (DATA_FLOW.md §6.3). Il n'enregistre que ce que le
Launcher a décidé et transmis.

Un paquet scellé est donc **auto-porteur pour la ré-exécution**, et déterministe à
la comparaison octet pour octet. Voir `PACKAGE_FORMAT.md` §6.

## 13. Références

- `PACKAGE_FORMAT.md` — structure du paquet, cycle de vie, reprise
- `COMPONENTS.md` — profils, registre, cycle de vie des composants
- `OBSERVABILITY.md` — progression, états, métriques de campagne
- `adr/ADR-003-analyse-propriete-de-echos.md` — propriété de l'analyse
- `adr/ADR-005-execution-sequentielle-mono-espace.md` — séquentialité et mono-espace

---

## Points restés ouverts dans ce document

- **Reprise partielle d'un run.** Un run interrompu est relancé depuis le début.
  Faut-il exploiter les points de contrôle du moteur pour reprendre au dernier
  point valide ? Le gain dépend du coût réel d'un run long.
- **Estimation de durée.** L'estimation est une moyenne. Une estimation robuste
  par tendance est à définir, ainsi que son comportement sur une campagne à un seul
  run terminé.
- **Stratégies de graines.** Seule `derived` est spécifiée en détail. `explicit` et
  `derived-hashed` sont décrites mais non validées.
- **Réutilisation entre campagnes.** Le cas d'une campagne qui réutilise les
  artefacts d'une campagne antérieure n'est pas traité.
- **Parallélisation.** Le modèle de données ne comporte aucun élément propre à
  une exécution parallèle. Il faudra l'ajouter avant d'ouvrir cette voie.
