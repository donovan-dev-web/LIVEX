# Conventions de lecture

Ce texte décrit un système en activité. Pour qu'il reste vérifiable, quelques conventions sont fixes d'un bout à l'autre. Elles portent sur les statuts, le vocabulaire, la typographie, la présentation des formules et des schémas, et la charpente d'un chapitre.

## 1. Les cinq statuts d'une capacité

Une même phrase peut dire la vérité ou mentir, selon qu'elle décrit une fonction livrée ou une intention. Chaque capacité mentionnée relève donc de l'un de ces cinq statuts, employés de manière stable.

- **Disponible** : la capacité est livrée et vérifiée dans la version annoncée. Un test, un contrat ou une campagne rejouable l'atteste.
- **Expérimental** : la capacité est utilisable, avec des limites connues et documentées. Elle peut changer.
- **En développement** : le travail est engagé, mais rien n'est garanti pour une version donnée.
- **Envisagé** : piste considérée, sans engagement de livraison.
- **Hors périmètre** : la capacité est volontairement non prise en charge dans l'état décrit. Elle est exclue, pas oubliée.

Lorsqu'un chapitre décrit un mécanisme, il donne son statut, sa version et, quand c'est utile, la preuve qui l'accompagne. Une capture d'écran, un schéma ou un chiffre n'établissent jamais à eux seuls qu'une fonction est disponible. Seuls le code exécuté, le contrat tenu et la preuve rejouable font foi.

Ces statuts ne sont pas une échelle de qualité. Une capacité expérimentale n'est pas « moins bonne » qu'une capacité disponible : elle est dans un état où l'affirmation n'est pas encore possible. Ces mots sont des informations, pas des jugements.

## 2. Le vocabulaire

Quelques distinctions reviennent sans cesse, et sont employées avec un sens précis.

- **Agent simulé** : un être simulé autonome, doté d'un état, de besoins, d'une perception, d'une mémoire, de croyances, de capacités et d'actions. Ce n'est ni un personnage scénarisé, ni un modèle d'apprentissage.
- **Autonomie fonctionnelle** : la capacité de choisir son action sans commande externe directe, à partir de son état interne et de son modèle. Elle ne suppose ni conscience, ni volonté, ni libre arbitre au sens philosophique.
- **Émergence faible** : l'apparition, au niveau du système, de propriétés qui ne sont pas spécifiées comme objectifs par les règles locales, mais qui restent analysables et retraçables à ces règles.
- **Observabilité partielle** : le fait, pour un agent, de ne percevoir et de ne connaître qu'une partie de l'état du monde.
- **Déterminisme** : la propriété, pour un run donné (même graine, même configuration, même version), de produire exactement la même trajectoire.
- **Tick** : l'unité de temps discrète de la simulation. Sa durée simulée dépend du calendrier employé, et le chapitre 12 distingue les deux calendriers du projet.
- **Run** : une exécution complète et reproductible, définie par une graine, une configuration, une version de moteur et un état initial.

Deux mots sont réservés, et cette réserve vaut pour tout le texte. **Société** ne désigne jamais un résultat du moteur, seulement une interprétation humaine de faits mesurables : des groupes, des confiances, des messages. **Culture** ne sert qu'à marquer une frontière : la transmission culturelle n'est pas encore cognitive dans l'état décrit. Employer ces mots autrement ferait croire que le moteur produit ce qu'il permet seulement de lire.

Le glossaire (annexe C) reprend ces définitions et les complète. Les acronymes sont explicités à leur première occurrence dans chaque chapitre, pour qu'un chapitre ouvert au milieu reste lisible.

## 3. Typographie et mise en page

Quelques règles rendent le texte homogène et imprimable.

- Le tiret cadratin et le tiret demi-cadratin ne servent pas de ponctuation. Les incises emploient la virgule, la parenthèse ou les deux-points. Le trait d'union reste réservé à la formation des mots (« c'est-à-dire », « peut-être »).
- Les acronymes désignent les composants. **LIVEX** est le nom du projet, développé en *Living Intelligent Virtual Ecosystem eXperience* ; **SYNE** (*Systems & Emergent Network Engine*), **ECHOS** (*Emergent Cognition & Holistic Observation System*), **PRISM** (*Perceptual Rendering & Interactive Simulation Module*, V2), **PRISM-LDK** (*LIVEX Development Kit*, plugin Unreal historique de PRISM V1).
- Une valeur numérique vient d'un fichier de configuration, d'un contrat ou du code, et sa source est citée. Une valeur sans source ne s'écrit pas.
- Une empreinte s'écrit en hexadécimal sur seize caractères, sans préfixe : `855fdc2e1387e8d3` (annexe I).
- Un schéma porte un titre, une légende et, quand c'est utile, une version. Aucun schéma n'est décoratif.

La règle sur les tirets mérite une explication, car elle est inhabituelle. Beaucoup de textes français emploient le tiret cadratin pour les incises. Je l'évite pour trois raisons : le texte doit s'imprimer sans surprise selon les moteurs de composition, la ponctuation choisie se lit à voix haute, et la ponctuation forte reste réservée aux incises qui comptent. Le lecteur n'y perd rien : la virgule, la parenthèse et le deux-points couvrent les cas nécessaires.

## 4. Présentation des formules

Une formule apparaît de deux manières. En ligne, quand elle est courte et qu'elle s'insère dans une phrase. En bloc, quand elle structure un raisonnement. Un bloc est toujours accompagné, juste avant ou juste après, de la signification de chaque symbole et de l'unité employée.

Une formule n'est jamais un ornement. Chacune décrit un mécanisme réel, avec des valeurs par défaut citées et leur source. Quand une constante est signalée comme héritée et non calibrée, le texte le dit, pour qu'aucune valeur provisoire ne soit prise pour une référence.

## 5. Présentation des schémas

Un schéma est un diagramme reproductible depuis le texte source. Sa légende indique ce qu'il montre et, quand c'est utile, ce qu'il ne montre pas. Un schéma d'architecture ne prouve pas qu'une fonction est livrée : il montre un flux ou une structure. La règle générale s'applique, seule une preuve rejouable établit la disponibilité d'une capacité.

## 6. La charpente d'un chapitre

Chaque chapitre suit le même ordre.

1. La question qu'il traite, en langage ordinaire.
2. L'explication accessible, avec des situations suivies.
3. Le détail technique : structures, algorithmes, contrats, valeurs et leurs sources.
4. L'approfondissement : précision, limites, références.
5. Ce qu'il apporte à la question directrice.
6. Ce qu'il ne permet pas encore de conclure, et le passage au chapitre suivant.

Les deux derniers paragraphes sont symétriques, et les deux sont nécessaires. Un chapitre qui ne dirait que son apport serait une plaidoirie. Un chapitre qui ne dirait que sa limite serait un aveu stérile. Le texte tient les deux ensemble.

## 7. Ce que ce texte ne fait pas

Il ne remplace pas la documentation opératoire du projet, qui décrit l'installation, la construction et les tests. Il ne proclame ni supériorité, ni validation scientifique. Il ne présente aucune fonction hypothétique comme acquise. En cas de doute entre une description et le code, le code prime, et la divergence est signalée dans la phrase qui porte le fait.

Une dernière règle, pour les lecteurs pressés. Les tableaux, les formules et les schémas ne sont jamais indispensables à la compréhension du fil principal. Un lecteur qui les saute comprend l'essentiel. Un lecteur qui les lit trouve la précision. C'est un choix d'écriture : le texte doit se lire à deux vitesses, sans que la rapidité trahisse le propos.
