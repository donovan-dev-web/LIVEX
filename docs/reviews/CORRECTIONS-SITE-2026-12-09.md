# LIVEX — corrections du site publié

Relevé du 9 décembre 2026. Document de travail pour la phase de réveil : à traiter une fois les autres tâches validées.

Règle du projet : aucune affirmation sans source interne datée. Chaque correction ci-dessous remet le site en accord avec le dépôt, ou date ce qui ne l'est pas.

## 1. Valeurs de référence

| Donnée | Valeur à publier | Source et date |
| Tests, dernier relevé documenté | 2 178 réussis, 16 ignorés, 2 198 collectés | docs/governance/LIVEX-CURRENT-STATUS.md, 29/11/2026 |
| Tests, mesure du jour | 2 142 réussis, 1 échec, 20 ignorés | mesure du 09/12/2026, machine de Donovan |
| SYNE | 849 réussis, 1 échec (Core 624/624, Console 225/226) | 09/12/2026 |
| PRISM | 562 réussis | 09/12/2026 |
| ECHOS | 427 réussis, 14 ignorés, couverture 91,53 % | 09/12/2026 |
| Launcher | 253 réussis, 4 ignorés | 09/12/2026 |
| syne-mock | 51 réussis, 2 ignorés | 09/12/2026 |
| Couverture SYNE | 81,20 % (Core 91,17 %, Console 63,46 %) | 19/10/2026, mesure ancienne |
| CI | dernier run vert 47516494355 | 05/12/2026, branche develop |
| G2 | franchie | prism/G2-REPORT.md, 29/11/2026 |
| G1 | ouverte : 431,5 ms/tick à 100 agents, ApplyWrites 404,7 ms (94 %) | B9, 15/11/2026 |
| R3 | 30,5 ms/tick à 100 agents, empreinte 855fdc2e1387e8d3 | 14/11/2026 |
| Branche de travail | review/projet-v2, dernier commit 44130ea | 05/12/2026 |
| develop | 134 commits devant main | 09/12/2026 |

Attention : « 0 échec » n'est plus vrai. Il y a un échec reproductible. Deux options seulement : corriger le test avant publication, ou publier honnêtement « 1 échec connu » avec sa cause.

## 2. Accueil

1. Bandeau de chiffres : « 2 164 tests au vert » et « Couverture ECHOS 91,14 % ». Remplacer par la valeur datée retenue, avec la date visible à côté du chiffre.
2. Bloc statistiques « 2 164 / tests au vert / Au 15 novembre 2026 ». Même correction, même date.
3. Légende de la figure 1 : « 01 SYNE · vérité du monde ». Faux. La documentation dit : PRISM est l'autorité du monde physique, SYNE l'autorité de la cognition, ECHOS observe. Aligner les libellés sur la ligne déjà présente plus bas : « cognition SYNE · décide / monde physique PRISM · exécute / analyse ECHOS · observe ».

## 3. Page État du projet

4. « Branche de travail main · commit V1 cd5b9d2 » : référence périmée. Indiquer la branche et le commit réels du relevé, et préciser s'il s'agit de la V1 publiée ou de la branche de travail.
5. Table des tests : valeurs à remplacer (2 164 / 2 184, 16 ignorés, PRISM 525, SYNE 813, ECHOS 419, Launcher 236, Installateur 120, syne-mock 51). L'installateur n'a pas été rejoué : le dire, ou le rejouer avant publication.
6. « G2 et G6 ouvertes » : G2 est franchie depuis le 29/11/2026. Corriger en « G2 franchie le 29/11/2026, G6 ouverte ».
7. « CI 13/15 jobs verts (04/11/2026) » : remplacer par le dernier run vert connu, daté.
8. Lien vers LIVEX-STATUS.md : cette page pointe vers un fichier de statut qui donne 1 152 fichiers et 111 608 lignes de code, alors que LIVEX-CURRENT-STATUS.md donne 1 335 fichiers et 221 717 lignes. Choisir un seul fichier canonique, aligner l'autre, et ne lier que celui-là.
9. « Fichiers suivis (Git) 1 421 » daté du 4 novembre : redater ou retirer.

## 4. Page Résultats

10. « 2 164 tests au vert, 0 échec » : corriger le chiffre et la mention d'échec.
11. Table des tests par composant : mêmes valeurs à remplacer que la page État du projet.
12. « Couverture SYNE 81,20 % au 19 octobre » : la date est juste, mais il faut la signaler comme ancienne à côté du chiffre récent d'ECHOS, pour éviter la comparaison trompeuse.
13. « CI 13/15 jobs verts (04/11/2026) » : redater.
14. Tableau des affirmations vérifiées : mettre à jour les trois premières lignes avec les nouvelles valeurs et leurs dates.

## 5. Page Feuille de route

15. « Socle P0–P11 livré (15 novembre 2026), 525/525 tests » : mettre le nombre de tests à jour, garder P11 ouverte.
16. Section Launcher : « G2 (empreinte de monde v2) et G6 ouvertes » : G2 franchie le 29/11/2026.
17. « 236 tests » pour le Launcher : mettre à jour.

## 6. Journal

18. Aucun article depuis le 15 novembre 2026. Publier une entrée datée sur la passe de revue de consolidation, même courte : c'est exactement le sujet d'un article de fond.
19. Trois titres sur 24 sont des notes de version (« P11 », « G5 », « relevé B8 »). Ajouter à chacun une phrase d'entrée en langage courant, ou renommer.
20. Doublons à traiter : « Launcher : orchestration, campagnes et archives » (18/10) et « Launcher : orchestration, campagnes reproductibles et paquets .livexp » (07/10) ; « ECHOS : observation, viabilité et provenance » (18/10) et « ECHOS : observation, analyse et calibration » (05/10). Fusionner ou lier, avec une page canonique.
21. La phrase « Les articles de fond arrivent progressivement » est un engagement sans date. La remplacer par un état daté, ou retirer.

## 7. Version anglaise

22. La version EN traduit les pages fixes, et la page blog annonce honnêtement que le journal est en français seulement. C'est correct, mais il n'existe aucun article lisible en anglais sur le site. Décider : soit trois articles phares traduits et revus, soit assumer le renvoi au FR partout, y compris sur l'accueil EN et dans llms.txt.

## 8. Cohérence globale

23. Les compteurs sont écrits en dur dans les pages. Les faire venir d'un seul fichier de données du site (celui qui porte déjà la version et les états), pour qu'un relevé se mette à jour en un seul endroit.
24. Afficher la date du relevé à côté de chaque compteur, sans exception.
25. Après correction, faire une passe de cohérence interne : aucun chiffre du site ne doit contredire un chiffre du dépôt.

## 9. À mesurer avant de publier

- Les suites complètes après correction du test de version (SYNE, PRISM, ECHOS, Launcher, syne-mock).
- L'installateur, non rejoué depuis la V1.
- Le site lui-même : build et vérification du site avant publication.
