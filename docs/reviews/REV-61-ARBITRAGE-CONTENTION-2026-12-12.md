# REV-61 — L'arbitrage de contention

**Date** : 12 décembre 2026
**Branche** : `review/projet-v2` — aucune PR
**Base de mesure** : 500 ticks, pack `minimal`, graine 7, 100 agents (même base que REV-60)

---

## 1. Ce qui a été ajouté, et ce qui n'a pas été ajouté

**Ajouté** : un **terme de coût** dans le score de chaque cible candidate. La croyance `activity` de
REV-60 (ce que fait un autre agent, et depuis combien de ticks) entre dans le calcul, jamais dans une
condition écrite.

```
score(cible) = distance² × 1000  +  poids(âge) × détour²
poids(âge)   = 1000 × (1 − âge / 120),  0 au-delà de 120 ticks
```

- **L'âge pèse** : une croyance fraîche coûte l'équivalent d'un détour de 8 cases ; à 120 ticks, elle
  ne pèse plus rien. Un bloc libéré revient donc dans le jeu tout seul — c'est la condition posée par
  Donovan, et elle est testée (`WeightPermille`).
- **Ce n'est pas une règle** : le code ne dit jamais « si un autre mine ce bloc, prends-en un autre ».
  Il ajoute un nombre au score ; la comparaison fait le reste.
- **Attendre peut gagner** : quand aucune autre cible ne bat le score de la cible occupée, elle est
  conservée. L'agent va y travailler et attend (`macro_in_flight` côté hôte). C'est une décision, pas
  un bug.
- **Les deux cases d'un gisement comptent** : le bloc (un mineur le vise) et la case d'approche (un
  agent y va ou s'y tient). L'âge retenu est celui de la croyance la plus fraîche des deux. Sans cela
  le coût ne s'appliquait jamais : la première version comparait le bloc à des croyances qui visent la
  case d'approche, et la mesure rendait **0 changement de cible**.
- **Arithmétique entière** (`ContentionCost`, unité = distance² × 1000) : aucun flottant, donc aucun
  risque de divergence entre plateformes.

**Non ajouté** : aucune nouvelle structure de savoir, aucun champ de configuration, aucun état
« j'attends pour X ». Le coût est recalculé depuis les croyances à chaque choix de cible.

## 2. Les options qui existaient réellement

| Option | Existe ? | Où | Ce que la mesure montre |
| :-- | :-- | :-- | :-- |
| **Attendre** | **Oui** | garder la cible occupée : l'agent y va et réessaie ; PRISM répond `macro_in_flight` | **123 choix sur 852** (14,4 %) gardent une cible dont la case d'approche est crue occupée |
| **Changer de cible** | **Oui, désormais** | `PrismResourceSites` parcourt les 757 gisements ; le score arbitre | **74 changements sur 852** (8,7 %) : la cible occupée perd contre une autre |
| **Échanger** | Oui comme désir, **pas comme remède à une cible occupée** | `Trade` est généré par `PlanLibrary` quand un pair est cru avec confiance > 0,5 ; la négociation existe | **0** échange motivé par une cible occupée : le troc porte sur nourriture/eau, jamais sur un bloc. Le simuler pour un gisement aurait été un mensonge |
| **Entrer en conflit** | **Non** | `Attack`/`Defend` sont des primitives d'exécution, **jamais générées** (`DesireFactory` les exclut, aucun plan ne les émet) | **0** : l'option n'existe pas dans le moteur, elle n'a donc pas été simulée |

## 3. L'effet mesuré

| Mesure | Avant (REV-60) | Après (coût de contention) |
| :-- | --: | --: |
| empreinte couplée | `6cc161b0b9914bc8` | **`c6b35eeb37ee0a71`** (deux exécutions identiques) |
| décisions | 49 450 | 49 450 |
| commandes émises | 4 366 | **4 350** |
| `action_started` | 7 172 | 7 132 |
| `action_failed:macro_in_flight` | 363 | **367** |
| récolte `log` / `stone` | 85 / 13 | **85 / 13** |
| fabrications | 170 | 170 |
| chaînes terminées / abandons | 0 / 0 | 0 / 0 |
| conflits de case | 1 844 | **1 833** (−0,6 %) |
| actions écrasées | 14 | 14 |
| décisions `Idle` avec besoin critique | — | **0** |

**Ce que cela dit** : le coût existe, il se déclenche (74 décisions), il **ne coûte rien à la
récolte** et il réduit légèrement les conflits de case. Il ne transforme pas le run : les agents
continuent de travailler, ils choisissent simplement un autre gisement une fois sur douze quand
l'information est fraîche.

**L'empreinte a changé.** Ce n'est pas un recalage : aucune valeur n'était épinglée côté SYNE, et le
changement est un **changement de décisions**, pas de charge utile. Il est donc mesuré, pas re-piné.
Les suites PRISM et SYNE ne pincent pas cette empreinte : elles restent vertes sans modification.

## 4. Calibration du détour (mesurée, pas choisie au hasard)

| Détour équivalent | Changements de cible | Récolte `log`/`stone` | Fabrications | Conflits de case |
| --: | --: | :-- | --: | --: |
| **8 (retenu)** | **74** | **85 / 13** | **170** | **1 833** |
| 40 | 5 740 | 80 / 9 | 139 | 1 295 |

À 40, les agents évitent presque tout et la production baisse. À 8, la récolte est intacte et le coût
mord déjà. La valeur retenue est donc la plus grande qui ne coûte rien à la récolte sur cette base.

## 5. Y a-t-il des agents qui attendent un besoin non satisfait ?

**Non, sur cette base** : **0 décision `Idle` prise avec un besoin critique** sur 49 450 décisions.
Les 123 attentes observées sont des attentes **devant un gisement occupé**, pas des agents immobiles
sans rien faire : ils se déplacent et retentent. Le symptôme décrit par Donovan (besoin non satisfait
indéfiniment) n'apparaît pas ici.

## 6. Contrôles

- **PRISM 582/582**, **SYNE 878/878** (Core 642, Console 236).
- 6 tests ajoutés : 5 sur `ContentionCost` (décroissance de l'âge, ordre inchangé à poids nul,
  équivalence du détour, lecture de la cible d'une activité, âge le plus frais) et 1 sur le choix de
  gisement (périmé → la plus proche gagne ; frais → elle perd ; occupation d'une cible lointaine →
  rien ne bouge).
- Sonde de mesure (`LIVEX_CONTENTION_PROBE`) **retirée** avant le commit ; deux exécutions du binaire
  final donnent la même empreinte et la même récolte.
- Arbre propre, aucun processus, aucune PR.

## 7. Ce qui reste ouvert

- L'échange comme remède à une cible occupée n'existe pas : le troc porte sur des ressources
  consommables. En faire un remède serait une conception nouvelle, pas un raccordement.
- Le conflit n'est pas une option : `Attack` n'est jamais générée.
- La calibration (8 cases, 120 ticks) vient de cette base ; une autre densité de gisements peut la
  déplacer, et la mesure est reproductible avec les constantes de `ContentionCost`.
