# Exécuter un protocole

**Statut** : procédure. **Aucun protocole n'est exécutable en l'état.**
**Références** : [protocoles](README.md), [campagnes du Launcher](../launcher/EXPERIMENTS.md), [contenu PRISM](../prism/CONTENT_SPEC.md), [configuration PRISM](../prism/CONFIGURATION.md).

## 1. Un protocole publié n'est pas une expérience

Un protocole dit ce qu'on veut tester, avec quels profils et quelles métriques. Une expérience dit la même chose, plus les seuils figés avant le premier run, les packs compilés, les preuves de provenance et les archives. Tant que ces pièces manquent, le protocole reste un plan.

La bibliothèque est en phase de préparation. Aucun run scientifique, aucune mesure et aucun test de campagne n'a été exécuté : voir l'en-tête de [`README.md`](README.md).

## 2. Conditions à remplir avant le premier run

Toutes les conditions sont obligatoires. Une seule manquante suffit à rendre le protocole non exécutable.

| Condition | Où elle vit | Pourquoi |
| :-- | :-- | :-- |
| Seuils de décision figés | fichier de préenregistrement du paquet | Un seuil écrit après le run n'est pas une preuve. |
| Pack PRISM compilé et déployé | `content/` de l'installation `prism-host` | Un pack absent ou ambigu fait échouer le run explicitement. |
| `contentHash` mesuré et consigné | manifeste du run | Deux packs différents ne se comparent pas. |
| Surcouches à jour | `configs/simulation/experiments/` | Un bloc absent de la surcouche change la trajectoire. |
| Champs de métriques confirmés | run technique court, hors campagne | Un champ supposé n'est pas un champ mesuré. |
| Fixtures synthétiques des calculs | tests ECHOS | Un calcul non testé ne produit pas un résultat publiable. |
| Bras de contrôle disponibles | packs et surcouches d'ablation | Sans contrôle, un effet n'est pas attribuable. |
| Commandes de lancement vérifiées | campagne du Launcher | Un protocole se lance par une campagne, pas à la main. |
| Provenance archivée par run | `provenance.json`, `config.resolved.json` | Un chiffre sans provenance n'est pas vérifiable. |
| Rejeu préparé | même machine, même build, même profil, même graine, même `contentHash` | Un résultat qui ne se rejoue pas ne se publie pas. |
| Analyse de campagne et rapport | rapport de référence de la campagne | Une série sans rapport agrégé n'est pas lisible. |

La mesure du `contentHash` se fait avec le contenu installé :

```console
dotnet run --project prism/Prism.Host -- --content-hash prism/content/<dossier>
```

Les commandes d'une campagne et le cycle de vie d'un run sont décrits dans [`../launcher/EXPERIMENTS.md`](../launcher/EXPERIMENTS.md). Les clés de configuration et les surcouches sont décrites dans [`../prism/CONFIGURATION.md`](../prism/CONFIGURATION.md).

## 3. État par protocole

Ce tableau dit ce qui existe et ce qui manque. Il ne dit pas ce que les expériences trouveront.

| Protocole | Ce qui existe | Ce qui manque avant le premier run |
| :-- | :-- | :-- |
| [E1 — Colonies](E1-COLONIES.md) | Protocole rédigé, surcouches à jour (REV-146) : `groups.coPresenceTrust` 6.0 / 0.08 / 0.5 dans les deux bras, `world.shuffleSpawnAssignment = true`. Pack PRISM `livex_e1_colonies` livré (REV-49, 18 décembre 2026, `contentHash` `3E73410B…2A7C90`) avec ressources distribuées et tests de loi et de distribution ; dispersion testée sur 16 secteurs 64 × 64 sur 16 (graine monde 1101). Un seul site d'apparition PRISM (constant moteur), dispersion par l'incarnation SYNE ; aucune zone de territoire déclarée, territoires actifs comme observés. | Fixtures d'inférence de colonies, seuils, packs de contrôle. |
| [E2 — Commerce](E2-COMMERCE.md) | Profil et protocole préparés, ablation sans communication déclarée. Surcouches à jour (REV-146) : `plans` et `inventory` explicitement actifs (REV-51), `world.shuffleSpawnAssignment = true`. | Fixtures des compteurs d'offres, d'acceptations et de règlements ; preuve d'une offre suivie d'un règlement `Echanger` ; champs confirmés ; seuils ; pack de contrôle à monde symétrique ; calcul de spécialisation vérifié. |
| [E3 — Hiérarchies](E3-HIERARCHIES.md) | Protocole rédigé, surcouche à jour (REV-146) : huit traits à `1.0`, `groups.coPresenceTrust` 6.0 / 0.08 / 0.5 déclaré, `world.shuffleSpawnAssignment = true` ; test de contrôle d'identité initiale (traits et inventaires de départ identiques). | Fixtures de centralité et d'influence ; test de permutation et graine d'analyse ; champs de liens de confiance ; seuils. |
| [E5 — Résilience](E5-RESILIENCE.md) | Profil et protocole préparés, perturbation et contrôle déclarés. | Test de l'application unique de la perturbation (tick et reprise) ; fixtures de mortalité, de déplacement et de réorganisation ; seuils ; vérification que le retrait de l'eau ne laisse pas de source résiduelle. |
| [E6 — Économie](E6-ECONOMIE.md) | Profil et protocole préparés, contrôle abondant déclaré. | Fixtures de circulation, de concentration et de récurrence des termes ; export des stocks par détenteur ; seuils ; vérification que le contrôle abondant ne sature pas les inventaires. |
| [E7 — Coopération et conflit](E7-COOPERATION-CONFLIT.md) | Profil et protocole préparés, bras de contrôle libre et ablation de communication. Surcouche à jour (REV-146) : pile complète, `world.shuffleSpawnAssignment = true`. Répartition d'apparition vérifiée avec le mur simulé (graines 7201 à 7205 : 52 agents à gauche, 48 à droite, 0 sur `x = 128`). Aucune zone de territoire déclarée, territoires actifs comme observés. | Vérification technique du mur et du corridor (occlusion) ; fixtures des métriques croisées et des graphes d'alliance ; seuils. |

Toutes les surcouches E1 à E7 activent `world.shuffleSpawnAssignment = true` (permutation des places d'apparition tirée de la graine de campagne, inactive par défaut dans le moteur) et tournent sur la pile complète ; seules les ablations déclarées coupent une capacité (communication en E1 et E2 sans communication, groupes au bras A de E1).

E4 n'a pas de protocole : elle attend les mécanismes de population et de transmission intergénérationnelle (voir [`README.md`](README.md)).

Tous les protocoles partagent la même dernière ligne : **campagne et mesures**. Elle n'appartient pas à la préparation.

## 4. Rejeu et résultat publiable

Rejouer une graine sur la même machine, le même build, le même profil, la même graine et le même `contentHash`. Comparer tick par tick les commandes, les événements, les positions et les empreintes PRISM et SYNE. Une divergence est attribuée au premier tick ou au premier champ divergent, puis archivée. Aucune généralisation avant une confirmation indépendante.

Un résultat est publiable quand :

- les seuils ont été figés avant le premier run et recopiés tels quels dans le paquet scellé ;
- la provenance complète accompagne chaque run ;
- le rejeu redonne la même trajectoire, ou la divergence est expliquée ;
- le rapport de campagne sépare les métriques indépendantes de l'indice composite ;
- un résultat nul est publié comme un résultat.

Le paquet `.livexp` scellé est l'unité d'archive (voir [`../launcher/PACKAGE_FORMAT.md`](../launcher/PACKAGE_FORMAT.md)).

## 5. Ce qui reste ouvert

- Qui valide les seuils, et à quel moment ils deviennent définitifs ? La procédure le suppose figés avant le premier run, mais aucun rôle n'est nommé.
- Comment traite-t-on un run interrompu dans une campagne qui continuerait après échec ? Les protocoles déclarent une politique, aucun ne dit ce qu'elle fait au résultat agrégé.
- La chaîne de publication des packs d'expérience n'est décrite que pour le pack minimal : les autres packs n'ont pas de chemin de déploiement écrit.
- L'analyse de campagne n'a jamais été exercée sur une campagne réelle : la procédure de rapport reste théorique.

Ces points sont inscrits comme questions, pas tranchés ici.
