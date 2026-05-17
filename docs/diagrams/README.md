# Mermaid Diagrams

## Microservice Architecture

```mermaid
flowchart LR
  Frontend["Angular Frontend"] --> Gateway["API Gateway / YARP"]
  Gateway --> Auth["Auth Service"]
  Gateway --> Product["Product Service"]
  Gateway --> Order["Order Service"]
  Gateway --> Payment["Payment Service"]
  Gateway --> Shipping["Shipping Service"]
  Gateway --> Notification["Notification Service"]

  Auth --> Postgres["PostgreSQL"]
  Product --> Postgres
  Order --> Postgres
  Payment --> Postgres
  Shipping --> Postgres
  Notification --> Postgres

  Product --> Redis["Redis"]
  Gateway --> Redis

  Order --> Kafka["Kafka"]
  Payment --> Kafka
  Shipping --> Kafka
  Notification --> Kafka

  Order --> SignalR["SignalR Order Hub"]
  SignalR --> Frontend
```

## Kafka Event Flow

```mermaid
sequenceDiagram
  participant Order as Order Service
  participant Outbox1 as Order Outbox
  participant Kafka
  participant Payment as Payment Service
  participant Outbox2 as Payment Outbox
  participant Shipping as Shipping Service
  participant Outbox3 as Shipping Outbox
  participant Notify as Notification Service

  Order->>Outbox1: Persist orders.created
  Outbox1->>Kafka: Publish orders.created
  Kafka->>Payment: Consume orders.created
  Payment->>Outbox2: Persist payments.authorized
  Outbox2->>Kafka: Publish payments.authorized
  Kafka->>Shipping: Consume payments.authorized
  Shipping->>Outbox3: Persist shipments.requested
  Outbox3->>Kafka: Publish shipments.requested
  Kafka->>Notify: Consume shipments.requested
```

## Order Lifecycle

```mermaid
stateDiagram-v2
  [*] --> Created
  Created --> StockReserved
  StockReserved --> PaymentAuthorized
  StockReserved --> PaymentFailed
  PaymentAuthorized --> ShipmentRequested
  ShipmentRequested --> NotificationRequested
  NotificationRequested --> InFulfillment
  InFulfillment --> Shipped
  Shipped --> Delivered
  PaymentFailed --> Cancelled
  Delivered --> [*]
  Cancelled --> [*]
```

## Payment Orchestration

```mermaid
sequenceDiagram
  participant Client
  participant Gateway
  participant Order
  participant Payment
  participant Provider as Payment Provider
  participant Kafka

  Client->>Gateway: Create order
  Gateway->>Order: Forward JWT-authenticated request
  Order->>Kafka: orders.created via outbox
  Kafka->>Payment: Consume order event
  Payment->>Provider: Authorize tokenized payment
  Provider-->>Payment: Authorization accepted
  Payment->>Kafka: payments.authorized via outbox
```

## SignalR Realtime Flow

```mermaid
sequenceDiagram
  participant Browser
  participant Gateway
  participant Order
  participant Hub as SignalR Hub
  participant Kafka

  Browser->>Gateway: POST /orders/orders
  Gateway->>Order: Create order
  Order->>Hub: Broadcast order status update
  Hub-->>Browser: Realtime order update
  Order->>Kafka: orders.created via outbox
```

## CI/CD Pipeline

```mermaid
flowchart LR
  Commit["Commit"] --> Restore["Restore Dependencies"]
  Restore --> BackendBuild["Build .NET Services"]
  BackendBuild --> BackendTests["Run Backend Tests"]
  BackendTests --> FrontendInstall["Install Frontend Dependencies"]
  FrontendInstall --> FrontendBuild["Build Angular"]
  FrontendBuild --> DockerConfig["Validate Docker Compose"]
  DockerConfig --> Images["Build Images"]
  Images --> Smoke["Run Smoke Tests"]
  Smoke --> Deploy["Deploy"]
```
