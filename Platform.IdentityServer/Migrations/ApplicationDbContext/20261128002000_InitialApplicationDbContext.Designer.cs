using Platform.IdentityServer.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Platform.IdentityServer.Migrations.Application;
[DbContext(typeof(ApplicationDbContext)),Migration("20261128002000_InitialApplicationDbContext")]
public partial class InitialApplicationDbContext {protected override void BuildTargetModel(ModelBuilder b)=>IdentityInitialModel.Build(b);}
internal static class IdentityInitialModel {
 internal static void Build(ModelBuilder b){
  b.HasAnnotation("ProductVersion","8.0.22").HasAnnotation("Relational:MaxIdentifierLength",128);SqlServerModelBuilderExtensions.UseIdentityColumns(b);
  b.Entity("Platform.IdentityServer.Data.ApplicationUser",e=>{
   e.Property<string>("Id").HasColumnType("nvarchar(450)");e.HasKey("Id");
   foreach(var p in new[]{"UserName","NormalizedUserName","Email","NormalizedEmail"})e.Property<string>(p).HasMaxLength(256).HasColumnType("nvarchar(256)");
   foreach(var p in new[]{"PasswordHash","SecurityStamp","ConcurrencyStamp","PhoneNumber"})e.Property<string>(p).HasColumnType("nvarchar(max)");e.Property<string>("ConcurrencyStamp").IsConcurrencyToken();
   foreach(var p in new[]{"EmailConfirmed","PhoneNumberConfirmed","TwoFactorEnabled","LockoutEnabled"})e.Property<bool>(p).HasColumnType("bit");
   e.Property<int>("AccessFailedCount").HasColumnType("int");e.Property<DateTimeOffset?>("LockoutEnd").HasColumnType("datetimeoffset");
   e.HasIndex("NormalizedUserName").IsUnique().HasDatabaseName("UserNameIndex").HasFilter("[NormalizedUserName] IS NOT NULL");e.HasIndex("NormalizedEmail").IsUnique().HasDatabaseName("EmailIndex").HasFilter("[NormalizedEmail] IS NOT NULL");e.ToTable("AspNetUsers");
  });
  b.Entity("Microsoft.AspNetCore.Identity.IdentityRole",e=>{e.Property<string>("Id").HasColumnType("nvarchar(450)");e.HasKey("Id");e.Property<string>("Name").HasMaxLength(256).HasColumnType("nvarchar(256)");e.Property<string>("NormalizedName").HasMaxLength(256).HasColumnType("nvarchar(256)");e.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("nvarchar(max)");e.HasIndex("NormalizedName").IsUnique().HasDatabaseName("RoleNameIndex").HasFilter("[NormalizedName] IS NOT NULL");e.ToTable("AspNetRoles");});
  foreach(var role in new[]{false,true}){var entity=role?"Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>":"Microsoft.AspNetCore.Identity.IdentityUserClaim<string>";var fk=role?"RoleId":"UserId";b.Entity(entity,e=>{e.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").UseIdentityColumn();e.HasKey("Id");e.Property<string>(fk).IsRequired().HasColumnType("nvarchar(450)");e.Property<string>("ClaimType").HasColumnType("nvarchar(max)");e.Property<string>("ClaimValue").HasColumnType("nvarchar(max)");e.HasIndex(fk);e.ToTable(role?"AspNetRoleClaims":"AspNetUserClaims");e.HasOne(role?"Microsoft.AspNetCore.Identity.IdentityRole":"Platform.IdentityServer.Data.ApplicationUser",null).WithMany().HasForeignKey(fk).OnDelete(DeleteBehavior.Cascade).IsRequired();});}
  b.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>",e=>{e.Property<string>("LoginProvider").HasMaxLength(128).HasColumnType("nvarchar(128)");e.Property<string>("ProviderKey").HasMaxLength(128).HasColumnType("nvarchar(128)");e.Property<string>("ProviderDisplayName").HasColumnType("nvarchar(max)");e.Property<string>("UserId").IsRequired().HasColumnType("nvarchar(450)");e.HasKey("LoginProvider","ProviderKey");e.HasIndex("UserId");e.ToTable("AspNetUserLogins");e.HasOne("Platform.IdentityServer.Data.ApplicationUser",null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();});
  b.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>",e=>{e.Property<string>("UserId").HasColumnType("nvarchar(450)");e.Property<string>("RoleId").HasColumnType("nvarchar(450)");e.HasKey("UserId","RoleId");e.HasIndex("RoleId");e.ToTable("AspNetUserRoles");e.HasOne("Platform.IdentityServer.Data.ApplicationUser",null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();e.HasOne("Microsoft.AspNetCore.Identity.IdentityRole",null).WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Cascade).IsRequired();});
  b.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>",e=>{e.Property<string>("UserId").HasColumnType("nvarchar(450)");e.Property<string>("LoginProvider").HasMaxLength(128).HasColumnType("nvarchar(128)");e.Property<string>("Name").HasMaxLength(128).HasColumnType("nvarchar(128)");e.Property<string>("Value").HasColumnType("nvarchar(max)");e.HasKey("UserId","LoginProvider","Name");e.ToTable("AspNetUserTokens");e.HasOne("Platform.IdentityServer.Data.ApplicationUser",null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();});
 }
}
