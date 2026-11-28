using Platform.Security;
using Microsoft.AspNetCore.Mvc;
using Orders.Bll;
using Orders.Domain;

namespace Orders.Api.Controllers;

[ApiController]
[Route("api/games")]
[ProducesResponseType(typeof(ValidationProblemDetails), 400)]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
public sealed class GamesController(IOrderService service) : ControllerBase
{
    [RequirePermission("orders:read")]
    [HttpGet]
    [ProducesResponseType(typeof(List<GameSnapshotDto>), 200)]
    public async Task<ActionResult<List<GameSnapshotDto>>> All(CancellationToken ct)
    {
        return Ok(await service.GamesAsync(ct));
    }
}
