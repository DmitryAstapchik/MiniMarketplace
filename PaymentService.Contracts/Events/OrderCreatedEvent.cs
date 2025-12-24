namespace PaymentService.Contracts.Events;

public record OrderCreatedEvent(int OrderId, int UserId, decimal Amount);
