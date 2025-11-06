namespace PaymentService.DTOs.Responses;

public class PaymentResponse
{
    public string Id { get; set; } = null!;
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
