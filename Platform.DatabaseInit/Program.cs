using System.Text.RegularExpressions;
using Catalog.Dal;
using Catalog.Dal.Seeding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MongoDB.Bson;
using MongoDB.Driver;
using Reviews.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);
var config = builder.Configuration;
string Required(string name) => config[name] ?? throw new InvalidOperationException($"Missing {name}");
string Password(string name)
{
    var password = Required(name);
    if (!Regex.IsMatch(password, "^[a-zA-Z0-9]{16,128}$")) throw new InvalidOperationException($"Invalid {name} format: use 16–128 alphanumeric characters");
    return password;
}
var root = Required("ProjectRoot");
var ordersPassword = Password("OrdersPassword");
var catalogPassword = Password("CatalogPassword");
var reviewsPassword = Password("ReviewsPassword");
var ordersConnection = Required("ConnectionStrings:OrdersAdmin");
var catalogConnection = Required("ConnectionStrings:CatalogAdmin");
var mongoConnection = Required("ConnectionStrings:ReviewsAdmin");
using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
var ct = timeout.Token;
await RunSql(ordersConnection, new[] { "db/p1/schema.sql", "db/p1/lab08-events.sql", "db/p1/procedures.sql", "db/p1/seed.sql", "scripts/orders-access.sql" }, "OrdersPassword", ordersPassword, ct);
Console.WriteLine("Orders initialized");
await using (var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(catalogConnection).Options))
{
    await db.Database.MigrateAsync(ct);
    await DbInitializer.SeedAsync(db, ct);
}
await RunSql(catalogConnection, new[] { "scripts/catalog-access.sql" }, "CatalogPassword", catalogPassword, ct);
Console.WriteLine("Catalog initialized");
// Only this short-lived process uses admin MongoDB credentials.
config["MongoDb:ConnectionString"] = mongoConnection;
config["MongoDb:DatabaseName"] = "GameStoreReviews";
config["MongoDb:Initialize"] = "true";
builder.Services.AddInfrastructure(config);
using var host = builder.Build();
await host.Services.GetRequiredService<IndexCreationService>().StartAsync(ct);
var mongo = host.Services.GetRequiredService<MongoDbContext>().Database;
var privileges = new BsonArray(new[] { "reviews", "discussions", "messages", "processedEvents", "gameNameSnapshots" }.Select(c => new BsonDocument
{
    { "resource", new BsonDocument { { "db", "GameStoreReviews" }, { "collection", c } } },
    { "actions", new BsonArray { "find", "insert", "update", "remove" } }
}));
var roles = await mongo.RunCommandAsync<BsonDocument>(new BsonDocument("rolesInfo", "gs_reviews_crud"), cancellationToken: ct);
await mongo.RunCommandAsync<BsonDocument>(new BsonDocument
{
    { roles["roles"].AsBsonArray.Count == 0 ? "createRole" : "updateRole", "gs_reviews_crud" },
    { "privileges", privileges }, { "roles", new BsonArray() }
}, cancellationToken: ct);
var users = await mongo.RunCommandAsync<BsonDocument>(new BsonDocument("usersInfo", "gs_reviews"), cancellationToken: ct);
if (users["users"].AsBsonArray.Count == 0)
    await mongo.RunCommandAsync<BsonDocument>(new BsonDocument { { "createUser", "gs_reviews" }, { "pwd", reviewsPassword }, { "roles", new BsonArray { "gs_reviews_crud" } } }, cancellationToken: ct);
Console.WriteLine("Reviews initialized");

async Task RunSql(string connectionString, IEnumerable<string> files, string variable, string password, CancellationToken token)
{
    // USE statements in existing scripts change database; keep one connection per sequence.
    var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
    await using var connection = new SqlConnection(master.ConnectionString);
    await connection.OpenAsync(token);
    foreach (var file in files)
    {
        var sql = (await File.ReadAllTextAsync(Path.Combine(root, file), token)).Replace("$(" + variable + ")", password);
        foreach (var batch in Regex.Split(sql, @"(?im)^\s*GO\s*(?:--[^\r\n]*)?$"))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            await using var command = new SqlCommand(batch, connection) { CommandTimeout = 90 };
            await command.ExecuteNonQueryAsync(token);
        }
    }
}
