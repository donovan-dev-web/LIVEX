# Audit technique SEO de LIVEX

**État audité :** 22 novembre 2026  
**URL publique contrôlée :** <https://donovan-dev-web.github.io/LIVEX/>  
**Nature :** état de production accessible, avant toute modification de ce chantier SEO. Le staging annoncé n'a pas d'URL propre dans `.seo-team.env`, qui pointe vers `http://localhost:4321/`.

## Résumé

Les pages accessibles en production sont servies en HTML statique lisible, avec titres, descriptions, canonicals absolus et données structurées sur les échantillons consultés. Les routes sans slash final sont redirigées en un seul 301 vers leur version HTTPS avec slash final. Les images examinées portent un texte alternatif et des dimensions.

Le principal défaut est un écart entre la version publiée et la version présente dans le dépôt : quatre routes existant dans le build local répondent 404 en production, dont les deux pages comparatives, la page de désambiguïsation ABM / agents LLM et un article daté du 15 novembre. Le journal public consulté s'arrête au 4 novembre. Les routes ne figurent pas dans le sitemap public.

## Constats par sévérité

| Sévérité | URL | Preuve observée | Correctif recommandé | Effort |
|---|---|---|---|---|
| **BLOQUANT** | [`/comparatifs/outils-abm/`](https://donovan-dev-web.github.io/LIVEX/comparatifs/outils-abm/), [`/comparatifs/netlogo-alternative/`](https://donovan-dev-web.github.io/LIVEX/comparatifs/netlogo-alternative/), [`/comprendre/simulation-multi-agents-vs-agents-llm/`](https://donovan-dev-web.github.io/LIVEX/comprendre/simulation-multi-agents-vs-agents-llm/), [`/actualites/etat-du-projet-15-novembre-2026/`](https://donovan-dev-web.github.io/LIVEX/actualites/etat-du-projet-15-novembre-2026/) | Les quatre URL répondent HTTP 404 en production. Les pages correspondantes existent dans `site/dist/` et sont listées dans le sitemap local, mais pas dans le sitemap public qui contient 94 URL. Le 404 empêche leur exploration et leur classement. | Publier le build issu de la révision courante, puis vérifier les réponses 200, canonicals et entrées du sitemap. Si certaines routes ne doivent pas être publiées, retirer leur statut de cible dans le plan de mots-clés. | Moyen |
| **IMPORTANT** | [`/actualites/`](https://donovan-dev-web.github.io/LIVEX/actualites/) et sitemap public | Le blog public affiche comme entrées les plus récentes des articles du 4 novembre. Le dépôt contient des articles du 15 novembre. Le `lastmod` public de l'accueil est également `2026-11-04`. Les URL des nouveaux articles retournent 404 en production. | Comparer le SHA déployé par GitHub Pages au commit attendu, puis synchroniser le déploiement. Contrôler les nouvelles dates `lastmod` après publication. | Moyen |
| **IMPORTANT** | `https://donovan-dev-web.github.io/robots.txt` et [`/LIVEX/robots.txt`](https://donovan-dev-web.github.io/LIVEX/robots.txt) | Le `robots.txt` à la racine de l'hôte autorise le crawl, mais annonce `https://donovan-dev-web.github.io/sitemap.xml`. Le fichier sous `/LIVEX/robots.txt` annonce bien `/LIVEX/sitemap.xml`, mais Google exige le fichier robots à la racine de l'hôte. Selon sa documentation, un robots.txt en sous-répertoire n'est pas valide comme fichier de contrôle du site. | Faire annoncer le sitemap LIVEX par le robots.txt racine de l'hôte si celui-ci est administrable, ou soumettre `https://donovan-dev-web.github.io/LIVEX/sitemap.xml` dans Search Console. L'accès Search Console est déclaré indisponible. | Moyen, dépend du contrôle de l'hôte |
| **IMPORTANT** | [`/comprendre/`](https://donovan-dev-web.github.io/LIVEX/comprendre/) | Le titre courant est « Comprendre LIVEX, méthode et limites » et le H1 « Une archive vivante d'un monde simulé ». Ni le titre ni le H1 ne nomment la simulation multi-agents, alors que le plan de mots-clés en fait la page pilier de cette intention. | Faire apparaître naturellement « simulation multi-agents » dans le titre, le H1 ou le chapô et expliciter l'intention pédagogique. Garder les comparatifs sur leurs pages dédiées. | Faible |
| **IMPORTANT** | Contrôle local `http://localhost:4321/` | Connexion refusée au port configuré. Le fichier d'instructions demandait `ensure-site.sh`, absent de l'installation; le script disponible est `ensure-site.mjs`. Le lancement de `seo-lint.mjs` sur sa cible configurée a donné **10 erreurs et 2 avertissements**, tous liés à l'indisponibilité du serveur local (`fetch-failed`, `robots-unreachable`, `sitemap-missing`). Ce chiffre ne mesure pas les défauts du site public. | Fournir une URL de staging joignable ou démarrer le site local selon la procédure AgentsRoom, puis relancer le lint sur une base racine adaptée. Le lint actuel ne sait pas auditer directement une base GitHub Pages avec préfixe `/LIVEX/`. | Moyen |
| **IMPORTANT** | Mobile 375 px, console navigateur, Lighthouse | Aucun navigateur Chrome n'était connecté. Pas de mesure Lighthouse contemporaine, de rendu mobile 375 px ni de lecture de console. Le rapport ne reprend donc pas les scores historiques du projet comme référence actuelle. La configuration CI prévoit trois passages Lighthouse et un seuil performance de 0,95, mais ne constitue pas une mesure de cette production. | Exécuter Lighthouse sur un build à jour et inspecter accueil, page technique et résultats à 375 px; relever console, LCP, TBT, CLS et les quatre scores. | Moyen |
| **MINEUR** | [`site/scripts/check-links.mjs`](../../site/scripts/check-links.mjs) et build local | `npm run check:links` annonce zéro lien manquant sur 93 fichiers HTML. Le script cherche les liens commençant par `/LIVEX/`, alors que le sitemap du build local utilise la base `http://localhost:4321/`. Il ignore ainsi les liens locaux commençant par `/` sans ce préfixe; le résultat vert n'est pas une preuve complète pour ce build. | Faire dériver la base du build ou contrôler toutes les URL locales après résolution contre les pages générées. Vérifier aussi l'accessibilité depuis l'accueil, pas seulement l'existence des fichiers. | Faible |

## Contrôles réalisés

### Indexation et redirections

- `https://donovan-dev-web.github.io/LIVEX/robots.txt` répond 200 en texte brut, autorise le crawl et annonce le sitemap de projet. Le fichier robots standard à l'origine de l'hôte ne bloque pas les URL LIVEX, mais ne référence pas son sitemap.
- `https://donovan-dev-web.github.io/LIVEX/sitemap.xml` répond 200 en XML et contient 94 entrées publiques. Le sitemap `sitemap-index.xml` n'existe pas; ce n'est pas une anomalie, car le sitemap utilisé est un `urlset` simple.
- Les URL contrôlées du sitemap et les pages types examinées utilisent HTTPS. Les pages consultées n'ont pas de `noindex` inattendu. La page 404 servie explicitement sur `/404.html` porte `noindex` et un canonical explicite; elle n'est pas dans le sitemap.
- Tests de redirection : HTTP vers HTTPS donne un 301 direct. `/comprendre` et `/technique/syne` donnent chacune un 301 direct vers l'URL avec slash final. Pas de chaîne observée sur ces trois cas.
- Les 8 pages types FR/EN consultées répondent 200, ont une balise `lang`, un canonical absolu auto-référent, un `<title>`, une description et un seul H1. Les titres et descriptions de cet échantillon sont distincts; les descriptions mesurent de 120 à 145 caractères.

### Internationalisation et données structurées

- Accueil FR et EN : canonicals propres à chaque langue et alternatives réciproques `fr`, `en`, `x-default` observées.
- SYNE FR et EN : alternatives réciproques observées. Article FR : `fr` et `x-default` seulement, cohérent avec l'absence de traduction anglaise.
- La page d'accueil contient quatre blocs JSON-LD dont les types sont `WebSite`, `Organization`, `Person` et `SoftwareApplication`. Le JSON de ces blocs est analysable; aucune note, revue ou offre fictive n'a été repérée dans l'échantillon. Un validateur Schema.org et le Rich Results Test n'ont pas été exécutés.

### Rendu, médias, liens et performance

- Le HTML reçu directement contient le texte principal, les titres, le fil d'Ariane et les liens. Le contenu éditorial est donc déjà présent dans la réponse HTML; le JavaScript sert notamment aux éléments interactifs comme la recherche et les menus.
- Sur les pages échantillonnées, aucune image n'était dépourvue d'attribut `alt` ou de dimensions `width` / `height`. Les polices sont auto-hébergées et préchargées sur l'accueil; le projet utilise Astro en génération statique.
- Le contrôle `npm run check:links` s'est terminé sans liens manquants sur 93 fichiers de build, avec la réserve de base décrite ci-dessus. La production n'a pas fait l'objet d'un crawl exhaustif des 94 URL; le contrôle des URL ci-dessus est un échantillon ciblé.
- Aucun score Lighthouse ou Core Web Vitals de terrain n'est disponible dans cet audit. L'accueil public répond avec 43 867 octets de HTML non compressé selon la mesure HTTP locale; cela ne permet pas d'inférer le LCP ou le poids total de page.

## Ligne de base avant modification

| Mesure | Résultat | Interprétation |
|---|---:|---|
| `seo-lint.mjs`, base locale `http://localhost:4321/` | **10 erreurs, 2 avertissements, 10 URL tentées** | 10 erreurs `fetch-failed` et deux avertissements d'accès robots/sitemap parce que le serveur configuré est arrêté. Ce n'est pas un score du site public. |
| `npm run check:links` sur le build local | **93 pages, 0 lien manquant signalé** | Résultat à relativiser: le vérificateur suppose le préfixe `/LIVEX/`, absent de la base du build local. |
| Lighthouse | **Non mesuré** | Pas de navigateur connecté et pas de build/staging local joignable au moment de l'audit. |
| Sitemap de production | **94 URL** | Les routes absentes du déploiement ne sont pas proposées par ce sitemap. |

**Hypothèses et limites :** l'URL fournie est traitée comme la production consultable; aucun staging distinct n'a été communiqué. Search Console et Analytics ne sont pas accessibles, donc couverture d'index, impressions, clics et Core Web Vitals de terrain restent inconnus. Le navigateur de l'utilisateur n'étant pas connecté, le rendu visuel à 375 px et les erreurs console ne sont pas attestés.

**Sources de référence :** inspection HTTP du site public et du sitemap le 22 novembre 2026; build local du checkout; [documentation Google sur l'emplacement et la portée de robots.txt](https://developers.google.com/crawling/docs/robots-txt/robots-txt-spec); [documentation Google sur les sitemaps](https://developers.google.com/search/docs/crawling-indexing/sitemaps/build-sitemap).
