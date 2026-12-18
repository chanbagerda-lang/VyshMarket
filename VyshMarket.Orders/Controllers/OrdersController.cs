using Microsoft.AspNetCore.Mvc;
using VyshMarket.Orders.Services;
namespace VyshMarket.Orders.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly OrdersService _ordersService;
    public OrdersController(OrdersService ordersService)
    {
        _ordersService = ordersService;
    }
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromQuery] Guid userId, [FromQuery] decimal amount)
    {
        try
        {
            var order = await _ordersService.CreateOrderAsync(userId, amount);
            return CreatedAtAction(nameof(GetOrder), new { userId, orderId = order.Id }, order);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
    [HttpGet("{userId:guid}")]
    public async Task<IActionResult> GetOrders(Guid userId)
    {
        var orders = await _ordersService.GetOrdersAsync(userId);
        return Ok(orders);
    }
    [HttpGet("{userId:guid}/{orderId:guid}")]
    public async Task<IActionResult> GetOrder(Guid userId, Guid orderId)
    {
        var order = await _ordersService.GetOrderAsync(userId, orderId);
        if (order == null)
            return NotFound("Заказ не найден.");

        return Ok(order);
    }
}
