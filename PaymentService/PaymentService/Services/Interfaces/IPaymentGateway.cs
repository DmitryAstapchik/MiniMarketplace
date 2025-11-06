namespace PaymentService.Services.Interfaces;

public interface IPaymentGateway
{
    /// <summary>Process payment and return gateway transaction id and success flag</summary>
    Task<(bool success, string transactionId)> ChargeAsync(decimal amount, string currency, string? method, CancellationToken cancellationToken);
}
