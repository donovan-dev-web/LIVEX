# Recherche de mots-clés LIVEX

**Date :** 22 novembre 2026  
**Périmètre :** France et anglais international, français prioritaire comme hypothèse de travail.  
**Sources de cadrage :** [brief SEO](00-brief.md), [plan de recherche](01-research-plan.md), [analyse marché et SERP](02-market-serp.md), stratégie de communication et glossaire du projet.

## Méthode et limites

Les 18 graines du plan ont été reprises, complétées par des formulations observées dans les SERP et les documents de LIVEX, puis regroupées par intention. La carte retient une requête principale ou variante représentative par ligne, une seule URL cible par ligne et au plus 40 lignes. Les formulations de navigation, les variantes purement grammaticales et les requêtes LLM sans rapport avec l'ABM sont exclues.

Aucun outil de données SEO, accès Search Console ou Analytics n'est disponible dans les outils de cette étape. Les classes de volume sont des **estimations qualitatives à confiance faible**, inférées de la densité et de la maturité qualitatives de SERP décrites dans `02-market-serp.md`, de l'étendue de l'intention et de la spécificité de la formulation. Elles ne sont ni des volumes mesurés ni des estimations chiffrées. « Nul » signifie aucune demande identifiable dans l'échantillon, pas une absence démontrée de recherches.

La difficulté estimée reprend l'échelle 1 à 5 : 1 = niche précise ou peu de concurrence observée; 5 = SERP large, établie ou très concurrentielle. Elle est qualitative, confiance faible, et ne représente pas une métrique d'outil. Priorité = valeur business (1 à 5) × probabilité de gagner (1 à 5) / effort (1 à 5). L'effort est traduit par la difficulté éditoriale et de preuve : score élevé = opportunité plus attractive. Les scores départagent des sujets, ils ne prédisent pas un classement.

Les URLs existantes ci-dessous sont celles du dépôt à la date de l'analyse, sous le préfixe de publication `/LIVEX/`. `NEW:/...` désigne une proposition de chemin relatif à la racine du site. L'existence du staging et la parité entre dépôt et page publiée ne sont pas vérifiées.

## Graines, expansion et nettoyage

| Graine | Expansion retenue | Nettoyage et destination |
|---|---|---|
| simulation multi-agents | simulation multi-agents, logiciel de simulation multi-agents | Intentions de découverte et de choix réunies sur le pilier de compréhension, avec renvoi distinct vers les outils et l'offre LIVEX. |
| modélisation basée agents | modèle à base d'agents, agent-based modeling, agent based model | Terminologie conceptuelle et apprentissage sur la page méthode; le terme anglais est conservé dans ses usages de recherche. |
| simulation open source | logiciel ABM open source, agent based modeling software open source | Intention de choix d'outil séparée du guide méthodologique. Statut et licence devront être visibles. |
| déterminisme et reproductibilité | deterministic multi-agent simulation, reproducible agent-based simulation | Le déterminisme décrit une propriété d'exécution; la reproductibilité décrit la capacité à reconstituer des conditions et résultats comparables. Une page de preuve par langue, à ne pas fusionner avec le contenu général. |
| émergence et comportements collectifs | emergent behavior simulation, collective behavior simulation | L'explication du phénomène va sur la page existante émergence; ne pas la confondre avec l'apprentissage multi-agent des LLM. |
| alternatives et comparaison ABM | alternative à NetLogo, agent-based modeling software, ABM tools comparison | Comparatif général et page alternative à NetLogo restent deux intentions proches mais distinctes : panorama des outils contre demande explicite d'alternative à la marque. Éviter la répétition du même tableau complet. |
| systèmes complexes | complex systems simulation software | Requête large retenue seulement en soutien du pilier, pas comme page produit dédiée faute d'adéquation et de preuve suffisantes. |
| frameworks multi-agents | multi-agent simulation framework | Retenu avec qualificatif ABM et cible développeur pour éviter les frameworks d'orchestration LLM. |

### Vocabulaire utile au Marketing

- **Scientifiques et recherche :** « modèle à base d'agents », « systèmes complexes », « émergence », « protocole », « reproductibilité », « conditions d'exécution », « limites d'une simulation ». Objection à traiter : un résultat simulé ou un indicateur n'est pas à lui seul une preuve scientifique.
- **Développeurs :** « framework », « moteur de simulation », « règles explicites », « seed », « ordre d'exécution », « code source », « installation », « résultats observables ». Questions probables : qu'est-ce qui est déterministe, dans quelles conditions, et que faut-il installer ?
- **Grand public :** « comportement collectif », « émergence », « agents simulés », « comment des règles locales produisent un phénomène global ». Objection : « agent » ne signifie ni conscience ni assistant conversationnel.
- **Comparaison et confiance :** « alternative à NetLogo », « logiciel open source », « expérimental », « version publiée », « limites », « pour quel usage ? ». Ne pas promettre que LIVEX remplace les plateformes établies.
- **Anglais international :** préférer `agent-based modeling (ABM)`, `agent-based model`, `multi-agent simulation`, `emergent behavior`, `reproducible simulation` et `open-source ABM software` aux traductions littérales. Pour la désambiguïsation, employer `rule-based simulated agents` face à `LLM agents`.

## Clusters et priorisation

Une intention = une page cible. Le tableau décrit les pages piliers et satellites à privilégier; les variantes de même intention restent sur la même URL. FR et EN ne sont appariées que quand une page anglaise correspondante existe. Les cas sans page anglaise existante sont indiqués comme nouvelles pages, sans prétendre qu'elles sont déjà publiées.

| Vague / rang | Cluster et page pilier | Satellites rattachés | Valeur × gain / effort | Motif |
|---|---|---|---:|---|
| 1 / 1 | LIVEX, logiciel de simulation multi-agents déterministe : `/LIVEX/` et `/LIVEX/en/` | Marque + catégorie, open source, logiciel de simulation multi-agents | 5×4/1 = 20 | Page existante à fort enjeu de notoriété; précise la catégorie au nom de marque. Vérifier et aligner les faits de release. |
| 1 / 2 | Déterminisme de SYNE : `/LIVEX/technique/syne/` et `/LIVEX/en/technique/syne/` | moteur de simulation déterministe, deterministic multi-agent simulation, deterministic agent-based model | 5×4/2 = 10 | Angle différenciant précis, page existante et cible technique; publication des garanties conditionnée à des preuves vérifiables. |
| 1 / 3 | Comprendre la simulation multi-agents : `/LIVEX/comprendre/` et `/LIVEX/en/comprendre/` | simulation multi-agents, modèle à base d'agents, agent-based modeling, complex systems simulation | 5×3/2 = 7,5 | Pilier pédagogique utile aux trois publics; concurrence générique plus forte, donc cadrage LIVEX distinctif nécessaire. |
| 1 / 4 | Émergence et comportements collectifs : `/LIVEX/comprendre/emergence/` et `/LIVEX/en/comprendre/emergence/` | émergence systèmes complexes, emergent behavior simulation, collective behavior simulation | 4×4/2 = 8 | Page existante et angle grand public/scientifique pertinent; expliquer le phénomène avec exemple et limites. |
| 1 / 5 | ABM et agents LLM : désambiguïsation : `/LIVEX/comprendre/simulation-multi-agents-vs-agents-llm/` | agents simulés vs agents LLM; page EN proposée `NEW:/en/understanding/agent-based-modeling-vs-llm-agents/` | 4×5/1 = 20 | Contenu FR existant, répond directement à la confusion de SERP; une adaptation EN reste à créer. |
| 1 / 6 | Outils de modélisation basée agents : `/LIVEX/comparatifs/outils-abm/` | logiciel ABM open source; page EN proposée `NEW:/en/comparisons/abm-tools/` | 4×3/3 = 4 | Page FR existante à fort enjeu comparatif; version EN à créer, tableau à dater, sourcer et limiter aux fonctions vérifiées. |
| 1 / 7 | Alternative à NetLogo : `/LIVEX/comparatifs/netlogo-alternative/` | alternative à NetLogo, NetLogo alternatives for agent-based modeling | 4×3/2 = 6 | Page existante et intention commerciale explicite; gains rapides possibles si la comparaison factuelle est à jour. |
| 1 / 8 | Installer LIVEX : `/LIVEX/telecharger/` et `/LIVEX/en/telecharger/` | logiciel de simulation multi-agents à télécharger, download open-source ABM software | 5×3/2 = 7,5 | Parcours de conversion et forte valeur de marque; mentionner seulement les artefacts effectivement publiés. |
| 2 / 9 | Méthode et notions ABM : `/LIVEX/comprendre/glossaire/` et `/LIVEX/en/comprendre/glossaire/` | modélisation basée agents, agent-based modeling definition, agent-based model meaning | 4×3/3 = 4 | Renforce le pilier avec terminologie; éviter de concurrencer les pages d'introduction. |
| 2 / 10 | Reproductibilité des simulations : `NEW:/comprendre/reproductibilite-simulation/` et `NEW:/en/understanding/reproducible-simulation/` | reproductibilité simulation multi-agents, reproducible agent-based simulation, reproducible ABM | 5×3/4 = 3,75 | Sujet méthodologique à structurer; effort de preuve élevé et à engager uniquement avec protocole, version et sorties comparables. |
| 2 / 11 | Guide pour développeurs ABM : `NEW:/en/developers/agent-based-simulation-framework/` | multi-agent simulation framework, agent-based modeling framework for developers | 4×3/4 = 3 | Intention technique anglophone structurante, actuellement mal servie par la seule page EN généraliste. Vérifier API et statut avant rédaction. |
| 2 / 12 | Questions fréquentes sur LIVEX : `/LIVEX/faq/` et `/LIVEX/en/faq/` | what is LIVEX, what is an agent-based simulation, simulation software questions | 3×3/2 = 4,5 | Page utile aux objections, mais elle ne doit pas absorber les intentions des pages méthode, comparatif ou installation. |
| 3 / 13 | Cas d'usage ABM en systèmes complexes : `NEW:/comprendre/simulation-systemes-complexes/` et `NEW:/en/understanding/complex-systems-simulation/` | complex systems simulation software, simulation de systèmes complexes | 4×2/4 = 2 | Sujet large et concurrentiel, à produire après enrichissement d'exemples et validation des usages couverts. |
| 3 / 14 | Journal technique bilingue : `/LIVEX/actualites/` et `/LIVEX/en/actualites/` | LIVEX development, agent-based simulation project updates | 2×2/3 = 1,3 | Soutien de marque et fraîcheur éditoriale seulement; le journal EN est actuellement une page d'état, pas une traduction des articles. |

Les vagues indiquent l'ordre conseillé, pas une promesse de positionnement. La vague 1 couvre huit familles de pages et moins de quinze URL, en comptant les traductions existantes. La vague 2 structure la documentation et la méthode. La vague 3 porte les sujets plus coûteux ou larges.

## Priorités immédiates : top 10

1. Associer la marque LIVEX à « logiciel expérimental de simulation multi-agents déterministe » sur les pages d'accueil FR et EN.
2. Renforcer `/technique/syne/` et sa version EN autour de `simulation déterministe multi-agents`, avec les garanties et limites démontrables.
3. Faire de `/comprendre/` le pilier ABM, définir la méthode et distribuer les liens vers les pages satellites.
4. Cibler « émergence » et « comportements collectifs » sur une seule page par langue.
5. Garder la page de distinction agents simulés / agents LLM comme destination unique des requêtes de désambiguïsation; créer sa version EN avant de cibler cette intention en anglais.
6. Cibler le panorama des logiciels ABM uniquement sur `/comparatifs/outils-abm/` en FR; créer une page EN dédiée avant d'en faire la cible des requêtes anglophones.
7. Réserver la requête « alternative à NetLogo » à `/comparatifs/netlogo-alternative/`, avec date et sources par critère.
8. Relier les termes d'installation et de téléchargement aux pages de distribution, selon l'état effectif de la release.
9. Préparer un guide de reproductibilité seulement quand les scripts, versions, paramètres et résultats attendus peuvent être publiés.
10. Créer ultérieurement une page anglophone développeur ciblée sur les frameworks ABM si son contenu distinct et sa preuve produit sont prêts.

## Cannibalisation à surveiller

- `/comprendre/`, `/comparatifs/outils-abm/` et `/comparatifs/netlogo-alternative/` : séparer définition, panorama comparatif et alternative de marque. Ne pas réutiliser le même H1 ni la même cible primaire.
- `/technique/syne/` et la future page de reproductibilité : SYNE décrit le moteur et ses propriétés; le guide doit décrire un protocole réexécutable et les limites inter-environnements.
- `/comprendre/emergence/` et `/comprendre/simulation-multi-agents-vs-agents-llm/` : la première traite des comportements émergents, la seconde de la différence entre familles d'agents.
- Page d'accueil, `/comprendre/` et pages de téléchargement : marque et synthèse sur l'accueil, méthode dans comprendre, disponibilité réelle dans télécharger.
- Versions FR et EN : ne pas publier de `hreflang` réciproque vers des pages d'intention ou de contenu non équivalents. Le journal anglais actuel ne doit pas être traité comme traduction des billets français.

## Ce que je n'ai pas pu vérifier

- Volumes, tendance, difficulté SEO chiffrée, CPC, trafic, positions ou requêtes Search Console; aucun outil de données SEO n'est présent dans cette session.
- Variantes locales recherchées aux États-Unis au-delà de l'échantillon anglophone international; aucune donnée propre au marché US n'est disponible.
- Autocomplétion, questions associées et forums comme corpus reproductible; les expansions s'appuient sur le vocabulaire du brief, les documents de LIVEX et l'analyse qualitative SERP existante.
- URL et version du staging, version réellement publiée et cohérence de toutes les routes proposées avec l'hébergement.
- Preuves publiables suffisantes pour toute garantie de déterminisme ou de reproductibilité sur toutes plateformes, ainsi que disponibilité actuelle de chaque installateur.
- Priorité définitive entre français et anglais. Le français principal reste une hypothèse cohérente avec la stratégie de communication; l'anglais est ciblé là où des pages équivalentes sont disponibles.
