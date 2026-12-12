# Registre de l'édition 2 de la monographie

**Objet** : liste des corrections à porter à la prochaine édition du livre.
**Règle** : le corps de l'édition en cours (arrêtée au 4 novembre 2026) n'est plus retouché. Toute correction utile est consignée ici, puis appliquée en une seule passe lors de la préparation de l'édition suivante.
**Décision** : le propriétaire a tranché — la monographie est un **livre daté**, pas une documentation vivante.

## Comment remplir ce registre

Une entrée = le chapitre concerné, la citation exacte, la correction à faire, et la source qui fait foi. Aucune valeur n'est recopiée ici : l'édition 2 lira les chiffres à leur source au moment de sa préparation.

## 1. Voix et cadrage

| # | Chapitre | Passage | Correction | Source |
|:--|:--|:--|:--|:--|
| M01 | Avant-propos §3 ; Conclusion §1 | « plateforme expérimentale **en temps réel** » | Retirer « temps réel » ; écrire « plateforme expérimentale observable et rejouable ». | Voix du README |
| M02 | Note de l'auteur | « Une **société** peut-elle émerger… Une **culture** peut-elle apparaître » | Garder la question, ajouter la réserve : ni l'une ni l'autre n'est mesurée à ce jour. | Décision D2 |
| M03 | Chapitre 13 §4 | « dire qu'« une société émerge » serait déjà une conclusion » | Conserver ; c'est la formulation de référence, à reprendre dans la note de l'auteur. | Décision D2 |

## 2. Faits et état des composants

| # | Chapitre | Passage | Correction | Source |
|:--|:--|:--|:--|:--|
| M04 | Chapitre 1 §1.3 | « ECHOS peut ingérer les enveloppes de lecture PRISM, mais cette voie n'est pas encore branchée au cycle de production » | Décrire l'état réel de l'ingestion au moment de l'édition. | Statut transversal daté |
| M05 | Chapitre 14 §5 | « restent le calibrage, l'ingestion ECHOS en production » | Même correction que M04, et vérifier la liste des capacités livrées. | Statut transversal daté |
| M06 | Chapitre 15 §1 | « le cycle complet d'orchestration PRISM V2 reste à intégrer » | Décrire l'état réel des modes Hôte/Viewer. | Statut transversal daté |
| M07 | Sommaire général | Note interne de versions : « l'arbre de travail est passé à… » | Remplacer la note chiffrée par un renvoi au statut courant, sans valeurs. | Statut transversal daté |
| M08 | Chapitre 5, contrats | « Depuis la version 0.17.0, le contrat d'observabilité porte la version 0.5.0 » | Remplacer la valeur par un renvoi daté au contrat du composant. | Contrat du composant |
| M09 | Annexe chronologie | Ligne de relevé des suites SYNE | Marquer la ligne comme relevé d'époque, ou renvoyer au statut. | Statut transversal daté |

## 3. Vocabulaire

| # | Chapitre | Passage | Correction |
|:--|:--|:--|:--|
| M10 | 4b ; 05-syne/01 ; 05-syne/09 | « habitants » employé pour les agents de LIVEX | Remplacer par « agents » ; réserver « habitants » aux mondes scriptés critiqués. |
| M11 | Ensemble du livre | « groupe » parfois présenté avec un leader | Aligner sur la définition mesurée : cohésion, au moins trois membres, sans leader prescrit. |
| M12 | Ensemble du livre | « scénario » employé pour un cas de test | Écrire « profil » pour un cas de test ; garder « scénario » pour le récit prescrit. |

## 4. Chiffres

Aucun chiffre n'est consigné ici. À la préparation de l'édition 2, chaque valeur sera lue dans `docs/governance/CHIFFRES-CANONIQUES.md` et datée dans le texte.

---

## Journal

| Date | Changement |
|:--|:--|
| 12 décembre 2026 | Création du registre, à l'ouverture du lot L1 de la mise à jour documentaire. |

## 5. Termes abandonnés

Corrections de vocabulaire décidées le 12 décembre 2026. Aucun chapitre n'est retouché : l'édition garde ses mots, le registre porte la règle.

| Terme retiré | Terme retenu | Raison |
|---|---|---|
| habitant | agent | Désigne les personnages scriptés que le projet critique, pas des agents autonomes. |
| entité, seul, pour un agent de LIVEX | agent | Terme générique, réservé aux définitions abstraites (BDI, ontologie). |
| jalon | porte | Une seule échelle de décision ; « jalon » servait aussi pour de simples passages. |
| scénario, pour un cas de test | profil | « Scénario » désigne un récit prescrit ; un cas de test est un profil. |
| société, culture, comme acquis | groupe, communauté, transmission | Non mesurés : horizon de recherche, jamais un résultat. |

## 6. Notes de version internes au livre

Deux endroits du livre portent une note de version interne : le sommaire et le chapitre des contrats. Ces notes datent l'édition ; elles ne décrivent pas l'état courant.

À la prochaine édition : les remplacer par un renvoi au statut transversal, et non par une valeur recopiée.
