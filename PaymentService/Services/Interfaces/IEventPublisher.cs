using PaymentService.Contracts.Events;

namespace PaymentService.Services.Interfaces;

public interface IEventPublisher
{
    Task PublishPaymentStatusAsync(PaymentStatusEvent evt, CancellationToken cancellationToken);
}
