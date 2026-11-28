using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

internal static class Lab10KubernetesProfile
{
    public static void Configure(IDistributedApplicationBuilder b)
    {
        var sql = b.AddSqlServer("sql", password:b.AddParameter("sql-admin",secret:true)).WithImageTag("2022-CU18-ubuntu-22.04").WithDataVolume();
        var mongo = b.AddMongoDB("mongo", password:b.AddParameter("mongo-admin",secret:true)).WithImageTag("8.0.12").WithDataVolume();
        var redis = b.AddRedis("redis").WithDataVolume();
        var rabbit = b.AddRabbitMQ("messaging").WithDataVolume();
        var op=b.AddParameter("orders-password",secret:true); var cp=b.AddParameter("catalog-password",secret:true);
        var rp=b.AddParameter("reviews-password",secret:true); var ap=b.AddParameter("auth-password",secret:true);
        var jwt=b.AddParameter("jwt-signing",secret:true); var admin=b.AddParameter("lab09-admin",secret:true);var mail=b.AddParameter("lab09-mail",secret:true);
        var sqlEp=sql.GetEndpoint("tcp"); var mongoEp=mongo.GetEndpoint("tcp");
        var ordersAdmin=sql.AddDatabase("OrdersAdmin","GameStoreOrders"); var catalogAdmin=sql.AddDatabase("CatalogAdmin","GameStoreCatalog"); var reviewsAdmin=mongo.AddDatabase("ReviewsAdmin","GameStoreReviews");
        var ordersDb=b.AddConnectionString("OrdersDb",ReferenceExpression.Create($"Server={sqlEp.Property(EndpointProperty.Host)},{sqlEp.Property(EndpointProperty.Port)};Database=GameStoreOrders;User ID=gs_orders;Password={op};Encrypt=True;TrustServerCertificate=True;Connect Timeout=5"));
        var catalogDb=b.AddConnectionString("CatalogDb",ReferenceExpression.Create($"Server={sqlEp.Property(EndpointProperty.Host)},{sqlEp.Property(EndpointProperty.Port)};Database=GameStoreCatalog;User ID=gs_catalog;Password={cp};Encrypt=True;TrustServerCertificate=True;Connect Timeout=5"));
        var reviewsDb=b.AddConnectionString("ReviewsDb",ReferenceExpression.Create($"mongodb://gs_reviews:{rp}@{mongoEp.Property(EndpointProperty.Host)}:{mongoEp.Property(EndpointProperty.Port)}/GameStoreReviews?authSource=GameStoreReviews&serverSelectionTimeoutMS=5000"));
        var authDb=b.AddConnectionString("IdentityDb",ReferenceExpression.Create($"Server={sqlEp.Property(EndpointProperty.Host)},{sqlEp.Property(EndpointProperty.Port)};Database=GameStoreIdentity;User ID=gs_auth;Password={ap};Encrypt=True;TrustServerCertificate=True;Connect Timeout=5"));
        var init=b.AddProject<Projects.Platform_DatabaseInit>("database-init",launchProfileName:null).WithReference(ordersAdmin).WithReference(catalogAdmin).WithReference(reviewsAdmin)
            .WithEnvironment("OrdersPassword",op).WithEnvironment("CatalogPassword",cp).WithEnvironment("ReviewsPassword",rp).WithEnvironment("AuthPassword",ap)
            .WithEnvironment("Lab10__KeepInitializerAlive","true").WaitFor(sql).WaitFor(mongo);
        var orders=b.AddProject<Projects.Orders_Api>("orders-api",launchProfileName:null).WithReference(ordersDb);
        var catalog=b.AddProject<Projects.Catalog_Api>("catalog-api",launchProfileName:null).WithReference(catalogDb).WithEnvironment("Catalog__ApplyMigrations","false");
        var reviews=b.AddProject<Projects.Reviews_WebApi>("reviews-api",launchProfileName:null).WithReference(reviewsDb).WithEnvironment("MongoDb__Initialize","false").WithEnvironment("MongoDb__DatabaseName","GameStoreReviews");
        foreach(var service in new[]{orders,catalog,reviews}) service.WithHttpEndpoint(targetPort:8081,name:"grpc").WithEnvironment("Lab06__GrpcEndpoints","true").WithReference(redis).WithReference(rabbit).WithEnvironment("Lab08__MessagingEnabled","true").WithEnvironment("Lab06__CacheEnabled","true");
        var auth=b.AddProject<Projects.Auth_Api>("auth-api",launchProfileName:null).WithReference(authDb).WithEnvironment("Lab09__AdminPassword",admin).WithEnvironment("Lab09__MockEmail","true").WithEnvironment("Lab09__MailKey",mail);
        var payments=b.AddProject<Projects.Payments_Api>("payments-api",launchProfileName:null);
        var aggregator=b.AddProject<Projects.Platform_Aggregator>("aggregator",launchProfileName:null).WithReference(redis).WithReference(orders).WithReference(catalog).WithReference(reviews).WithEnvironment("Lab06__CacheEnabled","true");
        var gateway=b.AddProject<Projects.Platform_ApiGateway>("gateway",launchProfileName:null).WithReference(orders).WithReference(catalog).WithReference(reviews).WithReference(aggregator).WithReference(auth).WithReference(payments);
        foreach(var service in new[]{orders,catalog,reviews,auth,payments,aggregator,gateway}) service.WithHttpEndpoint(targetPort:8080,name:"http").WithEnvironment("ASPNETCORE_HTTP_PORTS","8080").WithEnvironment("Lab10__Container","true").WithEnvironment("Authentication__Mode","Identity").WithEnvironment("Jwt__SecretKey",jwt).WithEnvironment("ASPNETCORE_ENVIRONMENT",service==auth?"Development":"Production").WithHttpHealthCheck("/health/ready",endpointName:"http");
    }
}
