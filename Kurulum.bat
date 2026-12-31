@echo off
chcp 65001 >nul
title Digital Factory Simulator (DFS) - Kurulum Sihirbazi
echo ============================================================
echo   Digital Factory Simulator (DFS) - Kurulum Sihirbazi
echo ============================================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup.ps1" %*
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [HATA] Kurulum sirasinda bir hata olustu. Lutfen yukaridaki mesaji kontrol edin.
    pause
    exit /b %ERRORLEVEL%
)
echo.
pause
