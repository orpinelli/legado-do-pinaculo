@echo off
title Atualizar mod SpireLegacy
cd /d "%~dp0"
if not exist "SpireLegacy.dll.novo" (
  echo Nenhuma atualizacao pendente.
  pause
  exit /b
)
echo Aguardando o Slay the Spire 2 ser fechado...
:espera
tasklist /FI "IMAGENAME eq SlayTheSpire2.exe" 2>nul | find /I "SlayTheSpire2.exe" >nul
if not errorlevel 1 (
  timeout /t 2 /nobreak >nul
  goto espera
)
timeout /t 2 /nobreak >nul
move /Y "SpireLegacy.dll.novo" "SpireLegacy.dll" >nul
if errorlevel 1 (
  echo Nao foi possivel atualizar. Feche o jogo e tente de novo.
  pause
  exit /b 1
)
if exist "SpireLegacy.manifesto.novo" move /Y "SpireLegacy.manifesto.novo" "SpireLegacy.json" >nul
echo Mod atualizado. Pode abrir o jogo.
pause
