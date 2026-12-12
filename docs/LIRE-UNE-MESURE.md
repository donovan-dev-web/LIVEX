# Lire une mesure LIVEX

> **Fait foi ailleurs.** Cette page décrit ; elle ne fixe pas les valeurs. [compteurs de tests](./governance/CHIFFRES-CANONIQUES.md) · [version du contrat SYNE↔PRISM](./prism/CONTRAT-VERSIONS.md) · [statut des portes](./governance/PORTES-G0-G8.md) · [empreintes et leur historique](./prism/DETERMINISM.md).

**Objet** : mode d'emploi de lecture d'une mesure de performance ou de comptage.
**Statut** : [MÉTHODE]
**Dépend de** : [`README.md`](../README.md), [`governance/LIVEX-CURRENT-STATUS.md`](governance/LIVEX-CURRENT-STATUS.md), [`echos/METRICS_DICTIONARY.md`](echos/METRICS_DICTIONARY.md)
**Source** : `prism/PERFORMANCE.md`, `prism/PERF-P9-PROFILE.md`, `syne/PERFORMANCE.md`

---

## 1. Pourquoi une valeur seule ne dit rien

Un nombre sans son **périmètre** et sans sa **provenance** n'est pas une mesure. C'est un fragment de relevé. Deux personnes peuvent citer le même chiffre et parler de deux choses différentes : le tick calculé par l'hôte, ou l'aller-retour complet vu par le client. La différence n'est pas un détail de vocabulaire : c'est le sens de la valeur.

La règle tient en une phrase : **un budget se lit sur son périmètre**. Un budget de tick se compare à un tick ; un budget d'aller-retour se compare à un aller-retour.

## 2. Les périmètres

Les documents de performance nomment les périmètres. Il faut les citer tels quels.

| Périmètre | Ce qu'il mesure | Où il est nommé |
| :-- | :-- | :-- |
| **Tick du monde (hôte)** | Le travail d'un tick dans l'hôte PRISM : perception, pathfinding, écritures, macro-actions. | `prism/PERFORMANCE.md` § 2 bis |
| **Décision SYNE** | La cognition côté client : décision, planification, mémoire spatiale. | `prism/PERFORMANCE.md` § 2, colonne `decide` |
| **Transport** | La sérialisation, l'échange et la lecture, hors hôte. | `prism/PERFORMANCE.md` § 2 bis |
| **Aller-retour complet** | Le tick de l'hôte plus le transport côté client. | `prism/PERFORMANCE.md` § 2 bis |

Un relevé qui ne nomme pas son périmètre n'est pas comparable. Un relevé qui nomme un périmètre et un budget d'un autre périmètre est faux, même si les deux valeurs sont exactes.

## 3. Les nombres d'un relevé

Un relevé publie plusieurs nombres, et chacun répond à une question différente.

- **Médiane** — la valeur du milieu. Elle décrit le régime courant. Elle **masque la queue** : une minorité de ticks lents peut disparaître derrière elle.
- **p95** — la valeur sous laquelle se trouve la grande majorité des ticks. Elle décrit les à-coups. Un budget jugé sur la médiane seule peut être tenu en apparence et manqué en pratique.
- **Erreur-type** — la dispersion des runs entre eux. Elle dit si la mesure est stable. Une erreur-type large interdit de conclure à un écart.
- **Seuil de variance** — la dispersion maximale admise pour qu'un relevé serve de référence. Au-delà, le relevé est un indice, pas une preuve. Le seuil est fixé par le protocole de mesure, pas après lecture des résultats.

Les documents de performance publient aussi l'étendue entre le run le plus rapide et le plus lent. Elle explique pourquoi une machine de développement partagée donne des chiffres différents d'une machine dédiée.

## 3bis. Les unités

Une valeur sans unité n'est pas lisible. Les unités du dépôt :

| Grandeur | Unité | Où elle s'écrit |
| :-- | :-- | :-- |
| Durée d'un tick | milliseconde (ms) par tick | `docs/prism/PERFORMANCE.md`, `docs/syne/PERFORMANCE.md` |
| Cadence | tick par seconde (tick/s) | `docs/prism/PERFORMANCE.md` § 5 |
| Durée simulée | tick, jamais seconde | partout : 1 tick = 1 minute simulée |
| Population | agent | relevés de campagne |
| Mémoire | mégaoctet (Mio) | relevés de release |
| Taille de paquet | mégaoctet (Mio) et nombre de fichiers | `docs/governance/LIVEX-CURRENT-STATUS.md`, et le fichier `distribution.json` produit par `scripts/release/build_distribution.py` |
| Couverture de tests | pour cent (%) | `docs/echos/README.md` |

Les métriques d'analyse ont leur unité dans le catalogue ECHOS : [`echos/METRICS_DICTIONARY.md`](echos/METRICS_DICTIONARY.md). Une mesure recopiée sans son unité d'origine est une faute de lecture.

## 3ter. Le format d'une empreinte

Une empreinte est un entier 64 bits, écrit en hexadécimal sur **16 caractères**, sans préfixe : `855fdc2e1387e8d3`. Les rapports publient parfois le décimal en regard ; les deux désignent la même valeur.

| Empreinte | Ce qu'elle couvre |
| :-- | :-- |
| Empreinte de monde | terrain, zones, sites d'apparition, version de génération, graine, tentative, `contentHash` |
| Empreinte de trajectoire | cases, inventaires agrégés, `sheltered`, compteurs d'événements toutes les 100 ticks |
| Empreinte d'octets | flux complet, rejeu bit-à-bit |
| Empreinte couplée | SYNE et PRISM sur le même run |

Deux empreintes identiques disent que deux runs sont identiques **au niveau choisi**. Elles ne disent rien de plus. Le `contentHash` du pack n'est pas une empreinte de run : c'est l'identité du contenu.

## 4. La provenance d'un relevé

Un relevé reproductible archive ce qui permet de le refaire :

- le **build** et la configuration (Release, profil de mesure) ;
- la **plateforme** et la **machine** ;
- le **profil** de charge et le **contenu** utilisé, avec son empreinte ;
- la **graine** ;
- les **versions** des composants ;
- les **empreintes** produites par le run.

Ces éléments sont exigés par les protocoles d'expérience (`experiments/README.md`). Sans eux, un relevé ne se rejoue pas, donc il ne se vérifie pas.

## 5. Exemple de lecture fautive

**Lecture fautive.** « Le tick tient son budget. » La phrase compare un budget de tick à un chiffre d'aller-retour, ou l'inverse. Elle mélange deux périmètres et conclut sur le mauvais objet.

**Correction.** Nommer le périmètre, nommer le budget associé, puis comparer. Si le chiffre publié est un aller-retour, écrire : « l'aller-retour est comparé au budget d'aller-retour ; le tick de l'hôte est un autre chiffre ». Si le relevé ne donne pas le périmètre, écrire que la comparaison n'est pas possible en l'état.

**Autre lecture fautive.** Citer une médiane et conclure sur la stabilité. La médiane ne dit rien de la dispersion. Il faut lire l'erreur-type et le p95 avant de conclure.

## 6. Ce que cette page ne fait pas

Cette page ne publie aucune valeur. Les valeurs vivent dans [`governance/CHIFFRES-CANONIQUES.md`](governance/CHIFFRES-CANONIQUES.md), avec leur commande et leur source. Les budgets vivent dans les documents de performance de chaque composant. Une page de méthode qui cite des chiffres devient une source concurrente : c'est précisément ce que la passe éditoriale veut éviter.

## Sources

- `prism/PERFORMANCE.md` — périmètres, budgets, médiane et p95, erreur-type des runs.
- `prism/PERF-P9-PROFILE.md` — profil de mesure, postes du tick, méthode d'optimisation.
- `syne/PERFORMANCE.md` — budgets par sous-système côté SYNE.
- `experiments/README.md` — provenance exigée d'un relevé.
- `echos/API_REST.md` — provenance d'une métrique calculée.
