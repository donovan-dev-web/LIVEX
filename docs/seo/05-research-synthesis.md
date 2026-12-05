# Synthèse de recherche SEO LIVEX

**Date :** 22 novembre 2026  
**Sources relues :** [brief](00-brief.md), [analyse marché et SERP](02-market-serp.md), [recherche de mots-clés](03-keywords.md), [audit technique](04-technical-audit.md).  
**Portée :** arbitrage éditorial et technique à partir des recherches qualitatives disponibles. Aucun volume, classement ou gain de trafic n'est mesuré ici.

## Synthèse exécutive

LIVEX peut construire une visibilité crédible autour de la simulation multi-agents déterministe, de l'émergence et de l'explicabilité. Le meilleur positionnement relie la marque à l'ABM, puis prouve les propriétés de SYNE et guide vers la compréhension, l'installation et les comparatifs. Les outils adjacents établis, notamment NetLogo, GAMA, Mesa et Repast, couvrent déjà des besoins pédagogiques, spatiaux ou développeur avec des ressources conséquentes. LIVEX doit donc préciser son périmètre expérimental et ses différences vérifiables au lieu de revendiquer une supériorité générale.

Le blocage prioritaire est la mise en ligne cohérente : quatre URL prévues sont en 404 dans la production contrôlée le 22 novembre 2026, alors que les pages apparaissent dans le build local. Le déploiement, la découverte des pages et le suivi doivent être fiabilisés avant d'interpréter leur performance SEO.

## 1. Convergences entre marché, mots-clés et audit

- **La précision ABM est nécessaire.** Les résultats génériques autour des « agents IA » mêlent ABM, agents LLM et apprentissage multi-agent. Les mots-clés préconisent « agents simulés à règles explicites » et la page de désambiguïsation; l'audit montre que la page `/comprendre/` n'exprime pas encore la simulation multi-agents dans son titre ou son H1.
- **Le déterminisme est un angle pertinent, sous condition de preuve.** La recherche marché relève une intention spécialisée autour de la simulation déterministe, tandis que la carte de mots-clés place SYNE en priorité élevée. Les deux sources exigent des garanties et limites démontrables. Il faut expliquer les conditions d'exécution, les seeds et l'ordre des opérations seulement dans la mesure documentée par le projet.
- **La pédagogie doit conduire à des preuves et à une action.** Les publics scientifiques, développeurs et grand public ont besoin de définitions, d'exemples, de limites et d'un parcours vers les outils. L'accueil peut porter la marque et la catégorie; `/comprendre/` la méthode; les pages techniques la mécanique; le téléchargement l'état réel de la release.
- **Les comparatifs répondent à une intention, mais la comparaison doit être équitable.** NetLogo, GAMA, Mesa et Repast apparaissent comme outils adjacents pertinents. La carte sépare panorama ABM et alternative à NetLogo. Le marché et le brief déconseillent les comparaisons brutes ou les affirmations de supériorité, faute de protocole commun et de données de maturité vérifiées.
- **FR et EN doivent être alignés par intention, pas par simple traduction.** Le brief suppose le français principal et une traduction anglaise sélective; les mots-clés utilisent des formulations anglaises adaptées au marché international. Le journal reste français et plusieurs destinations EN proposées n'existent pas. Ne créer de correspondances hreflang que pour des pages réellement équivalentes.
- **La visibilité dépend de la publication effective.** La recherche cible des pages existantes dans le dépôt, mais l'audit a constaté quatre 404, des publications absentes et un sitemap public incomplet par rapport au build. Les opportunités éditoriales correspondantes ne sont donc pas accessibles aux moteurs tant que l'écart de déploiement n'est pas résolu.
- **Les données de performance sont inconnues.** L'analyse SERP et la recherche de mots-clés sont qualitatives, avec confiance faible pour la concurrence et les volumes; Search Console et Analytics sont indisponibles. Le classement ci-dessous est une priorité de travail, pas une prévision de positions ou de trafic.

## 2. Contradictions et arbitrages

| Point de tension | Éléments en présence | Arbitrage |
|---|---|---|
| Production et dépôt | Le brief relève déjà des divergences public/dépôt. L'audit constate les 404 des pages comparatives et de désambiguïsation, et un journal public arrêté au 4 novembre alors que le dépôt contient des publications du 15 novembre. | Traiter le dépôt comme source éditoriale, mais la production comme seule preuve de disponibilité publique. Vérifier branche et SHA déployés avant d'annoncer une page comme publiée. Corriger la chaîne de déploiement avant de juger l'indexation ou la performance. |
| `/comprendre/` est le pilier ABM ou une archive narrative | La carte de mots-clés en fait le pilier pédagogique ABM. Son titre et son H1 actuels, rapportés par l'audit, cadrent plutôt une « archive vivante » et omettent la catégorie recherchée. | Retenir l'intention ABM pour cette URL, cohérente avec la stratégie de pages. Ajuster titre, H1 et chapô pour nommer naturellement la simulation multi-agents, puis conserver la narration comme explication de LIVEX dans le corps. Ne pas faire du comparatif sa page concurrente. |
| Déterminisme et reproductibilité | La carte les regroupe dans une même famille de graines, mais les sépare en deux intentions et déconseille de confondre page SYNE et futur guide méthodologique. | Maintenir deux sujets : SYNE décrit le comportement et les garanties du moteur; le guide de reproductibilité décrit un protocole réexécutable, les versions, paramètres et limites. Ne publier ce dernier qu'une fois les preuves et artefacts disponibles. |
| Opportunité rapide ou effort documentaire | Les scores de priorisation favorisent l'accueil, la désambiguïsation et SYNE. L'analyse marché montre que les plateformes établies disposent déjà de documentations, tutoriels ou communautés plus vastes. | Prioriser la clarification des pages existantes et l'explication vérifiable plutôt que créer beaucoup de pages. Conserver les scores comme outil de tri qualitatif, sans les interpréter comme des données de demande. |
| Cible anglaise et couverture effective | Le brief mentionne France, États-Unis et autres marchés; plusieurs pages EN sont présentes, mais le journal est FR-only et les SERP ne sont pas localisées aux États-Unis. | Maintenir le français comme hypothèse principale et améliorer l'anglais là où l'intention et le contenu sont équivalents. Ne pas déclarer une stratégie US validée avant un relevé localisé et une revue de langue native. |
| Règles SEO et maîtrise de l'hébergement | Le sitemap de projet existe sous `/LIVEX/`, mais le robots.txt racine de l'hôte annonce un autre sitemap. Search Console est déclaré indisponible. | Vérifier si l'équipe maîtrise le robots.txt de l'hôte. Sinon, soumettre le sitemap de projet dans Search Console dès que l'accès est obtenu. Ne pas présenter le robots.txt sous `/LIVEX/` comme remplaçant celui de la racine. |

Les constats de marché et d'acteurs sont ceux des pages consultées le **22 novembre 2026**, notamment [NetLogo](https://www.netlogo.org/about/), [GAMA](https://gama-platform.org/wiki/Overview), [Mesa](https://github.com/mesa/mesa), [Repast](https://repast.github.io/), [MIT Media Lab](https://www.media.mit.edu/projects/ai-lpm/overview/) et [OpenAI](https://openai.com/index/emergent-tool-use/). Ils ne constituent ni un classement Google par pays ni une mesure de marché.

## 3. Dix meilleures opportunités classées

Le rang combine adéquation au projet, priorité qualitative des mots-clés, faisabilité et état d'indexabilité. Il ne s'agit pas d'un volume mesuré. Les rangs 1 et 2 sont des prérequis de publication qui conditionnent l'impact des pages.

| Rang | Opportunité | Page ou action | Pourquoi maintenant et condition de réussite |
|---:|---|---|---|
| 1 | Rétablir la disponibilité des pages prioritaires | Déployer la révision attendue; vérifier les routes `/comparatifs/outils-abm/`, `/comparatifs/netlogo-alternative/`, `/comprendre/simulation-multi-agents-vs-agents-llm/` et l'article du 15 novembre | L'audit les observe en 404 en production bien qu'elles existent dans le build local. Sans 200, canonical auto-référent et entrée sitemap, leur optimisation de contenu ne peut pas se concrétiser. |
| 2 | Rendre la découverte du sitemap cohérente | Contrôler le SHA publié, le sitemap public, ses dates `lastmod`, puis référencer le sitemap LIVEX depuis le robots.txt racine si administrable ou le soumettre à Search Console | La production paraît en retard et son robots.txt racine pointe vers un autre sitemap. L'accès Search Console est à obtenir si l'équipe ne contrôle pas l'hôte. |
| 3 | Associer clairement LIVEX à sa catégorie | Accueil FR et EN | Le mot-clé de marque est la priorité la plus accessible dans la carte. Faire apparaître naturellement « logiciel expérimental de simulation multi-agents déterministe » et l'état open source, en vérifiant les faits de release et les différences linguistiques. |
| 4 | Expliquer le déterminisme de SYNE | `/technique/syne/` et équivalent EN | Angle spécialisé et différenciant, déjà ciblé par les deux études. Décrire le mécanisme, le périmètre des garanties et les limites attestées; éviter toute promesse universelle non démontrée. |
| 5 | Faire de `/comprendre/` le pilier ABM | `/comprendre/` et équivalent EN | La page sert les trois publics et possède déjà une destination; l'audit identifie le décalage de titre/H1. Définir ABM et simulation multi-agents, puis distribuer vers émergence, SYNE et comparatifs. |
| 6 | Expliquer émergence et comportements collectifs | `/comprendre/emergence/` et EN | Intention pédagogique adaptée aux chercheurs et au grand public. Ajouter un exemple LIVEX montrant règles locales, observations collectives et limites, avec renvoi vers la méthode. |
| 7 | Clarifier ABM contre agents LLM | Route française existante et future page EN dédiée | La confusion de SERP est explicitement relevée dans l'analyse marché. Maintenir une page française distincte; rédiger une adaptation anglaise avant de viser cette intention aux États-Unis. |
| 8 | Publier un panorama comparatif factuel des outils ABM | `/comparatifs/outils-abm/`, puis adaptation EN | Répond à une intention de choix identifiée. Dater et sourcer les critères, distinguer environnement complet, plateforme spatiale et bibliothèque, décrire les limites de LIVEX et ne pas prétendre à une comparaison de performance sans protocole commun. |
| 9 | Clarifier l'alternative à NetLogo | `/comparatifs/netlogo-alternative/` | Requête de marque et d'alternative explicite. Expliquer pour quels publics et usages LIVEX peut être étudié, sans le présenter comme remplacement équivalent. Entretenir les sources et les critères datés. |
| 10 | Rendre l'installation et la disponibilité intelligibles | `/telecharger/` et EN | Forte valeur de parcours et d'adoption, mais contenu conditionné par les artefacts publiés. Présenter l'installateur final, les prérequis, la version et le statut réellement disponibles, conformément aux règles documentaires du projet. |

**À différer après ces dix priorités :** un guide de reproductibilité, jusqu'à disponibilité d'un protocole, versions, paramètres et sorties attendues; une page développeur EN, après validation de l'API et du statut; des cas d'usage systèmes complexes, après collecte d'exemples vérifiables. Le glossaire et la FAQ peuvent renforcer le maillage une fois les pages piliers stabilisées, sans cibler leurs mêmes intentions.

## 4. Contraintes techniques qui limitent la stratégie

1. **Décalage de déploiement et routes 404.** Le dépôt local et GitHub Pages ne servent pas les mêmes pages au moment de l'audit. Les contenus ne sont pas des opportunités publiques avant le rétablissement d'un déploiement cohérent.
2. **Sitemap et robots.txt sous GitHub Pages.** Le projet publie sous le préfixe `/LIVEX/`, alors que le fichier robots pris en compte à la racine de l'hôte annonce un autre sitemap. Une correction peut dépendre du contrôle du domaine parent ou d'un accès Search Console.
3. **Staging local inaccessible dans l'audit.** `.seo-team.env` configure `http://localhost:4321/`, mais aucune réponse n'était disponible. L'audit ne peut pas confirmer un environnement de prépublication distinct.
4. **Base URL de l'outil de contrôle.** `check:links` suppose `/LIVEX/`, alors que le build de contrôle a été produit avec `BASE_PATH=/`. Son résultat vert ne couvre donc pas tous les liens de cette configuration. Le lint a également échoué parce que son serveur cible était arrêté; ses 10 erreurs ne sont pas des erreurs de production.
5. **Mesure de performance absente à date.** Pas de score Lighthouse contemporain, de vérification mobile à 375 px, de lecture console ni de données Core Web Vitals de terrain dans l'audit. Les seuils CI et anciens scores documentés ne remplacent pas une mesure actuelle.
6. **Mesure d'audience absente.** Search Console et Analytics ne sont pas accessibles. Les volumes, positions, impressions, clics, conversion et résultats par pays ne peuvent pas être établis.
7. **Internationalisation asymétrique.** Le site est bilingue, mais le journal est français et des pages EN de désambiguïsation et comparatif sont à créer. Les hreflang ne doivent pas annoncer des paires non équivalentes.
8. **Preuves produit et fraîcheur.** Les pages de déterminisme, reproductibilité, téléchargement et comparaison dépendent de garanties, versions et artefacts vérifiés. Chaque comparaison doit avoir des sources datées et un propriétaire de mise à jour.

## 5. Lacunes à combler et responsables proposés

Les rôles ci-dessous sont des affectations fonctionnelles suggérées; la personne ou équipe exacte reste à confirmer dans le projet.

| Lacune | Responsable proposé | Résultat attendu |
|---|---|---|
| SHA/branche de production et cause des quatre 404, du retard du journal et du sitemap | DevOps ou propriétaire du déploiement Pages | Révision publiée identifiée; routes prioritaires en 200 ou retirées explicitement du plan; sitemap conforme aux pages canoniques. |
| Contrôle du robots.txt racine et accès Search Console | Propriétaire du dépôt/domaine, avec responsable SEO | Sitemap LIVEX déclaré au bon niveau ou soumis dans Search Console; propriété et couverture vérifiées. |
| URL staging revendiquée, procédure pour lancer le contrôle local | Dev front / responsable de l'environnement | URL et SHA staging documentés; serveur joignable pour lint, crawl et revue navigateur. |
| Décalage de `/comprendre/` entre intention ABM et titre/H1 | Marketing éditorial, avec SEO | Texte FR/EN clarifiant l'ABM et conservant la narration utile; liens vers pages satellites et contrôle de cannibalisation. |
| Garanties exactes de déterminisme, conditions, limites, seed et ordre d'exécution | Mainteneurs SYNE / responsables techniques | Énoncé validé par la source technique et exemples reproductibles; aucun engagement plus large que les tests et contrats disponibles. |
| Protocole public de reproductibilité et résultats comparables | Mainteneurs techniques et référent scientifique | Versions, configuration, scripts, sorties attendues et limites publiables avant création d'une page dédiée. |
| État des installateurs, licence, version et prérequis | Responsable release/distribution | Page de téléchargement synchronisée avec la release effectivement publiée et l'installateur final. |
| Véracité et cadence des tableaux de comparaison | SEO / contenu avec mainteneurs des outils concernés | Critères neutres, sources primaires datées, maturité et limites, sans comparaison de performance non contrôlée. |
| Couverture anglaise et adaptation États-Unis | Responsable localisation anglophone, avec marketing | Pages EN équivalentes revues linguistiquement; relevé SERP localisé US avant de déclarer les priorités américaines validées. |
| Baseline SEO et mesure de parcours | Propriétaire Search Console; responsable analytique seulement si un outil respectueux de la vie privée est retenu | Date de connexion, indexation, impressions/clics par page et pays; décisions de cibles après collecte d'une période de référence. |
| Audit mobile, console et Core Web Vitals actuel | Dev front / responsable performance | Lighthouse représentatif et inspection mobile après publication, puis suivi des seuils de CI et des mesures de terrain disponibles. |

## Hypothèses à valider

- Le français reste la langue principale, et l'anglais est développé sélectivement jusqu'à confirmation d'une priorité américaine plus forte.
- Les routes présentes dans le dépôt sont bien destinées à la publication; à confirmer pour toute URL qui resterait volontairement absente.
- LIVEX peut documenter des propriétés déterministes spécifiques, mais le périmètre des garanties n'est pas déduit du seul positionnement éditorial.
- L'équipe peut obtenir le contrôle du robots.txt racine ou un accès Search Console; sinon, le mode opératoire de soumission reste dépendant de l'administrateur de l'hôte.
- La recherche marché est une observation qualitative du 22 novembre 2026, sans rang Google localisé, volumes ni difficulté mesurée. Toute priorité devra être révisée avec des données Search Console et des SERP France/États-Unis comparables.

## Références internes

- [Brief et contraintes de marque](00-brief.md)
- [Marché, acteurs, SERP et sources observées](02-market-serp.md)
- [Clusters, priorités et risques de cannibalisation](03-keywords.md)
- [État technique et preuves de production](04-technical-audit.md)
- [Plan de recherche et protocole](01-research-plan.md)
