# État des modules

**Composant** : LIVEX (général)
**Statut** : [DRAFT — PAGE INCOMPLÈTE PAR CONSTRUCTION, À REVÉRIFIER À CHAQUE RELEASE]
**Dépend de** : `../README.md`, `prism/L6-REPORT.md`, `governance/realignment/ACCESS-DECISIONS-0.17.0.md`

---

Cette page recense les **capacités livrées mais désactivées par défaut**, et l'effet de leur
activation. Ce sont des mécanismes présents dans le code, pas des projets. Les activer change le
monde ou la lecture qu'on en fait ; les laisser éteints est une décision, pas un oubli.

**Comment la liste a été établie.** Par recherche des mentions « désactivé par défaut » et
« drapeau » dans `docs/`, puis lecture des rapports de mesure et des audits de configuration.
Elle n'est pas exhaustive par construction : un réglage éteint sans documentation échappe à ce
relevé. Quand un paramètre est dans ce cas, il est signalé.

## Méthode de vérification

Une capacité est « livrée mais désactivée » si les trois conditions sont vraies. Les trois se prouvent par le code, pas par la lecture d'un rapport.

1. **La capacité existe dans le code.** Chercher son identifiant dans `prism/`, `syne/` ou `launcher/` : une classe, une constante ou une branche conditionnelle. Un nom qui n'apparaît que dans `docs/` n'est pas une capacité.
2. **Son état par défaut est éteint.** Lire la valeur par défaut à sa source : constante, propriété de settings, ou branche d'un drapeau d'environnement. Exemple : `CommunicationSettings.RelayEnabled` (`syne/Simulation.Core/Configuration/CommunicationSettings.cs`) et la variable `PRISM_DISTANCE_FIELDS` lue par `prism/Prism.Host/Hosting/PrismHostRuntime.cs`.
3. **Un test ou une mesure montre ce qui change quand on l'allume.** Sans cette preuve, la ligne reste une hypothèse et porte la mention « effet non mesuré ».

Vérification d'un cas connu, le 12 décembre 2026 :

| Capacité | Étape 1 (code) | Étape 2 (défaut) | Étape 3 (preuve) |
| :-- | :-- | :-- | :-- |
| Champ de distance par classe | `prism/Prism.Core/World/` et `PRISM_DISTANCE_FIELDS` dans `prism/Prism.Host/Hosting/PrismHostRuntime.cs` | vide : mécanisme éteint | `docs/prism/L6-REPORT.md`, ADR-015 `[Superseded]` |
| Interventions du viewer | option `--interventions` dans `prism/Prism.Host/Program.cs` | absent : lecture seule | `docs/prism/RENDERING_SPEC.md` |
| Relais de messages | `CommunicationSystem` et `communication.relayEnabled` | `false` dans `SimulationProfiles.Reference()` | `docs/syne/COMMUNICATION_PROTOCOL.md` |

Ce qui n'est pas vérifié ainsi n'a pas sa place dans le tableau.

## Tableau

| Capacité | Où | Pourquoi éteinte | Effet si on l'active | Preuve |
| :-- | :-- | :-- | :-- | :-- |
| Champ de distance par classe (PRISM-143) | variable `PRISM_DISTANCE_FIELDS` (vide, `1`, `movement`) | Mesuré et retiré comme levier de performance : le gain de guidage n'est pas démontré, le coût par classe reste élevé (≈ 36 ms) | Rejet de classe, puis guidage du déplacement par champ de distance | [`prism/L6-REPORT.md`](prism/L6-REPORT.md), [`prism/adr/ADR-015-champs-distance-bfs-par-classe.md`](prism/adr/ADR-015-champs-distance-bfs-par-classe.md) — ADR-015 est `[Superseded]` |
| Interventions du viewer | option `--interventions <journal.jsonl>` | Le viewer reste un client de lecture ; une intervention doit être journalisée pour être rejouable | Poser ou retirer un bloc, déposer un objet, depuis le viewer, avec journal | [`prism/RENDERING_SPEC.md`](prism/RENDERING_SPEC.md) |
| Primitives optionnelles SYNE | profils de configuration : `plans`, `inventory`, `commitments`, `salience`, `territories`, `seasons`, `books` | Valeurs par défaut et profil `reference` les laissent éteintes ; l'audit vérifie qu'aucune n'injecte une politique prescrite ou une information globale | Planification par plans, inventaire porté, engagements, saillance, territoires, saisons, livres | [`governance/realignment/ACCESS-DECISIONS-0.17.0.md`](governance/realignment/ACCESS-DECISIONS-0.17.0.md), [`governance/realignment/SYNE-REALIGNMENT-0.17.0.md`](governance/realignment/SYNE-REALIGNMENT-0.17.0.md) |
| Relais de messages | `communication.relayEnabled` | Désactivé par calibration : la portée de diffusion suffit dans les profils courants | Un message compris est relayé une fois par agent, dans la limite des sauts, avec perte de confiance par saut | [`syne/COMMUNICATION_PROTOCOL.md`](syne/COMMUNICATION_PROTOCOL.md) |

## Champ de distance par classe

**Ce que c'est.** Un champ de distance construit sur le graphe de déplacement, partagé par classe
de cible, pour guider les déplacements au lieu de les recalculer.

**Ce que la mesure a montré.** Le levier est mesuré, puis retiré : le coût par case reste le
facteur dominant, et le gain attendu sur le budget de tick n'est pas atteint. L'ADR correspondant
passe en `[Superseded]`. Le code reste livré derrière le drapeau, pour ne pas jeter une mesure
documentée.

**Ce qu'il faut comprendre.** Éteint, il ne coûte rien. Allumé, il change le chemin suivi par
les agents, donc les empreintes de trajectoire.

## Interventions du viewer

**Ce que c'est.** Des actions d'écriture faites depuis le visualiseur : poser ou retirer un bloc,
déposer un objet.

**Pourquoi elles sont éteintes.** Le viewer ne doit pas faire avancer le monde par accident. Une
intervention n'est admise que si elle est journalisée, donc rejouable et attribuable.

**Ce qu'il faut comprendre.** Une intervention journalisée n'est pas une triche : c'est une
entrée de plus dans l'histoire du monde, avec sa trace.

## Primitives optionnelles de SYNE

**Ce que c'est.** Des mécanismes de cognition et d'état social qui existent dans le moteur et
restent éteints dans les profils courants : plans, inventaire, engagements, saillance,
territoires, saisons, livres.

**Pourquoi elles sont éteintes.** La configuration de référence décrit un agent qui décide avec
ce qu'il perçoit et ce qu'il croit, sans institution injectée. L'audit vérifie que ces primitives
n'ajoutent ni politique prescrite ni information globale dans la décision individuelle.

**Ce qu'il faut comprendre.** Allumer une primitive change la référence expérimentale. Un
résultat obtenu avec une primitive active ne se compare pas à un résultat obtenu sans elle. La
règle d'ablation du dossier `experiments/` s'applique.

## Relais de messages

**Ce que c'est.** La retransmission d'un message compris par un agent qui l'a reçu.

**Pourquoi il est éteint.** La calibration a montré que la diffusion locale suffit. Le relais
reste disponible pour les profils qui ont besoin de faire circuler une information au-delà du
rayon, au prix d'une confiance dégradée.

**Ce qu'il faut comprendre.** Le relais ne crée pas d'information : il transporte un message déjà
compris, une fois par agent, et la confiance baisse à chaque saut.

## Paramètres présents mais non lus

Un paramètre déclaré n'est pas un paramètre actif. Cas relevé :
`communication.trustDecay` est déclaré mais non lu par le pipeline, qui utilise un autre facteur
de décroissance. Le modifier n'a donc aucun effet.
Voir [`syne/COMMUNICATION_PROTOCOL.md`](syne/COMMUNICATION_PROTOCOL.md).

## Ce que cette page ne couvre pas

- Les capacités **non livrées** : elles appartiennent à la feuille de route.
- Les capacités **livrées et actives** : elles appartiennent au relevé daté
  ([`governance/LIVEX-CURRENT-STATUS.md`](governance/LIVEX-CURRENT-STATUS.md)).
- Les réglages de performance propres à une machine : ils appartiennent aux fichiers de mesure.

## Registre des dettes

| Dette | État | Décision |
| :-- | :-- | :-- |
| `communication.trustDecay` | Déclaré dans la configuration, **non lu** par le pipeline, qui utilise `agents.trust.decayFactorPerTick` | **Ne pas retirer** : des profils peuvent porter la clé. La dette se tranchera avec l'expérience qui l'utilisera. |

Une dette s'ajoute avec sa date et sa décision. Elle ne se supprime pas en silence.

## Voir aussi

- [`presentation/GLOSSARY.md`](presentation/GLOSSARY.md) — `Relais`, `Campagne`, `Profil`.
- [`prism/CONFIGURATION.md`](prism/CONFIGURATION.md) — clés de configuration PRISM.
- [`governance/IMPLEMENTATION-PLAN-2026-11-15.md`](governance/IMPLEMENTATION-PLAN-2026-11-15.md) — décisions de mesure.
