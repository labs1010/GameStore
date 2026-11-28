using Auth.Api.Models;
using Auth.Api.Data;
using Platform.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
namespace Auth.Api.Services;
public interface IJwtTokenService {
 Task<string> GenerateAccessToken(ApplicationUser user); string GenerateRefreshToken(); ClaimsPrincipal ValidateToken(string token);
}
public sealed class JwtTokenService(IConfiguration configuration,UserManager<ApplicationUser> users):IJwtTokenService {
 public async Task<string> GenerateAccessToken(ApplicationUser user){
  var p=Security.IdentityParameters(configuration);var claims=new List<Claim>{new("sub",user.Id),new("userId",user.Id),new("unique_name",user.UserName!),new("jti",Guid.NewGuid().ToString())};
  claims.AddRange((await users.GetRolesAsync(user)).Select(x=>new Claim("role",x)));
  return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(p.ValidIssuer,p.ValidAudience,claims,DateTime.UtcNow,DateTime.UtcNow.AddMinutes(15),new SigningCredentials(p.IssuerSigningKey,SecurityAlgorithms.HmacSha256)));
 }
 public string GenerateRefreshToken()=>Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));
 public ClaimsPrincipal ValidateToken(string token)=>new JwtSecurityTokenHandler{MapInboundClaims=false}.ValidateToken(token,Security.IdentityParameters(configuration),out _);
}
public sealed class RefreshSessions(ApplicationDbContext db,IJwtTokenService jwt) {
 public static string Hash(string token)=>Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
 public async Task<string> Create(string userId,Guid family,CancellationToken ct){var raw=jwt.GenerateRefreshToken();db.RefreshTokens.Add(new(){Hash=Hash(raw),UserId=userId,FamilyId=family,CreatedAt=DateTimeOffset.UtcNow,ExpiresAt=DateTimeOffset.UtcNow.AddDays(7)});await db.SaveChangesAsync(ct);return raw;}
 // UPDLOCK serializes concurrent consumers; HOLDLOCK protects the token row until commit.
 public async Task<(ApplicationUser User,string Raw)?> Rotate(string raw,CancellationToken ct){
  await using var tx=await db.Database.BeginTransactionAsync(ct);
  var hash=Hash(raw);
  var row=await db.RefreshTokens.FromSqlInterpolated($"SELECT * FROM dbo.RefreshTokens WITH (UPDLOCK,HOLDLOCK) WHERE [Hash]={hash}").SingleOrDefaultAsync(ct);
  if(row is null) return null;
  if(row.RevokedAt!=null){await db.RefreshTokens.Where(x=>x.FamilyId==row.FamilyId && x.RevokedAt==null).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.RevokedAt,DateTimeOffset.UtcNow),ct);await tx.CommitAsync(ct);return null;}
  if(row.ExpiresAt<=DateTimeOffset.UtcNow) return null;
  var user=await db.Users.FindAsync([row.UserId],ct);
  if(user is null || !user.EmailConfirmed || user.LockoutEnd>DateTimeOffset.UtcNow)return null;
  row.RevokedAt=DateTimeOffset.UtcNow;var replacement=await Create(row.UserId,row.FamilyId,ct);await tx.CommitAsync(ct);return (user,replacement);
 }
 public Task<int> RevokeAll(string userId,CancellationToken ct)=>db.RefreshTokens.Where(x=>x.UserId==userId&&x.RevokedAt==null).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.RevokedAt,DateTimeOffset.UtcNow),ct);
 public async Task Revoke(string userId,string raw,CancellationToken ct){var hash=Hash(raw);var row=await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(x=>x.Hash==hash&&x.UserId==userId,ct);if(row!=null)await db.RefreshTokens.Where(x=>x.FamilyId==row.FamilyId&&x.UserId==userId&&x.RevokedAt==null).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.RevokedAt,DateTimeOffset.UtcNow),ct);}
}
