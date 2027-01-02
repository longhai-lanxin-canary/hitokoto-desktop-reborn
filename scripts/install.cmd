@echo off
rem Hitokoto Desktop one-click installer for Windows (double-click friendly).
rem Runs scripts/install.ps1 from the main branch with ExecutionPolicy Bypass.
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -Command "irm https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.ps1 | iex"
set "RC=%ERRORLEVEL%"
echo.
if not "%RC%"=="0" echo Install failed with exit code %RC%.
pause
exit /b %RC%
