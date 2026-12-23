
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Registration.API.Events;

namespace Registration.API.Services;

public class RabbitMQPublisher
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQPublisher> _logger;

    public RabbitMQPublisher(
        IConfiguration configuration,
        ILogger<RabbitMQPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task PublishRegistrationCreatedAsync(
        RegistrationCreatedEvent message)
    {
        await PublishAsync("registration.created", message);
    }

    public async Task PublishRegistrationCancelledAsync(
        RegistrationCancelledEvent message)
    {
        await PublishAsync("registration.cancelled", message);
    }

    private async Task PublishAsync<T>(
        string routingKey,
        T message)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            Port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest",
            VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/"
        };

        try
        {
            await using var connection =
                await factory.CreateConnectionAsync();

            await using var channel =
                await connection.CreateChannelAsync();

            // Bắt sự kiện message bị trả về vì không định tuyến được
            channel.BasicReturnAsync += (sender, args) =>
            {
                _logger.LogError(
                    "RABBITMQ MESSAGE RETURNED! ReplyCode: {ReplyCode}, ReplyText: {ReplyText}, Exchange: {Exchange}, RoutingKey: {RoutingKey}",
                    args.ReplyCode,
                    args.ReplyText,
                    args.Exchange,
                    args.RoutingKey);

                return Task.CompletedTask;
            };

            await channel.ExchangeDeclareAsync(
                exchange: "course.registration.events",
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false);

            var body = Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(message));

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent
            };

            await channel.BasicPublishAsync(
                exchange: "course.registration.events",
                routingKey: routingKey,
                mandatory: true,
                basicProperties: properties,
                body: body);

            _logger.LogInformation(
                "RabbitMQ publish command completed. Exchange: {Exchange}, RoutingKey: {RoutingKey}",
                "course.registration.events",
                routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish RabbitMQ event: {RoutingKey}",
                routingKey);

            throw;
        }
    }
}
