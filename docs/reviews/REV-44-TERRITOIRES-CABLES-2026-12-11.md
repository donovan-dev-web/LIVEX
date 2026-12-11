# REV-44 — Territoires câblés (11 décembre 2026)

Deux temps : le constat, écrit avant de toucher au code, puis le câblage. Aucune règle nouvelle,
aucun seuil choisi.

## 1. Constat (avant code)

### Ce qui existait

| Élément | État | Où |
| :-- | :-- | :-- |
| Zone = disque `{id, center, radius}`, appartenance `distance ≤ radius` | complet | `World/Territory.cs`, `SimulationLoop.TrackTerritoryMembership` |
| Suivi d'appartenance par tick (pure des positions, 0 tirage PRNG, ordre déterministe, sorties avant entrées) | complet | `Simulation/SimulationLoop.Territories.cs` |
| Événement `world.territory_membership_changed` | complet | `EventSensor.World.cs`, drainé par l'émetteur |
| Snapshot `territories[]` `{id, x, y, radius, members[]}` | complet | `WorldSnapshot.cs`, `ObservabilitySerializer.cs` |
| Persistance et restauration de l'appartenance | complet | `SimulationSnapshotCodec` / `SimulationSnapshotRestorer` |
| Configuration `world.territories {enabled, zones[]}` | déclarée, **active dans `full.json`** | `TerritorySettings.cs`, `configs/simulation/full.json` (`full-centre`, 250/250, rayon 40) |
| Pose des zones configurées | **présente mais jamais appelée en production** (`ApplyConfiguredLayout` n'avait que des appelants de test) | `PrismWorldAdapter.cs` |

### Ce qui manquait pour qu'il soit actif dans la configuration complète

Deux appels, et rien d'autre :

1. **Aucune zone n'existait dans un run.** `ApplyConfiguredLayout(options.World)` n'était appelée que
   par deux tests. Ni le run CLI, ni le run supervisé, ni le run couplé ne posaient les zones de la
   configuration. `world.territories` était donc déclaré, actif dans `full.json`, et sans effet :
   le snapshot portait `territories: []`.
2. **Le suivi ne tournait pas en mode couplé.** `TrackTerritoryMembership()` est appelé en fin de
   `AdvanceOneTick`. Le mode couplé ne passe pas par `AdvanceOneTick` : il pilote directement
   `CognitionPipeline.StepCoupled`. Même avec des zones, l'appartenance n'aurait jamais été calculée.

### Mesure du constat (couplé, 30 ticks, 20 agents, `full.json`, graine 7)

| Grandeur | Valeur avant câblage |
| :-- | :-- |
| Snapshot `territories` | `[]` (aucune zone) |
| Événements `world.territory_membership_changed` | 0 |
| Empreinte couplée | `06dea8b34ece425e` |

### La règle du contact n'était pas en cause

Le code existant ne teste **jamais** le partage d'une case : l'appartenance est une fonction pure
des positions (`distance ≤ radius`). La règle de la vision — le contact passe par le rayon de
perception, jamais par le partage d'une case — n'est donc ni contredite ni modifiée par ce
câblage. Rien n'a été ajouté qui introduise un test de case.

## 2. Câblage livré

| Changement | Fichier | Effet |
| :-- | :-- | :-- |
| Les zones de `world.territories.zones[]` sont posées au peuplement (run CLI **et** run supervisé) | `Control/SimulationFactory.cs` (`Populate`) | une zone déclarée existe désormais dans le monde |
| Les zones sont posées aussi pour le monde couplé PRISM | `Program.cs` (`BuildSimulation`, branche monde externe) | les territoires existent en mode couplé |
| Le suivi d'appartenance tourne en fin de tick couplé | `SimulationLoop.TrackCoupledObservations()` + `Program.cs` (`EmitCoupledTickAsync`) | appartenances calculées, événements émis |
| Le suivi ne dépend pas du flux d'observabilité | `onTickApplied` passé même sans émetteur | les territoires vivent même sans client connecté |

Aucun seuil : le rayon et le centre viennent de la configuration existante. Aucune règle de
comportement : le suivi ne décide rien, il lit des positions.

## 3. Effet mesuré sur un run de référence

| Grandeur | Avant | Après |
| :-- | :-- | :-- |
| Snapshot `territories` | `[]` | `[{"id": "full-centre", "x": 250, "y": 250, "radius": 40, "members": []}]` |
| Membres max dans la zone | 0 | 0 |
| Événements `world.territory_membership_changed` | 0 | 0 |
| Empreinte couplée | `06dea8b34ece425e` | `06dea8b34ece425e` |

**La zone de `full.json` est vide sur ce run.** Les agents occupent tout le monde 256 × 256 (mesuré :
x de 0,5 à 253,5, y de 0,5 à 243,5) et aucun ne passe dans le disque (250, 250, 40) en 30 ticks. Le
câblage est donc correct mais **sans effet visible** dans cette configuration : la zone est un
choix de contenu, pas un choix de moteur.

**Preuve que le câblage fonctionne** — configuration de test **temporaire** (hors dépôt, dans le
dossier temporaire) : même profil, une zone placée sur la zone d'incarnation `(110, 75)` rayon 40.
Résultat : **1 membre**, **1 événement `entered`** au tick 0, et la même entrée dans le journal
`world.events`. L'empreinte reste `06dea8b34ece425e` : le suivi de territoire n'entre pas dans
l'empreinte couplée.

## 4. Déterminisme

Trois exécutions du profil A (30 ticks, 20 agents, `full.json`, graine 7) : `06dea8b34ece425e` à
chaque fois — une avant le câblage, deux après. Bit à bit identique.

## 5. Laissé de côté, et pourquoi

| Point | Décision | Raison |
| :-- | :-- | :-- |
| Déplacer ou dupliquer la zone `full-centre` vers la zone d'incarnation | **non fait** | c'est du contenu de monde et un choix de campagne ; la génération et les packs sont hors périmètre (REV-49/51/52 fermés) |
| Mesurer le contact entre membres dans le rayon de perception | **non fait** | ce serait une mesure nouvelle, donc une règle en plus ; le câblage n'en a pas besoin |
| Comportement territorial (revendication, frontière fluide, ressource par zone) | **non fait** | hors V0.1, décision déjà arrêtée (SPEC §3.10, limite V0.1) |
| Modélisation ECHOS des territoires | **non fait** | ECHOS est en refonte V3, comme pour REV-46 et REV-47 |

## 6. Expériences E1 à E7

Aucun protocole de `docs/experiments/` ne mentionne les territoires (recherche sur les sept
documents : zéro occurrence). **Aucun protocole ne suppose des territoires actifs ni inactifs** :
rien n'est cassé, et rien n'est à modifier. À savoir pour la campagne : un run en `full.json` porte
désormais une zone dans son snapshot — un protocole qui compterait les champs du snapshot doit être
au courant.

## 7. Décisions prises ce soir, et questions qui appartiennent au propriétaire

Décisions :

1. Le câblage se limite aux **deux appels manquants** : poser les zones, lancer le suivi en fin de
   tick couplé. Rien d'autre n'a été touché.
2. La pose des zones va dans `SimulationFactory.Populate` : un seul point couvre le run CLI et le
   run supervisé, donc pas de divergence entre les deux.
3. Le suivi tourne **même sans observabilité** : il ne doit pas dépendre d'un client connecté.
4. Aucune zone n'est ajoutée ni déplacée : `full.json` est inchangé.
5. Aucune mesure de contact n'est ajoutée : le câblage n'en a pas besoin, et ce serait une règle.

## 8. Réponses du propriétaire (11 décembre 2026) — appliquées

1. **Placement des zones : on ne le change pas cette nuit.** Le contenu du monde et le placement des
   zones relèvent de la campagne, pas d'un câblage. La zone de `full.json` reste où elle est.
   Question consignée pour le propriétaire. **Aucun code de contenu n'a été touché.**
2. **Mesure du contact dans le rayon de perception : pas maintenant.** Émettre les paires de membres
   serait une mesure nouvelle, donc une règle en plus ; le suivi par présence suffit à prouver que
   le câblage fonctionne. Question consignée pour après la revue. **Aucun code ajouté.**
3. **ECHOS** : modèle des territoires à écrire à la refonte V3, comme pour REV-46 et REV-47.
