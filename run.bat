@echo off
echo ===================================================
echo             Starting Recipe Manager...
echo ===================================================
where dotnet >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] .NET SDK was not detected in PATH.
    echo Please install the .NET 8 SDK or open RecipeManager.sln in Visual Studio 2022.
    echo https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

echo Building and starting Recipe Manager...
dotnet run --project RecipeManager.csproj
pause
