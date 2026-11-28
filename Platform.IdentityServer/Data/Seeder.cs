using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.IdentityServer.Configuration;
namespace Platform.IdentityServer.Data;
public static class Seeder {
 public static async Task Initialize(IServiceProvider sp,IConfiguration c){
  var app=sp.GetRequiredService<ApplicationDbContext>();var config=sp.GetRequiredService<ConfigurationDbContext>();var grants=sp.GetRequiredService<PersistedGrantDbContext>();
  foreach(var db in new DbContext[]{app,config,grants}){if(!db.Database.GetMigrations().Any())throw new InvalidOperationException("Generate EF migrations first");await db.Database.MigrateAsync();}
  foreach(var resource in OAuthConfig.ApiResources)if(!await config.ApiResources.AnyAsync(x=>x.Name==resource.Name))config.ApiResources.Add(resource.ToEntity());
  foreach(var scope in OAuthConfig.ApiScopes)if(!await config.ApiScopes.AnyAsync(x=>x.Name==scope.Name))config.ApiScopes.Add(scope.ToEntity());
  foreach(var resource in OAuthConfig.IdentityResources)if(!await config.IdentityResources.AnyAsync(x=>x.Name==resource.Name))config.IdentityResources.Add(resource.ToEntity());
  foreach(var client in OAuthConfig.Clients(c))if(!await config.Clients.AnyAsync(x=>x.ClientId==client.ClientId))config.Clients.Add(client.ToEntity());
  await config.SaveChangesAsync();
  var roles=sp.GetRequiredService<RoleManager<IdentityRole>>();var users=sp.GetRequiredService<UserManager<ApplicationUser>>();
  foreach(var name in new[]{"Admin","User"}){if(!await roles.RoleExistsAsync(name)&&!(await roles.CreateAsync(new IdentityRole(name))).Succeeded)throw new InvalidOperationException("Role seed failed");var password=c["Lab09:"+name+"Password"];if(!string.IsNullOrWhiteSpace(password)&&await users.FindByNameAsync(name.ToLowerInvariant()) is null){var u=new ApplicationUser{UserName=name.ToLowerInvariant(),Email=name.ToLowerInvariant()+"@example.test",EmailConfirmed=true};if(!(await users.CreateAsync(u,password)).Succeeded||!(await users.AddToRoleAsync(u,name)).Succeeded)throw new InvalidOperationException("User seed failed");}}
 }
}
