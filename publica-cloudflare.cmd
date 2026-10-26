@echo off
rem Publica Santa Drift i Santa Drift Racer a Cloudflare Pages i actualitza el servidor de sales.
cd /d "%~dp0"
set LOG=%~dp0publica-cloudflare.log
set CLOUDFLARE_ACCOUNT_ID=1a85c0fbcd9c29b2f59f9feb9d54d8eb
set WRANGLER_SEND_METRICS=false
echo INICI %date% %time% > "%LOG%"
call npx.cmd --yes wrangler@latest whoami >> "%LOG%" 2>&1
echo WHOAMI %errorlevel% >> "%LOG%"
call npx.cmd --yes wrangler@latest pages project create santa-drift --production-branch main >> "%LOG%" 2>&1
echo CREA_SANTA_DRIFT %errorlevel% >> "%LOG%"
call npx.cmd --yes wrangler@latest pages project create santa-drift-racer --production-branch main >> "%LOG%" 2>&1
echo CREA_RACER %errorlevel% >> "%LOG%"
call npx.cmd --yes wrangler@latest pages deploy web --project-name santa-drift --branch main --commit-dirty=true >> "%LOG%" 2>&1
echo PUBLICA_SANTA_DRIFT %errorlevel% >> "%LOG%"
call npx.cmd --yes wrangler@latest pages deploy santa-racer-web --project-name santa-drift-racer --branch main --commit-dirty=true >> "%LOG%" 2>&1
echo PUBLICA_RACER %errorlevel% >> "%LOG%"
call npx.cmd --yes wrangler@latest deploy --config online/wrangler.jsonc >> "%LOG%" 2>&1
echo PUBLICA_SALES %errorlevel% >> "%LOG%"
call npx.cmd --yes wrangler@latest pages project list >> "%LOG%" 2>&1
echo FI %date% %time% >> "%LOG%"
