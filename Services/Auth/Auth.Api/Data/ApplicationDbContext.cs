using Auth.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace Auth.Api.Data;
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options):IdentityDbContext<ApplicationUser>(options) {
 public DbSet<RefreshToken> RefreshTokens=>Set<RefreshToken>();
 protected override void OnModelCreating(ModelBuilder b){base.OnModelCreating(b);b.Entity<ApplicationUser>().HasIndex(x=>x.NormalizedEmail).IsUnique().HasDatabaseName("EmailIndex");b.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<string>>().Property(x=>x.LoginProvider).HasMaxLength(128);b.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<string>>().Property(x=>x.ProviderKey).HasMaxLength(128);b.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<string>>().Property(x=>x.LoginProvider).HasMaxLength(128);b.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<string>>().Property(x=>x.Name).HasMaxLength(128);b.Entity<RefreshToken>(e=>{e.Property(x=>x.Hash).HasMaxLength(64);e.HasIndex(x=>x.Hash).IsUnique();e.HasIndex(x=>x.FamilyId);e.Property(x=>x.RowVersion).IsRowVersion();e.HasOne(x=>x.User).WithMany().HasForeignKey(x=>x.UserId);});}
}
