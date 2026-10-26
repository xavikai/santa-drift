@echo off
rem Inicia sessio a Cloudflare (s obre el navegador per autoritzar Wrangler).
cd /d "%~dp0"
call npx.cmd --yes wrangler@latest login
call npx.cmd --yes wrangler@latest whoami > "%~dp0login-cloudflare.log" 2>&1
echo FI >> "%~dp0login-cloudflare.log"
