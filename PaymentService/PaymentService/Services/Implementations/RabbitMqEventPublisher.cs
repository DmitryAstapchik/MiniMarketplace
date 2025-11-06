using MassTransit;
using PaymentService.DTOs.Events;
using PaymentService.Services.Interfaces;

namespace PaymentService.Services.Implementations;

public class RabbitMqEventPublisher(IPublishEndpoint publisher) : IEventPublisher
{
    public Task PublishPaymentStatusAsync(PaymentStatusEvent evt, CancellationToken cancellationToken)
    {
        return publisher.Publish(evt, cancellationToken);
    }
}
