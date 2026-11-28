using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Platform.ServiceDefaults;
using Catalog.Api.HealthChecks;
using Catalog.Api;
using Catalog.Bll;
using Catalog.Dal;
using Catalog.Dal.Repositories;
using Catalog.Dal.Seeding;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
var initializeOnly = args.Contains("--initialize-only");
using Platform.EventBus;
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.AddServiceDefaults();
if (!initializeOnly && builder.Configuration.GetValue("Lab08:MessagingEnabled", !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("messaging"))))
{
    builder.AddRabbitMQClient("messaging", configureConnectionFactory: factory => { factory.AutomaticRecoveryEnabled = true; factory.TopologyRecoveryEnabled = false; });
    Catalog.Api.IntegrationEvents.PublishingRegistration.AddCatalogPublishing(builder.Services);
    builder.Services.AddHostedService<TopologyService>();
}

// Dedicated plaintext HTTP/2 endpoint for local internal calls; REST remains HTTP/1.1.
if (builder.Configuration.GetValue<bool>("Lab06:GrpcEndpoints", builder.Environment.IsDevelopment()))
    builder.WebHost.ConfigureKestrel(o => {
        o.ListenLocalhost(5083, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
        o.ListenLocalhost(5183, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
    });
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
builder.AddOptionalRedis();
builder.AddLab06Cache(Catalog.Bll.Caching.ServiceCache.Create);
builder.Services.AddGrpc(o => o.Interceptors.Add<LoggingInterceptor>());
builder.Services.AddGrpcHealthChecks(o => o.Services.MapService("", r => r.Tags.Contains("database")));
builder.Services.AddHealthChecks().AddCheck<RedisCacheHealthCheck>("redis-cache", HealthStatus.Degraded, tags: new[] { "cache", "redis", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddSingleton<Catalog.Api.Metrics.CatalogMetrics>();
builder.Services.AddHealthChecks().AddCheck<SqlReadiness>("catalog-db", HealthStatus.Unhealthy, tags: new[] { "database", "sql", "ready", "startup" }, timeout: TimeSpan.FromSeconds(5));
builder.Services.AddDbContext<AppDbContext>((sp, o) => o.UseSqlServer(sp.GetRequiredService<IConfiguration>().GetConnectionString("CatalogDb") ?? throw new InvalidOperationException("CatalogDb configuration is missing.")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IGameService, GameService>(); builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddAutoMapper(cfg => { if (builder.Configuration["AutoMapper:LicenseKey"] is string key) cfg.LicenseKey = key; }, typeof(CatalogProfile));
builder.Services.AddValidatorsFromAssemblyContaining<CreateGameDtoValidator>();
builder.Services.AddControllers(); builder.Services.AddProblemDetails(); builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
var app = builder.Build();
if (initializeOnly || app.Configuration.GetValue<bool>("Catalog:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (!app.Environment.IsProduction() && app.Configuration.GetValue<bool>("Catalog:SeedDemo")) await DbInitializer.SeedAsync(db);
}
if (initializeOnly) return;
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler(); app.UseSwagger(); app.UseSwaggerUI(); app.MapGrpcService<Catalog.Api.Grpc.CatalogGrpcService>(); app.MapControllers(); app.MapGrpcHealthChecksService(); app.MapDefaultEndpoints(); app.MapCacheDiagnostics(); app.Run();
public partial class Program { }
