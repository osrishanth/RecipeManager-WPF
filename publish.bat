@echo off
echo ===================================================
echo          Publishing Recipe Manager for Windows
echo ===================================================
echo.

where dotnet >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] .NET SDK was not detected in PATH.
    echo Please install the .NET 8 SDK to publish.
    pause
    exit /b 1
)

echo [1/2] Building Self-Contained Single-File Release (x64)...
dotnet publish RecipeManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish\standalone

if %errorlevel% neq 0 (
    echo [ERROR] Publish failed.
    pause
    exit /b 1
)

echo.
echo ===================================================
echo [SUCCESS] Standalone deployment published!
echo Location: %~dp0publish\standalone\RecipeManager.exe
echo.
echo You can copy this folder or RecipeManager.exe to ANY
echo Windows 10/11 computer, and it will run without
echo needing .NET 8 or any prerequisites installed!
echo ===================================================
echo.
pause
