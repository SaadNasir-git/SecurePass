using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SecurePass.Models;

[BsonIgnoreExtraElements]
public class User
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("email")]
    public required string Email { get; set; }

    [BsonElement("password")]
    public required string HashedPassword { get; set; }

    [BsonElement("lastUse")]
    public required DateTime lastUse { get; set; }

    [BsonElement("createdAt")]
    public required DateTime CreatedAt { get; set; }
}