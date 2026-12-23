
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Registration.API.Events;
using Registration.API.Services;

// 1. Đọc cấu hình RabbitMQ từ biến môi trường
var configuration = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .Build();

// 2. Khởi tạo Logger hiển thị log trên Console
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder
        .AddConsole()
        .SetMinimumLevel(LogLevel.Information);
});

// 3. Hiển thị cấu hình RabbitMQ
Console.WriteLine("======================================");
Console.WriteLine("       RABBITMQ CONNECTION TEST       ");
Console.WriteLine("======================================");

Console.WriteLine($"Host: {configuration["RabbitMQ:HostName"]}");
Console.WriteLine($"Port: {configuration["RabbitMQ:Port"]}");
Console.WriteLine($"Username: {configuration["RabbitMQ:UserName"]}");
Console.WriteLine($"VirtualHost: {configuration["RabbitMQ:VirtualHost"] ?? "/"}");
Console.WriteLine($"Password configured: {!string.IsNullOrEmpty(configuration["RabbitMQ:Password"])}");

// 4. Kiểm tra cấu hình bắt buộc
if (string.IsNullOrWhiteSpace(configuration["RabbitMQ:Password"]))
{
    Console.WriteLine("\nFAILED: RabbitMQ password is missing.");
    return;
}

// 5. Khởi tạo Publisher
var publisher = new RabbitMQPublisher(
    configuration,
    loggerFactory.CreateLogger<RabbitMQPublisher>());

// 6. Tạo sự kiện kiểm thử độc lập, không ghi vào Database
var testEvent = new RegistrationCreatedEvent
{
    RegistrationId = 9999,
    StudentId = 1,
    CourseSectionId = 2,
    RegisteredAt = DateTime.UtcNow
};

// 7. Thực hiện kiểm thử
try
{
    Console.WriteLine("\nĐang gửi sự kiện đến RabbitMQ...");

    await publisher.PublishRegistrationCreatedAsync(testEvent);

    Console.WriteLine("\nPUBLISH COMMAND COMPLETED.");
    Console.WriteLine($"RegistrationId: {testEvent.RegistrationId}");
    Console.WriteLine("Lưu ý: Cần xác nhận message đã được định tuyến vào Queue.");
}
catch (Exception ex)
{
    Console.WriteLine("\nFAILED: Cannot publish RabbitMQ event.");
    Console.WriteLine("Chi tiết lỗi:");
    Console.WriteLine(ex.ToString());
}
