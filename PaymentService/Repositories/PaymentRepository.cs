using MongoDB.Driver;
using PaymentService.Configuration;
using PaymentService.Entities;

namespace PaymentService.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly IMongoCollection<Payment> _col;

    public PaymentRepository(IMongoClient client, MongoDbSettings settings)
    {
        var db = client.GetDatabase(settings.DatabaseName);
        _col = db.GetCollection<Payment>(settings.PaymentsCollectionName ?? "payments");
    }

    public Task CreateAsync(Payment payment, CancellationToken cancellationToken)
    {
        return _col.InsertOneAsync(payment, cancellationToken: cancellationToken);
    }

    public async Task<Payment?> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken)
    {
        var filter = Builders<Payment>.Filter.Eq(p => p.OrderId, orderId);
        return await _col.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public Task UpdateAsync(Payment payment, CancellationToken cancellationToken)
    {
        var filter = Builders<Payment>.Filter.Eq(p => p.Id, payment.Id);
        return _col.ReplaceOneAsync(filter, payment, new ReplaceOptions { IsUpsert = false }, cancellationToken);
    }
}
