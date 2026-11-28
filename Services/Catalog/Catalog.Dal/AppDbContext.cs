using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
namespace Catalog.Dal;
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Game> Games => Set<Game>();
    public DbSet<GameDetail> GameDetails => Set<GameDetail>();
    public DbSet<Developer> Developers => Set<Developer>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<GameGenre> GameGenres => Set<GameGenre>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // The shared CLR base is not a mapped hierarchy: each table has its own audit columns.
        modelBuilder.Ignore<AuditedEntity>();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.Entity<Developer>().Navigation(x => x.Games).HasField("_games").UsePropertyAccessMode(PropertyAccessMode.Field);
        modelBuilder.Entity<Publisher>().Navigation(x => x.Games).HasField("_games").UsePropertyAccessMode(PropertyAccessMode.Field);
        modelBuilder.Entity<Genre>().Navigation(x => x.GameGenres).HasField("_gameGenres").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
