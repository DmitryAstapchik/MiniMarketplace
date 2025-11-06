using PaymentService.Entities;

namespace PaymentService.Repositories;

public interface IPaymentRepository
{
    Task CreateAsync(Payment payment, CancellationToken cancellationToken);
    Task<Payment?> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken);
    Task UpdateAsync(Payment payment, CancellationToken cancellationToken);
}
