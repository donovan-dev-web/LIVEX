# Journal d'implémentation SEO LIVEX

**Date :** 22 novembre 2026  
**Périmètre :** vague 1, 15 pages cibles, Astro statique.

## Fichiers modifiés par page ou gabarit

| Page ou gabarit | Fichiers | Mise en œuvre |
|---|---|---|
| Accueil FR et EN | `site/src/pages/index.astro`, `site/src/pages/en/index.astro` | Titles, descriptions, H1 et intro du deck; CTA principal vers la compréhension ABM; schémas et JSON-LD déjà présents conservés. |
| SYNE FR et EN | `site/src/pages/technique/syne.astro`, `site/src/pages/en/technique/syne.astro` | Titles, descriptions, H1 et introduction alignés au deck; bannière de traduction automatique retirée de la page anglaise éditorialisée. |
| Pilier comprendre FR et EN | `site/src/pages/comprendre/index.astro`, `site/src/pages/en/comprendre/index.astro` | Titles, descriptions, H1 et chapôs alignés au deck; liens vers émergence, ABM/LLM EN et comparatif EN renforcés. |
| Émergence FR et EN | `site/src/pages/comprendre/emergence.astro`, `site/src/pages/en/comprendre/emergence.astro` | Titles, descriptions, H1 et introductions alignés au deck; alternates FR/EN explicites; notice de traduction automatique retirée. |
| Distinction ABM/LLM FR et EN | `site/src/pages/comprendre/simulation-multi-agents-vs-agents-llm.astro`, `site/src/pages/en/understanding/agent-based-modeling-vs-llm-agents.astro` | Métadonnées, H1 et copie anglaise intégrés; page EN créée; alternates réciproques; article français conserve son JSON-LD réel. |
| Comparatif ABM FR et EN | `site/src/pages/comparatifs/outils-abm.astro`, `site/src/pages/en/comparisons/abm-tools.astro` | Métadonnées, H1, alternates réciproques; page EN créée avec tableau accessible, sources officielles et `ItemList` issue des outils affichés. |
| Alternative NetLogo FR | `site/src/pages/comparatifs/netlogo-alternative.astro` | Description et H1 alignés au deck; aucune traduction fictive déclarée. |
| Téléchargement FR et EN | `site/src/pages/telecharger/index.astro`, `site/src/pages/en/telecharger/index.astro` | Métadonnées, H1 et chapô anglais alignés; CTA de release vers les fichiers publiés; les actions ne présentent plus l'installation depuis les sources comme téléchargement public. |
| Gabarit de fil d'Ariane | `site/src/components/PageHeader.astro` | JSON-LD `BreadcrumbList` conservé en cohérence avec les libellés visibles; le gabarit existant demeure la source commune. |
| Journal de version | `CHANGELOG.md` | Entrée dans `[Unreleased]` pour les changements du site. |
| Nouvelle route de comparaison EN | `site/src/pages/en/comparisons/abm-tools.astro` | Tableau sémantique avec caption, en-têtes de colonnes, liens officiels et revue datée. |
| Nouvelle route ABM/LLM EN | `site/src/pages/en/understanding/agent-based-modeling-vs-llm-agents.astro` | Contenu pédagogique, liens internes localisés et fil d'Ariane visibles. |

Les titles, descriptions, canonical, Open Graph, Twitter Card, `robots`, `lang`, `hreflang` et `x-default` sont rendus par `BaseLayout`. Les blocs `WebSite`, `Organization` et `Person` viennent des données du site; `SoftwareApplication`, `Article`, `ItemList` et `BreadcrumbList` restent construits depuis les données visibles ou les propriétés réelles des pages. `robots.txt` référence déjà le sitemap et permet le crawl.

## Décisions

- Réutiliser les layouts et composants Astro en place, sans dépendance ni composant visuel ajouté.
- Déclarer les alternates uniquement pour des pages correspondant réellement entre FR et EN. L'alternative NetLogo reste sans alternate anglais.
- Les trois routes signalées 404 dans l'audit existent dans le source de cette branche. Leur sitemap et leurs liens pourront répondre en 200 après construction et publication de cette version.
- Les pages anglaises nouvelles portent leurs contenus sous les routes définies dans le plan. Leur inclusion sitemap vient de la génération statique Astro.
- Les éléments de release affichés restent issus de `site/src/data/release.ts`; le CTA public des pages de téléchargement mène aux Releases officielles.
- Les occurrences de tiret cadratin ont été retirées des quinze pages cibles modifiées.

## Écarts et points restant à confirmer

- Les corps déjà détaillés des pages existantes ont été conservés pour préserver leurs preuves et gabarits; le copy deck est intégré aux métadonnées, introductions et nouveaux contenus, mais toutes ses propositions de paragraphes ne remplacent pas le texte historique de chaque page.
- Le titre du comparatif anglais reprend la formulation du deck sur les outils open source, tandis que sa liste visible inclut aussi AnyLogic comme référence commerciale. Cette incohérence éditoriale doit être arbitrée avant publication.
- Les sources comparatives sont liées depuis le tableau, mais les licences, versions, prix et plateformes doivent rester vérifiés par page au moment de la publication. La page publique porte une date de revue au 22 novembre 2026.
- La page publique d'installation existante décrit encore un environnement de développement. Les pages de téléchargement ne la promeuvent plus; la navigation générale vers cette page relève d'une passe hors des quinze URL de cette vague.
- Les allégations de rejeu déterministe et les preuves de release restent à confirmer par les mainteneurs et à actualiser contre les artefacts publics.
- Le build doit confirmer le sitemap, les canoniques, les alternates, l'unicité des titles/descriptions et les deux routes EN nouvellement générées. Les contrôles visuels du navigateur de staging n'ont pas encore été faits.

## Reprise après revue croisée, cycle 2

- **Bloquant de syntaxe** (`site/src/pages/en/understanding/agent-based-modeling-vs-llm-agents.astro`) : le `lead` est maintenant passé comme expression Astro, ce qui permet les guillemets internes sans fermer la valeur de l'attribut.
- **Bloquant de mapping** (`docs/seo/keyword-map.csv`, ligne 7) : la destination de `open source agent based modeling software` est alignée sur `https://donovan-dev-web.github.io/LIVEX/en/comparisons/abm-tools/`, conformément au plan, au deck et à la route créée.
- **Important hreflang** (`site/src/pages/en/comprendre/emergence.astro`) : l'override d'alternates redondant est supprimé. Le chemin localisé partagé est déduit par `BaseLayout`; le HTML servi a été contrôlé et expose FR vers `/comprendre/emergence/`, EN vers `/en/comprendre/emergence/` et `x-default` vers FR.
- **Porte build** : `npm ci` a restauré les dépendances verrouillées dans `site/` pour l'environnement Windows, sans changement du manifeste ni du lockfile. `gate-build.mjs` exécuté depuis `site/` a réussi; `npm run check:links` et `npm run check:text` passent sur 95 pages.
- **Artefact rendu** : `site/dist/` a été régénéré depuis les sources courantes et sert actuellement via la commande projet « Site preview » à `http://localhost:4321/LIVEX/`. Les 15 URL de vague 1 répondent en 200 avec un H1 chacune; sitemap et robots.txt répondent en 200 et le sitemap est référencé.
- **Validation visuelle différée par choix utilisateur** : Chrome AgentsRoom reste absent et aucune URL de staging n'est fournie. L'utilisateur a choisi de rester sur le contrôle local. Les vues 375, 768 et 1280 px, clavier, contrastes et CLS ne sont pas observés dans cette passe; le preview local reste accessible pour une revue ultérieure.
- **Limite d'équipe** : l'envoi à `04b-mots-cles` pour traiter son fichier propriétaire a été refusé par le graphe (« no edge »). Le Dev a aligné la ligne 7 du mapping à la demande de la revue croisée et documente l'impossibilité d'obtenir une confirmation du propriétaire dans ce run.

## Reprise après revue croisée, cycle 3

- **Comparatif EN** (`site/src/pages/en/comparisons/abm-tools.astro`) : le title, le H1 et `ItemList.name` décrivent maintenant un comparatif général d'outils de modélisation basée agents. Le tableau conserve AnyLogic comme référence commerciale, avec cette qualification visible. Le HTML local rendu confirme le même périmètre entre titre, H1, ItemList de 7 outils et tableau.
- **Écart au deck** (`docs/seo/08-copy-deck.md`) : son title/H1 proposent encore un comparatif d'outils « open-source » alors que le tableau inclut un repère commercial. Le code évite l'affirmation inexacte; le fichier Marketing reste à harmoniser par son propriétaire.
- **Dette au plan** (`docs/seo/07-page-plan.md:17-18,29`) : le plan conserve des anciens titles pour SYNE FR/EN et le téléchargement EN. Les pages et le deck utilisent les propositions récentes. Je ne modifie pas le fichier du propriétaire Stratégie; lui demander d'aligner ces lignes dans sa passe documentaire.
- **Validation UX** : toujours non effectuée visuellement. L'utilisateur a choisi le contrôle local; aucun Chrome pilotable ni URL staging n'a été fourni. La preview locale demeure active et sert le HTML actuel; la revue 375/768/1280 px reste à faire plus tard.
- **Contrôles après changement** : `gate-build.mjs` OK depuis `site/`; `check:links` et `check:text` réussissent sur 95 pages. Le comparatif EN répond en 200, le sitemap inclut son URL, et le JSON-LD ItemList annonce les 7 entrées visibles.
