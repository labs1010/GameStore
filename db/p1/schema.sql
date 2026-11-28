USE master;
GO
IF DB_ID('GameStoreOrders') IS NULL EXEC('CREATE DATABASE [GameStoreOrders]');
GO
USE GameStoreOrders;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
CREATE TABLE dbo.Customers (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    FullName nvarchar(150) NOT NULL,
    Email nvarchar(254) NOT NULL UNIQUE,
    CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    IsDeleted bit NOT NULL DEFAULT 0,
    RowVersion rowversion NOT NULL
);

IF OBJECT_ID(N'dbo.GameSnapshots', N'U') IS NULL
CREATE TABLE dbo.GameSnapshots (
    GameId bigint NOT NULL PRIMARY KEY CHECK (GameId > 0),
    Name nvarchar(150) NOT NULL,
    Price decimal(12,2) NOT NULL CHECK (Price > 0)
);

IF COL_LENGTH('dbo.GameSnapshots','SourceVersion') IS NULL
    ALTER TABLE dbo.GameSnapshots ADD SourceVersion binary(8) NOT NULL CONSTRAINT DF_GameSnapshots_SourceVersion DEFAULT 0x0000000000000000;
IF COL_LENGTH('dbo.GameSnapshots','IsDeleted') IS NULL
    ALTER TABLE dbo.GameSnapshots ADD IsDeleted bit NOT NULL CONSTRAINT DF_GameSnapshots_IsDeleted DEFAULT 0;
IF OBJECT_ID(N'dbo.ProcessedEvents', N'U') IS NULL
    CREATE TABLE dbo.ProcessedEvents (EventId UNIQUEIDENTIFIER PRIMARY KEY, ProcessedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());

IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
CREATE TABLE dbo.Orders (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    CustomerId bigint NOT NULL REFERENCES dbo.Customers(Id),
    Status varchar(12) NOT NULL DEFAULT 'Draft' CHECK (Status IN ('Draft','Submitted','Paid','Completed','Cancelled')),
    OrderDate datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    IsDeleted bit NOT NULL DEFAULT 0,
    RowVersion rowversion NOT NULL
);

IF OBJECT_ID(N'dbo.OrderDetails', N'U') IS NULL
CREATE TABLE dbo.OrderDetails (
    OrderId bigint NOT NULL PRIMARY KEY REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    ContactEmail nvarchar(254) NOT NULL,
    Comment nvarchar(500) NULL
);

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
CREATE TABLE dbo.OrderItems (
    OrderId bigint NOT NULL REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    GameId bigint NOT NULL REFERENCES dbo.GameSnapshots(GameId),
    GameName nvarchar(150) NOT NULL,
    UnitPrice decimal(12,2) NOT NULL CHECK (UnitPrice > 0),
    Quantity int NOT NULL CHECK (Quantity > 0),
    PRIMARY KEY (OrderId, GameId)
);

IF OBJECT_ID(N'dbo.OrderStatusHistory', N'U') IS NULL
CREATE TABLE dbo.OrderStatusHistory (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    OrderId bigint NOT NULL REFERENCES dbo.Orders(Id),
    OldStatus varchar(12) NOT NULL,
    NewStatus varchar(12) NOT NULL,
    ChangedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    ChangedBy nvarchar(100) NOT NULL,
    CHECK (OldStatus IN ('Draft','Submitted','Paid','Completed','Cancelled') AND NewStatus IN ('Draft','Submitted','Paid','Completed','Cancelled') AND OldStatus <> NewStatus)
);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Orders') AND name='IX_Orders_Active')
    CREATE INDEX IX_Orders_Active ON dbo.Orders (CustomerId, Status, OrderDate DESC, Id DESC) INCLUDE (UpdatedAt) WHERE IsDeleted = 0;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.OrderStatusHistory') AND name='IX_History_Order')
    CREATE INDEX IX_History_Order ON dbo.OrderStatusHistory (OrderId, Id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.OrderItems') AND name='IX_OrderItems_Game')
    CREATE INDEX IX_OrderItems_Game ON dbo.OrderItems (GameId, OrderId);
COMMIT;
GO
