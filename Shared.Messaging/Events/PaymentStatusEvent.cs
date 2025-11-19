namespace Shared.Messaging.Events;

public record PaymentStatusEvent(int OrderId, string PaymentId, string Status);
