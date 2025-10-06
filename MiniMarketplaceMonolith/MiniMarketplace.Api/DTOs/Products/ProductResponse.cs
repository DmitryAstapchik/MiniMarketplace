namespace MiniMarketplace.Api.DTOs.Products
{
    public class ProductResponse
    {
        public int Id { get; set; }

        public required string Name { get; set; }

        public required string Description { get; set; }

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public bool OnSale { get; set; }

        public required string SellerName { get; set; }
    }
}
