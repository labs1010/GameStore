using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace Platform.IdentityServer.Data;
public sealed class ApplicationUser:IdentityUser { }
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options):IdentityDbContext<ApplicationUser>(options) {
 protected override void OnModelCreating(ModelBuilder b) {
  base.OnModelCreating(b);
  b.Entity<ApplicationUser>().HasIndex(x=>x.NormalizedEmail).IsUnique().HasDatabaseName("EmailIndex");
  b.Entity<IdentityUserLogin<string>>().Property(x=>x.LoginProvider).HasMaxLength(128);
  b.Entity<IdentityUserLogin<string>>().Property(x=>x.ProviderKey).HasMaxLength(128);
  b.Entity<IdentityUserToken<string>>().Property(x=>x.LoginProvider).HasMaxLength(128);
  b.Entity<IdentityUserToken<string>>().Property(x=>x.Name).HasMaxLength(128);
 }
}
