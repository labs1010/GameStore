using Catalog.Api;
using Catalog.Bll;
using Catalog.Dal;
using Catalog.Dal.Repositories;
using Catalog.Dal.Seeding;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Context;
using Serilog.Events;
var initializeOnly = args.Contains("--initialize-only");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--initialize-only").ToArray());
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).Enrich.FromLogContext());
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
app.Use(async (ctx, next) =>
{
    using var correlation = LogContext.PushProperty("CorrelationId", ctx.TraceIdentifier);
    using var path = LogContext.PushProperty("RequestPath", ctx.Request.Path.Value);
    using var user = LogContext.PushProperty("UserId", ctx.User.Identity?.IsAuthenticated == true ? ctx.User.Identity.Name : null);
    ctx.Response.Headers["X-Correlation-Id"] = ctx.TraceIdentifier;
    await next();
});
app.UseSerilogRequestLogging(o => o.GetLevel = (ctx, _, _) => ctx.Response.StatusCode >= 500 ? LogEventLevel.Error : LogEventLevel.Information);
app.UseExceptionHandler(); app.UseSwagger(); app.UseSwaggerUI(); app.MapControllers(); app.Run();
public partial class Program { }
