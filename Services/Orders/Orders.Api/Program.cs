using Platform.Security;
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
builder.AddPlatformSecurity("orders-api");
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
        if (builder.Configuration.GetValue<bool>("Lab10:Container")) {
            o.ListenAnyIP(builder.Configuration.GetValue("Lab10:HttpPort", 8080), e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
            o.ListenAnyIP(builder.Configuration.GetValue("Lab10:GrpcPort", 8081), e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
        } else {
            o.ListenLocalhost(5082, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
            o.ListenLocalhost(5182, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
        }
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
builder.Services.AddSwaggerGen(o=>{
 var mode=Security.Mode(builder.Configuration);var scheme=new Microsoft.OpenApi.Models.OpenApiSecurityScheme{Type=Microsoft.OpenApi.Models.SecuritySchemeType.Http,Scheme="bearer",BearerFormat="JWT"};
 if(mode is "IdentityServer" or "Keycloak"){
  var authority=builder.Configuration["Authentication:Authority"]??(mode=="Keycloak"?"http://localhost:8080/realms/DevRealmDrivers":"https://localhost:5091");var prefix=authority+(mode=="Keycloak"?"/protocol/openid-connect":"/connect");
  scheme=new(){Type=Microsoft.OpenApi.Models.SecuritySchemeType.OAuth2,Flows=new(){AuthorizationCode=new(){AuthorizationUrl=new Uri(prefix+(mode=="Keycloak"?"/auth":"/authorize")),TokenUrl=new Uri(prefix+"/token"),Scopes=mode=="Keycloak"?new Dictionary<string,string>{{"openid","OpenID"},{"profile","Profile"}}:Security.Permissions.Select(Security.Scope).Distinct().Concat(new[]{"openid","profile"}).ToDictionary(x=>x,x=>x)}}};
 }
 o.AddSecurityDefinition("oauth",scheme);o.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement{{new Microsoft.OpenApi.Models.OpenApiSecurityScheme{Reference=new(){Type=Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,Id="oauth"}},Array.Empty<string>()}});
});
var app = builder.Build();
app.UsePlatformSecurity();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(o=>{o.OAuthClientId("swagger");o.OAuthUsePkce();});
app.MapGrpcService<Orders.Api.Grpc.OrdersGrpcService>(); app.MapControllers();
app.MapGrpcHealthChecksService(); app.MapDefaultEndpoints(); if (Security.Legacy(app.Configuration)) app.MapCacheDiagnostics(); app.Run();

public partial class Program { }
