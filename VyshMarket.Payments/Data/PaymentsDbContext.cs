using Microsoft.EntityFrameworkCore;
using VyshMarket.Payments.Models;
namespace VyshMarket.Payments.Data;

public class PaymentsDbContext : DbContext
{
    public PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : base(options)
    {
    }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<InboxMessage> InboxMessages { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>()
            .HasIndex(a => a.UserId)
            .IsUnique();
        modelBuilder.Entity<Account>()
            .Property(a => a.Balance)
            .HasPrecision(18, 2);
        modelBuilder.Entity<InboxMessage>()
            .HasIndex(m => m.OrderId)
            .IsUnique();
        modelBuilder.Entity<OutboxMessage>()
            .HasIndex(m => m.PublishedAt);
    }
}
