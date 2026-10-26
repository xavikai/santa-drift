@echo off
setlocal
cd /d "%~dp0.."
set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.4.9f1\Editor\Unity.exe"
set "STATUS=%~dp0build-status.txt"
tasklist /fi "imagename eq Unity.exe" | find /i "unity.exe" >nul && (echo UNITY_OBERT> "%STATUS%" & echo Tanca Unity i torna-ho a provar. & pause & exit /b 1)
echo COMPILANT %date% %time%> "%STATUS%"
rem La memoria cau de compilacio copiada de ..\Unity apunta a l'altra carpeta: s'aparta un sol cop.
taskkill /f /im bee_backend.exe >nul 2>&1
if not exist "%~dp0.bee-reset-dust" if exist "Library\Bee" (move "Library\Bee" "%~dp0_cache_antiga_Bee_dust" > "%~dp0bee-reset.log" 2>&1 && echo ok> "%~dp0.bee-reset-dust")
if not exist "%~dp0.bee-reset-dust" (echo ERROR_CACHE> "%STATUS%" & exit /b 1)
"%UNITY%" -batchmode -quit -projectPath "%cd%" -executeMethod SantaDrift.UnityDemo.EditorTools.MigrationBuild.ValidateAndBuild -logFile "%~dp0unity-build.log"
set "CODE=%ERRORLEVEL%"
if not "%CODE%"=="0" (echo ERROR_UNITY %CODE%> "%STATUS%" & exit /b %CODE%)
where node >nul 2>&1 || (echo OK_SENSE_NODE> "%STATUS%" & exit /b 0)
node "%cd%\..\tools\package-web.mjs" "%cd%\Builds\Web" "%cd%\..\dust-runners-web" > "%~dp0package-web.log" 2>&1
if errorlevel 1 (echo ERROR_PACKAGE> "%STATUS%" & exit /b 1)
echo OK %date% %time%> "%STATUS%"
