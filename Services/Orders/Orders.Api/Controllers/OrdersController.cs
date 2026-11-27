using Microsoft.AspNetCore.Mvc;
using Orders.Bll;
using Orders.Domain;

namespace Orders.Api.Controllers;

[ApiController]
[Route("api/orders")]
[ProducesResponseType(typeof(ValidationProblemDetails), 400)]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
public sealed class OrdersController(IOrderService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<OrderSummaryDto>), 200)]
    public async Task<ActionResult<List<OrderSummaryDto>>> All(CancellationToken ct)
    {
        return Ok(await service.AllAsync(ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(OrderDto), 200)]
    public async Task<ActionResult<OrderDto>> Get(long id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(id, ct));
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), 201)]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto dto, CancellationToken ct)
    {
        var result = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateOrderDto dto, CancellationToken ct)
    {
        await service.UpdateAsync(id, dto, ct);
        return NoContent();
    }

    [HttpPost("{id:long}/items")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> AddItem(long id, [FromBody] AddOrderItemDto dto, CancellationToken ct)
    {
        await service.AddItemAsync(id, dto, ct);
        return NoContent();
    }

    [HttpPost("{id:long}/confirm")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Confirm(long id, [FromBody] VersionDto dto, CancellationToken ct)
    {
        await service.ChangeStatusAsync(id, dto.RowVersion, OrderStatus.Submitted, ct);
        return NoContent();
    }

    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Status(long id, [FromBody] ChangeOrderStatusDto dto, CancellationToken ct)
    {
        await service.ChangeStatusAsync(id, dto.RowVersion, dto.Status!.Value, ct);
        return NoContent();
    }

    [HttpGet("{id:long}/history")]
    [ProducesResponseType(typeof(List<OrderStatusHistoryDto>), 200)]
    public async Task<ActionResult<List<OrderStatusHistoryDto>>> History(long id, CancellationToken ct)
    {
        return Ok((await service.GetAsync(id, ct)).History);
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(long id, [FromBody] VersionDto dto, CancellationToken ct)
    {
        await service.DeleteAsync(id, dto, ct);
        return NoContent();
    }
}
