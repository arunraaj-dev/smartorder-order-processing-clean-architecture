# Local development

## Prerequisites

- .NET 10 SDK
- PostgreSQL running locally and reachable at `localhost:5432`
- `dotnet-ef` CLI for applying migrations

Docker is not required for these steps.

## Configure local connection strings

The committed `appsettings.Development.json.example` files contain local
database names and a placeholder password. From the repository root, copy
each example to the ignored local configuration filename:

```powershell
Copy-Item src\Services\Customer\CustomerService.Api\appsettings.Development.json.example src\Services\Customer\CustomerService.Api\appsettings.Development.json
Copy-Item src\Services\Product\ProductCrudApi\appsettings.Development.json.example src\Services\Product\ProductCrudApi\appsettings.Development.json
Copy-Item src\Services\Order\OrderService.Api\appsettings.Development.json.example src\Services\Order\OrderService.Api\appsettings.Development.json
Copy-Item src\Services\Payment\PaymentService.Api\appsettings.Development.json.example src\Services\Payment\PaymentService.Api\appsettings.Development.json
Copy-Item src\Services\Notification\NotificationService.Api\appsettings.Development.json.example src\Services\Notification\NotificationService.Api\appsettings.Development.json
```

Edit each copied file and replace `CHANGE_ME` with the password for your local
PostgreSQL user. Never commit the copied `appsettings.Development.json` files.

The Order API's example also points to the local Customer, Product, Payment,
and Notification ports listed in the root README.

## Restore, build, and migrate

Run these commands from the repository root:

```powershell
dotnet restore ProductSystem.slnx
dotnet build ProductSystem.slnx
```

If `dotnet ef` is not installed, install the EF Core CLI:

```powershell
dotnet tool install --global dotnet-ef
```

Apply each service's migrations. The `--environment Development` argument
loads that API's local development connection string.

```powershell
dotnet ef database update --project src\Services\Customer\CustomerService.Infrastructure\CustomerService.Infrastructure.csproj --startup-project src\Services\Customer\CustomerService.Api\CustomerService.Api.csproj -- --environment Development
dotnet ef database update --project src\Services\Product\ProductSystem.Infrastructure\ProductSystem.Infrastructure.csproj --startup-project src\Services\Product\ProductCrudApi\ProductCrudApi.csproj -- --environment Development
dotnet ef database update --project src\Services\Order\OrderService.Infrastructure\OrderService.Infrastructure.csproj --startup-project src\Services\Order\OrderService.Api\OrderService.Api.csproj -- --environment Development
dotnet ef database update --project src\Services\Payment\PaymentService.Infrastructure\PaymentService.Infrastructure.csproj --startup-project src\Services\Payment\PaymentService.Api\PaymentService.Api.csproj -- --environment Development
dotnet ef database update --project src\Services\Notification\NotificationService.Infrastructure\NotificationService.Infrastructure.csproj --startup-project src\Services\Notification\NotificationService.Api\NotificationService.Api.csproj -- --environment Development
```

## Run the services

Run each command in its own VS Code PowerShell terminal from the repository
root. The `http` launch profiles select the Development environment and the
ports shown in the root README.

```powershell
dotnet run --project src\Services\Customer\CustomerService.Api\CustomerService.Api.csproj --launch-profile http
```

```powershell
dotnet run --project src\Services\Product\ProductCrudApi\ProductCrudApi.csproj --launch-profile http
```

```powershell
dotnet run --project src\Services\Payment\PaymentService.Api\PaymentService.Api.csproj --launch-profile http
```

```powershell
dotnet run --project src\Services\Notification\NotificationService.Api\NotificationService.Api.csproj --launch-profile http
```

```powershell
dotnet run --project src\Services\Order\OrderService.Api\OrderService.Api.csproj --launch-profile http
```

Each API's OpenAPI document is available at:

```text
http://localhost:<service-port>/openapi/v1.json
```

## Exercise the checkout workflow

Open the relevant `.http` file in VS Code and send its requests:

- Customer: `src/Services/Customer/CustomerService.Api/CustomerService.Api.http`
- Product: `src/Services/Product/ProductCrudApi/ProductCrudApi.http`
- Inventory: `src/Services/Product/ProductCrudApi/Inventory.Api.http`
- Order: `src/Services/Order/OrderService.Api/OrderService.Api.http`
- Payment: `src/Services/Payment/PaymentService.Api/PaymentService.Api.http`
- Notification: `src/Services/Notification/NotificationService.Api/NotificationService.Api.http`

The normal checkout sequence is: create/find an eligible customer, create a
product with stock, then create an order with an `Idempotency-Key`. Verify the
order, payment, notification record, and product availability through their
own APIs.

To simulate a failed payment, stop the Payment API and restart it with this
environment variable set in that terminal:

```powershell
$env:PaymentSimulation__Outcome = 'Failed'
dotnet run --project src\Services\Payment\PaymentService.Api\PaymentService.Api.csproj --launch-profile http
```

Set the value to `Successful` (or remove the variable) and restart Payment to
restore the normal outcome. A failed payment should cause Order to release
reserved stock. The unknown-outcome recovery path can be exercised by
temporarily pointing the Order API's Payment base URL to an unavailable port,
creating an order, restoring the correct URL, and calling the recovery
endpoint.

The repository currently has request-based manual verification examples but
does not yet contain an automated test project.
