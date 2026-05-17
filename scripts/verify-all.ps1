$ErrorActionPreference = "Stop"

function Require-Command([string]$Name, [string]$InstallHint) {
  if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
    throw "$Name is missing. $InstallHint"
  }
}

Require-Command "dotnet" "Install .NET 8 SDK."
Require-Command "node" "Install Node.js 20+."
Require-Command "npm" "Install npm with Node.js."
Require-Command "docker" "Install Docker Desktop."

Write-Host "Toolchain:"
dotnet --version
node --version
npm --version
docker --version

Write-Host "Backend restore/build/test..."
Get-ChildItem "$PSScriptRoot/../backend" -Filter "*.csproj" -Recurse | ForEach-Object {
  dotnet restore $_.FullName
  dotnet build $_.FullName --no-restore
}
dotnet test "$PSScriptRoot/../backend/tests/Ecommerce.Shared.Tests/Ecommerce.Shared.Tests.csproj"

Write-Host "Frontend install/build..."
Push-Location "$PSScriptRoot/../frontend"
npm install
npm run build
Pop-Location

Write-Host "Docker compose validation..."
docker compose config

Write-Host "Verification completed."

