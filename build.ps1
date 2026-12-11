# KaroSmart C# port — Windows build script
# Requires .NET SDK 8.0.x (https://dotnet.microsoft.com/download/dotnet/8.0)

$ErrorActionPreference = "Stop"

Write-Host "1/4 Restoring packages..."
dotnet restore KaroSmart.sln
if ($LASTEXITCODE -ne 0) { throw "Package restore failed with exit code $LASTEXITCODE." }

Write-Host "2/4 Building solution (Release)..."
dotnet build KaroSmart.sln -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Release build failed with exit code $LASTEXITCODE." }

Write-Host "3/4 Running unit tests..."
dotnet test tests\KaroSmart.Tests\Tests.csproj -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw "Release tests failed with exit code $LASTEXITCODE." }

Write-Host "4/4 Starting WPF application..."
dotnet run --project src\KaroSmart.Wpf\Wpf.csproj -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw "WPF application exited with code $LASTEXITCODE." }
