using Platform.IdentityServer.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.ServiceDefaults;
var builder=WebApplication.CreateBuilder(args.Where(a => a != "--design-only").ToArray());
builder.AddServiceDefaults();
var connection=builder.Configuration.GetConnectionString("IdentityServerDb")??throw new InvalidOperationException("IdentityServerDb missing");
var assembly=typeof(ApplicationDbContext).Assembly.GetName().Name;
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(connection));
builder.Services.AddIdentity<ApplicationUser,IdentityRole>(o=>{o.Password.RequiredLength=8;o.Lockout.MaxFailedAccessAttempts=5;o.User.RequireUniqueEmail=true;o.SignIn.RequireConfirmedEmail=true;o.ClaimsIdentity.RoleClaimType="role";}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
builder.Services.AddIdentityServer(o=>{o.UserInteraction.LoginUrl="/account/login";o.UserInteraction.LogoutUrl="/account/logout";o.UserInteraction.ConsentUrl="/consent";o.IssuerUri=builder.Configuration["Authentication:Authority"]??"https://localhost:5091";o.KeyManagement.Enabled=false;})
 .AddAspNetIdentity<ApplicationUser>().AddConfigurationStore(o=>o.ConfigureDbContext=b=>b.UseSqlServer(connection,s=>s.MigrationsAssembly(assembly)))
 .AddOperationalStore(o=>{o.ConfigureDbContext=b=>b.UseSqlServer(connection,s=>s.MigrationsAssembly(assembly));o.EnableTokenCleanup=true;})
 .AddDeveloperSigningCredential().AddCustomTokenRequestValidator<Platform.IdentityServer.Configuration.RoleScopeValidator>();
builder.Services.ConfigureApplicationCookie(o=>o.LoginPath="/account/login");
builder.Services.AddControllersWithViews();
var app=builder.Build();
if(!app.Environment.IsDevelopment())throw new InvalidOperationException("Development signing credentials; production license and keys required");
if(args.Contains("--design-only"))return;
using(var scope=app.Services.CreateScope())await Seeder.Initialize(scope.ServiceProvider,app.Configuration);
app.UseStaticFiles();app.UseRouting();app.UseIdentityServer();app.UseAuthorization();app.MapDefaultControllerRoute();app.MapDefaultEndpoints();app.Run();
