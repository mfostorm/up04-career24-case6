@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Launch\Service.ps1" -Action Stop -Port 33448
if errorlevel 1 pause
