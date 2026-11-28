using Duende.IdentityServer.Models;
using Platform.Security;
namespace Platform.IdentityServer.Configuration;
public static class OAuthConfig {
 public static string[] Scopes=>Security.Permissions.Select(Security.Scope).Distinct().ToArray();
 public static IEnumerable<ApiScope> ApiScopes=>Scopes.Select(s=>new ApiScope(s,s,new[]{"role"}));
 public static IEnumerable<ApiResource> ApiResources=>Scopes.GroupBy(s=>s.Split('.')[0]).Select(g=>new ApiResource(g.Key+"_api",g.Key){Scopes=g.ToList(),UserClaims={"role"}});
 public static IdentityResource[] IdentityResources=>[new Duende.IdentityServer.Models.IdentityResources.OpenId(),new Duende.IdentityServer.Models.IdentityResources.Profile()];
 public static IEnumerable<Client> Clients(IConfiguration c){
  var all=Scopes.Concat(new[]{"openid","profile"}).ToArray();
  string Secret(string name)=>c["OAuth:"+name]??throw new InvalidOperationException("Missing OAuth secret "+name);
  string Hash(string value)=>Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)));
  yield return new Client{ClientId="postman",AllowedGrantTypes=GrantTypes.Code,RequirePkce=true,ClientSecrets={new Secret(Hash(Secret("PostmanSecret")))},RedirectUris={"https://oauth.pstmn.io/v1/callback","https://oauth.pstmn.io/v1/browser-callback"},AllowedScopes=all,AllowOfflineAccess=true,RequireConsent=true,AccessTokenLifetime=900};
  yield return new Client{ClientId="aggregator_service",AllowedGrantTypes=GrantTypes.ClientCredentials,ClientSecrets={new Secret(Hash(Secret("AggregatorSecret")))},AllowedScopes={"orders.read","products.read","reviews.read"},AccessTokenLifetime=900};
  yield return new Client{ClientId="swagger",AllowedGrantTypes=GrantTypes.Code,RequirePkce=true,RequireClientSecret=false,RedirectUris={"http://localhost:5082/swagger/oauth2-redirect.html","http://localhost:5083/swagger/oauth2-redirect.html","http://localhost:5084/swagger/oauth2-redirect.html"},AllowedCorsOrigins={"http://localhost:5082","http://localhost:5083","http://localhost:5084"},AllowedScopes=all,RequireConsent=true,AccessTokenLifetime=900};
 }
}
