@echo off
setlocal
rem ==========================================================================
rem  MetAccess - generation de l'APK Meta Quest en ligne de commande
rem  Usage : build_apk.bat          (APK de production)
rem          build_apk.bat dev      (Development Build)
rem  Ouvrez le projet une premiere fois dans Unity (configuration + redemarrage)
rem  avant d'utiliser ce script.
rem ==========================================================================
set UNITY_VERSION=6000.3.29f1
set UNITY_EXE=C:\Program Files\Unity\Hub\Editor\%UNITY_VERSION%\Editor\Unity.exe
set PROJECT=%~dp0..
for %%I in ("%PROJECT%") do set PROJECT=%%~fI

if not exist "%UNITY_EXE%" (
  echo [ERREUR] Unity introuvable : "%UNITY_EXE%"
  echo Modifiez la variable UNITY_EXE en tete de ce fichier.
  exit /b 1
)
if not exist "%PROJECT%\Builds" mkdir "%PROJECT%\Builds"

set EXTRA=
if /I "%1"=="dev" set EXTRA=-metaccessDev

echo Generation de l'APK MetAccess (cela peut prendre 10 a 20 minutes la premiere fois)...
"%UNITY_EXE%" -batchmode -quit -projectPath "%PROJECT%" -buildTarget Android ^
  -executeMethod ProcessI.MetAccess.EditorTools.MetAccessBuild.BuildFromCommandLine %EXTRA% ^
  -logFile "%PROJECT%\Builds\build.log"

if errorlevel 1 (
  echo [ERREUR] Echec du build. Consultez Builds\build.log
  exit /b 1
)
echo [OK] APK genere dans "%PROJECT%\Builds"
dir /b "%PROJECT%\Builds\*.apk"
endlocal
