$ErrorActionPreference = "Stop"

$services = @(
  @{ Name = "api-gateway"; Port = 8080 },
  @{ Name = "auth-service"; Port = 8081 },
  @{ Name = "product-service"; Port = 8082 },
  @{ Name = "order-service"; Port = 8083 },
  @{ Name = "payment-service"; Port = 8084 },
  @{ Name = "shipping-service"; Port = 8085 },
  @{ Name = "notification-service"; Port = 8086 }
)

foreach ($service in $services) {
  $path = Join-Path $PSScriptRoot "../backend/$($service.Name)"
  Start-Process -WindowStyle Hidden -FilePath "dotnet" -ArgumentList "run --urls http://localhost:$($service.Port)" -WorkingDirectory $path
  Write-Host "Started $($service.Name) on port $($service.Port)"
}

