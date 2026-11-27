USE master;
GO
IF SUSER_ID('gs_orders') IS NULL
    CREATE LOGIN gs_orders WITH PASSWORD='$(OrdersPassword)', DEFAULT_DATABASE=GameStoreOrders;
IF SUSER_ID('gs_catalog') IS NULL
    CREATE LOGIN gs_catalog WITH PASSWORD='$(CatalogPassword)', DEFAULT_DATABASE=GameStoreCatalog;
GO
USE GameStoreOrders;
GO
IF USER_ID('gs_orders') IS NULL CREATE USER gs_orders FOR LOGIN gs_orders;
GRANT EXECUTE ON dbo.usp_CreateOrder TO gs_orders;
GRANT EXECUTE ON dbo.usp_GetOrder TO gs_orders;
GRANT EXECUTE ON dbo.usp_UpdateOrder TO gs_orders;
GRANT EXECUTE ON dbo.usp_SoftDeleteOrder TO gs_orders;
GRANT EXECUTE ON dbo.usp_AddOrderItem TO gs_orders;
GRANT EXECUTE ON dbo.usp_ChangeOrderStatus TO gs_orders;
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
