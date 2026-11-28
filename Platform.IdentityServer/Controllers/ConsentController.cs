using Duende.IdentityServer.Services;
using Duende.IdentityServer.Models;
using Platform.IdentityServer.Configuration;
using Platform.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Platform.IdentityServer.Controllers;
[Authorize]
public sealed class ConsentController(IIdentityServerInteractionService interaction):Controller {
 [HttpGet("/consent")] public async Task<IActionResult> Index(string returnUrl){var request=await interaction.GetAuthorizationContextAsync(returnUrl);if(request is null)return BadRequest();ViewBag.Scopes=AllowedScopes(request.ValidatedResources.RawScopeValues);return View("Index",returnUrl);}
 [HttpPost("/consent"),ValidateAntiForgeryToken] public async Task<IActionResult> Index(string returnUrl,bool accept){var request=await interaction.GetAuthorizationContextAsync(returnUrl);if(request is null)return BadRequest();await interaction.GrantConsentAsync(request,accept?new ConsentResponse{ScopesValuesConsented=AllowedScopes(request.ValidatedResources.RawScopeValues),RememberConsent=false}:ConsentResponse.Denied);return Redirect(returnUrl);}
 private string[] AllowedScopes(IEnumerable<string> scopes) => scopes.Where(s => Security.IsRole(User,"admin","IdentityServer") || RoleScopeValidator.IsUserScope(s)).ToArray();
}
