namespace PaymentService.DTOs.Events;

public record PaymentStatusEvent(int OrderId, string PaymentId, string Status, DateTime ProcessedAt);
