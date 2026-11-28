using Microsoft.EntityFrameworkCore;
namespace Catalog.Dal.Seeding;
public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("""
        SET IDENTITY_INSERT dbo.Games ON;
        INSERT dbo.Games (Id, Name, Sku, Price, DeveloperId, PublisherId)
        SELECT v.Id, v.Name, CONCAT('GS-',v.Id), v.Price, v.DeveloperId, v.PublisherId
        FROM (VALUES
                (1, N'Ashen Vale', 5, 1, 1),
                (2, N'Copper Sky', 10, 2, 2),
                (3, N'Moon Harbor', 15, 3, 1),
                (4, N'Paper Kingdom', 20, 1, 2),
                (5, N'Northbound', 25, 2, 1),
                (6, N'Echo Circuit', 30, 3, 2),
                (7, N'Glass Orchard', 35, 1, 1),
                (8, N'Iron Roads', 40, 2, 2),
                (9, N'Distant Tide', 45, 3, 1),
                (10, N'Lantern Keep', 50, 1, 2)
        ) AS v(Id, Name, Price, DeveloperId, PublisherId)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Games AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.Id = v.Id);
        SET IDENTITY_INSERT dbo.Games OFF;

        INSERT dbo.GameDetails (GameId, Description, ReleaseDate)
        SELECT v.GameId, v.Description, v.ReleaseDate
        FROM (VALUES
                (1, N'Світ гри Ashen Vale', N'2025-01-01'),
                (2, N'Світ гри Copper Sky', N'2025-02-01'),
                (3, N'Світ гри Moon Harbor', N'2025-03-01'),
                (4, N'Світ гри Paper Kingdom', N'2025-04-01'),
                (5, N'Світ гри Northbound', N'2025-05-01'),
                (6, N'Світ гри Echo Circuit', N'2025-06-01'),
                (7, N'Світ гри Glass Orchard', N'2025-07-01'),
                (8, N'Світ гри Iron Roads', N'2025-08-01'),
                (9, N'Світ гри Distant Tide', N'2025-09-01'),
                (10, N'Світ гри Lantern Keep', N'2025-10-01')
        ) AS v(GameId, Description, ReleaseDate)
        WHERE EXISTS (SELECT 1 FROM dbo.Games g WHERE g.Id=v.GameId AND g.IsDeleted=0 AND g.Sku=CONCAT('GS-',v.GameId) AND g.UpdatedBy<>'catalog') AND NOT EXISTS (SELECT 1 FROM dbo.GameDetails AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.GameId = v.GameId);

        INSERT dbo.GameGenres (GameId, GenreId)
        SELECT v.GameId, v.GenreId
        FROM (VALUES
                (1, 1),
                (2, 2),
                (3, 3),
                (4, 4),
                (5, 1),
                (6, 2),
                (7, 3),
                (8, 4),
                (9, 1),
                (10, 2),
                (1, 3),
                (2, 4)
        ) AS v(GameId, GenreId)
        WHERE EXISTS (SELECT 1 FROM dbo.Games g WHERE g.Id=v.GameId AND g.IsDeleted=0 AND g.Sku=CONCAT('GS-',v.GameId) AND g.UpdatedBy<>'catalog') AND NOT EXISTS (SELECT 1 FROM dbo.GameGenres AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.GameId = v.GameId AND t.GenreId = v.GenreId);
        """, ct);
        await transaction.CommitAsync(ct);
    }
}
