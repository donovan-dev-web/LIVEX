# Décisions d'interface du Launcher — 18 décembre 2026

**Composant** : LIVEX (Launcher)
**Date** : 18 décembre 2026
**Statut** : décisions validées par Donovan le 18/12/2026.
**Portée** : refonte du parcours utilisateur, des écrans et de la mise en page du Launcher.
**Spécification** : [`USER_INTERFACE.md`](USER_INTERFACE.md).
**Audit d'origine** : [`../reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md`](../reviews/AUDIT-UI-UX-LAUNCHER-2026-12-18.md).

---

## 1. Décisions validées par Donovan le 18/12/2026

| # | Décision | Raison | Nature |
| :-- | :-- | :-- | :-- |
| 1 | **Une seule action « Nouveau run »**. Le déroulement (Borné · headless / Continu · visible) est un réglage du plan de run. Un run continu exige le viewer ; un run borné ne l'ouvre jamais. | Les deux usages partagent la même configuration, le même objet archivé et les mêmes règles de preuve. Deux entrées forcent à choisir avant de comprendre. | Structurelle, réversible |
| 2 | **Suppression des modes et profils historiques** : Console, Standard, Développement, Personnaliser, les profils et le code mort associé (`SelectedMode`, `Profiles`, `NavCampagnesId`). | Invisibles à l'écran, sans usage réel, ils doublonnent des champs désormais dans le plan ou dans le Panneau Système. | Réversible |
| 3 | **Deux vues, un tiroir, une fenêtre** : Bibliothèque, fiche Run, Panneau Système (tiroir), fenêtre « Plan de run », plus le viewer externe. | Navigation centrée sur l'objet run ; aucun écran ne porte plus un seul document ou un seul composant. | Structurelle |
| 4 | **Champs essentiels** : identité et sortie (nom, notes) ; population (agents, graine) ; monde (pack PRISM, graine du monde, couplage PRISM) ; déroulement (borné : runs, ticks par run, cadence ; continu : cadence maximale, reprise, sauvegarde). Tout le reste dans les sections repliables, avec recherche. | Ce sont les champs qui déterminent la reproductibilité et la forme du résultat. Les autres règlent le comportement et restent accessibles sans JSON. | Goût (affichage par défaut) |
| 5 | **Packs scellés, sans surcouche par run** : les paramètres du monde PRISM (`params.json`) restent dans le pack et scellés dans son empreinte. L'écran les affiche en lecture seule. | L'empreinte du contenu est la base de la preuve de reproductibilité. Une surcouche par run casserait cette preuve ou imposerait de recompiler un pack à chaque lancement. | Irréversible (touche la preuve) |
| 6 | **Tout run produit un `.livexp`**, y compris un run continu, scellé à l'arrêt du run. Les checkpoints restent à part et y sont référencés. | Règle « tout est observable et analysable » et bibliothèque unique : l'utilisateur ne doit pas avoir deux endroits distincts selon le déroulement. Impose un travail moteur (§2). | Irréversible (format d'archive) |
| 7 | **Reprendre activé seulement quand REV-12 est clos** et une fois la preuve bit-à-bit après arrêt complet et redémarrage faite. D'ici là, les checkpoints sont listés et la reprise est indisponible avec sa cause. | Une reprise non prouvée donnerait un résultat faussement reproductible. | Irréversible (preuve) |
| 8 | **Sauvegarde manuelle + automatique réglable** : par défaut toutes les 500 ticks, 3 conservés, checkpoint à l'arrêt. Intervalle et rétention réglables dans le plan, section Avancé. | Un checkpoint manuel seul se perd si l'on oublie ; les valeurs par défaut sont déjà celles de l'hôte PRISM. Les options doivent être exposées côté hôte. | Goût (valeurs par défaut) |
| 9 | **Chemins fixes posés par l'installateur** : racine des données, espace de travail, paquets, checkpoints, journaux. Affichés dans le Panneau Système avec « Ouvrir le dossier » ; export par copie. | Un seul emplacement par run garantit que la Bibliothèque retrouve tout et évite les archives éclatées. | Réversible |
| 10 | **Refus si le pack a changé à la reprise**, avec cause écrite : pack attendu, empreinte attendue, empreinte trouvée. Aucune conversion proposée. | Le moteur valide déjà l'empreinte ; une conversion silencieuse casserait la promesse de reprise identique. | Irréversible (règle de preuve) |
| 11 | **Charte conservée, structure refaite** : thème sombre or/graphite, typographie, pastilles avec libellé. Plus de barre latérale ni de colonne droite permanente ; barre de pile en bas. Passe esthétique fine après la fonction. | La charte est l'identité ; la structure suit l'usage. | Goût (charte) |

---

## 2. Manques moteur nommés

Ces manques sont hors du périmètre du lot 0 (documents). Ils conditionnent les lots suivants.

1. **Archiver un run continu** : la session viewer ne transmet aujourd'hui ni identifiant de run, ni `--export-stream`, ni `--run-id` à SYNE ; le Launcher ne sait archiver que les runs headless. Il faut produire le flux et les journaux, sceller un `.livexp` à l'arrêt, et raccorder l'ingestion du flux PRISM au cycle de run ECHOS.
2. **`--config` et `--prism-seed` transmis à SYNE en continu** : la session viewer ne passe ni l'un ni l'autre ; la graine SYNE retombe sur 1. Même mécanique que les campagnes (`RunEngineProfile.ConfigOverlay`).
3. **`--validate-config`** : pas de schéma public ; `SimulationOptionsValidator` ne tourne qu'au démarrage de SYNE. Il faut une commande de validation (code 0/2, erreurs par champ) utilisable par la fenêtre de configuration.
4. **Contrat « plan de run »** : format stable et versionné décrivant le déroulement, les champs SYNE et le monde PRISM ; résolution en surcouche SYNE et arguments sans ambiguïté (priorité entre `agents.initialCount` et `--prism-agents`, ordre graine / `--prism-seed`).
5. **Preuve REV-12** : preuve bit-à-bit après arrêt complet et redémarrage, y compris les états PRISM aujourd'hui non persistés (RNG, structures hors chantiers, `PERSISTENCE.md` §6).
6. **Liste des checkpoints + statut fiable de la sauvegarde** : aucun endpoint ni index commun (PRISM `world.sqlite`, SYNE `<id>.syne.json` + `<id>.pair.json`). Il faut identifiant, tick, date, type, pack et empreinte, et un résultat fiable de la sauvegarde manuelle (aujourd'hui 202 « en file », l'échec arrive plus tard).
7. **Options de sauvegarde automatique PRISM aujourd'hui en dur** : intervalle 500 ticks et rétention 3 dans l'hôte, seule `PRISM_CHECKPOINT_ON_STOP` est réglable. Exposer par CLI ou configuration hôte.
8. **Liste des packs et `contentHash`** : pas de liste des packs installés côté Launcher ; seule commande `prism-host --content-hash <dossier>`. Il faut un appel pour le sélecteur de packs et pour la vérification avant reprise.
9. **Identité de run à travers une reprise** : un run repris depuis un checkpoint doit rester le même run ou être déclaré « suite de … » avec parent. Aucune donnée de ce type n'existe aujourd'hui côté Launcher.
10. **Champs verrouillés en reprise** : le moteur utilise le snapshot ; les champs ignorés (population, graine, monde) doivent être verrouillés et affichés avec leur valeur d'origine dans le plan.

---

## 3. Lots, dans l'ordre

| Lot | Contenu | Vérification |
| :-- | :-- | :-- |
| **0 — Spécification datée** | Ce document, `USER_INTERFACE.md` réécrit, qualification de G6-08 et G6-09, dépôt du rapport d'audit. Aucun code. | Documents datés relus ; aucune ligne de code modifiée. |
| **1 — Contrat de configuration moteur** | `--validate-config` ; surcouche `--config` + `--prism-seed` en mode couplé ; règles de priorité écrites ; format de plan arrêté ; liste des packs et `contentHash`. | SYNE refuse un fichier invalide sans démarrer, avec erreurs par champ ; un run couplé court avec `--config` reflète la valeur modifiée ; deux runs avec le même `--prism-seed` donnent la même empreinte. |
| **2 — Reprise sûre (REV-12)** | Preuve après arrêt complet et redémarrage, y compris les états à persister ; options hôte d'intervalle et de rétention ; liste et statut des checkpoints ; résultat fiable de la sauvegarde manuelle ; identité de run à travers une reprise. | Test arrêt/redémarrage : mêmes empreintes, aucune commande rejouée ; la liste rend identifiant, tick, date, empreinte ; une sauvegarde échouée est signalée. |
| **3 — Un run continu est un run archivé** | Identifiant de run, flux et journaux pour la session viewer, paquet `.livexp` scellé à l'arrêt, ingestion ECHOS du flux PRISM, rapport produit. | Un run viewer court produit un paquet lisible par le Launcher ; le rapport ECHOS existe ; le paquet se relit sans le dossier de travail. |
| **4 — Modèle de plan et service de configuration (Launcher)** | Objet typé couvrant toutes les clés exposées ; validation via lot 1 ; sérialisation en surcouche et configuration résolue ; persistance et rechargement des plans ; verrouillage des champs en reprise. | Tests unitaires : défauts, bornes, erreurs par champ, aller-retour plan ; pour des entrées identiques à aujourd'hui, la configuration résolue est égale à l'actuelle. |
| **5 — Fenêtre « Plan de run »** | Déroulement, Essentiel/Tout, recherche, sections, validation au fil de la saisie, résumé résolu, Enregistrer / Lancer, configuration résolue consultable. | Tests de vue (ouverture, annulation, enregistrement, lancement, reprise verrouillée) ; contrôle visuel à 1280 × 720 ; aucun réglage exposé n'exige le JSON. |
| **6 — Coquille : Bibliothèque, fiche Run, barre de pile, Panneau Système** | Remplacement des neuf écrans ; filtres ; états vides et causes ; tiroir Système (pile, packs, chemins, journaux, documentation) ; suppression des modes, profils et écrans morts. | Tests de navigation et d'états ; contrôle visuel ; plus aucun ancien écran ni code mort dans le XAML et le ViewModel. |
| **7 — Exécution des deux déroulements** | Borné headless depuis le plan (politique d'échec, stratégie de graines) ; continu : démarrage de la pile, viewer, Play/Pause, cadence à chaud, Arrêter le run, Arrêter la session, verrouillage pendant l'exécution, reprise depuis checkpoint avec contrôle de pack. | Tests d'intégration sur stubs ; run réel court manuel ; après arrêt, aucun processus restant ; reprise avec pack différent refusée avec cause écrite. |
| **8 — Résultats et analyse** | Onglets Rapport, Configuration, Journaux, Checkpoints ; export ; fenêtre d'analyse native ; absence de rapport et absence d'ECHOS expliquées. | Rapport lu depuis le paquet, export identique à l'original ; rapport absent signalé avec sa cause ; réouverture d'un paquet archivé. |
| **9 — Finition et recette** | Causes sur chaque bouton désactivé ; confirmation de fermeture pendant un run ; deuxième instance ; version réelle en pied ; accessibilité ; recette datée et clôture de G6-08 et G6-09. | Matrice d'états vérifiée ; tests ciblés verts ; recette manuelle datée avec résultats observés. |
