# Chapitre 5. La méthode : ne croire que ce qui se rejoue

Une phrase gouverne ce projet jusque dans ses tests : en cas de doute entre un document et le code, le code prime. Non par mépris de l'écrit, ce chapitre en est la preuve, mais parce que la question directrice exige des faits rejouables, pas des descriptions flatteuses.

Ce chapitre décrit la méthode en sept volets : le primat du code, le déterminisme comme engagement, ce qu'un test prouve, la lecture d'une mesure, les campagnes rejouables, le versionnage indépendant, et l'intégration continue qui exécute le reste à chaque changement.

La méthode n'est pas un supplément de rigueur ajouté après coup. Elle est la condition de tout le reste. Sans elle, le projet serait une collection d'impressions : « il me semble que des groupes apparaissent », « cette calibration a l'air meilleure ». Avec elle, chaque affirmation devient une proposition qu'un lecteur peut vérifier, contester et corriger. C'est cette bascule, de l'impression à la proposition vérifiable, que je décris ici.

```mermaid
flowchart TB
    C["Le code réel"] --> D["Le déterminisme : même graine, même trajectoire"]
    D --> T["Les tests : un comportement couvert, une preuve nommée"]
    T --> M["La lecture d'une mesure : périmètre, dispersion, provenance"]
    M --> K["Les campagnes : des propriétés d'ensemble rejouables"]
    K --> V["Le versionnage : chaque composant évolue seul"]
    V --> I["L'intégration continue : chaque changement reprouvé"]
    I --> F["Le filtre : seules les décisions en vigueur"]
    F --> R["Un fait rejouable, opposable"]
```

*Légende : l'enchaînement de la méthode, du code à un fait opposable. Ce que ce schéma ne montre pas : le temps que chaque étape coûte, ni les reprises, qui sont la partie la plus fréquente du travail.*

**Pourquoi ce chapitre compte pour la question directrice.** Une réponse à une question de recherche n'a de valeur que si elle peut être vérifiée. La méthode n'est donc pas un ornement : elle rend la question décidable. Si le code ne prime pas, je décris un système qui n'existe pas. Si le déterminisme n'est pas tenu, je ne distingue plus une conséquence d'une règle d'un accident d'exécution. Si la mesure est lue sans son périmètre, je conclus sur le mauvais objet. Chacun de ces défauts suffirait à rendre une observation inutilisable.

## 5.1 Le code prime

Documenter un logiciel qui évolue expose à un piège constant : décrire une intention ancienne comme si c'était l'état présent. Pour l'éviter, je pars du code. Je lis les options réellement analysées, les valeurs réellement employées, les contrats réellement émis. D'un document plus ancien, je ne garde que ce qui reste vrai et vérifiable.

Cette discipline a un coût : elle ralentit la rédaction et oblige à recouper. Elle a un bénéfice : elle rend chaque affirmation défendable. C'est le prix de la crédibilité, et c'est aussi ce qui distingue ce texte d'une brochure.

Le primat du code produit une conséquence parfois inconfortable : il oblige à écrire des phrases déplaisantes. « Cette capacité est livrée mais désactivée par défaut. » « Cette valeur a changé lors d'une calibration, et la trajectoire de référence aussi. » « Cette métrique a été renommée parce que son ancien nom mentait. » Un texte écrit pour séduire éviterait ces phrases. Un texte écrit pour être cru les cherche.

Un mot sur les documents secondaires. Les décisions d'architecture, les notes de conception et les rapports de revue existent, mais ils n'ont pas autorité sur l'état courant. Ils servent de contexte et de trace, jamais de preuve. Quand un document et le code divergent, le code tranche, et la divergence est signalée. Cette hiérarchie simple évite le travers le plus courant de la documentation logicielle : la description d'un système idéal qui n'existe plus.

Le corollaire est une règle d'écriture que j'applique sans exception dans ce texte. Une valeur entre dans une phrase avec sa source et sa date. Si la source manque, la phrase reste sans valeur. Un nombre sans provenance n'est pas une mesure, c'est un fragment de relevé, et deux personnes peuvent citer le même fragment en parlant de deux choses différentes.

## 5.2 Le déterminisme comme engagement

Le déterminisme est, avant d'être une propriété technique, un engagement de méthode. Même graine, mêmes réglages, même version de moteur : même trajectoire. Sans cette garantie, il devient impossible de distinguer une conséquence d'une règle d'un effet de l'aléatoire ou de l'ordre d'exécution.

Le dispositif repose sur quatre piliers. Un générateur pseudo-aléatoire unique et sérialisable : xoshiro256\*\*, initialisé par splitmix64, dont l'état complet tient en quatre fois soixante-quatre bits (annexe I). Un ordre causal strict dans la boucle, décrit au chapitre 11. Aucun aléa caché dans les serveurs de transport. Une persistance qui restaure l'état en place au lieu de rejouer la simulation.

La même page de référence fixe une interdiction qui explique beaucoup de choix : `System.Random` n'est pas employé, parce que son comportement n'est pas stable entre versions de .NET et que son état n'est pas directement sérialisable. Ce détail paraît mineur. Il ne l'est pas : un générateur dont l'état ne peut pas être sauvegardé interdit la reprise exacte, et un générateur dont le comportement change avec la plateforme interdit la comparaison entre deux machines.

Le contrôle se fait par empreintes. Une empreinte est un entier de soixante-quatre bits, écrit en hexadécimal sur seize caractères, sans préfixe, par exemple `855fdc2e1387e8d3` (annexe I). Deux empreintes identiques disent que deux runs sont identiques au niveau choisi, et rien de plus. C'est une distinction que je tiens à garder visible, parce qu'elle est facile à surestimer : une empreinte de trajectoire ne prouve pas que la trajectoire est intéressante, seulement qu'elle s'est répétée à l'identique.

Quand la trajectoire a été modifiée volontairement, par exemple lors des calibrations, le changement est assumé par une version et un ré-épinglage des empreintes dans le même geste. Une empreinte déplacée sans cause écrite serait un défaut ; une empreinte déplacée avec sa cause est une décision.

Pourquoi parler d'engagement plutôt que de propriété ? Parce qu'un déterminisme peut être simulé. Il suffit de verrouiller assez de choses pour que la plupart des runs se ressemblent, puis d'accepter quelques divergences rares. Un tel déterminisme de façade suffirait à une démonstration, pas à une expérience. Le projet refuse cette facilité : la promesse est tenue ou elle ne l'est pas, et quand elle est rompue, le texte le dit.

## 5.3 Ce qu'un test prouve

Un test vert confirme le comportement qu'il couvre, dans la condition qu'il décrit. C'est tout, et c'est déjà beaucoup. Il ne valide pas l'ensemble d'un contrat entre deux composants. Il ne dit rien des cas que personne n'a pensés. Il ne remplace pas une campagne sur une population et une durée.

Cette limite explique une règle d'écriture : aucun compteur de tests n'apparaît dans le corps de ce texte. Un total recopié est faux le lendemain d'un lot, et il donne l'illusion qu'un nombre de tests mesure la qualité d'un système. Le dépôt tient ces comptes dans une page unique, avec la commande qui les produit et la date du relevé ; un lecteur qui veut le chiffre du jour le lit là, à sa date. Un chiffre de ce genre est un fait de relevé, pas un argument.

Deux pratiques du projet méritent d'être racontées, parce qu'elles sont invisibles dans la documentation opératoire.

La première est l'exclusion documentée. Un test de débit est sensible à la charge de la machine et échoue sous instrumentation de couverture ; il est exclu de la mesure de couverture, mais reste exécuté en mode standard. Un test de launcher échoue pour une raison d'infrastructure sous le collecteur de couverture, et passe en exécution normale. Ces exclusions sont écrites, avec leur raison. La différence entre un test retiré en silence et un test exclu avec sa cause est exactement la différence entre une falsification et une décision d'ingénierie.

La seconde est la séparation des objets. Les tests de SYNE et ceux de l'outil de simulation des contrats V1 validaient des produits distincts : leur réussite ne démontrait pas que les deux simulations étaient équivalentes. Aucun résultat automatisé de PRISM ne peut être déduit de la réussite des autres composants. Un test prouve son objet, et l'objet d'un test n'est pas le projet.

## 5.4 Lire une mesure

Une valeur seule ne dit rien. Un nombre sans périmètre n'est pas une mesure. C'est la leçon la plus utile que m'a donnée la performance, et elle vaut pour tous les chiffres de ce texte.

Quatre périmètres coexistent dans le projet, et ils ne se comparent pas entre eux (annexe I).

| Périmètre | Ce qu'il mesure |
| :-- | :-- |
| Tick du monde (hôte) | le travail d'un tick dans PRISM : perception, recherche de chemin, écritures, macro-actions |
| Décision SYNE | la cognition côté client : décision, planification, mémoire spatiale |
| Transport | la sérialisation, l'échange et la lecture, hors de l'hôte |
| Aller-retour complet | le tick de l'hôte plus le transport côté client |

Un budget se lit sur son périmètre. Un budget de tick se compare à un tick ; un budget d'aller-retour se compare à un aller-retour. Un relevé qui compare l'un à l'autre est faux, même quand les deux valeurs sont exactes. Ce défaut est fréquent, et il ne se voit pas dans une phrase bien écrite.

Un relevé publie aussi plusieurs nombres, et chacun répond à une question différente. La médiane décrit le régime courant et masque la queue : une minorité de ticks lents peut disparaître derrière elle. Le p95 décrit les à-coups. L'erreur-type dit si la mesure est stable : une dispersion large interdit de conclure à un écart. Le seuil de variance fixe la dispersion maximale admise pour qu'un relevé serve de référence, et il est fixé par le protocole, pas après lecture des résultats.

Cette dernière règle est celle qui coûte le plus cher, et celle qui protège le plus. Choisir son seuil après avoir vu les chiffres, c'est choisir sa conclusion. Le protocole décide avant, et le relevé qui échoue au seuil est publié comme non concluant.

Enfin, un relevé reproductible archive de quoi le refaire : la construction et la configuration, la plateforme et la machine, le profil de charge et le contenu avec son empreinte, la graine, les versions des composants, et les empreintes produites (annexe I). Sans ces éléments, un relevé ne se rejoue pas, donc il ne se vérifie pas, donc il ne prouve rien.

## 5.5 Les campagnes rejouables

Au-dessus des tests unitaires, des campagnes forment des preuves d'ensemble. Une campagne vérifie une propriété sur une population et une durée : par exemple, qu'un monde peuplé ne s'éteint pas avant un nombre donné de ticks, sur une famille de graines. Une telle propriété ne se vérifie pas par un test unitaire. Il faut faire tourner des mondes entiers, plusieurs fois, et comparer.

Ces campagnes sont exécutées par des scripts. Ce sont donc des preuves reproductibles, pas des récits. Le chapitre 24 raconte les six enquêtes qui les portent, y compris celles qui échouent.

Une campagne se distingue d'un test par son objet, et cette distinction porte une limite. Une campagne de stabilisation ne dit pas que les comportements sont intéressants ; elle dit que le monde survit. « Le monde vit » et « le monde produit quelque chose de notable » sont deux affirmations différentes, et les confondre serait la faute la plus grave possible dans un projet de ce genre. Le texte les sépare partout.

## 5.6 Versionner sans mentir

Le projet versionne chaque composant indépendamment. Un numéro global n'apparaît que lors des livraisons assemblées. Cette organisation évite qu'une évolution locale force la renumérotation de tout le projet, et elle permet une chose plus précieuse : énoncer une compatibilité sans mentir.

Le cas du protocole PRISM sur le fil montre le mécanisme en action. À la date de cette édition, trois numéros coexistent, et un quatrième est une proposition (annexe I, relevé du 12 décembre 2026).

| Version du protocole | Ce qu'elle couvre | En vigueur |
| :-- | :-- | :-- |
| `1.0.0` | le gel du 4 novembre 2026 : les kinds de commande, les payloads, les événements, la compatibilité MAJOR/MINOR | non, remplacée le 12 décembre 2026 |
| `1.1.0` | la 1.0.0 plus le champ facultatif `engagement` et trois clés de `self` | non, remplacée le 12 décembre 2026 |
| `1.2.0` | la 1.1.0 plus l'élément `lastToolUse` de `self` | oui, sur le fil et dans le document |
| `2.0.0` | une rupture proposée, non activée | non |

Le contrat de couplage SYNE↔PRISM porte un numéro distinct, `1.0.0`, et il ne bouge pas avec celui du protocole : il couvre la poignée de main, le tick, les commandes et les observations (annexe A).

La règle qui produit ces numéros est simple : un champ facultatif ajouté, sans rien retirer ni renommer, donne une version MINOR ; un champ retiré ou renommé, ou une sémantique changée, donne une version MAJEURE en pré-version, avec une note de migration. L'ajout de `lastToolUse`, qui donne l'outil employé par la dernière action réussie, est donc une MINOR : le fil, le document, les schémas et les tests de compatibilité basculent dans le même changement.

Ce qui me paraît instructif n'est pas le numéro, c'est la règle de comptabilité qui l'accompagne. Deux éléments documentés le 12 décembre 2026, un événement de fin d'étape de macro et un motif d'échec, n'étaient pas des additions de version : l'hôte les émettait déjà, et la documentation les a rattrapés. Les compter comme une addition aurait été une erreur de comptabilité, pas une correction. Un projet qui gonfle ses numéros de version pour se donner de l'activité finit par ne plus savoir ce qui a changé.

Le versionnage indépendant a une vertu souvent sous-estimée : il permet de dire précisément quelle version parle à quelle autre, et sous quelle condition. Une version globale unique aurait caché ces distinctions derrière un numéro, et obligé à des affirmations vagues.

## 5.7 Le filtre des décisions

Les décisions d'architecture subissent un filtre strict. Je ne conserve que les décisions acceptées, réellement implémentées et toujours en vigueur dans l'état décrit. Les pistes abandonnées, les propositions jamais traduites en code et les documents sans effet sur l'état courant sont écartés. C'est la même discipline que le primat du code, appliquée aux documents de décision.

Ce filtre évite de présenter une intention ancienne comme une réalité présente, et il a un effet secondaire utile : il rend les décisions lisibles par leur conséquence. Une décision qui ne change rien de visible dans le système n'a pas à figurer dans le texte ; une décision qui change quelque chose se raconte par ce qu'elle change. L'annexe D garde la liste des décisions retenues, avec leur effet.

Le retrait des conteneurs, le 8 octobre 2026, illustre le filtre (annexe I). Une solution à la mode avait été essayée, puis abandonnée au profit d'artefacts natifs, plus proches du terrain. Le texte ne cache pas ce revirement : il montre que la méthode n'est pas de suivre les outils du moment, mais de choisir ceux qui tiennent la promesse de reproductibilité. Un conteneur n'est ni meilleur ni pire en soi ; il ne convenait pas ici, et le projet l'assume.

## 5.8 L'intégration continue et la distribution

L'intégration continue s'exécute avec GitHub Actions, sur chaque proposition de fusion et sur chaque poussée vers les branches principales (annexe I). Les tâches sont séparées par composant : une modification de SYNE ne rejoue pas les suites de PRISM, et réciproquement.

La protection des branches principales repose sur deux vérifications seulement : celle qui nomme les composants modifiés, et celle qui contrôle la structure et les conventions du dépôt. Les autres tâches sont filtrées par chemin et rapportent un état « ignoré » quand le composant n'est pas touché. Exiger ces tâches n'aurait rien apporté, tout en couplant la protection à la liste des tâches. La fusion se fait par écrasement contrôlé, la branche doit être à jour, et le force-push est interdit.

Cette organisation dit quelque chose de la méthode. Une protection de branche qui exigerait vingt vérifications serait plus impressionnante et plus fragile. Deux vérifications toujours exécutées valent mieux pour la promesse tenue : aucune modification n'entre sans passer par elles.

La distribution suit la même philosophie. Elle repose sur des artefacts natifs pour Windows et Linux, publiés et mesurés, avec leur taille et leur empreinte, et sur le Launcher comme orchestrateur. Les conteneurs ont été retirés pour la raison déjà dite. Ne promettre que ce qui tourne, archiver ce qui a tourné, pouvoir le rejouer : c'est la même règle, appliquée au paquet livré.

## 5.9 Ce que ce chapitre apporte à la question directrice

Ce chapitre a exposé la méthode qui rend le reste vérifiable : le code prime, le déterminisme est un engagement tenu par un générateur sérialisable et des empreintes, un test prouve son objet et rien de plus, une mesure se lit avec son périmètre et sa dispersion, une campagne prouve une propriété d'ensemble, un contrat se versionne par la règle et non par l'usage, et chaque changement repasse les mêmes vérifications. Grâce à elle, la question directrice peut être instruite sans complaisance.

Le chapitre suivant complète cette méthode par une vue d'ensemble du projet : sa vision, le pourquoi de sa découpe en quatre responsabilités, et l'architecture de référence.

## 5.10 Ce qu'il ne permet pas encore de conclure

La méthode garantit qu'une affirmation est vérifiable ; elle ne garantit pas que l'affirmation soit intéressante. Un monde déterministe, testé et mesuré peut ne rien produire de notable, et la méthode ne dira pas le contraire. C'est précisément ce que j'attends d'elle.

Trois limites restent ouvertes à cette date. Les performances du tick de l'hôte ne sont pas tenues sous le budget visé à cent agents, et la mesure de ce poste est encore instable selon la machine. La vérification interplateforme des empreintes de monde n'a été produite que sous Windows, même si la chaîne d'intégration rejoue les empreintes sous les deux systèmes. Enfin, une partie des valeurs citées dans les chapitres suivants porte une date de relevé antérieure au 12 décembre 2026 : chaque chapitre dit laquelle, et aucune n'est présentée comme l'état du jour.
