using MassTransit;
using MiniMarketplace.Domain.Interfaces;
using PaymentService.Contracts.Enums;
using PaymentService.Contracts.Events;

namespace MiniMarketplace.Infrastructure.Consumers;

public class PaymentStatusConsumer(IOrderRepository orders, IUnitOfWork unitOfWork) : IConsumer<PaymentStatusEvent>
{
    public async Task Consume(ConsumeContext<PaymentStatusEvent> context)
    {
        var message = context.Message;

        var order = await orders.GetByIdAsync(message.OrderId, context.CancellationToken);
        if (order is null)
        {
            return;
        }
        if (message.Status == PaymentStatus.Success 
            && message.Amount >= order.TotalAmount 
            && order.Status == Domain.Enums.OrderStatus.Pending)
        {
            order.Status = Domain.Enums.OrderStatus.Paid;
        }

        await orders.UpdateAsync(order, context.CancellationToken);
        await unitOfWork.SaveChangesAsync(context.CancellationToken);
    }
}
