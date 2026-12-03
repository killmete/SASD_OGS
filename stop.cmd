@echo off
rem Double-click to stop the GameStore API and Web UI (see stop.ps1).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0stop.ps1"
pause
