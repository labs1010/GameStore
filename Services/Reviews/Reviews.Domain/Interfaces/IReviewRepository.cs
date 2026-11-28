using MongoDB.Bson;
namespace Reviews.Domain;
public interface IReviewRepository
{
    Task<Review?> GetByIdAsync(ObjectId id, CancellationToken ct);
    Task<bool> ExistsAsync(long gameId, string authorId, CancellationToken ct);
    Task AddAsync(Review review, CancellationToken ct);
    Task UpdateAsync(Review review, int expectedVersion, CancellationToken ct);
    Task DeleteAsync(ObjectId id, int expectedVersion, CancellationToken ct);
}
public interface IDiscussionRepository
{
    Task<Discussion?> GetByIdAsync(ObjectId id, CancellationToken ct);
    Task AddAsync(Discussion entity, CancellationToken ct);
}
public interface IMessageRepository
{
    Task<Message?> GetByIdAsync(ObjectId id, CancellationToken ct);
    Task AddAsync(Message entity, CancellationToken ct);
}
