using Auth.Api.DTOs;
using Auth.Api.Models;
using Auth.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Auth.Api.Controllers;
[ApiController,Route("users"),Authorize]
public sealed class UsersController(UserManager<ApplicationUser> users,ApplicationDbContext db):ControllerBase {
 private bool Own(string id)=>User.IsInRole("Admin")||User.FindFirst("sub")?.Value==id;
 private static object Safe(ApplicationUser u)=>new {u.Id,u.UserName,u.Email,u.EmailConfirmed};
 [HttpGet,Authorize(Roles="Admin")] public async Task<IActionResult> List(CancellationToken ct)=>Ok((await users.Users.ToListAsync(ct)).Select(Safe));
 [HttpGet("{id}")] public async Task<IActionResult> Get(string id){if(!Own(id))return Forbid();var u=await users.FindByIdAsync(id);return u is null?NotFound():Ok(Safe(u));}
 [HttpPut("{id}")] public async Task<IActionResult> Update(string id,ProfileDto dto){if(!Own(id))return Forbid();var u=await users.FindByIdAsync(id);if(u is null)return NotFound();var result=await users.SetUserNameAsync(u,dto.Username);return result.Succeeded?NoContent():BadRequest(result.Errors.Select(x=>x.Code));}
 [HttpDelete("{id}"),Authorize(Roles="Admin")] public async Task<IActionResult> Delete(string id){var u=await users.FindByIdAsync(id);if(u is null)return NotFound();var result=await users.DeleteAsync(u);return result.Succeeded?NoContent():BadRequest();}
 [HttpGet("{id}/refresh-tokens")] public async Task<IActionResult> Tokens(string id,CancellationToken ct){if(!Own(id))return Forbid();return Ok(await db.RefreshTokens.Where(x=>x.UserId==id).Select(x=>new{x.Id,x.CreatedAt,x.ExpiresAt,x.RevokedAt}).ToListAsync(ct));}
 [HttpGet("{id}/roles")] public async Task<IActionResult> Roles(string id){var u=await users.FindByIdAsync(id);return u is null?NotFound():Ok(await users.GetRolesAsync(u));}
 [HttpPost("{id}/roles"),Authorize(Roles="Admin")] public async Task<IActionResult> Add(string id,RoleDto dto){if(dto.Role is not ("User" or "Admin"))return BadRequest();var u=await users.FindByIdAsync(id);if(u is null)return NotFound();return (await users.AddToRoleAsync(u,dto.Role)).Succeeded?NoContent():BadRequest();}
 [HttpDelete("{id}/roles/{role}"),Authorize(Roles="Admin")] public async Task<IActionResult> Remove(string id,string role){var u=await users.FindByIdAsync(id);if(u is null)return NotFound();return (await users.RemoveFromRoleAsync(u,role)).Succeeded?NoContent():BadRequest();}
}
