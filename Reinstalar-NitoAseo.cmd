@echo off
chcp 65001 >nul
setlocal
rem ============================================================
rem  Reinstalar Nito-Aseo despues de la prueba de desinstalacion
rem  1) Devuelve los ajustes y los respaldos del registro
rem  2) Devuelve Programa\NitoAseo.exe si faltara
rem  3) Vuelve a instalar la copia en %LOCALAPPDATA%\Programs\Nito-Aseo
rem  4) Abre Nito-Aseo
rem  No borra nada: solo copia desde la carpeta "respaldo".
rem ============================================================
set "REPO=%~dp0"
set "RESP=%REPO%respaldo"
set "AJUSTES=%LOCALAPPDATA%\Nito-Aseo"
set "DEST=%LOCALAPPDATA%\Programs\Nito-Aseo"

if not exist "%RESP%\Programa\NitoAseo.exe" (
  echo No encuentro el respaldo en "%RESP%".
  pause
  exit /b 1
)

echo Reinstalando Nito-Aseo...

if exist "%RESP%\ajustes" (
  robocopy "%RESP%\ajustes" "%AJUSTES%" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
  if errorlevel 8 (echo   [!] No pude devolver los ajustes.) else (echo   Ajustes y respaldos del registro: listos.)
)

if not exist "%REPO%Programa\NitoAseo.exe" (
  robocopy "%RESP%\Programa" "%REPO%Programa" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
  echo   Programa\NitoAseo.exe: restaurado desde el respaldo.
)

robocopy "%REPO%Programa" "%DEST%" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 (
  echo   [!] No pude copiar Nito-Aseo a "%DEST%".
  pause
  exit /b 1
)
echo   Instalado en: %DEST%

start "" "%DEST%\NitoAseo.exe"
echo Listo.
timeout /t 3 >nul
