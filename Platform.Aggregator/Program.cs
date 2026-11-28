using System.Text.Json.Serialization;
using Platform.Aggregator.Clients;
using Platform.Aggregator.Services;
using Platform.ServiceDefaults;
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("redis")))
    builder.AddRedisDistributedCache("redis", settings => settings.DisableHealthChecks = true);
builder.AddLab06Cache();
builder.Services.AddGrpcClient<GameStore.Grpc.Orders.OrdersService.OrdersServiceClient>(o=>o.Address=new Uri("http://_grpc.orders-api"));
builder.Services.AddGrpcClient<GameStore.Grpc.Catalog.CatalogService.CatalogServiceClient>(o=>o.Address=new Uri("http://_grpc.catalog-api"));
builder.Services.AddGrpcClient<GameStore.Grpc.Reviews.ReviewsService.ReviewsServiceClient>(o=>o.Address=new Uri("http://_grpc.reviews-api"));
builder.Services.AddScoped<GrpcOrdersClient>();builder.Services.AddScoped<GrpcCatalogClient>();builder.Services.AddScoped<GrpcReviewsClient>();
builder.Services.AddHttpClient<OrdersClient>(c => c.BaseAddress = new("https+http://orders-api"));
builder.Services.AddHttpClient<CatalogClient>(c => c.BaseAddress = new("https+http://catalog-api"));
builder.Services.AddHttpClient<ReviewsClient>(c => c.BaseAddress = new("https+http://reviews-api"));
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
builder.Services.AddScoped<OrderAggregator>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>(); app.UseExceptionHandler();
app.MapControllers(); app.MapDefaultEndpoints(); app.MapCacheDiagnostics(); app.Run();
