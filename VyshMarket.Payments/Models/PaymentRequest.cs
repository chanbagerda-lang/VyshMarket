namespace VyshMarket.Payments.Models;

public class PaymentRequest
{
    public Guid MessageId { get; set; }
    public Guid OrderId { get; set; }
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
}
