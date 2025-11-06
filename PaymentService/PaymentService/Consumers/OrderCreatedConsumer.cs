using MassTransit;
using PaymentService.DTOs.Events;
using PaymentService.Services.Interfaces;

namespace PaymentService.Consumers;

public class OrderCreatedConsumer(IPaymentService paymentService) : IConsumer<OrderCreatedEvent>
{
    public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
    {
        var msg = context.Message;
        var req = new DTOs.Requests.CreatePaymentRequest
        {
            OrderId = msg.OrderId,
            UserId = msg.UserId,
            Amount = msg.Amount,
            Currency = "USD"
        };

        // payment processing (synchronously within the consumer)
        await paymentService.CreatePaymentAsync(req, context.CancellationToken);
    }
}
