# Spécification UX SEO de la vague 1

**Date :** 22 novembre 2026  
**Périmètre :** 15 pages de `docs/seo/07-page-plan.md`, français et anglais.  
**État de l'observation :** inspection des composants, pages Astro et tokens locaux. L'inspection visuelle demandée dans le navigateur aux largeurs 1280 px et 375 px n'a pas pu être faite : aucun Chrome AgentsRoom n'est connecté. Les comportements responsive ci-dessous sont donc des consignes à confronter au rendu sur staging avant intégration.

## 1. Principes et repères existants

La vague doit aider à comprendre le projet, ses preuves et ses limites, puis orienter vers la documentation, les versions et les pages pédagogiques. Garder un discours factuel et expérimental. Ne pas afficher comme preuve une capture illustrative ou une métrique sans source, ne pas assimiler les agents simulés aux agents LLM et ne pas transformer une simulation en validation scientifique.

La base visuelle actuelle est une grille éditoriale de laboratoire : fond papier `--bg` (`#f2f2ec`), surface `--sf` (`#fafaf6`), encre `--ink` (`#0a0e1a`), texte secondaire `--mu` (`#5a6070`), filets `--ln` (`#cfd0c6`), grille `--gr` (`#e3e4db`), cobalt `--co` (`#2432e8`), vermillon `--ve` (`#cc3209`), rayon `--r: 2px` et largeur de contenu `--w: 1180px`. Le thème sombre remplace ces couleurs par les valeurs de `tokens.css`; les composants doivent conserver les variables plutôt que fixer leurs propres couleurs.

Composants à réutiliser :

- `Header` et `Footer` pour navigation, langue et accès globaux. Les sous-menus restent activés au clic, clavier compris.
- `PageHeader` pour fil d'Ariane visible, repère de section, H1 et introduction. La page d'accueil garde son héros dédié.
- `HeroFigure` pour le schéma conceptuel des trois couches sur l'accueil. `SyneSchema` est le visuel technique de SYNE. Une illustration conceptuelle doit être légendée comme telle.
- `CardLink` pour le maillage par intention et les pages liées; `CtaBand` pour l'action de bas de page; `TableOfContents` pour les longs contenus (il apparaît après trois titres de section).
- `details.faq` natif avec `summary` et le style existant pour les questions-réponses. Les tableaux utilisent `table.tb` et son conteneur `.ov` déjà défilable.
- `StatusBadge` et les données `release.ts`, `claims.ts`, `components.ts` et `monograph.ts` quand l'état/version est affiché. Ne jamais recopier des nombres de statut dans le texte de la maquette.

Aucun nouveau composant visuel n'est requis. Les nouvelles routes anglaises reprennent les gabarits et les composants de leur équivalent de contenu. Les critères du comparatif et ses sources restent des données éditoriales propres à chaque langue, pas un nouveau système graphique.

## 2. Maquettes de parcours

```text
Accueil FR / EN
Header -> Héros [H1 + introduction + CTA principal + lien secondaire | schéma] -> statut publié
-> parcours par intention -> méthode et composants -> preuves et limites -> nouveautés datées
-> maillage thématique -> CTA final -> Footer

Page de contenu
Header -> PageHeader [fil d'Ariane, H1, introduction, CTA si prioritaire]
-> sommaire si contenu long -> sections H2/H3 -> preuve ou exemple -> FAQ native
-> cartes de suite -> CTA final -> Footer

Comparatif
Header -> PageHeader [fil, H1, introduction, méthodologie et date]
-> critères -> tableau comparatif accessible -> profils et limites -> FAQ
-> maillage vers explication / sources / téléchargement -> CTA final -> Footer

Téléchargement
Header -> PageHeader [fil, H1, statut réel, introduction, CTA vers artefact publié]
-> prérequis et procédure -> version et notes -> limites / support -> FAQ
-> documentation et dépôt -> Footer
```

À 1280 px, le contenu reste centré dans `--w`; les mises en page à deux colonnes (héros accueil, image et texte) conservent une largeur lisible pour le texte, idéalement 60 à 68 caractères par ligne. À 375 px, toutes les colonnes passent en une colonne, l'ordre de lecture reste H1, explication, action puis illustration, et les tableaux gardent leur propre défilement horizontal sans élargir la page.

## 3. Spécification par famille de pages

### A. Accueil FR `/` et EN `/en/`

**Ordre :** héros; bandeau d'état de publication; « par où commencer » (cartes par public ou intention); méthode et séparation SYNE / ECHOS / PRISM; exemples ou visuels réels légendés; limites et statut expérimental; actualités ou versions datées; CTA final.

**Premier écran :** H1 dans le bloc texte du héros, suivi d'une introduction courte qui nomme LIVEX, la simulation multi-agents et l'objectif d'étude des comportements collectifs. Afficher en premier un CTA « Comprendre la simulation multi-agents » ou son équivalent EN, puis un lien secondaire vers l'explication technique. Garder les badges de statut sous l'introduction et avant la longue série de liens. Le schéma `HeroFigure` reste en regard du texte à 1280 px; sous 821 px il passe après le texte et les CTA.

**Titres :** un seul H1; H2 pour le parcours, la méthode, les exemples, les limites et les actualités; H3 pour les cartes SYNE, ECHOS et PRISM. Aucune étape de titre n'est sautée.

**Liens et preuves :** logo vers l'accueil; liens de héros vers `/comprendre/` et `/technique/` avec routes localisées. Les cartes poussent vers émergence, SYNE et téléchargement quand celui-ci est confirmé. Montrer le statut et la version de la release depuis les données de site; dater les faits de tests et de couverture. Pas de FAQ longue sur le héros : 3 à 5 questions pratiques en fin de page si elles répondent à des questions non couvertes dans le texte. Chaque réponse renvoie vers la page qui développe le sujet.

**Médias et stabilité :** schéma inline `HeroFigure` au ratio intrinsèque 5:6 (viewBox 600 x 720), dans un cadre réservé avant rendu. Les captures ECHOS et PRISM gardent leur ratio source; prévoir 16:9 pour les captures larges, avec dimensions explicites. L'image principale est eager/prioritaire si elle est l'élément LCP; les médias plus bas sont lazy. Pas d'image décorative sans dimensions.

**Mobile et états :** réduire le titre à une largeur pleine et éviter badges sur plusieurs lignes de hauteur excessive; bouton principal pleine largeur si nécessaire, hauteur de cible au moins 44 px. Si une release ou preuve manque, afficher un état informatif « informations de publication à confirmer » et retirer le bouton de téléchargement. Toute défaillance d'image laisse le texte et le CTA utilisables.

### B. Pilier pédagogique FR `/comprendre/` et EN `/en/comprendre/`

**Ordre :** PageHeader; définition simple de l'ABM; déroulement d'un modèle à agents; distinction règles, moteur et représentation; exemple LIVEX; limites et distinction avec LLM; FAQ; cartes émergence, SYNE et comparatifs.

**Premier écran :** H1 dans `PageHeader`, introduction de 2 à 3 phrases qui définit la modélisation basée agents / agent-based modeling (ABM) et cadre ce que LIVEX permet d'observer. Un CTA textuel visible vers l'explication d'émergence ou la méthode, si l'élément `actions` du composant est présent; ne pas imposer un bandeau promotionnel au contenu pédagogique.

**Titres :** H2 définition, fonctionnement, application dans LIVEX, limites; H3 pour les étapes ou termes. Utiliser `TableOfContents` dès que trois sections sont présentes, puis des ancres uniques.

**Maillage et preuves :** fil Home/Accueil > Comprendre. Cartes réciproques vers émergence, distinction ABM/LLM, SYNE et panorama comparatif; liens descriptifs dans les paragraphes. Exemple explicitement identifié comme exemple du modèle. Ajouter une FAQ de 3 à 5 éléments en `details.faq` portant sur « Qu'est-ce qu'un agent ? », « Une simulation prédit-elle le réel ? », « ABM et agents LLM sont-ils identiques ? ». Réponses courtes, sourcées dans la page et liées vers les explications complètes.

**Médias et stabilité :** privilégier un schéma explicatif 16:9, ou un visuel `SyneSchema` si le contenu porte sur l'architecture. Réserver l'espace par `width`/`height` ou `aspect-ratio`; alt concis, vide pour décoration. Pas de capture de SYNE.

**Mobile et états :** sommaire repliable accessible au clavier; cartes en pile; schéma redimensionné à la largeur utile sans texte illisible. L'absence d'exemple publiable devient un encadré textuel plutôt qu'un emplacement vide. Erreurs de chargement de média n'empêchent pas la définition ni le maillage.

### C. Explication conceptuelle FR/EN

Pages : `/comprendre/emergence/`, `/en/comprendre/emergence/`, `/comprendre/simulation-multi-agents-vs-agents-llm/` et la nouvelle `/en/understanding/agent-based-modeling-vs-llm-agents/`.

**Ordre :** PageHeader; définition directe; mécanisme ou comparaison; exemple clairement qualifié; ce que le résultat ne démontre pas; FAQ; cartes de ressources suivantes. Pour ABM/LLM, utiliser une comparaison en deux colonnes sur grand écran (mécanisme, règles, variabilité, usage, limites), puis une pile ou un tableau défilable sur mobile. Pour émergence, suivre interaction locale, motif collectif, observation, interprétation et limites.

**Premier écran :** H1 propre à l'intention, puis introduction qui répond directement à la question en 2 ou 3 phrases. CTA vers le pilier pédagogique; second lien vers SYNE ou la méthode selon la page. Pour l'émergence, identifier les systèmes complexes naturellement dans le titre ou le chapô. Ne pas commencer avec une illustration qui repousse la réponse sous la ligne de flottaison.

**Titres :** H2 pour définition, fonctionnement/exemple, limites et FAQ; H3 pour les facteurs d'émergence ou les critères ABM/LLM. En ABM/LLM, chaque colonne a un H3 indépendant, sans faux titre visuel.

**Maillage et preuves :** fil d'Ariane localisé, cartes vers comprendre et SYNE, liens réciproques depuis le pilier. L'exemple d'émergence doit dire s'il est pédagogique ou issu d'un run documenté. FAQ accessible de 3 à 5 questions : différence entre émergence et apprentissage; agents simulés versus agents LLM; possibilité de prédire le monde réel; cas d'usage de chaque approche. Pas de réponse absolue ou de classement sans preuve.

**Garde de publication :** la route FR ABM/LLM est signalée 404 en production par l'audit. Garder le maillage, alternate et entrée sitemap désactivés tant qu'un contrôle ne confirme pas HTTP 200. La route EN est nouvelle; ne la lier ni ne la déclarer comme alternate avant création, revue et confirmation HTTP 200.

**Médias et stabilité :** schéma conceptuel de processus ou comparaison, ratio 16:9, dimensions explicites et légende indiquant « illustration conceptuelle » si nécessaire. Aucun espace réservé vide si le visuel n'est pas prêt.

**Mobile et états :** la comparaison devient deux panneaux empilés avec intitulés toujours visibles; ne pas exiger un balayage horizontal pour lire une différence. Les exemples ont une alternative textuelle équivalente. Si un run ou une preuve manque, retirer le chiffre et afficher la portée de ce qui reste documenté.

### D. Page technique SYNE FR `/technique/syne/` et EN `/en/technique/syne/`

**Ordre :** PageHeader; rôle et périmètre de SYNE; cycle de calcul avec `SyneSchema`; déterminisme, configuration et conditions de rejeu; contrat et traces; limites; FAQ; liens vers documentation, comprendre, téléchargement.

**Premier écran :** H1 ciblant la simulation déterministe multi-agents; chapô qui distingue le moteur de cognition, le monde physique et l'observabilité. CTA principal vers la documentation SYNE, secondaire vers les conditions/preuves ou le téléchargement selon la release. Ne pas promettre une reproductibilité entre environnements si elle n'est pas vérifiée.

**Titres :** H2 rôle, cycle, déterminisme, données observables et limites; H3 pour chaque étape du cycle ou chaque condition. Sommaire visible car la page est longue.

**Maillage et preuves :** fil Accueil > Technique > SYNE (liens de route dans le bon locale); références datées vers documentation, artefacts et mesures. Carte vers comprendre et télécharger. FAQ 3 à 5 items: sens du déterminisme, conditions du rejeu, différence entre SYNE et PRISM, portée d'une mesure. Les affirmations chiffrées se lient à leur preuve datée ou sont omises.

**Médias et stabilité :** `SyneSchema` comme SVG conceptuel, ratio 5:6 pour le schéma full et variante compact en contexte; réservation du cadre via dimensions ou ratio. Légende explicite. Éviter d'animer si `prefers-reduced-motion: reduce`; le mouvement ne doit pas porter seul une information.

**Mobile et états :** schéma compact ou scrollable seulement si les textes restent lisibles, avec une description textuelle; tableaux de versions dans `.ov` avec en-têtes et focus clavier. Si sources de version/contrat non à jour, présenter l'état comme non vérifié au lieu de conserver une valeur périmée.

### E. Comparatifs

Pages : `/comparatifs/outils-abm/`, nouvelle `/en/comparisons/abm-tools/` et `/comparatifs/netlogo-alternative/`.

**Ordre :** PageHeader avec date de révision visible; méthode et critères; tableau comparatif; profils ou détails sourcés; limites de comparaison et différences de maturité; FAQ; sources officielles; cartes vers comprendre, SYNE et téléchargement. La comparaison NetLogo traite la question dans son H1 et explique les cas où NetLogo est adapté, sans présenter LIVEX comme substitut équivalent.

**Premier écran :** H1 explicite; introduction qui cadre le périmètre, les critères et l'absence de classement; date de vérification visible. CTA discret vers le guide de choix ou la définition ABM, avant le tableau. Ne pas afficher une grille tronquée comme premier écran ni masquer les critères derrière une interaction.

**Titres :** H2 méthode, tableau, profils, limites, FAQ; H3 par outil ou groupe de critères. Une seule table de comparaison sémantique, avec `caption`, `<thead>`, `scope="col"` et en-têtes persistants seulement si cela reste accessible.

**Maillage et preuves :** fil Accueil > Comparatifs (anglais localisé). Chaque fait de licence, prix, langage, compatibilité ou capacité renvoie à sa source officielle avec date consultée. FAQ 4 à 6 questions sur critères, licences, différences de public, statut expérimental de LIVEX et date des données. Ne jamais inventer une notation ou un gagnant.

**Médias et stabilité :** pas d'image nécessaire au tableau; éventuel schéma de périmètre en 16:9 avec espace réservé fixe. Les logos de produits ne sont pas requis. Le texte des cellules ne dépend pas d'icônes ou de couleur.

**Mobile et états :** tableau dans `.ov`, focus clavier possible, indication visible qu'il peut défiler horizontalement et première colonne si nécessaire; ne pas réduire le texte à une taille illisible. Alternative en profils empilés si le test à 375 px rend le tableau inutilisable. Si une source est inaccessible ou obsolète, afficher « à vérifier » et ne pas tirer de conclusion de la cellule. Routes FR outils ABM et alternative NetLogo rapportées en 404: aucun lien interne, alternate ou inclusion sitemap avant HTTP 200. Route EN nouvelle: création et contrôle avant liens ou hreflang.

### F. Téléchargement FR `/telecharger/` et EN `/en/telecharger/`

**Ordre :** PageHeader; disponibilité et version publiées; bouton vers l'artefact public; prérequis et instructions pas à pas; notes de version et problèmes connus; limites de support; FAQ; liens vers documentation et dépôt.

**Premier écran :** H1 de téléchargement et introduction qui précise que seuls les fichiers effectivement publiés sont listés. Le statut/version et le CTA principal sont dans le premier écran, sous le chapô. Le libellé du CTA décrit le véritable fichier et la version; aucun bouton de téléchargement si l'artefact n'est pas public et vérifié. Lien secondaire vers le guide d'installation.

**Titres :** H2 version et fichiers, prérequis, installation, notes/limites et FAQ; H3 étapes numérotées. Langage de procédure direct, une action par étape.

**Maillage et preuves :** fil Accueil > Télécharger; liens vers release, guide de démarrage, dépôt et notes de version. FAQ 3 à 5 questions: plateforme, prérequis, installation, fichiers manquants, différence entre release et build de développement. Les réponses reprennent les informations de la release et n'exposent jamais l'installation de développement comme parcours public.

**Médias et stabilité :** capture facultative 16:9, seulement si elle montre le parcours réellement publié; dimensions fixées et alt utile. Aucun visuel décoratif nécessaire.

**Mobile et états :** action primaire pleine largeur, instructions en étapes courtes, code copiable et accessible, version clairement associée au bouton. État vide: « aucune release publique disponible » avec lien vers le dépôt et explication, sans faux CTA. État d'erreur de récupération: garder dernière version uniquement si elle est encore vérifiée, sinon afficher une erreur explicite et le lien officiel du dépôt; ne pas afficher un bouton mort.

## 4. Accessibilité et stabilité communes

- Un seul H1 visible par page, titres H2 puis H3 sans saut; le libellé du fil est une navigation nommée et la page courante porte `aria-current="page"`.
- Texte courant et actions respectent au minimum le contraste WCAG 2.2 AA: 4,5:1 pour le texte normal, 3:1 pour le grand texte et les éléments d'interface. Vérifier les thèmes clair et sombre, notamment `--mu`, `--co` et `--ve` sur leurs surfaces; ne pas transmettre un statut par couleur seule.
- Tout lien et bouton a un focus visible qui ne dépend pas du survol. L'ordre Tab suit l'ordre visuel/DOM; Escape conserve le comportement existant du menu. Cibles tactiles au moins 44 x 44 px visées pour menu, langue, accordéons et CTA.
- `details`/`summary` restent natifs et actionnables clavier; les réponses sont présentes dans le HTML rendu. Ne pas cacher du contenu indexable derrière une interface qui ne s'ouvre qu'au clic JavaScript.
- Les images porteuses d'information ont un alt descriptif, les ornements `alt=""`; chaque média réserve son espace avec dimensions ou `aspect-ratio`. Pas d'injection tardive de bandeau ou de police au-dessus de la ligne de flottaison. Le média LCP est prioritaire, les autres chargent paresseusement.
- Tous les états erreur et vide conservent un titre explicite, une explication et une route de secours vérifiée. Aucun lien ne pointe vers une route rapportée 404.

## 5. Ce que le développeur peut faire sans nouveau design

1. Appliquer le copy deck aux gabarits existants, conserver `PageHeader`, les fils d'Ariane et les données structurées visibles correspondantes.
2. Réordonner le contenu des pages existantes selon les familles ci-dessus, placer un CTA textuel utile près du chapô et harmoniser les titres H1/H2/H3.
3. Réutiliser `CardLink`, `CtaBand`, `TableOfContents`, `HeroFigure`, `SyneSchema`, `StatusBadge`, `.ov`, `table.tb` et `details.faq`; ne créer aucun nouveau composant esthétique.
4. Ajouter des FAQ natives courtes, des légendes, des liens de preuve et les états vide/erreur directement au gabarit Astro existant.
5. Fixer dimensions/ratio des images, alts, priorité de chargement de l'image LCP et lazy loading des images sous la ligne de flottaison.
6. Rendre les tableaux lisibles à 375 px sans débordement de page, avec défilement local et en-têtes sémantiques; empiler les colonnes des cartes sur mobile.
7. Vérifier contraste/focus dans les deux thèmes et agrandir les zones tactiles en conservant couleurs, typographies, grille, marges et rayons existants.
8. Créer le contenu des deux routes anglaises nouvelles en réutilisant les gabarits de compréhension et comparatif; publier ou mailler seulement après réponse HTTP 200 et validation des contenus/sources.
9. Garder toute route indiquée 404 hors du maillage, des alternates et du sitemap tant que son statut de production n'est pas résolu.

## 6. Écrans à vérifier dès que le navigateur de staging est disponible

1. Accueil FR à 1280 px puis 375 px : H1, CTA et schéma dans le premier écran; pas de saut de mise en page au chargement.
2. Accueil EN : mêmes repères, textes anglais sans débordement et sélecteur de langue cohérent.
3. SYNE FR et EN à 375 px : sommaire, schéma, tableaux de preuve, focus et lecture des limites.
4. Comparatif ABM et alternative NetLogo : ne vérifier les vues qu'après HTTP 200; table à 375 px, attribution des sources et version/date.
5. Comprendre, émergence et ABM/LLM : hiérarchie des réponses, comparaison mobile sans balayage forcé, accords FAQ au clavier.
6. Téléchargement FR/EN : vérifier l'état réel de release, présence du seul artefact public, CTA fonctionnel et états sans artefact.
7. Thèmes clair/sombre et menu mobile sur les familles représentatives; confirmer cibles tactiles, contraste, focus et absence de débordement horizontal.

Les routes `/comparatifs/outils-abm/`, `/comparatifs/netlogo-alternative/` et `/comprendre/simulation-multi-agents-vs-agents-llm/` restent bloquées à la publication tant que le HTTP 200 n'est pas constaté. Les nouvelles routes EN restent bloquées jusqu'à création et publication validées. Cette spécification décrit la mise en page et ne valide pas la disponibilité des claims, des sources ou des artefacts.
