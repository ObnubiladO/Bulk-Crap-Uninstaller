@echo off
setlocal
cd /d "%~dp0"
pwsh -NoProfile -File "%~dp0validation\Publish-Windows.ps1"
exit /b %errorlevel%
