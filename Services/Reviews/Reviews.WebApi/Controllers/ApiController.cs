using Platform.Security;
using MediatR;
using Microsoft.AspNetCore.Mvc;
namespace Reviews.WebApi.Controllers;
[ApiController]
public abstract class ApiController(ISender sender) : ControllerBase
{
    protected ISender Sender { get; } = sender;
}
