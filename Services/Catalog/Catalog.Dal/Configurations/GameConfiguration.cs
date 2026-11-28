using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Catalog.Dal.Configurations;
public sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> b)
    {
        b.ToTable("Games", t => t.HasCheckConstraint("CK_Games_Price", "[Price] > 0"));
        AuditConfiguration.Configure(b);
        b.Property(x=>x.IsPublished).HasDefaultValue(true).ValueGeneratedNever();
        b.Property(x => x.Name).IsRequired().HasMaxLength(150);
        b.Property(x => x.Sku).IsRequired().HasMaxLength(50);
        b.Property(x => x.Price).HasColumnType("decimal(18,2)");
        b.HasIndex(x => x.Sku).IsUnique().HasDatabaseName("IX_Games_Sku");
        b.HasIndex(x => new { x.Name, x.Id }).HasDatabaseName("IX_Games_Name").IncludeProperties(x => x.Price).HasFilter("[IsDeleted] = 0");
        b.HasIndex(x => new { x.DeveloperId, x.Id }).HasDatabaseName("IX_Games_Developer");
        b.HasIndex(x => new { x.PublisherId, x.Id }).HasDatabaseName("IX_Games_Publisher");
        b.HasOne(x => x.Developer).WithMany(x => x.Games).HasForeignKey(x => x.DeveloperId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Publisher).WithMany(x => x.Games).HasForeignKey(x => x.PublisherId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.GameDetail).WithOne().HasForeignKey<GameDetail>(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.GameGenres).WithOne(x => x.Game).HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.GameGenres).HasField("_gameGenres").UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}
