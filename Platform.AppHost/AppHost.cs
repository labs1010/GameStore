using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);
var api = builder.AddProject<Projects.Orders_Api>("orders-api");
if (!string.IsNullOrWhiteSpace(builder.Configuration["ConnectionStrings:OrdersDb"]))
{
    api.WithReference(builder.AddConnectionString("OrdersDb"));
}
else
{
    const string tag = "2022-CU18-ubuntu-22.04";
    var admin = builder.AddParameter("sql-admin", secret: true);
    var password = builder.AddParameter("orders-password", secret: true);
    var sql = builder.AddSqlServer("sql", password: admin).WithImageTag(tag)
        .WithDataVolume("gamestore-lab02-sql");
    var database = sql.AddDatabase("OrdersDb", "GameStoreOrders");
    var root = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, ".."));
    var endpoint = sql.GetEndpoint("tcp");
    var setup = builder.AddContainer("orders-init", "mcr.microsoft.com/mssql/server", tag)
        .WithBindMount(Path.Combine(root, "db"), "/project/db", isReadOnly: true)
        .WithBindMount(Path.Combine(root, "scripts"), "/project/scripts", isReadOnly: true)
        .WithEntrypoint("/bin/bash").WithArgs("/project/scripts/init-orders.sh")
        .WithEnvironment("SQL_TARGET", ReferenceExpression.Create($"{endpoint.Property(EndpointProperty.Host)},{endpoint.Property(EndpointProperty.Port)}"))
        .WithEnvironment("SQLCMDPASSWORD", admin)
        .WithEnvironment("OrdersPassword", password)
        .WaitFor(database);
    var limited = ReferenceExpression.Create($"Server={endpoint.Property(EndpointProperty.Host)},{endpoint.Property(EndpointProperty.Port)};Database=GameStoreOrders;User ID=gs_orders;Password={password};Encrypt=True;TrustServerCertificate=True;Connect Timeout=15");
    api.WithEnvironment("ConnectionStrings__OrdersDb", limited).WaitForCompletion(setup);
}
builder.Build().Run();
