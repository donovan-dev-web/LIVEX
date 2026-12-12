# REV-70 — ECHOS autonome, et les faux contrôles arrêtés

**Date** : 12 décembre 2026
**Composant** : ECHOS (distribution), installateur (`prerequisites`, désinstallation, association `.livexp`), recette G6
**Décision du propriétaire** : on embarque Python dans la distribution ; un installateur qui exige d'installer Python à la main n'est pas un installateur.
**Statut** : [VÉRIFIÉ — ECHOS démarre sans Python système, préflight réel, désinstallation propre, sept contrôles repassés]

---

## 1. Ce qui est embarqué

ECHOS porte désormais son interpréteur. Le dossier livré est `components/echos/runtime/`.

| Élément | Valeur |
| :-- | :-- |
| Interpréteur | Python **3.12.10** « embeddable », archive officielle `python-3.12.10-embed-amd64.zip`, win-x64 |
| Empreinte de l'archive | `4acbed6dd1c744b0376e3b1cf57ce906f9dc9e95e68824584c8099a63025a3c3` |
| Taille de l'archive | 11 133 606 octets |
| Dépendances | celles de `echos/requirements.txt`, installées dans `runtime/Lib/site-packages/` : `fastapi`, `uvicorn`, `pydantic`, `httpx`, `websockets`, `pyarrow` |
| Définition des chemins | `runtime/python312._pth` : `python312.zip`, `.`, `Lib\site-packages`, `..` — **aucun chemin absolu** |
| Lancement | `echos-launcher.cmd` essaie `runtime\python.exe` d'abord, puis `.venv`, puis `python` |

Le `.venv` de développement **n'est plus livré** : il portait `home = C:\Users\donoWin\…` et aucun `python312.dll`, donc il ne démarrait que sur la machine qui l'avait construit. Le script de construction l'exclut explicitement.

`echos-launcher.cmd` neutralise aussi `PYTHONHOME` et `PYTHONPATH` avant de lancer l'interpréteur : un Python système installé sur la machine ne peut pas détourner le chargement des modules. `echos-launcher` (Linux) fait de même avec `unset`.

## 2. La taille de la distribution

| État | Fichier | Octets |
| :-- | :-- | --: |
| Avant | `LIVEX-1.0.0-win-x64-full.zip` | 272 817 873 |
| Après | `LIVEX-1.0.0-win-x64-full.zip` | 279 173 303 (après le correctif du § 6) |
| Écart | — | **+6 354 830 (+2,3 %)** |

L'écart est faible parce que le `.venv` livré pesait déjà le poids des dépendances (pyarrow comprise). Ce qui s'ajoute réellement, c'est l'interpréteur : `python.exe`, `python312.dll`, la bibliothèque standard compressée. Ce qui disparaît, c'est un dossier lié à une machine.

Empreinte du nouveau paquet : `1d03196fcaceffec2ef65cc16a81eda1d6045df1c214e6b7ade7b1f9c42d65f1` (600 octets de plus que `1b62bb2c…` : le correctif du § 6, deux lignes dans les lanceurs).

Contenu vérifié dans `packages/echos-0.1.0-win-x64.zip` : **2 133** entrées sous `runtime/`, **0** entrée sous `.venv/`.

## 3. La preuve : ECHOS tourne sans Python système

Installation réelle du paquet complet (7 composants, 37 étapes, code `0`), puis lancement dans un environnement privé de tout Python :

```text
PATH        = C:\Windows\System32;C:\Windows          (aucun python, aucun dotnet)
PYTHONHOME  = C:\aucun-python                          (volontairement faux)
PYTHONPATH  = C:\aucun-python                          (volontairement faux)

echos-launcher.cmd --prism-stream ws://127.0.0.1:5199/data/read

GET http://127.0.0.1:5000/health/ready
{"status":"ok","component":"echos","analytics":"ready"}
```

Et le processus qui écoute est bien celui du paquet :

```text
Get-Process python | Select Id, Path
17948  C:\Users\donoWin\AppData\Local\Temp\g7\install\components\echos\runtime\python.exe
```

**Ce que cette preuve ne couvre pas**, et qu'il faut dire :

- elle part d'un poste où Python **est** installé ; elle prouve qu'ECHOS ne s'en sert pas, pas que le paquet fonctionne sur un disque qui n'en a jamais vu ;
- elle ne teste ni un compte sans droits particuliers, ni un poste sans pilote graphique, ni une machine virtuelle neuve ;
- elle est Windows seulement. Sous Linux, aucun interpréteur n'est embarqué à cette date : `python3` reste requis, et le préflight le signale (voir § 5).

## 4. La preuve négative : un paquet sans interpréteur est refusé

Le paquet construit au tour précédent (celui qui livrait le `.venv`) a été repris tel quel, avec le nouvel installateur à côté :

```text
[Fail] prerequisites: ECHOS : interpréteur embarqué absent (runtime/python.exe); ECHOS : définition de chemins absente (runtime/python312._pth); ECHOS : dépendance embarquée absente (fastapi); … (pyarrow); ECHOS : la distribution ne contient aucun interpréteur embarqué
[Pass] payload: 4 composant(s)
PREFLIGHT_FAIL        (code 2)
```

Le contrôle attrape donc exactement le défaut qu'il devait attraper, et il le nomme. Sur le paquet corrigé, la même commande rend `[Pass] prerequisites` et `PREFLIGHT_OK`, code `0`.

## 5. Ce que les sondes de prérequis contrôlent maintenant

`WindowsPrerequisiteProbe` et `LinuxPrerequisiteProbe` ne rendent plus une liste vide : elles délèguent à `EchosRuntimeProbe`, qui ouvre l'archive d'ECHOS sélectionnée et vérifie :

| Contrôle | Défaut signalé |
| :-- | :-- |
| `runtime/python.exe` (ou `runtime/bin/python3` sous Linux) | `interpréteur embarqué absent` |
| `runtime/python312._pth` | `définition de chemins absente` |
| `runtime/Lib/site-packages/<module>/__init__.py` pour les six dépendances | `dépendance embarquée absente (<module>)` |
| au moins une entrée sous `runtime/` | `la distribution ne contient aucun interpréteur embarqué` |
| archive lisible | `archive illisible` |

Deux changements de comportement, volontaires :

- **le contrôle est réel même en `--check`** : il ne fait que lire l'archive, donc rien n'oblige à le simuler. Seuls `writable` et `process` restent `[Simulated]` en essai à blanc ;
- **la sonde reçoit les archives sélectionnées** (`PrerequisiteContext`), pas la machine. C'est le bon objet : la distribution est autonome, ce qui compte est ce qu'elle livre.

Cinq tests couvrent le contrôle (`EchosRuntimeProbeTests`) : archive complète, interpréteur absent, dépendance absente, archive d'un autre composant ignorée, archive illisible. Un sixième couvre le plan de désinstallation et ses deux résidus. Installateur : 121 → 127.

## 6. Les restes de désinstallation

| Reste constaté au tour précédent | Traitement | État vérifié |
| :-- | :-- | :-- |
| `core/installer/distribution.json` | supprimé explicitement par le plan de désinstallation | disparu |
| `livex-setup.exe.old` | l'image en cours d'exécution est déplacée dans `%TEMP%\livex-setup-parked.exe`, puis effacée au lancement suivant ; l'ancien `.old` dans l'installation est supprimé par le plan | disparu du dossier d'installation |
| clé `HKCU\Software\Classes\.livexp\OpenWithProgids` | la valeur puis la sous-clé vide puis la clé sont retirées | clé absente |
| dossier d'installation conservé (sous-répertoires vides) | une arborescence sans fichier est supprimée au lieu d'être conservée | dossier supprimé |
| dossier d'installation conservé parce que le processus y avait son répertoire courant | le processus se replace dans `%TEMP%` avant la suppression | dossier supprimé |

Un résidu n'est apparu qu'en lançant ECHOS avant de désinstaller : Python écrivait ses `__pycache__` dans `components/echos/echos/`, en dehors de l'inventaire. Ils comptaient comme fichiers étrangers et la désinstallation conservait l'arborescence. Les deux lanceurs posent maintenant `PYTHONDONTWRITEBYTECODE=1` : plus rien ne s'écrit dans l'installation pendant l'exécution. Vérifié : 0 `__pycache__` hors de `runtime/` après un lancement d'ECHOS.

Résultat mesuré, désinstallation lancée **depuis** le dossier d'installation, ECHOS ayant tourné juste avant (le cas exact de la recette) :

```text
UNINSTALL_EXIT=0
avertissements : 0
Test-Path …\Programs\LIVEX  →  False
reg query HKCU\Software\Classes\.livexp  →  clé absente
espace de travail  →  supprimé (portée C)
```

Seul subsiste `%TEMP%\livex-setup-parked.exe`, hors de l'installation, effacé au lancement suivant. Un exécutable ne peut pas s'effacer lui-même pendant qu'il tourne ; c'est la seule limite qui reste, et elle ne laisse rien dans l'arborescence du produit.

## 7. L'association `.livexp` : tranchée

**Décision : l'installateur crée l'association, et le guide le dit.** Elle a un usage réel — double-cliquer un paquet de campagne ouvre le Launcher — et le code la crée depuis toujours (`associate-package`). La contredire dans le guide était l'erreur, pas la fonctionnalité.

`docs/installer/GUIDE-UTILISATEUR.md` dit maintenant : l'installateur ne modifie ni le `PATH` ni les variables d'environnement, il déclare **une** association `.livexp` dans `HKCU`, et la désinstallation la retire. Ce que la recette vérifie en § 11.

## 8. La recette mise à jour

`docs/installer/RECETTE-G6.md` :

- § 3 : nouvelle taille et nouvelle empreinte, et la phrase qui dit que le paquet porte l'interpréteur ;
- § 5 : `[Pass] prerequisites` dans la sortie attendue, avec l'explication des deux seuls contrôles simulés ;
- § 10 : ECHOS lancé avec `PATH` vidé et `PYTHONHOME`/`PYTHONPATH` neutralisés, et le critère qui vérifie le chemin du processus (`…\echos\runtime\python.exe`) ;
- § 11 : désinstallation sans avertissement, dossier supprimé, clé absente, et la note sur l'image parquée dans `%TEMP%` ;
- § 12 : plus de « Python requis » ; le tableau dit ce que la distribution porte et ce que le préflight vérifie.

## 9. Version et périmètre du changement

La version du produit reste **1.0.0**. Le changement est un correctif de distribution et d'installateur avant livraison : il ne change ni contrat, ni protocole, ni version de composant. Aucun des sept composants ne change de version dans `installer/build/components.json`.

La monographie n'est pas touchée.

## 10. Les sept contrôles

| Contrôle | Résultat |
| :-- | :-- |
| PRISM (`prism/Prism.sln`) | 588 réussis, 0 échec (9 + 25 + 268 + 100 + 63 + 24 + 99) |
| SYNE (`syne/Syne.sln`) | 879 réussis, 0 échec (643 + 236) |
| Launcher (`launcher/Launcher.sln`) | 238 réussis, 4 ignorés, 0 échec (20 + 36 + 182) |
| Installateur (`installer/Setup.sln`) | **127** réussis, 0 échec (82 + 7 + 32 + 6) |
| `check_versions.py` | code 0 |
| `scripts/check_docs.py` | code 0, aucun écart bloquant, dettes inchangées |
| Site (`cd site && npm run build`) | code 0 |

## 11. Ce qui reste ouvert

- **Linux** : aucun interpréteur embarqué. La recette est Windows ; une distribution Linux autonome demande un équivalent embarquable, et le préflight échoue aujourd'hui sur un paquet Linux sans `runtime/`. C'est déclaré dans `COMPONENTS.md` et `SPECIFICATION.md`.
- **La machine vierge** : rien ici ne remplace un disque qui n'a jamais vu Python. La recette de Donovan reste la seule preuve de propreté, et elle est maintenant plus simple : plus rien à installer avant de lancer le paquet.
