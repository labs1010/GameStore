using Platform.Security;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reviews.Application;
namespace Reviews.WebApi.Controllers;
[Route("api/messages")]
public sealed class MessagesController(ISender sender) : ApiController(sender)
{
    [RequirePermission("reviews:read")]
    [HttpGet("{id}")]
    public async Task<ActionResult<MessageDto>> GetById(string id, CancellationToken ct) => Ok(await Sender.Send(new GetMessageByIdQuery(id), ct));
    [RequirePermission("reviews:write")]
    [HttpPost]
    public async Task<ActionResult<MessageDto>> Create(CreateMessageCommand command, CancellationToken ct)
    { var result = await Sender.Send(command, ct); return CreatedAtAction(nameof(GetById), new { id = result.Id }, result); }
}
