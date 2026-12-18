using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using VyshMarket.Orders.Data;
using VyshMarket.Orders.Models;
namespace VyshMarket.Orders.Services;

public class PaymentResultConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentResultConsumer> _logger;
    public PaymentResultConsumer(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<PaymentResultConsumer> logger)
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
                    queue: "payment-results",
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
                        var result = JsonSerializer.Deserialize<PaymentResult>(ea.Body.Span);
                        if (result == null || result.MessageId == Guid.Empty || result.OrderId == Guid.Empty || result.UserId == Guid.Empty)
                            throw new InvalidOperationException("Некорректный результат оплаты.");
                        using var scope = _scopeFactory.CreateScope();
                        var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
                        var status = OrderStatus.Cancelled;
                        if (result.Success)
                            status = OrderStatus.Finished;
                        int updated = await context.Orders
                            .Where(o => o.Id == result.OrderId && o.UserId == result.UserId && o.Status == OrderStatus.New)
                            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, status), stoppingToken);
                        if (updated == 0)
                        {
                            var order = await context.Orders.AsNoTracking()
                                .FirstOrDefaultAsync(o => o.Id == result.OrderId && o.UserId == result.UserId, stoppingToken);
                            if (order == null)
                                throw new InvalidOperationException("Заказ не найден.");
                            if (order.Status != status)
                                throw new InvalidOperationException("Статус заказа не совпадает с результатом оплаты.");
                        }
                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                        _logger.LogInformation("Статус заказа {OrderId} обновлён", result.OrderId);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка обработки результата оплаты");
                        if (channel.IsOpen)
                            await channel.BasicNackAsync(ea.DeliveryTag, false, true, stoppingToken);
                    }
                };
                await channel.BasicConsumeAsync("payment-results", false, consumer, stoppingToken);
                _logger.LogInformation("Ожидание результатов оплаты");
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
