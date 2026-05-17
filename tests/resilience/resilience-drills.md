# Resilience Drills

## Payment Provider Failure

1. Point the payment adapter to an invalid provider URL.
2. Run `tests/api/smoke-tests.ps1`.
3. Expected: retry policy attempts transient recovery, circuit breaker opens after configured failures, errors are logged with correlation IDs, and no raw payment tokens are logged.

## Kafka Downtime

1. Stop Kafka with `docker compose stop kafka`.
2. Create an order.
3. Expected: API returns a controlled error or persists an outbox message for later dispatch. No process crash.

## Redis Downtime

1. Stop Redis with `docker compose stop redis`.
2. Request product catalog and checkout flow.
3. Expected: APIs continue with degraded caching. Health endpoint reports dependency failure once dependency health checks are wired to production probes.

## Database Connection Failure

1. Stop PostgreSQL with `docker compose stop postgres`.
2. Run repository/integration tests.
3. Expected: database errors are wrapped by global exception middleware and services recover after PostgreSQL returns.

## DLQ Validation

1. Publish malformed messages to a consumer topic.
2. Expected: consumer retries transiently, classifies poison messages, and publishes to `<topic>.dlq` with original metadata.

