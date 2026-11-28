USE GameStoreCatalog;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId=N'20261128000900_GamePublication')
    THROW 51036, 'Apply GamePublication migration before CatalogPricePrecision.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId=N'20261128001000_CatalogPricePrecision')
BEGIN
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
    INSERT dbo.__EFMigrationsHistory(MigrationId,ProductVersion) VALUES(N'20261128001000_CatalogPricePrecision',N'8.0.22');
END;
COMMIT;
GO
