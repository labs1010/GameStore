using Duende.IdentityServer.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Platform.IdentityServer.Data;
namespace Platform.IdentityServer.Controllers;
public sealed class AccountController(SignInManager<ApplicationUser> signIn,IIdentityServerInteractionService interaction):Controller {
 [HttpGet] public IActionResult Login(string returnUrl)=>View("Login",returnUrl);
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Login(string username,string password,string returnUrl){if(!interaction.IsValidReturnUrl(returnUrl))return BadRequest();var result=await signIn.PasswordSignInAsync(username,password,false,true);if(result.Succeeded)return Redirect(returnUrl);ModelState.AddModelError("","Invalid credentials");return View("Login",returnUrl);}
 [HttpGet] public IActionResult Logout(string? logoutId)=>View("Logout",logoutId??"");
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Logout(string? logoutId,bool confirmed){if(!confirmed)return BadRequest();var context=await interaction.GetLogoutContextAsync(logoutId);await signIn.SignOutAsync();return context?.PostLogoutRedirectUri is { } target?Redirect(target):Content("Signed out");}
}
