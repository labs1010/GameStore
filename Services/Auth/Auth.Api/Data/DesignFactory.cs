using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace Auth.Api.Data;
public sealed class DesignFactory:IDesignTimeDbContextFactory<ApplicationDbContext>{public ApplicationDbContext CreateDbContext(string[] args)=>new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer("Server=localhost;Database=IdentityDb;Integrated Security=True;TrustServerCertificate=True").Options);}
