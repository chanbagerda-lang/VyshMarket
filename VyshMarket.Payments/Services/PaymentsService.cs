using Microsoft.EntityFrameworkCore;
using VyshMarket.Payments.Data;
using VyshMarket.Payments.Models;

namespace VyshMarket.Payments.Services;

public class PaymentsService
{
    private readonly PaymentsDbContext _context;

    public PaymentsService(PaymentsDbContext context)
    {
        _context = context;
    }

    public async Task<Account> CreateAccountAsync(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("Неверный идентификатор пользователя.");

        bool exists = await _context.Accounts.AnyAsync(a => a.UserId == userId);

        if (exists)
            throw new InvalidOperationException("Счёт уже существует.");

        var account = new Account
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Balance = 0,
            CreatedAt = DateTime.UtcNow
        };

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();

        return account;
    }

    public async Task<decimal?> GetBalanceAsync(Guid userId)
    {
        return await _context.Accounts
            .Where(a => a.UserId == userId)
            .Select(a => (decimal?)a.Balance)
            .FirstOrDefaultAsync();
    }

    public async Task<decimal?> TopUpAsync(Guid userId, decimal amount)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Некорректная сумма пополнения.");

        int updated = await _context.Accounts
            .Where(a => a.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Balance, a => a.Balance + amount));

        if (updated == 0)
            return null;

        return await GetBalanceAsync(userId);
    }
}
