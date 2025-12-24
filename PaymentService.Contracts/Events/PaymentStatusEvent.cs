using PaymentService.Contracts.Enums;

namespace PaymentService.Contracts.Events;

public record PaymentStatusEvent(int OrderId, string PaymentId, decimal Amount, PaymentStatus Status);
