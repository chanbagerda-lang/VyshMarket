using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VyshMarket.Payments.Data;
using VyshMarket.Payments.Models;
namespace VyshMarket.Payments.Services;

public class PaymentProcessor
{
    private readonly PaymentsDbContext _context;
    public PaymentProcessor(PaymentsDbContext context)
    {
        _context = context;
    }
    public async Task<bool> ProcessAsync(Guid messageId, Guid orderId, Guid userId, decimal amount, CancellationToken token = default)
    {
        if (messageId == Guid.Empty || orderId == Guid.Empty || userId == Guid.Empty)
            throw new ArgumentException("Некорректный идентификатор.");
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Некорректная сумма оплаты.");
        await using var transaction = await _context.Database.BeginTransactionAsync(token);
        int inserted = await _context.Database.ExecuteSqlInterpolatedAsync(
            $@"INSERT INTO ""InboxMessages"" (""Id"", ""OrderId"", ""ProcessedAt"")
               VALUES ({messageId}, {orderId}, {DateTime.UtcNow})
               ON CONFLICT (""OrderId"") DO NOTHING", token);
        if (inserted == 0)
        {
            await transaction.RollbackAsync(token);
            return false;
        }
        int updated = await _context.Accounts
            .Where(a => a.UserId == userId && a.Balance >= amount)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Balance, a => a.Balance - amount), token);
        bool success = updated == 1;
        var resultId = Guid.NewGuid();
        var result = new OutboxMessage
        {
            Id = resultId,
            OrderId = orderId,
            EventType = "PaymentCompleted",
            Payload = JsonSerializer.Serialize(new
            {
                MessageId = resultId,
                OrderId = orderId,
                UserId = userId,
                Success = success
            }),
            CreatedAt = DateTime.UtcNow
        };
        _context.OutboxMessages.Add(result);
        await _context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }
}
