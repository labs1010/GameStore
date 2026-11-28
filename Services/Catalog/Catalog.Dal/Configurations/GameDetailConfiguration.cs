using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Catalog.Dal.Configurations;
public sealed class GameDetailConfiguration : IEntityTypeConfiguration<GameDetail>
{
    public void Configure(EntityTypeBuilder<GameDetail> b)
    {
        b.ToTable("GameDetails"); b.HasKey(x => x.GameId); b.Property(x => x.GameId).ValueGeneratedNever();
        b.Property(x => x.Description).IsRequired().HasMaxLength(1000); b.Property(x => x.ReleaseDate).HasColumnType("date");
    }
}
