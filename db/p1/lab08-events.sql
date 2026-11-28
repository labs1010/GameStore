USE GameStoreOrders;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.GameSnapshots','SourceVersion') IS NULL
    ALTER TABLE dbo.GameSnapshots ADD SourceVersion binary(8) NOT NULL CONSTRAINT DF_GameSnapshots_SourceVersion DEFAULT 0x0000000000000000;
IF COL_LENGTH('dbo.GameSnapshots','IsDeleted') IS NULL
    ALTER TABLE dbo.GameSnapshots ADD IsDeleted bit NOT NULL CONSTRAINT DF_GameSnapshots_IsDeleted DEFAULT 0;
IF OBJECT_ID(N'dbo.ProcessedEvents', N'U') IS NULL
    CREATE TABLE dbo.ProcessedEvents (EventId UNIQUEIDENTIFIER PRIMARY KEY, ProcessedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
COMMIT;
GO
