@echo off
rem Double-click to set up the database and start the GameStore API + Web UI (see run.ps1).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run.ps1" %*
if errorlevel 1 pause
