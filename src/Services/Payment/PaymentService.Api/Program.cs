using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PaymentService.Api.Middleware;
using PaymentService.Application.Payments.Repositories;
using PaymentService.Application.Payments.Services;
using PaymentService.Infrastructure.Persistence;
using PaymentService.Infrastructure.Repositories;
using Scalar.AspNetCore;
using PaymentWorkflow = PaymentService.Application.Payments.Services.PaymentService;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<PaymentExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");
}

if (!Enum.TryParse<PaymentSimulationOutcome>(
        builder.Configuration["PaymentSimulation:Outcome"],
        ignoreCase: true,
        out var simulationOutcome) ||
    !Enum.IsDefined(simulationOutcome))
{
    throw new InvalidOperationException(
        "PaymentSimulation:Outcome must be Successful or Failed.");
}

builder.Services.AddDbContext<PaymentDbContext>(
    options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IPaymentService>(services =>
    new PaymentWorkflow(
        services.GetRequiredService<IPaymentRepository>(),
        simulationOutcome));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/swagger", options =>
        options.WithTitle("Payment Service API"));
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
