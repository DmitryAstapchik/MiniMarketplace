using PaymentService.Enums;

namespace PaymentService.DTOs.Events;

public record PaymentStatusEvent(int OrderId, string PaymentId, decimal Amount, PaymentStatus Status);
