using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
namespace Platform.Security;
public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;
public sealed class RequirePermissionAttribute(string permission) : AuthorizeAttribute(permission) { }
public static class Security
{
    public static readonly string[] Permissions = ["orders:read","orders:create","orders:update","orders:delete","orders:approve","products:read","products:create","products:update","products:delete","products:publish","reviews:read","reviews:write","payments:read","payments:process","payments:refund","aggregator:read"];
    public static string Mode(IConfiguration c) => c["Authentication:Mode"] ?? "Keycloak";
    public static bool Legacy(IConfiguration c) => Mode(c)=="Development";
    public static string Scope(string permission) => permission switch {
        "orders:create" => "orders.create", "orders:update" => "orders.write", "products:create" => "products.create", "products:update" => "products.write", _ => permission.Replace(':','.') };
    public static string Resource(string permission) => permission.Split(':')[0]+"-api";
    public static TokenValidationParameters IdentityParameters(IConfiguration c) {
        var secret=c["Jwt:SecretKey"] ?? throw new InvalidOperationException("JWT signing secret missing");
        if(Encoding.UTF8.GetByteCount(secret)<32) throw new InvalidOperationException("JWT secret must contain at least 32 bytes");
        return new() { ValidIssuer=c["Jwt:Issuer"]??"GameStore.Identity", ValidAudience=c["Jwt:Audience"]??"gamestore", IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), ValidateIssuer=true,ValidateAudience=true,ValidateLifetime=true,ValidateIssuerSigningKey=true,RequireSignedTokens=true,ValidAlgorithms=[SecurityAlgorithms.HmacSha256],ClockSkew=TimeSpan.Zero,NameClaimType="unique_name",RoleClaimType="role" };
    }
    public static void AddPlatformSecurity(this WebApplicationBuilder b,string resource) {
        var mode=Mode(b.Configuration);
        if(mode=="Development" && !b.Environment.IsDevelopment()) throw new InvalidOperationException("Legacy mode is Development only");
        if(mode is not ("Development" or "Identity" or "IdentityServer" or "Keycloak")) throw new InvalidOperationException("Unknown authentication mode");
        var authentication=b.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);
        if(mode!="Development") authentication.AddJwtBearer(o=>{
            o.MapInboundClaims=false;
            if(mode=="Identity") o.TokenValidationParameters=IdentityParameters(b.Configuration);
            else {
                var authority=b.Configuration["Authentication:Authority"] ?? (mode=="Keycloak"?"http://localhost:8080/realms/DevRealmDrivers":"https://localhost:5091");
                if(!Uri.TryCreate(authority,UriKind.Absolute,out var uri) || (uri.Scheme!="https" && !(b.Environment.IsDevelopment() && uri.IsLoopback && uri.Scheme=="http"))) throw new InvalidOperationException("HTTPS authority required except local development");
                o.Authority=authority; o.RequireHttpsMetadata=uri.Scheme=="https";
                var audiences=resource=="gateway"?new[]{"orders-api","products-api","reviews-api","payments-api","aggregator-api"}:new[]{resource};
                if(mode=="IdentityServer") audiences=audiences.Select(x=>x.Replace('-','_')).ToArray();
                o.TokenValidationParameters=new(){ValidIssuer=authority.TrimEnd('/'),ValidAudiences=audiences,ValidateAudience=true,ValidateIssuer=true,ValidateLifetime=true,ValidateIssuerSigningKey=true,RequireSignedTokens=true,ValidAlgorithms=[SecurityAlgorithms.RsaSha256],ValidTypes=mode=="IdentityServer"?new[]{"at+jwt"}:new[]{"JWT"},ClockSkew=TimeSpan.Zero,RoleClaimType="role"};
            }
        });
        b.Services.AddSingleton<IAuthorizationHandler,PermissionAuthorizationHandler>();
        b.Services.AddAuthorization(o=>{
            var baseline=new AuthorizationPolicyBuilder();
            if(mode=="Development") baseline.RequireAssertion(_=>true); else baseline.RequireAuthenticatedUser();
            o.DefaultPolicy=baseline.Build();
            foreach(var p in Permissions) o.AddPolicy(p,policy=>policy.AddRequirements(new PermissionRequirement(p)));
            o.AddPolicy("platform-authenticated",policy=>{if(mode=="Development") policy.RequireAssertion(_=>true);else policy.RequireAuthenticatedUser();});
            o.AddPolicy("platform-admin",policy=>policy.RequireAssertion(ctx=>mode=="Development" || ctx.User.Identity?.IsAuthenticated==true && IsRole(ctx.User,"admin",mode)));
        });
    }
    public static void UsePlatformSecurity(this WebApplication app) { if(!Legacy(app.Configuration)) app.UseAuthentication(); app.UseAuthorization(); }
    public static bool IsRole(ClaimsPrincipal user,string role,string mode) {
        if(mode!="Keycloak") return user.FindAll("role").Any(x=>string.Equals(x.Value,role,StringComparison.OrdinalIgnoreCase));
        try { using var doc=JsonDocument.Parse(user.FindFirst("realm_access")?.Value??"{}");return doc.RootElement.GetProperty("roles").EnumerateArray().Any(x=>x.GetString()==role); } catch(Exception e) when(e is JsonException or InvalidOperationException or KeyNotFoundException) {return false;}
    }
    public static bool Machine(ClaimsPrincipal user,string mode) => mode=="IdentityServer" && user.FindFirst("client_id")?.Value=="aggregator_service" && user.FindFirst("sub") is null || mode=="Keycloak" && user.FindFirst("azp")?.Value=="aggregator_service" && user.FindFirst("preferred_username")?.Value=="service-account-aggregator_service";
    public static bool Allows(ClaimsPrincipal user,string permission,string mode) {
        if(mode=="Development") return true;
        if(user.Identity?.IsAuthenticated!=true) return false;
        if(mode=="Identity") return IsRole(user,"admin",mode) || IsRole(user,"user",mode) && permission is "orders:read" or "orders:create" or "products:read" or "reviews:read" or "reviews:write" or "aggregator:read";
        if(mode=="IdentityServer") {
            var scopes=user.FindAll("scope").SelectMany(x=>ReadScopes(x.Value));
            if(!scopes.Contains(Scope(permission),StringComparer.Ordinal)) return false;
            if(Machine(user,mode)) return permission is "orders:read" or "products:read" or "reviews:read";
            return IsRole(user,"admin",mode) || IsRole(user,"user",mode) && permission is "orders:read" or "orders:create" or "products:read" or "reviews:read" or "reviews:write" or "aggregator:read";
        }
        if(mode!="Keycloak") return false;
        if(Machine(user,mode) && permission is not ("orders:read" or "products:read" or "reviews:read")) return false;
        try {
            using var doc=JsonDocument.Parse(user.FindFirst("authorization")?.Value??"{}");
            foreach(var p in doc.RootElement.GetProperty("permissions").EnumerateArray())
                if(p.GetProperty("rsname").GetString()==Resource(permission) && p.GetProperty("scopes").EnumerateArray().Any(x=>x.GetString()==permission)) return true;
        } catch(Exception e) when(e is JsonException or InvalidOperationException or KeyNotFoundException) { }
        return false;
    }
    private static IEnumerable<string> ReadScopes(string value) {
        if(!value.StartsWith('[')) return value.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        try { return JsonSerializer.Deserialize<string[]>(value)??[]; } catch(JsonException) { return []; }
    }
    public static bool Elevated(ClaimsPrincipal user,IConfiguration c) => Legacy(c) || IsRole(user,"admin",Mode(c)) || Mode(c)=="Keycloak" && IsRole(user,"manager",Mode(c));
    public static long? Customer(ClaimsPrincipal user,IConfiguration c) {
        var issuer=user.FindFirst("iss")?.Value;var sub=user.FindFirst("sub")?.Value;
        if(string.IsNullOrWhiteSpace(issuer)||string.IsNullOrWhiteSpace(sub))return null;
        var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(issuer+"\n"+sub)));
        return long.TryParse(c["Ownership:"+key],out var id)&&id>0?id:null;
    }
    public static bool Owns(ClaimsPrincipal user,IConfiguration c,long customerId,bool allowMachine=false) => Elevated(user,c) || allowMachine && Machine(user,Mode(c)) || Customer(user,c)==customerId;
}
public sealed class PermissionAuthorizationHandler(IConfiguration configuration) : AuthorizationHandler<PermissionRequirement> {
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,PermissionRequirement requirement) {
        if(Security.Allows(context.User,requirement.Permission,Security.Mode(configuration))) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
