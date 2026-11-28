using Platform.Security;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reviews.Application;
namespace Reviews.WebApi.Controllers;
[Route("api/discussions")]
public sealed class DiscussionsController(ISender sender) : ApiController(sender)
{
    [RequirePermission("reviews:read")]
    [HttpGet("{id}")]
    public async Task<ActionResult<DiscussionDto>> GetById(string id, CancellationToken ct) => Ok(await Sender.Send(new GetDiscussionByIdQuery(id), ct));
    [RequirePermission("reviews:write")]
    [HttpPost]
    public async Task<ActionResult<DiscussionDto>> Create(CreateDiscussionCommand command, CancellationToken ct)
    { var result = await Sender.Send(command, ct); return CreatedAtAction(nameof(GetById), new { id = result.Id }, result); }
}
