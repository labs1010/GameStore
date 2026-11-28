using Microsoft.AspNetCore.Mvc;
using Platform.Aggregator.DTOs;
using Platform.Aggregator.Clients;
using Platform.Aggregator.Services;
namespace Platform.Aggregator.Controllers;
[ApiController, Route("api/aggregator/orders")]
public sealed class AggregatorController(OrderAggregator aggregator, IWebHostEnvironment environment, IServiceProvider services) : ControllerBase
{
    [HttpGet("{id:long}/full")]
    public async Task<ActionResult<FullOrderDto>> Full(long id, CancellationToken ct, [FromQuery] bool bypassCache=false, [FromQuery] string? transport=null)
    {
        if (id <= 0) return BadRequest();
        if(environment.IsDevelopment() && transport=="http")
            aggregator=new OrderAggregator(services.GetRequiredService<OrdersClient>(),services.GetRequiredService<CatalogClient>(),services.GetRequiredService<ReviewsClient>(),services.GetRequiredService<ILogger<OrderAggregator>>());
        if(environment.IsDevelopment() && transport=="http-baseline")
        {
            var factory=services.GetRequiredService<IHttpClientFactory>();
            aggregator=new OrderAggregator(new OrdersClient(factory.CreateClient("orders-baseline"),services.GetRequiredService<ILogger<OrdersClient>>()),new CatalogClient(factory.CreateClient("catalog-baseline"),services.GetRequiredService<ILogger<CatalogClient>>()),new ReviewsClient(factory.CreateClient("reviews-baseline"),services.GetRequiredService<ILogger<ReviewsClient>>()),services.GetRequiredService<ILogger<OrderAggregator>>());
        }
        try { var result = await aggregator.GetFullOrderAsync(id, ct, environment.IsDevelopment() && bypassCache); return result is null ? NotFound() : Ok(result); }
        catch (OrdersUnavailableException) { return Problem(statusCode: 503, title: "Orders service unavailable"); }
    }
}
