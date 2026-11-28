using Platform.ServiceDefaults;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Reviews.WebApi.HealthChecks;
using Reviews.Application;
using Reviews.Infrastructure;
using Reviews.WebApi;
var initializeOnly = args.Contains("--initialize-only");
using Platform.EventBus;
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.AddServiceDefaults();
if (!initializeOnly && builder.Configuration.GetValue("Lab08:MessagingEnabled", !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("messaging"))))
{
    builder.AddRabbitMQClient("messaging", configureConnectionFactory: factory => { factory.AutomaticRecoveryEnabled = true; factory.TopologyRecoveryEnabled = false; });
    builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
    builder.Services.AddHostedService<TopologyService>();
    builder.Services.AddGameEventHandlers<Reviews.WebApi.IntegrationEvents.GameProjectionHandler>();
    builder.Services.AddHostedService<Reviews.WebApi.IntegrationEvents.GameEventsConsumer>();
}

// Dedicated plaintext HTTP/2 endpoint for local internal calls; REST remains HTTP/1.1.
if (builder.Configuration.GetValue<bool>("Lab06:GrpcEndpoints", builder.Environment.IsDevelopment()))
    builder.WebHost.ConfigureKestrel(o => {
        o.ListenLocalhost(5084, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
        o.ListenLocalhost(5184, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
    });
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
builder.AddOptionalRedis();
builder.AddLab06Cache(Reviews.Application.Caching.ServiceCache.Create);
builder.Services.AddGrpc(o => o.Interceptors.Add<LoggingInterceptor>());
builder.Services.AddGrpcHealthChecks(o => o.Services.MapService("", r => r.Tags.Contains("database")));
builder.Services.AddHealthChecks().AddCheck<RedisCacheHealthCheck>("redis-cache", HealthStatus.Degraded, tags: new[] { "cache", "redis", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddSingleton<Reviews.WebApi.Metrics.ReviewMetrics>();
builder.Services.AddApplication(builder.Configuration).AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<MongoReadiness>("reviews-db", HealthStatus.Unhealthy, tags: new[] { "database", "mongodb", "ready", "startup" }, timeout: TimeSpan.FromSeconds(5));
builder.Services.AddControllers(); builder.Services.AddProblemDetails(); builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
var app = builder.Build();
if (initializeOnly)
{
    if (!app.Configuration.GetValue<bool>("MongoDb:Initialize")) throw new InvalidOperationException("MongoDb:Initialize must be true for initialization.");
    await app.Services.GetRequiredService<IndexCreationService>().StartAsync(CancellationToken.None);
    await app.DisposeAsync();
    return;
}
app.UseMiddleware<CorrelationIdMiddleware>(); app.UseExceptionHandler(); Lab07Faults.Map(app);
app.UseSwagger(); app.UseSwaggerUI(); app.MapGrpcService<Reviews.WebApi.Grpc.ReviewsGrpcService>(); app.MapControllers();
app.MapGrpcHealthChecksService(); app.MapDefaultEndpoints(); app.MapCacheDiagnostics(); app.Run();
public partial class Program { }
