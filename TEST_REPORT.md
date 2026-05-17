# Test Report

## Scope

Validation covered backend compilation, shared unit tests, Angular production build, Docker Compose runtime health, and the core API/business workflow.

## Environment

| Dependency | Result |
| --- | --- |
| .NET 8 SDK | Available and used for restore/build/test |
| Node.js/npm | Available through `C:\Program Files\nodejs` |
| Docker Desktop | Available with `desktop-linux` context |
| PostgreSQL | Running in Docker Compose |
| Kafka/Zookeeper | Running in Docker Compose |
| Redis | Running in Docker Compose |

## Backend Validation

Commands executed:

```powershell
dotnet restore --configfile NuGet.Config
Get-ChildItem backend -Filter *.csproj -Recurse | ForEach-Object { dotnet build $_.FullName --no-restore }
dotnet test backend/tests/Ecommerce.Shared.Tests/Ecommerce.Shared.Tests.csproj --no-restore
```

Result:

- All backend projects built successfully.
- Shared test suite passed: 2 passed, 0 failed.
- Remaining warning: `OpenTelemetry.Exporter.OpenTelemetryProtocol 1.10.0` has a known moderate advisory and should be upgraded after package compatibility review.

## Frontend Validation

Commands executed:

```powershell
cd frontend
npm install
npm run build
```

Result:

- Angular production build completed successfully.
- Catalog, checkout, and order-tracking screens compile with loading/error states and SignalR update handling.

## Docker Runtime Validation

Command executed:

```powershell
docker --context desktop-linux compose up -d --build
```

Validated:

- API Gateway health endpoint returned `200 Healthy`.
- Frontend returned `200 OK` on `http://127.0.0.1:4200`.
- Backend service Docker health checks use `curl` inside the runtime image.
- PostgreSQL schema initializes idempotently at service startup.

## API Workflow Validation

Smoke flow executed through the API Gateway:

1. Login through `/auth/login`.
2. Create order through `/orders/orders` with JWT bearer token.
3. Confirm asynchronous chain through PostgreSQL:
   - order persisted
   - payment persisted
   - shipment persisted
   - outbox messages processed
   - Kafka consumer idempotency rows recorded

Observed database counts after one smoke order:

| Metric | Count |
| --- | --- |
| Orders | 1 |
| Payments | 1 |
| Shipments | 1 |
| Processed outbox messages | 4 |
| Failed outbox messages | 0 |
| Processed Kafka messages | 3 |

## Test Assets

- Backend unit tests: `backend/tests/Ecommerce.Shared.Tests`
- API smoke tests: `tests/api/smoke-tests.ps1`
- Postman collection: `tests/api/ecommerce.postman_collection.json`
- Docker health test: `tests/integration/docker-health.ps1`
- k6 load test: `tests/load/k6-orders.js`
- Database validation SQL: `tests/database/schema-validation.sql`
- Resilience drills: `tests/resilience/resilience-drills.md`
- Security checklist: `tests/security/security-checklist.md`

## Coverage Notes

The critical distributed happy path has runtime validation. The next testing gains should come from service-level integration tests with Testcontainers, controller tests around authorization failures, and frontend component tests for auth persistence and realtime updates.
