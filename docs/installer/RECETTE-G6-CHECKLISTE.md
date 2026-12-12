# Recette G6 — liste de contrôle

Une page, dix étapes, dans l'ordre. Chaque commande ci-dessous a été exécutée le 12 décembre 2026
sur le paquet décrit ici. Le fichier à remplir : [`RECETTE-G6-RESULTATS.md`](RECETTE-G6-RESULTATS.md).

## Avant de commencer — la machine neuve

Ouvrir **PowerShell** (pas besoin d'administrateur) et lancer ces quatre lignes. Elles doivent
donner exactement ceci. Si une seule diffère, arrêter et le dire : la recette ne prouve plus rien.

```powershell
where.exe python; where.exe dotnet          # Attendu : aucun chemin
Test-Path "$env:LOCALAPPDATA\Programs\LIVEX" # Attendu : False
reg query HKCU\Software\Classes\.livexp     # Attendu : « clé introuvable »
[math]::Round((Get-PSDrive C).Free/1GB)      # Attendu : au moins 10 (Go libres)
```

## Le paquet à copier

Copier **le fichier zip entier**, rien d'autre, depuis la machine de construction :

```text
D:\LIVEX\dist\LIVEX-1.0.0-win-x64-full.zip
279 173 303 octets
SHA256 1d03196fcaceffec2ef65cc16a81eda1d6045df1c214e6b7ade7b1f9c42d65f1
```

Ne copier **pas** `livex-setup.exe` seul : il ne peut pas installer sans `packages/`.
Le zip contient les 13 fichiers de la distribution : `livex-setup.exe`, `distribution.json`,
`packages/` (6 archives), `LICENSE`, `NOTICE`, `THIRD-PARTY-NOTICES.md`, `LISEZ-MOI.txt`.

## Les dix étapes

| # | Ce qu'il tape | Ce qu'il doit voir | Code |
| :-- | :-- | :-- | :-- |
| 1 | `(Get-Item "C:\LIVEX-recette\LIVEX-1.0.0-win-x64-full.zip").Length` et `(Get-FileHash "C:\LIVEX-recette\LIVEX-1.0.0-win-x64-full.zip" -Algorithm SHA256).Hash` | `279173303` et `1D03196FCACEFFEC2EF65CC16A81EDA1D6045DF1C214E6B7ADE7B1F9C42D65F1` | — |
| 2 | `Expand-Archive -Path "C:\LIVEX-recette\LIVEX-1.0.0-win-x64-full.zip" -DestinationPath "C:\LIVEX-recette\dist" -Force` puis `(Get-ChildItem "C:\LIVEX-recette\dist\packages").Count` | `6`, et `livex-setup.exe` présent | — |
| 3 | `cd C:\LIVEX-recette\dist` puis `.\livex-setup.exe --check` | `[Pass] prerequisites`, `[Pass] payload: 4 composant(s)`, `PREFLIGHT_OK` | `0` |
| 4 | `.\livex-setup.exe --unattended --config .\answers.json` (contenu ci-dessous) | `[37/37] complete` puis `Installation terminée.` | `0` |
| 5 | `cd "$env:LOCALAPPDATA\Programs\LIVEX\core\launcher"` puis `.\livex-launcher.exe --check` | 8 lignes `[OK  ]`, dont `moteur : SYNE 0.19.0 présent` | `0` |
| 6 | `cd "$env:LOCALAPPDATA\Programs\LIVEX"` puis `.\components\prism-host\bin\prism-host.exe --info` | `{"id":"prism-host","version":"2.0.0-preview.1","protocolVersion":1}` | `0` |
| 7 | fenêtre 2 : `.\components\prism-host\bin\prism-host.exe --autostart --content components\prism-content --control-port 5099 --read-port 5100 --ticks-per-second 10 --work-dir "$env:TEMP\livex-recette"` (laisser ouverte) puis, fenêtre 1 : `Invoke-RestMethod http://127.0.0.1:5099/health/ready` | `status : ready` | — |
| 8 | `.\components\prism-viewer\bin\Prism.Viewer.exe --connect ws://127.0.0.1:5100/data/read --screenshot "$env:TEMP\viewer.png" --screenshot-when-tick 30 --assets .\assets` puis `(Get-Item "$env:TEMP\viewer.png").Length` | `PRISM viewer screenshot written to …` et une taille de l'ordre de 200 000 octets | `0` |
| 9 | fenêtre 3 : `cd "$env:LOCALAPPDATA\Programs\LIVEX\components\echos"`, puis `$env:PATH="C:\Windows\System32;C:\Windows"; $env:PYTHONHOME="C:\aucun-python"; $env:PYTHONPATH="C:\aucun-python"`, puis `.\echos-launcher.cmd --prism-stream ws://127.0.0.1:5100/data/read` ; fenêtre 4 : `Invoke-RestMethod http://127.0.0.1:5000/health/ready` et `Get-Process python \| Select-Object -ExpandProperty Path` | `analytics : ready`, et le chemin du processus se termine par `\components\echos\runtime\python.exe` | — |
| 10 | `Ctrl+C` dans les fenêtres 2 et 3, puis `Get-Process \| Where-Object { $_.ProcessName -match "prism\|livex\|echos\|python" }`, puis `.\livex-setup.exe --uninstall --scope c --confirm-workspace`, puis `Test-Path "$env:LOCALAPPDATA\Programs\LIVEX"` et `reg query HKCU\Software\Classes\.livexp` | aucune ligne de processus ; `Désinstallation terminée.` **sans aucune ligne `[Warn]`** ; `False` ; clé introuvable | `0` |

**Le fichier `answers.json`** de l'étape 4, à écrire dans `C:\LIVEX-recette\dist\answers.json` :

```json
{
  "installDir": "C:\\Users\\<ton-compte>\\AppData\\Local\\Programs\\LIVEX",
  "workspaceDir": "C:\\Users\\<ton-compte>\\LIVEX\\workspace",
  "dataRoot": "C:\\Users\\<ton-compte>\\AppData\\Local\\LIVEX",
  "components": ["launcher", "syne", "echos", "prism-host", "prism-viewer", "prism-content", "resources"],
  "acceptLicense": true,
  "desktopShortcut": false,
  "launchAfterInstall": false
}
```

Les étapes 7 et 9 lancent un serveur : elles restent ouvertes jusqu'à l'étape 10.

## Trois choses à savoir pendant l'exécution

- Une ligne `[Simulated]` sur `writable` et `process` à l'étape 3 est **normale** : `--check` ne
  simule que ces deux contrôles. `prerequisites`, lui, est réel.
- À l'étape 9, le `PATH` vidé est voulu. ECHOS ne doit pas trouver de Python système.
- Si une étape échoue, s'arrêter là. Noter le numéro, coller la sortie, et ne pas continuer :
  les étapes suivantes supposent les précédentes réussies.
