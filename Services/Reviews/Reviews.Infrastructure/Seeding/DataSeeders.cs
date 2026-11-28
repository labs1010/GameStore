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
        var collection = context.Raw(name);
        var documents = new List<BsonDocument>();
        foreach (var entry in fixtures[name].AsBsonArray)
        {
            var doc = entry.AsBsonDocument;
            LegacyCompatibility.Normalize(doc);
            if (!await collection.Find(new BsonDocument("_id", doc["_id"])).AnyAsync(ct))
                documents.Add(doc);
        }
        if (documents.Count == 0) return;
        try { await collection.InsertManyAsync(documents, new InsertManyOptions { IsOrdered = false }, ct); }
        catch (MongoBulkWriteException<BsonDocument> ex) when (ex.WriteConcernError is null && ex.WriteErrors.All(e => e.Category == ServerErrorCategory.DuplicateKey))
        {
            foreach (var error in ex.WriteErrors)
                if (!await collection.Find(new BsonDocument("_id", documents[error.Index]["_id"])).AnyAsync(ct)) throw;
        }
    }
}
public sealed class DiscussionSeeder(MongoDbContext context) : FixtureSeeder(context, "discussions") { }
public sealed class ReviewSeeder(MongoDbContext context) : FixtureSeeder(context, "reviews") { }
public sealed class MessageSeeder(MongoDbContext context) : FixtureSeeder(context, "messages") { }
