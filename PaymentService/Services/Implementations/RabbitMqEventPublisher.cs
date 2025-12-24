using MassTransit;
using PaymentService.Contracts.Events;
using PaymentService.Services.Interfaces;

namespace PaymentService.Services.Implementations
{
    public class RabbitMqEventPublisher(IServiceProvider serviceProvider) : IEventPublisher
    {
        // Publish a payment status event safely within a scoped context
        public async Task PublishPaymentStatusAsync(PaymentStatusEvent evt, CancellationToken cancellationToken)
        {
            // Create a scoped container for scoped dependencies
            using var scope = serviceProvider.CreateScope();

            // Resolve the IPublishEndpoint safely within this scope
            var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

            // Publish the event
            await publisher.Publish(evt, cancellationToken);
        }
    }
}
