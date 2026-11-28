using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.IdentityServer.Configuration;
namespace Platform.IdentityServer.Data;
public static class Seeder {
 public static async Task Initialize(IServiceProvider sp,IConfiguration c){
  var app=sp.GetRequiredService<ApplicationDbContext>();var config=sp.GetRequiredService<ConfigurationDbContext>();var grants=sp.GetRequiredService<PersistedGrantDbContext>();
  var contexts = new DbContext[]{app,config,grants};
  foreach(var db in contexts) if(!db.Database.GetMigrations().Any()) throw new InvalidOperationException($"Missing EF migrations for {db.GetType().Name}. Run Initialize-Lab09Migrations.ps1 before startup.");
  foreach(var db in contexts) await db.Database.MigrateAsync();
  foreach(var resource in OAuthConfig.ApiResources){
   var existing=await config.ApiResources.Include(x=>x.Scopes).SingleOrDefaultAsync(x=>x.Name==resource.Name);
   if(existing is null)config.ApiResources.Add(resource.ToEntity());
   else foreach(var scope in resource.ToEntity().Scopes.Where(s=>!existing.Scopes.Any(x=>x.Scope==s.Scope)))existing.Scopes.Add(scope);
  }
  foreach(var scope in OAuthConfig.ApiScopes)if(!await config.ApiScopes.AnyAsync(x=>x.Name==scope.Name))config.ApiScopes.Add(scope.ToEntity());
  foreach(var resource in OAuthConfig.IdentityResources)if(!await config.IdentityResources.AnyAsync(x=>x.Name==resource.Name))config.IdentityResources.Add(resource.ToEntity());
  foreach(var client in OAuthConfig.Clients(c)){
   var existing=await config.Clients.Include(x=>x.AllowedScopes).SingleOrDefaultAsync(x=>x.ClientId==client.ClientId);
   if(existing is null)config.Clients.Add(client.ToEntity());
   else {
    var desired=client.ToEntity().AllowedScopes;
    // Update only the managed scope allow-list, retaining secrets and other existing settings.
    config.RemoveRange(existing.AllowedScopes.Where(s=>!desired.Any(x=>x.Scope==s.Scope)).ToArray());
    foreach(var scope in desired.Where(s=>!existing.AllowedScopes.Any(x=>x.Scope==s.Scope)))existing.AllowedScopes.Add(scope);
   }
  }
  await config.SaveChangesAsync();
  var roles=sp.GetRequiredService<RoleManager<IdentityRole>>();var users=sp.GetRequiredService<UserManager<ApplicationUser>>();
  foreach(var name in new[]{"Admin","User"}){if(!await roles.RoleExistsAsync(name)&&!(await roles.CreateAsync(new IdentityRole(name))).Succeeded)throw new InvalidOperationException("Role seed failed");var password=c["Lab09:"+name+"Password"];if(!string.IsNullOrWhiteSpace(password)&&await users.FindByNameAsync(name.ToLowerInvariant()) is null){var u=new ApplicationUser{UserName=name.ToLowerInvariant(),Email=name.ToLowerInvariant()+"@example.test",EmailConfirmed=true};if(!(await users.CreateAsync(u,password)).Succeeded||!(await users.AddToRoleAsync(u,name)).Succeeded)throw new InvalidOperationException("User seed failed");}}
 }
}
