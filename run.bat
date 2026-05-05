@echo off
setlocal enabledelayedexpansion

:: ShopBot - Premium Run Script
:: ============================================================

set "TITLE=ShopBot - Automated Shopping Assistant"
title %TITLE%

:: Colors (PowerShell wrapper for aesthetics)
set "ESC="
set "RED=%ESC%[91m"
set "GREEN=%ESC%[92m"
set "YELLOW=%ESC%[93m"
set "BLUE=%ESC%[94m"
set "MAGENTA=%ESC%[95m"
set "CYAN=%ESC%[96m"
set "RESET=%ESC%[0m"

cls
powershell -NoProfile -Command "Write-Host '  ____  _                 ____        _   ' -ForegroundColor Magenta; Write-Host ' / ___| |__   ___  _ __ | __ )  ___ | |_ ' -ForegroundColor Magenta; Write-Host ' \___ \| ''_ \ / _ \| ''_ \|  _ \ / _ \| __|' -ForegroundColor Magenta; Write-Host '  ___) | | | | (_) | |_) | |_) | (_) | |_ ' -ForegroundColor Magenta; Write-Host ' |____/|_| |_|\___/| .__/|____/ \___/ \__|' -ForegroundColor Magenta; Write-Host '                   |_|  v1.0  by ShopBot   ' -ForegroundColor Magenta"
echo.
echo  %BLUE%============================================================%RESET%
echo  %CYAN%  Checking Environment and Launching ShopBot...%RESET%
echo  %BLUE%============================================================%RESET%
echo.

:: 1. Check .NET SDK
echo [%YELLOW%Step 1/4%RESET%] Verifying .NET 8 SDK...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo %RED%[ERROR] .NET SDK not found!%RESET%
    echo Please download and install .NET 8 SDK from:
    echo   https://dotnet.microsoft.com/download/dotnet/8.0
    echo.
    pause
    exit /b 1
)
for /f "tokens=1 delims=." %%a in ('dotnet --version') do set DOTNET_MAJOR=%%a
if %DOTNET_MAJOR% LSS 8 (
    echo %RED%[ERROR] .NET 8 or higher is required. Found version: %%a%RESET%
    pause
    exit /b 1
)
echo %GREEN%[OK] .NET SDK %RESET%(version !DOTNET_MAJOR!+)

:: 2. Check Google Chrome
echo [%YELLOW%Step 2/4%RESET%] Verifying Google Chrome...
reg query "HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe" >nul 2>&1
if errorlevel 1 (
    reg query "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe" >nul 2>&1
    if errorlevel 1 (
        echo %RED%[ERROR] Google Chrome not found!%RESET%
        echo This bot requires Google Chrome for automation.
        echo Please install it from: https://www.google.com/chrome/
        echo.
        pause
        exit /b 1
    )
)
echo %GREEN%[OK] Google Chrome found.%RESET%

:: 3. Setup Directories and Config
echo [%YELLOW%Step 3/4%RESET%] Initializing workspace...
if not exist "data" mkdir "data"
if not exist "data\cookies" mkdir "data\cookies"

:: Check for Groq API Key
if "%GROQ_API_KEY%"=="" (
    echo.
    echo %CYAN%[Info] GROQ_API_KEY is not set in environment.%RESET%
    echo Smarter parsing is disabled. Would you like to set it for this session?
    set /p "SET_KEY=[y/n] or Press Enter to skip: "
    if /i "!SET_KEY!"=="y" (
        set /p "GROQ_API_KEY=Enter your Groq API Key: "
        echo %GREEN%[OK] Key set for this session.%RESET%
    ) else (
        echo %YELLOW%[Info] Skipping AI parsing. Using built-in heuristics.%RESET%
    )
)

:: 4. Build and Run
echo.
echo [%YELLOW%Step 4/4%RESET%] Building and Starting...
echo.

:: Build
echo %BLUE%--- Restoring and Building ---%RESET%
dotnet build ShopBot.csproj -c Release
if errorlevel 1 (
    echo %RED%[ERROR] Build failed. Please check the errors above.%RESET%
    pause
    exit /b 1
)

:: Run
echo.
echo %GREEN%[SUCCESS] Launching ShopBot...%RESET%
echo.
dotnet run --project ShopBot.csproj -c Release --no-build

if errorlevel 1 (
    echo.
    echo %RED%[ERROR] ShopBot exited with an error.%RESET%
)

echo.
echo %BLUE%============================================================%RESET%
echo  Press any key to close this window.
pause >nul