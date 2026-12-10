# KaroSmart — build (if needed) and launch the WPF application
# Requires .NET SDK 8.0.x: https://dotnet.microsoft.com/download/dotnet/8.0

$ErrorActionPreference = "Stop"

if (-not (Test-Path "KaroSmart.sln")) {
    Write-Error "Run this script from the folder that contains KaroSmart.sln"
    exit 1
}

Write-Host "Restoring packages..."
dotnet restore KaroSmart.sln

Write-Host "Building Debug configuration..."
dotnet build KaroSmart.sln -c Debug --no-restore

Write-Host "Launching KaroSmart..."
dotnet run --project src\KaroSmart.Wpf\Wpf.csproj --no-build
