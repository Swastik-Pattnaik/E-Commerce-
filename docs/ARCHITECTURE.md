# Architecture

## System Design

The platform uses independent ASP.NET Core services behind a YARP API Gateway. Each service owns its API boundary and uses shared production defaults for security, persistence, messaging, observability, and health. PostgreSQL stores transactional records, Redis supports low-latency reads and coordination, Kafka carries integration events, and SignalR pushes realtime order status to clients.

## Service Responsibilities

| Service | Responsibility |
| --- | --- |
| API Gateway | Routing, edge rate limiting, auth enforcement entry point |
| Auth Service | JWT issuance, registration, identity boundary |
| Product Service | Catalog browsing and product administration |
| Order Service | Cart-to-order workflow, order lifecycle, realtime updates |
| Payment Service | Provider abstraction for authorization and capture |
| Shipping Service | Provider abstraction for label creation and fulfillment |
| Notification Service | Email, SMS, push, and webhook notification orchestration |

## Scaling Strategy

Services scale horizontally based on CPU, request latency, Kafka consumer lag, and queue depth. Read-heavy APIs should use Redis with short TTLs and event-driven invalidation. Write-heavy workflows should use partitioned Kafka topics and PostgreSQL indexes aligned to access patterns.

## Database Strategy

The included schema is a shared local-development schema with EF Core mappings for customers, products, orders, order items, payments, shipments, outbox messages, and processed Kafka messages. The services initialize the schema idempotently in Docker Compose, including indexes for order history, operational queues, payment/shipment lookup, and pending outbox dispatch.

Production should move toward database-per-service or schema-per-service ownership. Large order history tables should be partitioned by time or region, and formal EF Core migration bundles should replace runtime schema initialization in release pipelines.

## Outbox and Event Flow

Critical writes store business data and integration events in PostgreSQL before publishing. The shared outbox processor reads pending rows and publishes them to Kafka, then marks rows as processed or failed with retry metadata. Consumers record handled event IDs in `processed_messages` to make replay and retry safer.

Current asynchronous chain:

1. `orders.created`
2. `payments.authorized`
3. `shipments.requested`
4. `notifications.requested`

## Fault Tolerance

- Kafka producers publish through durable outbox dispatch.
- Consumers use idempotency records to avoid duplicate side effects.
- Outbox rows track retry count and last error.
- Poison messages should move to service-specific DLQ topics as the next hardening step.
- Provider integrations should use Polly retry, timeout, and circuit breaker policies.
- All APIs expose `/health` for readiness and liveness probes.

## Security

- JWT tokens are validated by issuer, audience, lifetime, and signing key.
- PCI-DSS scope is reduced by keeping raw card data out of platform services.
- Payment providers receive tokenized payment references only.
- Secrets are read from environment variables or cloud secret stores.
- Admin APIs require role-based authorization.

## GDPR Compliance

- Store the minimum personal data required for fulfillment.
- Support customer data export and deletion workflows.
- Avoid personal data in Kafka event payloads where possible.
- Apply retention policies to logs, analytics data, and DLQ payloads.

## Cost Optimization

- Autoscale services and Kafka consumers independently.
- Use Redis only for high-value low-latency data.
- Archive old orders to lower-cost storage.
- Use Azure Container Apps or AKS depending on operational maturity.
- Use managed PostgreSQL, Redis, and Event Hubs for Kafka-compatible workloads where appropriate.
