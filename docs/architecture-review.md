# Architecture Review

## Executive Summary

The platform has been upgraded from a prototype scaffold toward a production-style distributed ecommerce implementation. The current architecture preserves the original service boundaries while adding real PostgreSQL persistence, EF Core mappings, outbox-backed event publishing, Kafka background consumers, health checks, structured logging, and end-to-end Docker validation.

## Current Boundaries

| Boundary | Status | Notes |
| --- | --- | --- |
| API Gateway | Good | YARP routes all browser/API traffic and keeps edge concerns centralized. |
| Auth Service | Improved | Issues JWTs and persists registered customers. Password hashing remains a production hardening item. |
| Product Service | Improved | Catalog reads and product creation now use EF Core/PostgreSQL instead of in-memory lists. |
| Order Service | Improved | Orders, order items, stock reservation, idempotency key handling, SignalR updates, and outbox writes are transactional. |
| Payment Service | Improved | Authorizations are persisted and `orders.created` is consumed asynchronously. |
| Shipping Service | Improved | Shipment records are persisted and `payments.authorized` is consumed asynchronously. |
| Notification Service | Improved | Consumes `shipments.requested` and emits `notifications.requested`. |

## Dependency Flow

The dependency direction is acceptable for the assignment scope:

- Services depend on `Ecommerce.Shared` for cross-cutting concerns, DTOs, contracts, persistence helpers, Kafka, outbox, security, and observability.
- Runtime service-to-service workflow is asynchronous through Kafka topics rather than direct service calls.
- Browser-facing realtime updates use SignalR; backend workflow durability remains in Kafka and PostgreSQL.

The shared library is intentionally broad for a local assignment. In a larger production organization, shared persistence entities should be split into service-owned packages or separate schemas/databases to prevent accidental cross-service coupling.

## Event-Driven Design

Implemented flow:

1. Order Service commits order and outbox row in PostgreSQL.
2. Outbox processor publishes `orders.created` to Kafka.
3. Payment Service consumes `orders.created`, records authorization, and writes `payments.authorized` to outbox.
4. Shipping Service consumes `payments.authorized`, records shipment, and writes `shipments.requested` to outbox.
5. Notification Service consumes `shipments.requested` and writes `notifications.requested` to outbox.

Idempotent consumption is supported by the `processed_messages` table. Outbox records keep publish status, retry count, timestamps, and last error for operational recovery.

## Persistence Review

PostgreSQL persistence is now used for the core critical path:

- Customers
- Products
- Orders
- Order items
- Payments
- Shipments
- Outbox messages
- Processed Kafka messages

The runtime schema initializer creates the local schema idempotently and uses a PostgreSQL advisory lock to avoid startup races when multiple services boot at once. This is practical for Docker Compose; formal EF Core migration bundles remain recommended for regulated production release pipelines.

## SOLID and Clean Architecture Notes

Strengths:

- Endpoint code now delegates durable event publishing through `IEventPublisher`.
- Kafka publishing has a raw publisher interface so outbox dispatch is separated from transactional writes.
- Consumers share a reusable base worker for deserialization, idempotency, and failure handling.
- Cross-cutting defaults are centralized in service registration.

Remaining improvements:

- Move endpoint-heavy `Program.cs` files into feature modules or application services as the codebase grows.
- Split shared persistence into service-owned DbContexts or schemas when independent deployment becomes a hard requirement.
- Add stronger domain validation classes for order/payment/shipping state transitions.
- Replace demo payment and shipping provider behavior with provider adapters and contract tests.

## Risk Assessment

| Risk | Severity | Mitigation |
| --- | --- | --- |
| Shared schema can hide ownership boundaries. | Medium | Move toward schema-per-service or database-per-service. |
| Runtime schema initializer is not a substitute for audited migrations. | Medium | Add migration bundle execution in CI/CD. |
| Auth demo accepts login payload without password verification. | High | Add hashed credential store and refresh-token rotation. |
| Kafka DLQ support records failures but does not publish poison messages to dedicated DLQ topics yet. | Medium | Add DLQ topic producer in `KafkaConsumerWorker`. |
| OpenTelemetry package warning remains from dependency advisory scan. | Low | Upgrade package after compatibility check. |

## Production Readiness Verdict

The project now demonstrates real distributed workflow behavior under Docker Compose: persistent writes, durable outbox publication, asynchronous Kafka consumers, health checks, frontend build, backend tests, and API smoke validation. It is suitable as a production-style reference implementation for the assignment, with the remaining items clearly isolated as next hardening steps.
