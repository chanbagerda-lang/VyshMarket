namespace VyshMarket.Orders.Models;

public enum OrderStatus
{
    New,
    Finished,
    Cancelled
}
public class Order
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public DateTime CreatedAt { get; set; }
}
