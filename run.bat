// run.bat placeholder
@echo off
echo ============================================================
echo  ShopBot - Setup and Run
echo ============================================================
echo.

REM Check .NET SDK
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo [ERROR] .NET SDK not found!
    echo Please download and install .NET 8 SDK from:
    echo   https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

echo [OK] .NET SDK found: 
dotnet --version

REM Restore packages
echo.
echo [Step 1/3] Restoring NuGet packages...
dotnet restore ShopBot.csproj
if errorlevel 1 (
    echo [ERROR] Package restore failed.
    pause
    exit /b 1
)

REM Build
echo.
echo [Step 2/3] Building project...
dotnet build ShopBot.csproj -c Release --no-restore
if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

REM Run
echo.
echo [Step 3/3] Starting ShopBot...
echo.

REM Set your Groq API key here (optional — enables smarter command parsing)
REM set GROQ_API_KEY=gsk_your_key_here

dotnet run --project ShopBot.csproj -c Release

pause