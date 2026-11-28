using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Catalog.Dal.Migrations;

[DbContext(typeof(AppDbContext)), Migration("20261128001000_CatalogPricePrecision")]
public sealed class CatalogPricePrecision : Migration
{
    protected override void Up(MigrationBuilder b) => b.Sql("""
        IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Games') AND name='Price' AND precision=12 AND scale=2)
        BEGIN
            DROP INDEX IX_Games_Name ON dbo.Games;
            ALTER TABLE dbo.Games DROP CONSTRAINT CK_Games_Price;
            ALTER TABLE dbo.Games ALTER COLUMN Price decimal(18,2) NOT NULL;
            ALTER TABLE dbo.Games WITH CHECK ADD CONSTRAINT CK_Games_Price CHECK (Price > 0);
            CREATE INDEX IX_Games_Name ON dbo.Games (Name, Id) INCLUDE (Price) WHERE IsDeleted = 0;
        END;
        IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Games') AND name='Price' AND precision=18 AND scale=2)
            THROW 51037, 'Unexpected Catalog price schema.', 1;
        """);
    protected override void Down(MigrationBuilder b) => b.Sql("""
        IF EXISTS (SELECT 1 FROM dbo.Games WHERE Price > 9999999999.99)
            THROW 51035, 'Price exceeds the previous precision; downgrade stopped.', 1;
        DROP INDEX IX_Games_Name ON dbo.Games;
        ALTER TABLE dbo.Games DROP CONSTRAINT CK_Games_Price;
            ALTER TABLE dbo.Games ALTER COLUMN Price decimal(12,2) NOT NULL;
            ALTER TABLE dbo.Games WITH CHECK ADD CONSTRAINT CK_Games_Price CHECK (Price > 0);
        CREATE INDEX IX_Games_Name ON dbo.Games (Name, Id) INCLUDE (Price) WHERE IsDeleted = 0;
        """);
    protected override void BuildTargetModel(ModelBuilder b)
    {
        InitialCreateModel.Build(b);
        b.Entity("Catalog.Domain.Game").Property<bool>("IsPublished").HasColumnType("bit").HasDefaultValue(true).ValueGeneratedNever();
        b.Entity("Catalog.Domain.Game").Property<decimal>("Price").HasColumnType("decimal(18,2)");
    }
}
