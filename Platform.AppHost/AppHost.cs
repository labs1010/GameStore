using Microsoft.Extensions.Configuration;
using Aspire.Hosting.ApplicationModel;
var builder = DistributedApplication.CreateBuilder(args);
var orders = builder.AddProject<Projects.Orders_Api>("orders-api").WithEndpoint("http", e => { e.Port = 5082; e.TargetPort = 5082; e.IsProxied = false; }).WithHttpEndpoint(port: 5182, targetPort: 5182, name: "grpc", isProxied: false).WithHttpHealthCheck("/health/ready", endpointName: "http");
var catalog = builder.AddProject<Projects.Catalog_Api>("catalog-api").WithEndpoint("http", e => { e.Port = 5083; e.TargetPort = 5083; e.IsProxied = false; }).WithHttpEndpoint(port: 5183, targetPort: 5183, name: "grpc", isProxied: false).WithHttpHealthCheck("/health/ready", endpointName: "http").WithEnvironment("Catalog__ApplyMigrations", "false");
var reviews = builder.AddProject<Projects.Reviews_WebApi>("reviews-api").WithEndpoint("http", e => { e.Port = 5084; e.TargetPort = 5084; e.IsProxied = false; }).WithHttpEndpoint(port: 5184, targetPort: 5184, name: "grpc", isProxied: false).WithHttpHealthCheck("/health/ready", endpointName: "http").WithEnvironment("MongoDb__Initialize", "false").WithEnvironment("MongoDb__DatabaseName", "GameStoreReviews");
var messagingEnabled = builder.Configuration.GetValue("Lab08:MessagingEnabled", true);
foreach (var service in new[] { orders, catalog, reviews }) service.WithEnvironment("Lab08__MessagingEnabled", messagingEnabled ? "true" : "false");
if (messagingEnabled)
{
    var rabbit = builder.AddRabbitMQ("messaging").WithDataVolume().WithManagementPlugin();
    catalog.WithReference(rabbit).WaitFor(rabbit);
    orders.WithReference(rabbit).WaitFor(rabbit);
    reviews.WithReference(rabbit).WaitFor(rabbit);
}
var redis = builder.AddRedis("redis").WithDataVolume("gamestore-lab06-redis");
orders.WithReference(redis);
catalog.WithReference(redis);
reviews.WithReference(redis);
if (builder.Configuration.GetValue<bool>("Lab07:WaitForRedis")) { orders.WaitFor(redis); catalog.WaitFor(redis); reviews.WaitFor(redis); }
var external = new[] { builder.Configuration["ConnectionStrings:OrdersDb"], builder.Configuration["ConnectionStrings:CatalogDb"], builder.Configuration["ConnectionStrings:ReviewsDb"] ?? builder.Configuration["ConnectionStrings:ReviewsMongo"] ?? builder.Configuration["MongoDb:ConnectionString"] };
if (external.Any(s => !string.IsNullOrWhiteSpace(s)))
{
    if (external.Any(string.IsNullOrWhiteSpace)) throw new InvalidOperationException("External mode requires all three prepared database connection strings.");
    builder.Configuration["ConnectionStrings:ReviewsDb"] = external[2];
    orders.WithReference(builder.AddConnectionString("OrdersDb"));
    catalog.WithReference(builder.AddConnectionString("CatalogDb"));
    reviews.WithReference(builder.AddConnectionString("ReviewsDb"));
}
else
{
    var admin = builder.AddParameter("sql-admin", secret: true);
    var ordersPassword = builder.AddParameter("orders-password", secret: true);
    var catalogPassword = builder.AddParameter("catalog-password", secret: true);
    var mongoAdmin = builder.AddParameter("mongo-admin", secret: true);
    var reviewsPassword = builder.AddParameter("reviews-password", secret: true);
    var sql = builder.AddSqlServer("sql", password: admin).WithImageTag("2022-CU18-ubuntu-22.04").WithDataVolume("gamestore-lab05-sql");
    var mongo = builder.AddMongoDB("mongo", password: mongoAdmin).WithImageTag("8.0.12").WithDataVolume("gamestore-lab05-mongo");
    var ordersDb = sql.AddDatabase("OrdersAdmin", "GameStoreOrders");
    var catalogDb = sql.AddDatabase("CatalogAdmin", "GameStoreCatalog");
    var reviewsDb = mongo.AddDatabase("ReviewsAdmin", "GameStoreReviews");
    var init = builder.AddProject<Projects.Platform_DatabaseInit>("database-init")
        .WithReference(ordersDb).WithReference(catalogDb).WithReference(reviewsDb)
        .WithEnvironment("ProjectRoot", Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..")))
        .WithEnvironment("OrdersPassword", ordersPassword).WithEnvironment("CatalogPassword", catalogPassword).WithEnvironment("ReviewsPassword", reviewsPassword)
        .WaitFor(sql).WaitFor(mongo).WaitFor(ordersDb).WaitFor(catalogDb).WaitFor(reviewsDb);
    var sqlEndpoint = sql.GetEndpoint("tcp"); var mongoEndpoint = mongo.GetEndpoint("tcp");
    var ordersLimited = builder.AddConnectionString("OrdersDb", ReferenceExpression.Create($"Server={sqlEndpoint.Property(EndpointProperty.Host)},{sqlEndpoint.Property(EndpointProperty.Port)};Database=GameStoreOrders;User ID=gs_orders;Password={ordersPassword};Encrypt=True;TrustServerCertificate=True;Connect Timeout=15"));
    var catalogLimited = builder.AddConnectionString("CatalogDb", ReferenceExpression.Create($"Server={sqlEndpoint.Property(EndpointProperty.Host)},{sqlEndpoint.Property(EndpointProperty.Port)};Database=GameStoreCatalog;User ID=gs_catalog;Password={catalogPassword};Encrypt=True;TrustServerCertificate=True;Connect Timeout=15"));
    var reviewsLimited = builder.AddConnectionString("ReviewsDb", ReferenceExpression.Create($"mongodb://gs_reviews:{reviewsPassword}@{mongoEndpoint.Property(EndpointProperty.Host)}:{mongoEndpoint.Property(EndpointProperty.Port)}/GameStoreReviews?authSource=GameStoreReviews&serverSelectionTimeoutMS=5000"));
    orders.WithReference(ordersLimited).WaitFor(ordersDb).WaitForCompletion(init);
    catalog.WithReference(catalogLimited).WaitFor(catalogDb).WaitForCompletion(init);
    reviews.WithReference(reviewsLimited).WaitFor(reviewsDb).WaitForCompletion(init);
}
var aggregator = builder.AddProject<Projects.Platform_Aggregator>("aggregator").WithHttpHealthCheck("/health/ready")
    .WithReference(redis).WithReference(orders).WithReference(catalog).WithReference(reviews).WaitFor(orders);
builder.AddProject<Projects.Platform_ApiGateway>("gateway").WithEndpoint("http", e => e.Port = 5000).WithExternalHttpEndpoints()
    .WithReference(orders).WithReference(catalog).WithReference(reviews).WithReference(aggregator).WaitFor(aggregator).WithHttpHealthCheck("/health/ready");
foreach (var service in new[] { orders, catalog, reviews }) service.WithEnvironment("Lab06__GrpcEndpoints", "true");
var cacheEnabled = builder.Configuration["Lab06:CacheEnabled"] ?? "true";
orders.WithEnvironment("Lab06__CacheEnabled", cacheEnabled);
catalog.WithEnvironment("Lab06__CacheEnabled", cacheEnabled);
reviews.WithEnvironment("Lab06__CacheEnabled", cacheEnabled);
reviews.WithEnvironment("Lab07__EnableFaults", builder.Configuration["Lab07:EnableFaults"] ?? "false");
aggregator.WithEnvironment("Lab06__CacheEnabled", cacheEnabled);
aggregator.WithEnvironment("Lab06__Transport", builder.Configuration["Lab06:Transport"] ?? "grpc");
if (builder.Configuration.GetValue<bool>("Lab07:WaitForRedis")) aggregator.WaitFor(redis);
builder.Build().Run();
