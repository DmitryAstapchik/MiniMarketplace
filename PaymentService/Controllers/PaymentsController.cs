using Microsoft.AspNetCore.Mvc;
using PaymentService.Services.Interfaces;
using PaymentService.DTOs.Requests;

namespace PaymentService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController(IPaymentService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var payment = await service.CreatePaymentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByOrder), new { orderId = payment.OrderId }, payment);
    }

    [HttpGet("order/{orderId:int}")]
    public async Task<IActionResult> GetByOrder(int orderId, CancellationToken cancellationToken)
    {
        var res = await service.GetByOrderIdAsync(orderId, cancellationToken);
        if (res is null || res.Count == 0) return NotFound();
        return Ok(res);
    }
}
