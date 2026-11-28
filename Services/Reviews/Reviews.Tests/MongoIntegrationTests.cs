using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Application;
using Reviews.Domain;
using Xunit;
namespace Reviews.Tests;
// Explicit opt-in. Only a unique temporary database is created/dropped, never GameStoreReviews.
public sealed class MongoFactAttribute : FactAttribute
{
    public MongoFactAttribute() { if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GAMESTORE_REVIEWS_TEST_URI"))) Skip = "Set GAMESTORE_REVIEWS_TEST_URI for live MongoDB tests."; }
}
public class MongoIntegrationTests
{
    [MongoFact, Trait("Category","MongoIntegration")]
    public async Task LiveApiLegacyCrudSearchConcurrencyAndSeed()
    {
        var uri = Environment.GetEnvironmentVariable("GAMESTORE_REVIEWS_TEST_URI")!;
        var databaseName = "gamestore_lab04_test_" + Guid.NewGuid().ToString("N");
        var mongo = new MongoClient(uri); var db = mongo.GetDatabase(databaseName); var raw = db.GetCollection<BsonDocument>("reviews");
        var legacyId = ObjectId.GenerateNewId();
        var legacy = new BsonDocument { {"_id",legacyId},{"gameId",new BsonInt64(987)},{"gameName","Old game"},{"author",new BsonDocument("alias","Old")},{"rating",4},{"text","legacy"},{"createdAt",new BsonDateTime(DateTime.UtcNow)},{"comments",new BsonArray()},{"screenshots",new BsonArray {"old.png"}},{"extra",42} };
        try
        {
            await raw.InsertOneAsync(legacy);
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureAppConfiguration((_,cfg) => cfg.AddInMemoryCollection(new Dictionary<string,string?> { ["MongoDb:ConnectionString"]=uri,["MongoDb:DatabaseName"]=databaseName,["MongoDb:Initialize"]="true" })));
            using var api = factory.CreateClient();
            Assert.Equal(HttpStatusCode.OK,(await api.GetAsync("/health")).StatusCode);
            var old = await api.GetFromJsonAsync<ReviewDto>($"/api/reviews/{legacyId}"); Assert.Equal("legacy:Old",old!.Author.UserId);
            Assert.Equal(HttpStatusCode.NoContent,(await api.PutAsJsonAsync($"/api/reviews/{legacyId}",new {rating=5,text="updated",expectedVersion=0})).StatusCode);
            var stored = await raw.Find(new BsonDocument("_id",legacyId)).FirstAsync(); Assert.Equal(42,stored["extra"].AsInt32); Assert.Equal("old.png",stored["screenshots"][0].AsString);
            var bad = await api.PostAsJsonAsync("/api/reviews",new CreateReviewCommand(777,"Game","qa","QA",10,"word")); Assert.Equal(HttpStatusCode.BadRequest,bad.StatusCode); Assert.Contains("errors",await bad.Content.ReadAsStringAsync());
            var cmd = new CreateReviewCommand(777,"Game","qa","QA",5,"uniquequeryword");
            var created = await api.PostAsJsonAsync("/api/reviews",cmd); Assert.Equal(HttpStatusCode.Created,created.StatusCode); Assert.NotNull(created.Headers.Location);
            var dto = (await created.Content.ReadFromJsonAsync<ReviewDto>())!; var path = $"/api/reviews/{dto.Id}";
            Assert.Equal(HttpStatusCode.OK,(await api.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict,(await api.PostAsJsonAsync("/api/reviews",cmd)).StatusCode);
            Assert.Equal(HttpStatusCode.Created,(await api.PostAsJsonAsync("/api/reviews",cmd with { AuthorId="qa2",Text="another" })).StatusCode);
            var search = await api.GetFromJsonAsync<PagedResult<ReviewDto>>("/api/reviews?gameId=777&search=uniquequeryword"); Assert.Single(search!.Items);
            var p1 = await api.GetFromJsonAsync<PagedResult<ReviewDto>>("/api/reviews?gameId=777&page=1&pageSize=1"); var p2 = await api.GetFromJsonAsync<PagedResult<ReviewDto>>("/api/reviews?gameId=777&page=2&pageSize=1"); Assert.Equal(2L,p1!.Total); Assert.NotEqual(p1.Items[0].Id,p2!.Items[0].Id);
            // Concurrent writers: exactly one succeeds; the other is stale.
            var edits = await Task.WhenAll(api.PutAsJsonAsync(path,new {rating=4,text="A",expectedVersion=0}),api.PutAsJsonAsync(path,new {rating=3,text="B",expectedVersion=0}));
            Assert.Contains(edits,r=>r.StatusCode==HttpStatusCode.NoContent); Assert.Contains(edits,r=>r.StatusCode==HttpStatusCode.Conflict);
            var fresh = await api.GetFromJsonAsync<ReviewDto>(path); Assert.Equal(1,fresh!.Version);
            Assert.Equal(HttpStatusCode.Conflict,(await api.DeleteAsync(path+"?expectedVersion=0")).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent,(await api.DeleteAsync(path+"?expectedVersion=1")).StatusCode); Assert.Equal(HttpStatusCode.NotFound,(await api.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,(await api.GetAsync("/api/reviews/invalid")).StatusCode);
            var indexes = await (await raw.Indexes.ListAsync()).ToListAsync(); Assert.Contains(indexes,x=>x["name"].AsString=="reviews_game_author_unique" && x["unique"].AsBoolean); Assert.Contains(indexes,x=>x["name"].AsString=="reviews_text");
            var invalid = (BsonDocument)stored.DeepClone(); invalid["_id"]=ObjectId.GenerateNewId(); invalid["rating"]=10; invalid["author"]["userId"]="other";
            var schemaError = await Assert.ThrowsAsync<MongoWriteException>(() => raw.InsertOneAsync(invalid)); Assert.Equal(121,schemaError.WriteError.Code);
            var counts = new Dictionary<string,long>(); foreach(var name in new[]{"reviews","discussions","messages"}) counts[name]=await db.GetCollection<BsonDocument>(name).CountDocumentsAsync(new BsonDocument());
            using var secondFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureAppConfiguration((_,cfg) => cfg.AddInMemoryCollection(new Dictionary<string,string?> { ["MongoDb:ConnectionString"]=uri,["MongoDb:DatabaseName"]=databaseName,["MongoDb:Initialize"]="true" })));
            using var second = secondFactory.CreateClient(); Assert.Equal(HttpStatusCode.OK,(await second.GetAsync("/health")).StatusCode);
            foreach(var (name,count) in counts) Assert.Equal(count,await db.GetCollection<BsonDocument>(name).CountDocumentsAsync(new BsonDocument()));
            var after = await raw.Find(new BsonDocument("_id",legacyId)).FirstAsync(); Assert.Equal("updated",after["text"].AsString); Assert.Equal(42,after["extra"].AsInt32);
        }
        finally { await mongo.DropDatabaseAsync(databaseName); }
    }
}
