using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Orders.Api;
using Orders.Bll;
using Orders.Dal;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext().WriteTo.Console());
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
app.UseSerilogRequestLogging(o => o.EnrichDiagnosticContext = (d, h) => d.Set("TraceId", h.TraceIdentifier));
app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();

public partial class Program { }
