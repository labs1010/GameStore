using Microsoft.AspNetCore.Mvc;
using Orders.Bll;
using Orders.Domain;

namespace Orders.Api.Controllers;

[ApiController]
[Route("api/customers")]
[ProducesResponseType(typeof(ValidationProblemDetails), 400)]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
public sealed class CustomersController(ICustomerService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<CustomerDto>), 200)]
    public async Task<ActionResult<List<CustomerDto>>> All(CancellationToken ct)
    {
        return Ok(await service.AllAsync(ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(CustomerDto), 200)]
    public async Task<ActionResult<CustomerDto>> Get(long id, CancellationToken ct)
    {
        return Ok(await service.GetAsync(id, ct));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), 201)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CreateCustomerDto dto, CancellationToken ct)
    {
        var result = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCustomerDto dto, CancellationToken ct)
    {
        await service.UpdateAsync(id, dto, ct);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(long id, [FromBody] VersionDto dto, CancellationToken ct)
    {
        await service.DeleteAsync(id, dto, ct);
        return NoContent();
    }
}
