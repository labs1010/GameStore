using System.Security.Claims;
using System.Text.Json;
using Platform.Security;
using Xunit;
namespace Platform.Tests;
public sealed class Lab09PermissionTests {
 public static IEnumerable<object[]> Cases(){
  var matrix=new Dictionary<string,string[]>{["admin"]=Security.Permissions,["manager"]=["orders:read","orders:update","orders:approve","products:read","products:update","products:publish"],["user"]=["orders:read","orders:create","products:read"],["guest"]=["products:read"]};
  foreach(var (role,allowed) in matrix)foreach(var permission in Security.Permissions.Where(x=>x.StartsWith("orders:")||x.StartsWith("products:")||x.StartsWith("payments:")))yield return [role,allowed,permission,allowed.Contains(permission)];
 }
 [Theory,MemberData(nameof(Cases))] public void Matrix(string role,string[] allowed,string permission,bool expected){
  var payload=JsonSerializer.Serialize(new{permissions=allowed.GroupBy(Security.Resource).Select(g=>new{rsname=g.Key,scopes=g.ToArray()})});
  var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("authorization",payload),new Claim("realm_access",JsonSerializer.Serialize(new{roles=new[]{role}}))},"test"));
  Assert.Equal(expected,Security.Allows(user,permission,"Keycloak"));
 }
 [Theory,InlineData("{"),InlineData("null"),InlineData("{\"permissions\":{}}"),InlineData("{\"permissions\":[{\"rsname\":\"payments-api\",\"scopes\":[\"orders:read\"]}]}")]
 public void MalformedOrWrongResourceDenied(string payload){var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("authorization",payload)},"test"));Assert.False(Security.Allows(user,"orders:read","Keycloak"));}
 [Fact] public void AdminWithoutPermissionDenied(){var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("realm_access","{\"roles\":[\"admin\"]}")},"test"));Assert.False(Security.Allows(user,"payments:read","Keycloak"));}
 [Fact] public void UserCannotUseAdministrativeWriteScope(){
  var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("scope","orders.create orders.write payments.refund"),new Claim("role","User")},"test"));
  Assert.True(Security.Allows(user,"orders:create","IdentityServer"));
  Assert.False(Security.Allows(user,"orders:update","IdentityServer"));
  Assert.False(Security.Allows(user,"payments:refund","IdentityServer"));
 }
 [Fact] public void ScopeStringAndRoleRequired(){var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim("scope","orders.read products.read"),new Claim("role","User")},"test"));Assert.True(Security.Allows(user,"orders:read","IdentityServer"));Assert.False(Security.Allows(user,"orders:delete","IdentityServer"));}
}
