$ErrorActionPreference = "Stop"

docker compose ps

$services = @(
  "http://localhost:8080/health",
  "http://localhost:8081/health",
  "http://localhost:8082/health",
  "http://localhost:8083/health",
  "http://localhost:8084/health",
  "http://localhost:8085/health",
  "http://localhost:8086/health"
)

foreach ($service in $services) {
  $response = Invoke-WebRequest -Uri $service -UseBasicParsing
  if ($response.StatusCode -ne 200) {
    throw "$service returned $($response.StatusCode)"
  }
  Write-Host "PASS $service"
}

