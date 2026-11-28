using Auth.Api.Data;
using Auth.Api.Models;
using Auth.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Platform.Security;
using Platform.ServiceDefaults;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.DataProtection;
var builder=WebApplication.CreateBuilder(args.Where(a => a != "--design-only").ToArray());
builder.AddServiceDefaults();
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(builder.Configuration.GetConnectionString("IdentityDb")??throw new InvalidOperationException("IdentityDb missing")));
builder.Services.AddIdentity<ApplicationUser,IdentityRole>(o=>{o.Password.RequiredLength=8;o.Lockout.MaxFailedAccessAttempts=5;o.User.RequireUniqueEmail=true;o.SignIn.RequireConfirmedEmail=true;}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
builder.Services.AddHealthChecks().AddCheck<AuthDbReadiness>("identity-db", HealthStatus.Unhealthy, tags: new[]{"ready","startup"}, timeout: TimeSpan.FromSeconds(5));
if(builder.Configuration["Lab10:DataProtectionPath"] is { Length: > 0 } keyPath)
 builder.Services.AddDataProtection().SetApplicationName("GameStore.Auth").PersistKeysToFileSystem(new DirectoryInfo(keyPath));
builder.Services.Configure<DataProtectionTokenProviderOptions>(o=>o.TokenLifespan=TimeSpan.FromHours(1));
builder.Services.AddAuthentication(o=>{o.DefaultAuthenticateScheme=JwtBearerDefaults.AuthenticationScheme;o.DefaultChallengeScheme=JwtBearerDefaults.AuthenticationScheme;o.DefaultForbidScheme=JwtBearerDefaults.AuthenticationScheme;}).AddJwtBearer(o=>{o.MapInboundClaims=false;o.TokenValidationParameters=Security.IdentityParameters(builder.Configuration);});
builder.Services.AddAuthorization();builder.Services.AddControllers();builder.Services.AddScoped<IJwtTokenService,JwtTokenService>();builder.Services.AddScoped<RefreshSessions>();builder.Services.AddSingleton<EmailService>();
var app=builder.Build();
if(args.Contains("--design-only"))return;
if(!app.Environment.IsDevelopment())throw new InvalidOperationException("Configure real email delivery and HTTPS before production use");
using(var scope=app.Services.CreateScope()){
 var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();if(!db.Database.GetMigrations().Any())throw new InvalidOperationException("Generate EF migrations using scripts/Initialize-Lab09Migrations.ps1");await db.Database.MigrateAsync();
 var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();foreach(var role in new[]{"User","Admin"})if(!await roles.RoleExistsAsync(role)){var result=await roles.CreateAsync(new IdentityRole(role));if(!result.Succeeded)throw new InvalidOperationException("Role seed failed");}
 var users=scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();var password=app.Configuration["Lab09:AdminPassword"];if(!string.IsNullOrEmpty(password)&&await users.FindByNameAsync("admin") is null){var u=new ApplicationUser{UserName="admin",Email="admin@example.test",EmailConfirmed=true};if(!(await users.CreateAsync(u,password)).Succeeded||!(await users.AddToRoleAsync(u,"Admin")).Succeeded)throw new InvalidOperationException("Admin seed failed");}
}
app.UseAuthentication();app.UseAuthorization();app.MapControllers();app.MapDefaultEndpoints();app.Run();

public sealed class AuthDbReadiness(IServiceScopeFactory scopes):IHealthCheck
{
 public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,CancellationToken ct=default)
 {
  await using var scope=scopes.CreateAsyncScope();
  var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
  return await db.Database.CanConnectAsync(ct)?HealthCheckResult.Healthy():HealthCheckResult.Unhealthy("Identity DB unavailable");
 }
}
