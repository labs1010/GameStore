using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Catalog.Dal.Configurations;
public sealed class GameGenreConfiguration : IEntityTypeConfiguration<GameGenre>
{
    public void Configure(EntityTypeBuilder<GameGenre> b)
    {
        b.ToTable("GameGenres"); b.HasKey(x => new { x.GameId, x.GenreId });
        b.Property(x => x.AddedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasOne(x => x.Game).WithMany(x => x.GameGenres).HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Genre).WithMany(x => x.GameGenres).HasForeignKey(x => x.GenreId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.GenreId, x.GameId }).HasDatabaseName("IX_GameGenres_Genre");
        b.HasQueryFilter(x => !x.Game.IsDeleted);
    }
}
