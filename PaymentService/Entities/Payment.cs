using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using PaymentService.Contracts.Enums;

namespace PaymentService.Entities;

public class Payment
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = null!;

    public int OrderId { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    
    [BsonRepresentation(BsonType.String)]
    public PaymentStatus Status { get; set; }
}
