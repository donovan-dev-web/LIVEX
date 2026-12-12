# Annexe G. Protocoles d'exécution

**État de cette annexe** : arrêtée au 12 décembre 2026. Elle décrit la procédure d'exécution d'une campagne telle qu'elle est écrite, et ce qui manque à chaque étape. Aucun protocole n'est exécutable en l'état à cette date.

**Pourquoi une annexe de procédure.** Un protocole dit ce qui est cherché. Une procédure dit comment le chercher sans se mentir. Les deux documents sont séparés parce qu'ils périment à des rythmes différents : la question change avec la recherche, la procédure change avec l'outillage.

## G.1 La chaîne, en dix étapes

| # | Étape | Ce qui est produit | Ce qui manque aujourd'hui |
| --: | :-- | :-- | :-- |
| 1 | figer les seuils | une table de seuils datée, avant tout run | la plupart des protocoles n'ont pas de seuils numériques |
| 2 | compiler et déployer le pack | un pack compilé, avec son empreinte de contenu | les packs d'expérience n'existent pas |
| 3 | écrire les surcouches | profil de référence et profil de contrôle | deux surcouches existent, un bloc de confiance manque |
| 4 | vérifier les champs | un run technique court, hors campagne | jamais fait pour les sept protocoles |
| 5 | lancer par campagne | une campagne avec ses graines et ses bras | la chaîne de commande d'une campagne n'est pas exercée |
| 6 | archiver la provenance | une entrée par run, avec version, graine, empreintes | dépend des étapes 2 et 5 |
| 7 | rejouer | un run identique, ou une divergence expliquée | la reprise est prouvée, le rejeu de campagne non |
| 8 | analyser | un rapport de campagne unique | l'analyse n'a jamais été exercée sur une campagne réelle |
| 9 | séparer les métriques | métriques indépendantes d'un côté, indice composite de l'autre | la règle est écrite, l'application non testée |
| 10 | publier, y compris un résultat nul | un rapport daté | rien à publier : aucun run scientifique |

Cette table est la version courte du document de procédure. Elle se lit de haut en bas, et une étape manquante arrête la suivante.

## G.2 Les onze conditions obligatoires

Un protocole est exécutable quand onze conditions sont remplies, et une seule manquante suffit à l'empêcher.

Les seuils de décision sont figés avant le premier run. Le pack du monde est compilé et déployé. L'empreinte de contenu est mesurée et consignée. Les surcouches de configuration sont à jour. Les champs de métriques sont confirmés par un run technique. Les fixtures synthétiques des calculs existent. Les bras de contrôle sont disponibles. Les commandes de lancement sont vérifiées. La provenance est archivée par run. Le rejeu est préparé. Et l'analyse de campagne avec son rapport existe.

Chacune de ces conditions ferme une porte connue : un seuil déplacé, un pack différent sans le savoir, un champ qui n'existe pas, un calcul non testé, un contraste absent, une provenance manquante, un rejeu impossible.

## G.3 Ce que la procédure refuse

La procédure refuse trois pratiques, et les nommer vaut mieux que les interdire en silence.

Elle refuse de lancer un run pour voir ce que ça donne, puis d'écrire la question en fonction des courbes. C'est la pratique la plus courante, et elle produit des résultats invérifiables.

Elle refuse de déplacer un seuil après un échec. Un seuil déplacé transforme un résultat négatif en résultat positif sans qu'aucun run ne change.

Elle refuse de compter une absence de mesure comme un zéro. Une métrique absente et une métrique nulle ne disent pas la même chose du monde.

## G.4 Ce que la procédure suppose, et qui n'est pas nommé

Trois rôles sont supposés par la procédure et ne sont pas attribués.

Un rôle qui valide les seuils, puisque les seuils doivent devenir définitifs avant le premier run. Sans ce rôle, la règle n'a pas d'exécutant.

Un rôle qui juge un run interrompu, puisque la politique de reprise est déclarée mais pas spécifiée au-delà du cas simple.

Un rôle qui signe le rapport de campagne, puisque le rapport est l'objet publié.

Ces trois manques ne sont pas des détails de plomberie. Le premier est le plus gênant : une règle sans exécutant est une intention.

## G.5 Ce que la procédure ne dit pas

Elle ne dit pas combien de runs sont nécessaires pour conclure. Le nombre dépend de l'effet cherché, et aucun protocole ne le fixe.

Elle ne dit pas comment traiter un résultat intermédiaire, entre le succès net et l'échec net.

Elle ne dit pas ce qui advient d'une campagne qui échoue à l'étape 6, après avoir consommé des heures de calcul.

Ces silences sont connus, et ils sont écrits ici pour qu'un lecteur ne les prenne pas pour des oublis de rédaction.

Une dernière remarque porte sur le coût de la procédure. Onze conditions, dix étapes et trois rôles pour une seule campagne : le dispositif paraît lourd, et il l'est.

La lourdeur est le prix d'une phrase publiable. Un protocole lancé sans seuils produit un récit ; un protocole lancé avec ses seuils produit un fait. La différence ne se voit pas dans le résultat, elle se voit dans ce qu'un lecteur peut en faire : le réfuter, ou le rejouer.

## G.6 Ce que cette annexe ne permet pas de conclure

- Elle n'établit pas qu'un protocole soit exécutable : aucun ne l'est à cette date.
- Elle ne donne aucune durée, aucun volume ni aucun débit : ces valeurs dépendent de la machine et du monde.
- Elle ne remplace pas la procédure du dépôt, qui donne les commandes exactes.
- Elle ne promet aucune date d'exécution.
- Elle ne dit pas que la procédure soit complète : trois rôles restent à attribuer.
