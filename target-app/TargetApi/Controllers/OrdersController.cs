using Microsoft.AspNetCore.Mvc;
using TargetApi.Services;

namespace TargetApi.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("discount")]
    public IActionResult GetDiscount([FromQuery] decimal amount = 100, [FromQuery] int divisor = 0)
    {
        var result = _orderService.CalculateDiscount(amount, divisor);
        return Ok(new { Discount = result });
    }
}
