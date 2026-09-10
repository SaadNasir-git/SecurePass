using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SecurePass.Models;

[BsonIgnoreExtraElements]
public class Password
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("userId")]
    public required string UserId { get; set; }

    [BsonElement("username")]
    public required string UserName { get; set; }

    [BsonElement("site")]
    public required string Site { get; set; }

    [BsonElement("password")]
    public required string EncryptedPassword { get; set; }
}