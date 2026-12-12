# REV-65 — Preuve G6 : session viewer automatisée, avec captures

**Date** : 12 décembre 2026
**Composant** : PRISM (hôte, viewer), SYNE (pilote couplé), Launcher (outil de capture)
**Demande du propriétaire** : « lancer automatiquement une session avec le viewer pour valider la porte G6 », produire des captures avec l'outil de capture existant, pour la preuve **et** pour illustrer le site et la V2.
**Statut** : [VÉRIFIÉ — session exécutée une fois de bout en bout, relevé et images produits ; recette d'installation sur machine propre **non faite**, G6 reste ouverte]

---

## 1. La commande

```bash
python scripts/g6-viewer-session.py --duration 300 --ticks-per-second 20 --agents 100 \
    --out docs/reviews/G6-session-2026-12-12
```

Durée mesurée de bout en bout : **674 secondes**, dont **649,5 s** de viewer vivant (12:03:58Z → 12:15:12Z). Le script construit les trois binaires Release, démarre l'hôte PRISM, un viewer branché sur son flux, un pilote couplé SYNE, prend trois captures, arrête tout et écrit `proof.json`. Il rend 0 quand il n'y a ni erreur ni processus restant.

La durée demandée est un **plancher**, pas une promesse : `--duration 300 --ticks-per-second 20` demande 6 000 ticks, et le monde n'en tient que ~9,2 par seconde réelle sur cette machine. La session tient donc **dix minutes et demie de plus que les cinq minutes de G6**, ce qui est le sens de la consigne.

## 2. Ce que la session a produit

| Élément | Valeur lue dans `proof.json` |
| :-- | :-- |
| Départ / fin | `2026-12-12T12:03:58Z` / `2026-12-12T12:15:12Z` |
| Ticks demandés / accomplis | 6 000 / **6 000** (`6000/6000 ticks OK`), dernier tick `5999` |
| Agents | 100, **100/100 esprits** incarnés |
| Couplage effectif | **600 000 observations positionnées**, **67 988 déplacements** |
| Empreinte couplée | **`c81aa20f772b156c`** |
| `contentHash` du pack | `603EBB241CDED4271F72507563708A5036EC1343E29CC61B0F3C8510B16EE9E1` |
| Résolution du viewer | **1280 × 800** (taille de la zone de rendu, lue dans l'en-tête PNG des trois captures) |
| Erreurs | aucune (`errors: []`) |
| Processus restants | aucun (`leftoverProcesses: []`), pilote sorti avec le code 0 |
| Captures | 3, chacune avec sa taille, son SHA-256, son tick et sa commande |

**Reproductibilité observée** : la session de 11:40Z, interrompue pour corriger la capture, avait produit la **même empreinte couplée** `c81aa20f772b156c` avec la même graine, le même nombre d'agents et le même nombre de ticks. Deux exécutions, une empreinte.

## 3. Ce que cette preuve prouve, et ce qu'elle ne prouve pas

**Elle prouve** que la chaîne tourne : l'hôte prépare le pack, publie son flux de lecture, le viewer s'y branche et rend le monde pendant plus de dix minutes sans s'arrêter, SYNE incarne 100 agents et termine ses 6 000 ticks, l'empreinte est stable d'une exécution à l'autre, et l'arrêt ne laisse aucun processus. Les trois images sortent du flux réel, pas d'un monde d'aperçu : le panneau du viewer affiche `MODE: LIVE CLIENT`, la graine, la taille du monde, le tick et le nombre d'agents.

**Elle ne prouve pas** :

1. **La recette d'installation sur machine propre**, qui est le critère écrit de G6. Rien ici n'installe quoi que ce soit : les binaires sont construits dans l'arbre de travail. **G6 reste ouverte.**
2. **Un lancement par le Launcher.** La session est pilotée par le script, pas par le profil `immersion-v2` du Launcher ; le Launcher n'a pas été ouvert.
3. **L'ingestion ECHOS**, que le critère de G6 nomme aussi. Aucun ECHOS n'est lancé ici.
4. **Un usage réel par une personne** : pas de clic, pas de caméra bougée, pas de capture par `F12`. Les images viennent de clients de capture courts branchés sur le même flux.
5. **La performance** : la cadence mesurée (~9,2 ticks/s) n'est pas une mesure de budget, et n'a pas été comparée aux budgets de G1.

## 4. Les captures

Elles sont dans `docs/reviews/G6-session-2026-12-12/`, avec une note par image dans `LISEZ-MOI.md`. Toutes produites par l'option **déjà présente** `--screenshot` du viewer, avec le déclencheur `--screenshot-when-tick` ajouté pour cette preuve (voir § 5).

| Fichier | Tick | Ce qu'on voit |
| :-- | :-- | :-- |
| `capture-01-tick-00215.png` | 215 | Monde au jour 0, 10:38, plein soleil ; bande de sable et d'arbres ; `HASH: 0FD89B7C7893E2CF` ; 100 agents. |
| `capture-02-tick-03209.png` | 3 209 | Jour 6, 16:20, soleil bas ; agents dispersés sur le sable ; `HASH: 7B802A73F9D22D18`. |
| `capture-03-tick-05969.png` | 5 969 | Jour 12, hiver, 10:23 ; agents toujours 100 ; `HASH: UNAVAILABLE` (le checksum tombe tous les 100 ticks, le prochain est 5 999). |
| `launcher-analyse-ensemble.png` | — | Écran « Comportements » de la fenêtre d'analyse du Launcher. |
| `launcher-analyse-agents.png` | — | Écran « Entités » : fiche d'entité. |
| `launcher-analyse-monde.png` | — | Écran « Monde observé » : maillage, gisements, réserves, relecture. |

Les trois images du Launcher viennent de `launcher/tools/UiScreenshot`, qui rend la fenêtre en headless et l'alimente avec une **source mémoire** : le run affiché est `EXP-A-RUN-0001` et son monde « 250x250 » est une donnée de démonstration. **Ce sont des illustrations d'interface, pas des preuves de session.** La note le dit image par image.

## 5. Ce que l'outillage existant a révélé

Quatre défauts trouvés en produisant la preuve, tous corrigés dans le même passage.

1. **`--screenshot` capturait avant que le flux n'arrive.** Le déclencheur était un nombre d'images : trois images, soit ~50 ms, alors que le premier instantané complet d'un monde 256 × 256 met plusieurs secondes. Résultat : l'image montrait le **monde d'aperçu** (`SEED: 12345`, `96x96`, `STATUS: CONNECTED`) et non la session. Nouveau déclencheur `--screenshot-when-tick <n>`, et les deux conditions sont maintenant **exigées ensemble** (images rendues *et* tick atteint). Un nombre d'images reste nécessaire : le maillage du terrain est incrémental (quatre régions par image), et une capture trop tôt ne montre qu'une bande du monde.
2. **Un viewer qui se branche en cours de run affichait `AGENTS: 0`.** L'instantané publié à l'abonnement ne portait ni `agents` ni `groundItems` ; les agents n'arrivaient qu'à la révision suivante du cycle de vie, qui peut ne jamais venir. L'instantané les porte maintenant. Sans ce correctif, la preuve aurait montré une session vide.
3. **L'outil de capture du Launcher ne compilait plus.** `launcher/tools/UiScreenshot` n'implémentait pas les six méthodes PRISM de `IOrchestrationFacade`, et le projet n'était **pas dans la solution** : il était cassé depuis leur ajout, sans que rien ne le dise. Les six méthodes sont implémentées et le projet entre dans `launcher/Launcher.sln`.
4. **La caméra de départ visait une altitude fixe (`z = 30`).** Sur un monde 256 × 256, ce point tombe sous le relief : la caméra s'ouvrait dans la roche, face à une paroi. Elle vise maintenant la surface du centre du monde, avec une inclinaison plus haute.

Deux autres choses à savoir pour qui réutilisera ce chemin :

- **Le script décale ses captures vers le jour du monde** (jour de 480 ticks, ~20 ticks par heure) : une image de nuit est honnête mais illisible. Les trois captures tombent donc à 10:38, 16:20 et 10:23.
- **Le nombre d'images de stabilisation (300) est une constante de temps, pas une mesure** : sur une machine plus lente, il faudra l'augmenter. C'est écrit dans le script.

## 6. Vérification qui traînait : le site

Le site n'avait jamais été compilé depuis le retrait Unreal. `site/node_modules` était absent.

```bash
cd site && npm install && npm run build
```

`npm install` a ajouté **284 paquets** en une minute ; `npm run build` rend **0**. Sorties : 2 langues (fr, en), **93 pages indexées**, sitemap de **94 URL** avec `lastmod`. Le bandeau de retrait daté se rend : par exemple `dist/actualites/architecture-trois-modules-complementaires/index.html` contient « Unreal et son plugin PRISM-LDK — a été retiré du projet le 12 décembre 2026 ». **Aucune régression du retrait Unreal côté site.**

## 7. Contrôles

| Contrôle | Résultat |
| :-- | :-- |
| Suite PRISM | 588 réussis, 0 échec (après modification de l'instantané de flux et de la caméra) |
| Suite SYNE | 879 réussis, 0 échec |
| Tests du Launcher | 238 réussis, 0 échec |
| Préflight installateur | `PREFLIGHT_OK`, `manifest: 7 composants` |
| Build du site | 0, 93 pages, 94 URL au sitemap |
| Garde-fou doc | code 0 |

## 8. Ce qui reste ouvert

1. **La recette d'installation sur machine propre** : critère écrit de G6, non faite. C'est elle qui ferme la porte, pas cette preuve.
2. **L'ingestion ECHOS** pendant la session : à ajouter au script si le propriétaire veut la preuve G6 complète en une commande.
3. **Un lancement piloté par le Launcher** (`immersion-v2`) : ce serait la preuve « usage réel », et elle demanderait une automatisation de l'interface.
4. **Le checksum absent de la capture 3** : cosmétique ; il suffirait de viser un tick multiple de 100 pour l'avoir. Non fait pour ne pas retoucher une image après coup.
