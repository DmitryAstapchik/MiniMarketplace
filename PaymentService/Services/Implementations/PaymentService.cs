using AutoMapper;
using PaymentService.Contracts.Enums;
using PaymentService.Contracts.Events;
using PaymentService.DTOs.Requests;
using PaymentService.DTOs.Responses;
using PaymentService.Entities;
using PaymentService.Repositories;
using PaymentService.Services.Interfaces;

namespace PaymentService.Services.Implementations;

public class PaymentService(IPaymentRepository repository, IPaymentGateway gateway, IEventPublisher publisher, IMapper mapper) : IPaymentService
{
    public async Task<PaymentResponse> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var payment = new Payment
        {
            OrderId = request.OrderId,
            UserId = request.UserId,
            Amount = request.Amount,
            Status = PaymentStatus.Pending
        };

        // save pending
        await repository.CreateAsync(payment, cancellationToken);

        // charge via gateway
        var (success, _) = await gateway.ChargeAsync(request.Amount, cancellationToken);

        payment.Status = success ? PaymentStatus.Success : PaymentStatus.Failed;

        await repository.UpdateAsync(payment, cancellationToken);

        // publish event
        var evt = new PaymentStatusEvent(payment.OrderId, payment.Id, request.Amount, payment.Status);
        await publisher.PublishPaymentStatusAsync(evt, cancellationToken);

        return mapper.Map<PaymentResponse>(payment);
    }

    public async Task<List<PaymentResponse>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken)
    {
        var payments = await repository.GetByOrderIdAsync(orderId, cancellationToken);
        return [.. payments.Select(p => mapper.Map<PaymentResponse>(p))];
    }
}
