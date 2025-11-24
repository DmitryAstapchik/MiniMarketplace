namespace PaymentService.DTOs.Events;

public record OrderCreatedEvent(int OrderId, int UserId, decimal Amount);
