# Chapitre 4. Six lignées, six dettes

Ma question n'est pas née seule. Elle s'inscrit dans six lignées que je raconte ici non comme un catalogue, mais comme les six réponses partielles dont LIVEX tente la synthèse. Chacune explique un choix du système actuel. Aucune n'est citée pour décorer : chacune a laissé une trace vérifiable dans le code ou dans la méthode, et chacune laisse une dette, c'est-à-dire un problème qu'elle n'a pas résolu et que ce projet doit affronter.

Lire ce chapitre comme une généalogie aide pour la suite. Chaque fois qu'un chapitre technique décrira un mécanisme, le lecteur pourra se demander de quelle lignée l'idée provient, et ce que LIVEX y a changé. Une tradition ne donne pas seulement une inspiration : elle donne aussi une limite. Ce qu'une tradition n'a pas su résoudre indique l'endroit où le projet doit être neuf.

```mermaid
flowchart TB
    AL["Vie artificielle : de petites règles"] --> LIV["LIVEX"]
    SC["Systèmes complexes : la rétroaction"] --> LIV
    MAS["Multi-agents : la preuve miniature"] --> LIV
    IC["Intelligence collective : sans chef"] --> LIV
    BDI["BDI : le cadre cognitif"] --> LIV
    GEN["Agents génératifs : la leçon en creux"] --> LIV
    LIV --> Q["Une synthèse : mécaniste, tracée, rejouable"]
```

*Légende : six traditions et ce que le projet en retient. Ce que ce schéma ne montre pas : ni la chronologie des emprunts, ni les dettes, qui sont pourtant la partie utile du chapitre ; le tableau de la section 4.7 les rassemble.*

## 4.1 Vie artificielle : l'audace de ne pas programmer le résultat

La vie artificielle étudie les systèmes vivants à travers des systèmes artificiels. Le terme a été popularisé par Christopher Langton lors du premier colloque sur le sujet, en 1987, avec une formule programmatique : la vie telle qu'elle pourrait être, par opposition à la vie telle qu'elle est. Elle ne cherche pas à simuler des organismes existants ; elle cherche à comprendre les principes du vivant (auto-organisation, adaptation, reproduction, évolution) à travers des systèmes simplifiés.

Trois exemples ont marqué cette lignée : les automates cellulaires de Conway, dont le *Game of Life* date de 1970, les fourmis artificielles et l'optimisation par colonies de fourmis de Dorigo (1992), et les créatures virtuelles de Karl Sims (1994). Ce qui frappe dans ces travaux n'est pas la ressemblance avec le vivant : c'est le peu de règles nécessaires pour produire une dynamique qui ne se laisse pas lire d'avance.

**Ce dont LIVEX hérite.** Une conviction : un petit jeu de règles peut engendrer des dynamiques riches, à condition d'accepter de ne pas programmer le résultat. Et un environnement qui a une matière : des réserves qui s'épuisent et se régénèrent, une géographie qui résiste, des rythmes qui scandent. Sans cette matière, l'inattendu n'a nulle part où naître.

**Ce que LIVEX y ajoute.** La vie artificielle classique produit de la richesse morphologique ou spatiale, rarement de la richesse sociale. Ses créatures évoluent, mais elles ne forment guère de groupes, ne se font pas confiance, ne se trompent pas mutuellement. Je garde l'audace de l'émergence, mais je déplace l'objet : ce n'est plus la forme de la créature qui émerge, c'est la structure du groupe. Il faut donc, en plus de la matière, une cognition et une communication, ce que cette lignée fournit rarement.

**La dette.** Un petit jeu de règles produit beaucoup, mais il ne produit pas d'explication. La vie artificielle montre des dynamiques ; elle ne trace pas, décision par décision, la chaîne qui les a produites. Cette dette est la plus lourde du projet, et c'est elle qui impose la boucle à ordre causal et les traces de décision décrites aux chapitres 8 et 11.

## 4.2 Systèmes complexes : la rétroaction comme cœur et comme point critique

La science des systèmes complexes étudie des systèmes composés de nombreux éléments en interaction, dont le comportement global est difficile à prédire à partir des propriétés individuelles. Les travaux de John Holland (*Emergence: From Chaos to Order*, 1998), de Murray Gell-Mann et de la Santa Fe Institute ont établi les fondements du domaine.

Quatre propriétés y reviennent : l'émergence (le global résulte des interactions locales), l'adaptation (les agents modifient leur comportement selon l'environnement), l'auto-organisation (des structures apparaissent sans ordonnateur central) et la rétroaction (les résultats des actions modifient les conditions qui les ont produites).

**Ce dont LIVEX hérite.** Le monde est pensé comme un système complexe. Les entités sont adaptatives : leur décision dépend de leur état et de leur perception. Les groupes, revus à intervalle régulier, modifient les interactions futures. Les boucles de rétroaction sont le cœur du projet et, en même temps, son point le plus critique. C'est parce que les résultats modifient leurs propres conditions qu'il faut mesurer sans toucher.

**Ce que LIVEX y ajoute.** Une exigence de traçabilité. Les systèmes complexes se contentent souvent de constater un comportement global ; je veux pouvoir remonter, pour chaque décision, à la chaîne complète des causes locales. Cette exigence change la nature du projet : il ne suffit pas que le comportement apparaisse, il faut encore qu'il soit explicable, décision par décision.

**La dette.** La rétroaction rend l'attribution difficile. Une différence entre deux campagnes peut venir d'une règle, d'une boucle, ou de leur combinaison. Le projet paie cette dette par le contre-factuel : une ablation qui retire le mécanisme supposé et mesure ce qui change, avec un seuil fixé avant le run.

## 4.3 Simulation multi-agents : la preuve miniature

La simulation multi-agents est un paradigme de modélisation dans lequel des agents autonomes interagissent dans un environnement partagé. Les travaux de Joshua Epstein et Robert Axtell avec *Sugarscape* (1996) ont montré que des structures sociales complexes (migration, commerce, conflit) pouvaient apparaître à partir de règles individuelles simples, dans un environnement aux ressources limitées.

Quatre principes y sont constants : l'autonomie (chaque agent décide), l'hétérogénéité (les agents peuvent différer), l'interaction locale (les agents n'interagissent qu'avec leurs voisins) et l'environnement partagé (un espace commun).

**Ce dont LIVEX hérite.** Ces quatre piliers, auxquels j'ajoute ce qui manquait. L'autonomie, par l'utilité transparente. L'hétérogénéité, par des traits tirés autour d'une valeur neutre, singuliers par individu. L'interaction locale, par une portée de perception et une portée de parole, avec une ligne de vue masquée par les obstacles. L'environnement partagé, par des réserves finies. Et surtout, une mémoire qui s'efface, des croyances bornées qui expirent, une communication dégradable : deux entités au même endroit peuvent voir deux mondes différents et décider différemment.

**Ce que LIVEX y ajoute.** La persistance longue et le déterminisme. La plupart des simulations multi-agents tournent quelques milliers de pas et s'arrêtent. Je veux pouvoir sauvegarder, reprendre et rejouer à l'identique un monde qui a vécu. Cette contrainte technique est ce qui rend la comparaison contrôlée possible.

**La dette.** La preuve miniature ne passe pas l'échelle. Un monde de quelques dizaines d'agents se raconte ; un monde de mille agents demande une performance que le projet ne tient pas encore à la date de cette édition (source : `docs/governance/LIVEX-CURRENT-STATUS.md`, § G1). Tant que ce budget de tick n'est pas tenu, les conclusions restent bornées aux populations mesurées.

## 4.4 Intelligence collective : la robustesse sans chef

L'intelligence collective étudie comment des systèmes distribués, sans contrôleur central, produisent des structures ou des solutions globales adaptatives. Les travaux d'Eric Bonabeau, Marco Dorigo et Guy Theraulaz (*Swarm Intelligence*, 1999) ont synthétisé les principes de l'essaim : autonomie des agents, émergence de comportements collectifs, fonctionnement distribué.

Les systèmes d'essaim, fourmis, abeilles, poissons, oiseaux, montrent comment des règles locales simples, par exemple suivre son voisin ou aller vers la source la plus proche, produisent des organisations robustes et adaptatives.

**Ce dont LIVEX hérite, et ce dont il se distingue.** Je retiens la robustesse sans chef, mais je ne me contente pas de suivre des voisins. Je veux du raisonnement. Les entités ne suivent pas une règle d'essaim : elles raisonnent, se souviennent, communiquent parfois de travers, coopèrent ou s'affrontent. Ce qui ressemble à une structure collective naît ici de l'interaction entre cognition individuelle et contraintes environnementales, pas d'une règle de suivi.

**Ce que LIVEX y ajoute.** La possibilité de l'échec. Un essaim est robuste par construction : ses règles de suivi garantissent la cohésion. Mon monde, au contraire, laisse les entités se tromper, se méfier, s'ignorer. Une structure collective peut ne jamais apparaître, ou apparaître puis disparaître. Cette fragilité n'est pas un défaut : c'est ce qui rend l'observation intéressante. Un système qui produit toujours le même résultat n'a rien à révéler.

**La dette.** Il n'y a pas d'essaim dans LIVEX, et il ne faut pas lire ce texte en cherchant une métaphore animale. Il y a de la cognition individuelle contrainte. La nuance déplace l'explication du suivi vers la décision, ce qui la rend plus fragile et plus vérifiable à la fois.

## 4.5 BDI : le cadre organisationnel, et ce que les formules engagent

L'architecture BDI (*Beliefs, Desires, Intentions*) est un modèle cognitif pour agents rationnels, proposé par Anand Rao et Michael Georgeff en 1995. Elle structure le raisonnement en croyances (ce que l'entité tient pour vrai, correct ou erroné, complet ou partiel), désirs ou objectifs (ce qu'elle cherche à obtenir), et intentions (ce à quoi elle s'engage). Le cycle suit une séquence : perception, mémoire, croyances, besoins, objectifs, évaluation, délibération, intention, action, conséquences, nouvelles perceptions.

**Ce dont LIVEX hérite.** Le formalisme comme structure d'organisation du raisonnement. Je ne cherche pas à implémenter une théorie philosophique de l'esprit. BDI sert de cadre : les croyances décrivent le modèle interne de l'entité, les objectifs expriment ses motivations, les intentions représentent ses engagements. La sélection d'action utilise une approche par utilité, transparente et explicable.

**Ce que LIVEX y ajoute.** L'opérationnalisation chiffrée. Là où le BDI classique reste souvent descriptif, chaque terme reçoit ici une valeur numérique, une règle de mise à jour et une trace. Une croyance porte une confiance entre zéro et un. Un objectif a une priorité calculée. Une intention a une durée et un seuil d'interruption. Cette concrétion est ce qui rend le cadre vérifiable plutôt que philosophique.

Je cite les formules structurelles, sans leurs constantes, parce que les constantes vivent dans le code et dans l'annexe B.

```text
utilité = (bénéfice − coût − risque) × confiance × personnalité + urgence
priorité = besoin × probabilité × urgence
cohésion(P, Q) = min(confiance de P vers Q, confiance de Q vers P) × affinité(P, Q)
```

La confiance perceptuelle décroît avec la distance, avec un plancher ; la saillance d'un souvenir décroît exponentiellement avec son âge ; la révision de croyance applique une pénalité aux concurrentes d'un signal contraire et un bonus à celles qui s'alignent, avec des bornes par pas, une érosion temporelle et une expiration ; la confiance d'un message se dégrade à chaque saut. Chaque constante est un paramètre réel, modifiable, dont le changement serait visible dans les trajectoires. Le chapitre 8 donne le calcul complet d'une décision, et l'annexe B donne la fiche de chaque métrique et de chaque formule.

**La dette.** Une formule donne une fausse impression de certitude. Écrire cette utilité ne signifie pas que la décision est vraie, ni même qu'elle est bonne : cela signifie qu'elle est calculable et reproductible. Un agent peut prendre, par ce calcul, une décision absurde, parce que ses croyances étaient fausses ou son estimation du risque erronée. La formule n'est pas un oracle, c'est une règle du jeu. Et plusieurs constantes sont héritées, non calibrées : je le dis chaque fois qu'elles comptent, parce qu'une constante héritée n'est pas une référence.

## 4.6 Agents génératifs : la leçon en creux

Les travaux récents sur les agents génératifs à base de modèles de langage (*Generative Agents*, Joon Sung Park et al., 2023) ont montré qu'un petit nombre d'agents dotés de mémoire narrative, de réflexion et de planification pouvaient produire des comportements sociaux riches dans un environnement simulé.

Cette approche présente quatre limites décisives pour la question directrice : le coût par entité et par tick, la non-reproductibilité du modèle probabiliste, l'intraçabilité de la causalité, et la cohérence fragile dans la durée. Le chapitre 2 les détaille.

**Ce dont LIVEX hérite.** Une leçon en creux. Pour répondre à la question, il fallait refuser le modèle opaque au cœur du monde. Aucun réseau de neurones ne décide dans LIVEX à l'état décrit. Si un tel modèle y entre un jour, ce sera comme une expérience identifiée, comparée à une base qui s'en passe.

**Ce que LIVEX y ajoute.** Une alternative mesurable. Là où les agents génératifs montrent ce qu'un langage riche permet d'obtenir, LIVEX montre ce qu'une cognition pauvre mais transparente permet d'obtenir. Les deux expériences ne se remplacent pas : elles répondent à deux questions différentes. La mienne est : que produit un ensemble de lois locales et rejouables ? Elle n'exige pas de langage, elle exige des causes lisibles.

**La dette.** Refuser le langage, c'est renoncer à une partie de la richesse observable. Un monde sans parole naturelle ne produira pas de rumeur au sens fort, ni de récit, ni de négociation complexe. La dette est assumée : la communication du projet transporte des états, pas des phrases, et le chapitre 10 en montre les conséquences.

## 4.7 Six dettes, une synthèse

Les six lignées ne sont pas une bibliographie : elles sont une généalogie de décisions, et un inventaire de dettes.

| Lignée | Réponse partielle | Choix de LIVEX | Dette laissée |
| :-- | :-- | :-- | :-- |
| Vie artificielle | un petit jeu de règles produit de la richesse | un environnement qui a une matière, non un décor | aucune explication des dynamiques observées |
| Systèmes complexes | le global naît du local, la rétroaction compte | entités adaptatives, groupes revus, instrumenter sans toucher | attribution difficile entre règle, boucle et combinaison |
| Multi-agents | migration, commerce et conflit depuis du simple | autonomie, hétérogénéité, localité, cognition faillible | preuve bornée aux petites populations |
| Intelligence collective | robustesse sans chef | raisonnement individuel contraint, pas suivi de voisins | pas d'essaim, donc pas de garantie de cohésion |
| BDI | structure du raisonnement rationnel | croyances, objectifs, intentions, utilité transparente | constantes héritées, non calibrées |
| Agents génératifs | richesse sociale sans reproductibilité | refus du modèle opaque au cœur du monde | pas de langage naturel, donc pas de récit |

Ce tableau se lit dans les deux sens. Lu de gauche à droite, il explique chaque choix du système. Lu de droite à gauche, il énumère ce que le projet ne sait pas encore faire, et qui revient dans les limites du chapitre 27.

## 4.8 Ce que ce chapitre apporte à la question directrice

Ce chapitre a situé LIVEX dans six lignées et montré que chaque choix du projet répond à une réponse partielle trouvée ailleurs. Ni la vie artificielle, ni les systèmes complexes, ni le multi-agents, ni l'intelligence collective, ni le BDI, ni les agents génératifs ne suffisent seuls. LIVEX tente leur synthèse autour d'un invariant : un monde mécaniste, traçable et rejouable.

Il a aussi nommé six dettes. C'est la partie la plus utile du chapitre, parce qu'une dette nommée oriente le travail, alors qu'une inspiration admirée ne l'oriente pas. La suite du texte revient sur chacune d'elles, et le chapitre 27 les rassemble avec les limites de méthode et de couverture.

## 4.9 Ce que ce chapitre ne permet pas encore de conclure

- Il ne prétend pas que les six lignées soient exhaustives. D'autres traditions, comme les systèmes dynamiques hors équilibre ou l'économie expérimentale, pourraient revendiquer une place.
- Il n'établit pas qu'une synthèse soit supérieure à chacune prise séparément. C'est une hypothèse de conception, que l'expérience devra confronter.
- Il ne garantit pas que les emprunts restent valides hors de leur contexte d'origine. Une architecture cognitive conçue pour un robot n'a pas les mêmes contraintes qu'une entité de monde virtuel.
- Il ne fige pas l'état de l'art. Une lignée pourrait évoluer et rendre un choix du projet obsolète, y compris le refus du modèle opaque.
