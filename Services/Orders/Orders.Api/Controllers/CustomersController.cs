using Platform.Security;
using Microsoft.AspNetCore.Mvc;
using Orders.Bll;
using Orders.Domain;

namespace Orders.Api.Controllers;

[Microsoft.AspNetCore.Authorization.Authorize(Policy="platform-admin")]
[ApiController]
[Route("api/customers")]
[ProducesResponseType(typeof(ValidationProblemDetails), 400)]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
public sealed class CustomersController(ICustomerService service) : ControllerBase
{
    [RequirePermission("orders:read")]
    [HttpGet]
    [ProducesResponseType(typeof(List<CustomerDto>), 200)]
    public async Task<ActionResult<List<CustomerDto>>> All(CancellationToken ct)
    {
        return Ok(await service.AllAsync(ct));
    }

    [RequirePermission("orders:read")]
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(CustomerDto), 200)]
    public async Task<ActionResult<CustomerDto>> Get(long id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(id, ct));
    }

    [RequirePermission("orders:create")]
    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), 201)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CreateCustomerDto dto, CancellationToken ct)
    {
        var result = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [RequirePermission("orders:update")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCustomerDto dto, CancellationToken ct)
    {
        await service.UpdateAsync(id, dto, ct);
        return NoContent();
    }

    [RequirePermission("orders:delete")]
    [HttpDelete("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(long id, [FromBody] VersionDto dto, CancellationToken ct)
    {
        await service.DeleteAsync(id, dto, ct);
        return NoContent();
    }
}
