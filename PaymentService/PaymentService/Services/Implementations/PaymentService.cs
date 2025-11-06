using AutoMapper;
using PaymentService.DTOs.Events;
using PaymentService.DTOs.Requests;
using PaymentService.DTOs.Responses;
using PaymentService.Entities;
using PaymentService.Enums;
using PaymentService.Repositories;
using PaymentService.Services.Interfaces;

namespace PaymentService.Services.Implementations;

public class PaymentService(IPaymentRepository repository, IPaymentGateway gateway, IEventPublisher publisher, IMapper mapper) : IPaymentService
{
    public async Task<PaymentResponse> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken = default)
    {
        var payment = new Payment
        {
            OrderId = request.OrderId,
            UserId = request.UserId,
            Amount = request.Amount,
            Currency = request.Currency,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        // save pending
        await repository.CreateAsync(payment, cancellationToken);

        // charge via gateway
        var (success, _) = await gateway.ChargeAsync(request.Amount, request.Currency, request.PaymentMethod, cancellationToken);

        payment.Status = success ? PaymentStatus.Success : PaymentStatus.Failed;
        payment.ProcessedAt = DateTime.UtcNow;

        await repository.UpdateAsync(payment, cancellationToken);

        // publish event
        var evt = new PaymentStatusEvent(payment.OrderId, payment.Id, payment.Status.ToString(), payment.ProcessedAt!.Value);
        await publisher.PublishPaymentStatusAsync(evt, cancellationToken);

        return mapper.Map<PaymentResponse>(payment);
    }

    public async Task<PaymentResponse?> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var p = await repository.GetByOrderIdAsync(orderId, cancellationToken);
        return p is null ? null : mapper.Map<PaymentResponse>(p);
    }
}
