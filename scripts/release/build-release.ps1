<#
.SYNOPSIS
    Construit localement la distribution LIVEX et son ZIP public.

.DESCRIPTION
    Aucune compilation n'a lieu dans GitHub Actions. Ce script publie les
    binaires, assemble le staging, compresse un ZIP par composant, écrit
    distribution.json puis produit un unique ZIP public dans dist/.

.PARAMETER Version
    Version du produit (ex. 1.0.0).

.PARAMETER Tag
    Tag de release utilisé dans les URLs des actifs externes (ex. livex-v1.0.0).

.PARAMETER Rid
    Identifiant de runtime : win-x64 ou linux-x64.

.PARAMETER Profile
    core (PRISM téléchargé) ou full (PRISM embarqué).

.PARAMETER Upload
    Téléverse le ZIP final et les actifs externes sur la release GitHub.

.EXAMPLE
    pwsh scripts/release/build-release.ps1 -Version 1.0.0 -Tag livex-v1.0.0 -Upload
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Tag = "livex-v$Version",
    [ValidateSet("win-x64", "linux-x64")][string]$Rid = "win-x64",
    [ValidateSet("core", "full")][string]$Profile = "core",
    [switch]$Upload,
    [switch]$SkipComponents
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$Staging = Join-Path $Root "dist/staging/$Rid"
$Python = if ($env:PYTHON) { $env:PYTHON } else { "python" }

# Python embarquable officiel, même version majeure que le projet : la
# distribution porte son propre interpréteur et ne demande rien à la machine.
# L'empreinte fige l'archive ; une archive différente arrête la construction.
$EmbeddedPythonVersion = "3.12.10"
$EmbeddedPythonUrl = "https://www.python.org/ftp/python/$EmbeddedPythonVersion/python-$EmbeddedPythonVersion-embed-amd64.zip"
$EmbeddedPythonSha256 = "4acbed6dd1c744b0376e3b1cf57ce906f9dc9e95e68824584c8099a63025a3c3"
$Cache = Join-Path $Root "dist/cache"

function Get-EmbeddedPythonArchive {
    New-Item -ItemType Directory -Force -Path $Cache | Out-Null
    $archive = Join-Path $Cache "python-$EmbeddedPythonVersion-embed-amd64.zip"
    if ((-not (Test-Path $archive)) -or ((Get-FileHash $archive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $EmbeddedPythonSha256)) {
        Write-Host "Téléchargement de Python $EmbeddedPythonVersion (embarquable, win-x64)" -ForegroundColor Cyan
        Invoke-WebRequest -Uri $EmbeddedPythonUrl -OutFile $archive
    }

    $hash = (Get-FileHash $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($hash -ne $EmbeddedPythonSha256) { throw "Empreinte de Python embarquable inattendue : $hash" }
    return $archive
}

function Install-EmbeddedPython([string]$Runtime, [string]$Requirements) {
    if (Test-Path $Runtime) { Remove-Item -LiteralPath $Runtime -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $Runtime | Out-Null
    Expand-Archive -LiteralPath (Get-EmbeddedPythonArchive) -DestinationPath $Runtime -Force

    # _pth : l'archive standard, le dossier de l'interpréteur, les dépendances
    # livrées, et le composant parent (pour `import echos`). Aucun chemin absolu.
    Set-Content -LiteralPath (Join-Path $Runtime "python312._pth") -Encoding ascii -Value @(
        "python312.zip",
        ".",
        "Lib\site-packages",
        "..",
        "# import site"
    )

    $sitePackages = Join-Path $Runtime "Lib/site-packages"
    New-Item -ItemType Directory -Force -Path $sitePackages | Out-Null
    & $Python -m pip install --quiet --target $sitePackages -r $Requirements
    if ($LASTEXITCODE -ne 0) { throw "Installation des dépendances ECHOS en échec" }
}

function Invoke-Step([string]$Name, [scriptblock]$Action) {
    Write-Host "==> $Name" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) {
        throw "Échec de l'étape : $Name (code $LASTEXITCODE)"
    }
}

function Publish-DotNet([string]$Project, [string]$Output) {
    if (Test-Path $Output) { Remove-Item -LiteralPath $Output -Recurse -Force }
    dotnet publish $Project -c Release -r $Rid --self-contained true -o $Output
}

New-Item -ItemType Directory -Force -Path $Staging | Out-Null

if (-not $SkipComponents) {
    Invoke-Step "Publication du Launcher" {
        Publish-DotNet (Join-Path $Root "launcher/Launcher.App/Launcher.App.csproj") (Join-Path $Staging "launcher")
    }

    Invoke-Step "Publication de l'installateur" {
        Publish-DotNet (Join-Path $Root "installer/Setup.App/Setup.App.csproj") (Join-Path $Staging "setup")
    }

    Invoke-Step "Publication de SYNE" {
        Publish-DotNet (Join-Path $Root "syne/Simulation.Console/Simulation.Console.csproj") (Join-Path $Staging "syne")
        # Le manifeste de composant accompagne toujours le binaire publié. Le staging
        # est à plat : ses chemins d'exécutable doivent l'être aussi, sinon le
        # Launcher cherche un binaire sous bin/Release/... qui n'existe pas.
        Copy-Item -LiteralPath (Join-Path $Root "syne/component.json") -Destination (Join-Path $Staging "syne/component.json") -Force
        & $Python (Join-Path $Root "scripts/release/flatten_staging_manifest.py") (Join-Path $Staging "syne/component.json") --windows Simulation.Console.exe --linux Simulation.Console
        if ($LASTEXITCODE -ne 0) { throw "Réécriture du manifeste SYNE impossible" }
    }

    # Composants V2 facultatifs : une machine sans les packs .NET nécessaires les
    # laisse absents plutôt que d'échouer, et la distribution les déclare alors
    # « indisponibles » (même règle que les actifs externes).
    Invoke-Step "Publication de PRISM V2 (hôte, viewer, pack de contenu)" {
        & $Python (Join-Path $Root "scripts/release/publish_prism_v2.py") --rid $Rid --staging $Staging
        if ($LASTEXITCODE -ne 0) {
            Write-Warning "PRISM V2 n'a pas pu être publié ; composants marqués indisponibles."
            $global:LASTEXITCODE = 0
        }
    }

    Invoke-Step "Staging d'ECHOS (interpréteur embarqué)" {
        $target = Join-Path $Staging "echos"
        if (Test-Path $target) { Remove-Item -LiteralPath $target -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        # Le .venv n'est jamais livré : il porte le chemin du Python du
        # constructeur et ne démarre pas sur une autre machine.
        $exclude = @(".venv", ".pytest_cache", "__pycache__", ".coverage", "htmlcov")
        Get-ChildItem -LiteralPath (Join-Path $Root "echos") -Force |
            Where-Object { $exclude -notcontains $_.Name } |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $target -Recurse -Force }

        if ($Rid -eq "win-x64") {
            Install-EmbeddedPython (Join-Path $target "runtime") (Join-Path $target "requirements.txt")
        }
        else {
            Write-Warning "linux-x64 : aucun interpréteur embarqué ; ECHOS demandera python3 sur la machine."
        }
    }

    
}

$SetupExe = if ($Rid -eq "win-x64") {
    Join-Path $Staging "setup/livex-setup.exe"
} else {
    Join-Path $Staging "setup/livex-setup"
}

Invoke-Step "Assemblage de la distribution" {
    & $Python (Join-Path $Root "scripts/release/build_distribution.py") `
        --rid $Rid `
        --profile $Profile `
        --tag $Tag `
        --version $Version `
        --staging $Staging `
        --setup-exe $SetupExe
}

$FinalZip = Join-Path $Root "dist/LIVEX-$Version-$Rid-$Profile.zip"
if (-not (Test-Path $FinalZip)) {
    throw "ZIP public introuvable : $FinalZip"
}

Write-Host "ZIP public : $FinalZip" -ForegroundColor Green
Get-Item $FinalZip | Format-List Name, Length, LastWriteTime

if ($Upload) {
    Invoke-Step "Téléversement du ZIP public" {
        gh release upload $Tag $FinalZip --clobber
    }
}
