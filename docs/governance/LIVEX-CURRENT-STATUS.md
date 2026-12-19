# LIVEX — état transversal actuel

> **Fait foi ailleurs.** Cette page décrit ; elle ne fixe pas les valeurs. [compteurs de tests](./CHIFFRES-CANONIQUES.md) · [version du contrat SYNE↔PRISM](../prism/CONTRAT-VERSIONS.md) · [statut des portes](./PORTES-G0-G8.md) · [empreintes et leur historique](../prism/DETERMINISM.md).

**Composant** : LIVEX (général)
**Statut** : [V1 LIVRÉE (1.0.0) ; V2 EN COURS — G2 FRANCHIE LE 29 NOVEMBRE 2026 ; G6 OUVERTE (PREUVE DE SESSION AUTOMATISÉE `REV-65` DU 12 DÉCEMBRE 2026, RECETTE D'INSTALLATION MACHINE PROPRE NON FAITE) ; G1 OUVERTE NON BLOQUANTE ; G7–G8 REPORTÉES ; PASSE TECHNIQUE DU 19 DÉCEMBRE 2026 : EMPREINTES RECALÉES, PRODUCTION CORRIGÉE, ÉCARTS SURVIE / COÛT OUVERTS]
**Date du relevé** : 19 décembre 2026
**Sources** : `syne/component.json`, `prism/component.json`, `echos/component.json`, `launcher/Directory.Build.props`, [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md), [`PORTES-G0-G8.md`](PORTES-G0-G8.md), `docs/reviews/REV-65-PREUVE-G6-SESSION-AUTOMATISEE-2026-12-12.md`, `docs/reviews/REV-93-GRAINE-2026-12-13.md` § 8, § 9, § 10 et l'historique Git de la branche `review/projet-v2`. Le relevé du 19 décembre inclut les suites Release PRISM (637/637) et SYNE (941/941) et le run couplé complet 2 000 ticks après correctif (`REV-93` § 10 : 20 plantations / 13 récoltes, 58 chaînes, 306 fabrications, `criticalThirst` retiré).

> **Relevé de release V1.** Le détail de la release 1.0.0 (compteurs, couverture,
> inventaire du code) reste dans [`docs/governance/archive/LIVEX-STATUS.md`](archive/LIVEX-STATUS.md), figé au
> 31 octobre 2026. Ce document-ci est le point d'entrée de l'état courant ; le
> relevé V1 ne doit pas être additionné aux chiffres d'aujourd'hui.

## Synthèse

LIVEX 1.0.0 reste la release publique fondée sur SYNE 0.17.0, ECHOS 0.1.0 et
Launcher 0.1.0. Le travail actuel porte sur LIVEX 2.0 : PRISM V2 est l'hôte .NET
headless qui porte l'autorité physique, SYNE ne conserve que la cognition et ECHOS
analyse le flux. Versions du relevé : SYNE `0.32.0` (contrat d'observabilité
`0.10.0`), PRISM V2 `2.0.0-preview.3`, ECHOS `0.1.0`, Launcher `0.1.0`, contrat
SYNE↔PRISM `1.2.0` ([`CONTRAT-VERSIONS.md`](../prism/CONTRAT-VERSIONS.md)).

Les portes : **G2 est franchie le 29 novembre 2026** (empreintes `WorldGenVersion 2`
épinglées sur le pack minimal, rapport daté [`../prism/G2-REPORT.md`](../prism/G2-REPORT.md)) ;
**G3, G4 et G5 sont franchies** (G5 le 14 novembre 2026, R3 reproductible, coût propre
à SYNE 30,5 ms/tick à cette date ; cette mesure historique ne décrit pas le run courant :
164,6 ms/tick au total dont 108,4 ms pour SYNE le 19 décembre 2026, budget de 50 ms dépassé) ; **G1 reste ouverte, non bloquante** (performance de l'hôte) ;
**G6 reste ouverte** : son socle est livré et une **preuve datée de session
automatisée** existe (`REV-65`, 12 décembre 2026 : hôte PRISM, viewer vivant et
pilote couplé SYNE sur 6 000 ticks, trois captures, aucun processus restant), mais la
**recette d'installation sur machine propre n'est pas faite** ; **G7 et G8 sont
reportées** après l'implémentation complète. La recette G6 a produit huit constats
(G6-01 à G6-07 corrigés le 12 décembre 2026, G6-03 reste ouvert côté décision SYNE
pour l'origine des trajectoires) et G6-08/G6-09 sont qualifiés depuis le
18 décembre 2026 : l'audit UI/UX est livré et la refonte du Launcher est spécifiée,
avec les lots 1 à 9 ouverts ([`../launcher/DECISIONS-INTERFACE-2026-12-18.md`](../launcher/DECISIONS-INTERFACE-2026-12-18.md)).

## Comptabilité des tests — total projet

Les comptes de tests ne sont pas recopiés ici. La source unique est [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3, avec la commande, la date et la source de chaque relevé.

| Suite | Commande |
| :-- | :-- |
| PRISM V2 | `dotnet test prism/Prism.sln -c Release` |
| SYNE | `dotnet test syne/Syne.sln -c Release` |
| ECHOS | `pytest echos` |
| Launcher | `dotnet test launcher/Launcher.sln -c Release` |
| Installateur | `dotnet test installer/Setup.sln -c Release` |

## État par composant

| Composant | État connu au 19 décembre 2026 | Limites et travaux ouverts |
| :-- | :-- | :-- |
| **SYNE** | Moteur `0.32.0`, contrat d'observabilité `0.10.0`. **P9 clôturée le 15 novembre 2026** : `PrismWorldAdapter` est la seule implémentation de `IWorld` et plus aucune classe de monde ne subsiste dans `Simulation.Core`. Livrés également : mémoire spatiale par chunk (SYNE-221), croyances de recettes/chantiers/structures et désirs instrumentaux (SYNE-222), planificateur à chaînage arrière borné (SYNE-223), savoir par les livres (SYNE-224), point de reprise couplé (SYNE-225), documentation migrée (SYNE-226), pile complète par défaut (REV-73, `engineVersion` 0.20.0), puis eau et survie en couplé, désir `Cultivate` et graine comme moyen (REV-76 à REV-100). Empreintes, comptes de tests et historique : [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3 et [`../prism/DETERMINISM.md`](../prism/DETERMINISM.md). | **G5 franchie le 14 novembre 2026** : R3 pleine échelle (100 agents × 5 000 ticks) produite et reproductible, coût propre à SYNE 30,5 ms/tick mesuré le 14 novembre 2026 (mesure historique, conditions `G5-R3-REPORT.md` § 6) ; le run courant du 19 décembre 2026 reste au-dessus du budget de 50 ms/tick (108,4 ms SYNE, 164,6 ms au total). Les chaînes complètes restent bloquées par des causes nommées dans `docs/reviews/REV-93-GRAINE-2026-12-13.md` (nourriture, eau, accès aux cibles) ; aucun run scientifique n'est conclu. **Passe technique du 19 décembre 2026** : croyances 112 431 au tick 499 contre 547 123 (expirées 0 contre 444 477), décision 72,2 ms/tick contre 125,0, coût propre SYNE 108,4 ms/tick contre 178,8 sur le run complet 2 000 ticks (encore 2,17× le budget de 50 ms) ; 0 décès, mais faim 100 pour 60/100 et soif 100 pour 88/100 au tick 1999, énergie restée à 100 ; production en recul (28 chaînes contre 41). Détail : `REV-93` § 8. |
| **PRISM V2** | Contrat `1.2.0` (`ProtocolVersion.Current` et [`CONTRAT-VERSIONS.md`](../prism/CONTRAT-VERSIONS.md)), hôte `2.0.0-preview.3`. **G4 franchie le 9 novembre 2026**, **G5 franchie le 14 novembre 2026**, **G2 franchie le 29 novembre 2026**, **P11 (viewer) livrée le 15 novembre 2026**. Depuis décembre 2026 : viewer complet et session live, plan de contrôle, gel/retrait des traces Unreal, pack minimal avec eau, nourriture et mares, preuve de session automatisée `REV-65`. Comptes de tests : [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3. | **G1 ouverte, non bloquante** : dernière mesure complète du 15 novembre 2026 (431,5 ms/tick à 100 agents ; 850 ms à 1 000 agents) ; le levier L6 (PRISM-143) a été mesuré puis retiré le 29 novembre 2026. **G6 ouverte** : preuve de session automatisée datée (`REV-65`), mais recette d'installation sur machine propre non faite ; le lancement par le Launcher et l'ingestion ECHOS dans la même session restent à prouver. **Passe du 19 décembre 2026** : pack minimal à 417 piles de 8 galettes (3 336 unités, `contentHash` `0E29A101…6EE1`), `InitialGroundResourceGenerator` filtré sur les composantes peuplées, production PRISM corrigée (validation de cible, approche, réservation, cooldown des refus) ; run complet 2 000 ticks : `source_not_found` 1 467 (durable 1 374) contre 338 (250), 28 chaînes contre 41, 0 outil/workbench/furnace ; checkpoints ~59 Mo contre 186,6–264,7 Mo, flux médian 594 231 o/tick contre 1 088 266. |
| **ECHOS** | API et analyse Python, service de mesure de la pile ; `0.1.0`. `POST /ingest/prism` est l'appelant de production de l'ingestion (lots bornés, reprise après coupure idempotente, schéma SQLite v9), `POST /api/runs/{id}/prism-analysis` rejoue le flux conservé et `GET /api/prism/compare` nomme le premier tick de divergence par `contentHash`. Dernier compte de tests : [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3. | L'analyse ECHOS est mise de côté pour la V2 et reportée à une refonte V3 (décision du 10 décembre 2026, [`../echos/ROADMAP.md`](../echos/ROADMAP.md) § 2 bis) ; les métriques de colonies (REV-50) et d'influence (REV-53) sont différées. |
| **Launcher** | Orchestrateur de la release V1 et de la pile V2 (`0.1.0`) : paquets `.livexp` avec `world.json` (`contentHash`, graine, pack), modes Hôte/Viewer, ordre de démarrage/arrêt par `requires`/`consumes`, et depuis les lots 1 et 2 de la refonte le contrat de configuration moteur et la reprise couplée bit-à-bit avec checkpoints et auto-save réglables. Comptes de tests : [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3. | **Refonte d'interface (G6-08/G6-09)** : lot 0 livré (spécification datée `docs/launcher/USER_INTERFACE.md`, décisions et audit) ; lots 1 et 2 livrés ; lots 3 à 9 ouverts. La recette d'installation sur machine propre reste à faire. |
| **Installateur** | Installateur de la release V1 publié pour Windows et Linux ; `--check` valide les sept composants réels livrés, dont `prism-host`, `prism-viewer` et `prism-content`. **INSTALLER-200 livré côté distribution** : `scripts/release/publish_prism_v2.py` publie `prism-host`, `prism-viewer` et le pack de contenu, déclarés facultatifs (viewer → hôte → pack) et distribués en archives mesurées. Comptes de tests : [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3. | Recette d'installation sur machine propre avec la session G6. |

## Portes V2 encore ouvertes

- **G1 et performance** : **ouverte, non bloquante pour l'implémentation**. Dernière
  mesure complète le 15 novembre 2026 (harnais PRISM-106, `B9-coupled-tick-2026-11-15-v1.json`,
  100 agents × 25 ticks, 2 passes) : tick médian **431,5 ms** (erreur-type 5,15 %),
  **ApplyWrites 404,7 ms** (94 % du tick), perception 15,2 ms, macros 14,4 ms ;
  la perception a une erreur-type de **14,78 %**, donc le harnais rejette ce run
  comme non concluant pour ce poste. À 1 000 agents, la dernière mesure valide
  reste **850 ms** (perception 317 ms). Écarts aux budgets : ×8,6 à 100 agents
  (50 ms) et ×3,4 à 1 000 agents (250 ms). **Le levier « recherches rejouées » a
  été mesuré le 29 novembre 2026 (lot L6) et retiré** : Mesures et verdict :
  [`../prism/L6-REPORT.md`](../prism/L6-REPORT.md) ; ADR-015 passe en `[Superseded]`.
  Le prochain profil G1 doit viser la perception, les macros et le reste du tick ;
  la parallélisation de la perception (PRISM-140) reste différée.
- **G2** : **franchie le 29 novembre 2026** — trois empreintes de monde
  `WorldGenVersion 2` épinglées sur le pack minimal livré (graines 12345,
  424242, 999), reproductibilité intra-build vérifiée, jouabilité prouvée par
  `Attempt = 0` et un site d'apparition dès la première tentative. Rapport daté
  [`../prism/G2-REPORT.md`](../prism/G2-REPORT.md).
- **G3** : franchie — rapport [`../prism/G3-CONTRACT-REPORT.md`](../prism/G3-CONTRACT-REPORT.md).
  Contrat gelé puis versionné (`1.2.0`). Mesures datées : R2 reproductible
  (`0bf833f4bcfc1e5e` × 3 hôtes, 6 novembre 2026), reprise couplée bit-identique,
  write-back BDI → commandes validé, garde-fou de déterminisme vert. Le rejeu
  interplateforme (PRISM-079) reste reporté ; les empreintes couplées courantes
  se lisent dans [`../prism/DETERMINISM.md`](../prism/DETERMINISM.md) §4.
- **G4** : franchie le 9 novembre 2026 — 5/5 chaînes par bots, audit de
  conservation vert, campagne reproductible à cette date (`abab272bd13e6ba3`,
  re-mesurée `bf5c477bf9f57153` le 10 décembre 2026, REV-39). Détail dans
  [`../prism/G4-R1-REPORT.md`](../prism/G4-R1-REPORT.md).
- **G5** : **franchie le 14 novembre 2026.** R3 pleine échelle (100 agents ×
  5 000 ticks) est produite et reproductible : empreinte `855fdc2e1387e8d3` sur
  deux passes identiques, 25 chaînes terminées par passe, 0 abandon, coût propre
  à SYNE **30,5 ms/tick** mesuré le 14 novembre 2026 (100 agents × 5 000 ticks, pack minimal, production 5 objectifs, graine 7 ; délibération 25,3 + application 5,2 ; aller-retour hôte 8,4), sous le budget de 50 ms à cette date. Ce chiffre ne décrit pas le run courant : le run complet 2 000 ticks du 19 décembre 2026 mesure 164,6 ms/tick au total dont 108,4 ms pour SYNE, au-dessus du budget de 50 ms. Détail :
  [`../prism/G5-R3-REPORT.md`](../prism/G5-R3-REPORT.md) et relevé
  `docs/prism/G5-R3-REPORT.md`.
- **G6** : socle livré, **preuve de session automatisée datée le 12 décembre 2026**
  (`REV-65`) : l'hôte PRISM, un viewer vivant et un pilote couplé SYNE tournent
  6 000 ticks, trois captures et un `proof.json` sont produits, aucun processus ne
  reste ; en revanche la session ne passe pas par le Launcher, n'ingère pas dans
  ECHOS et n'installe rien sur machine propre. La recette d'installation sur
  machine propre et le parcours réel par le Launcher restent à faire. Côté
  Launcher, la refonte d'interface (G6-08/G6-09) est spécifiée et ses lots 1 à 9
  sont ouverts.
- **G7–G8** : **reportées après l'implémentation complète**, sur décision du
  propriétaire. Le calibrage, les ablations A1–A8, le rapport expérimental et la
  préparation de livraison ne sont pas des préalables au reste du développement.
  Les résultats d'octobre n'établissent pas une émergence générale : la quête
  spatiale est confirmée dans le protocole publié, le cycle social n'est pas
  confirmé.

## Règle de lecture des chiffres

Aucun compte de tests n'est écrit ici. La source unique est [`CHIFFRES-CANONIQUES.md`](CHIFFRES-CANONIQUES.md) § 3 : la commande, la date du dernier relevé, et rien d'autre.

Un chiffre recopié dans deux pages finit par diverger. Quand un compte est nécessaire, il se lit dans la sortie de la commande, à sa date.
