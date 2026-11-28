using Microsoft.AspNetCore.Identity;
namespace Auth.Api.Models;
public sealed class ApplicationUser:IdentityUser { }
public sealed class RefreshToken {
 public long Id {get;set;} public string Hash {get;set;}=""; public string UserId {get;set;}="";
 public ApplicationUser User {get;set;}=null!; public Guid FamilyId {get;set;}
 public DateTimeOffset CreatedAt {get;set;} public DateTimeOffset ExpiresAt {get;set;} public DateTimeOffset? RevokedAt {get;set;}
 public byte[] RowVersion {get;set;}=[];
}
