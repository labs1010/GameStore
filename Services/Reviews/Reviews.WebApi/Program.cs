using Reviews.Application;
using Reviews.Infrastructure;
using Reviews.WebApi;
using Serilog;
var initializeOnly = args.Contains("--initialize-only");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).Enrich.FromLogContext());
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
app.UseSerilogRequestLogging(); app.UseExceptionHandler();
app.UseSwagger(); app.UseSwaggerUI(); app.MapControllers(); app.MapHealthChecks("/health");
app.Run();
public partial class Program { }
