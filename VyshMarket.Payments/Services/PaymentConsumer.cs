using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using VyshMarket.Payments.Models;
namespace VyshMarket.Payments.Services;

public class PaymentConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentConsumer> _logger;
    public PaymentConsumer(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<PaymentConsumer> logger)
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
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await channel.QueueDeclareAsync(
                    queue: "payment-requests",
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var request = JsonSerializer.Deserialize<PaymentRequest>(ea.Body.Span);
                        if (request == null)
                            throw new InvalidOperationException("Пустое сообщение об оплате.");
                        using var scope = _scopeFactory.CreateScope();
                        var processor = scope.ServiceProvider.GetRequiredService<PaymentProcessor>();
                        await processor.ProcessAsync(request.MessageId, request.OrderId, request.UserId, request.Amount, stoppingToken);
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                        _logger.LogInformation("Заказ {OrderId} обработан", request.OrderId);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка обработки платежа");
                        await Task.Delay(1000, stoppingToken);
                        if (channel.IsOpen)
                            await channel.BasicNackAsync(ea.DeliveryTag, false, true, stoppingToken);
                    }
                };
                await channel.BasicConsumeAsync("payment-requests", false, consumer, stoppingToken);
                _logger.LogInformation("Ожидание запросов на оплату");
                while (channel.IsOpen && !stoppingToken.IsCancellationRequested)
                    await Task.Delay(1000, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка подключения к RabbitMQ");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
}
