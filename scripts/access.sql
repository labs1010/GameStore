:r scripts/orders-access.sql
USE master;
GO
IF SUSER_ID('gs_catalog') IS NULL
    CREATE LOGIN gs_catalog WITH PASSWORD='$(CatalogPassword)', DEFAULT_DATABASE=GameStoreCatalog;
GO
USE GameStoreCatalog;
GO
IF USER_ID('gs_catalog') IS NULL CREATE USER gs_catalog FOR LOGIN gs_catalog;
GRANT SELECT, INSERT, UPDATE ON dbo.Games TO gs_catalog;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.GameDetails TO gs_catalog;
GRANT SELECT, INSERT, UPDATE ON dbo.Developers TO gs_catalog;
GRANT SELECT, INSERT, UPDATE ON dbo.Publishers TO gs_catalog;
GRANT SELECT, INSERT, UPDATE ON dbo.Genres TO gs_catalog;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.GameGenres TO gs_catalog;
GO
