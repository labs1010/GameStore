using Microsoft.AspNetCore.Mvc;
using Platform.Security;
namespace Payments.Api.Controllers;
[ApiController,Route("payments")]
public sealed class PaymentsController:ControllerBase {
 [HttpGet,RequirePermission("payments:read")] public IActionResult List()=>Ok(new { demo=true, payments=Array.Empty<object>() });
 [HttpPost("process"),RequirePermission("payments:process")] public IActionResult Process()=>Ok(new {demo=true,operation="process"});
 [HttpPost("refund"),RequirePermission("payments:refund")] public IActionResult Refund()=>Ok(new {demo=true,operation="refund"});
}
