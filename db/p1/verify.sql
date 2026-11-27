USE GameStoreOrders;
GO
-- Тимчасова таблиця зберігає відбиток між пакетами sqlcmd.
CREATE TABLE #SeedDigest(Digest varbinary(32) NOT NULL);
INSERT #SeedDigest SELECT HASHBYTES('SHA2_256', COALESCE((SELECT * FROM dbo.Customers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Orders ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.OrderDetails ORDER BY OrderId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.OrderItems ORDER BY OrderId,GameId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.GameSnapshots ORDER BY GameId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.OrderStatusHistory ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]'));
GO
:r db/p1/seed.sql
IF (SELECT Digest FROM #SeedDigest) <> HASHBYTES('SHA2_256', COALESCE((SELECT * FROM dbo.Customers ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.Orders ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.OrderDetails ORDER BY OrderId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.OrderItems ORDER BY OrderId,GameId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.GameSnapshots ORDER BY GameId FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]') + COALESCE((SELECT * FROM dbo.OrderStatusHistory ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES),N'[]'))
    THROW 51999, 'Second seed changed data.', 1;
DROP TABLE #SeedDigest;
SELECT * FROM sys.foreign_keys;
GO
SET XACT_ABORT OFF;
DECLARE @id bigint, @other bigint, @customer bigint, @rv binary(8);
DECLARE @email nvarchar(254)=CONCAT(NEWID(),'@example.test');
INSERT dbo.Customers(FullName,Email) VALUES ('QA',@email);
SET @customer=SCOPE_IDENTITY();
BEGIN TRY
EXEC dbo.usp_CreateOrder @customer,'qa',@id OUTPUT;
EXEC dbo.usp_CreateOrder @customer,'qa',@other OUTPUT;
SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
BEGIN TRY
    EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Submitted';
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (51012) THROW;
END CATCH;
EXEC dbo.usp_UpdateOrder @id,@rv,'qa',@email,N'updated';
IF NOT EXISTS (SELECT 1 FROM dbo.OrderDetails WHERE OrderId=@id AND Comment='updated') THROW 51999, 'Edit missing', 1;
BEGIN TRY
    EXEC dbo.usp_UpdateOrder @id,@rv,'qa',@email,N'stale';
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (51003) THROW;
END CATCH;
SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
EXEC dbo.usp_AddOrderItem @id,@rv,'qa',1,2;
BEGIN TRY
    EXEC dbo.usp_SoftDeleteOrder @id,@rv,'qa';
    THROW 51999, 'Stale delete accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51003 THROW;
END CATCH;
BEGIN TRY
    EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Submitted';
    THROW 51999, 'Stale status accepted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51003 THROW;
END CATCH;

SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
EXEC dbo.usp_AddOrderItem @id,@rv,'qa',2,1;
SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Submitted';
SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
IF (SELECT COUNT(*) FROM dbo.OrderDetails WHERE OrderId IN (@id,@other))<>2 OR (SELECT COUNT(*) FROM dbo.Orders WHERE CustomerId=@customer)<>2 OR (SELECT COUNT(*) FROM dbo.OrderItems WHERE OrderId=@id)<>2 THROW 51999, 'Relationships incorrect', 1;
BEGIN TRY
    EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Completed';
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (51011) THROW;
END CATCH;
-- Штучна відмова INSERT історії після успішного UPDATE статусу.
-- Тимчасове обмеження існує лише в транзакції цієї сесії.
BEGIN TRANSACTION;
DECLARE @ddl nvarchar(400)=CONCAT('ALTER TABLE dbo.OrderStatusHistory WITH NOCHECK ADD CHECK (OrderId <> ',@id,')');
EXEC(@ddl);
BEGIN TRY
    EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Paid';
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (547) THROW;
    IF XACT_STATE() <> 0 ROLLBACK; -- caller owns the external transaction
END CATCH;
IF @@TRANCOUNT<>0 OR NOT EXISTS (SELECT 1 FROM dbo.Orders WHERE Id=@id AND Status='Submitted' AND RowVersion=@rv) OR (SELECT COUNT(*) FROM dbo.OrderStatusHistory WHERE OrderId=@id)<>1 THROW 51999, 'Atomic rollback failed', 1;
EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Paid';
SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@id;
EXEC dbo.usp_ChangeOrderStatus @id,@rv,'qa','Completed';
EXEC dbo.usp_GetOrder @id;
IF (SELECT COUNT(*) FROM dbo.OrderStatusHistory WHERE OrderId=@id AND ChangedBy='qa')<>3 THROW 51999, 'History incomplete', 1;
SELECT @rv=RowVersion FROM dbo.Orders WHERE Id=@other;
EXEC dbo.usp_SoftDeleteOrder @other,@rv,'qa';
BEGIN TRY
    EXEC dbo.usp_GetOrder @other;
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (51002) THROW;
END CATCH;
BEGIN TRY
    EXEC dbo.usp_ChangeOrderStatus @other,@rv,'qa','Cancelled';
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (51002) THROW;
END CATCH;
BEGIN TRY
    INSERT dbo.OrderItems VALUES (@other,1,N'QA',1,0);
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (547) THROW;
    IF XACT_STATE() <> 0 ROLLBACK; -- caller owns the external transaction
END CATCH;
BEGIN TRY
    INSERT dbo.OrderItems VALUES (@other,-1,N'QA',1,1);
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (547) THROW;
    IF XACT_STATE() <> 0 ROLLBACK; -- caller owns the external transaction
END CATCH;
BEGIN TRY
    INSERT dbo.Customers(FullName,Email) VALUES ('QA',@email);
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2601,2627) THROW;
END CATCH;
BEGIN TRY
    INSERT dbo.OrderDetails(OrderId,ContactEmail) VALUES (@other,@email);
    THROW 51999, 'Expected rejection did not occur.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() NOT IN (2601,2627) THROW;
END CATCH;
SELECT Id,OrderDate,UpdatedAt FROM dbo.Orders WHERE CustomerId=@customer AND Status='Completed' AND IsDeleted=0
ORDER BY OrderDate DESC,Id DESC OFFSET 0 ROWS FETCH NEXT 1 ROWS ONLY;
IF @@ROWCOUNT<>1 THROW 51999, 'Order page missing.', 1;
IF (SELECT COUNT(*) FROM sys.indexes WHERE name IN ('IX_Orders_Active','IX_OrderItems_Game','IX_History_Order'))<>3 THROW 51999, 'Index missing', 1;
EXECUTE AS USER='gs_orders';
DECLARE @canExec int=HAS_PERMS_BY_NAME('dbo.usp_GetOrder','OBJECT','EXECUTE'),
        @canWrite int=HAS_PERMS_BY_NAME('dbo.Orders','OBJECT','UPDATE');
REVERT;
IF ISNULL(@canExec,0)<>1 OR ISNULL(@canWrite,0)<>0 THROW 51999, 'Orders permissions incorrect.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
DELETE dbo.OrderStatusHistory WHERE OrderId IN (@id,@other);
DELETE dbo.Orders WHERE Id IN (@id,@other);
DELETE dbo.Customers WHERE Id=@customer;
    THROW;
END CATCH;
DELETE dbo.OrderStatusHistory WHERE OrderId IN (@id,@other);
DELETE dbo.Orders WHERE Id IN (@id,@other);
DELETE dbo.Customers WHERE Id=@customer;
PRINT 'PASS Orders';
GO
