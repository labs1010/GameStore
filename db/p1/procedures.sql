USE GameStoreOrders;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CreateOrder
    @CustomerId bigint,
    @Actor nvarchar(100),
    @OrderId bigint OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnsTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnsTransaction = 1 BEGIN TRANSACTION;
        IF NULLIF(TRIM(@Actor), N'') IS NULL
            THROW 51001, 'Actor is required.', 1;
        DECLARE @Email nvarchar(254);
        SELECT @Email=Email FROM dbo.Customers WITH (UPDLOCK,HOLDLOCK) WHERE Id=@CustomerId AND IsDeleted=0;
        IF @Email IS NULL THROW 51005, 'Active customer not found.', 1;
        INSERT dbo.Orders(CustomerId,CreatedBy,UpdatedBy) VALUES (@CustomerId,@Actor,@Actor);
        SET @OrderId=CONVERT(bigint,SCOPE_IDENTITY());
        INSERT dbo.OrderDetails(OrderId,ContactEmail) VALUES (@OrderId,@Email);
        IF @OwnsTransaction = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetOrder
    @OrderId bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnsTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnsTransaction = 1 BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1 FROM dbo.Orders WITH (HOLDLOCK) WHERE Id=@OrderId AND IsDeleted=0)
            THROW 51002, 'Active order not found.', 1;
        SELECT o.*, d.ContactEmail, d.Comment
        FROM dbo.Orders o JOIN dbo.OrderDetails d ON d.OrderId=o.Id WHERE o.Id=@OrderId;
        SELECT GameId, GameName, UnitPrice, Quantity, OrderId FROM dbo.OrderItems WHERE OrderId=@OrderId ORDER BY GameId;
        SELECT OldStatus, NewStatus, ChangedAt, ChangedBy, Id, OrderId FROM dbo.OrderStatusHistory WHERE OrderId=@OrderId ORDER BY Id;
        IF @OwnsTransaction = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_UpdateOrder
    @OrderId bigint,
    @ExpectedRowVersion binary(8),
    @Actor nvarchar(100),
    @ContactEmail nvarchar(254),
    @Comment nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnsTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnsTransaction = 1 BEGIN TRANSACTION;
        IF NULLIF(TRIM(@Actor), N'') IS NULL
            THROW 51001, 'Actor is required.', 1;
        DECLARE @CurrentStatus varchar(12), @Version binary(8);
        SELECT @CurrentStatus = Status, @Version = RowVersion
        FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @OrderId AND IsDeleted = 0;
        IF @CurrentStatus IS NULL
            THROW 51002, 'Active order not found.', 1;
        IF @ExpectedRowVersion IS NULL OR @ExpectedRowVersion <> @Version
            THROW 51003, 'Order version conflict. Reload the order.', 1;
        IF @CurrentStatus <> 'Draft'
            THROW 51004, 'Only a draft can be edited.', 1;
        IF @ContactEmail IS NULL OR @ContactEmail NOT LIKE N'_%@_%._%'
            THROW 51006, 'Contact email is required.', 1;
        UPDATE dbo.OrderDetails SET ContactEmail=@ContactEmail, Comment=@Comment WHERE OrderId=@OrderId;
        IF @@ROWCOUNT <> 1 THROW 51007, 'Order details missing.', 1;
        UPDATE dbo.Orders SET UpdatedAt=SYSUTCDATETIME(), UpdatedBy=@Actor
        WHERE Id=@OrderId;
        IF @OwnsTransaction = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_SoftDeleteOrder
    @OrderId bigint,
    @ExpectedRowVersion binary(8),
    @Actor nvarchar(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnsTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnsTransaction = 1 BEGIN TRANSACTION;
        IF NULLIF(TRIM(@Actor), N'') IS NULL
            THROW 51001, 'Actor is required.', 1;
        DECLARE @CurrentStatus varchar(12), @Version binary(8);
        SELECT @CurrentStatus = Status, @Version = RowVersion
        FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @OrderId AND IsDeleted = 0;
        IF @CurrentStatus IS NULL
            THROW 51002, 'Active order not found.', 1;
        IF @ExpectedRowVersion IS NULL OR @ExpectedRowVersion <> @Version
            THROW 51003, 'Order version conflict. Reload the order.', 1;
        IF @CurrentStatus <> 'Draft'
            THROW 51004, 'Only a draft can be edited.', 1;
        UPDATE dbo.Orders SET IsDeleted=1, UpdatedBy=@Actor, UpdatedAt=SYSUTCDATETIME() WHERE Id=@OrderId;
        IF @OwnsTransaction = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_AddOrderItem
    @OrderId bigint,
    @ExpectedRowVersion binary(8),
    @Actor nvarchar(100),
    @GameId bigint,
    @Quantity int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnsTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnsTransaction = 1 BEGIN TRANSACTION;
        IF NULLIF(TRIM(@Actor), N'') IS NULL
            THROW 51001, 'Actor is required.', 1;
        DECLARE @CurrentStatus varchar(12), @Version binary(8);
        SELECT @CurrentStatus = Status, @Version = RowVersion
        FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @OrderId AND IsDeleted = 0;
        IF @CurrentStatus IS NULL
            THROW 51002, 'Active order not found.', 1;
        IF @ExpectedRowVersion IS NULL OR @ExpectedRowVersion <> @Version
            THROW 51003, 'Order version conflict. Reload the order.', 1;
        IF @CurrentStatus <> 'Draft'
            THROW 51004, 'Only a draft can be edited.', 1;
        IF @Quantity IS NULL OR @Quantity < 1 THROW 51008, 'Quantity must be positive.', 1;
        IF EXISTS (SELECT 1 FROM dbo.OrderItems WHERE OrderId=@OrderId AND GameId=@GameId)
            THROW 51009, 'Game already in order.', 1;
        INSERT dbo.OrderItems(OrderId, GameId, GameName, UnitPrice, Quantity)
        SELECT @OrderId, GameId, Name, Price, @Quantity FROM dbo.GameSnapshots WITH (UPDLOCK,HOLDLOCK) WHERE GameId=@GameId AND IsDeleted=0;
        IF @@ROWCOUNT <> 1 THROW 51010, 'Unknown game.', 1;
        UPDATE dbo.Orders SET UpdatedAt=SYSUTCDATETIME(), UpdatedBy=@Actor
        WHERE Id=@OrderId;
        IF @OwnsTransaction = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_ChangeOrderStatus
    @OrderId bigint,
    @ExpectedRowVersion binary(8),
    @Actor nvarchar(100),
    @NewStatus varchar(12)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnsTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    BEGIN TRY
        IF @OwnsTransaction = 1 BEGIN TRANSACTION;
        IF NULLIF(TRIM(@Actor), N'') IS NULL
            THROW 51001, 'Actor is required.', 1;
        DECLARE @CurrentStatus varchar(12), @Version binary(8);
        SELECT @CurrentStatus = Status, @Version = RowVersion
        FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @OrderId AND IsDeleted = 0;
        IF @CurrentStatus IS NULL
            THROW 51002, 'Active order not found.', 1;
        IF @ExpectedRowVersion IS NULL OR @ExpectedRowVersion <> @Version
            THROW 51003, 'Order version conflict. Reload the order.', 1;
        IF @NewStatus IS NULL OR NOT (
            (@CurrentStatus='Draft' AND @NewStatus IN ('Submitted','Cancelled')) OR
            (@CurrentStatus='Submitted' AND @NewStatus IN ('Paid','Cancelled')) OR
            (@CurrentStatus='Paid' AND @NewStatus='Completed'))
            THROW 51011, 'Invalid status transition.', 1;
        IF @NewStatus='Submitted' AND NOT EXISTS (SELECT 1 FROM dbo.OrderItems WHERE OrderId=@OrderId)
            THROW 51012, 'Cannot submit an empty order.', 1;
        UPDATE dbo.Orders SET Status=@NewStatus, UpdatedBy=@Actor, UpdatedAt=SYSUTCDATETIME() WHERE Id=@OrderId;
        INSERT dbo.OrderStatusHistory(OrderId,OldStatus,NewStatus,ChangedBy)
        VALUES (@OrderId,@CurrentStatus,@NewStatus,@Actor);
        IF @OwnsTransaction = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @OwnsTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;
GO
