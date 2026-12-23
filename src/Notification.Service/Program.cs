
using Notification.Service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5500",
                "http://127.0.0.1:5500")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddHostedService<Worker>();

var app = builder.Build();

app.UseCors("FrontendPolicy");

app.MapHub<NotificationHub>("/hubs/notification");

app.MapGet("/", () => "Notification Service is running.");

app.Run();
