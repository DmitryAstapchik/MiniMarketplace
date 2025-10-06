namespace MiniMarketplace.Domain.Entities
{
    public class Product : BaseEntity
    {
        public required string Name { get; set; }

        public required string Description { get; set; }

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public int SellerId { get; set; }

        public required User Seller { get; set; }

        public bool OnSale { get; set; }
    }
}
