using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrderService.Api.Middleware;
using OrderService.Application.Orders.Integrations;
using OrderService.Application.Orders.Repositories;
using OrderService.Application.Orders.Services;
using OrderService.Infrastructure.Clients;
using OrderService.Infrastructure.Persistence;
using OrderService.Infrastructure.Repositories;
using Scalar.AspNetCore;
using OrderWorkflowService = OrderService.Application.Orders.Services.OrderService;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<OrderExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");
}

builder.Services.AddDbContext<OrderDbContext>(
    options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderWorkflowService>();

var customerBaseUrl = GetRequiredServiceBaseUrl(builder.Configuration, "Customer");
var productBaseUrl = GetRequiredServiceBaseUrl(builder.Configuration, "Product");
var paymentBaseUrl = GetRequiredServiceBaseUrl(builder.Configuration, "Payment");
var notificationBaseUrl = GetRequiredServiceBaseUrl(builder.Configuration, "Notification");

builder.Services.AddHttpClient<ICustomerEligibilityClient, CustomerServiceClient>(
    client =>
    {
        client.BaseAddress = customerBaseUrl;
        client.Timeout = TimeSpan.FromSeconds(10);
    });
builder.Services.AddHttpClient<IProductCatalogClient, ProductCatalogClient>(
    client =>
    {
        client.BaseAddress = productBaseUrl;
        client.Timeout = TimeSpan.FromSeconds(10);
    });
builder.Services.AddHttpClient<IInventoryClient, InventoryServiceClient>(
    client =>
    {
        client.BaseAddress = productBaseUrl;
        client.Timeout = TimeSpan.FromSeconds(10);
    });
builder.Services.AddHttpClient<IPaymentClient, PaymentServiceClient>(
    client =>
    {
        client.BaseAddress = paymentBaseUrl;
        client.Timeout = TimeSpan.FromSeconds(10);
    });
builder.Services.AddHttpClient<INotificationClient, NotificationServiceClient>(
    client =>
    {
        client.BaseAddress = notificationBaseUrl;
        client.Timeout = TimeSpan.FromSeconds(10);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/swagger", options =>
        options.WithTitle("Order Service API"));
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();

static Uri GetRequiredServiceBaseUrl(
    IConfiguration configuration,
    string serviceName)
{
    var configuredUrl = configuration[$"Services:{serviceName}:BaseUrl"];
    if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var serviceBaseUrl) ||
        (serviceBaseUrl.Scheme != Uri.UriSchemeHttp &&
         serviceBaseUrl.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            $"Service base URL 'Services:{serviceName}:BaseUrl' is not configured correctly.");
    }

    return serviceBaseUrl;
}
