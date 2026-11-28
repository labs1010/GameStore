using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Platform.ServiceDefaults;
using Orders.Api.HealthChecks;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Orders.Api;
using Orders.Bll;
using Orders.Dal;

using Platform.EventBus;
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
if (builder.Configuration.GetValue("Lab08:MessagingEnabled", !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("messaging"))))
{
    builder.AddRabbitMQClient("messaging", configureConnectionFactory: factory => { factory.AutomaticRecoveryEnabled = true; factory.TopologyRecoveryEnabled = false; });
    builder.Services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
    builder.Services.AddHostedService<TopologyService>();
    builder.Services.AddGameEventHandlers<Orders.Api.IntegrationEvents.GameProjectionHandler>();
    builder.Services.AddHostedService<Orders.Api.IntegrationEvents.GameEventsConsumer>();
}

// Dedicated plaintext HTTP/2 endpoint for local internal calls; REST remains HTTP/1.1.
if (builder.Configuration.GetValue<bool>("Lab06:GrpcEndpoints", builder.Environment.IsDevelopment()))
    builder.WebHost.ConfigureKestrel(o => {
        o.ListenLocalhost(5082, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
        o.ListenLocalhost(5182, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
    });
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
builder.AddOptionalRedis();
builder.AddLab06Cache(Orders.Bll.Caching.ServiceCache.Create);
builder.Services.AddGrpc(o => o.Interceptors.Add<LoggingInterceptor>());
builder.Services.AddGrpcHealthChecks(o => o.Services.MapService("", r => r.Tags.Contains("database")));
builder.Services.AddHealthChecks().AddCheck<RedisCacheHealthCheck>("redis-cache", HealthStatus.Degraded, tags: new[] { "cache", "redis", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddSingleton<Orders.Api.Metrics.OrderMetrics>();
builder.Services.AddHealthChecks().AddCheck<SqlReadiness>("orders-db", HealthStatus.Unhealthy, tags: new[] { "database", "sql", "ready", "startup" }, timeout: TimeSpan.FromSeconds(5));
builder.Services.AddScoped<IUnitOfWork>(services =>
{
    var connection = services.GetRequiredService<IConfiguration>().GetConnectionString("OrdersDb")
        ?? throw new InvalidOperationException("OrdersDb configuration is missing.");
    return new UnitOfWork(connection);
});
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddAutoMapper(cfg =>
{
    if (builder.Configuration["AutoMapper:LicenseKey"] is string key) cfg.LicenseKey = key;
}, typeof(OrdersProfile));
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
    new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.Configure<ApiBehaviorOptions>(opts => opts.InvalidModelStateResponseFactory = ctx =>
    new BadRequestObjectResult(new ValidationProblemDetails(ctx.ModelState) {
        Status = 400, Title = "Некоректні дані запиту.",
        Extensions = { ["traceId"] = ctx.HttpContext.TraceIdentifier }
    }) { ContentTypes = { "application/problem+json" } });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.MapGrpcService<Orders.Api.Grpc.OrdersGrpcService>(); app.MapControllers();
app.MapGrpcHealthChecksService(); app.MapDefaultEndpoints(); app.MapCacheDiagnostics(); app.Run();

public partial class Program { }
