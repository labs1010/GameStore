using MongoDB.Bson;
using MongoDB.Driver;
namespace Reviews.Infrastructure;
public sealed class GameNameProjection(MongoDbContext context)
{
    private IMongoCollection<BsonDocument> States => context.Raw("gameNameSnapshots");
    private IMongoCollection<BsonDocument> ProcessedEvents => context.Raw("processedEvents");
    public async Task<string> ApplyAsync(Guid eventId, long gameId, string name, string version, bool deleted, CancellationToken ct)
    {
        // Standalone MongoDB cannot run multi-document transactions. Detect topology, not a failed write.
        var hello = await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1), cancellationToken: ct);
        if ((hello.Contains("setName") && hello.GetValue("isWritablePrimary", false).AsBoolean) || hello.GetValue("msg", "").AsString == "isdbgrid")
        {
            // Retry a concurrent first insert using a new transaction; a duplicate-key error aborts the old one.
            for (var attempt = 0; ; attempt++)
            {
                using var session = await context.Client.StartSessionAsync(cancellationToken: ct);
                try
                {
                    return await session.WithTransactionAsync((tx, token) => ApplyCoreAsync(eventId, gameId, name, version, deleted, tx, token),
                        new TransactionOptions(writeConcern: WriteConcern.WMajority), ct);
                }
                catch (MongoWriteException ex) when (attempt < 2 && ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
                { await Task.Delay(TimeSpan.FromMilliseconds(50 * (attempt + 1)), ct); }
            }
        }
        if (context.RequireTransactions || hello.Contains("setName")) throw new InvalidOperationException("Lab08 requires a MongoDB replica set or sharded cluster.");
        return await ApplyCoreAsync(eventId, gameId, name, version, deleted, null, ct);
    }

    private async Task<string> ApplyCoreAsync(Guid eventId, long gameId, string name, string version, bool deleted, IClientSessionHandle? session, CancellationToken ct)
    {
        IFindFluent<BsonDocument,BsonDocument> Find(IMongoCollection<BsonDocument> collection, BsonDocument filter) =>
            session is null ? collection.Find(filter) : collection.Find(session, filter);
        Task<UpdateResult> Update(BsonDocument filter, BsonDocument update, UpdateOptions? options = null) =>
            session is null ? States.UpdateOneAsync(filter, update, options, ct) : States.UpdateOneAsync(session, filter, update, options, ct);
        Task Insert(BsonDocument document) => session is null ? ProcessedEvents.InsertOneAsync(document, cancellationToken: ct) : ProcessedEvents.InsertOneAsync(session, document, cancellationToken: ct);
        var eventKey = eventId.ToString("D");
        var duplicate = await Find(ProcessedEvents, new BsonDocument("_id", eventKey)).AnyAsync(ct);
        if (duplicate)
        {
            var existing = await Find(States, new BsonDocument("_id", gameId)).FirstOrDefaultAsync(ct);
            if (existing is not null)
                foreach (var collection in new[] { "reviews", "discussions" }) await RepairAsync(collection, gameId, existing, null, ct, session);
            return "Duplicate";
        }
        // _id is unique. First initialize an empty state; concurrent insert is harmless.
        try { await Update(new BsonDocument("_id", gameId), new BsonDocument("$setOnInsert", new BsonDocument { { "sourceVersion", "0000000000000000" }, { "gameName", name }, { "isDeleted", false } }), new UpdateOptions { IsUpsert = true }); }
        catch (MongoWriteException ex) when (session is null && ex.WriteError?.Category == ServerErrorCategory.DuplicateKey) { }
        var result = await Update(new BsonDocument { { "_id", gameId }, { "sourceVersion", new BsonDocument("$lt", version) } },
            new BsonDocument("$set", new BsonDocument { { "sourceVersion", version }, { "gameName", name }, { "isDeleted", deleted } }));
        // Always repair from latest canonical state, even for duplicates or stale deliveries.
        var state = await Find(States, new BsonDocument("_id", gameId)).FirstAsync(ct);
        foreach (var collection in new[] { "reviews", "discussions" }) await RepairAsync(collection, gameId, state, null, ct, session);
        try { await Insert(new BsonDocument { { "_id", eventKey }, { "eventId", eventKey }, { "processedAt", DateTime.UtcNow } }); }
        catch (MongoWriteException ex) when (session is null && ex.WriteError?.Category == ServerErrorCategory.DuplicateKey) { duplicate = true; }
        return duplicate ? "Duplicate" : result.ModifiedCount == 0 ? "Stale" : "Applied";
    }
    public async Task RepairNewDocumentAsync(string collection, long gameId, ObjectId id, CancellationToken ct)
    {
        var state = await States.Find(new BsonDocument("_id", gameId)).FirstOrDefaultAsync(ct);
        if (state is not null) await RepairAsync(collection, gameId, state, id, ct);
    }
    private Task RepairAsync(string collection, long gameId, BsonDocument state, ObjectId? id, CancellationToken ct, IClientSessionHandle? session = null)
    {
        var version = state["sourceVersion"].AsString;
        var filter = new BsonDocument { { "gameId", gameId }, { "$or", new BsonArray { new BsonDocument("catalogSourceVersion", new BsonDocument("$exists", false)), new BsonDocument("catalogSourceVersion", new BsonDocument("$lt", version)) } } };
        if (id.HasValue) filter.Add("_id", id.Value);
        // Patch projection only; preserve BSON ObjectId, user data and CRUD version.
        var update = new BsonDocument("$set", new BsonDocument { { "gameName", state["gameName"] }, { "catalogSourceVersion", version } });
        return session is null ? context.Raw(collection).UpdateManyAsync(filter, update, cancellationToken: ct)
            : context.Raw(collection).UpdateManyAsync(session, filter, update, cancellationToken: ct);
    }
}
