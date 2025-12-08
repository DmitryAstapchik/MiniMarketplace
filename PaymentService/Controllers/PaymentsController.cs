using Microsoft.AspNetCore.Mvc;
using PaymentService.Services.Interfaces;
using PaymentService.DTOs.Requests;
using PaymentService.DTOs.Responses;
using Microsoft.AspNetCore.Authorization;
using PaymentService.Authentication;

namespace PaymentService.Controllers;

/// <summary>
/// Controller responsible for creating and retrieving payments.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationOptions.DefaultScheme)]
public class PaymentsController(IPaymentService service) : ControllerBase
{
    /// <summary>
    /// Create a new payment for an order.
    /// </summary>
    /// <param name="request">Payment creation request containing order id and payment details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Returns 201 Created with the created payment, or appropriate error codes.</returns>
    /// <response code="201">Payment created successfully.</response>
    /// <response code="400">Invalid request data.</response>
    /// <response code="401">Unauthorized - missing or invalid API key.</response>
    [HttpPost]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create([FromBody] CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var payment = await service.CreatePaymentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByOrder), new { orderId = payment.OrderId }, payment);
    }

    /// <summary>
    /// Get payments by order id.
    /// </summary>
    /// <param name="orderId">Identifier of the order to fetch payments for.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Returns 200 OK with a list of payments, or 404 if none found.</returns>
    /// <response code="200">Payments found and returned.</response>
    /// <response code="401">Unauthorized - missing or invalid API key.</response>
    /// <response code="404">No payments found for the specified order id.</response>
    [HttpGet("order/{orderId:int}")]
    [ProducesResponseType(typeof(List<PaymentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetByOrder(int orderId, CancellationToken cancellationToken)
    {
        var res = await service.GetByOrderIdAsync(orderId, cancellationToken);
        if (res is null || res.Count == 0) return NotFound();
        return Ok(res);
    }
}
