using MiniMarketplace.Domain.Enums;
using System;
using System.Collections.Generic;

namespace MiniMarketplace.Domain.Entities
{
    public class Order : BaseEntity
    {
        public int BuyerId { get; set; }

        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        public required List<OrderItem> Items { get; set; }
    }

    public class OrderItem : BaseEntity
    {
        public int OrderId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public required Order Order { get; set; }
    }
}
