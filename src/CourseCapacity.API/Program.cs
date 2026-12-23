
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using CourseCapacity.API.Data;
using CourseCapacity.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình cổng riêng cho REST API và gRPC
builder.WebHost.ConfigureKestrel(options =>
{
    // REST API - HTTP/1.1
    options.ListenAnyIP(8080, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1;
    });

    // gRPC - HTTP/2
    options.ListenAnyIP(8081, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

// Đăng ký CORS cho Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5500",
                "http://127.0.0.1:5500"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Đăng ký REST API
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Đăng ký gRPC Server
builder.Services.AddGrpc();

// Cấu hình PostgreSQL
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

var app = builder.Build();

// REST API
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Cho phép Frontend gọi API
app.UseCors("FrontendPolicy");

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

// gRPC endpoint
app.MapGrpcService<CourseCapacityGrpcService>();

app.Run();
