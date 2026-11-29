@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Launch\Service.ps1" -Action Start -Port 33448 -DemoNovember
if errorlevel 1 pause
