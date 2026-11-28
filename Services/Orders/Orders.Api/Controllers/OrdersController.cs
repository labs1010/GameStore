using Platform.Security;
using Orders.Api.Metrics;
using Platform.ServiceDefaults;
using Microsoft.AspNetCore.Mvc;
using Orders.Bll;
using Orders.Domain;

namespace Orders.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Route("orders")]
[ProducesResponseType(typeof(ValidationProblemDetails), 400)]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
public sealed class OrdersController(IOrderService service, OrderMetrics metrics, IConfiguration configuration) : ControllerBase
{
    [RequirePermission("orders:read")]
    [HttpGet]
    [ProducesResponseType(typeof(List<OrderSummaryDto>), 200)]
    public async Task<ActionResult<List<OrderSummaryDto>>> All(CancellationToken ct)
    {
        var rows=await service.AllAsync(ct);
        return Ok(rows.Where(x=>Security.Owns(User,configuration,x.CustomerId)).ToList());
    }

    [RequirePermission("orders:read")]
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(OrderDto), 200)]
    public async Task<ActionResult<OrderDto>> Get(long id, CancellationToken ct)
    {
        var row=await service.GetAsync(id,ct);
        if(!Security.Owns(User,configuration,row.CustomerId,true)) return Forbid();
        return Ok(row);
    }

    [RequirePermission("orders:create")]
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), 201)]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto dto, CancellationToken ct)
    {
        if(!Security.Owns(User,configuration,dto.CustomerId)) return Forbid();
        using var operation = metrics.Begin("create");
        using var activity = BusinessTelemetry.Source.StartActivity("CreateOrder");
        var result = await service.CreateAsync(dto, ct);
        operation.Success("created", result.Status.ToString());
        activity?.SetTag("order.id", result.Id);
        HttpContext.RequestServices.GetRequiredService<ILogger<OrdersController>>().LogInformation("Order {OrderId} created with {Status}", result.Id, result.Status);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [RequirePermission("orders:update")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateOrderDto dto, CancellationToken ct)
    {
        if(!Security.Owns(User,configuration,(await service.GetAsync(id,ct)).CustomerId)) return Forbid();
        using var operation = metrics.Begin("update");
        await service.UpdateAsync(id, dto, ct);
        operation.Success();
        return Request.Path.StartsWithSegments("/orders") ? Ok() : NoContent();
    }

    [RequirePermission("orders:update")]
    [HttpPost("{id:long}/items")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> AddItem(long id, [FromBody] AddOrderItemDto dto, CancellationToken ct)
    {
        if(!Security.Owns(User,configuration,(await service.GetAsync(id,ct)).CustomerId)) return Forbid();
        using var operation = metrics.Begin("add-item");
        await service.AddItemAsync(id, dto, ct);
        operation.Success();
        return NoContent();
    }

    [RequirePermission("orders:approve")]
    [HttpPost("{id:long}/confirm")]
    [HttpPost("{id:long}/approve")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Confirm(long id, [FromBody] VersionDto dto, CancellationToken ct)
    {
        if(!Security.Owns(User,configuration,(await service.GetAsync(id,ct)).CustomerId)) return Forbid();
        using var operation = metrics.Begin("confirm");
        using var activity = BusinessTelemetry.Source.StartActivity("ConfirmOrder");
        activity?.SetTag("order.id", id);
        await service.ChangeStatusAsync(id, dto.RowVersion, OrderStatus.Submitted, ct);
        operation.Success("confirmed", "Submitted");
        HttpContext.RequestServices.GetRequiredService<ILogger<OrdersController>>().LogInformation("Order {OrderId} status changed to {Status}", id, OrderStatus.Submitted);
        return NoContent();
    }

    [RequirePermission("orders:approve")]
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Status(long id, [FromBody] ChangeOrderStatusDto dto, CancellationToken ct)
    {
        if(!Security.Owns(User,configuration,(await service.GetAsync(id,ct)).CustomerId)) return Forbid();
        using var operation = metrics.Begin("status");
        using var activity = BusinessTelemetry.Source.StartActivity("ChangeOrderStatus");
        activity?.SetTag("order.id", id);
        await service.ChangeStatusAsync(id, dto.RowVersion, dto.Status!.Value, ct);
        operation.Success(dto.Status.Value switch { OrderStatus.Submitted => "confirmed", OrderStatus.Completed => "completed", OrderStatus.Cancelled => "cancelled", _ => null }, dto.Status.Value.ToString());
        HttpContext.RequestServices.GetRequiredService<ILogger<OrdersController>>().LogInformation("Order {OrderId} status changed to {Status}", id, dto.Status!.Value);
        return NoContent();
    }

    [RequirePermission("orders:read")]
    [HttpGet("{id:long}/history")]
    [ProducesResponseType(typeof(List<OrderStatusHistoryDto>), 200)]
    public async Task<ActionResult<List<OrderStatusHistoryDto>>> History(long id, CancellationToken ct)
    {
        var row=await service.GetAsync(id,ct);
        if(!Security.Owns(User,configuration,row.CustomerId)) return Forbid();
        return Ok(row.History);
    }

    [RequirePermission("orders:delete")]
    [HttpDelete("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(long id, [FromBody] VersionDto dto, CancellationToken ct)
    {
        if(!Security.Owns(User,configuration,(await service.GetAsync(id,ct)).CustomerId)) return Forbid();
        using var operation = metrics.Begin("delete");
        await service.DeleteAsync(id, dto, ct);
        operation.Success();
        return NoContent();
    }
}
