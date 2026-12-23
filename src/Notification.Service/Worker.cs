
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Service;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration,
    IHubContext<NotificationHub> hubContext) : BackgroundService
{
    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = configuration["RabbitMQ:HostName"] ?? "localhost",
                    Port = int.Parse(configuration["RabbitMQ:Port"] ?? "5672"),
                    UserName = configuration["RabbitMQ:UserName"] ?? "guest",
                    Password = configuration["RabbitMQ:Password"] ?? "guest",
                    VirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/"
                };

                logger.LogInformation("Dang ket noi RabbitMQ...");

                _connection = await factory.CreateConnectionAsync(stoppingToken);
                _channel = await _connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

                await _channel.QueueDeclareAsync(
                    queue: "registration.created.queue",
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(_channel);

                consumer.ReceivedAsync += async (sender, eventArgs) =>
                {
                    try
                    {
                        var message = Encoding.UTF8.GetString(
                            eventArgs.Body.ToArray());

                        using var document = JsonDocument.Parse(message);
                        var root = document.RootElement;

                        var registrationId = root
                            .GetProperty("RegistrationId").GetInt32();

                        var studentId = root
                            .GetProperty("StudentId").GetInt32();

                        var courseSectionId = root
                            .GetProperty("CourseSectionId").GetInt32();

                        var eventType = eventArgs.RoutingKey;

                        logger.LogInformation(
                            "Nhan su kien {EventType}, RegistrationId: {Id}",
                            eventType,
                            registrationId);

                        await hubContext.Clients
                            .Group($"course-{courseSectionId}")
                            .SendAsync(
                                "RegistrationUpdated",
                                new
                                {
                                    eventType,
                                    registrationId,
                                    studentId,
                                    courseSectionId
                                },
                                stoppingToken);

                        await _channel!.BasicAckAsync(
                            eventArgs.DeliveryTag,
                            multiple: false,
                            cancellationToken: stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Loi xu ly message RabbitMQ");

                        await _channel!.BasicNackAsync(
                            eventArgs.DeliveryTag,
                            multiple: false,
                            requeue: false,
                            cancellationToken: stoppingToken);
                    }
                };

                await _channel.BasicQosAsync(
                    prefetchSize: 0,
                    prefetchCount: 1,
                    global: false,
                    cancellationToken: stoppingToken);

                await _channel.BasicConsumeAsync(
                    queue: "registration.created.queue",
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                logger.LogInformation(
                    "Notification Service dang lang nghe RabbitMQ...");

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Notification Service dang dung.");
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Khong the ket noi hoac lang nghe RabbitMQ.");
            }
            finally
            {
                if (_channel is not null)
                {
                    await _channel.DisposeAsync();
                    _channel = null;
                }

                if (_connection is not null)
                {
                    await _connection.DisposeAsync();
                    _connection = null;
                }
            }

            if (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Thu ket noi lai RabbitMQ sau 5 giay...");

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
