using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reviews.Application;
namespace Reviews.WebApi.Controllers;
[Route("api/reviews")]
public sealed class ReviewsController(ISender sender) : ApiController(sender)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetList([FromQuery] long? gameId, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) => Ok(await Sender.Send(new GetReviewsListQuery(gameId, search, page, pageSize), ct));
    [HttpGet("{id}")]
    public async Task<ActionResult<ReviewDto>> GetById(string id, CancellationToken ct)
    { var result = await Sender.Send(new GetReviewByIdQuery(id), ct); Response.Headers.ETag = $"\"{result.Version}\""; return Ok(result); }
    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewCommand command, CancellationToken ct)
    { var result = await Sender.Send(command, ct); return CreatedAtAction(nameof(GetById), new { id = result.Id }, result); }
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, UpdateReviewBody body, CancellationToken ct)
    { await Sender.Send(new UpdateReviewCommand(id, body.Rating, body.Text, body.ExpectedVersion), ct); return NoContent(); }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, [FromQuery, Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] int expectedVersion, CancellationToken ct)
    { await Sender.Send(new DeleteReviewCommand(id, expectedVersion), ct); return NoContent(); }
}
public sealed class UpdateReviewBody
{
    public int Rating { get; init; }
    public string Text { get; init; } = "";
    [System.Text.Json.Serialization.JsonRequired] public int ExpectedVersion { get; init; }
}
