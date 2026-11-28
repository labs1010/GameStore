using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Domain;
namespace Reviews.Infrastructure;
public static class LegacyCompatibility
{
    public static void NormalizeAuthor(BsonDocument author)
    {
        var alias = author["alias"].AsString;
        if (!author.Contains("userId")) author["userId"] = Author.LegacyId(alias);
        if (!author.Contains("displayName")) author["displayName"] = alias;
    }
    public static void Normalize(BsonDocument doc)
    {
        NormalizeAuthor(doc["author"].AsBsonDocument);
        if (!doc.Contains("version")) doc["version"] = 0;
        if (!doc.Contains("updatedAt")) doc["updatedAt"] = BsonNull.Value;
        if (doc.TryGetValue("comments", out var comments)) foreach (var c in comments.AsBsonArray) NormalizeAuthor(c.AsBsonDocument["author"].AsBsonDocument);
    }
    public static async Task UpgradeAsync(MongoDbContext context, CancellationToken ct)
    {
        // Server-side pipeline updates missing fields only; retains all other data and array elements.
        const string author = "{$mergeObjects:['$author',{userId:{$ifNull:['$author.userId',{$concat:['legacy:','$author.alias']}]},displayName:{$ifNull:['$author.displayName','$author.alias']}}]}";
        foreach (var name in new[] { "discussions", "reviews", "messages" })
        {
            var fields = BsonDocument.Parse("{author:" + author + ",version:{$ifNull:['$version',0]},updatedAt:{$ifNull:['$updatedAt',null]}}");
            if (name == "reviews") fields.Add("comments", BsonDocument.Parse("{$map:{input:'$comments',as:'c',in:{$mergeObjects:['$$c',{author:{$mergeObjects:['$$c.author',{userId:{$ifNull:['$$c.author.userId',{$concat:['legacy:','$$c.author.alias']}]},displayName:{$ifNull:['$$c.author.displayName','$$c.author.alias']}}]}}]}}}"));
            var pipeline = new BsonDocument[] { new("$set", fields) };
            await context.Raw(name).UpdateManyAsync(FilterDefinition<BsonDocument>.Empty, Builders<BsonDocument>.Update.Pipeline(pipeline), cancellationToken: ct);
        }
    }
}
