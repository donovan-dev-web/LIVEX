# REV-119 — Le verbe d'attente/repos : page de coût

**Statut** : page de coût. **Rien n'est implémenté.** Décision de Donovan attendue.

## Le fait mesuré

`Rest` gagne **4 342 fois** sur 2 000 ticks (graine 23, run `d119`) et le monde ne sait pas
l'exécuter : ni `Repos` ni `Sleep` n'existent dans `prism/`. `RecoverFatigue` n'est appelé que par
`ActionExecutor`, le chemin local. En mode couplé, la fatigue **ne redescend par aucun moyen** :
elle monte de `FatigueRate` par tick jusqu'à 100 et y reste.

Ce n'est pas une règle de comportement manquante, c'est une **capacité absente**. Un agent fatigué ne
peut rien faire de sa fatigue.

## Ce que le verbe engagerait

### 1. Le contrat SYNE ↔ PRISM

- **Version** : mineure. La commande est **additive** — un client qui ne la connaît pas la refuse
  (`invalid_payload`) sans casser le reste. Le champ `kind` d'une commande est déjà une chaîne libre
  côté protocole ; `Repos` est une valeur de plus.
- **ADR** : une entrée « action terminale sans cible » est nécessaire, parce que c'est le premier
  verbe du monde **sans coordonnée**. Toutes les commandes actuelles visent un lieu ou un objet.
  L'ADR doit trancher : une commande sans `target` est-elle valide, ou faut-il la case courante ?
- **Forme proposée** :
  ```json
  { "kind": "Repos", "agentId": 1, "commandId": "syne:repos:1:2000" }
  ```
  Aucune charge utile : le lieu est le corps de l'agent.

### 2. Ce que le verbe fait par tick

- L'agent ne bouge pas. La commande **reste en vol** `durationTicks` ticks (paramètre du contenu,
  pas une constante du code), puis se clôt `action_completed`.
- Par tick, le monde publie `fatigue_restored` avec la quantité rendue, et `AgentLifecycleSystem`
  applique `RecoverFatigue`. La quantité est une **loi du monde** (par tick, depuis le contenu),
  jamais une décision de l'agent.
- Pendant le repos, l'agent est **engagé** : une décision contraire (`SeekWater`) l'interrompt, et
  l'ordre se clôt `superseded` — la loi « un ordre se clôt toujours » tient.

### 3. Déterminisme

- Aucun tirage. La durée vient du contenu, la quantité rendue aussi.
- Le repos **change la trajectoire** de tous les runs : nouvelle empreinte, nouvelles références.
  C'est une altération volontaire, à déclarer comme les précédentes dans
  `ObservabilityContract`.

### 4. Coût par tick

- **Un état de plus** par agent (`resting`, `restTicksRemaining`) : quelques octets, aucun parcours.
- **Un événement de plus** par tick et par agent qui se repose (`fatigue_restored`). À 12 agents,
  12 lignes par tick au plus — négligeable devant les événements de perception.
- **Aucun A\***, aucune recherche : le repos ne vise rien.
- Le coût réel est **algorithmique, pas matériel** : le repos occupe l'agent, donc il **retarde** les
  poursuites. Une fatigue à 100 aujourd'hui ne coûte rien ; demain elle coûtera des ticks de marche.

### 5. Ce que ça ne règle pas

- Les agents 1, 5 et 9 meurent de **faim et de soif**, pas de fatigue. Le repos ne les sauve pas :
  c'est la mesa qui tranche (décision en attente).
- La fatigue à 100 **n'a jamais tué personne** dans les runs mesurés : le besoin est réel, son effet
  sur la survie ne l'est pas encore. L'ADR doit dire si la fatigue doit avoir un effet létal ou
  seulement un coût.

## Ce que je propose

Écrire l'ADR « action terminale sans cible », puis implémenter `Repos` en **une** passe :
commande, application par tick, clôture, événement, contrat mineur. Coût estimé : une journée, deux
suites à mettre à jour (Console 250, Core 640), une empreinte nouvelle.
