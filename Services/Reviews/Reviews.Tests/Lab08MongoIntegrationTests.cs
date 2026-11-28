using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Infrastructure;
using Xunit;
namespace Reviews.Tests;
public sealed class MongoReplicaFactAttribute : FactAttribute
{
    public MongoReplicaFactAttribute() { if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GAMESTORE_REVIEWS_REPLICA_TEST_URI"))) Skip = "Set GAMESTORE_REVIEWS_REPLICA_TEST_URI for transaction tests."; }
}
public sealed class Lab08MongoIntegrationTests
{
    [MongoFact]
    public async Task AllDocumentsUpdatedAndStaleEventsCannotRevert()
    {
        var uri=Environment.GetEnvironmentVariable("GAMESTORE_REVIEWS_TEST_URI")!;
        var database="gamestore_lab08_test_"+Guid.NewGuid().ToString("N");
        var context=new MongoDbContext(Options.Create(new MongoDbOptions{ConnectionString=uri,DatabaseName=database}));
        try
        {
            foreach(var collection in new[]{"reviews","discussions"})
                await context.Raw(collection).InsertManyAsync(Enumerable.Range(0,2).Select(_=>new BsonDocument{{"_id",ObjectId.GenerateNewId()},{"gameId",42L},{"gameName","Old"},{"extra",42}}));
            var projection=new GameNameProjection(context); var id=Guid.NewGuid();
            await Task.WhenAll(projection.ApplyAsync(id,42,"New","0000000000000002",false,default),projection.ApplyAsync(id,42,"New","0000000000000002",false,default));
            await projection.ApplyAsync(Guid.NewGuid(),42,"Stale","0000000000000001",false,default);
            foreach(var collection in new[]{"reviews","discussions"})
            {
                var docs=await context.Raw(collection).Find(new BsonDocument()).ToListAsync(); Assert.Equal(2,docs.Count);
                Assert.All(docs,d=>{Assert.Equal("New",d["gameName"].AsString);Assert.Equal(42,d["extra"].AsInt32);Assert.Equal(BsonType.Int64,d["gameId"].BsonType);});
            }
            Assert.Equal(2L,await context.Raw("processedEvents").CountDocumentsAsync(new BsonDocument()));
        }
        finally { await context.Client.DropDatabaseAsync(database); }
    }
    [MongoReplicaFact]
    public async Task FailedBusinessWriteRollsBackEverythingAndRedeliveryCommitsOnce()
    {
        var uri=Environment.GetEnvironmentVariable("GAMESTORE_REVIEWS_REPLICA_TEST_URI")!;
        var database="gamestore_lab08_tx_test_"+Guid.NewGuid().ToString("N");
        var context=new MongoDbContext(Options.Create(new MongoDbOptions{ConnectionString=uri,DatabaseName=database,RequireTransactions=true}));
        try
        {
            foreach(var collection in new[]{"reviews","discussions","processedEvents","gameNameSnapshots"})
                await context.Database.CreateCollectionAsync(collection);
            await context.Raw("processedEvents").Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(new BsonDocument("eventId",1),new CreateIndexOptions{Unique=true}));
            foreach(var collection in new[]{"reviews","discussions"})
                await context.Raw(collection).InsertOneAsync(new BsonDocument{{"gameId",42L},{"gameName","Old"}});
            await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument{{"collMod","discussions"},{"validator",new BsonDocument("gameName","Old")},{"validationLevel","strict"},{"validationAction","error"}});
            var id=Guid.NewGuid(); var projection=new GameNameProjection(context);
            await Assert.ThrowsAnyAsync<MongoException>(()=>projection.ApplyAsync(id,42,"New","0000000000000002",false,default));
            Assert.Equal(0L,await context.Raw("processedEvents").CountDocumentsAsync(new BsonDocument()));
            Assert.Equal(0L,await context.Raw("gameNameSnapshots").CountDocumentsAsync(new BsonDocument()));
            Assert.Equal("Old",(await context.Raw("reviews").Find(new BsonDocument()).SingleAsync())["gameName"].AsString);
            await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument{{"collMod","discussions"},{"validator",new BsonDocument()}});
            var results=await Task.WhenAll(projection.ApplyAsync(id,42,"New","0000000000000002",false,default),projection.ApplyAsync(id,42,"New","0000000000000002",false,default));
            Assert.Contains("Applied",results); Assert.Contains("Duplicate",results);
            Assert.Equal(1L,await context.Raw("processedEvents").CountDocumentsAsync(new BsonDocument()));
            foreach(var collection in new[]{"reviews","discussions"})
                Assert.Equal("New",(await context.Raw(collection).Find(new BsonDocument()).SingleAsync())["gameName"].AsString);
        }
        finally { await context.Client.DropDatabaseAsync(database); }
    }
}
