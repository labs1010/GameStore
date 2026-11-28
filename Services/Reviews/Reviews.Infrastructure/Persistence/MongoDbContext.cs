using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Domain;
namespace Reviews.Infrastructure;
public sealed class MongoDbOptions
{
    public string ConnectionString { get; set; } = "";
    public string DatabaseName { get; set; } = "GameStoreReviews";
    public bool Initialize { get; set; } = true;
}
public sealed class MongoDbContext
{
    public MongoDbContext(IOptions<MongoDbOptions> options)
    {
        MongoMappings.Register();
        if (string.IsNullOrWhiteSpace(options.Value.ConnectionString)) throw new InvalidOperationException("MongoDb:ConnectionString must be configured.");
        Client = new MongoClient(options.Value.ConnectionString); Database = Client.GetDatabase(options.Value.DatabaseName);
    }
    public IMongoClient Client { get; }
    public IMongoDatabase Database { get; }
    public IMongoCollection<Review> Reviews => Database.GetCollection<Review>("reviews");
    public IMongoCollection<Discussion> Discussions => Database.GetCollection<Discussion>("discussions");
    public IMongoCollection<Message> Messages => Database.GetCollection<Message>("messages");
    public IMongoCollection<BsonDocument> Raw(string name) => Database.GetCollection<BsonDocument>(name);
}
