@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Stand.ps1" start
if not errorlevel 1 start "" "https://localhost:7443/"
pause
