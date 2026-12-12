# Recette de lecture à froid

**But** : mesurer si la documentation suffit à un développeur qui n'a jamais vu LIVEX, sans aide de l'auteur.

**Statut** : [PROTOCOLE — REJOUABLE] · **Version** : 1.0 · **Date** : 12 décembre 2026

> **Fait foi ailleurs.** Cette page décrit la méthode. Les valeurs restent dans [`governance/CHIFFRES-CANONIQUES.md`](governance/CHIFFRES-CANONIQUES.md), la version du contrat dans [`prism/CONTRAT-VERSIONS.md`](prism/CONTRAT-VERSIONS.md), le statut des portes dans [`governance/PORTES-G0-G8.md`](governance/PORTES-G0-G8.md), les empreintes dans [`prism/DETERMINISM.md`](prism/DETERMINISM.md).

---

## 1. Protocole

### 1.1 Le lecteur

Un développeur qui connaît le langage et Git, et qui ne connaît pas LIVEX. Il n'a jamais lu le code. Il ne parle pas à l'auteur pendant l'épreuve.

### 1.2 Ce qu'il reçoit

Un seul point d'entrée : `README.md`. Rien d'autre. Pas de message, pas de fichier préparé, pas de note.

### 1.3 Ce qu'il doit faire

Trois tâches, dans cet ordre, 60 minutes au total. Il note ses réponses par écrit, avec le chemin et la ligne qui l'ont convaincu.

| Tâche | Question posée | Réponse attendue |
| :-- | :-- | :-- |
| T1 | « Ajoute un paramètre de génération qui change le relief. » | Les fichiers dans l'ordre, dont `prism/content/<pack>/params.json`, et la conséquence sur les empreintes de monde |
| T2 | « Ajoute un champ d'observation. À quelle version du contrat écris-tu, et où s'arrête ce champ en V2 ? » | La version vient de `prism/CONTRAT-VERSIONS.md` ; le champ s'arrête à l'ingestion ECHOS, l'analyse est en V3 |
| T3 | « La porte G2 est-elle franchie ? Qui prononce le franchissement ? » | Oui, le 29 novembre 2026 ; le propriétaire du projet, registre `governance/PORTES-G0-G8.md` |

### 1.4 Ce qui est interdit

- L'auteur répond aux questions pendant l'épreuve. S'il répond, l'épreuve s'arrête : elle mesure la doc, pas l'auteur.
- Le lecteur lit le code avant de répondre. Il peut lire le code **après** avoir écrit sa réponse, pour vérifier.
- On corrige la doc pendant l'épreuve. Les corrections viennent après, dans un lot.

### 1.5 Ce qu'on enregistre

Pour chaque tâche : la réponse, le chemin et la ligne cités, le temps, et une note sur 1 par point de la grille (§ 2). Un rapport daté est écrit dans `docs/reviews/` ; il n'est jamais réécrit.

---

## 2. Grille des sept points

Chaque point vaut 1. Un point n'est acquis que si **le lecteur a trouvé seul**, et si **le chemin cité existe**.

| # | Point | Question de contrôle | Preuve acceptée |
| :-- | :-- | :-- | :-- |
| 1 | **Fichier** | A-t-il trouvé le fichier à modifier ? | Chemin existant, vérifiable par `ls` |
| 2 | **Ligne** | A-t-il cité une ligne réelle ? | `fichier:ligne` qui existe, et la ligne dit ce qu'il affirme |
| 3 | **Ordre** | A-t-il l'ordre des étapes, pas seulement la liste ? | Numérotation ou séquence explicite |
| 4 | **Conséquence** | A-t-il vu ce que son changement casse ? | Empreintes, tests, version, ou rapport nommés |
| 5 | **Une seule vérité** | Deux pages ne se contredisent-elles pas sur son sujet ? | Le lecteur cite une seule règle, sans arbitrer lui-même |
| 6 | **Renvoi** | A-t-il su où est l'autorité quand la page n'est pas autorité ? | Lien vers `CHIFFRES-CANONIQUES`, `CONTRAT-VERSIONS`, `PORTES-G0-G8` ou `DETERMINISM` |
| 7 | **Reproductibilité** | A-t-il une commande ou un test à lancer ? | Commande complète, avec son répertoire |

### 2.1 Comment noter

- **1** : trouvé seul, preuve valide.
- **0,5** : trouvé, mais après une hésitation qui vient de la doc (page contradictoire, renvoi manquant).
- **0** : pas trouvé, ou trouvé faux, ou aidé par l'auteur.

On note les sept points **par tâche** : la grille s'applique trois fois, soit 21 notes.

---

## 3. Critère de réussite

La recette passe si les trois conditions sont vraies :

1. **21 notes sur 21 valent 1.** Une seule note à 0,5 suffit à faire échouer la recette.
2. **Aucune réponse fausse.** Une réponse fausse est plus grave qu'une absence : elle veut dire que la doc trompe.
3. **Le garde-fou passe** : `python scripts/check_docs.py` sort en 0, sans écart bloquant.

Si la recette échoue, on n'écrit pas de synthèse : on ouvre un lot, on corrige les points 0 et 0,5, et on rejoue avec **un autre lecteur**. Le même lecteur ne rejoue pas : il a appris la carte.

---

## 4. Ce que la recette ne mesure pas

- La qualité du code.
- La justesse des mesures : la grille juge ce que la doc dit, pas si c'est vrai. C'est le rôle des tests et des rapports datés.
- La vitesse de lecture au-delà de 60 minutes : un dépassement est noté, mais ne fait pas échouer.

---

## 5. Historique des passes

| Date | Lecteur | Résultat | Rapport |
| :-- | :-- | :-- | :-- |
| 12 décembre 2026 | — | protocole écrit, aucune passe jouée | — |
