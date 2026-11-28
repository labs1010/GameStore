using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Platform.ServiceDefaults;
using Catalog.Api;
using Catalog.Bll;
using Catalog.Dal;
using Catalog.Dal.Repositories;
using Catalog.Dal.Seeding;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
var initializeOnly = args.Contains("--initialize-only");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.AddServiceDefaults();
builder.Services.AddHealthChecks().AddCheck<SqlReadiness>("sql", timeout: TimeSpan.FromSeconds(5));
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
app.UseExceptionHandler(); app.UseSwagger(); app.UseSwaggerUI(); app.MapControllers(); app.MapDefaultEndpoints(); app.Run();
public partial class Program { }

public sealed class SqlReadiness(IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await using var connection = new SqlConnection(configuration.GetConnectionString("CatalogDb"));
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand("SELECT TOP (1) 1 FROM dbo.Games", connection);
            await command.ExecuteScalarAsync(ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception) when (!ct.IsCancellationRequested) { return HealthCheckResult.Unhealthy("Database or schema unavailable."); }
    }
}
