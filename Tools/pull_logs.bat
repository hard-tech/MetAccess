@echo off
setlocal
rem ==========================================================================
rem  MetAccess - recuperation des journaux CSV depuis le casque
rem  Copie /sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs
rem  dans Logs_Quest\<date_heure>
rem ==========================================================================
set PROJECT=%~dp0..
call :findadb
if "%ADB%"=="" (
  echo [ERREUR] adb introuvable. Installez SideQuest ou Android Platform Tools.
  exit /b 1
)
for /f "tokens=1-3 delims=/.- " %%a in ("%date%") do set D=%%c%%b%%a
for /f "tokens=1-2 delims=:., " %%a in ("%time%") do set T=%%a%%b
set T=%T: =0%
set DEST=%PROJECT%\Logs_Quest\%D%_%T%
mkdir "%DEST%" 2>nul
"%ADB%" pull /sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs "%DEST%"
if errorlevel 1 (
  echo [ERREUR] Recuperation impossible. Casque branche et debogage USB autorise ?
  exit /b 1
)
echo [OK] Journaux copies dans "%DEST%"
start "" "%DEST%"
exit /b 0

:findadb
set ADB=
where adb >nul 2>nul && (set ADB=adb& goto :eof)
if exist "%LOCALAPPDATA%\Programs\SideQuest\resources\app.asar.unpacked\build\platform-tools\adb.exe" set ADB=%LOCALAPPDATA%\Programs\SideQuest\resources\app.asar.unpacked\build\platform-tools\adb.exe& goto :eof
if exist "%APPDATA%\SideQuest\platform-tools\adb.exe" set ADB=%APPDATA%\SideQuest\platform-tools\adb.exe& goto :eof
if exist "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" set ADB=C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe& goto :eof
goto :eof
