using Microsoft.AspNetCore.Mvc;
using VyshMarket.Payments.Services;

namespace VyshMarket.Payments.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly PaymentsService _paymentsService;

    public AccountsController(PaymentsService paymentsService)
    {
        _paymentsService = paymentsService;
    }

    [HttpPost("{userId:guid}")]
    public async Task<IActionResult> CreateAccount(Guid userId)
    {
        try
        {
            var account = await _paymentsService.CreateAccountAsync(userId);
            return Ok(account);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpGet("{userId:guid}/balance")]
    public async Task<IActionResult> GetBalance(Guid userId)
    {
        var balance = await _paymentsService.GetBalanceAsync(userId);

        if (balance == null)
            return NotFound("Счёт не найден.");

        return Ok(new { userId, balance });
    }

    [HttpPost("{userId:guid}/topup")]
    public async Task<IActionResult> TopUp(Guid userId, [FromQuery] decimal amount)
    {
        try
        {
            var balance = await _paymentsService.TopUpAsync(userId, amount);

            if (balance == null)
                return NotFound("Счёт не найден.");

            return Ok(new { userId, balance });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
