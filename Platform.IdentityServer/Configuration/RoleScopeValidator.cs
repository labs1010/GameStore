using Duende.IdentityServer.Validation;
using Microsoft.AspNetCore.Identity;
using Platform.IdentityServer.Data;

namespace Platform.IdentityServer.Configuration;
public sealed class RoleScopeValidator(UserManager<ApplicationUser> users) : ICustomTokenRequestValidator
{
    public async Task ValidateAsync(CustomTokenRequestValidationContext context)
    {
        if (context.Result is not { IsError: false } result) return;
        var request = result.ValidatedRequest;
        var subject = request.Subject;
        if (subject is null && request.GrantType == "client_credentials" && request.ClientId == "aggregator_service" &&
            request.ValidatedResources.RawScopeValues.All(s => s is "orders.read" or "products.read" or "reviews.read")) return;
        var id = subject?.FindFirst("sub")?.Value;
        var user = id is null ? null : await users.FindByIdAsync(id);
        var scopes = request.ValidatedResources.RawScopeValues;
        if (user is not null && await users.IsInRoleAsync(user, "Admin")) return;
        if (user is not null && await users.IsInRoleAsync(user, "User") && scopes.All(IsUserScope)) return;
        context.Result = new TokenRequestValidationResult(request, "invalid_scope", "Requested scopes are not permitted for this account.");
    }
    public static bool IsUserScope(string scope) => scope is "openid" or "profile" or "offline_access" or "orders.read" or "orders.create" or "products.read" or "reviews.read" or "reviews.write" or "aggregator.read";
}
