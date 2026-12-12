# Promesses et limites

**Composant** : LIVEX (général)
**Statut** : [STABLE]
**Dépend de** : `VISION.md`, `FAQ.md`, `ETHICS_AND_SCOPE.md`, `GLOSSARY.md`, `../../README.md`

---

Cette page répond à une question simple : **que peut-on dire de LIVEX sans se tromper ?**
Elle range chaque promesse courante en trois cas : vraie, fausse, non mesurée.
Le [`README.md`](../../README.md) fait autorité pour les faits. `VISION.md` dit la direction :
c'est un document de cadrage, pas un relevé de résultats.

## Tableau de synthèse

| Sujet | Promesse fréquente | Réponse | Statut |
| :-- | :-- | :-- | :-- |
| Temps réel | « LIVEX tourne en temps réel » | Le projet ne publie pas cette garantie. Un tick coûte ce qu'il coûte, et le budget se lit par périmètre. | Faux |
| Intelligence | « Les agents sont intelligents » | Les agents décident par utilité et croyances explicites. Aucune intelligence générale n'est revendiquée. | Faux |
| Apprentissage | « Les agents apprennent » | La cognition est explicite et inspectable ; pas d'apprentissage automatique dans la boucle. | Faux |
| Société, culture | « Une société émerge » | Groupes et communautés se mesurent. Société et culture restent un horizon de recherche. | Non mesuré |
| LLM | « Un LLM pilote les agents » | Aucun LLM dans la boucle de décision. | Faux |
| Échelle | « Des milliers d'agents tournent » | Il existe des cibles de charge et des budgets, pas des garanties. | Non mesuré |
| Jeu, réalisme | « C'est un jeu » | Le projet n'est pas un jeu et ne vise pas le réalisme graphique avant maturité. | Faux |
| Preuve d'émergence | « LIVEX prouve l'émergence » | Un indice est une mesure particulière, jamais une preuve. | Faux |

## Temps réel

**La promesse.** Le monde avance en direct, comme une horloge.

**La réponse.** LIVEX simule par ticks. Le coût d'un tick dépend de la charge, de la machine et
du périmètre mesuré. Un budget de tick est une cible de travail, pas une horloge.
Voir [`../prism/PERFORMANCE.md`](../prism/PERFORMANCE.md) et
[`../syne/PERFORMANCE.md`](../syne/PERFORMANCE.md).

**Ce qui est vrai.** Le monde est persistant et observable : on peut le mettre en pause, le
reprendre et le rejouer. C'est une autre propriété que le temps réel.

**Statut.** Faux comme garantie. La page de mesure explique comment lire un relevé :
[`../LIRE-UNE-MESURE.md`](../LIRE-UNE-MESURE.md).

## Intelligence

**La promesse.** Les agents seraient intelligents, au sens courant du terme.

**La réponse.** Les agents ont des besoins, une mémoire, des croyances et une fonction d'utilité.
Leur décision est inspectable. Le projet étudie une **émergence collective dite faible** :
des motifs de groupe naissent d'interactions locales et de règles explicites.
Voir [`VISION.md`](VISION.md) et [`GLOSSARY.md`](GLOSSARY.md), entrée `Emergence`.

**Statut.** Faux. Aucune intelligence générale n'est revendiquée, et aucune mesure ne la
soutiendrait.

## Apprentissage

**La promesse.** Les agents apprendraient de leur expérience.

**La réponse.** La cognition est explicite, déterministe et inspectable. L'amélioration d'un
agent pris seul n'est pas l'objet de recherche. Un modèle apprenant serait une expérience
séparée, pas la boucle actuelle.
Voir [`ETHICS_AND_SCOPE.md`](ETHICS_AND_SCOPE.md) et [`VISION.md`](VISION.md).

**Statut.** Faux pour la boucle livrée. Non mesuré pour une expérience séparée, qui n'existe pas.

## Société et culture

**La promesse.** Une société, avec ses institutions et ses normes, apparaîtrait dans le monde.

**La réponse.** Le projet mesure ce qu'il peut nommer : des **groupes** (graphe de cohésion) et
des **communautés** (groupes persistants, protocole E1 Colonies). Société et culture désignent
un horizon de recherche issu de l'émergence comportementale : jamais un fait mesurable
aujourd'hui. Voir [`GLOSSARY.md`](GLOSSARY.md), entrées `Société`, `Culture`, `Communauté`.

**Statut.** Non mesuré. Le mot reste un horizon, et l'écrire autrement serait une promesse
creuse.

## LLM et agents conversationnels

**La promesse.** Un grand modèle de langue déciderait à la place des agents.

**La réponse.** Aucun LLM n'est dans la boucle de décision. Un LLM futur est une piste
documentée, pas un engagement, et il poserait une question de déterminisme.
Voir [`ETHICS_AND_SCOPE.md`](ETHICS_AND_SCOPE.md).

**Statut.** Faux pour la version livrée. Piste pour la suite, sans engagement.

## Échelle

**La promesse.** « Des milliers d'agents tournent sans problème. »

**La réponse.** Le projet publie des **cibles de charge** et des budgets de tick. Les atteindre
ou non se lit sur un relevé daté, pas sur une page de présentation.
Voir le [statut transversal](../governance/LIVEX-CURRENT-STATUS.md) et
[`FAQ.md`](FAQ.md).

**Statut.** Non garanti. Une cible n'est pas une mesure.

## Jeu et réalisme graphique

**La promesse.** LIVEX serait un jeu, ou un monde photoréaliste.

**La réponse.** Le projet est un terrain d'expérimentation et une œuvre d'observation. Le rendu
est un client de lecture : il ne fait jamais avancer le monde et son arrêt ne change rien à la
simulation. Voir [`../../README.md`](../../README.md) et
[`../prism/RENDERING_SPEC.md`](../prism/RENDERING_SPEC.md).

**Statut.** Faux. Le réalisme graphique n'est pas un objectif avant maturité.

## Preuve d'émergence

**La promesse.** Une campagne démontrerait que l'émergence existe.

**La réponse.** ECHOS calcule des métriques et un **indice d'émergence** composite. Un indice
s'interprète ; il ne prouve rien à lui seul. Un résultat nul est publiable.
Voir [`../echos/LIMITATIONS.md`](../echos/LIMITATIONS.md),
[`../echos/EMERGENCE_INDICATORS.md`](../echos/EMERGENCE_INDICATORS.md) et
[`../echos/DYNAMIC_VIABILITY_INDEX.md`](../echos/DYNAMIC_VIABILITY_INDEX.md).

**Statut.** Faux. Une mesure particulière n'est pas une preuve.

## Ce que cette page ne fait pas

- Elle ne remplace pas le relevé daté : [`../governance/LIVEX-CURRENT-STATUS.md`](../governance/LIVEX-CURRENT-STATUS.md).
- Elle ne tranche pas les questions scientifiques ouvertes : [`ETHICS_AND_SCOPE.md`](ETHICS_AND_SCOPE.md).
- Elle ne publie aucune valeur. Les valeurs vivent dans les fichiers de mesure, avec leur
  provenance.
