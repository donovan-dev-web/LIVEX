> **Brouillon de l'édition 2 — non figé.** Ce texte prépare la prochaine édition ; il n'est pas publié et ne remplace pas le chapitre de l'édition datée. Les valeurs citées se lisent à la source indiquée ; celles que la revue technique déplace encore seront arrêtées à sa clôture.

# PRISM V2. Le monde physique devient un système simulé

Une simulation peut être représentée par une scène, mais elle n'a pas besoin d'une scène pour exister. PRISM V2 pousse cette distinction jusqu'au code : un processus .NET headless possède l'état physique du monde, et un viewer facultatif se contente de le lire. Le nom qui désignait la représentation Unreal désigne maintenant le monde lui-même.

L'édition précédente décrivait une migration en cours. Ce n'est plus le cadre. L'extraction du monde hors de SYNE est achevée, le host détient le monde, la session se pilote, et le viewer fonctionne comme client. Ce chapitre décrit cet état, et dit aussi ce qui n'est pas encore prouvé.

## 1. Un monde sans scène

La solution se divise en contrats, noyau, contenu, hôte, bots et viewer. Le noyau porte les règles déterministes. Le contenu compile un pack de données en règles exécutables. L'hôte prépare le monde, distribue les commandes, déroule les phases du tick et expose le contrôle et les flux. Les bots exécutent des campagnes sans scène graphique. Le viewer construit une représentation facultative.

Le monde est une grille horizontale bornée de colonnes 2,5D. Chaque colonne possède une altitude et des couches déterminées par le contenu. Les régions organisent le stockage et le calcul ; les positions restent des coordonnées entières. Il n'y a ni cavernes, ni surplombs, ni volume dense. Ce modèle réduit le coût du terrain tout en gardant des pentes, des constructions et des ressources accessibles en surface.

La génération s'appuie sur une graine et des opérations entières. Les empreintes du monde permettent de vérifier qu'une même graine produit le même terrain ; elles sont épinglées par des tests et par un rapport de porte (`docs/prism/G2-REPORT.md`).

## 2. Le tick et les actions matérielles

Le monde avance par ticks, et chaque tick suit un ordre fixe : lire les commandes, exécuter les phases, publier les changements. Une action n'est pas une animation : c'est une opération sur l'état, qui réussit ou échoue, et qui laisse une trace.

C'est ici que la V2 se distingue le plus nettement de la V1. Dans la V1, un agent « allait chercher » une réserve globale. Dans la V2, il vise un bloc, un objet, un contenant ; il lui faut un outil, du temps, et parfois un emplacement libre. La matière impose sa logistique, et cette logistique est ce qui rend la coopération intéressante à observer — sans qu'aucune ligne de code ne l'exige.

Le monde tient aussi un journal : les événements du monde sont publiés, horodatés par le tick, et permettent de reconstituer ce qui s'est passé sans relire tout l'état. Un événement dit ce qu'un instantané ne dit pas : qui a fait quoi, et quand.

## 3. Deux contrats pour relier le monde

PRISM ne décide pas à la place des agents, et SYNE ne touche pas au monde. Le lien tient dans deux contrats.

- **Le contrat de commande** : SYNE envoie une intention, PRISM l'accepte ou la refuse. Un refus est une réponse, pas une erreur de transport.
- **Le contrat d'observation** : PRISM publie l'état et les événements ; SYNE les traduit en croyances. Une observation manquante n'est pas un silence neutre : elle est un état du monde que l'agent doit gérer.

Un troisième flux sert l'observation externe : le flux de lecture, destiné à ECHOS et au viewer. Il ne sert pas à décider, et c'est pourquoi il peut être échantillonné, allégé, transporté sans mettre le monde en danger.

## 4. Le viewer est un client

Le viewer ouvre une fenêtre et lit. Il ne calcule pas le monde, ne corrige pas l'état, ne remplace pas l'hôte. Depuis la session pilotée, il relaie les ordres de contrôle à l'hôte : démarrer, mettre en pause, reprendre, arrêter, quitter. L'hôte reste l'autorité, et le monde ne démarre aucun tick avant l'ordre de départ.

Cette hiérarchie a une conséquence méthodologique : une capture d'écran n'est pas une preuve de fonctionnement. Ce qui prouve, c'est une empreinte, un rejeu, un journal. Le rendu aide à comprendre ; il ne certifie rien.

## 5. Ce qui est franchi, ce qui bloque

Le registre des portes (`docs/governance/PORTES-G0-G8.md`) porte l'état, et le livre y renvoie plutôt que de le recopier.

- Les portes qui vérifient la génération, le contrat, les chaînes de production et l'allègement de SYNE disposent d'un rapport et d'une empreinte.
- La porte du budget de performance reste ouverte et non bloquante : le budget n'est pas tenu au dernier relevé, et un levier a été mesuré puis écarté.
- La porte de la livraison orchestrée est **bloquante** : il manque une session réelle archivée et une recette sur machine propre.
- Les portes de l'expérience et de la livraison finale sont **non exécutables** aujourd'hui : sans protocole exécutable, il n'y a rien à conclure.

Écrire cela dans un livre n'est pas un aveu. C'est ce qui distingue un compte rendu d'une brochure.

## 6. La frontière avec PRISM V1

La V1 existe encore comme histoire : un projet Unreal, un plugin qui exposait les contrats de SYNE aux Blueprints, un rendu qui ne décidait rien. Elle est décrite dans les chapitres qui précèdent, et elle reste utile à comprendre : c'est en constatant qu'une scène ne peut pas être l'autorité que le projet a choisi un host headless.

La frontière est simple à énoncer et difficile à tenir : la V1 représentait un monde décidé ailleurs ; la V2 est ce monde. Un texte qui mélange les deux fait perdre au lecteur la seule distinction qui compte.

## 7. Ce que ce chapitre permet d'affirmer

PRISM V2 est un monde physique simulé, déterministe et rejouable, qui ne dépend pas d'un rendu pour exister. Il publie des observations et un journal, il refuse des commandes, il se pilote depuis le Launcher. Ses performances et ses empreintes se lisent à la source, avec leur date.

Ce qu'il ne permet pas encore d'affirmer : qu'un monde ainsi réglé produit de la coopération. Cette question n'appartient pas à PRISM ; elle appartient aux expériences, et les expériences n'ont pas encore eu lieu.
