USE master;
GO
IF SUSER_ID('gs_orders') IS NULL
    CREATE LOGIN gs_orders WITH PASSWORD='$(OrdersPassword)', DEFAULT_DATABASE=GameStoreOrders;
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
GRANT SELECT, INSERT ON dbo.Customers TO gs_orders;
GRANT UPDATE (FullName, Email, UpdatedAt, UpdatedBy, IsDeleted) ON dbo.Customers TO gs_orders;
GRANT SELECT ON dbo.Orders TO gs_orders;
GRANT SELECT ON dbo.OrderItems TO gs_orders;
GRANT SELECT, INSERT ON dbo.GameSnapshots TO gs_orders;
GRANT UPDATE (Name, Price, SourceVersion, IsDeleted) ON dbo.GameSnapshots TO gs_orders;
GRANT SELECT, INSERT ON dbo.ProcessedEvents TO gs_orders;
GO
