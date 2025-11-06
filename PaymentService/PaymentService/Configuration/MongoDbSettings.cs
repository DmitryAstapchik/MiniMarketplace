namespace PaymentService.Configuration;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "MiniMarketplacePayments";
    public string PaymentsCollectionName { get; set; } = "payments";
}
