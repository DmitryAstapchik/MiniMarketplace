namespace PaymentService.DTOs.Requests;

public class CreatePaymentRequest
{
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
}
