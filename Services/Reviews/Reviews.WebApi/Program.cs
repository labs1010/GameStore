using Platform.ServiceDefaults;
using Reviews.Application;
using Reviews.Infrastructure;
using Reviews.WebApi;
var initializeOnly = args.Contains("--initialize-only");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.AddServiceDefaults();
// Dedicated plaintext HTTP/2 endpoint for local internal calls; REST remains HTTP/1.1.
if (builder.Configuration.GetValue<bool>("Lab06:GrpcEndpoints", true) && builder.Environment.IsDevelopment())
    builder.WebHost.ConfigureKestrel(o => {
        o.ListenLocalhost(5084, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
        o.ListenLocalhost(5184, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
    });
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("redis")))
    builder.AddRedisDistributedCache("redis", settings => settings.DisableHealthChecks = true);
builder.AddLab06Cache();
builder.Services.AddGrpc(o => o.Interceptors.Add<LoggingInterceptor>());
builder.Services.AddApplication(builder.Configuration).AddInfrastructure(builder.Configuration);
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
app.UseMiddleware<CorrelationIdMiddleware>(); app.UseExceptionHandler();
app.UseSwagger(); app.UseSwaggerUI(); app.MapGrpcService<Reviews.WebApi.Grpc.ReviewsGrpcService>(); app.MapControllers();
app.MapDefaultEndpoints(); app.MapCacheDiagnostics(); app.Run();
public partial class Program { }
