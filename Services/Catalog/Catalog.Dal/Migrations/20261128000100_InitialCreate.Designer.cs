using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Catalog.Dal.Migrations;
[DbContext(typeof(AppDbContext))]
[Migration("20261128000100_InitialCreate")]
public partial class InitialCreate
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => InitialCreateModel.Build(modelBuilder);
}
internal static class InitialCreateModel
{
    internal static void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.22").HasAnnotation("Relational:MaxIdentifierLength",128);
        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);
        modelBuilder.Entity("Catalog.Domain.Game", b => {
            b.Property<long>("Id").ValueGeneratedOnAdd().HasColumnType("bigint");
            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<long>("Id"));
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            b.Property<DateTime>("CreatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<string>("CreatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<string>("UpdatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<bool>("IsDeleted").ValueGeneratedOnAdd().HasColumnType("bit").HasDefaultValue(false);
            b.Property<byte[]>("RowVersion").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.Property<string>("Sku").IsRequired().HasMaxLength(50).HasColumnType("nvarchar(50)");
            b.Property<decimal>("Price").HasColumnType("decimal(12,2)");
            b.Property<long>("DeveloperId").HasColumnType("bigint");
            b.Property<long>("PublisherId").HasColumnType("bigint");
            b.HasIndex("Sku").IsUnique().HasDatabaseName("IX_Games_Sku");
            b.HasIndex("Name", "Id").HasDatabaseName("IX_Games_Name").HasFilter("[IsDeleted] = 0").IncludeProperties("Price");
            b.HasIndex("DeveloperId", "Id").HasDatabaseName("IX_Games_Developer");
            b.HasIndex("PublisherId", "Id").HasDatabaseName("IX_Games_Publisher");
            b.ToTable("Games", t => t.HasCheckConstraint("CK_Games_Price", "[Price] > 0"));
        });
        modelBuilder.Entity("Catalog.Domain.Developer", b => {
            b.Property<long>("Id").ValueGeneratedOnAdd().HasColumnType("bigint");
            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<long>("Id"));
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            b.Property<DateTime>("CreatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<string>("CreatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<string>("UpdatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<bool>("IsDeleted").ValueGeneratedOnAdd().HasColumnType("bit").HasDefaultValue(false);
            b.Property<byte[]>("RowVersion").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("Name").IsUnique();
            b.ToTable("Developers");
            b.HasData(new { Id = 1L, Name = "North Studio", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false }, new { Id = 2L, Name = "Copper Fox", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false }, new { Id = 3L, Name = "Blue Lake", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false });
        });
        modelBuilder.Entity("Catalog.Domain.Publisher", b => {
            b.Property<long>("Id").ValueGeneratedOnAdd().HasColumnType("bigint");
            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<long>("Id"));
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            b.Property<DateTime>("CreatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<string>("CreatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<string>("UpdatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<bool>("IsDeleted").ValueGeneratedOnAdd().HasColumnType("bit").HasDefaultValue(false);
            b.Property<byte[]>("RowVersion").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("Name").IsUnique();
            b.ToTable("Publishers");
            b.HasData(new { Id = 1L, Name = "Vale Works", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false }, new { Id = 2L, Name = "Harbor Press", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false });
        });
        modelBuilder.Entity("Catalog.Domain.Genre", b => {
            b.Property<long>("Id").ValueGeneratedOnAdd().HasColumnType("bigint");
            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<long>("Id"));
            b.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            b.Property<DateTime>("CreatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<DateTime>("UpdatedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.Property<string>("CreatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<string>("UpdatedBy").IsRequired().ValueGeneratedOnAdd().HasMaxLength(100).HasColumnType("nvarchar(100)").HasDefaultValueSql("SUSER_SNAME()");
            b.Property<bool>("IsDeleted").ValueGeneratedOnAdd().HasColumnType("bit").HasDefaultValue(false);
            b.Property<byte[]>("RowVersion").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnType("rowversion");
            b.HasKey("Id");
            b.HasIndex("Name").IsUnique();
            b.ToTable("Genres");
            b.HasData(new { Id = 1L, Name = "RPG", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false }, new { Id = 2L, Name = "Strategy", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false }, new { Id = 3L, Name = "Adventure", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false }, new { Id = 4L, Name = "Simulation", CreatedAt = new DateTime(2025,1,1), UpdatedAt = new DateTime(2025,1,1), CreatedBy = "seed", UpdatedBy = "seed", IsDeleted = false });
        });
        modelBuilder.Entity("Catalog.Domain.GameDetail", b => {
            b.Property<long>("GameId").HasColumnType("bigint");
            b.Property<string>("Description").IsRequired().HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            b.Property<DateOnly>("ReleaseDate").HasColumnType("date");
            b.HasKey("GameId");
            b.ToTable("GameDetails");
        });
        modelBuilder.Entity("Catalog.Domain.GameGenre", b => {
            b.Property<long>("GameId").HasColumnType("bigint");
            b.Property<long>("GenreId").HasColumnType("bigint");
            b.Property<DateTime>("AddedAt").ValueGeneratedOnAdd().HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
            b.HasKey("GameId","GenreId");
            b.HasIndex("GenreId","GameId").HasDatabaseName("IX_GameGenres_Genre");
            b.ToTable("GameGenres");
        });
        modelBuilder.Entity("Catalog.Domain.Game", b => {
            b.HasOne("Catalog.Domain.Developer", "Developer").WithMany("Games").HasForeignKey("DeveloperId").OnDelete(DeleteBehavior.NoAction).IsRequired();
            b.HasOne("Catalog.Domain.Publisher", "Publisher").WithMany("Games").HasForeignKey("PublisherId").OnDelete(DeleteBehavior.NoAction).IsRequired();
        });
        modelBuilder.Entity("Catalog.Domain.GameDetail", b => {
            b.HasOne("Catalog.Domain.Game", null).WithOne("GameDetail").HasForeignKey("Catalog.Domain.GameDetail", "GameId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        modelBuilder.Entity("Catalog.Domain.GameGenre", b => {
            b.HasOne("Catalog.Domain.Game", "Game").WithMany("GameGenres").HasForeignKey("GameId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("Catalog.Domain.Genre", "Genre").WithMany("GameGenres").HasForeignKey("GenreId").OnDelete(DeleteBehavior.NoAction).IsRequired();
        });
    }
}
