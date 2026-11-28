using MongoDB.Bson;
using MongoDB.Driver;
namespace Reviews.Infrastructure;
public interface IDataSeeder { Task SeedAsync(CancellationToken ct = default); }
public abstract class FixtureSeeder(MongoDbContext context, string name) : IDataSeeder
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        using var stream = typeof(FixtureSeeder).Assembly.GetManifestResourceStream("Reviews.Fixtures.json") ?? throw new InvalidOperationException("Missing fixtures.");
        using var reader = new StreamReader(stream);
        var fixtures = BsonDocument.Parse(await reader.ReadToEndAsync(ct));
        var writes = new List<WriteModel<BsonDocument>>();
        foreach (var entry in fixtures[name].AsBsonArray)
        {
            var doc = entry.AsBsonDocument; LegacyCompatibility.Normalize(doc);
            var id = doc["_id"]; doc.Remove("_id");
            writes.Add(new UpdateOneModel<BsonDocument>(new BsonDocument("_id", id), new BsonDocument("$setOnInsert", doc)) { IsUpsert = true });
        }
        if (writes.Count > 0) await context.Raw(name).BulkWriteAsync(writes, new BulkWriteOptions { IsOrdered = true }, ct);
    }
}
public sealed class DiscussionSeeder(MongoDbContext context) : FixtureSeeder(context, "discussions") { }
public sealed class ReviewSeeder(MongoDbContext context) : FixtureSeeder(context, "reviews") { }
public sealed class MessageSeeder(MongoDbContext context) : FixtureSeeder(context, "messages") { }
