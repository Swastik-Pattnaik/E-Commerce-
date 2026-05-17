# Global E-Commerce Order Management Platform

Production-style distributed ecommerce reference implementation built with Angular, ASP.NET Core, PostgreSQL, Kafka, Redis, SignalR, and Docker Compose.

## What It Does

The platform models a realistic ecommerce order workflow:

1. A user signs in through the Auth Service and receives a JWT.
2. The frontend reads the product catalog through the API Gateway.
3. The Order Service creates an order, reserves product stock, persists order data, writes an outbox event, and emits a realtime SignalR update.
4. The outbox processor publishes `orders.created` to Kafka.
5. The Payment Service consumes the order event, records an authorization, and publishes `payments.authorized`.
6. The Shipping Service consumes the payment event, creates shipment tracking, and publishes `shipments.requested`.
7. The Notification Service consumes the shipment event and emits `notifications.requested`.

## Stack

- Frontend: Angular 18
- Backend: ASP.NET Core Web API (.NET 8)
- API Gateway: YARP
- Database: PostgreSQL with EF Core mappings
- Messaging: Kafka
- Cache/coordination: Redis
- Realtime: SignalR
- Auth: JWT bearer authentication
- Observability: Serilog, OpenTelemetry wiring, health checks
- Containers: Docker Compose

## Services

| Service | Local URL | Responsibility |
| --- | --- | --- |
| Frontend | `http://localhost:4200` | Angular browser app |
| API Gateway | `http://localhost:8080` | Public API entry point |
| Auth Service | `http://localhost:8081` | Login, registration, JWT issuance |
| Product Service | `http://localhost:8082` | Catalog and product admin APIs |
| Order Service | `http://localhost:8083` | Checkout, order persistence, SignalR |
| Payment Service | `http://localhost:8084` | Payment authorization workflow |
| Shipping Service | `http://localhost:8085` | Shipment creation and tracking |
| Notification Service | `http://localhost:8086` | Notification event handling |

## Quick Start

Prerequisites:

- .NET 8 SDK
- Node.js 20+
- Docker Desktop

Create local secrets:

```powershell
copy .env.example .env
```

Run everything with Docker:

```powershell
docker compose up -d --build
```

Open:

- Frontend: `http://localhost:4200`
- API Gateway health: `http://localhost:8080/health`

## Local Validation

Backend restore/build/test:

```powershell
dotnet restore --configfile NuGet.Config
Get-ChildItem backend -Filter *.csproj -Recurse | ForEach-Object { dotnet build $_.FullName --no-restore }
dotnet test backend/tests/Ecommerce.Shared.Tests/Ecommerce.Shared.Tests.csproj --no-restore
```

Frontend:

```powershell
cd frontend
npm install
npm run build
```

API smoke tests after Docker is running:

```powershell
powershell -ExecutionPolicy Bypass -File ./tests/api/smoke-tests.ps1
```

Docker health checks:

```powershell
powershell -ExecutionPolicy Bypass -File ./tests/integration/docker-health.ps1
```

Load test:

```powershell
k6 run ./tests/load/k6-orders.js
```

## Production Features Added

- EF Core PostgreSQL persistence for customers, products, orders, payments, shipments, outbox, and processed messages.
- Runtime schema initialization for local Docker Compose with idempotent DDL and indexes.
- Transactional outbox pattern for reliable event publication.
- Kafka background consumers for order, payment, shipping, and notification flow.
- Idempotent consumer tracking through `processed_messages`.
- Retry metadata and failure tracking for outbox messages.
- SignalR order status updates.
- Health checks and Docker health probes.
- API smoke tests, backend unit tests, load-test script, and operational reports.

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [System Design](docs/SYSTEM_DESIGN.md)
- [Architecture Review](docs/architecture-review.md)
- [Observability](docs/observability.md)
- [Mermaid Diagrams](docs/diagrams/README.md)
- [Test Report](TEST_REPORT.md)
- [Performance Report](PERFORMANCE_REPORT.md)
- [Security Report](SECURITY_REPORT.md)
- [Bug Fixes](BUG_FIXES.md)
- [Final Checklist](FINAL_CHECKLIST.md)
