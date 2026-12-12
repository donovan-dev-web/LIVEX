# Annexe C. Glossaire

**État de cette annexe** : arrêtée au 12 décembre 2026. Un mot qui change de sens entre deux éditions est daté dans l'annexe H, qui donne les termes abandonnés.

**Règle de cette annexe.** Un mot y est défini une fois, dans le sens que le livre lui donne. Quand le sens est un horizon et non un acquis, la définition le dit. Un glossaire qui laisserait croire qu'un mot est mesuré alors qu'il ne l'est pas serait la première page fausse du livre.

## Les mots du monde

**Agent.** Être simulé : un état, des besoins, une perception, une mémoire, des croyances, des capacités, une décision et des actions. Le moteur fournit les structures, jamais les conduites. Le mot « entité » est réservé aux définitions abstraites.

**Bloc.** Unité élémentaire du monde : une cellule qui porte un matériau, un état, et éventuellement une surcharge. Ses propriétés viennent du pack de contenu, jamais du code.

**Chantier.** Construction en cours : un gabarit posé sur un site, avec un volume, un travail requis et des matériaux dus. Un chantier est réservé par son initiateur, progresse par contributions horodatées et peut être abandonné.

**Chunk, région.** Subdivision horizontale du monde. La région est l'unité de mise à jour et de maillage ; « chunk » désigne la même subdivision dans la documentation de génération.

**Loi fondamentale.** Règle locale et aveugle, sans cas spécial pour le collectif. Elle contraint sans ordonner. C'est le sens du mot dans la question directrice.

**Monde.** Espace borné tenu par PRISM : blocs, matière, espace, temps physique. Le monde est un objet ; il ne se confond pas avec la simulation qui l'exécute.

**Pack de contenu.** Jeu de fichiers versionné qui définit les règles du monde : manifeste, matériaux, objets, recettes, gabarits, croissance, effets, tags et paramètres. Il est compilé et validé au démarrage, et résumé par une empreinte de contenu. Deux runs ne sont comparables que si cette empreinte est identique.

**Ressource.** Élément spatial consommable, fini ou régénérant, source de contraintes comportementales.

**Territoire.** Zone de présence calculée sur des positions. Ce n'est ni une défense, ni une revendication, ni une souveraineté.

## Les mots de la cognition

**Autonomie fonctionnelle.** Capacité de choisir ses actions sans commande externe, à partir de son état interne et de son modèle. Sans conscience, volonté ni libre arbitre.

**BDI.** Architecture cognitive en croyances, désirs et intentions : ce que l'agent tient pour vrai, ce qu'il cherche, ce à quoi il s'engage.

**Besoin.** Tension comportementale exprimée sur une échelle bornée. Un besoin élevé alimente la génération d'objectifs et la fonction d'utilité ; il ne déclenche pas directement un comportement.

**Cohésion.** Force d'un lien social, produit de la confiance réciproque minimale et de l'affinité. Un lien exige une confiance réciproque suffisante et une affinité supérieure à un.

**Croyance.** Représentation d'un fait avec une confiance entre zéro et un et une source : perception, mémoire, communication ou inférence.

**DecisionRecord.** Trace complète d'une décision : besoins, croyances considérées, scores d'utilité, action choisie. Base de l'observabilité causale.

**Mémoire.** Enregistrement des expériences passées selon une décroissance de saillance, avec une capacité bornée. À ne pas confondre avec les croyances.

**Message.** Unité de communication entre agents, avec un type déclaré.

**Objectif.** État recherché, généré à partir de besoins non satisfaits, doté d'une priorité.

**Observabilité partielle.** Un agent ne connaît qu'une partie du monde, dans un rayon de perception. C'est la source de la diversité, de l'erreur et de l'exploration.

**Perception.** Transformation de l'état du monde en observations locales, potentiellement inexactes.

**Profil.** Jeu de paramètres nommé qui définit une exécution. Un cas de test est un profil ; le mot « scénario » est réservé au récit prescrit que le projet refuse.

**Saillance.** Filtre appliqué avant la délibération, qui décide quelles croyances méritent un examen à ce tick.

## Les mots de la preuve

**Calibration.** Modification volontaire de paramètres pour rendre un monde viable. Elle change la trajectoire : elle impose un changement de version et le recalcul des empreintes.

**Campagne.** Ensemble de runs reproductibles avec leurs graines, leurs paramètres et leur cadre. Une campagne peut vivre sur plusieurs sessions ; le run reste l'unité d'échec et de reprise.

**Déterminisme.** Propriété selon laquelle deux exécutions identiques, à même graine, même configuration, même version et même état initial, produisent la même trajectoire, au bit près.

**Empreinte.** Valeur courte qui identifie un contenu, un état ou un run. Deux empreintes différentes signalent deux objets différents ; deux empreintes identiques ne prouvent pas que deux objets soient utiles.

**Empreinte de référence.** Empreinte épinglée par les tests, qui fixe ce qu'un contenu ou un état doit produire pour qu'une égalité soit constatée. Deux runs ne se comparent que par une empreinte de référence égale.

**Indice d'émergence.** Indicateur composite exploratoire, avec ses contributions publiées. Un indice se lit et s'interprète ; il ne prouve pas une émergence et ne vaut jamais un verdict à lui seul.

**Instantané.** État complet du monde à un tick donné. C'est la source de vérité pour mettre à jour un consommateur ; les événements ne le remplacent pas.

**Métrique.** Valeur calculée à partir du flux observé, avec son unité, sa source et sa provenance. Une métrique n'est pas une preuve.

**Paquet.** Conteneur qui porte une campagne, vivant pendant l'exécution puis scellé, déterministe au scellement.

**Porte.** Étape de décision du projet, numérotée et suivie dans un registre. Le registre nomme, pour chaque porte, ce qu'elle décide, si son critère est écrit, quelle preuve existe, où son statut se lit et qui en est propriétaire.

**Provenance.** État d'une valeur : mesurée, absente, ou zéro observé. Une provenance inattendue est un échec de critère, pas un silence.

**Rapport de référence.** Fichier unique où vit l'analyse agrégée d'une campagne, sans emplacement concurrent.

**Récupérable.** État d'un paquet dont l'écriture a été interrompue : la reprise est possible, le contenu est incomplet.

**Run.** Exécution complète et reproductible, définie par une graine, une configuration, une version de moteur et un état initial.

**Session.** Exécution lancée et observée : une pile démarrée, les runs qu'elle produit et ses journaux. Une session ne démarre aucun tick avant l'action de lancement.

**Simulation.** Exécution complète : le monde, les agents, le tick et les observations produites. Une simulation se lance, se met en pause, se rejoue et se compare ; le monde en est l'état.

## Les mots des composants

**ECHOS.** Module d'observation et d'analyse. Il ingère, résume, stocke et publie, et il signale ses trous au lieu de les combler.

**Launcher.** Outil de session : il lance, supervise, arrête et scelle des campagnes.

**PRISM.** Sigle conservé de la première à la deuxième génération. La V1 était une application de représentation, retirée le 12 décembre 2026. La V2 est l'autorité du monde physique, sans fenêtre, écrite en .NET.

**PRISM-LDK.** Plugin de la première génération, retiré avec elle le 12 décembre 2026. Le sigle reste dans les chapitres historiques, avec sa date.

**SYNE.** Moteur de cognition : besoins, croyances, mémoire, confiance, intentions, décisions. Dans le couplage, il applique les observations du monde et envoie ses commandes.

**syne-mock.** Serveur de développement qui émulait une partie du protocole pour tester des clients. Retiré le 12 décembre 2026 ; ses résultats n'ont jamais été interchangeables avec ceux du moteur.

## Les mots à ne pas confondre

| Mot | Sens retenu | Sens refusé |
| :-- | :-- | :-- |
| agent | être simulé du projet | habitant d'un monde scripté |
| communauté | groupes persistants mesurés | institution déclarée |
| culture | horizon de recherche, non mesuré | acquis du projet |
| émergence | motif collectif non prescrit, traçable aux règles | intelligence ou vie |
| groupe | ensemble mesuré par cohésion, au moins trois membres | équipe avec chef prescrit |
| société | horizon de recherche, non mesuré | résultat observé |
| territoire | zone de présence calculée | souveraineté |
