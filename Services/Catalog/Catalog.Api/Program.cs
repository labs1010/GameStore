using Serilog;
using Platform.Security;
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
using Platform.EventBus;
var initializeOnly = args.Contains("--initialize-only");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.AddServiceDefaults();
if(!initializeOnly) builder.AddPlatformSecurity("products-api");
if (!initializeOnly && builder.Configuration.GetValue("Lab08:MessagingEnabled", !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("messaging"))))
{
    builder.AddRabbitMQClient("messaging", configureConnectionFactory: factory => { factory.AutomaticRecoveryEnabled = true; factory.TopologyRecoveryEnabled = false; });
    Catalog.Api.IntegrationEvents.PublishingRegistration.AddCatalogPublishing(builder.Services);
    builder.Services.AddHostedService<TopologyService>();
}

// Dedicated plaintext HTTP/2 endpoint for local internal calls; REST remains HTTP/1.1.
if (builder.Configuration.GetValue<bool>("Lab06:GrpcEndpoints", builder.Environment.IsDevelopment()))
    builder.WebHost.ConfigureKestrel(o => {
        if (builder.Configuration.GetValue<bool>("Lab10:Container")) {
            o.ListenAnyIP(builder.Configuration.GetValue("Lab10:HttpPort", 8080), e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
            o.ListenAnyIP(builder.Configuration.GetValue("Lab10:GrpcPort", 8081), e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
        } else {
            o.ListenLocalhost(5083, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
            o.ListenLocalhost(5183, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
        }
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
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen(o=>{
 var mode=Security.Mode(builder.Configuration);var scheme=new Microsoft.OpenApi.Models.OpenApiSecurityScheme{Type=Microsoft.OpenApi.Models.SecuritySchemeType.Http,Scheme="bearer",BearerFormat="JWT"};
 if(mode is "IdentityServer" or "Keycloak"){
  var authority=builder.Configuration["Authentication:Authority"]??(mode=="Keycloak"?"http://localhost:8080/realms/DevRealmDrivers":"https://localhost:5091");var prefix=authority+(mode=="Keycloak"?"/protocol/openid-connect":"/connect");
  scheme=new(){Type=Microsoft.OpenApi.Models.SecuritySchemeType.OAuth2,Flows=new(){AuthorizationCode=new(){AuthorizationUrl=new Uri(prefix+(mode=="Keycloak"?"/auth":"/authorize")),TokenUrl=new Uri(prefix+"/token"),Scopes=mode=="Keycloak"?new Dictionary<string,string>{{"openid","OpenID"},{"profile","Profile"}}:Security.Permissions.Select(Security.Scope).Distinct().Concat(new[]{"openid","profile"}).ToDictionary(x=>x,x=>x)}}};
 }
 o.AddSecurityDefinition("oauth",scheme);o.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement{{new Microsoft.OpenApi.Models.OpenApiSecurityScheme{Reference=new(){Type=Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,Id="oauth"}},Array.Empty<string>()}});
});
var app = builder.Build();
if(!initializeOnly) app.UsePlatformSecurity();
if (initializeOnly || app.Configuration.GetValue<bool>("Catalog:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (!app.Environment.IsProduction() && app.Configuration.GetValue<bool>("Catalog:SeedDemo")) await DbInitializer.SeedAsync(db);
}
if (initializeOnly) return;
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler(); app.UseSwagger(); app.UseSwaggerUI(o=>{o.OAuthClientId("swagger");o.OAuthUsePkce();}); app.MapGrpcService<Catalog.Api.Grpc.CatalogGrpcService>(); app.MapControllers(); app.MapGrpcHealthChecksService(); app.MapDefaultEndpoints(); if (Security.Legacy(app.Configuration)) app.MapCacheDiagnostics(); app.Run();
public partial class Program { }
