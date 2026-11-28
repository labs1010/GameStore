using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Domain;
namespace Reviews.Infrastructure;
public sealed class ReviewRepository(MongoDbContext context) : IReviewRepository
{
    public Task<Review?> GetByIdAsync(ObjectId id, CancellationToken ct) => context.Reviews.Find(x => x.Id == id).FirstOrDefaultAsync(ct)!;
    public Task<bool> ExistsAsync(long gameId, string authorId, CancellationToken ct) => context.Reviews.Find(x => x.GameId == gameId && x.Author.UserId == authorId).AnyAsync(ct);
    public async Task AddAsync(Review review, CancellationToken ct)
    {
        await context.Reviews.InsertOneAsync(review, cancellationToken: ct);
        await new GameNameProjection(context).RepairNewDocumentAsync("reviews", review.GameId, review.Id, ct);
        if (await GetByIdAsync(review.Id, ct) is { } persisted) review.SetProjectedGameName(persisted.GameName);
    }
    public async Task UpdateAsync(Review review, int expectedVersion, CancellationToken ct)
    {
        // Patch rather than replace: retain arbitrary legacy/optional fields and embedded comments.
        var update = Builders<Review>.Update.Set(x => x.Rating, review.Rating).Set(x => x.Text, review.Text).Set(x => x.UpdatedAt, review.UpdatedAt).Inc(x => x.Version, 1);
        var result = await context.Reviews.UpdateOneAsync(x => x.Id == review.Id && x.Version == expectedVersion, update, cancellationToken: ct);
        if (result.MatchedCount == 0) throw new ConflictException("Review version changed or was deleted.");
    }
    public async Task DeleteAsync(ObjectId id, int expectedVersion, CancellationToken ct)
    {
        var result = await context.Reviews.DeleteOneAsync(x => x.Id == id && x.Version == expectedVersion, ct);
        if (result.DeletedCount == 0)
        {
            if (await GetByIdAsync(id, ct) is null) throw new NotFoundException("Review not found.");
            throw new ConflictException("Review version changed.");
        }
    }
}
public sealed class DiscussionRepository(MongoDbContext context) : IDiscussionRepository
{
    public Task<Discussion?> GetByIdAsync(ObjectId id, CancellationToken ct) => context.Discussions.Find(x => x.Id == id).FirstOrDefaultAsync(ct)!;
    public async Task AddAsync(Discussion entity, CancellationToken ct)
    {
        await context.Discussions.InsertOneAsync(entity, cancellationToken: ct);
        await new GameNameProjection(context).RepairNewDocumentAsync("discussions", entity.GameId, entity.Id, ct);
        if (await GetByIdAsync(entity.Id, ct) is { } persisted) entity.SetProjectedGameName(persisted.GameName);
    }
}
public sealed class MessageRepository(MongoDbContext context) : IMessageRepository
{
    public Task<Message?> GetByIdAsync(ObjectId id, CancellationToken ct) => context.Messages.Find(x => x.Id == id).FirstOrDefaultAsync(ct)!;
    public Task AddAsync(Message entity, CancellationToken ct) => context.Messages.InsertOneAsync(entity, cancellationToken: ct);
}
