# SmartOrder: Order Processing Microservices with Clean Architecture

SmartOrder is a .NET learning project that demonstrates an order checkout
workflow across independently running ASP.NET Core services. The Order Service
uses a multi-project Clean Architecture layout. PostgreSQL is used for
persistence, and services communicate over HTTP.

> Payment processing and notifications are simulations. This project does not
> charge real cards or send real email/SMS messages.

## What the project demonstrates

- Separate Customer, Product, Order, Payment, and Notification APIs.
- A database owned by each service; services do not share tables.
- Clean Architecture project boundaries in the Order Service.
- Checkout orchestration with inventory reservation, idempotency, payment,
  compensation, cancellation, and recovery.
- EF Core migrations and API examples that can be run from VS Code.

## Architecture

The Order Service is split into four projects:

```text
OrderService.Domain          Core order concepts
OrderService.Application     Use cases and application contracts
OrderService.Infrastructure  Persistence and HTTP client implementations
OrderService.Api             Controllers, configuration, and composition root
```

The intended dependency direction is inward: Application depends on Domain;
Infrastructure implements application contracts; API wires the application
and infrastructure together. See [docs/architecture.md](docs/architecture.md)
for the service map, data ownership, and checkout flow.

## Technology

- C# and .NET 10
- ASP.NET Core Web API
- Entity Framework Core and Npgsql
- PostgreSQL
- REST/HTTP and OpenAPI

Docker is not required for the local workflow documented here. Run PostgreSQL
locally, then start each API in its own terminal.

## Quick start

1. Install the .NET 10 SDK and start PostgreSQL on `localhost:5432`.
2. Copy the `appsettings.Development.json.example` files beside their matching
   API projects to `appsettings.Development.json`; set your local database
   password in each copy. These local files are ignored by Git.
3. From the repository root, restore and build:

   ```powershell
   dotnet restore ProductSystem.slnx
   dotnet build ProductSystem.slnx
   ```

4. Apply the EF Core migrations as described in
   [docs/local-development.md](docs/local-development.md).
5. Run Customer, Product, Payment, Notification, and Order APIs in separate
   VS Code terminals using the commands in that guide.
6. Use the `.http` files in each API project to exercise the endpoints.

## Local API ports

| Service | HTTP URL |
| --- | --- |
| Customer | `http://localhost:5015` |
| Product | `http://localhost:5023` |
| Order | `http://localhost:5045` |
| Payment | `http://localhost:5047` |
| Notification | `http://localhost:5049` |

When running with the Development environment, each API exposes its OpenAPI
document at `/openapi/v1.json`.

## Important scope notes

- Payment outcome is configurable as `Successful` or `Failed`; it is not a
  payment-provider integration.
- Notification Service records a simulated notification; it does not deliver
  email or SMS.
- Service calls are synchronous HTTP calls. There is no message broker or
  transactional outbox in this learning version.
- The repository contains request-based manual verification examples; it does
  not currently include an automated test project.
