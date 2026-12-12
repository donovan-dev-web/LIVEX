# PRISM III. L'échelle, la cadence et le transport

Un monde logique et un monde rendu ne parlent pas la même langue : l'un compte en blocs entiers et en ticks, l'autre en unités de scène et en images par seconde. Ce chapitre décrit les deux ponts qui les relient : une **convention spatiale**, le bloc, et une **cadence** temporelle, puis les canaux qui transportent les données d'un côté à l'autre.

**Pourquoi ce chapitre importe pour la question directrice.** La question directrice demande un **environnement** virtuel, et non un tableau de nombres. Pour qu'un observateur humain puisse juger si une structure apparaît, il faut la voir : des entités qui se rassemblent, un territoire qui se dessine, un flux qui se déplace. Or voir oblige à convertir, et convertir mal produit une illusion : un monde trop rapide paraît agité, un monde trop lent paraît mort, une échelle fausse fait paraître géants des voisins. Ce chapitre traite donc la partie du projet qui rend l'émergence **regardable sans la trahir**.

## 1. Trois canaux, trois régimes

PRISM parle à ses voisins par des canaux distincts, tous locaux par défaut.

| Sens | Transport | Rôle |
| :-- | :-- | :-- |
| SYNE vers PRISM | HTTP `POST /data/tick` | Commandes d'un tick, avec accusé de réception |
| SYNE vers PRISM (variante) | WebSocket `/data/lockstep` | Même contrat, en pas de verrouillage |
| PRISM vers ECHOS et viewer | WebSocket `/data/read` | Instantanés, deltas de région, entités, métriques, empreinte |

La séparation n'est pas cosmétique. Les **données** d'un monde sont volumineuses et continues : elles doivent circuler en flux, dans un sens, sans attendre de réponse. Les **commandes** sont rares, ponctuelles et attendues : elles doivent recevoir un accusé de réception, donc un cycle requête-réponse. Réunir les deux sur un même canal obligerait à traiter le contrôle comme un cas particulier d'un flux massif, ce qui rendrait chaque commande dépendante de la santé d'un tuyau de données. Des canaux séparés, c'est des régimes de panne séparés.

Le flux de lecture est en **lecture seule** : un client ne peut pas écrire dans le monde par ce canal. Lancer le host et ouvrir le viewer sont deux actions distinctes : le monde ne doit pas dépendre de son afficheur, et un viewer fermé ne doit pas arrêter un run.

## 2. La convention spatiale : un bloc, un mètre

**Nom** : convention spatiale du monde.

```math
1\ \text{bloc} = 1\ \text{mètre} = 1\ \text{unité SYNE}
```

**Explication globale** : le monde de PRISM est une grille de colonnes 2,5D à coordonnées entières. Un déplacement se compte en blocs, une hauteur aussi. La même unité sert des deux côtés du contrat : SYNE raisonne en blocs, PRISM applique des blocs, et le rendu n'a qu'une seule conversion à faire, des blocs vers sa propre unité de scène. Les observations fines, exprimées en milli-blocs, sont divisées une seule fois, à la frontière.

**Pourquoi cette convention** : elle supprime une famille entière d'erreurs. Une échelle unique et entière évite les arrondis divergents entre deux moteurs, rend les empreintes comparables et permet à un test de rejouer exactement la même trajectoire. Elle évite aussi le facteur de conversion caché : un monde qui se mesure en blocs se vérifie en blocs.

**La conséquence, en chiffres.** Le pack de contenu minimal livré mesure **256 blocs de côté**, avec une altitude bornée par le contenu. À un mètre par bloc, cela fait **256 mètres de côté**, soit environ **six hectares et demi**. Ce n'est pas un décor : c'est une région où les distances obligent à anticiper, tout en restant parcourable dans une session d'observation.

## 3. La cadence : convertir un tick en seconde

**Nom** : ratio de temps simulé.

```math
R = \text{ticksParSeconde} \times \text{secondesSimuléesParTick} \qquad \text{1 seconde réelle} = R\ \text{secondes simulées}
```

**Explication globale** : le moteur avance par ticks, et chaque tick représente une durée simulée. Le produit des deux donne le rapport entre le temps de l'observateur et le temps du monde. Avec un tick d'une seconde simulée et vingt ticks par seconde, **une seconde réelle vaut vingt secondes simulées**.

**Pourquoi cette forme** : les deux facteurs répondent à deux besoins différents. Le nombre de ticks par seconde est un **budget de calcul** : il faut que le moteur tienne la charge, et le host l'expose comme un paramètre. La durée simulée par tick est une **échelle narrative** : elle décide ce qu'un tick signifie. Les confondre serait une erreur ; les multiplier donne la seule grandeur qui compte pour un spectateur humain, à savoir « à quelle vitesse le monde vit ».

**Une distinction qui évite un piège.** Le nombre de ticks par seconde est celui du **moteur de simulation**, jamais le framerate du rendu. Un écran qui s'affiche à soixante images par seconde peut recevoir un instantané par tick et **interpoler** entre deux états reçus : c'est le rôle du viewer, et non une exigence imposée au moteur. Confondre les deux ferait dépendre la science de la puissance graphique, exactement ce que la séparation des composants interdit.

## 4. Le cycle de préparation

Un monde ne se lance pas : il se **prépare**. L'ordre importe, et le host l'impose par une séquence explicite.

```text
Prepare(graine, contentHash)
  vers world_ready (topologie du monde)
  vers construction du maillage (côté viewer)
  vers Start()
  vers tick_result (un par tick)
```

Deux propriétés de ce cycle méritent d'être retenues. D'abord, la **topologie** arrive une fois, dans le message de monde prêt : dimensions, altitudes, zones, sites d'apparition. Ensuite, un **instantané complet** peut être demandé à tout moment, et chaque tick publie son résultat. Le cycle existe parce que le monde doit être construit avant d'être animé : générer un décor après le premier tick produirait des entités qui marchent dans le vide.

L'ordre est vérifié. Un tick demandé avant la préparation est refusé par un `409` explicite, et un `contentHash` différent de celui du monde préparé est rejeté. C'est une exigence de reproductibilité déguisée en protocole : un monde dont on ne sait pas s'il a été préparé correctement n'est pas un monde reproductible. La lecture d'état renvoie d'ailleurs les paramètres effectifs du monde préparé, et non des valeurs par défaut devinées.

## 5. Ce que le monde porte, ce que le rendu invente

Une frontière stricte sépare le monde de son affichage, et elle est la garantie que le rendu ne décide rien.

| Élément | Qui le produit |
| :-- | :-- |
| Positions, besoins, croyances, objectifs, actions | SYNE |
| Groupes, relations, messages | SYNE |
| Terrain, matière, ressources, structures, temps | PRISM |
| Décor, matériaux, éclairage, niveau de détail | viewer |

Le viewer **génère de la présentation**, jamais de la décision. Le choix d'une couleur pour un groupe, d'un modèle pour une entité, d'un effet pour une pulsation lumineuse : tout cela appartient au rendu et n'influence pas le monde. Cette répartition est la traduction visuelle d'un principe déjà rencontré à propos de l'observatoire : **montrer n'est pas décider**. Si le rendu pouvait modifier le monde, un changement de décor deviendrait un paramètre expérimental caché.

## 6. Ce que ce chapitre apporte à la question directrice

Ce chapitre a montré les deux conversions qui rendent le monde visible sans le changer. Le bloc comme mètre fait qu'une position logique se lit en mètres ; le ratio `R` fait qu'un tick devient une durée compréhensible. Sans ces deux ponts, l'émergence resterait une série de nombres ; avec eux, elle devient un spectacle vérifiable, qu'un humain peut regarder et contester.

La séparation des canaux porte la même exigence que celle du reste du projet : les données circulent dans un flux en lecture seule, les commandes passent par un canal qui répond. Un monde dont l'affichage dépendrait du contrôle serait fragile au moment même où il devient intéressant.

**Ce que ce chapitre ne permet pas de conclure.**

- Le bloc comme mètre et la cadence sont des conventions choisies, non des valeurs mesurées ; elles découlent du modèle de monde et du budget de calcul, pas d'une étude.
- La borne de vitesse des entités et la densité sociale qui en dépend sont des calculs de cohérence, non des résultats observés.
- Le rendu n'a pas été validé comme **fidèle** : l'interpolation entre deux états est une reconstruction plausible, pas une mesure.
- `syne-mock` parlait les mêmes transports mais **n'est pas équivalent** au moteur : une validation faite sur le mock ne vaut pas pour SYNE.
