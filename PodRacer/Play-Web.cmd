@echo off
cd /d "%~dp0"
set "SANTA_PYTHON=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe"
if exist "%SANTA_PYTHON%" (
  "%SANTA_PYTHON%" serve.py
) else (
  python serve.py
)
pause
