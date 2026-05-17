# Performance Report

## Load Model

The assignment target describes global ecommerce traffic with Black Friday style spikes. A 10 million order/day workload averages about 116 orders/second, while campaign peaks can require 1,000+ orders/second depending on region and traffic concentration.

## Current Performance Design

Implemented foundations:

- Horizontal service scaling behind the API Gateway.
- PostgreSQL indexes for order history, operational order queues, payment lookup, shipment lookup, and outbox dispatch.
- Kafka event flow for asynchronous payment, shipping, and notification work.
- Singleton Kafka producer registration for efficient publish behavior.
- Outbox dispatch to decouple checkout latency from downstream processing.
- Redis wiring for cache/rate-limit readiness.
- Docker health checks to improve startup reliability.

## Load Test

`tests/load/k6-orders.js` simulates login and checkout order creation with ramping virtual users.

Run:

```powershell
k6 run ./tests/load/k6-orders.js
```

Current thresholds:

- Failed HTTP requests below 1%.
- P95 request duration below 500 ms.

## Database Performance

Important indexes:

- `ix_orders_customer_created_at`
- `ix_orders_status_created_at`
- `ix_order_items_order_id`
- `ix_payments_order_id`
- `ix_shipments_order_id`
- `ix_outbox_pending`

The order creation path writes order rows and outbox rows in a single database transaction boundary. Downstream provider simulation is asynchronous, which keeps checkout request latency focused on validation, stock reservation, persistence, and SignalR acknowledgement.

## Optimization Backlog

| Area | Recommendation |
| --- | --- |
| Database | Add read models or materialized views for admin analytics. |
| Kafka | Partition topics by order ID and track consumer lag in dashboards. |
| Redis | Cache product catalog and inventory availability hints with event invalidation. |
| SignalR | Use Redis backplane or Azure SignalR Service for multi-instance deployments. |
| Frontend | Add route-level lazy loading and measure bundle budgets in CI. |

## Black Friday Readiness Plan

1. Run k6 tests at 100, 1,000, and 5,000 virtual users against a production-like environment.
2. Watch P95/P99 latency, outbox depth, Kafka lag, PostgreSQL locks, and container CPU/memory.
3. Scale Order Service and API Gateway first, then downstream consumers by Kafka lag.
4. Pre-warm product catalog cache.
5. Use queue-depth alerts and circuit breakers to protect provider integrations.

## Current Verdict

The implementation now has the correct scalable shape: synchronous checkout is narrow, durable state is in PostgreSQL, and downstream processing is asynchronous through Kafka/outbox. Production load targets still require environment-specific benchmarking and capacity tuning.
