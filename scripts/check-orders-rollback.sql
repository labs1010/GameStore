USE GameStoreOrders_Lab02Test;
GO
SET NOCOUNT ON;
DECLARE @order bigint, @version binary(8), @caught int;
EXECUTE AS USER = 'gs_orders';
BEGIN TRY
    BEGIN TRANSACTION;
    EXEC dbo.usp_CreateOrder 1, 'rollback-proof', @order OUTPUT;
    SELECT @version=RowVersion FROM dbo.Orders WHERE Id=@order;
    EXEC dbo.usp_AddOrderItem @order,@version,'rollback-proof',1,1;
    IF NOT EXISTS (SELECT 1 FROM dbo.OrderItems WHERE OrderId=@order AND GameId=1)
        THROW 51999,'First item was never inserted',1;
    SELECT @version=RowVersion FROM dbo.Orders WHERE Id=@order;
    EXEC dbo.usp_AddOrderItem @order,@version,'rollback-proof',9223372036854775807,1;
    THROW 51999,'Missing game unexpectedly accepted',1;
END TRY
BEGIN CATCH
    SET @caught=ERROR_NUMBER();
    IF XACT_STATE()<>0 ROLLBACK;
END CATCH;
REVERT;
IF @caught<>51010 THROW 51999,'Unexpected error instead of missing game',1;
IF @order IS NULL OR EXISTS (SELECT 1 FROM dbo.Orders WHERE Id=@order)
    OR EXISTS (SELECT 1 FROM dbo.OrderDetails WHERE OrderId=@order)
    OR EXISTS (SELECT 1 FROM dbo.OrderItems WHERE OrderId=@order)
    THROW 51999,'Incomplete rollback',1;
SELECT @order AS RolledBackOrderId, @caught AS ExpectedSqlError,
    (SELECT COUNT(*) FROM dbo.Orders WHERE Id=@order) AS OrdersAfter,
    (SELECT COUNT(*) FROM dbo.OrderDetails WHERE OrderId=@order) AS DetailsAfter,
    (SELECT COUNT(*) FROM dbo.OrderItems WHERE OrderId=@order) AS ItemsAfter;
GO
