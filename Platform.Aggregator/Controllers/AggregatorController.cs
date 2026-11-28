using Microsoft.AspNetCore.Mvc;
using Platform.Aggregator.DTOs;
using Platform.Aggregator.Services;
namespace Platform.Aggregator.Controllers;
[ApiController, Route("api/aggregator/orders")]
public sealed class AggregatorController(OrderAggregator aggregator) : ControllerBase
{
    [HttpGet("{id:long}/full")]
    public async Task<ActionResult<FullOrderDto>> Full(long id, CancellationToken ct)
    {
        if (id <= 0) return BadRequest();
        try { var result = await aggregator.GetFullOrderAsync(id, ct); return result is null ? NotFound() : Ok(result); }
        catch (OrdersUnavailableException) { return Problem(statusCode: 503, title: "Orders service unavailable"); }
    }
}
