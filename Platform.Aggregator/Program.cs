using Platform.Security;
using System.Text.Json.Serialization;
using Platform.Aggregator.Clients;
using Platform.Aggregator.Resilience;
using Platform.Aggregator.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Grpc.Health.V1;
using Platform.Aggregator.Services;
using Platform.ServiceDefaults;
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AddPlatformSecurity("aggregator-api");
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
builder.AddOptionalRedis();
builder.Services.AddHealthChecks().AddCheck<RedisReadiness>("redis-cache", HealthStatus.Degraded, tags: new[] { "cache", "redis", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddSingleton<GrpcResilience>();
builder.Services.AddSingleton<ServiceTokenProvider>();
builder.Services.AddHttpClient("oauth-token").RemoveAllResilienceHandlers();
builder.AddLab06Cache();
builder.Services.AddGrpcClient<GameStore.Grpc.Orders.OrdersService.OrdersServiceClient>(o=>o.Address=new Uri(builder.Configuration["Lab10:Grpc:orders"] ?? "http://_grpc.orders-api"))
    .ConfigureChannel(o=>o.ServiceConfig=ClientPolicy.Orders.GrpcConfig("gamestore.orders.v1.OrdersService", "GetOrder"))
    .RemoveAllResilienceHandlers().AddStandardResilienceHandler(o => { o.Retry.DisableForUnsafeHttpMethods(); o.AttemptTimeout.Timeout=TimeSpan.FromSeconds(65); o.TotalRequestTimeout.Timeout=TimeSpan.FromSeconds(70); o.CircuitBreaker.SamplingDuration=TimeSpan.FromSeconds(150); });
builder.Services.AddGrpcClient<GameStore.Grpc.Catalog.CatalogService.CatalogServiceClient>(o=>o.Address=new Uri(builder.Configuration["Lab10:Grpc:catalog"] ?? "http://_grpc.catalog-api"))
    .ConfigureChannel(o=>o.ServiceConfig=ClientPolicy.Catalog.GrpcConfig("gamestore.catalog.v1.CatalogService", "GetGame", "GetGamesByIds"))
    .RemoveAllResilienceHandlers().AddStandardResilienceHandler(o => { o.Retry.DisableForUnsafeHttpMethods(); o.AttemptTimeout.Timeout=TimeSpan.FromSeconds(65); o.TotalRequestTimeout.Timeout=TimeSpan.FromSeconds(70); o.CircuitBreaker.SamplingDuration=TimeSpan.FromSeconds(150); });
builder.Services.AddGrpcClient<GameStore.Grpc.Reviews.ReviewsService.ReviewsServiceClient>(o=>o.Address=new Uri(builder.Configuration["Lab10:Grpc:reviews"] ?? "http://_grpc.reviews-api"))
    .ConfigureChannel(o=>o.ServiceConfig=ClientPolicy.Reviews.GrpcConfig("gamestore.reviews.v1.ReviewsService", "GetForGames"))
    .RemoveAllResilienceHandlers().AddStandardResilienceHandler(o => { o.Retry.DisableForUnsafeHttpMethods(); o.AttemptTimeout.Timeout=TimeSpan.FromSeconds(65); o.TotalRequestTimeout.Timeout=TimeSpan.FromSeconds(70); o.CircuitBreaker.SamplingDuration=TimeSpan.FromSeconds(150); });
builder.Services.AddScoped<GrpcOrdersClient>();builder.Services.AddScoped<GrpcCatalogClient>();builder.Services.AddScoped<GrpcReviewsClient>();
builder.Services.AddHttpClient<OrdersClient>(c => c.BaseAddress = new("https+http://orders-api"))
    .RemoveAllResilienceHandlers().AddStandardResilienceHandler(ClientPolicy.Orders.ConfigureHttp).AddHttpMessageHandler(sp=>new ServiceBearerHandler(sp.GetRequiredService<ServiceTokenProvider>(),"orders-api"));
builder.Services.AddHttpClient<CatalogClient>(c => c.BaseAddress = new("https+http://catalog-api"))
    .RemoveAllResilienceHandlers().AddStandardResilienceHandler(ClientPolicy.Catalog.ConfigureHttp).AddHttpMessageHandler(sp=>new ServiceBearerHandler(sp.GetRequiredService<ServiceTokenProvider>(),"products-api"));
builder.Services.AddHttpClient<ReviewsClient>(c => c.BaseAddress = new("https+http://reviews-api"))
    .RemoveAllResilienceHandlers().AddStandardResilienceHandler(ClientPolicy.Reviews.ConfigureHttp).AddHttpMessageHandler(sp=>new ServiceBearerHandler(sp.GetRequiredService<ServiceTokenProvider>(),"reviews-api"));
if (builder.Environment.IsDevelopment())
    foreach (var name in new[] { "orders", "catalog", "reviews" })
        builder.Services.AddHttpClient(name+"-baseline", c=> { c.BaseAddress=new Uri($"https+http://{name}-api"); c.Timeout=TimeSpan.FromSeconds(5); }).RemoveAllResilienceHandlers();
if(builder.Environment.IsDevelopment() && string.Equals(builder.Configuration["Lab06:Transport"],"http",StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IOrdersClient>(sp=>sp.GetRequiredService<OrdersClient>());
    builder.Services.AddScoped<ICatalogClient>(sp=>sp.GetRequiredService<CatalogClient>());
    builder.Services.AddScoped<IReviewsClient>(sp=>sp.GetRequiredService<ReviewsClient>());
}
else
{
    builder.Services.AddScoped<IOrdersClient>(sp=>sp.GetRequiredService<GrpcOrdersClient>());
    builder.Services.AddScoped<ICatalogClient>(sp=>sp.GetRequiredService<GrpcCatalogClient>());
    builder.Services.AddScoped<IReviewsClient>(sp=>sp.GetRequiredService<GrpcReviewsClient>());
}
builder.Services.AddGrpcClient<Health.HealthClient>("orders-health",o=>o.Address=new Uri(builder.Configuration["Lab10:Grpc:orders"] ?? "http://_grpc.orders-api")).RemoveAllResilienceHandlers();
builder.Services.AddHealthChecks().AddCheck<OrdersHealthCheck>("orders-api", HealthStatus.Unhealthy, tags: new[] { "grpc", "downstream", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddGrpcClient<Health.HealthClient>("catalog-health",o=>o.Address=new Uri(builder.Configuration["Lab10:Grpc:catalog"] ?? "http://_grpc.catalog-api")).RemoveAllResilienceHandlers();
builder.Services.AddHealthChecks().AddCheck<CatalogHealthCheck>("catalog-api", HealthStatus.Degraded, tags: new[] { "grpc", "downstream", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddGrpcClient<Health.HealthClient>("reviews-health",o=>o.Address=new Uri(builder.Configuration["Lab10:Grpc:reviews"] ?? "http://_grpc.reviews-api")).RemoveAllResilienceHandlers();
builder.Services.AddHealthChecks().AddCheck<ReviewsHealthCheck>("reviews-api", HealthStatus.Degraded, tags: new[] { "grpc", "downstream", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddScoped<OrderAggregator>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
var app = builder.Build();
app.UsePlatformSecurity();
app.UseMiddleware<CorrelationIdMiddleware>(); app.UseExceptionHandler();
app.MapControllers(); app.MapDefaultEndpoints(); if (Security.Legacy(app.Configuration)) app.MapCacheDiagnostics(); app.Run();
