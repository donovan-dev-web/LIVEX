@echo off
REM SPDX-FileCopyrightText: 2026 Donovan Chartrain
REM SPDX-License-Identifier: GPL-3.0-or-later
setlocal
REM L'interpréteur livré fait foi : la distribution embarque Python dans
REM runtime\ et ne dépend d'aucun Python installé sur la machine.
REM Les variables d'environnement d'un Python système sont retirées pour que
REM l'interpréteur embarqué ne charge rien d'ailleurs.
set "PYTHONHOME="
set "PYTHONPATH="
REM Aucun bytecode écrit dans l'installation : les __pycache__ ne sont pas
REM inventoriés et empêcheraient une désinstallation complète.
set "PYTHONDONTWRITEBYTECODE=1"
set "component_dir=%~dp0"
if exist "%component_dir%runtime\python.exe" (
  "%component_dir%runtime\python.exe" "%component_dir%echos\launcher.py" %*
) else if exist "%component_dir%.venv\Scripts\python.exe" (
  "%component_dir%.venv\Scripts\python.exe" "%component_dir%echos\launcher.py" %*
) else (
  python "%component_dir%echos\launcher.py" %*
)
exit /b %errorlevel%
