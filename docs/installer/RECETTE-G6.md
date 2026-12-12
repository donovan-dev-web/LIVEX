# Recette G6 — installer LIVEX sur une machine propre

**Composant** : LIVEX (distribué, installateur, Launcher, PRISM, ECHOS)
**Statut** : [À EXÉCUTER SUR MACHINE VIERGE] — la part automatisable a été exécutée le 12 décembre 2026 (`docs/reviews/REV-69-RECETTE-G6-2026-12-12.md`)
**Dernière mise à jour** : 12 décembre 2026
**Dépend de** : [`COMMANDES.md`](COMMANDES.md), [`SPECIFICATION.md`](SPECIFICATION.md) `INS-A-01`, `docs/governance/PORTES-G0-G8.md` § G6

---

## 1. Ce que cette recette prouve

La porte **G6** décide que la pile complète se lance, s'observe et s'installe. Cette recette
prouve la partie « s'installe » sur une machine qui n'a jamais vu le projet : un poste
Windows neuf, un compte ordinaire, aucun outil de développement installé.

Chaque étape porte un **critère de réussite** : une sortie attendue et un code de retour.
Une étape sans le code attendu est un échec, même si l'écran paraît correct.

> **Règle de la recette** : on ne répare rien pendant la recette. Un échec se note, avec sa
> sortie exacte. Une recette corrigée en cours de route ne prouve plus l'installateur.

## 2. La machine

| Élément | Exigence |
| :-- | :-- |
| Système | Windows 11 x64, à jour, session ouverte |
| Compte | compte **standard**, sans droit administrateur |
| Disque | 10 Go libres |
| Réseau | coupé pour la recette (le socle s'installe hors ligne) |
| État | aucun .NET, aucun Python, aucun LIVEX, aucune trace des essais précédents |

Une machine virtuelle convient. Ce qui compte n'est pas la virtualisation, c'est que le
disque et le compte n'aient **jamais** porté le projet.

## 3. Le paquet

Le paquet est produit par `scripts/release/build-release.ps1` :

```powershell
pwsh scripts/release/build-release.ps1 -Version 1.0.0 -Rid win-x64 -Profile full
```

Il produit `dist/LIVEX-1.0.0-win-x64-full.zip`. Le profil `full` embarque les sept
composants : la recette n'a donc besoin d'aucun réseau.

| Contrôle du paquet | Commande | Attendu |
| :-- | :-- | :-- |
| Taille | `(Get-Item .\LIVEX-1.0.0-win-x64-full.zip).Length` | 279 661 060 octets |
| Empreinte | `Get-FileHash .\LIVEX-1.0.0-win-x64-full.zip -Algorithm SHA256` | `D7634E3E976778C3A86BEECF2ED1599DB34F562F671CE3C1E29D057C2727C678` |

Ces deux valeurs sont celles du paquet reconstruit le 12 décembre 2026 après les corrections
de recette ([REV-71](../reviews/REV-71-RECETTE-G6-CORRECTIONS-2026-12-12.md)). Le paquet
précédent (279 173 303 octets, `1D03196F…65F1`) ne contient pas ces corrections.

Le paquet porte l'interpréteur Python d'ECHOS : il n'exige aucun Python installé,
et la machine de recette peut rester vierge.

**Critère** : les deux valeurs concordent. Sinon, le paquet n'est pas celui de cette recette.

Décompresser dans un dossier de travail, par exemple `C:\LIVEX-recette\dist`. Le dossier
contient `livex-setup.exe`, `distribution.json`, `packages/`, `LICENSE`, `NOTICE`,
`THIRD-PARTY-NOTICES.md`, `LISEZ-MOI.txt`.

## 4. Étape 0 — constater que la machine est propre

Ouvrir PowerShell et lancer :

```powershell
where.exe dotnet
where.exe python
where.exe py
Test-Path "$env:LOCALAPPDATA\Programs\LIVEX"
reg query HKCU\Software\Classes\.livexp
```

**Attendu** : les trois `where.exe` ne trouvent rien (`INFO: Could not find files…`),
`Test-Path` rend `False`, `reg query` rend une erreur.

**Critère** : aucune des cinq sorties ne trouve le projet ni un runtime. Si l'une trouve
quelque chose, la machine n'est pas propre : noter quoi, et s'arrêter là.

## 5. Étape 1 — préflight de la distribution

```powershell
cd C:\LIVEX-recette\dist
.\livex-setup.exe --check
```

**Attendu** (sortie exacte, l'ordre compte) :

```text
[Pass] license
[Pass] platform: win-x64
[Pass] path-policy
[Pass] workspace
[Pass] overlap
[Simulated] writable: Vérification simulée.
[Simulated] process: Vérification simulée.
[Pass] prerequisites
[Pass] manifest: 7 composants
[Pass] requirements
[Pass] payload: 4 composant(s)
PREFLIGHT_OK
```

**Critère** : `PREFLIGHT_OK` et code de retour `0`.

```powershell
$LASTEXITCODE   # doit afficher 0
```

> **À savoir** : `--check` est un essai à blanc. `writable` et `process` y sont **simulés**,
> parce qu'un essai à blanc n'écrit rien et n'arrête aucun processus. `prerequisites` est
> réel : il lit l'archive d'ECHOS et vérifie l'interpréteur embarqué et ses six
> dépendances. Les droits réels ne sont donc vérifiés qu'à l'installation : c'est pourquoi
> l'étape 2 n'est pas facultative.

## 6. Étape 2 — installation sans interaction

Créer `answers.json` :

```json
{
  "installDir": "C:/Users/<utilisateur>/AppData/Local/Programs/LIVEX",
  "workspaceDir": "C:/Users/<utilisateur>/Documents/LIVEX/workspace",
  "dataRoot": "C:/Users/<utilisateur>/AppData/Local/LIVEX",
  "components": ["launcher", "syne", "echos", "prism-host", "prism-viewer", "prism-content", "resources"],
  "acceptLicense": true,
  "desktopShortcut": false,
  "launchAfterInstall": false
}
```

Remplacer `<utilisateur>` par le nom du compte. Les chemins sont **absolus**.

```powershell
cd C:\LIVEX-recette\dist
.\livex-setup.exe --unattended --config .\answers.json
```

**Attendu** : une suite de lignes `[n/37] …` (extraction, écriture, raccourcis, enregistrement),
puis :

```text
[37/37] complete
Journal : C:\Users\<utilisateur>\AppData\Local\LIVEX\logs\installer-<horodatage>.log
Installation terminée.
```

**Critère** : code `0` et le dossier d'installation contient `core/`, `components/`,
`assets/`, `contracts/`, `livex-setup.exe`, `LICENSE`, `NOTICE`.

```powershell
Get-ChildItem "$env:LOCALAPPDATA\Programs\LIVEX" | Select-Object Name
Get-ChildItem "$env:LOCALAPPDATA\Programs\LIVEX\components" | Select-Object Name
```

**Attendu** : `echos`, `prism-content`, `prism-host`, `prism-viewer`, `syne`.

> **Ce qui doit échouer proprement** : une deuxième installation dans une autre arborescence
> est refusée — `LIVEX 1.0.0 est déjà installé dans … ; utilisez --repair ou désinstallez
> d'abord.`, code `2`. Une distribution sans `packages/` est refusée au préflight :
> `[Fail] payload: Charge utile incomplète : …`, code `2`.

## 7. Étape 3 — diagnostic du Launcher installé

```powershell
cd "$env:LOCALAPPDATA\Programs\LIVEX\core\launcher"
.\livex-launcher.exe --check
```

**Attendu** : huit lignes `[OK  ]`, dont :

```text
[OK  ] exécution : livex-launcher 0.1.0 - .NET 10.0.x, Microsoft Windows 10.0.x
[OK  ] droits d'écriture : répertoire de données inscriptible : …\AppData\Local\LIVEX
[OK  ] espace disque : N Gio libres
[OK  ] moteur : SYNE 0.19.0 présent et exécutable : …\LIVEX\components\syne
[OK  ] ports : N port(s) déclaré(s), aucun conflit
```

**Critère** : code `0`, aucune ligne `[FAIL]`, et la ligne `moteur` nomme SYNE.

## 8. Étape 4 — démarrer l'hôte PRISM

```powershell
cd "$env:LOCALAPPDATA\Programs\LIVEX"
.\components\prism-host\bin\prism-host.exe --info
```

**Attendu** :

```json
{"id":"prism-host","version":"2.0.0-preview.1","protocolVersion":1}
```

Puis démarrer le monde :

```powershell
.\components\prism-host\bin\prism-host.exe --autostart --content components\prism-content `
    --control-port 5099 --read-port 5100 --ticks-per-second 10 --work-dir "$env:TEMP\livex-g6\work"
```

Dans un second PowerShell :

```powershell
Invoke-RestMethod http://127.0.0.1:5099/health/ready
```

**Attendu** : `status` vaut `ready`.

**Critère** : l'hôte répond `ready` en moins de dix secondes, sans fenêtre.

## 9. Étape 5 — vérifier le viewer

```powershell
cd "$env:LOCALAPPDATA\Programs\LIVEX"
.\components\prism-viewer\bin\Prism.Viewer.exe --connect ws://127.0.0.1:5100/data/read `
    --screenshot "$env:TEMP\livex-g6\viewer.png" --screenshot-when-tick 30 `
    --assets "$env:LOCALAPPDATA\Programs\LIVEX\assets"
```

**Attendu** : une fenêtre s'ouvre quelques secondes, puis :

```text
PRISM viewer screenshot written to …\livex-g6\viewer.png
```

**Critère** : code `0`, le fichier PNG existe et pèse plus de 100 Ko, et son en-tête affiche
`MODE: LIVE CLIENT`, `SEED 12345`, `SIZE 256 X 256`, `TICK` supérieur à 0,
`STATUS: WORLD READY 256X256`. Une image noire ou un `STATUS` d'erreur est un échec.

> Sur une machine sans pilote graphique correct, la fenêtre peut s'ouvrir en rendu logiciel :
> c'est acceptable si l'image et le HUD sont corrects. Une fenêtre qui ne s'ouvre pas du tout
> est un échec à noter avec le message exact.

## 10. Étape 6 — démarrer ECHOS

ECHOS porte son propre interpréteur : aucun Python système n'est nécessaire. Pour le
prouver, on retire Python du `PATH` et on neutralise les variables qu'un Python système
pourrait imposer.

```powershell
cd "$env:LOCALAPPDATA\Programs\LIVEX\components\echos"
$env:PATH = "$env:SystemRoot\System32;$env:SystemRoot"
$env:PYTHONHOME = "C:\aucun-python"
$env:PYTHONPATH = "C:\aucun-python"
.\echos-launcher.cmd --prism-stream ws://127.0.0.1:5100/data/read
```

Dans un troisième PowerShell :

```powershell
Invoke-RestMethod http://127.0.0.1:5000/health/ready
```

**Attendu** :

```json
{"status":"ok","component":"echos","analytics":"ready"}
```

**Critère** : `status` vaut `ok`, `analytics` vaut `ready`, et le processus qui écoute
appartient à l'installation :

```powershell
Get-Process python | Select-Object Id, Path
# Path = …\LIVEX\components\echos\runtime\python.exe
```

Un `Path` qui pointerait vers `AppData\Local\Programs\Python` ou `WindowsApps` est un
échec : c'est un Python de la machine, pas celui du paquet.

## 11. Étape 7 — arrêt propre, puis désinstallation

Fermer la fenêtre du viewer, arrêter l'hôte et ECHOS avec `Ctrl+C` dans leur console. Puis :

```powershell
Get-Process | Where-Object { $_.ProcessName -match "prism|livex|echos|python" }
```

**Attendu** : aucune ligne. **Critère** : aucun processus restant.

```powershell
cd "$env:LOCALAPPDATA\Programs\LIVEX"
.\livex-setup.exe --uninstall --scope c --confirm-workspace
```

**Attendu** :

```text
Journal : …\logs\installer-<horodatage>.log
Désinstallation terminée.
```

**Critère** : code `0`, **aucune ligne `[Warn]`**, et le dossier d'installation a disparu.

Vérifier ensuite :

```powershell
Test-Path "$env:LOCALAPPDATA\Programs\LIVEX"
reg query HKCU\Software\Classes\.livexp
```

**Attendu** : `False`, et la clé `.livexp` a disparu. Vérifié le 12 décembre 2026 :
installation supprimée, espace de travail supprimé, clé `.livexp` retirée, zéro avertissement.

> **Seul reste, et il est hors de l'installation** : l'exécutable de désinstallation ne peut
> pas s'effacer lui-même pendant qu'il tourne. Il est déplacé dans
> `%TEMP%\livex-setup-parked.exe` et effacé au prochain lancement de l'installateur. Le
> dossier d'installation, lui, est vide puis supprimé.

## 12. Ce que la recette peut attendre — constat du 12 décembre 2026

| Point | Constat | Conséquence sur une machine vierge |
| :-- | :-- | :-- |
| Python pour ECHOS | `runtime/` porte l'interpréteur embarquable officiel 3.12.10 et les six dépendances ; `echos-launcher.cmd` lance cet interpréteur, jamais un `python` du `PATH` | **aucun Python à installer** |
| Contrôle des prérequis | `prerequisites` lit l'archive d'ECHOS : interpréteur, `python312._pth`, `fastapi`, `uvicorn`, `pydantic`, `httpx`, `websockets`, `pyarrow` | un paquet sans `runtime/` est refusé avant toute écriture, code `2` |
| `.NET` | l'installateur, le Launcher, SYNE, l'hôte et le viewer sont publiés en autonomes | **aucun .NET à installer** |
| Droits | installation dans `%LOCALAPPDATA%`, compte standard | aucune élévation demandée |

**Ce que la recette prouve encore malgré tout** : elle vérifie que rien de tout cela n'est
présent sur la machine. C'est sa valeur : elle ne suppose pas l'absence, elle la constate.

## 13. Ce que Donovan doit lancer, dans cet ordre

1. **Préparer la machine** : Windows 11 x64 neuf, compte standard, 10 Go libres, réseau
   coupé, aucun .NET, aucun Python, aucun LIVEX. Noter la version exacte de Windows.
2. **Constater la propreté** : étape 0 (§ 4). Renvoyer les cinq sorties.
3. **Vérifier le paquet** : taille et SHA256 (§ 3). Renvoyer les deux valeurs.
4. **Préflight** : `livex-setup.exe --check` (§ 5). Renvoyer la sortie complète et le code.
5. **Installer** : `--unattended --config answers.json` (§ 6). Renvoyer la fin de sortie, le
   code, et le journal `installer-*.log`.
6. **Diagnostic du Launcher** : `livex-launcher.exe --check` (§ 7). Renvoyer les huit lignes.
7. **Hôte PRISM** : `--autostart` puis `/health/ready` (§ 8). Renvoyer la réponse JSON.
8. **Viewer** : la capture `viewer.png` (§ 9). Renvoyer le PNG et la sortie.
9. **ECHOS** : `echos-launcher.cmd --prism-stream …` puis `/health/ready` (§ 10). Renvoyer la
   réponse JSON ou le message d'erreur exact avec son code.
10. **Arrêt et désinstallation** : § 11. Renvoyer la liste des processus restants (attendue
    vide) et la sortie de `--uninstall` avec son code.

**Ce qui clôt G6** : les dix sorties ci-dessus, datées, avec le code de retour de chaque
commande. Un échec à l'étape 6 ou 9 ferme la porte au lieu de l'ouvrir — et c'est un résultat.
