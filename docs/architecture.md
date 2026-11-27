# Architecture

## Service overview

Each service owns its API and data. Order coordinates checkout by calling the
other services over HTTP.

```mermaid
flowchart LR
    Client --> Customer[Customer API]
    Client --> Product[Product API]
    Client --> Order[Order API]
    Order --> Customer
    Order --> Product
    Order --> Payment[Payment API]
    Order --> Notification[Notification API]
    Customer --> CustomerDb[(Customer database)]
    Product --> ProductDb[(Product database)]
    Order --> OrderDb[(Order database)]
    Payment --> PaymentDb[(Payment database)]
    Notification --> NotificationDb[(Notification database)]
```

| Service | Responsibility | Local database |
| --- | --- | --- |
| Customer | Customer CRUD, order eligibility, and notification contact | `CustomerSystem` |
| Product | Product catalog and inventory availability/reservations | `ProductSystemDb` |
| Order | Checkout orchestration, order snapshots, idempotency, cancellation, and recovery | `OrderSystem` |
| Payment | Idempotent simulated payment attempts | `PaymentSystem` |
| Notification | Idempotent recording of simulated notifications | `NotificationSystem` |

Services access their own database only. Order stores item snapshots and
coordinates remote calls; it does not query another service's tables.

## Order Service Clean Architecture

The Order Service has four separate .NET projects:

```text
OrderService.Domain
    Entities, value concepts, and domain enums

OrderService.Application
    Use cases, service contracts, and orchestration rules
    References Domain

OrderService.Infrastructure
    EF Core persistence and typed HTTP clients
    Implements application contracts; references Application and Domain

OrderService.Api
    HTTP controllers, dependency injection, configuration, and middleware
    References Application and Infrastructure
```

Domain has no project dependency on the outer layers. The API is the
composition root: it registers the application and infrastructure
implementations. This keeps the order workflow independent of EF Core and
HTTP-specific details at the application boundary.

## Checkout flow

1. Order validates the customer and requested products through their APIs,
   calculates the total from the product responses, and stores an order in a
   pending state.
2. Order asks Product to reserve each item's stock. Product owns the available
   and reserved quantities and performs reservation state changes.
3. Order requests a payment attempt using a stable idempotency key.
4. On successful payment, Order commits the inventory reservation, marks the
   order confirmed, and requests a confirmation notification.
5. On a definite payment failure, Order releases the reservation and marks the
   order failed.
6. If the payment outcome cannot be determined because Payment is unavailable,
   Order retains a recoverable pending state. The recovery endpoint can retry
   the operation without creating a duplicate payment.

The compensation path releases reserved stock when payment fails. If a
downstream failure prevents safe compensation, the order records a state that
requires recovery rather than reporting a false success.

## Idempotency and recovery

- Order creation requires an `Idempotency-Key` header. Repeating the same
  request with the same key returns the existing order; reusing a key for a
  different request is rejected.
- Payment attempts are idempotent by order/payment request key.
- Inventory reservation transitions are tied to reservation IDs so retries
  do not reserve or release stock twice.
- `POST /api/orders/{orderId}/recover` retries a recoverable order.
- `POST /api/orders/{orderId}/cancel` cancels an order when its current state
  allows it; a confirmed order cannot be cancelled by this endpoint.

See `src/Services/Order/OrderService.Api/OrderService.Api.http` and
`src/Services/Product/ProductCrudApi/Inventory.Api.http` for request examples.

## Deliberate learning-project boundaries

- Payment outcomes are simulated; no external payment gateway is contacted.
- Notification requests are persisted as simulated records; no email/SMS
  provider is contacted.
- Cross-service coordination uses synchronous HTTP. A message broker,
  transactional outbox, authentication between services, production retry
  policies, and production observability are outside the current scope.
