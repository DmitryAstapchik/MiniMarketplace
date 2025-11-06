using PaymentService.Services.Interfaces;

namespace PaymentService.Services.Implementations;

public class StripePaymentGateway : IPaymentGateway
{
    // payment simulation stub
    public Task<(bool success, string transactionId)> ChargeAsync(decimal amount, string currency, string? method, CancellationToken cancellationToken)
    {
        // simple imitation
        var success = amount > 0;
        var txId = Guid.NewGuid().ToString("N");
        return Task.FromResult((success, txId));
    }
}
