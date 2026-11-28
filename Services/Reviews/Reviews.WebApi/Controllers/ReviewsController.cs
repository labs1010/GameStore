using Platform.Security;
using Reviews.WebApi.Metrics;
using Platform.ServiceDefaults;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reviews.Application;
namespace Reviews.WebApi.Controllers;
[Route("api/reviews")]
public sealed class ReviewsController(ISender sender, ReviewMetrics metrics) : ApiController(sender)
{
    [RequirePermission("reviews:read")]
    [HttpGet]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetList([FromQuery] long? gameId, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) => Ok(await Sender.Send(new GetReviewsListQuery(gameId, search, page, pageSize), ct));
    [RequirePermission("reviews:read")]
    [HttpGet("{id}")]
    public async Task<ActionResult<ReviewDto>> GetById(string id, CancellationToken ct)
    { var result = await Sender.Send(new GetReviewByIdQuery(id), ct); Response.Headers.ETag = $"\"{result.Version}\""; return Ok(result); }
    [RequirePermission("reviews:write")]
    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(CreateReviewCommand command, CancellationToken ct)
    { using var operation=metrics.Begin("create"); using var activity = BusinessTelemetry.Source.StartActivity("CreateReview"); activity?.SetTag("game.id", command.GameId); var result = await Sender.Send(command, ct); operation.Success("created"); activity?.SetTag("review.id", result.Id); HttpContext.RequestServices.GetRequiredService<ILogger<ReviewsController>>().LogInformation("Review {ReviewId} created for {GameId}", result.Id, command.GameId); return CreatedAtAction(nameof(GetById), new { id = result.Id }, result); }
    [RequirePermission("reviews:write")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, UpdateReviewBody body, CancellationToken ct)
    { using var operation=metrics.Begin("update"); using var activity = BusinessTelemetry.Source.StartActivity("UpdateReview"); activity?.SetTag("review.id", id); await Sender.Send(new UpdateReviewCommand(id, body.Rating, body.Text, body.ExpectedVersion), ct); operation.Success("updated"); HttpContext.RequestServices.GetRequiredService<ILogger<ReviewsController>>().LogInformation("Review {ReviewId} updated", id); return NoContent(); }
    [RequirePermission("reviews:write")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, [FromQuery, Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] int expectedVersion, CancellationToken ct)
    { using var operation=metrics.Begin("delete"); await Sender.Send(new DeleteReviewCommand(id, expectedVersion), ct); operation.Success("deleted"); return NoContent(); }
}
public sealed class UpdateReviewBody
{
    public int Rating { get; init; }
    public string Text { get; init; } = "";
    [System.Text.Json.Serialization.JsonRequired] public int ExpectedVersion { get; init; }
}
