# DÉMARRER LA PILE 2.0

**Objet** : installer, lancer et piloter une session PRISM V2 depuis le Launcher, sans dépôt de développement.
**Public** : personne qui reçoit une release.
**Sources** : `launcher/README.md`, `launcher/COMPONENTS.md`, `launcher/USER_INTERFACE.md`, `launcher/PACKAGING.md`, `launcher/PACKAGE_FORMAT.md`, `prism/MANUAL_RUN.md`, `prism/RENDERING_SPEC.md`, `INSTALLATION.md`.

---

## 1. Ce que contient une installation

Le Launcher est l'application que vous ouvrez. Il ne simule rien, n'analyse rien
et n'affiche pas le monde : il démarre les composants, les surveille et archive
la campagne (`launcher/README.md`).

Une installation contient le Launcher, et les composants qu'elle a déposés à
côté de lui. Le Launcher ne les connaît pas à la compilation : il lit leur
manifeste. Une installation partielle se voit donc dans la liste des composants
et dans le diagnostic, pas dans un plantage au lancement
(`launcher/PACKAGING.md`).

Les composants utiles à une session PRISM V2 sont l'hôte PRISM, SYNE et le
viewer. ECHOS reste facultatif : une campagne sans lui se lance, et une campagne
SYNE seule reste analysable sans PRISM (`launcher/INTEGRATION_CONTRACT.md`).

## 2. Vérifier l'environnement

Avant d'ouvrir une fenêtre, lancez le diagnostic :

```console
livex-launcher --check
```

Il ne démarre aucun composant et n'ouvre aucune interface. Il vérifie la
machine et les composants détectés, puis il s'arrête (`launcher/PACKAGING.md`).
Corrigez ce qu'il signale avant d'aller plus loin : une session qui démarre sur
une installation incomplète échoue plus tard, avec un message moins clair.

## 3. Ouvrir l'espace de travail

```console
livex-launcher                            # ouverture de l'espace de travail
livex-launcher --package <chemin.livexp>  # ouverture d'une campagne existante
```

Sans argument, le Launcher ouvre son espace de travail vide. Avec `--package`,
il ouvre directement une campagne déjà enregistrée (`launcher/README.md`).

## 4. Choisir le mode PRISM

L'écran PRISM propose les modes **Hôte** et **Viewer**. Le mode est figé pendant
la session : pour en changer, arrêtez la pile et rouvrez-la
(`launcher/USER_INTERFACE.md` §3.2).

| Mode | Chaîne démarrée | Quand le run démarre |
| :-- | :-- | :-- |
| **Hôte** | hôte PRISM seul, monde préparé, horloge locale | tout de suite |
| **Viewer** | hôte en préparation, puis SYNE en attente, puis le viewer | au **Play** du viewer |

En mode **Hôte**, il n'y a pas de fenêtre de viewer : le monde avance et se
consigne, sans rendu. C'est le mode à choisir pour produire une trace ou pour
laisser tourner une session sans écran.

En mode **Viewer**, le Launcher attend que l'hôte puis SYNE soient prêts avant
d'ouvrir la fenêtre du viewer. Rien n'avance avant votre **Play** : la pile
démarre à l'arrêt, pas en pause d'un run déjà lancé.

## 5. Lancer une session en mode Viewer

- Ouvrez l'espace de travail : `livex-launcher`.
- Vérifiez la liste des composants et l'état de l'hôte PRISM.
- Choisissez le mode **Viewer** sur l'écran PRISM.
- Attendez que l'hôte et SYNE soient prêts. La fenêtre du viewer s'ouvre alors
  d'elle-même.
- Cliquez **Play**. Le monde avance, et le viewer affiche la session pilotée.

Le viewer ouvre sa propre fenêtre et ne passe pas par une console
(`launcher/USER_INTERFACE.md` §3.2).

## 6. Les commandes de session

| Commande | Effet |
| :-- | :-- |
| **Play** | démarre ou reprend le run |
| **Pause** | suspend le run, sans le terminer |
| **Stop** | termine le run et laisse le viewer ouvert |
| **Quitter le viewer** | ferme le viewer, sans arrêter la pile |
| **Arrêter** (écran PRISM) | arrête le viewer, puis SYNE, puis l'hôte |

Le viewer relaie les commandes à l'hôte, qui reste l'autorité du monde. Une
commande envoyée au viewer n'écrit jamais l'état du monde à sa place
(`launcher/INTEGRATION_CONTRACT.md` §11, `launcher/USER_INTERFACE.md` §3.2).

Après un **Stop**, la trace du run est écrite ; après **Arrêter**, la pile est
éteinte et la campagne peut être fermée.

## 7. Ouvrir le viewer seul, sans le Launcher

Le viewer peut s'ouvrir sans orchestrateur, pour une démonstration ou un
diagnostic graphique. `prism/MANUAL_RUN.md` donne les recettes complètes :

- **aperçu statique** : un monde généré, des agents de démonstration, aucune
  horloge ;
- **mode embarqué** : l'hôte vit dans le viewer, le monde avance ;
- **client `--connect`** : le viewer se branche sur un hôte séparé et n'avance
  qu'avec les commandes de cet hôte.

Ces recettes demandent le SDK .NET et une session graphique avec OpenGL. Elles
ne remplacent pas le Launcher : elles servent à vérifier un rendu ou un flux.

## 8. Retrouver la trace et le paquet

Le Launcher écrit une campagne dans un **paquet `.livexp`** : un conteneur qui
vit pendant l'exécution, puis se scelle (`launcher/PACKAGE_FORMAT.md`).

- Les runs sont rangés par run dans le paquet, avec leurs artefacts.
- `manifest.json` est écrit en dernier. Son absence à jour signifie que le
  paquet est récupérable, pas terminé.
- L'écran **Logs** ouvre un paquet, montre les journaux de session et de run, et
  les exporte en NDJSON (`launcher/USER_INTERFACE.md`).

Une campagne peut couvrir plusieurs sessions : le paquet garde la campagne, la
session garde son exécution (`presentation/GLOSSARY.md`).

## 9. Sans le Launcher

Pour développer ou diagnostiquer, `INSTALLATION.md` donne les commandes de
construction et de test, et `prism/MANUAL_RUN.md` les recettes de l'hôte et du
viewer. Ces chemins supposent le dépôt et ne concernent pas l'utilisateur d'une
release.

## 10. Ce qui reste à valider

- **Rendu graphique sous Linux.** Le relevé B8 et la validation graphique Linux
  sont en attente (`prism/ROADMAP.md`).
- **Cycle de paquet V2.** La session V2 fonctionne ; le cycle de paquet V2 reste
  ouvert (`launcher/COMPONENTS.md`).
- **Archivage du flux PRISM par run.** Il reste à raccorder au paquet
  (`launcher/INTEGRATION_CONTRACT.md` §11).
- **Distribution.** L'installateur et la distribution des composants ne sont pas
  livrés (`launcher/PACKAGING.md`, `installer/`).

L'état daté de ces points est tenu dans
[`governance/LIVEX-CURRENT-STATUS.md`](governance/LIVEX-CURRENT-STATUS.md).

## Sources

- [`launcher/README.md`](launcher/README.md) — rôle du Launcher, commandes de lancement.
- [`launcher/COMPONENTS.md`](launcher/COMPONENTS.md) — modèle de composants, session V2.
- [`launcher/USER_INTERFACE.md`](launcher/USER_INTERFACE.md) — modes Hôte et Viewer, commandes.
- [`launcher/INTEGRATION_CONTRACT.md`](launcher/INTEGRATION_CONTRACT.md) — relais des commandes, limites.
- [`launcher/PACKAGING.md`](launcher/PACKAGING.md) — installation, diagnostic.
- [`launcher/PACKAGE_FORMAT.md`](launcher/PACKAGE_FORMAT.md) — paquet `.livexp`, manifeste.
- [`prism/MANUAL_RUN.md`](prism/MANUAL_RUN.md) — recettes sans Launcher.
- [`INSTALLATION.md`](INSTALLATION.md) — construction depuis le dépôt.
