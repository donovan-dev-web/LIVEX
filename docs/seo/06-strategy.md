# Stratégie SEO LIVEX

> **Périmètre de ce run : vague 1 uniquement, 15 pages ou gabarits au maximum.** Les vagues 2 et 3 sont des orientations ultérieures et ne sont pas implémentées dans ce run. La vague 1 est détaillée dans [le plan de pages](07-page-plan.md).

**Date :** 22 novembre 2026  
**Base de décision :** brief, recherche marché et mots-clés, audit technique et synthèse dans `docs/seo/00` à `05`.  
**Niveau de mesure :** qualitatif. Aucun trafic, volume, classement ou gain n'est estimé comme un fait.

## 1. Objectifs SEO reliés aux objectifs du projet

L'objectif business prioritaire est de faire connaître LIVEX et d'aider les visiteurs à comprendre ce que le projet permet d'explorer. Le SEO doit donc associer la marque à sa catégorie, rendre la démarche technique vérifiable et guider chaque public vers une ressource utile.

| Objectif du projet | Contribution SEO | Indicateur à suivre après mise en place de la mesure |
|---|---|---|
| Visibilité et notoriété de LIVEX | Relier le nom à la simulation multi-agents déterministe, en français et en anglais. | Impressions et clics organiques par requête de marque, pays, langue et page dans Search Console. |
| Compréhension du projet | Expliquer l'ABM, l'émergence et la différence entre agents simulés à règles explicites et agents LLM. | Requêtes d'entrée, pages de destination, engagement utile et clics vers la documentation. |
| Crédibilité technique | Décrire SYNE, les mécanismes observables, les conditions, les preuves disponibles et les limites. | Impressions et clics des pages techniques, consultations de documentation et du dépôt. |
| Découverte et essai | Présenter la disponibilité réelle et conduire vers les instructions ou artefacts publiés. | Clics vers le dépôt, la documentation et les téléchargements, sans confondre clic et installation. |
| Visibilité internationale | Publier des pages anglaises équivalentes là où une intention et un contenu sont disponibles. | Impressions et clics par pays et langue, couverture d'indexation des URL canoniques. |

Search Console et Analytics ne sont pas accessibles à ce stade. Établir une référence après connexion et avant de fixer des objectifs chiffrés. Pour les actions sans mesure analytique, utiliser des comptages de clics agrégés et respectueux de la vie privée si un moyen de mesure est validé.

## 2. Positionnement éditorial et piliers

Positionner LIVEX comme un projet expérimental open source de simulation multi-agents, conçu pour observer comment des règles et interactions locales peuvent produire des comportements collectifs. Relier les pages à des preuves consultables, au statut de la version et aux limites. Ne pas promettre que LIVEX remplace les plateformes établies ou qu'une simulation constitue une preuve scientifique.

| Pilier | Question à résoudre | Page centrale | Soutien éditorial |
|---|---|---|---|
| LIVEX et simulation multi-agents | Qu'est-ce que LIVEX, à qui s'adresse-t-il et qu'est-ce qui est réellement disponible ? | Accueils FR et EN | Statut de la release, architecture, documentation, dépôt et téléchargement. |
| Méthode et émergence | Comment des agents simulés interagissent-ils et que signifie l'émergence ? | `/comprendre/` et `/comprendre/emergence/`, avec versions EN | Définitions progressives, exemple observé, hypothèses et limites d'interprétation. |
| Déterminisme et architecture | Que fait SYNE et sous quelles conditions son comportement est-il déterministe ? | `/technique/syne/` et équivalent EN | Mécanismes documentés, conditions d'exécution, références techniques et limites prouvées. |
| Choix d'outils ABM | Quel outil correspond à quel public et à quel besoin ? | `/comparatifs/outils-abm/`, `/comparatifs/netlogo-alternative/` | Critères datés et sourcés, maturité et limites de chaque outil, dont LIVEX. |
| Désambiguïsation des agents | Quelle différence entre ABM et agents LLM ? | `/comprendre/simulation-multi-agents-vs-agents-llm/` et adaptation EN | Vocabulaire stable : agents simulés à règles explicites, apprentissage multi-agent et agents LLM. |
| Installation et disponibilité | Quelle version puis-je obtenir et comment l'installer ? | `/telecharger/` et `/en/telecharger/` | Version publiée, installateur final, prérequis, notes de version et problèmes connus. |

Le ton reste professionnel, pédagogique, curieux et prudent. Distinguer capacité livrée, expérimentation, travaux en cours et intention. Les formulations anglaises sont adaptées à l'usage ABM international, elles ne sont pas des traductions littérales. Le contenu doit éviter le bourrage de mots-clés et les affirmations de supériorité non démontrées.

## 3. Architecture de l'information et URLs cibles

Conserver les routes françaises existantes et leur préfixe `/LIVEX/` en production. Les routes anglaises conservent `/en/`. Le plan fixe une page par intention : accueil pour la marque et l'offre, comprendre pour la définition, émergence pour le phénomène, comparatifs pour l'évaluation, SYNE pour la propriété technique, téléchargement pour la disponibilité.

La vague 1 comprend au plus 15 URL/pages : 13 pages existantes à optimiser ou aligner et 2 adaptations anglaises proposées en nouvelles pages. Les routes marquées `NEW` dans `07-page-plan.md` ne sont pas publiées avant rédaction, traduction et contrôle de parité. Ajouter des `hreflang` réciproques uniquement entre pages équivalentes réellement publiées; conserver leurs canonicals propres à chaque langue et `x-default` selon le gabarit actuel.

### Principes de maillage interne

- Depuis les deux accueils, proposer des liens descriptifs vers comprendre, SYNE, émergence, comparaison et téléchargement, dans l'ordre des besoins visiteurs.
- Depuis `/comprendre/`, relier vers l'exemple d'émergence, la désambiguïsation ABM/LLM et les pages techniques pertinentes.
- Depuis émergence et désambiguïsation, proposer un retour au pilier comprendre, puis vers SYNE ou un exemple seulement si le lien aide l'intention.
- Depuis SYNE, relier vers comprendre, documentation technique et téléchargement; ne pas laisser entendre qu'une propriété est garantie au-delà des conditions documentées.
- Depuis les comparatifs, relier vers critères de méthode, pages produits de chaque outil et téléchargement LIVEX. Sourcer les affirmations externes à proximité du tableau.
- Depuis le téléchargement, proposer la documentation de démarrage, les notes de version, le dépôt et une page de compréhension. Le CTA reflète uniquement les artefacts disponibles.
- Ajouter un fil d'Ariane visible aux pages profondes. Employer des ancres qui décrivent la destination et vérifier les liens après publication.

## 4. Plan technique prioritaire

Le gabarit Astro `BaseLayout` gère déjà title, description, canonical, Open Graph, Twitter, hreflang et JSON-LD; le sitemap est produit puis corrigé au post-build. Préserver ces mécanismes et concentrer le travail sur le contenu des métadonnées, l'indexabilité et la parité des pages.

1. **Prérequis de publication :** comparer branche et SHA déployés au build visé. L'audit du 22 novembre rapporte quatre 404 en production pour des routes présentes dans le build local, dont les deux pages comparatives et la page ABM/LLM. Rétablir les routes voulues, ou retirer du sitemap les routes qui ne seront pas publiées. Résoudre le cas de l'article du 15 novembre selon la politique éditoriale du journal, sans l'ajouter comme cible de cette vague.
2. **Découverte :** contrôler le sitemap public, ses URL canoniques et `lastmod`; faire annoncer le sitemap de projet par le robots.txt racine si celui-ci est administrable, sinon le soumettre dans Search Console quand l'accès sera disponible. Le robots.txt sous `/LIVEX/` ne remplace pas celui de l'origine GitHub Pages.
3. **Métadonnées :** un title unique par page, cible indicative de 30 à 60 caractères, intention au début et marque conforme au comportement du layout; une description unique, utile et orientée vers le bénéfice; un seul H1 aligné sur l'intention. Les propositions sont données dans `07-page-plan.md`.
4. **Internationalisation :** canonicals auto-référents dans la bonne langue; alternates réciproques seulement quand les deux pages existent et servent la même intention. Pas de page ou de traduction artificielle pour compléter le sitemap.
5. **Données structurées :** conserver les nœuds globaux existants s'ils décrivent les informations visibles. Utiliser `BreadcrumbList` seulement si le fil d'Ariane est visible. Réserver `SoftwareApplication` à une description et des attributs vérifiés; ne pas inventer notes, offres, prix ou avis. Aucune donnée structurée supplémentaire n'est nécessaire sur les pages explicatives.
6. **Performance et accessibilité :** conserver le rendu HTML statique et les optimisations Astro; vérifier dimensions, textes alternatifs utiles, poids de l'image principale et rendu mobile. Mesurer LCP, INP et CLS sur données terrain dès que disponibles; Lighthouse seul ne mesure pas INP.
7. **Contrôle éditorial :** avant publication, vérifier chaque fait contre la release et les artefacts réellement disponibles. Exécuter les contrôles de texte et liens du site avec une base de build cohérente, puis inspecter les URL publiées.

## 5. Vagues, effort et dépendances

L'effort est une estimation relative de préparation éditoriale/technique, sans durée promise. Les dépendances reflètent les risques de preuve et de publication décrits dans les recherches.

| Vague | Contenu visé | Effort relatif | Dépendances et condition de passage |
|---|---|---|---|
| **1, périmètre de ce run** | 15 pages au maximum : 13 URL existantes et 2 nouvelles pages EN. Accueils, SYNE, comprendre, émergence, clarification ABM/LLM, comparatif ABM, alternative à NetLogo, téléchargement. Détail ligne à ligne dans `07-page-plan.md`. | Moyen à élevé; l'effort se concentre sur les preuves de comparaison, déterminisme et disponibilité. | Confirmer la révision de production; déployer ou corriger les routes 404; valider les faits de release et les installateurs; obtenir des comparaisons sourcées; rédiger les deux pages EN; valider titles, liens, canonicals, sitemap et hreflang. Aucune page n'est implémentée par la présente étape stratégie. |
| **2, ultérieure, non implémentée ici** | Glossaire ABM, guide de reproductibilité FR/EN, guide développeur ABM EN, FAQ FR/EN. | Moyen à élevé. | Guide de reproductibilité conditionné à un protocole, des versions, paramètres et sorties comparables publiables; guide développeur conditionné à une API et un état produit confirmés; FAQ fondée sur questions récurrentes. |
| **3, ultérieure, non implémentée ici** | Guide des systèmes complexes FR/EN et soutien éditorial du journal bilingue si des traductions réelles existent. | Élevé pour le guide; moyen pour le journal. | Exemples et cas d'usage documentés; capacité éditoriale de traduction; pages EN distinctes réellement utiles; éviter la duplication et la confusion avec les pages de vague 1. |

## 6. Indicateurs de suivi

Ne pas fixer de seuil de trafic sans référence observée. Après activation de Search Console, établir une ligne de base par page, pays et langue, puis comparer des périodes cohérentes.

| Domaine | Mesure | Lecture attendue |
|---|---|---|
| Découverte | Impressions, clics, CTR et requêtes par page dans Search Console | Évolution de la visibilité de marque et des clusters; séparer France, États-Unis et autres pays. |
| Indexabilité | URL canoniques indexées, exclues, erreurs et sitemap | Repérer les routes 404, les nouvelles pages non découvertes, canonicals ou alternates incohérents. |
| Pertinence | Requêtes d'entrée, page de destination, CTR par intention | Identifier les titres à ajuster et les chevauchements entre pages. |
| Parcours | Clics vers documentation, dépôt, téléchargement et contribution | Mesurer une visite utile sans la confondre avec une adoption ou une installation. |
| Qualité technique | LCP, INP, CLS terrain si disponibles; Lighthouse comme mesure de laboratoire | Relier les écarts aux pages et appareils, avec prudence sur les petits échantillons. |
| Qualité éditoriale | Faits vérifiés, date/source des comparatifs, questions et retours reçus | Mettre à jour le contenu quand le produit ou les critères évoluent. |

À défaut d'accès aux données propriétaires, consigner la date des observations publiques et les contrôles techniques, sans extrapoler le trafic.

## 7. Risques et réponses

| Priorité | Risque | Réponse |
|---|---|---|
| Bloquant | Quatre URL ciblées par la recherche répondent 404 sur la production observée, malgré leur présence locale. | Contrôler la branche et le SHA publiés; corriger le déploiement et revalider 200, canonical et sitemap avant de juger la performance. |
| Important | Production, build local et sitemap ne sont pas alignés; le sitemap n'est pas déclaré au robots.txt racine de l'hôte. | Résoudre la publication, vérifier `lastmod`, soumettre le sitemap à Search Console si nécessaire. |
| Important | Aucune donnée Search Console, Analytics, volumes ou SERP localisées ne valide la priorité des requêtes. | Traiter les priorités comme un ordre de travail qualitatif; établir une référence avant les objectifs. |
| Important | Déterminisme, reproductibilité, comparaisons et téléchargements peuvent dépasser les preuves disponibles. | Faire valider chaque assertion par les mainteneurs contre la version et les artefacts publiés; ajouter conditions et limites. |
| Important | Deux routes EN de la vague 1 sont nouvelles et les SERP US n'ont pas été étudiées localement. | Rédiger comme contenu anglophone international; revue linguistique et mesure US avant d'en tirer des conclusions locales. |
| Important | L'intention ABM peut être confondue avec les agents LLM, et les pages de comparaison avec la page de compréhension. | Définir une intention et un H1 propres à chaque page; relier sans répéter le même contenu. |

## Références internes

- [Brief](00-brief.md), [analyse marché et SERP](02-market-serp.md), [mots-clés](03-keywords.md), [audit technique](04-technical-audit.md), [synthèse](05-research-synthesis.md) et [carte de mots-clés](keyword-map.csv).
- [Stratégie de communication du projet](../governance/LIVEX_Strategie_de_communication_v1.md), [stratégie de communication](../governance/LIVEX_Strategie_de_communication_v1.md), [référentiel SEO](../website/SEO.md).
- Constats de production et de marché datés du 22 novembre 2026 dans les rapports 02, 04 et 05. Le présent document ne les transforme pas en données de classement.
