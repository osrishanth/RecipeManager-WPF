Write-Host "===================================================" -ForegroundColor Cyan
Write-Host "             Starting Recipe Manager...            " -ForegroundColor Cyan
Write-Host "===================================================" -ForegroundColor Cyan

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    Write-Warning "[ERROR] .NET SDK was not found in PATH."
    Write-Host "Please ensure .NET 8.0 SDK is installed or open RecipeManager.sln in Visual Studio 2022." -ForegroundColor Yellow
    Write-Host "Download: https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Gray
    Read-Host "Press Enter to exit..."
    exit 1
}

Write-Host "Restoring packages and launching Recipe Manager..." -ForegroundColor Green
dotnet run --project RecipeManager.csproj
