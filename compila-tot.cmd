@echo off
rem Compila (amb validacio) Santa Drift i Santa Drift Racer per al web. Cal tenir Unity tancat.
cd /d "%~dp0"
echo INICI %date% %time%> compila-tot.log
call Unity\work\build-web.cmd
echo UNITY %errorlevel%>> compila-tot.log
type Unity\work\build-status.txt>> compila-tot.log
cd /d "%~dp0"
call PodRacer\work\build-web.cmd
echo RACER %errorlevel%>> compila-tot.log
type PodRacer\work\build-status.txt>> compila-tot.log
echo FI %date% %time%>> compila-tot.log
