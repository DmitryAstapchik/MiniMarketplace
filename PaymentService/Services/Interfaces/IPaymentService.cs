using PaymentService.DTOs.Requests;
using PaymentService.DTOs.Responses;

namespace PaymentService.Services.Interfaces;

public interface IPaymentService
{
    Task<PaymentResponse> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken);
    Task<List<PaymentResponse>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken);
}
