# Observability

## Current Implementation

The backend services include shared observability registration through `Ecommerce.Shared`:

- Serilog structured logging.
- Console/file sinks through shared service defaults.
- OpenTelemetry tracing registration.
- HTTP and ASP.NET Core instrumentation.
- Health endpoints on every service.
- PostgreSQL, Redis, and service readiness health checks where configured.
- Correlation-friendly event metadata through integration event IDs and timestamps.

## Operational Signals

| Signal | Source | Purpose |
| --- | --- | --- |
| `/health` | Every backend service | Container readiness and smoke validation. |
| Docker health checks | Compose backend services | Startup ordering and runtime status. |
| Outbox status | `outbox_messages` table | Event publishing success, retry count, and last error. |
| Processed messages | `processed_messages` table | Consumer idempotency and replay safety. |
| Kafka topics | Kafka broker | Durable event flow and consumer lag analysis. |
| PostgreSQL indexes | Core tables | Query latency and critical-path throughput. |

## Recommended Dashboards

Create dashboards for:

- API request rate, latency, and error percentage by service.
- Kafka consumer lag by consumer group.
- Outbox pending/failed message counts.
- PostgreSQL connection count, lock waits, slow queries, and index hit ratio.
- Redis availability and command latency.
- SignalR active connections and reconnect rate.

## Alert Rules

Recommended initial alerts:

- Any service `/health` fails for more than 2 minutes.
- Outbox failed messages greater than zero for more than 5 minutes.
- Outbox pending messages older than 2 minutes.
- Kafka consumer lag grows for 5 consecutive minutes.
- P95 gateway latency exceeds 1 second for 10 minutes.
- PostgreSQL CPU or connection saturation exceeds 80%.

## Trace Flow

```mermaid
sequenceDiagram
  participant Client
  participant Gateway
  participant Order
  participant Outbox
  participant Kafka
  participant Payment
  participant Shipping
  participant Notification
  Client->>Gateway: POST /orders/orders
  Gateway->>Order: Forward authorized request
  Order->>Outbox: Store order and event atomically
  Outbox->>Kafka: Publish orders.created
  Kafka->>Payment: Consume order event
  Payment->>Outbox: Store payment and event atomically
  Outbox->>Kafka: Publish payments.authorized
  Kafka->>Shipping: Consume payment event
  Shipping->>Outbox: Store shipment and event atomically
  Outbox->>Kafka: Publish shipments.requested
  Kafka->>Notification: Consume shipment event
```

## Next Hardening Steps

- Export OpenTelemetry to Application Insights, Jaeger, or Grafana Tempo.
- Add explicit correlation ID middleware that accepts `X-Correlation-ID` and includes it in logs/events.
- Add Prometheus-compatible metrics for outbox depth, consumer failures, and order lifecycle durations.
- Add log redaction tests for JWTs, payment tokens, email, and address data.
