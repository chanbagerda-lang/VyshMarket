using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VyshMarket.Orders.Data;
using VyshMarket.Orders.Models;

namespace VyshMarket.Orders.Services;

public class OrdersService
{
    private readonly OrdersDbContext _context;
    public OrdersService(OrdersDbContext context)
    {
        _context = context;
    }
    public async Task<Order> CreateOrderAsync(Guid userId, decimal amount)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("Неверный идентификатор пользователя.");
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Некорректная сумма заказа.");
        var order = new Order
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Amount = amount,
            Status = OrderStatus.New,
            CreatedAt = DateTime.UtcNow
        };
        var messageId = Guid.NewGuid();
        var message = new OutboxMessage
        {
            Id = messageId,
            OrderId = order.Id,
            EventType = "PaymentRequested",
            Payload = JsonSerializer.Serialize(new
            {
                MessageId = messageId,
                OrderId = order.Id,
                UserId = userId,
                Amount = amount
            }),
            CreatedAt = DateTime.UtcNow
        };
        await using var transaction = await _context.Database.BeginTransactionAsync();
        _context.Orders.Add(order);
        _context.OutboxMessages.Add(message);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return order;
    }
    public async Task<List<Order>> GetOrdersAsync(Guid userId)
    {
        return await _context.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
    }
    public async Task<Order?> GetOrderAsync(Guid userId, Guid orderId)
    {
        return await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
    }
}
