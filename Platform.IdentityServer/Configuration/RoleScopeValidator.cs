using Duende.IdentityServer.Validation;
using Microsoft.AspNetCore.Identity;
using Platform.IdentityServer.Data;
using Platform.Security;

namespace Platform.IdentityServer.Configuration;
public sealed class RoleScopeValidator(UserManager<ApplicationUser> users) : ICustomTokenRequestValidator
{
    public async Task ValidateAsync(CustomTokenRequestValidationContext context)
    {
        var request = context.Result.ValidatedRequest;
        var subject = request.Subject;
        if (subject is null) return; // client_credentials is restricted by its client configuration.
        var id = subject.FindFirst("sub")?.Value;
        var user = id is null ? null : await users.FindByIdAsync(id);
        var scopes = request.ValidatedResources.RawScopeValues;
        if (user is not null && await users.IsInRoleAsync(user, "Admin")) return;
        if (user is not null && await users.IsInRoleAsync(user, "User") && scopes.All(IsUserScope)) return;
        context.Result.IsError = true;
        context.Result.Error = "invalid_scope";
        context.Result.ErrorDescription = "Requested scopes are not permitted for this account.";
    }
    public static bool IsUserScope(string scope) => scope is "openid" or "profile" or "offline_access" or "orders.read" or "orders.create" or "products.read" or "reviews.read" or "reviews.write" or "aggregator.read";
}
