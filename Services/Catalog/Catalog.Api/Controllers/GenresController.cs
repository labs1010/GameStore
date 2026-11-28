using Platform.Security;
using Catalog.Bll;
using Microsoft.AspNetCore.Mvc;
namespace Catalog.Api.Controllers;
[ApiController, Route("api/genres")]
public sealed class GenresController(IGenreService service) : ControllerBase
{
    [RequirePermission("products:read")]
    [HttpGet] public async Task<ActionResult<IReadOnlyList<ReferenceDto>>> List(CancellationToken ct) => Ok(await service.GenresAsync(ct));
    [RequirePermission("products:read")]
    [HttpGet("{id:long}/games"), ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<ActionResult<GenreWithGamesDto>> Games(long id, CancellationToken ct) => Ok(await service.WithGamesAsync(id, ct));
    [RequirePermission("products:read")]
    [HttpGet("/api/developers")] public async Task<ActionResult<IReadOnlyList<ReferenceDto>>> Developers(CancellationToken ct) => Ok(await service.DevelopersAsync(ct));
    [RequirePermission("products:read")]
    [HttpGet("/api/publishers")] public async Task<ActionResult<IReadOnlyList<ReferenceDto>>> Publishers(CancellationToken ct) => Ok(await service.PublishersAsync(ct));
}
