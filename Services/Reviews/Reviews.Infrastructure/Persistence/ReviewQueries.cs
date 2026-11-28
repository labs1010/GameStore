using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Application;
namespace Reviews.Infrastructure;
public sealed class ReviewQueries(MongoDbContext context) : IReviewQueries
{
    private static BsonDocument Projection() => new("$project", new BsonDocument {
        { "_id", 1 }, { "gameId", 1 }, { "gameName", 1 }, { "author", 1 }, { "rating", 1 }, { "text", 1 }, { "comments", 1 }, { "version", 1 }, { "createdAt", 1 }, { "updatedAt", 1 }, { "discussionId", 1 }, { "screenshots", 1 }, { "playtimeHours", 1 },
        { "commentsCount", new BsonDocument("$size", new BsonDocument("$ifNull", new BsonArray { "$comments", new BsonArray() })) }
    });
    private static AuthorDto Author(BsonDocument d) => new() { Alias = d["alias"].AsString, UserId = d.GetValue("userId", "legacy:" + d["alias"].AsString).AsString, DisplayName = d.GetValue("displayName", d["alias"]).AsString };
    private static ReviewDto ToDto(BsonDocument d) => new() {
        Id = d["_id"].AsObjectId.ToString(), GameId = d["gameId"].ToInt64(), GameName = d["gameName"].AsString,
        Author = Author(d["author"].AsBsonDocument), Rating = d["rating"].AsInt32, Text = d["text"].AsString,
        Comments = d.GetValue("comments", new BsonArray()).AsBsonArray.Select(v => { var c = v.AsBsonDocument; return new CommentDto { Author = Author(c["author"].AsBsonDocument), Text = c["text"].AsString, CreatedAt = c["createdAt"].AsBsonDateTime.ToUniversalTime() }; }).ToList(),
        CommentsCount = d["commentsCount"].AsInt32, Version = d.GetValue("version", 0).AsInt32,
        DiscussionId = d.TryGetValue("discussionId", out var thread) ? thread.AsObjectId.ToString() : null,
        Screenshots = d.TryGetValue("screenshots", out var shots) ? shots.AsBsonArray.Select(v => v.AsString).ToList() : null,
        PlaytimeHours = d.TryGetValue("playtimeHours", out var hours) ? hours.AsInt32 : null,
        CreatedAt = d["createdAt"].AsBsonDateTime.ToUniversalTime(), UpdatedAt = d.GetValue("updatedAt", BsonNull.Value).IsBsonNull ? null : d["updatedAt"].AsBsonDateTime.ToUniversalTime()
    };
    public async Task<ReviewDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var doc = await context.Raw("reviews").Aggregate<BsonDocument>(new BsonDocument[] { new("$match", new BsonDocument("_id", ObjectId.Parse(id))), Projection() }).FirstOrDefaultAsync(ct);
        return doc is null ? null : ToDto(doc);
    }
    public async Task<PagedResult<ReviewDto>> GetListAsync(long? gameId, string? search, int page, int pageSize, CancellationToken ct)
    {
        var filter = new BsonDocument();
        if (gameId.HasValue) filter.Add("gameId", new BsonInt64(gameId.Value));
        if (!string.IsNullOrWhiteSpace(search)) filter.Add("$text", new BsonDocument("$search", search));
        var stages = new BsonDocument[] { new("$match", filter), new("$sort", new BsonDocument { { "createdAt", -1 }, { "_id", -1 } }), new("$skip", (page-1)*pageSize), new("$limit", pageSize), Projection() };
        var raw = context.Raw("reviews");
        var items = await raw.Aggregate<BsonDocument>(stages).ToListAsync(ct);
        var count = await raw.Aggregate<BsonDocument>(new BsonDocument[] { new("$match", filter), new("$count", "total") }).FirstOrDefaultAsync(ct);
        return new(items.Select(ToDto).ToArray(), count is null ? 0 : count["total"].ToInt64(), page, pageSize);
    }
}
