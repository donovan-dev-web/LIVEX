# Chapitre 20. Distribuer sans promettre

Un système peut fonctionner sur la machine qui l'a construit et rester inutilisable pour les autres. L'installateur transforme des composants publiés en une pile que je peux déposer, configurer, mettre à jour et réparer. Il ne contient ni moteur de simulation ni analyse : il livre des composants et laisse l'outil de session interpréter leurs manifestes.

**Pourquoi ce chapitre compte pour la question directrice.** Une mesure produite sur une machine et impossible à reproduire ailleurs ne vaut rien pour un lecteur. L'installateur est ce qui rend une installation reproductible par un tiers, avec la même pile, les mêmes contrats et les mêmes versions. Sans lui, la question reste celle d'un atelier, pas celle d'un dispositif vérifiable.

## 20.1 Une frontière de distribution

L'installateur ne connaît pas les règles internes des composants. Il installe les programmes et leurs manifestes ; l'outil de session lit ces manifestes pour découvrir les programmes, leurs capacités, leurs ports et leurs sondes de santé. Cette répartition permet de faire évoluer un composant sans transformer l'installateur en moteur de simulation.

Le périmètre est écrit et daté, et il vaut d'être cité tel quel. Le socle comprend l'outil de session, le moteur de simulation, l'observatoire, les contrats et les ressources ; ces éléments sont embarqués et s'installent sans réseau. Seuls l'outil de session, le moteur et l'observatoire sont obligatoires. Les trois composants du monde, hôte, visualiseur et contenu, sont embarqués et proposés, avec un avertissement sur les fonctionnalités perdues si l'utilisateur les décoche. La documentation hors ligne est le seul module facultatif, décoché par défaut, acquis à la demande ou embarqué dans une variante complète (`docs/installer/SPECIFICATION.md`, version 1.0, mise à jour du 31 octobre 2026 et du 12 décembre 2026).

Cette hiérarchie de statuts est plus subtile qu'elle n'en a l'air. Un composant obligatoire est celui dont l'absence rend la pile inutilisable. Un composant proposé est celui dont l'absence retire une capacité, sans empêcher le reste de tourner. Un module facultatif est celui que je peux ne pas avoir et ignorer. Confondre ces trois statuts produit soit des installations inutilisables, soit des avertissements que personne ne lit plus.

## 20.2 Deux plateformes, et pas trois

L'installateur prend en charge Windows 10 et 11 en soixante-quatre bits, et Linux en soixante-quatre bits. Il ne demande aucun moteur d'exécution supplémentaire sur le poste : ni environnement .NET, ni Python. Sous Linux, il suppose des bibliothèques système présentes, et il ne les installe pas.

macOS et les architectures autres que soixante-quatre bits sont hors périmètre. Ce n'est pas une promesse repoussée : c'est une exclusion écrite. Une exclusion écrite vaut mieux qu'un « peut-être un jour », parce qu'elle permet à un utilisateur de savoir tout de suite si son poste est concerné.

L'installation se fait par utilisateur, sans privilèges administrateur et sans élévation. Ce choix a une conséquence directe sur les chemins : sous Windows, le répertoire par défaut est dans le profil de l'utilisateur, sous Linux dans son répertoire personnel. Aucune clé système n'est écrite, aucune variable d'environnement globale n'est modifiée, aucune association de fichiers n'est créée.

## 20.3 Trois répertoires à ne pas confondre

La spécification distingue trois lieux, et cette distinction évite la plupart des accidents.

Le **répertoire logiciel** contient l'outil de session, ses composants et leurs ressources. Sa valeur par défaut est un répertoire du profil utilisateur. La **racine de données** contient la configuration, les journaux et le cache ; elle se déduit d'une variable d'environnement si elle est définie, et prend sinon un chemin par défaut dans le répertoire personnel. L'**espace de travail** est le répertoire choisi par l'utilisateur pour ses campagnes et ses rapports ; sa valeur par défaut est un sous-répertoire de la racine de données.

Le logiciel et les données ont des cycles de vie différents. Une réinstallation ne doit pas être confondue avec la suppression d'archives de campagne, et une mise à jour ne doit pas toucher aux résultats. C'est pourquoi l'installateur refuse un répertoire logiciel qui serait la racine d'un volume, le répertoire personnel, un répertoire système, ou qui chevaucherait la racine de données ou l'espace de travail. Ces refus ne sont pas de la méfiance : ils empêchent qu'une désinstallation emporte des données de recherche.

Un détail de conception mérite d'être relevé, parce qu'il va contre une habitude. L'installateur n'écrit aucun fichier global de type `livex.json`. La configuration de l'espace de travail vit dans un fichier de la racine de données, écrit atomiquement, et les clés inconnues y sont préservées. Un fichier global aurait créé une seconde source de vérité, et deux sources de vérité divergent toujours.

## 20.4 Le parcours, et ce qu'il promet

Le parcours d'installation comporte huit étapes : accueil, langue, licence, composants, chemins, récapitulatif, installation, résultat. La licence doit être acceptée, et les mentions tierces restent accessibles. Les chemins sont validés au moment de la saisie, avec la valeur effective et l'espace disque disponible. Le récapitulatif affiche le répertoire logiciel, l'espace de travail, les composants sélectionnés, la taille de la charge utile, la taille à télécharger et les opérations prévues. L'étape de résultat distingue succès, succès avec avertissements et échec ; en cas d'échec, elle affiche la cause, le chemin du journal et les résidus éventuels.

Une exigence gouverne tout le parcours, et je la cite sans la paraphraser : aucune installation partielle n'est présentée comme réussie. C'est la phrase la plus importante du chapitre. Un installateur qui déclare un succès approximatif laisse l'utilisateur devant une pile qui ne démarre pas, et le diagnostic commence par un mensonge.

Le préflight applique la même logique avant toute écriture : intégrité de la charge utile, droits d'écriture, espace disque, compatibilité de plateforme. Une erreur bloquante arrête l'opération et écrit les informations techniques dans le journal. Après un échec, l'installateur supprime ce qu'il a créé et restaure ce qu'il a remplacé lorsqu'il en a conservé une copie. Une nuance est explicitement écrite : il ne promet pas une restauration absolue de l'état antérieur, et il signale ce qu'il n'a pas pu restaurer.

## 20.5 Maintenir sans réinstaller

Une installation valide détectée n'est jamais écrasée en silence : l'assistant ouvre le parcours de maintenance. Ce parcours couvre la mise à jour, la réparation, la modification des composants et la désinstallation.

Une mise à jour remplace les fichiers du logiciel en conservant la racine de données, l'espace de travail, les modules facultatifs installés et les résultats. Une mise à jour vers une version inférieure est refusée, sauf option explicite documentée. Une réparation vérifie l'inventaire des fichiers installés et signale les fichiers manquants ou corrompus, sans toucher aux données de l'utilisateur. Une opération de maintenance refuse de s'exécuter si un processus de la pile tourne depuis le répertoire logiciel, et demande sa fermeture.

Cette dernière règle paraît banale et elle évite une catégorie entière d'incidents : remplacer un exécutable en cours d'exécution produit, selon le système, un échec, un fichier verrouillé, ou un mélange de versions. Demander la fermeture est plus simple que de gérer ces trois cas.

## 20.6 Désinstaller avec trois portées

La désinstallation propose trois portées, et cette gradation est ce qui protège les résultats de recherche.

La portée A retire le logiciel et ses intégrations, et conserve la configuration, l'espace de travail, les paquets, les archives, les sessions et les journaux. La portée B retire en plus la configuration et le cache, et conserve les données de campagne. La portée C retire aussi l'espace de travail, après avoir affiché son chemin exact, un décompte de son contenu et exigé une confirmation explicite.

Une extension de la portée C permet de supprimer aussi les résultats de recherche, c'est-à-dire les paquets, les archives et les sessions. Elle affiche le nombre de paquets, le nombre d'archives, la taille totale, et exige une seconde confirmation distincte. Les journaux de l'installateur sont conservés dans tous les cas.

Ce dispositif à deux confirmations est plus lourd qu'un simple « tout supprimer », et c'est son intérêt. Les résultats de recherche sont ce qui a coûté le plus de temps dans le projet ; les perdre par une case cochée par erreur serait une faute de conception. Une désinstallation qui échoue signale les éléments non supprimés, leur emplacement et le chemin du journal, sans déclarer l'opération réussie.

## 20.7 Vérifier l'intégrité, sans se raconter d'histoires

L'installateur vérifie l'empreinte de chaque fichier, embarqué ou téléchargé, et la forme du manifeste, avant toute écriture. Une altération, un fichier manquant, un actif non conforme ou un manifeste invalide interrompent l'opération avant toute modification du répertoire cible.

Une limite est écrite noir sur blanc, et je la reprends : la signature cryptographique du manifeste n'est pas vérifiée dans cette version. L'authenticité de la distribution repose sur les sommes publiées et les attestations de la plateforme d'hébergement, contrôlées par l'utilisateur. Ce n'est pas une sécurité équivalente à une signature ; c'est ce qui existe, et le texte le dit au lieu de laisser croire à une chaîne de confiance complète.

L'interface est disponible en français et en anglais, avec une langue par défaut déduite du système, et une traduction manquante retombe sur l'anglais plutôt que d'afficher une clé brute. L'assistant est utilisable au clavier, avec un ordre de tabulation cohérent, des libellés explicites et un contraste conforme. Ces exigences ne sont pas décoratives : un installateur inaccessible exclut une partie de ses utilisateurs, et un installateur qui affiche une clé technique les perd tous au premier incident.

Le journal contient l'horodatage, l'étape, l'opération, le résultat, le code d'erreur éventuel et le chemin concerné. Il ne contient ni secret, ni contenu d'expérience, ni variables d'environnement complètes. Il est lisible en UTF-8 et reste exploitable après un échec ou une interruption brutale.

## 20.8 Les modes sans interface

L'installateur expose des modes non interactifs, et leurs codes de sortie sont documentés : zéro pour un succès, un pour une erreur d'usage, deux pour un préflight en échec ou une opération annulée, trois pour un échec d'installation, quatre pour une désinstallation partielle, cinq pour une installation déjà présente, six pour un actif facultatif indisponible.

Ces codes ne sont pas un détail. Ils permettent à un script d'installation de distinguer « déjà installé » d'« échec », ce qui évite deux comportements absurdes : réinstaller par-dessus une installation valide, ou traiter une installation existante comme une panne.

Deux règles complètent les modes sans interface : aucun ne doit attendre une saisie, et une décision impossible doit produire une erreur explicite. Un script qui se bloquerait sur une question invisible serait pire qu'un script qui échoue.

## 20.9 Deux profils de distribution

La distribution existe en deux profils, et cette dualité répond à deux situations réelles.

Le profil **socle** embarque les composants obligatoires, et acquiert les modules facultatifs en ligne, après sélection explicite. Il produit une distribution plus petite, adaptée à un poste connecté. Le profil **complet** embarque tout, y compris la documentation hors ligne, et permet une installation intégrale sans réseau.

Le choix du profil n'est pas un réglage cosmétique. Il détermine ce qu'une personne peut installer sur une machine isolée, et il détermine le moment où une requête réseau peut avoir lieu : jamais dans le profil complet, seulement après validation du récapitulatif dans le profil socle. Une administration qui exige une installation hors ligne n'a pas besoin d'une option cachée : elle a un profil.

Un module déclaré indisponible pour une plateforme est signalé comme tel, sans case à cocher, et n'est jamais installé partiellement. Cette règle évite la demi-installation, qui est le pire état possible : l'utilisateur croit avoir un module, le logiciel ne le trouve pas, et le diagnostic commence par une impression fausse.

## 20.10 Le réseau, seulement sur demande

Le socle ne fait aucune requête réseau. Un module facultatif n'en fait qu'après sélection explicite par l'utilisateur et validation du récapitulatif. L'installateur n'émet ni télémétrie ni requête d'interface de programmation de la plateforme d'hébergement.

Un actif distant est téléchargé en HTTPS depuis l'adresse déclarée par le manifeste de distribution, avec un certificat validé, une reprise possible et un cache adressé par empreinte. La taille et l'empreinte sont vérifiées avant toute extraction, et un actif non conforme est supprimé du cache et refusé. L'extraction refuse les entrées absolues, les remontées de chemin, les liens symboliques et les périphériques.

Ce dispositif a une conséquence pratique que je veux nommer : une installation peut être entièrement hors ligne, soit parce que la variante complète embarque tout, soit parce que les actifs ont été récupérés à l'avance dans un répertoire local. Une machine sans réseau n'est pas un cas dégradé, c'est un cas prévu.

## 20.11 Ce que la distribution ne contient plus

Un fait daté doit figurer ici, parce qu'une édition antérieure aurait décrit l'inverse. L'application Unreal de la première génération et son greffon ont été retirés le 12 décembre 2026. L'installateur ne dépose plus aucune archive Unreal, n'en demande aucune, et aucune de ses entrées ne nomme ces composants (`docs/installer/SPECIFICATION.md`, § 2.1 et § 2.3, et `docs/prism/RESPONSIBILITIES.md`, relevé du 12 décembre 2026).

Le monde distribué est donc l'hôte sans fenêtre, le visualiseur facultatif et le pack de contenu, installés dans des répertoires de composants, sans exiger de moteur tridimensionnel sur le poste. Une installation de cette pile ne suppose plus qu'un utilisateur ait acheté, installé et configuré un moteur de jeu.

## 20.12 Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré comment une pile devient installable par un tiers : un périmètre écrit, deux plateformes, trois répertoires distincts, un parcours qui refuse de mentir sur son résultat, une maintenance qui préserve les données, une désinstallation graduée, une intégrité vérifiée et un réseau sollicité seulement sur demande.

C'est ce qui rend une observation partageable. Sans installation reproductible, un lecteur ne peut pas refaire tourner le monde ; il peut seulement lire ce que j'ai écrit. L'installateur est donc une condition matérielle de la vérifiabilité, au même titre que la graine et le paquet.

Une dernière remarque porte sur ce que la distribution ne promet pas. L'installateur ne garantit ni la disponibilité d'un service, ni une maintenance automatique, ni un support à long terme, ni une compatibilité future avec une version non livrée. Il produit une pile installée et vérifiable le jour de son exécution, avec ses versions, ses empreintes et son journal. Le reste relève de l'exploitation, et je ne l'écris pas à sa place : une promesse de support se tient par un engagement daté, pas par une phrase dans un manuel.

## 20.13 Ce que ce chapitre ne permet pas encore de conclure

- Il n'établit pas qu'une installation complète de la pile ait été validée sur les deux plateformes avec tous les composants. La spécification énumère des critères d'acceptation, et je ne les présente pas comme franchis.
- Il ne donne aucune durée d'installation, aucune taille de distribution. Ces valeurs se mesurent à chaque livraison, et aucune n'est citée ici.
- Il ne décrit pas l'intégration du monde au parcours d'installation comme achevée : la spécification la prévoit, la recette reste à produire.
- Il ne prétend pas que l'absence de signature soit sans conséquence. C'est une limite déclarée, pas une équivalence.
- Il ne promet ni mise à jour automatique, ni prise en charge de macOS, ni paquet pour une distribution Linux particulière.
