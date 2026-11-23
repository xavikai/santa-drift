@echo off
setlocal
cd /d "%~dp0"
for /f "tokens=2" %%V in ('findstr /b "m_EditorVersion:" PodRacer\ProjectSettings\ProjectVersion.txt') do set "UNITY_VERSION=%%V"
if not defined SANTA_DRIFT_UNITY set "SANTA_DRIFT_UNITY=%ProgramFiles%\Unity\Hub\Editor\%UNITY_VERSION%\Editor\Unity.exe"
if not exist "%SANTA_DRIFT_UNITY%" (
  echo No s'ha trobat Unity %UNITY_VERSION%. Indica la ruta a SANTA_DRIFT_UNITY.
  exit /b 1
)
where node >nul 2>&1 || (
  echo Cal tenir Node.js per empaquetar el WebGL.
  exit /b 1
)
if not exist "PodRacer\work" mkdir "PodRacer\work"
"%SANTA_DRIFT_UNITY%" -batchmode -quit -projectPath "%~dp0PodRacer" -executeMethod SantaDrift.UnityDemo.EditorTools.MigrationBuild.ValidateAndBuild -logFile "%~dp0PodRacer\work\build-web.log"
if errorlevel 1 (
  echo La compilacio ha fallat. Consulta PodRacer\work\build-web.log.
  exit /b 1
)
node tools\package-web.mjs
exit /b %errorlevel%
