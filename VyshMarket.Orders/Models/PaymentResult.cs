namespace VyshMarket.Orders.Models;

public class PaymentResult
{
    public Guid MessageId { get; set; }
    public Guid OrderId { get; set; }
    public Guid UserId { get; set; }
    public bool Success { get; set; }
}
