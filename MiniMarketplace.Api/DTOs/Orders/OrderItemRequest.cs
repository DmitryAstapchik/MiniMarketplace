using System.ComponentModel.DataAnnotations;

namespace MiniMarketplace.Api.DTOs.Orders
{
    public class OrderItemRequest
    {
        [Required]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
        public int Quantity { get; set; }
    }
}
