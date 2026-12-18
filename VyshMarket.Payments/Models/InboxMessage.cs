namespace VyshMarket.Payments.Models;

public class InboxMessage
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public DateTime ProcessedAt { get; set; }
}
