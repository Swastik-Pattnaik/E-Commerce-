$ErrorActionPreference = "Stop"

Write-Host "Restoring and building backend..."
Get-ChildItem "$PSScriptRoot/../backend" -Filter "*.csproj" -Recurse | ForEach-Object {
  dotnet restore $_.FullName
  dotnet build $_.FullName --no-restore
}
dotnet test "$PSScriptRoot/../backend/tests/Ecommerce.Shared.Tests/Ecommerce.Shared.Tests.csproj"

Write-Host "Building frontend..."
Push-Location "$PSScriptRoot/../frontend"
npm install
npm run build
Pop-Location

Write-Host "Verification completed."
