using Platform.Security;
using Platform.ServiceDefaults;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Reviews.WebApi.HealthChecks;
using Reviews.Application;
using Reviews.Infrastructure;
using Reviews.WebApi;
using Platform.EventBus;
var initializeOnly = args.Contains("--initialize-only");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.AddServiceDefaults();
if(!initializeOnly) builder.AddPlatformSecurity("reviews-api");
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
        if (builder.Configuration.GetValue<bool>("Lab10:Container")) {
            o.ListenAnyIP(builder.Configuration.GetValue("Lab10:HttpPort", 8080), e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
            o.ListenAnyIP(builder.Configuration.GetValue("Lab10:GrpcPort", 8081), e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
        } else {
            o.ListenLocalhost(5084, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
            o.ListenLocalhost(5184, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
        }
    });
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
builder.AddOptionalRedis();
builder.AddLab06Cache();
builder.Services.AddSingleton<Reviews.Application.Caching.IReviewCache, Reviews.WebApi.Caching.ReviewCache>();
builder.Services.AddGrpc(o => o.Interceptors.Add<LoggingInterceptor>());
builder.Services.AddGrpcHealthChecks(o => o.Services.MapService("", r => r.Tags.Contains("database")));
builder.Services.AddHealthChecks().AddCheck<RedisCacheHealthCheck>("redis-cache", HealthStatus.Degraded, tags: new[] { "cache", "redis", "ready" }, timeout: TimeSpan.FromSeconds(3));
builder.Services.AddSingleton<Reviews.WebApi.Metrics.ReviewMetrics>();
builder.Services.AddApplication(builder.Configuration).AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<MongoReadiness>("reviews-db", HealthStatus.Unhealthy, tags: new[] { "database", "mongodb", "ready", "startup" }, timeout: TimeSpan.FromSeconds(5));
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
if (initializeOnly)
{
    if (!app.Configuration.GetValue<bool>("MongoDb:Initialize")) throw new InvalidOperationException("MongoDb:Initialize must be true for initialization.");
    await app.Services.GetRequiredService<IndexCreationService>().StartAsync(CancellationToken.None);
    await app.DisposeAsync();
    return;
}
app.UseMiddleware<CorrelationIdMiddleware>(); app.UseExceptionHandler(); if(Security.Legacy(app.Configuration)) Lab07Faults.Map(app);
app.UseSwagger(); app.UseSwaggerUI(o=>{o.OAuthClientId("swagger");o.OAuthUsePkce();}); app.MapGrpcService<Reviews.WebApi.Grpc.ReviewsGrpcService>(); app.MapControllers();
app.MapGrpcHealthChecksService(); app.MapDefaultEndpoints(); if (Security.Legacy(app.Configuration)) app.MapCacheDiagnostics(); app.Run();
public partial class Program { }
