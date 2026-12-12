# Avant-propos

> **Édition arrêtée au 12 décembre 2026.** Ce texte décrit le projet à cette date et n'en bouge plus. La documentation du dépôt fait foi pour l'état courant. Les corrections utiles sont consignées, et s'appliquent en une passe à l'édition suivante.

Quatre noms traversent le livre, et je les donne une fois. **LIVEX** (*Living Intelligent Virtual Ecosystem eXperience*) est le nom du projet : **SYNE** (*Systems & Emergent Network Engine*) porte la cognition : **PRISM** (*Perceptual Rendering & Interactive Simulation Module*) porte le monde physique et son rendu : **ECHOS** (*Emergent Cognition & Holistic Observation System*) observe et archive : le Launcher orchestre les sessions.

## 1. Pourquoi j'écris ce livre

Une question m'a occupé plus longtemps que je ne l'avais prévu : un monde régi par des lois peut-il produire des comportements que personne n'a écrits ? La réponse ne se trouve pas dans une discussion. Elle se trouve dans un objet construit, instrumenté, rejouable, et dans ce que cet objet donne à voir.

J'ai donc construit l'objet. Il a fallu choisir ce qui décide, ce qui simule, ce qui mesure et ce qui montre, puis refuser de mélanger ces quatre rôles. Il a fallu accepter que la mesure soit plus difficile que la fabrication, et que l'inverse soit la faute la plus courante dans ce genre de projet.

J'écris ces pages pour trois raisons. La première est que le travail devient plus honnête quand il est écrit : une affirmation publiée avec sa date et sa source résiste mal à l'approximation. La deuxième est que la documentation du dépôt décrit des mécanismes, pas un parcours ; elle dit comment lancer une suite, pas pourquoi un choix a été fait contre un autre. La troisième est que je veux que le travail puisse être contesté par quelqu'un qui n'était pas là.

Ce texte n'est ni une plaidoirie, ni une publicité, ni un rapport technique. C'est le récit méthodique d'un objet en construction, écrit par celui qui le construit, avec ce que cela suppose de doutes et de décisions assumées.

## 2. Comment lire

Chaque chapitre suit la même charpente. Il ouvre sur la question qu'il traite. Il explique le mécanisme en langage ordinaire, avec des situations suivies. Il descend ensuite dans le détail : structures, formules, valeurs par défaut tirées du code, contrats. Il remonte enfin vers ce que le mécanisme démontre et ce qu'il ne démontre pas. Il se termine par deux paragraphes courts : ce qu'il apporte à la question directrice, et ce qu'il ne permet pas encore de conclure.

Cette charpente permet de lire à deux vitesses. Un lecteur qui s'arrête à la première moitié d'un chapitre comprend l'essentiel. Un lecteur qui continue trouve de quoi vérifier. Les tableaux, les formules et les schémas ne sont jamais nécessaires au fil principal.

Trois lecteurs peuvent ouvrir ce texte. Le lecteur curieux y trouve une entrée sans prérequis techniques. Le développeur y trouve les structures réelles, les contrats et les valeurs par défaut. Le lecteur scientifique y trouve la séparation constante entre observation, interprétation et hypothèse. Ces trois niveaux ne sont pas découpés en sections étiquetées : ils se succèdent dans le même texte, en montant en précision.

```mermaid
flowchart TB
    Q["Question directrice"] --> I["Partie I. La question et ses fondements"]
    I --> II["Partie II. Le monde et la décision"]
    II --> III["Partie III. Simuler, observer, archiver"]
    III --> IV["Partie IV. Preuves, pratiques et limites"]
    IV --> F["Bibliographie et annexes"]
```

*Légende : les quatre parties et leur enchaînement, du problème posé à son instruction. Ce que ce schéma ne montre pas : ni les dépendances entre chapitres, ni les travaux ouverts, qui figurent dans les renvois de chaque chapitre.*

Les renvois internes se font par numéro de chapitre ou d'annexe, jamais par « plus haut » ou « plus loin », pour qu'un chapitre ouvert au milieu reste lisible.

## 3. Comment ce texte a été écrit

La matière vient du dépôt du projet : le code, les contrats versionnés, les suites de tests, les rapports datés et la documentation de chaque composant. Rien n'est écrit de mémoire. Quand une valeur entre dans une phrase, sa source est nommée à côté d'elle, avec sa date de lecture. La règle est simple et coûteuse : un chiffre sans source ne s'écrit pas.

Je lis à trois endroits différents, et je ne les mélange pas. Le code dit ce que le système fait, à la version décrite. La documentation du composant dit ce qui est garanti, et sous quelle version de contrat. Les rapports de revue disent ce qui a été mesuré, un jour donné, sur une machine donnée. Ces trois couches se contredisent parfois. La divergence est alors signalée dans le texte, pas arbitrée en silence.

Ce travail de recoupement a un effet secondaire utile. Il oblige à écrire des phrases désagréables, celles qu'un texte écrit pour séduire éviterait : cette capacité est livrée mais désactivée par défaut, cette valeur a changé lors d'une calibration, cette métrique a été renommée parce que son ancien nom mentait. Ces aveux ne sont pas une coquetterie. Ils sont ce qui permet de croire le reste.

Ce que j'écris ici n'est pas vérifié par une relecture extérieure à cette date. Les valeurs de configuration, les contrats et les compteurs portent la date de leur relevé. Là où une vérification manquait, la phrase est restée sans chiffre, et le registre en garde la trace. Un lecteur qui trouve une affirmation sans preuve rend un service en le signalant au registre : c'est la voie prévue, et elle est plus utile qu'une correction silencieuse.

## 4. Le contrat de lecture

La règle de base tient en une phrase : quand un document et le code se contredisent, le code prime, et la divergence se dit dans la phrase qui porte le fait.

Quatre formes d'énoncé en découlent, reconnaissables à leur contexte.

- Un **chiffre** cité est une valeur par défaut du code à la version indiquée, ou une mesure d'une campagne datée. Le contexte donne la source et la date.
- Un **mécanisme** décrit est donné sous sa forme exacte, formule ou règle, jamais sous forme de paraphrase flatteuse.
- Une **interprétation** est marquée comme telle. Elle n'engage que moi, jamais le moteur.
- Une **limite** indique ce qui manque, à quelle version, et pourquoi cela manque.

Cinq statuts qualifient chaque capacité : disponible, expérimental, en développement, envisagé, hors périmètre. Ils sont définis une fois, dans les conventions de lecture, et employés sans variation. Ces mots ne sont pas une échelle de qualité. Une capacité expérimentale n'est pas « moins bonne » qu'une capacité disponible : elle est dans un état où l'affirmation n'est pas encore possible. Une capacité hors périmètre n'est pas un défaut : c'est un choix.

Deux conséquences pratiques. Aucun compteur de tests n'apparaît dans le corps du texte : un total recopié est faux le lendemain d'un lot, et le dépôt tient la liste des compteurs dans une page unique, avec la commande et la date de chaque relevé. Et aucune version de composant n'est écrite deux fois de deux façons : chaque numéro a une seule autorité, citée à côté de lui.

## 5. Ce que je ne promets pas

Je ne promets aucun résultat. Ce que l'édition permet de constater figure à la partie IV, daté, avec ses réserves, et je ne l'anticipe pas ici.

Je ne promets pas de calendrier. Une capacité absente se dit absente, avec sa raison, jamais avec une date de retour. Une capacité livrée mais désactivée se dit désactivée. Un travail engagé n'est pas une livraison.

Je ne promets pas de preuve d'intelligence, ni de société humaine miniature, ni de moteur physique réaliste. Ce que je décris est une plateforme expérimentale qui sépare décider, simuler, mesurer et montrer, afin que les mécanismes restent observables et les observations attribuables.

Je ne promets pas non plus que le texte soit complet. Des chapitres portent une date de dernier relevé, et certaines de leurs valeurs sont plus anciennes que d'autres. Quand c'est le cas, le chapitre le dit à l'endroit où cela compte, plutôt que de lisser l'ensemble.

Ce que je garantis, c'est la règle de vérification : chaque fait important est accompagné de quoi le retrouver, et chaque désaccord entre deux sources est signalé au lieu d'être arbitré en silence.

## 6. L'état décrit au 12 décembre 2026

Voici ce que l'édition décrit, avec la source de chaque numéro.

- **LIVEX 1.0.0** est la version publiée, fondée sur SYNE 0.17.0, ECHOS 0.1.0, Launcher 0.1.0 et PRISM V1 sous Unreal (annexe I, relevé du 15 novembre 2026).
- **SYNE 0.19.0** porte la cognition, avec le contrat d'observabilité 0.9.0 (annexe I, sources lues le 12 décembre 2026).
- **PRISM V2** est l'hôte du monde physique, en `2.0.0-preview.1` (annexe I, source lue le 12 décembre 2026). Il est distinct de PRISM V1, qui reste documenté comme fait historique.
- Le **protocole PRISM sur le fil** est en 1.2.0, et le **contrat de couplage SYNE↔PRISM**, distinct, est en `1.0.0` (annexe A, 12 décembre 2026). La 1.2.0 ajoute un élément d'état de soi, `lastToolUse`, sans retirer ni renommer un champ ; un client 1.0.0 reste accepté.
- **ECHOS 0.1.0** observe et archive les flux, y compris les enveloppes de lecture de PRISM V2 (annexe I, source lue le 12 décembre 2026).
- **`syne-mock`** n'existe plus : l'outil a été retiré le 12 décembre 2026 (annexe I). Il n'apparaît dans ce texte que comme un fait daté de la période V1.
- La **recette d'installation sur machine propre** reste ouverte à cette date (annexe I). Aucun chapitre ne la présente comme franchie.

Deux périodes cohabitent donc dans ce texte, et il faut le dire d'emblée. La V1 est une histoire : un monde sous Unreal, des contrats de transport, un rendu qui représentait les décisions d'un moteur séparé. La V2 est le présent : le monde physique appartient au moteur, la cognition le reçoit par contrat, et le rendu devient un client qui n'écrit rien. Cette bascule explique la plupart des différences entre l'édition précédente et celle-ci.

Le corpus des annexes suit la même logique de tri. Neuf annexes restent dans le texte, parce qu'elles servent la lecture : les contrats commentés, le dictionnaire des métriques, le glossaire, les décisions d'architecture retenues, la chronologie, les questions de recherche, les protocoles d'exécution, le vocabulaire abandonné et la provenance des sources. Les paramètres de configuration, les schémas détaillés et les essais de charge restent dans le dépôt : ils changent avec une version, pas avec une édition. L'annexe de provenance donne, pour chaque chapitre, le document consulté, son adresse et sa date.

## 7. Ce que je demande au lecteur

Je ne demande pas de me croire. Je demande de me suivre avec un crayon : noter une valeur, la retrouver dans le code, contester une interprétation, signaler une phrase qui va plus loin que sa preuve.

Si, en refermant ce texte, vous savez reformuler le projet, retrouver ses preuves et nommer un problème précis, la lecture a atteint son but.
