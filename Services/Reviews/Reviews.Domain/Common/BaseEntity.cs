using MongoDB.Bson;
namespace Reviews.Domain;
public abstract class BaseEntity
{
    public ObjectId Id { get; private set; } = ObjectId.GenerateNewId();
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }
    public int Version { get; private set; }
    protected void Touch() => UpdatedAt = DateTime.UtcNow;
}
