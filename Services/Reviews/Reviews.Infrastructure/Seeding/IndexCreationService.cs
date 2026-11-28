using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
namespace Reviews.Infrastructure;
public sealed class IndexCreationService(MongoDbContext context, IEnumerable<IDataSeeder> seeders, IOptions<MongoDbOptions> options, ILogger<IndexCreationService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        if (!options.Value.Initialize) return;
        await EnsureCollectionsAsync(ct);
        foreach (var collection in new[] { "processedEvents", "gameNameSnapshots" })
        {
            try { await context.Database.CreateCollectionAsync(collection, cancellationToken: ct); }
            catch (MongoCommandException ex) when (ex.Code == 48) { }
        }
        await IndexAsync("processedEvents", new BsonDocument("eventId",1), "processed_event_id_unique", true, ct);
        await LegacyCompatibility.UpgradeAsync(context, ct);
        // Fail startup on duplicate historical authors; never delete or merge existing reviews.
        await IndexAsync("reviews", new BsonDocument { { "gameId", 1 }, { "createdAt", -1 }, { "_id", -1 } }, "reviews_game_date", false, ct);
        await IndexAsync("reviews", new BsonDocument("text", "text"), "reviews_text", false, ct, "none");
        await IndexAsync("reviews", new BsonDocument { { "gameId", 1 }, { "author.userId", 1 } }, "reviews_game_author_unique", true, ct);
        await IndexAsync("discussions", new BsonDocument { { "gameId", 1 }, { "createdAt", -1 } }, "discussions_game_date", false, ct);
        await IndexAsync("messages", new BsonDocument { { "discussionId", 1 }, { "createdAt", 1 }, { "_id", 1 } }, "messages_thread_date", false, ct);
        foreach (var seeder in seeders) await seeder.SeedAsync(ct);
        logger.LogInformation("MongoDB schema, legacy compatibility, indexes and seed initialization complete");
    }
    private async Task IndexAsync(string collection, BsonDocument keys, string name, bool unique, CancellationToken ct, string? language = null)
    {
        var options = new CreateIndexOptions { Name = name, Unique = unique ? true : null, DefaultLanguage = language };
        await context.Raw(collection).Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(keys, options), cancellationToken: ct);
    }
    private async Task EnsureCollectionsAsync(CancellationToken ct)
    {
        var schemas = BsonDocument.Parse(Schemas);
        foreach (var item in schemas)
        {
            BsonDocument Command(string op) => new() { { op, item.Name }, { "validator", new BsonDocument("$jsonSchema", item.Value) }, { "validationLevel", "strict" }, { "validationAction", "error" } };
            try { await context.Database.RunCommandAsync<BsonDocument>(Command("create"), cancellationToken: ct); }
            catch (MongoCommandException e) when (e.Code == 48) { await context.Database.RunCommandAsync<BsonDocument>(Command("collMod"), cancellationToken: ct); }
        }
    }
    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
    private const string Schemas = """
    {"reviews":{"bsonType":"object","required":["_id","gameId","gameName","author","rating","text","createdAt","comments","version","updatedAt"],"properties":{"_id":{"bsonType":"objectId"},"author":{"bsonType":"object","required":["alias","userId","displayName"],"properties":{"alias":{"bsonType":"string","minLength":1},"userId":{"bsonType":"string","minLength":1},"displayName":{"bsonType":"string","minLength":1}}},"createdAt":{"bsonType":"date"},"version":{"bsonType":"int","minimum":0},"updatedAt":{"bsonType":["date","null"]},"gameId":{"bsonType":"long","minimum":1},"gameName":{"bsonType":"string","minLength":1},"rating":{"bsonType":"int","minimum":1,"maximum":5},"text":{"bsonType":"string","minLength":1},"comments":{"bsonType":"array","maxItems":20,"items":{"bsonType":"object","required":["author","text","createdAt"],"properties":{"author":{"bsonType":"object","required":["alias","userId","displayName"],"properties":{"alias":{"bsonType":"string","minLength":1},"userId":{"bsonType":"string","minLength":1},"displayName":{"bsonType":"string","minLength":1}}},"text":{"bsonType":"string","minLength":1},"createdAt":{"bsonType":"date"}}}},"discussionId":{"bsonType":"objectId"},"screenshots":{"bsonType":"array","items":{"bsonType":"string","minLength":1}},"playtimeHours":{"bsonType":"int","minimum":0}}},"discussions":{"bsonType":"object","required":["_id","gameId","gameName","title","author","createdAt","version","updatedAt"],"properties":{"_id":{"bsonType":"objectId"},"author":{"bsonType":"object","required":["alias","userId","displayName"],"properties":{"alias":{"bsonType":"string","minLength":1},"userId":{"bsonType":"string","minLength":1},"displayName":{"bsonType":"string","minLength":1}}},"createdAt":{"bsonType":"date"},"version":{"bsonType":"int","minimum":0},"updatedAt":{"bsonType":["date","null"]},"gameId":{"bsonType":"long","minimum":1},"gameName":{"bsonType":"string","minLength":1},"title":{"bsonType":"string","minLength":1}}},"messages":{"bsonType":"object","required":["_id","discussionId","author","text","createdAt","version","updatedAt"],"properties":{"_id":{"bsonType":"objectId"},"author":{"bsonType":"object","required":["alias","userId","displayName"],"properties":{"alias":{"bsonType":"string","minLength":1},"userId":{"bsonType":"string","minLength":1},"displayName":{"bsonType":"string","minLength":1}}},"createdAt":{"bsonType":"date"},"version":{"bsonType":"int","minimum":0},"updatedAt":{"bsonType":["date","null"]},"discussionId":{"bsonType":"objectId"},"text":{"bsonType":"string","minLength":1}}}}
    """;
}
