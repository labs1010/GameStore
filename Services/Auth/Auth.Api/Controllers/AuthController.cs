using Auth.Api.DTOs;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Auth.Api.Controllers;
[ApiController,Route("auth"),Authorize]
public sealed class AuthController(UserManager<ApplicationUser> users,SignInManager<ApplicationUser> signIn,IJwtTokenService jwt,RefreshSessions sessions,EmailService mail,IWebHostEnvironment environment,IConfiguration configuration):ControllerBase {
 private const string Cookie="gs_refresh";
 private CookieOptions Options()=>new(){HttpOnly=true,Secure=true,SameSite=SameSiteMode.Strict,Path="/auth",MaxAge=TimeSpan.FromDays(7),IsEssential=true};
 // Non-simple custom header + strict SameSite; reject cross-site browser requests. No permissive CORS.
 private bool Csrf()=>Request.Headers["X-CSRF-Protection"]=="1" && Request.Headers["Sec-Fetch-Site"]!="cross-site";
 private IActionResult Error(IdentityResult result)=>BadRequest(new {errors=result.Errors.Select(x=>x.Code)});
 private async Task<IActionResult> Issue(ApplicationUser user,string raw){Response.Cookies.Append(Cookie,raw,Options());Response.Headers.CacheControl="no-store";return Ok(new {accessToken=await jwt.GenerateAccessToken(user),expiresIn=900,tokenType="Bearer"});}
 [HttpPost("register"),AllowAnonymous]
 public async Task<IActionResult> Register(RegisterDto dto){var user=new ApplicationUser{UserName=dto.Username,Email=dto.Email};var result=await users.CreateAsync(user,dto.Password);if(!result.Succeeded)return Error(result);result=await users.AddToRoleAsync(user,"User");if(!result.Succeeded){await users.DeleteAsync(user);return Error(result);}mail.Send(dto.Email,"verify",await users.GenerateEmailConfirmationTokenAsync(user));return StatusCode(201,new {user.Id});}
 [HttpPost("login"),AllowAnonymous]
 public async Task<IActionResult> Login(LoginDto dto,CancellationToken ct){if(!Csrf())return BadRequest();var user=await users.FindByNameAsync(dto.Username);if(user is null||!(await signIn.CheckPasswordSignInAsync(user,dto.Password,true)).Succeeded)return Unauthorized();return await Issue(user,await sessions.Create(user.Id,Guid.NewGuid(),ct));}
 [HttpPost("refresh-token"),AllowAnonymous]
 public async Task<IActionResult> Refresh(CancellationToken ct){if(!Csrf())return BadRequest();if(!Request.Cookies.TryGetValue(Cookie,out var raw))return Unauthorized();var result=await sessions.Rotate(raw,ct);if(result is null){Response.Cookies.Delete(Cookie,Options());return Unauthorized();}return await Issue(result.Value.User,result.Value.Raw);}
 [HttpPost("revoke-token")]
 public async Task<IActionResult> Revoke(CancellationToken ct){if(!Csrf())return BadRequest();if(Request.Cookies.TryGetValue(Cookie,out var raw))await sessions.Revoke(User.FindFirst("sub")!.Value,raw,ct);Response.Cookies.Delete(Cookie,Options());return NoContent();}
 [HttpPost("logout")] public Task<IActionResult> Logout(CancellationToken ct)=>Revoke(ct);
 [HttpPost("verify-email"),AllowAnonymous]
 public async Task<IActionResult> Verify(VerifyDto dto){var user=await users.FindByEmailAsync(dto.Email);if(user is null||user.EmailConfirmed)return BadRequest();var result=await users.ConfirmEmailAsync(user,dto.Token);if(!result.Succeeded)return Error(result);mail.Consume(dto.Email,"verify");return NoContent();}
 [HttpPost("resend-verification"),AllowAnonymous]
 public async Task<IActionResult> Resend(EmailDto dto){var user=await users.FindByEmailAsync(dto.Email);if(user is {EmailConfirmed:false})mail.Send(dto.Email,"verify",await users.GenerateEmailConfirmationTokenAsync(user));return Accepted();}
 [HttpPost("forgot-password"),AllowAnonymous]
 public async Task<IActionResult> Forgot(EmailDto dto){var user=await users.FindByEmailAsync(dto.Email);if(user is {EmailConfirmed:true})mail.Send(dto.Email,"reset",await users.GeneratePasswordResetTokenAsync(user));return Accepted();}
 [HttpPost("reset-password"),AllowAnonymous]
 public async Task<IActionResult> Reset(ResetDto dto,CancellationToken ct){var user=await users.FindByEmailAsync(dto.Email);if(user is null)return BadRequest();var result=await users.ResetPasswordAsync(user,dto.Token,dto.Password);if(!result.Succeeded)return Error(result);await sessions.RevokeAll(user.Id,ct);mail.Consume(dto.Email,"reset");return NoContent();}
 [HttpPost("change-password")]
 public async Task<IActionResult> Change(ChangeDto dto,CancellationToken ct){var user=await users.FindByIdAsync(User.FindFirst("sub")!.Value);if(user is null)return Unauthorized();var result=await users.ChangePasswordAsync(user,dto.CurrentPassword,dto.NewPassword);if(!result.Succeeded)return Error(result);await sessions.RevokeAll(user.Id,ct);return NoContent();}
 [HttpGet("development-mail"),AllowAnonymous]
 public IActionResult DevelopmentMail([FromQuery]string email,[FromQuery]string purpose){if(!environment.IsDevelopment()||!configuration.GetValue<bool>("Lab09:MockEmail")||!System.Net.IPAddress.IsLoopback(HttpContext.Connection.RemoteIpAddress??System.Net.IPAddress.Any)||Request.Headers["X-Demo-Mail-Key"]!=configuration["Lab09:MailKey"]||string.IsNullOrWhiteSpace(configuration["Lab09:MailKey"]))return NotFound();Response.Headers.CacheControl="no-store";var token=mail.Read(email,purpose);return token is null?NotFound():Ok(new{token});}
}
