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
    IF @@TRANCOUNT <> 1 OR XACT_STATE() <> 1
        THROW 51999,'Procedure did not preserve the caller transaction',1;
    SELECT @order AS OrderInsideTransaction, @@TRANCOUNT AS TransactionDepth,
        (SELECT COUNT(*) FROM dbo.OrderItems WHERE OrderId=@order) AS ItemsBeforeFailure;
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
-- Окрема перевірка історичного знімка у тестовій БД.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @id bigint, @rv binary(8);
    EXEC dbo.usp_CreateOrder 1, 'snapshot-proof', @id OUTPUT;
    SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
    EXEC dbo.usp_AddOrderItem @id,@rv,'snapshot-proof',1,1;
    UPDATE dbo.GameSnapshots SET Name=N'QA changed projection', Price=Price+1 WHERE GameId=1;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.OrderItems i JOIN dbo.GameSnapshots g ON g.GameId=i.GameId
        WHERE i.OrderId=@id AND i.GameName<>g.Name AND i.UnitPrice=g.Price-1)
        THROW 51999,'Historical snapshot changed with the projection',1;
    SELECT i.GameName, i.UnitPrice, g.Name AS CurrentName, g.Price AS CurrentPrice
    FROM dbo.OrderItems i JOIN dbo.GameSnapshots g ON g.GameId=i.GameId WHERE i.OrderId=@id;
    ROLLBACK;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
GO
