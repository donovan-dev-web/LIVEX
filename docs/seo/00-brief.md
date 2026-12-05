# Brief SEO LIVEX

**Cadrage initial :** 22 novembre 2026  
**État :** prêt pour validation humaine avant la recherche marché et SERP.

## 1. Résumé du projet

LIVEX est un projet expérimental open source de simulation multi-agents déterministe qui étudie les comportements collectifs et leur émergence. Son site public est une vitrine bilingue avec documentation, pages de présentation, comparatifs et journal de développement. Le discours doit distinguer les capacités disponibles, les travaux expérimentaux et les intentions, et expliquer les limites des résultats.

**Type :** site vitrine et blog de présentation d'un logiciel open source.

## 2. Offre et proposition de valeur

LIVEX permet d'explorer les interactions entre agents simulés à partir de règles explicites. Le projet sépare le moteur de simulation SYNE, l'observation et l'analyse ECHOS, ainsi que la représentation portée par PRISM. La valeur éditoriale repose sur l'explicabilité, le déterminisme, la reproductibilité et la documentation des limites, pas sur une promesse d'IA générale ni sur une validation scientifique non démontrée.

Le site met en avant la compréhension du projet, les preuves techniques, la documentation, le suivi des versions et les moyens de contribuer. La disponibilité de chaque composant et de chaque téléchargement doit être décrite selon la release effectivement publiée.

## 3. Cibles et clients

| Segment | Besoin et vocabulaire probable | Objection à traiter | Parcours utile |
|---|---|---|---|
| Scientifiques et personnes en recherche | Modèle à base d'agents, systèmes complexes, émergence, reproductibilité, métriques | Une simulation ou un indice ne constitue pas une preuve scientifique | Comprendre la méthode, consulter les limites et les résultats, accéder à la documentation |
| Développeurs et ingénieurs | Architecture, simulation multi-agents, déterminisme, code source, contrats | État réel des composants, prérequis et effort d'installation | Examiner l'architecture, la documentation et le dépôt |
| Grand public curieux | Agents virtuels, comportements collectifs, émergence, IA | Confusion avec des agents conversationnels ou une conscience artificielle | Lire l'explication accessible, voir les exemples et suivre le projet |
| Recruteurs et professionnels du logiciel, cible secondaire documentée | Ingénierie logicielle, architecture, tests, documentation | Projet expérimental pris pour un produit commercial prêt à l'emploi | Découvrir les choix de conception, la méthode et le portfolio de l'auteur |

Le projet s'adresse à la fois à des particuliers et à des publics professionnels ou académiques. Les rôles d'achat et l'existence de clients commerciaux ne sont pas établis.

## 4. Objectifs business et SEO

**Objectif business prioritaire :** visibilité et notoriété de LIVEX. La stratégie de communication du projet ajoute la compréhension, la crédibilité technique, les retours utiles et la visibilité professionnelle de son créateur comme objectifs secondaires.

**Objectifs SEO proposés :** rendre les pages compréhensibles et indexables, attirer des visiteurs intéressés par la simulation multi-agents et les comportements collectifs, puis faciliter l'accès à la documentation, au dépôt et au suivi du projet. Aucune position ni aucun volume de trafic n'est promis.

| KPI à suivre | Valeur cible | Horizon / collecte |
|---|---|---|
| Impressions et clics organiques par pays, langue et page | À définir après établissement d'une référence | Search Console à connecter, accès actuellement déclaré indisponible |
| Requêtes et pages d'entrée organiques pertinentes | À définir | Revue mensuelle après accès Search Console |
| Clics vers documentation, dépôt, téléchargement et contribution | À définir | Instrumentation respectueuse de la vie privée à décider; Analytics déclaré indisponible |
| Indexation des URL canoniques et couverture des erreurs | À définir | Vérifications techniques périodiques et Search Console si disponible |

Établir une référence avant de fixer les cibles. La date de démarrage de la mesure et l'horizon de campagne sont à confirmer.

## 5. Concurrents, marchés et langues

**Concurrents cités par la demande, à confirmer comme concurrents directs :** OpenAI, MIT et NetLogo. Ces noms peuvent désigner des organisations, des ressources ou des outils aux périmètres différents. L'analyse SERP devra identifier les pages et offres comparables sans présumer qu'ils sont tous des concurrents directs.

**Marchés visés :** France, États-Unis et autres marchés à préciser.  
**Langues demandées :** français et anglais.

Les notes de stratégie existantes recommandent le français comme langue principale et une traduction anglaise sélective. Le site est actuellement configuré avec des pages FR et EN, tandis que le journal publié est français. La priorité linguistique et la profondeur de traduction sont donc à arbitrer avant de fixer le périmètre éditorial.

## 6. Pile technique et contraintes

- **Framework et rendu :** Astro 7, site statique généré (SSG), construit avec Vite, dans `site/`.
- **Hébergement et URL publique :** GitHub Pages, `https://donovan-dev-web.github.io/LIVEX/`, avec préfixe `/LIVEX/`.
- **Internationalisation :** français par défaut, anglais préfixé `/en/`, routes traduites déclarées dans le dépôt. Le journal est actuellement en français.
- **Métadonnées existantes :** `BaseLayout.astro` gère titre, description, canonical, Open Graph, Twitter, hreflang et JSON-LD. Sitemap généré par `@astrojs/sitemap`, puis finalisé par `site/scripts/fix-sitemap.mjs`. `site/public/robots.txt`, `site/public/llms.txt`, flux RSS et Pagefind sont présents.
- **Thème :** identité et styles propres au site; aucun CMS ou thème tiers détecté.
- **Dépendances et publication :** commandes npm définies dans `site/package.json`; le déploiement est documenté dans `docs/website/DEPLOYMENT.md`.
- **Staging :** un accès staging est déclaré dans la demande, mais son URL et ses modalités ne sont pas fournies. Le `.seo-team.env` local existant configure un serveur de contrôle sur `localhost:4321`; il ne prouve pas l'adresse du staging.
- **Outils de mesure :** Search Console et Analytics déclarés indisponibles. Ne pas supposer qu'un fichier de vérification Search Console ou l'absence de traceurs signifie qu'un accès de mesure est actif.

Les pages publiques consultées le 22 novembre 2026 étaient accessibles par l'outil de consultation, mais plusieurs résultats sont anciens et divergent du dépôt courant. La lecture de `robots.txt` et du sitemap en ligne n'a pas abouti via cet outil. Les chemins et la configuration locale décrivent l'intention du dépôt; leur état réellement servi reste à confirmer sur le staging ou après publication.

## 7. Périmètre

**Autorisé :** périmètre global du site dans `site/`, contenus de référence dans `docs/`, architecture de l'information, SEO technique, contenu, internationalisation, spécification UX, implémentation et revues prévues par le run.

**Contraintes explicites :** ne pas employer le tiret cadratin. Reprendre la stratégie documentaire et le discours de LIVEX présents dans `docs/`, conserver un ton professionnel, factuel, pédagogique et prudent. Ne pas présenter une capacité en développement comme disponible, ne pas confondre agents simulés et agents LLM, et ne pas transformer une métrique exploratoire en preuve scientifique.

Le présent cadrage ne modifie aucun contenu du site. La mise en œuvre éditoriale et technique relève des étapes suivantes et devra conserver les sources de chaque affirmation.

## 8. État de l'existant

- Le dépôt contient déjà une documentation SEO détaillée dans `docs/website/SEO.md`, une stratégie de communication et des pages consacrées à l'émergence, à SYNE, au journal et aux téléchargements.
- Le site source déclare un sitemap sous `sitemap.xml`; `robots.txt` le référence. Le script de post-build renomme le sitemap généré en `sitemap.xml` et retire les variantes intermédiaires.
- Le site public consulté présente des divergences de contenu et de version par rapport aux sources locales. L'URL de comparaison NetLogo demandée pour l'échantillonnage n'a pas été récupérée par l'outil. Les fichiers `robots.txt` et sitemap du site public n'ont pas été vérifiés en ligne.
- Search Console : non disponible selon la demande. Analytics : non disponible selon la demande. Indexation et trafic organique réels : inconnus.
- Un fichier de vérification Google est présent dans `site/public/`, mais sa présence seule ne prouve ni propriété active ni accès utilisateur à Search Console.

## 9. Hypothèses à valider et questions ouvertes

1. **Risque élevé :** quelle URL de staging faut-il utiliser, et reflète-t-elle la révision courante du dépôt ? L'adresse manque malgré l'accès annoncé.
2. **Risque élevé :** quel est l'état actuellement publié et quelle URL/version fait foi ? Des divergences entre le site consulté et les sources locales peuvent conduire à optimiser des contenus non servis.
3. **Risque élevé :** le français est-il la langue SEO prioritaire, avec l'anglais sélectif comme dans la stratégie, ou les deux langues ont-elles la même priorité de publication ?
4. **Risque élevé :** quels indicateurs de notoriété et quel horizon de mesure retenir, sachant que Search Console et Analytics ne sont pas disponibles ?
5. **Risque élevé :** OpenAI, MIT et NetLogo sont-ils des concurrents à comparer, des références de recherche, ou des acteurs qui inspirent le positionnement ? Les concurrents directs restent à établir.
6. **Risque important :** quelle contribution attendue du SEO est prioritaire : découverte du projet, consultation de documentation, visites du dépôt, téléchargement de la release publiée ou contribution ?
7. **Risque important :** quels marchés « autres » que la France et les États-Unis sont prioritaires, et faut-il localiser l'anglais pour les États-Unis ou pour un public international ?
8. **Risque important :** quels outils de mesure compatibles avec la contrainte de confidentialité sont acceptables ? Aucun outil ou consentement de mesure ne doit être ajouté sur une supposition.
9. **Risque important :** le périmètre des pages comparatives peut-il nommer et comparer des produits ou institutions, et selon quels critères vérifiables ?
10. **Risque important :** les textes publics doivent-ils refléter le statut actuel de la release 1.0.0 et du travail V2 à la date de mise en ligne ? Revalider contre la release publiée avant toute annonce.

## 10. Champs machine

- **Langue principale :** français, provisoire selon `docs/governance/LIVEX_Strategie_de_communication_v1.md`; arbitrage SEO à valider.
- **Langues secondaires :** anglais; couverture et priorité à valider.
- **needsI18n :** oui, déjà actif dans Astro (`fr` par défaut, `en` secondaire).
- **Type de site :** vitrine et blog éditorial pour logiciel open source.

## Sources de cadrage

- Demande de cadrage du run : cible, objectifs, marchés, langues, mots-clés, accès et contraintes, reçue le 22 novembre 2026.
- Stratégie documentaire : [`docs/governance/LIVEX_Strategie_de_communication_v1.md`](../governance/LIVEX_Strategie_de_communication_v1.md), notamment positionnement, publics, prudence et objectifs.
- Stratégie éditoriale du site : [`docs/website/LIVEX_Strategie_de_communication.md`](../website/LIVEX_Strategie_de_communication.md).
- Référentiel SEO existant : [`docs/website/SEO.md`](../website/SEO.md).
- Architecture et internationalisation : `site/astro.config.mjs`, `site/package.json`, `site/src/layouts/BaseLayout.astro`, `site/src/pages/`, `site/scripts/fix-sitemap.mjs`.
- Site consulté le 22 novembre 2026 : [accueil](https://donovan-dev-web.github.io/LIVEX/), [émergence](https://donovan-dev-web.github.io/LIVEX/comprendre/emergence/), [SYNE](https://donovan-dev-web.github.io/LIVEX/technique/syne/), [journal](https://donovan-dev-web.github.io/LIVEX/actualites/), [téléchargement](https://donovan-dev-web.github.io/LIVEX/telecharger/). Les pages rendues peuvent être en retard sur le dépôt courant.
