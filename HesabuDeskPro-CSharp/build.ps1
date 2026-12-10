# HesabuDeskPro C# port — Windows build script
# Requires .NET SDK 8.0.x (https://dotnet.microsoft.com/download/dotnet/8.0)

$ErrorActionPreference = "Stop"

Write-Host "1/4 Restoring packages..."
dotnet restore HesabuDeskPro.sln

Write-Host "2/4 Building solution (Release)..."
dotnet build HesabuDeskPro.sln -c Release --no-restore

Write-Host "3/4 Running unit tests..."
dotnet test tests\HesabuDeskPro.Tests\Tests.csproj --no-build

Write-Host "4/4 Starting WPF application..."
dotnet run --project src\HesabuDeskPro.Wpf\Wpf.csproj --no-build
