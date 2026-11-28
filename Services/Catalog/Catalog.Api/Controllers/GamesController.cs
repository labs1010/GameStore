using Platform.Security;
using Catalog.Api.Metrics;
using Platform.ServiceDefaults;
using System.ComponentModel.DataAnnotations;
using Catalog.Bll;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
namespace Catalog.Api.Controllers;
[ApiController, Route("api/games")]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
[ProducesResponseType(typeof(ValidationProblemDetails), 400)]
public sealed class GamesController(IGameService service, CatalogMetrics metrics) : ControllerBase
{
    [RequirePermission("products:read")]
    [HttpGet, ProducesResponseType(typeof(PagedResult<GameDto>), 200)]
    public async Task<ActionResult<PagedResult<GameDto>>> List([FromQuery] GameQuery query, [FromServices] IValidator<GameQuery> validator, CancellationToken ct)
    { await Validate(query, validator, ct); return Ok(await service.ListAsync(query, ct)); }
    [RequirePermission("products:read")]
    [HttpGet("{id:long}"), ProducesResponseType(typeof(GameDto), 200)]
    public async Task<ActionResult<GameDto>> GetById(long id, CancellationToken ct) => Ok(await service.GetAsync(id, ct));
    [RequirePermission("products:read")]
    [HttpGet("{id:long}/details"), ProducesResponseType(typeof(GameDetailsDto), 200)]
    public async Task<ActionResult<GameDetailsDto>> Details(long id, CancellationToken ct) => Ok(await service.DetailsAsync(id, ct));
    [RequirePermission("products:create")]
    [HttpPost, ProducesResponseType(typeof(GameDto), 201)]
    public async Task<ActionResult<GameDto>> Create(CreateGameDto input, [FromServices] IValidator<CreateGameDto> validator, CancellationToken ct)
    { using var operation=metrics.Begin("create"); await Validate(input, validator, ct); using var activity = BusinessTelemetry.Source.StartActivity("CreateGame"); var game = await service.CreateAsync(input, ct); operation.Success("created"); activity?.SetTag("game.id", game.Id); HttpContext.RequestServices.GetRequiredService<ILogger<GamesController>>().LogInformation("Game {GameId} created", game.Id); return CreatedAtAction(nameof(GetById), new { id = game.Id }, game); }
    [RequirePermission("products:update")]
    [HttpPut("{id:long}"), ProducesResponseType(typeof(GameDto), 200)]
    public async Task<ActionResult<GameDto>> Update(long id, UpdateGameDto input, [FromServices] IValidator<UpdateGameDto> validator, CancellationToken ct)
    { using var operation=metrics.Begin("update"); await Validate(input, validator, ct); var game=await service.UpdateAsync(id, input, ct); operation.Success("updated"); return Ok(game); }
    [RequirePermission("products:update")]
    [HttpPatch("{id:long}/price"), ProducesResponseType(typeof(GameDto), 200)]
    public async Task<ActionResult<GameDto>> Price(long id, ChangePriceDto input, [FromServices] IValidator<ChangePriceDto> validator, CancellationToken ct)
    { using var operation=metrics.Begin("price"); await Validate(input, validator, ct); using var activity = BusinessTelemetry.Source.StartActivity("ChangeGamePrice"); activity?.SetTag("game.id", id); var game = await service.ChangePriceAsync(id, input, ct); operation.Success("updated"); HttpContext.RequestServices.GetRequiredService<ILogger<GamesController>>().LogInformation("Game {GameId} price changed to {Price}", id, game.Price); return Ok(game); }
    [RequirePermission("products:delete")]
    [HttpDelete("{id:long}"), ProducesResponseType(204)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct) { using var operation=metrics.Begin("delete"); await service.DeleteAsync(id, ct); operation.Success("deleted"); return NoContent(); }
    [RequirePermission("products:read")]
    [HttpGet("recently-added"), ProducesResponseType(typeof(IReadOnlyList<GameDto>), 200)]
    public async Task<ActionResult<IReadOnlyList<GameDto>>> RecentlyAdded([FromQuery, Range(typeof(long), "1", "9223372036854775807")] long genreId, [FromQuery, Required] DateTime? since, CancellationToken ct)
        => Ok(await service.RecentlyAddedAsync(genreId, since!.Value.ToUniversalTime(), ct));
    [RequirePermission("products:read")]
    [HttpGet("by-genre/{id:long}"), ProducesResponseType(typeof(PagedResult<GameDto>), 200)]
    public async Task<ActionResult<PagedResult<GameDto>>> ByGenre(long id, CancellationToken ct, [FromQuery, Range(1, 20000000)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 20)
        => Ok(await service.ByGenreAsync(id, page, pageSize, ct));
    [HttpPost("{id:long}/publish"),RequirePermission("products:publish")]
    public async Task<ActionResult<GameDto>> Publish(long id,CancellationToken ct)=>Ok(await service.PublishAsync(id,ct));
    private static async Task Validate<T>(T input, IValidator<T> validator, CancellationToken ct)
    { var result = await validator.ValidateAsync(input, ct); if (!result.IsValid) throw new FluentValidation.ValidationException(result.Errors); }
}
