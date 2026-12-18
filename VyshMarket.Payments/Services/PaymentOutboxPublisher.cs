using System.Text;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using VyshMarket.Payments.Data;
namespace VyshMarket.Payments.Services;

public class PaymentOutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentOutboxPublisher> _logger;
    public PaymentOutboxPublisher(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<PaymentOutboxPublisher> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            UserName = _configuration["RabbitMQ:UserName"] ?? "market",
            Password = _configuration["RabbitMQ:Password"] ?? "marketpass"
        };
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                var options = new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true);
                await using var channel = await connection.CreateChannelAsync(options, stoppingToken);
                await channel.QueueDeclareAsync(
                    queue: "payment-results",
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);
                while (!stoppingToken.IsCancellationRequested)
                {
                    await PublishPendingAsync(channel, stoppingToken);
                    await Task.Delay(3000, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка отправки результатов оплаты");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
    private async Task PublishPendingAsync(IChannel channel, CancellationToken token)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var messages = await context.OutboxMessages
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(20)
            .ToListAsync(token);
        foreach (var message in messages)
        {
            var properties = new BasicProperties
            {
                MessageId = message.Id.ToString(),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent
            };
            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: "payment-results",
                mandatory: true,
                basicProperties: properties,
                body: Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken: token);
            message.PublishedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(token);
            _logger.LogInformation("Результат оплаты {Id} отправлен", message.Id);
        }
    }
}
