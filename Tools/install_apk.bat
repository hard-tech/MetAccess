@echo off
setlocal
rem ==========================================================================
rem  MetAccess - installation de l'APK sur le Meta Quest via adb
rem  Usage : install_apk.bat [chemin\vers\fichier.apk]
rem  adb est cherche dans le PATH, puis dans SideQuest, puis dans le SDK Unity.
rem ==========================================================================
set PROJECT=%~dp0..
set APK=%~1
if "%APK%"=="" set APK=%PROJECT%\Builds\MetAccess-1.0.0.apk

call :findadb
if "%ADB%"=="" (
  echo [ERREUR] adb introuvable. Installez SideQuest ou Android Platform Tools.
  exit /b 1
)
if not exist "%APK%" (
  echo [ERREUR] APK introuvable : "%APK%"
  exit /b 1
)
echo Appareils connectes :
"%ADB%" devices
echo.
echo Si l'appareil apparait "unauthorized", mettez le casque et acceptez le debogage USB.
echo Installation de "%APK%" ...
"%ADB%" install -r "%APK%"
if errorlevel 1 (
  echo [ERREUR] Installation impossible. Si la signature differe : adb uninstall fr.processi.metaccess
  exit /b 1
)
echo [OK] Installe. Dans le casque : Bibliotheque ^> Sources inconnues ^> MetAccess
exit /b 0

:findadb
set ADB=
where adb >nul 2>nul && (set ADB=adb& goto :eof)
if exist "%LOCALAPPDATA%\Programs\SideQuest\resources\app.asar.unpacked\build\platform-tools\adb.exe" set ADB=%LOCALAPPDATA%\Programs\SideQuest\resources\app.asar.unpacked\build\platform-tools\adb.exe& goto :eof
if exist "%APPDATA%\SideQuest\platform-tools\adb.exe" set ADB=%APPDATA%\SideQuest\platform-tools\adb.exe& goto :eof
if exist "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" set ADB=C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe& goto :eof
goto :eof
