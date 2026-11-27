USE GameStoreOrders;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
SET IDENTITY_INSERT dbo.Customers ON;
INSERT dbo.Customers (Id, FullName, Email)
SELECT v.Id, v.FullName, v.Email
FROM (VALUES
        (1, N'Олена Коваль', N'olena@example.test'),
        (2, N'Андрій Лис', N'andrii@example.test')
) AS v(Id, FullName, Email)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Customers AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.Id = v.Id);
SET IDENTITY_INSERT dbo.Customers OFF;

INSERT dbo.GameSnapshots (GameId, Name, Price)
SELECT v.GameId, v.Name, v.Price
FROM (VALUES
        (1, N'Ashen Vale', 5),
        (2, N'Copper Sky', 10),
        (3, N'Moon Harbor', 15),
        (4, N'Paper Kingdom', 20),
        (5, N'Northbound', 25),
        (6, N'Echo Circuit', 30),
        (7, N'Glass Orchard', 35),
        (8, N'Iron Roads', 40),
        (9, N'Distant Tide', 45),
        (10, N'Lantern Keep', 50)
) AS v(GameId, Name, Price)
WHERE NOT EXISTS (SELECT 1 FROM dbo.GameSnapshots AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.GameId = v.GameId);

IF NOT EXISTS (SELECT 1 FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE Id=1)
BEGIN
    SET IDENTITY_INSERT dbo.Orders ON;
    INSERT dbo.Orders(Id,CustomerId,Status) VALUES (1,1,'Draft');
    SET IDENTITY_INSERT dbo.Orders OFF;
    INSERT dbo.OrderDetails(OrderId,ContactEmail) SELECT 1,Email FROM dbo.Customers WHERE Id=1;
    INSERT dbo.OrderItems(OrderId,GameId,GameName,UnitPrice,Quantity) SELECT 1,GameId,Name,Price,1 FROM dbo.GameSnapshots WHERE GameId IN (1,2);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE Id=2)
BEGIN
    SET IDENTITY_INSERT dbo.Orders ON;
    INSERT dbo.Orders(Id,CustomerId,Status) VALUES (2,1,'Submitted');
    SET IDENTITY_INSERT dbo.Orders OFF;
    INSERT dbo.OrderDetails(OrderId,ContactEmail) SELECT 2,Email FROM dbo.Customers WHERE Id=1;
    INSERT dbo.OrderItems(OrderId,GameId,GameName,UnitPrice,Quantity) SELECT 2,GameId,Name,Price,1 FROM dbo.GameSnapshots WHERE GameId IN (1,3);
    INSERT dbo.OrderStatusHistory(OrderId,OldStatus,NewStatus,ChangedBy) VALUES (2,'Draft','Submitted',N'seed');
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE Id=3)
BEGIN
    SET IDENTITY_INSERT dbo.Orders ON;
    INSERT dbo.Orders(Id,CustomerId,Status) VALUES (3,2,'Paid');
    SET IDENTITY_INSERT dbo.Orders OFF;
    INSERT dbo.OrderDetails(OrderId,ContactEmail) SELECT 3,Email FROM dbo.Customers WHERE Id=2;
    INSERT dbo.OrderItems(OrderId,GameId,GameName,UnitPrice,Quantity) SELECT 3,GameId,Name,Price,1 FROM dbo.GameSnapshots WHERE GameId IN (1,4);
    INSERT dbo.OrderStatusHistory(OrderId,OldStatus,NewStatus,ChangedBy) VALUES (3,'Draft','Submitted',N'seed');
    INSERT dbo.OrderStatusHistory(OrderId,OldStatus,NewStatus,ChangedBy) VALUES (3,'Submitted','Paid',N'seed');
END;
COMMIT;
GO
