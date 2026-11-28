USE GameStoreCatalog;
GO
-- Тимчасова таблиця зберігає відбиток між пакетами sqlcmd.
CREATE TABLE #SeedDigest(Digest varbinary(32) NOT NULL);
INSERT #SeedDigest SELECT HASHBYTES('SHA2_256', COALESCE((SELECT * FROM dbo.Developers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Publishers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Genres ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Games ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.GameDetails ORDER BY GameId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.GameGenres ORDER BY GameId,GenreId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]'));
GO
:r scripts/catalog-seed-compat.sql
IF (SELECT Digest FROM #SeedDigest) <> HASHBYTES('SHA2_256', COALESCE((SELECT * FROM dbo.Developers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Publishers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Genres ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Games ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.GameDetails ORDER BY GameId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.GameGenres ORDER BY GameId,GenreId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]'))
    THROW 51999, 'Second seed changed data.', 1;
DROP TABLE #SeedDigest;
SELECT * FROM sys.foreign_keys;
GO
SET XACT_ABORT OFF;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @id bigint, @rv binary(8);
    INSERT dbo.Games(Name,Sku,Price,DeveloperId,PublisherId) VALUES ('QA sample',CONCAT('QA-',NEWID()),20,1,1);
    SET @id=SCOPE_IDENTITY();
    INSERT dbo.GameDetails VALUES (@id,N'Опис','20250101');
    INSERT dbo.GameGenres(GameId,GenreId) VALUES (@id,1),(@id,2);
    SELECT @rv=RowVersion FROM dbo.Games WHERE Id=@id;
    UPDATE dbo.Games SET Price=25,UpdatedAt=SYSUTCDATETIME(),UpdatedBy='qa' WHERE Id=@id AND RowVersion=@rv;
    IF @@ROWCOUNT<>1 THROW 51999, 'Update failed.', 1;
    UPDATE dbo.Games SET Price=30 WHERE Id=@id AND RowVersion=@rv;
    IF @@ROWCOUNT<>0 THROW 51999, 'Stale write allowed.', 1;
    SELECT g.Name,g.Price FROM dbo.Games g JOIN dbo.GameGenres gg ON gg.GameId=g.Id
    WHERE g.Name LIKE 'QA%' AND g.Id=@id AND gg.GenreId=1 AND g.IsDeleted=0
    ORDER BY g.Name,g.Id OFFSET 0 ROWS FETCH NEXT 1 ROWS ONLY;
    IF @@ROWCOUNT<>1 THROW 51999, 'Catalog page missing.', 1;
BEGIN TRY
    UPDATE dbo.Games SET Price=0 WHERE Id=@id;
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (547) THROW;
END CATCH;
BEGIN TRY
    UPDATE dbo.Games SET DeveloperId=-1 WHERE Id=@id;
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (547) THROW;
END CATCH;
BEGIN TRY
    INSERT dbo.GameGenres(GameId,GenreId) VALUES (@id,1);
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2627,2601) THROW;
END CATCH;
BEGIN TRY
    INSERT dbo.GameDetails VALUES (@id,N'X','20250101');
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2627,2601) THROW;
END CATCH;
BEGIN TRY
    INSERT dbo.Genres(Name) SELECT Name FROM dbo.Genres WHERE Id=1;
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2601,2627) THROW;
END CATCH;
IF (SELECT COUNT(*) FROM dbo.GameGenres WHERE GameId=@id AND AddedAt IS NOT NULL)<>2 OR (SELECT COUNT(*) FROM dbo.Games WHERE DeveloperId=1)<2 THROW 51999, 'Relationships missing', 1;
IF (SELECT COUNT(*) FROM sys.indexes WHERE name IN ('IX_Games_Name','IX_Games_Developer','IX_Games_Publisher','IX_GameGenres_Genre'))<>4 THROW 51999, 'Index missing', 1;
UPDATE dbo.Games SET IsDeleted=1, UpdatedAt=SYSUTCDATETIME(), UpdatedBy='qa' WHERE Id=@id;
IF EXISTS (SELECT 1 FROM dbo.Games WHERE IsDeleted=0 AND Id=@id) THROW 51999, 'Soft delete failed.', 1;
DELETE dbo.Games WHERE Id=@id;
IF EXISTS (SELECT 1 FROM dbo.GameDetails WHERE GameId=@id) OR EXISTS (SELECT 1 FROM dbo.GameGenres WHERE GameId=@id)
    THROW 51999, 'Dependent rows remain.', 1;
ROLLBACK;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
PRINT 'PASS Catalog';
GO
