$ErrorActionPreference = "Stop"

$BaseUrl = $env:BASE_URL
if ([string]::IsNullOrWhiteSpace($BaseUrl)) {
  $BaseUrl = "http://localhost:8080"
}

function Assert-Status($Response, [int]$Expected, [string]$Name) {
  if ($Response.StatusCode -ne $Expected) {
    throw "$Name failed. Expected $Expected, got $($Response.StatusCode). Body: $($Response.Content)"
  }
  Write-Host "PASS $Name"
}

$login = Invoke-WebRequest -Method Post -Uri "$BaseUrl/auth/login" -ContentType "application/json" -Body '{"email":"demo@customer.local","password":"local-demo-password"}'
Assert-Status $login 200 "auth login"
$token = ($login.Content | ConvertFrom-Json).data.accessToken
$headers = @{ Authorization = "Bearer $token" }

$catalog = Invoke-WebRequest -Method Get -Uri "$BaseUrl/products/catalog"
Assert-Status $catalog 200 "product catalog"

$orderBody = @{
  customerId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
  currency = "USD"
  items = @(@{ productId = "11111111-1111-1111-1111-111111111111"; quantity = 1; unitPrice = 199.99 })
} | ConvertTo-Json -Depth 5
$order = Invoke-WebRequest -Method Post -Uri "$BaseUrl/orders/orders" -Headers $headers -ContentType "application/json" -Body $orderBody
Assert-Status $order 201 "create order"
$orderId = ($order.Content | ConvertFrom-Json).data.id

$paymentBody = @{ orderId = $orderId; amount = 199.99; currency = "USD"; provider = "sandbox"; paymentToken = "tok_test" } | ConvertTo-Json
$payment = Invoke-WebRequest -Method Post -Uri "$BaseUrl/payments/authorize" -Headers $headers -ContentType "application/json" -Body $paymentBody
Assert-Status $payment 200 "authorize payment"

$shipmentBody = @{ orderId = $orderId; provider = "sandbox"; destinationCountry = "US"; postalCode = "10001" } | ConvertTo-Json
$shipment = Invoke-WebRequest -Method Post -Uri "$BaseUrl/shipping/shipments" -Headers $headers -ContentType "application/json" -Body $shipmentBody
Assert-Status $shipment 201 "create shipment"

Write-Host "API smoke tests completed."

