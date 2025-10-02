namespace MiniMarketplace.Domain.Entities
{
    public class Product : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public int SellerId { get; set; }

        public User Seller { get; set; } = null!;

        public bool OnSale { get; set; }
    }
}
