# Chapitre 9. La décision d'un agent, de la perception à l'action

Je prends un agent, Charlie. Faim haute, énergie basse, une source de nourriture accessible, un voisin qui parle à portée. Que va-t-il faire ? Personne ne l'a écrit. C'est l'architecture cognitive de SYNE, croyances, désirs et intentions opérationnalisés par une utilité transparente, qui tranche, chiffres à l'appui, de façon rejouable à l'identique.

Ce chapitre est le cœur du texte, parce qu'il répond à la question la plus concrète que pose la question directrice : comment une entité, à partir de règles locales, choisit-elle une action que personne n'a écrite pour elle ? La réponse tient en une chaîne. Des besoins produisent des objectifs. Des objectifs produisent des actions candidates. Une fonction d'utilité les classe, et le maximum l'emporte. Rien de tout cela n'est magique, et rien n'est caché.

```mermaid
flowchart TB
    PER["Perception locale, reçue par contrat"] --> MEM["Mémoire faillible"]
    MEM --> CRO["Croyances révisées"]
    BES["Besoins qui montent"] --> OBJ["Objectifs prioritaires"]
    CRO --> OBJ
    OBJ --> CAND["Actions candidates"]
    CAND --> UTI["Utilité de chaque action"]
    UTI --> DEC["Décision : le maximum"]
    DEC --> ACT["Commande émise"]
    ACT --> MON["Monde modifié par l'hôte"]
    MON --> PER
```

*Légende : la chaîne de décision, du besoin à la commande, avec le retour du monde par la perception. Ce que ce schéma ne montre pas : ni les bornes du calcul, ni les interruptions, qui figurent plus bas ; ni le fait que deux entités placées au même endroit ne perçoivent pas la même chose.*

**Pourquoi ce chapitre compte pour la question directrice.** Un thermostat ne décide pas de chauffer, il exécute une règle. La question exige autre chose : des entités qui choisissent à partir d'un état interne et d'un modèle imparfait du monde, sans qu'aucune conduite leur soit dictée. Ce chapitre montre comment un manque devient un objectif, comment un objectif devient une action candidate, et comment une formule tranche. Le point décisif est que la conduite n'est jamais écrite : j'écris les règles du calcul, et la conduite en découle.

## 9.1 Ce que la V2 a changé dans cette chaîne

Une remarque de version, avant d'entrer dans le détail. Depuis l'extraction du monde, SYNE ne calcule plus de géométrie : il reçoit des observations par contrat, les intègre à ses croyances et émet des commandes. Le chapitre 8 a montré ce que PRISM possède ; ce chapitre montre ce que SYNE en fait.

Trois conséquences, que je tiens à nommer.

La première est que la perception n'est plus un calcul local sur une carte, mais un flux reçu. La confiance dans une observation dépend donc de ce que le flux déclare : une position datée, un objet identifié, une distance. Une observation absente n'est pas une observation neutre, et le chapitre 22 revient sur ce point.

La deuxième est que l'action n'est plus une écriture dans le monde, mais une commande. Une commande peut être refusée, et un refus est une information : cible introuvable, objet non adjacent, charge invalide. Le chapitre 12 décrit la boucle complète.

La troisième est que la trace de décision devient plus précieuse encore qu'en V1. Puisque la décision se joue sur des observations reçues, la seule façon d'expliquer un comportement est de pouvoir lire ce qui a été perçu, ce qui a été cru, et ce qui a été pesé.

## 9.2 Les huit traits

Chaque entité reçoit huit traits, tirés individuellement autour d'une valeur neutre : bravoure, curiosité, sociabilité, avidité, pessimisme, agressivité, force, vitesse (annexe I). Les traits modulent la décision, ils ne la dictent pas.

Il n'y a pas de classes rigides. Les types sont définis par des paramétrages, avec des plages de traits, des taux de besoins et des capacités, mais les entités d'un même paramétrage restent singulières, parce que leurs traits sont tirés individuellement.

Cette singularité porte plus loin qu'elle n'en a l'air. Deux agents placés dans une situation identique, mêmes besoins, mêmes croyances, même environnement, peuvent faire des choix différents, parce que leur personnalité module l'utilité. La diversité comportementale n'est donc pas un phénomène émergent à expliquer : elle est inscrite à l'initialisation. En revanche, ses effets de groupe, eux, ne sont pas inscrits, et c'est là que la question directrice reprend ses droits.

## 9.3 Les six besoins, et le piège de l'exutoire manquant

Six besoins montent à leurs rythmes : faim, soif, fatigue, sécurité, social, curiosité (annexe I). Chacun a un mécanisme de satisfaction, et la manière dont il se satisfait n'est pas la même pour tous.

| Besoin | Action générée | Quand le besoin baisse |
| :-- | :-- | :-- |
| Faim | chercher de la nourriture, puis manger | au contact de la source |
| Soif | chercher de l'eau, puis boire | au contact de la source |
| Fatigue | se reposer | pendant le repos |
| Sécurité | fuir | à l'arrivée à une cible crue |
| Social | socialiser | à l'arrivée à une cible crue |
| Curiosité | explorer | à l'arrivée à une cible crue |

L'asymétrie entre les deux familles est structurante. La faim et la soif se comblent au contact de la ressource, ce qui oblige l'agent à y être. La sécurité, le social et la curiosité ne se comblent qu'à l'arrivée à une cible crue : un déplacement inachevé ne satisfait rien. Cette différence crée une tension durable entre le manque et sa satisfaction différée, et c'est elle qui pousse les entités à sortir, à fuir et à se retrouver.

L'histoire de la calibration du besoin social mérite d'être racontée, parce qu'elle illustre une erreur de méthode que je veux éviter dans tout le texte. Ce besoin n'avait d'abord aucun exutoire : rien ne le faisait redescendre. À son rythme initial, il franchissait son seuil et déclenchait la socialisation en permanence, jusqu'à occuper la quasi-totalité des décisions en fin de monde. Le déplacement payé sans gain compensé tuait lentement la population. Le premier réglage a ralenti la dérive, ce qui ne traitait que le symptôme : le besoin ne pouvait de toute façon jamais être comblé. Le second réglage a traité la cause, en apaisant le besoin à l'arrivée. Dès lors, la dérive ralentie n'était plus nécessaire à la survie, et le rythme a pu reprendre une valeur de cycle.

La leçon vaut au-delà de ce besoin. Quand un besoin tyrannique tue le monde, la première question n'est pas « comment le ralentir ? » mais « lui manque-t-il un exutoire ? ». Ralentir un besoin sans issue déplace le problème ; lui donner une issue le résout.

## 9.4 La perception partielle

Charlie voit peu, et c'est voulu. En V2, l'hôte publie une perception proche et une découverte plus large : un rayon proche de seize blocs, une portée moyenne exprimée en chunks, et un plafond d'entrées observées par agent (annexe I). Ces valeurs sont des hypothèses de départ, calibrées plus tard, et le document qui les porte le dit.

Trois règles complètent le dispositif, et elles viennent du côté cognitif. La confiance décroît avec la distance, avec un plancher : une information lointaine reste utilisable, mais moins fiable. La perception est étagée : chaque entité n'observe pas à chaque tick, ce qui diversifie les instants d'observation sans changer le monde. Enfin, un obstacle masque une cible : ce qui est derrière un mur n'est pas vu, même à portée.

Deux entités au même endroit voient donc deux mondes : la distance diffère, l'angle diffère, le masquage diffère, le tour d'observation diffère. C'est le premier moteur de diversité, et il est structurel, pas accidentel.

La confiance perceptuelle se lit comme une courbe, pas comme une constante. Au contact, elle vaut presque un ; à mi-portée, elle a baissé ; à la limite, elle touche son plancher et ne descend pas plus bas. Le plancher est important : une perception lointaine totalement inutile découragerait l'exploration. Ces entités ne sont pas myopes au point de ne rien voir ; elles voient flou, ce qui est exactement le genre d'imprécision qui produit des erreurs fécondes.

## 9.5 La mémoire qui s'efface

Ce que Charlie perçoit s'efface selon une exponentielle : chaque souvenir a une saillance qui décroît avec son âge, et le taux de décroissance dépend de sa catégorie. Une observation s'oublie vite, un événement moins vite, une interaction beaucoup plus lentement. Un souvenir est oublié quand sa saillance passe sous un seuil, et la mémoire a une capacité bornée : au-delà, le souvenir le moins saillant est évincé.

La mémoire n'est donc pas le monde tel qu'il est, mais tel qu'il a été perçu. Deux traits de ce mécanisme méritent attention.

Le premier est que l'oubli est très inégal. Ce qui a été vu une fois s'efface plus vite que ce qui a été vécu avec quelqu'un. Cette hiérarchie donne un poids démesuré aux relations dans la mémoire d'une entité : un mauvais souvenir d'un voisin pèsera plus longuement qu'une observation du paysage. Le mécanisme favorise donc les relations stables, puisque les gens restent en mémoire, et cela sans qu'aucune règle sociale ne soit écrite.

Le second est que la capacité bornée n'est pas un détail d'implémentation. Une mémoire finie oblige à choisir ce qui est gardé, et ce choix se fait par la saillance, donc par l'usage. Une entité qui explore beaucoup oublie plus vite ses premières découvertes qu'une entité sédentaire.

## 9.6 Les croyances révisables

Une croyance est un triplet, un sujet, un prédicat, une valeur, assorti d'une confiance, d'une source et d'une péremption. Elle est tenue pour vraie dès que sa confiance dépasse un seuil. Elle est révisée en continu, selon des règles bornées : un signal contraire pénalise les croyances concurrentes puis crée la nouvelle, un signal aligné renforce les croyances existantes, toute variation est bornée par pas, toute croyance s'érode lentement, et toute croyance expire au bout d'un délai fixé par la configuration, sa confiance étant alors plafonnée sous le seuil de vérité.

L'expiration est peut-être la règle la plus importante de cette section. Un fait appris cesse d'être fiable après un certain temps, et il doit être rafraîchi par une observation ou par un message. Sans expiration, un agent qui aurait appris une fois où se trouve l'eau s'y rendrait éternellement, et le monde deviendrait statique. Avec l'expiration, le savoir se périme, et le renouveler devient une activité.

C'est aussi ce qui donne de la valeur à la parole. Recevoir un message frais vaut mieux qu'utiliser une croyance périmée, et c'est pourquoi la communication existe dans ce système sans qu'aucune règle ne prescrive de parler. Le chapitre 11 décrit ce que la parole transporte, et ce qu'elle dégrade.

## 9.7 Les objectifs et leur filtre

Des manques naissent des objectifs, priorisés par trois facteurs multipliés : l'intensité du besoin, la probabilité de succès estimée, et l'urgence, qui monte avec le temps.

```text
priorité = besoin × probabilité de succès × urgence
```

Les objectifs sont ensuite filtrés par faisabilité : capacité suffisante, cible crue accessible, absence d'échec récent en mémoire. Ce filtre produit un comportement que le chapitre 11 retrouvera : une entité mal informée cesse de poursuivre ce qu'elle croit impossible, et se détourne vers autre chose. Ce n'est pas de la résignation, c'est de l'économie : poursuivre une cible crue hors d'atteinte coûte sans rien rendre.

La formule de priorité combine trois rôles distincts. Le besoin mesure l'intensité du manque. La probabilité est une estimation tirée des croyances et de l'historique. L'urgence monte avec le temps, ce qui garantit qu'un objectif qui traîne finit par regagner du poids. Le produit signifie qu'un besoin intense mais jugé irréalisable ne domine pas, et qu'une occasion facile mais peu importante ne prend pas le dessus.

## 9.8 La décision par utilité

Voici le cœur du chapitre, et la réponse la plus directe à la question.

```text
utilité = (bénéfice − coût − risque) × confiance × personnalité + urgence
```

Chaque terme a un sens précis. Le **bénéfice** est la satisfaction potentielle d'un besoin par l'action, avec un bonus quand l'action sert l'objectif courant. Le **coût** est la dépense de l'action, énergie comprise. Le **risque** est le danger estimé. La **confiance** est la fiabilité de l'information employée, moyenne des croyances liées, modulée par l'historique de succès. La **personnalité** modifie le score par les traits : bravoure pour le risque, curiosité pour l'exploration, sociabilité pour le social, avidité pour la collecte. L'**urgence** est une fonction du niveau de besoin, qui reste plate quand le besoin est faible, se redresse autour du seuil, puis sature, avec une majoration quand l'objectif vieillit ou qu'un seuil critique est franchi.

La sélection retient l'utilité maximale. Deux garde-fous bornent le comportement. Une **hystérésis** empêche le vacillement : une nouvelle action n'est adoptée que si elle dépasse l'action courante d'un petit écart, sans quoi une entité dont deux scores sont proches changerait d'avis à chaque tick. Une **interruption centralisée** autorise une entité engagée à tout abandonner si un besoin critique survient : elle traite l'urgence vitale, là où l'hystérésis lisse les petites différences.

La forme de l'urgence a une conséquence intuitive. Une entité peu affamée ne se précipite pas vers la nourriture ; à mesure que la faim approche du seuil, l'urgence grimpe brutalement, puis plafonne. Cette saturation évite qu'une faim extrême écrase toute autre considération, tout en garantissant que l'entité finit par se nourrir. Et surtout, aucune de ces étapes ne tire au sort : la décision est calculable, donc rejouable, donc contestable.

## 9.9 Le calcul de Charlie

Reprenons Charlie. Sa faim est haute, son énergie basse, une source est accessible, et un voisin parle à portée.

Pour manger, le bénéfice est fort, parce que la satisfaction est plafonnée par le niveau de faim lui-même ; le coût est faible, mais il inclut le déplacement ; le risque est presque nul dans un monde sans prédateur ; la confiance est bonne, parce que la source est proche ; l'urgence est haute, parce que la faim a franchi son seuil.

Pour socialiser, le bénéfice est plafonné bas, parce que le besoin social est faible ; le coût est celui d'un déplacement ; la confiance dépend de ce que Charlie croit du voisin ; l'urgence est basse.

Manger l'emporte, et le calcul n'a désigné personne. Le score exact de ce run appartient à la version qui l'a produit ; je ne le recopie pas ici, parce qu'il bouge avec la calibration et qu'un chiffre recopié sans sa source serait faux dès le lot suivant. Ce qui ne bouge pas, c'est la structure : deux scores, un maximum, et une trace.

Ce que ce calcul démontre n'est pas que Charlie est libre. Sa trajectoire est **singulière**, personne ne l'a écrite ; elle est **tracée**, je remonte du score au besoin ; elle est **rejouable**, aucun tirage n'intervient. C'est exactement ce que la question exige : des comportements non programmés, mais analysables.

Ce qu'il ne démontre pas, il faut le dire aussi. Il ne prouve pas que Charlie préfère manger, au sens d'une préférence subjective. Il ne prouve pas non plus que manger était la bonne décision : avec des croyances fausses, le même calcul produirait un mauvais choix, et c'est précisément ce qui rend le système intéressant. Charlie décide, mais il ne choisit pas au sens moral.

Charlie agit, et le monde répond. Sa commande peut aboutir, et sa faim redescend ; elle peut être refusée, si un voisin a pris la source avant lui, et le refus devient une observation qui contredit sa croyance. Au tick suivant, il ne perçoit pas seulement un monde modifié : il perçoit un monde qui a démenti ce qu'il croyait. Rien dans cette correction n'est écrit pour lui ; elle vient de la même boucle, et elle suffit à faire d'une erreur une information. Je le retrouve au chapitre 11, quand ce qu'il perçoit et ce qu'il dit à ses voisins décidera s'il appartient à un groupe.

## 9.10 La trace, et pourquoi elle fait partie du contrat

Chaque décision produit une trace : les besoins, les croyances considérées, les scores par action, l'action choisie, et deux indicateurs disant si le tick a délibéré ou interrompu. Cette trace n'est pas un journal de débogage ajouté après coup ; elle fait partie du contrat d'observabilité.

Une entité qui produirait les mêmes décisions sans en garder la trace serait tout aussi déterministe, et inutilisable pour la science : je ne pourrais pas discuter ses décisions. C'est pourquoi le chapitre 5 a placé la traçabilité au même rang que la reproductibilité. Une décision rejouable qu'il est impossible d'expliquer est une curiosité ; une décision rejouable et expliquée est un fait.

Charlie a traversé ce chapitre du besoin à la commande, et il n'a jamais été conduit. Il a perçu peu, il a oublié vite, il a cru de travers, il a payé ses déplacements, et il a choisi. La chaîne qui produit ce choix est la même pour toutes les entités, et c'est ce qui rend le résultat comparable : deux entités placées au même endroit ne produisent pas la même trajectoire, mais leurs trajectoires s'expliquent par les mêmes termes.

La réserve est celle que le calcul impose, et elle est double. Une décision singulière n'est pas une décision libre ; une décision tracée n'est pas une décision juste. Avec des croyances fausses, le même calcul produit un mauvais choix, et c'est précisément ce que les chapitres suivants doivent pouvoir observer au lieu de le corriger.
