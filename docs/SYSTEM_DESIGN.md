# System Design

## Requirements Analysis

The system supports global e-commerce order management at millions of orders per day. It must process orders reliably, abstract payment and shipping providers, expose realtime tracking, support admin analytics, and remain cloud-ready for Azure deployment.

## High Level Design

Clients use the Angular frontend, which calls the API Gateway. The gateway routes requests to domain services. Services persist transactional state in PostgreSQL, cache hot reads in Redis, publish integration events to Kafka, and push realtime order changes through SignalR.

```mermaid
flowchart LR
  Web["Angular Frontend"] --> Gateway["API Gateway"]
  Gateway --> Auth["Auth Service"]
  Gateway --> Product["Product Service"]
  Gateway --> Order["Order Service"]
  Gateway --> Payment["Payment Service"]
  Gateway --> Shipping["Shipping Service"]
  Gateway --> Notify["Notification Service"]
  Product --> Redis["Redis"]
  Order --> Postgres["PostgreSQL"]
  Payment --> Postgres
  Shipping --> Postgres
  Order --> Kafka["Kafka"]
  Payment --> Kafka
  Shipping --> Kafka
  Kafka --> Notify
  Order --> SignalR["SignalR Hub"]
  SignalR --> Web
```

## Low Level Design

Each backend service follows a pragmatic clean boundary:

- API layer: endpoints, DTOs, validation, Swagger.
- Application layer: use cases, commands, queries, orchestration.
- Domain layer: aggregates, entities, value objects.
- Infrastructure layer: repositories, Kafka, Redis, providers.

The current implementation keeps most endpoint definitions in service `Program.cs` files for compactness, but the critical behavior now uses EF Core persistence, shared outbox dispatch, Kafka consumers, health checks, and shared security/observability defaults.

## Database Design

Core tables include customers, products, orders, order items, payments, shipments, outbox messages, and processed messages. Indexes target customer order history, operational order queues, payment lookup by order, shipment lookup by order, and pending outbox dispatch.

## Scaling Strategy

- Scale API Gateway by request rate.
- Scale Product Service by catalog read traffic and cache miss rate.
- Scale Order Service by checkout throughput.
- Scale Kafka consumers by partition lag.
- Partition Kafka topics by aggregate ID, usually order ID.
- Partition historical order tables by month and region.

## Caching Strategy

Redis stores catalog snapshots, product availability hints, idempotency keys, short-lived checkout state, and rate-limit counters. Writes invalidate or refresh cache through domain events.

## Kafka Event Flow

```mermaid
sequenceDiagram
  participant Client
  participant Order
  participant Kafka
  participant Payment
  participant Shipping
  participant Notification
  Client->>Order: Create order
  Order->>Kafka: orders.created
  Kafka->>Payment: Consume order event
  Payment->>Kafka: payments.authorized
  Kafka->>Shipping: Consume payment event
  Shipping->>Kafka: shipments.requested
  Kafka->>Notification: Notify customer
```

## Retry Mechanisms

Provider calls should use timeout, retry with jitter, and circuit breaker policies. Outbox publishing retries failed messages and records last error metadata. Kafka consumers record processed event IDs for idempotency; the next resilience step is publishing poison messages to DLQ topics with failure metadata.

## DLQ Architecture

Each consumer group owns a DLQ topic, such as `payments.authorized.dlq`. DLQ messages include original topic, partition, offset, exception type, retry count, correlation ID, and payload. Operators can replay messages after fixing root cause.

## Security Architecture

JWT secures API calls. Admin APIs require role-based authorization. Payment data is tokenized before it reaches internal services. Secrets belong in Azure Key Vault. Logs must redact tokens, card references, addresses, and personal data.

## JWT Flow

```mermaid
sequenceDiagram
  participant User
  participant Frontend
  participant Auth
  participant Gateway
  User->>Frontend: Sign in
  Frontend->>Auth: Email and password
  Auth->>Frontend: JWT
  Frontend->>Gateway: Bearer token
  Gateway->>Gateway: Validate issuer, audience, signature, expiry
```

## Payment Flow

The Payment Service accepts an order ID, amount, provider, and tokenized payment reference for direct API calls. It also consumes `orders.created`, records the authorization result, and emits `payments.authorized` through the outbox. Capture and refund should be separate commands for clearer auditability.

## Shipping Flow

The Shipping Service receives shipment requests after payment authorization by consuming `payments.authorized`. It records shipment tracking and emits `shipments.requested`. A production adapter would select a provider by region, cost, SLA, and carrier health.

## Real-Time Update Strategy

SignalR is used for browser-facing realtime updates. Kafka remains the durable backend event log. Services publish lifecycle changes to Kafka and the Order Service pushes relevant client updates through SignalR groups keyed by order ID.

## WebSockets vs Kafka

| Concern | SignalR/WebSockets | Kafka |
| --- | --- | --- |
| Audience | Browsers and mobile clients | Backend services |
| Durability | Connection-oriented, not durable | Durable event log |
| Latency | Very low | Low, batch-friendly |
| Replay | No native replay | Replay by offset |
| Best use | Live UI updates | Service integration |

## GDPR Compliance

Support data export, deletion, retention policies, consent tracking, and audit logs. Keep personal data out of events unless required, and encrypt sensitive fields at rest.

## Cost Optimization on Azure

Use Azure Container Apps for simpler autoscaling or AKS for mature platform teams. Prefer managed PostgreSQL, Azure Cache for Redis, Key Vault, Application Insights, and Event Hubs Kafka endpoint. Archive cold data and tune autoscaling by business KPIs.

## A/B Testing Strategy

Use feature flags at the gateway or frontend. Assign users deterministically by customer ID hash. Keep experiment events separate from transactional order events to avoid coupling analytics with fulfillment.

## Tradeoffs

- Microservices improve independent scaling but increase operational complexity.
- Kafka improves reliability but requires schema governance.
- SignalR improves UX but needs careful connection scaling.
- Shared schema is simple for local development but should evolve to service-owned persistence in production.

## Future Improvements

- Add formal EF Core migration bundles per service or schema.
- Add dedicated Kafka DLQ producers and replay tooling.
- Add OpenTelemetry dashboards and metrics exporters.
- Add contract tests for provider abstractions.
- Add Testcontainers integration tests for PostgreSQL, Kafka, and Redis.
