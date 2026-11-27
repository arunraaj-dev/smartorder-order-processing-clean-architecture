using Microsoft.EntityFrameworkCore;
using NotificationService.Api.Middleware;
using NotificationService.Application.Notifications.Repositories;
using NotificationService.Application.Notifications.Services;
using NotificationService.Infrastructure.Persistence;
using NotificationService.Infrastructure.Repositories;
using Scalar.AspNetCore;
using NotificationWorkflow = NotificationService.Application.Notifications.Services.NotificationService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<NotificationExceptionHandler>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");
}

builder.Services.AddDbContext<NotificationDbContext>(
    options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationWorkflow>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference("/swagger", options =>
        options.WithTitle("Notification Service API"));
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
