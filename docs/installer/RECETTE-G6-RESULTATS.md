# Recette G6 — résultats

À remplir par Donovan, le 12 décembre 2026 ou après. Une ligne par étape, puis les sorties brutes.
La liste de contrôle : [`RECETTE-G6-CHECKLISTE.md`](RECETTE-G6-CHECKLISTE.md).

**Paquet** : `LIVEX-1.0.0-win-x64-full.zip`, 279 173 303 octets,
SHA256 `1d03196fcaceffec2ef65cc16a81eda1d6045df1c214e6b7ade7b1f9c42d65f1`
**Machine** : Windows neuf, compte : ____________________, date : ____ / ____ / ________
**Verdict** : `Réussite` / `Échec` : ____________

## Avant de commencer

| Contrôle | Constaté |
| :-- | :-- |
| `where.exe python` | ☐ aucun chemin &nbsp;&nbsp; ☐ trouvé : ____________________ |
| `where.exe dotnet` | ☐ aucun chemin &nbsp;&nbsp; ☐ trouvé : ____________________ |
| `Test-Path "$env:LOCALAPPDATA\Programs\LIVEX"` | ☐ `False` &nbsp;&nbsp; ☐ `True` |
| `reg query HKCU\Software\Classes\.livexp` | ☐ introuvable &nbsp;&nbsp; ☐ présent |
| Espace libre sur `C:` | ________ Go |

## Les dix étapes

| # | Étape | Attendu | Code retour obtenu | Conforme |
| :-- | :-- | :-- | :-- | :-- |
| 1 | Taille et empreinte du zip | `279173303`, `1D03196F…65F1` | — | ☐ oui ☐ non |
| 2 | Extraction | `packages` = `6` | — | ☐ oui ☐ non |
| 3 | `--check` | `PREFLIGHT_OK` | ____ | ☐ oui ☐ non |
| 4 | Installation | `[37/37] complete` | ____ | ☐ oui ☐ non |
| 5 | `livex-launcher --check` | 8 × `[OK  ]` | ____ | ☐ oui ☐ non |
| 6 | `prism-host --info` | `prism-host 2.0.0-preview.1`, protocole `1` | ____ | ☐ oui ☐ non |
| 7 | Hôte + `/health/ready` | `ready` | — | ☐ oui ☐ non |
| 8 | Vue + capture | PNG écrit, ~200 000 octets | ____ | ☐ oui ☐ non |
| 9 | ECHOS sans Python | `analytics: ready`, processus = `runtime\python.exe` | — | ☐ oui ☐ non |
| 10 | Arrêt + désinstallation | 0 processus, 0 `[Warn]`, dossier absent, clé absente | ____ | ☐ oui ☐ non |

## Sorties brutes

Coller sous chaque titre la sortie complète, sans la retoucher. Laisser vide une étape non atteinte.

### 1 — Taille et empreinte

```text

```

### 2 — Extraction

```text

```

### 3 — `--check`

```text

```

### 4 — Installation

```text

```

### 5 — `livex-launcher --check`

```text

```

### 6 — `prism-host --info`

```text

```

### 7 — Hôte + santé

```text

```

### 8 — Vue + capture

```text

```

### 9 — ECHOS sans Python

```text

```

### 10 — Arrêt + désinstallation

```text

```

## Ce qui reste après la désinstallation

```text
(colle ici la sortie des deux dernières commandes de l'étape 10)
```

## Observations libres

```text

```
