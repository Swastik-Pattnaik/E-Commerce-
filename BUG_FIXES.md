# Bug Fixes

## Fixed

| Area | Fix |
| --- | --- |
| Tooling | Repaired local NuGet configuration so .NET restore can use nuget.org. |
| Runtime | Installed/validated .NET, Node/npm, Docker Desktop, and WSL/Docker context readiness. |
| PowerShell/npm | Worked around `npm.ps1` execution policy by using `npm.cmd`. |
| Docker | Fixed service entrypoint selection so each .NET container starts the correct service DLL. |
| Docker | Added `curl` to runtime image so health checks work inside containers. |
| Docker | Added `.dockerignore` to avoid copying `node_modules`, build output, and generated files into Docker context. |
| Configuration | Added local `.env` with required JWT key and Compose environment wiring. |
| Persistence | Replaced in-memory product/order/payment/shipping paths with EF Core/PostgreSQL persistence. |
| Database | Added idempotent schema initialization, indexes, seed data, and advisory lock protection for concurrent startup. |
| Events | Added transactional outbox storage and background outbox processor. |
| Kafka | Added background consumers for order-created, payment-authorized, and shipment-requested flows. |
| Reliability | Added processed-message tracking for idempotent Kafka consumption. |
| Frontend | Added catalog and checkout loading/error handling. |
| Frontend | Added basic SignalR order timeline update UI. |
| Tests | Fixed missing xUnit using and added an outbox persistence unit test. |
| Validation | Confirmed backend build, backend tests, frontend build, Docker runtime, and API smoke flow. |

## Remaining Risks

- Auth login remains demo-grade until password hashes and refresh tokens are implemented.
- EF Core runtime schema initialization works for Compose; formal migration bundles should be added for audited production releases.
- Kafka consumer failures are persisted, but publishing to dedicated DLQ topics is still a recommended hardening step.
- OpenTelemetry exporter package warning should be remediated after compatibility review.
