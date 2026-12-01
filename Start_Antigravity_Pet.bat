@echo off
cd /d "%~dp0"
if exist "app\AntigravityPet.exe" (
    start "" "app\AntigravityPet.exe"
) else (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Launch
)
