# Plan de recherche SEO LIVEX

**Date du balayage initial :** 22 novembre 2026  
**Séquence :** Marché & SERP, puis Mots-clés, puis Audit de l'existant.  
**Périmètre :** France et anglais international, avec priorité linguistique encore à confirmer. Le présent document distribue le travail et ne constitue pas les rapports de recherche.

## 1. Concurrents et premiers signaux SERP

Le balayage rapide des résultats confirme que NetLogo, GAMA et Mesa apparaissent comme outils d'agent-based modeling. Repast est retenu comme alternative à vérifier. Le brief cite OpenAI et MIT : leurs pages sont des références de recherche sur les agents et la simulation, mais ne démontrent pas une concurrence business directe avec LIVEX. Le rôle Marché & SERP doit statuer sur la comparabilité réelle, sans assimiler agents LLM et agents simulés à règles explicites.

| Acteur à analyser | Catégorie provisoire | Question à trancher |
|---|---|---|
| NetLogo | Business, produit adjacent | Comparer public, usages, modèles, documentation et parcours d'installation. |
| GAMA Platform | Business, produit adjacent | Vérifier le recouvrement avec les simulations multi-agents et les usages de recherche. |
| Mesa | Business, bibliothèque/framework adjacent | Comparer le positionnement développeur, l'écosystème Python et l'observabilité. |
| Repast Simphony | Business, toolkit adjacent | Vérifier la présence dans les SERP ciblées et les usages similaires. |
| OpenAI | SERP / référence de recherche, pas concurrent direct établi | Repérer les résultats liés aux agents LLM, à la simulation et à l'émergence; mesurer le risque de confusion d'intention. |
| MIT Media Lab | SERP / référence académique, pas concurrent direct établi | Repérer les publications et projets d'ABM concurrençant l'attention sur les sujets de recherche. |
| MASON | Business, candidat exploratoire | Vérifier la pertinence, l'activité et la présence SERP avant de le retenir dans la synthèse. |

### URLs consultées lors du premier balayage

Consultation le 22 novembre 2026. Les pages suivantes servent uniquement à découvrir des acteurs et des formulations; elles ne remplacent pas l'analyse de SERP par requête.

- NetLogo, présentation : https://www.netlogo.org/about/
- Documentation NetLogo : https://docs.netlogo.org/whatis.html
- GAMA, présentation : https://gama-platform.org/wiki/Overview
- Mesa, dépôt et positionnement : https://github.com/mesa/mesa
- Panorama pédagogique NetLogo, Mesa, GAMA et Repast : https://omarkammouh.github.io/ABM-Python/main/chapter_1_modelling_simulation/section_1_4_1_agent_based_modelling_platforms.html
- OpenAI, recherche sur l'usage émergent d'outils par plusieurs agents : https://openai.com/index/emergent-tool-use/
- OpenAI, guide multi-agent Responses API : https://developers.openai.com/api/docs/guides/responses-multi-agent?site_locale=en
- MIT Media Lab, modèles de populations à grande échelle : https://www.media.mit.edu/projects/ai-lpm/overview/
- MIT Media Lab, limites des modèles à base d'agents : https://www-prod.media.mit.edu/publications/on-the-limits-of-agency-in-agent-based-models/
- Article JOSS sur Mesa 3, mentionnant également MASON : https://www.theoj.org/joss-papers/joss.07668/10.21105.joss.07668.pdf

## 2. Requêtes graines à étudier

Intentions supposées à valider selon le pays et la langue. Aucun volume ni niveau de difficulté n'est attribué à ce stade.

| Requête graine | Langue | Intention supposée |
|---|---|---|
| simulation multi-agents | FR | Informationnelle, découverte de la méthode |
| logiciel de simulation multi-agents | FR | Commerciale / comparaison d'outils |
| simulation multi-agents open source | FR | Commerciale / navigationnelle vers des projets |
| modélisation basée agents | FR | Informationnelle, apprentissage |
| modèle à base d'agents logiciel | FR | Commerciale / recherche d'outil |
| comportements collectifs simulation | FR | Informationnelle, recherche de phénomène |
| émergence systèmes complexes | FR | Informationnelle, conceptuelle |
| simulation déterministe multi-agent | FR | Informationnelle / comparaison technique |
| reproductibilité simulation multi-agents | FR | Informationnelle, méthode et preuve |
| alternative à NetLogo | FR | Commerciale / comparaison |
| agent-based modeling software | EN | Commerciale / comparaison d'outils |
| open source agent based modeling software | EN | Commerciale, filtrée par licence |
| multi-agent simulation framework | EN | Commerciale / recherche de framework |
| deterministic multi-agent simulation | EN | Informationnelle / technique |
| agent based modeling platform open source | EN | Commerciale / comparaison |
| emergent behavior simulation software | EN | Informationnelle / commerciale |
| complex systems simulation software | EN | Commerciale / informationnelle |
| reproducible agent-based simulation | EN | Informationnelle, méthode |

## 3. Pages représentatives à auditer

Ces 10 URL sont dérivées de `docs/seo/urls.txt`. Vérifier leur existence et leur rendu dans le dépôt puis, si possible, sur le staging. Si une URL n'existe pas dans la version servie, noter le statut et choisir une page réelle équivalente sans modifier `urls.txt` dans cette étape.

1. https://donovan-dev-web.github.io/LIVEX/
2. https://donovan-dev-web.github.io/LIVEX/comprendre/emergence/
3. https://donovan-dev-web.github.io/LIVEX/technique/syne/
4. https://donovan-dev-web.github.io/LIVEX/comprendre/
5. https://donovan-dev-web.github.io/LIVEX/comparatifs/netlogo-alternative/
6. https://donovan-dev-web.github.io/LIVEX/telecharger/
7. https://donovan-dev-web.github.io/LIVEX/actualites/
8. https://donovan-dev-web.github.io/LIVEX/actualites/reproductibilite-et-determinisme-au-coeur-de-livex/
9. https://donovan-dev-web.github.io/LIVEX/en/
10. https://donovan-dev-web.github.io/LIVEX/en/technique/syne/

## 4. Mandats et limites par agent

### Agent 1 : Marché & SERP

- **Questions :** quels acteurs répondent aux mêmes besoins que LIVEX ? Quelles requêtes servent surtout à comprendre l'ABM, comparer des logiciels ou trouver un framework ? Les résultats rapprochent-ils LIVEX de l'IA générative par ambiguïté lexicale ? Quels formats et domaines dominent en français et en anglais ? Quelles pages du site pourraient répondre avec des preuves vérifiables ?
- **Livrable :** `docs/seo/02-market-serp.md`, avec acteurs, SERP étudiées, intentions, formats dominants, opportunités, menaces, URLs et date des observations, puis « Ce que je n'ai pas pu vérifier ».
- **Critères de fin :** 5 à 8 acteurs évalués et classés business ou SERP; 10 à 20 requêtes examinées; URLs des résultats consultés; distinguer constat, hypothèse et estimation; aucune comparaison non sourcée.
- **Limites :** 10 à 20 requêtes au total; ouvrir au plus les 3 résultats organiques les plus pertinents par requête prioritaire, sans prétendre couvrir toute la SERP. Uniquement écrire `02-market-serp.md`.

### Agent 2 : Mots-clés

- **Questions :** quelles variantes réelles emploient les publics scientifiques, développeurs et grand public ? Quelles requêtes FR et EN partagent une intention ? Quels clusters ont une page existante adéquate, lesquels exigeraient une nouvelle page ? Où éviter le chevauchement entre « agent-based modeling », simulation multi-agent et agents LLM ?
- **Livrables :** `docs/seo/03-keywords.md` et `docs/seo/keyword-map.csv`, avec méthode, clusters, intentions, priorités argumentées, sources et limites de données.
- **Critères de fin :** les graines sont développées et dédupliquées par intention; une seule URL cible par requête retenue; chaque priorité est justifiée; volumes chiffrés seulement avec source vérifiable, sinon classes qualitatives et confiance.
- **Limites :** reprendre les 18 graines de ce plan; étudier au plus 20 requêtes SERP et livrer au plus 40 lignes de mots-clés retenus. Uniquement écrire `03-keywords.md` et `keyword-map.csv`.

### Agent 3 : Audit de l'existant

- **Questions :** les pages sont-elles indexables, canoniques et cohérentes FR/EN ? Titres, descriptions, H1-Hn, données structurées, liens internes, sitemap, robots et performances correspondent-ils au site servi ? Les promesses et les CTA reflètent-ils la release publiée ? Le contenu distingue-t-il simulation déterministe, agents à règles explicites et agents LLM ?
- **Livrable :** `docs/seo/04-technical-audit.md`, avec méthode, URL ou fichier contrôlé, preuve, sévérité, recommandation, limites et « Ce que je n'ai pas pu vérifier ».
- **Critères de fin :** contrôler les pages échantillonnées et les sources techniques pertinentes; distinguer audit du dépôt et rendu de staging/public; toute erreur reproductible porte une URL ou un chemin et une preuve; aucune modification de code ou de page dans cette étape.
- **Limites :** 8 à 15 URL maximum, dont les 10 ci-dessus; contrôler `robots.txt`, sitemap, `BaseLayout.astro` et configuration Astro sans élargir à l'audit général du produit. Uniquement écrire `04-technical-audit.md`.

## 5. Propriété des livrables et ordre d'exécution

1. Marché & SERP écrit seulement `docs/seo/02-market-serp.md`.
2. Mots-clés lit le brief et le rapport 02, puis écrit seulement `docs/seo/03-keywords.md` et `docs/seo/keyword-map.csv`.
3. Audit de l'existant lit le brief, les rapports 02 et 03 et `keyword-map.csv`, puis écrit seulement `docs/seo/04-technical-audit.md`.

Un agent ne réécrit jamais le fichier d'un autre. Les corrections ou contradictions sont signalées dans son propre livrable ou son handoff. Les rapports doivent rester dans `docs/seo/` pour être consultables ensemble.

## 6. Recherches déjà présentes et règle de mise à jour

Au début de cette étape, `docs/seo/` contient `00-brief.md` et `urls.txt`, mais aucun rapport de recherche 02, 03 ou 04. Les conserver comme sources de cadrage et ne pas les remplacer. Le dépôt contient aussi `docs/website/SEO.md`, des stratégies de communication et une revue du site. Les agents suivants les citent comme références et proposent seulement les mises à jour nécessaires si leurs constats contredisent leur description actuelle. Ne pas réécrire ces documents dans le cadre des rapports 02 à 04.

## 7. Hypothèses et zones d'ombre à garder visibles

- L'URL et la révision du staging ne sont pas fournies malgré l'accès déclaré.
- Le site public consulté semble diverger des sources locales; faire apparaître clairement la date et la version auditée.
- La priorité français / anglais reste à confirmer; partir sur le français principal et l'anglais comme couverture internationale, sans figer la stratégie éditoriale.
- Search Console et Analytics sont déclarés indisponibles : pas de baseline, de clics ni d'impressions internes vérifiables.
- OpenAI et MIT sont des références citées, mais leurs usages d'agents LLM ne sont pas équivalents aux agents simulés à règles explicites.
- Le premier balayage est une découverte qualitative, non une analyse exhaustive ni une mesure de demande.
