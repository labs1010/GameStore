USE master;
GO
IF DB_ID('GameStoreCatalog') IS NULL EXEC('CREATE DATABASE [GameStoreCatalog]');
GO
USE GameStoreCatalog;
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Developers', N'U') IS NULL
CREATE TABLE dbo.Developers (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name nvarchar(150) NOT NULL UNIQUE,
    CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    IsDeleted bit NOT NULL DEFAULT 0,
    RowVersion rowversion NOT NULL
);

IF OBJECT_ID(N'dbo.Publishers', N'U') IS NULL
CREATE TABLE dbo.Publishers (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name nvarchar(150) NOT NULL UNIQUE,
    CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    IsDeleted bit NOT NULL DEFAULT 0,
    RowVersion rowversion NOT NULL
);

IF OBJECT_ID(N'dbo.Genres', N'U') IS NULL
CREATE TABLE dbo.Genres (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name nvarchar(150) NOT NULL UNIQUE,
    CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    IsDeleted bit NOT NULL DEFAULT 0,
    RowVersion rowversion NOT NULL
);

IF OBJECT_ID(N'dbo.Games', N'U') IS NULL
CREATE TABLE dbo.Games (
    Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name nvarchar(150) NOT NULL,
    Price decimal(18,2) NOT NULL CHECK (Price > 0),
    DeveloperId bigint NOT NULL REFERENCES dbo.Developers(Id),
    PublisherId bigint NOT NULL REFERENCES dbo.Publishers(Id),
    CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
    IsDeleted bit NOT NULL DEFAULT 0,
    RowVersion rowversion NOT NULL
);

IF OBJECT_ID(N'dbo.GameDetails', N'U') IS NULL
CREATE TABLE dbo.GameDetails (
    GameId bigint NOT NULL PRIMARY KEY REFERENCES dbo.Games(Id) ON DELETE CASCADE,
    Description nvarchar(1000) NOT NULL,
    ReleaseDate date NOT NULL
);

IF OBJECT_ID(N'dbo.GameGenres', N'U') IS NULL
CREATE TABLE dbo.GameGenres (
    GameId bigint NOT NULL REFERENCES dbo.Games(Id) ON DELETE CASCADE,
    GenreId bigint NOT NULL REFERENCES dbo.Genres(Id),
    AddedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    PRIMARY KEY (GameId, GenreId)
);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Games') AND name='IX_Games_Name')
    CREATE INDEX IX_Games_Name ON dbo.Games (Name, Id) INCLUDE (Price) WHERE IsDeleted = 0;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Games') AND name='IX_Games_Developer')
    CREATE INDEX IX_Games_Developer ON dbo.Games (DeveloperId, Id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Games') AND name='IX_Games_Publisher')
    CREATE INDEX IX_Games_Publisher ON dbo.Games (PublisherId, Id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.GameGenres') AND name='IX_GameGenres_Genre')
    CREATE INDEX IX_GameGenres_Genre ON dbo.GameGenres (GenreId, GameId);
COMMIT;
GO
