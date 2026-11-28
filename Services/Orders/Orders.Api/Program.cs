using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Platform.ServiceDefaults;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Orders.Api;
using Orders.Bll;
using Orders.Dal;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
// Dedicated plaintext HTTP/2 endpoint for local internal calls; REST remains HTTP/1.1.
if (builder.Configuration.GetValue<bool>("Lab06:GrpcEndpoints", true) && builder.Environment.IsDevelopment())
    builder.WebHost.ConfigureKestrel(o => {
        o.ListenLocalhost(5082, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
        o.ListenLocalhost(5182, e => e.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2);
    });
builder.Services.AddMemoryCache(); // dedicated size-limited application cache is registered by AddLab06Cache
if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("redis")))
    builder.AddRedisDistributedCache("redis", settings => settings.DisableHealthChecks = true);
builder.AddLab06Cache();
builder.Services.AddGrpc(o => o.Interceptors.Add<LoggingInterceptor>());
builder.Services.AddHealthChecks().AddCheck<SqlReadiness>("sql", timeout: TimeSpan.FromSeconds(5));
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
app.MapDefaultEndpoints(); app.MapCacheDiagnostics(); app.Run();

public partial class Program { }

public sealed class SqlReadiness(IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await using var connection = new SqlConnection(configuration.GetConnectionString("OrdersDb"));
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand("SELECT TOP (1) 1 FROM dbo.Orders", connection);
            await command.ExecuteScalarAsync(ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception) when (!ct.IsCancellationRequested) { return HealthCheckResult.Unhealthy("Database or schema unavailable."); }
    }
}
