@echo off
rem Doble clic aqui para instalar lo necesario, compilar y abrir MiBilletera.
rem Ejecuta instalar.ps1 sin cambiar la politica de ejecucion de PowerShell de tu equipo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0instalar.ps1" %*
echo.
pause
