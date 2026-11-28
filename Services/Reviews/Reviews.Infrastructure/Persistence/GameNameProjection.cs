using MongoDB.Bson;
using MongoDB.Driver;
namespace Reviews.Infrastructure;
public sealed class GameNameProjection(MongoDbContext context)
{
    private IMongoCollection<BsonDocument> States => context.Raw("gameNameSnapshots");
    private IMongoCollection<BsonDocument> ProcessedEvents => context.Raw("processedEvents");
    public async Task<string> ApplyAsync(Guid eventId, long gameId, string name, string version, bool deleted, CancellationToken ct)
    {
        var eventKey = eventId.ToString("D");
        var duplicate = await ProcessedEvents.Find(new BsonDocument("_id", eventKey)).AnyAsync(ct);
        if (duplicate)
        {
            var existing = await States.Find(new BsonDocument("_id", gameId)).FirstOrDefaultAsync(ct);
            if (existing is not null)
                foreach (var collection in new[] { "reviews", "discussions" }) await RepairAsync(collection, gameId, existing, null, ct);
            return "Duplicate";
        }
        // _id is unique. First initialize an empty state; concurrent insert is harmless.
        try { await States.UpdateOneAsync(new BsonDocument("_id", gameId), new BsonDocument("$setOnInsert", new BsonDocument { { "sourceVersion", "0000000000000000" }, { "gameName", name }, { "isDeleted", false } }), new UpdateOptions { IsUpsert = true }, ct); }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey) { }
        var result = await States.UpdateOneAsync(new BsonDocument { { "_id", gameId }, { "sourceVersion", new BsonDocument("$lt", version) } },
            new BsonDocument("$set", new BsonDocument { { "sourceVersion", version }, { "gameName", name }, { "isDeleted", deleted } }), cancellationToken: ct);
        // Always repair from latest canonical state, even for duplicates or stale deliveries.
        var state = await States.Find(new BsonDocument("_id", gameId)).FirstAsync(ct);
        foreach (var collection in new[] { "reviews", "discussions" }) await RepairAsync(collection, gameId, state, null, ct);
        try { await ProcessedEvents.InsertOneAsync(new BsonDocument { { "_id", eventKey }, { "eventId", eventKey }, { "processedAt", DateTime.UtcNow } }, cancellationToken: ct); }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey) { duplicate = true; }
        return duplicate ? "Duplicate" : result.ModifiedCount == 0 ? "Stale" : "Applied";
    }
    public async Task RepairNewDocumentAsync(string collection, long gameId, ObjectId id, CancellationToken ct)
    {
        var state = await States.Find(new BsonDocument("_id", gameId)).FirstOrDefaultAsync(ct);
        if (state is not null) await RepairAsync(collection, gameId, state, id, ct);
    }
    private Task RepairAsync(string collection, long gameId, BsonDocument state, ObjectId? id, CancellationToken ct)
    {
        var version = state["sourceVersion"].AsString;
        var filter = new BsonDocument { { "gameId", gameId }, { "$or", new BsonArray { new BsonDocument("catalogSourceVersion", new BsonDocument("$exists", false)), new BsonDocument("catalogSourceVersion", new BsonDocument("$lt", version)) } } };
        if (id.HasValue) filter.Add("_id", id.Value);
        // Patch projection only; preserve BSON ObjectId, user data and CRUD version.
        return context.Raw(collection).UpdateManyAsync(filter, new BsonDocument("$set", new BsonDocument { { "gameName", state["gameName"] }, { "catalogSourceVersion", version } }), cancellationToken: ct);
    }
}
