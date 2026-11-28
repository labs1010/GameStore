using Microsoft.EntityFrameworkCore.Migrations;
namespace Catalog.Dal.Migrations;
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Hand-authored SQL migration: supports new databases and validates/adopts Lab01 in the same transaction.
        migrationBuilder.Sql("""
        SET XACT_ABORT ON;
        DECLARE @existing int = (SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('Games','GameDetails','GameGenres','Developers','Publishers','Genres'));
        IF @existing NOT IN (0,6) THROW 51032, 'Partial legacy schema; migration stopped.', 1;
        IF @existing=0 BEGIN
        EXEC(N'CREATE TABLE dbo.Developers (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Developers PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );
        CREATE UNIQUE INDEX IX_Developers_Name ON dbo.Developers(Name);

        CREATE TABLE dbo.Publishers (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Publishers PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );
        CREATE UNIQUE INDEX IX_Publishers_Name ON dbo.Publishers(Name);

        CREATE TABLE dbo.Genres (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Genres PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );
        CREATE UNIQUE INDEX IX_Genres_Name ON dbo.Genres(Name);

        CREATE TABLE dbo.Games (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Games PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            Price decimal(12,2) NOT NULL CONSTRAINT CK_Games_Price CHECK (Price > 0),
            DeveloperId bigint NOT NULL CONSTRAINT FK_Games_Developers_DeveloperId REFERENCES dbo.Developers(Id),
            PublisherId bigint NOT NULL CONSTRAINT FK_Games_Publishers_PublisherId REFERENCES dbo.Publishers(Id),
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );

        CREATE TABLE dbo.GameDetails (
            GameId bigint NOT NULL CONSTRAINT PK_GameDetails PRIMARY KEY CONSTRAINT FK_GameDetails_Games_GameId REFERENCES dbo.Games(Id) ON DELETE CASCADE,
            Description nvarchar(1000) NOT NULL,
            ReleaseDate date NOT NULL
        );

        CREATE TABLE dbo.GameGenres (
            GameId bigint NOT NULL CONSTRAINT FK_GameGenres_Games_GameId REFERENCES dbo.Games(Id) ON DELETE CASCADE,
            GenreId bigint NOT NULL CONSTRAINT FK_GameGenres_Genres_GenreId REFERENCES dbo.Genres(Id),
            AddedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CONSTRAINT PK_GameGenres PRIMARY KEY (GameId, GenreId)
        );

        CREATE INDEX IX_Games_Name ON dbo.Games (Name, Id) INCLUDE (Price) WHERE IsDeleted = 0;

        CREATE INDEX IX_Games_Developer ON dbo.Games (DeveloperId, Id);

        CREATE INDEX IX_Games_Publisher ON dbo.Games (PublisherId, Id);

        CREATE INDEX IX_GameGenres_Genre ON dbo.GameGenres (GenreId, GameId);');
        END ELSE BEGIN
        EXEC(N'
        IF SCHEMA_ID(N''lab03_expected'') IS NOT NULL THROW 51030, ''Reserved schema lab03_expected already exists.'', 1;
        EXEC(N''CREATE SCHEMA lab03_expected'');
        CREATE TABLE lab03_expected.Developers (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Developers PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );
        CREATE UNIQUE INDEX IX_Developers_Name ON lab03_expected.Developers(Name);

        CREATE TABLE lab03_expected.Publishers (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Publishers PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );
        CREATE UNIQUE INDEX IX_Publishers_Name ON lab03_expected.Publishers(Name);

        CREATE TABLE lab03_expected.Genres (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Genres PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );
        CREATE UNIQUE INDEX IX_Genres_Name ON lab03_expected.Genres(Name);

        CREATE TABLE lab03_expected.Games (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Games PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            Price decimal(12,2) NOT NULL CONSTRAINT CK_Games_Price CHECK (Price > 0),
            DeveloperId bigint NOT NULL CONSTRAINT FK_Games_Developers_DeveloperId REFERENCES lab03_expected.Developers(Id),
            PublisherId bigint NOT NULL CONSTRAINT FK_Games_Publishers_PublisherId REFERENCES lab03_expected.Publishers(Id),
            CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CreatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            UpdatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            UpdatedBy nvarchar(100) NOT NULL DEFAULT SUSER_SNAME(),
            IsDeleted bit NOT NULL DEFAULT 0,
            RowVersion rowversion NOT NULL
        );

        CREATE TABLE lab03_expected.GameDetails (
            GameId bigint NOT NULL CONSTRAINT PK_GameDetails PRIMARY KEY CONSTRAINT FK_GameDetails_Games_GameId REFERENCES lab03_expected.Games(Id) ON DELETE CASCADE,
            Description nvarchar(1000) NOT NULL,
            ReleaseDate date NOT NULL
        );

        CREATE TABLE lab03_expected.GameGenres (
            GameId bigint NOT NULL CONSTRAINT FK_GameGenres_Games_GameId REFERENCES lab03_expected.Games(Id) ON DELETE CASCADE,
            GenreId bigint NOT NULL CONSTRAINT FK_GameGenres_Genres_GenreId REFERENCES lab03_expected.Genres(Id),
            AddedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
            CONSTRAINT PK_GameGenres PRIMARY KEY (GameId, GenreId)
        );

        CREATE INDEX IX_Games_Name ON lab03_expected.Games (Name, Id) INCLUDE (Price) WHERE IsDeleted = 0;

        CREATE INDEX IX_Games_Developer ON lab03_expected.Games (DeveloperId, Id);

        CREATE INDEX IX_Games_Publisher ON lab03_expected.Games (PublisherId, Id);

        CREATE INDEX IX_GameGenres_Genre ON lab03_expected.GameGenres (GenreId, GameId);
        IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(''dbo.Games'') AND name=''Price'' AND precision=18 AND scale=2)
        BEGIN
            DROP INDEX IX_Games_Name ON lab03_expected.Games;
            ALTER TABLE lab03_expected.Games DROP CONSTRAINT CK_Games_Price;
            ALTER TABLE lab03_expected.Games ALTER COLUMN Price decimal(18,2) NOT NULL;
            ALTER TABLE lab03_expected.Games WITH CHECK ADD CONSTRAINT CK_Games_Price CHECK (Price > 0);
            CREATE INDEX IX_Games_Name ON lab03_expected.Games (Name, Id) INCLUDE (Price) WHERE IsDeleted = 0;
        END;
        DECLARE @sig TABLE (Side char(1), Kind varchar(12), TableName sysname, Signature nvarchar(2000));
        INSERT @sig
        SELECT CASE WHEN s.name=''dbo'' THEN ''A'' ELSE ''E'' END, ''COLUMN'', t.name,
         CONCAT(c.name,''|'',TYPE_NAME(c.user_type_id),''|'',c.max_length,''|'',c.precision,''|'',c.scale,''|'',c.is_nullable,''|'',c.is_identity,''|'',c.is_computed,''|'',ISNULL(c.collation_name,''''),''|'',REPLACE(REPLACE(REPLACE(LOWER(ISNULL(d.definition,'''')),''('',''''),'')'',''''),'' '',''''))
        FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id
        LEFT JOIN sys.default_constraints d ON d.object_id=c.default_object_id
        WHERE s.name IN (''dbo'',''lab03_expected'') AND t.name IN (''Games'',''GameDetails'',''GameGenres'',''Developers'',''Publishers'',''Genres'');
        INSERT @sig
        SELECT CASE WHEN s.name=''dbo'' THEN ''A'' ELSE ''E'' END, ''INDEX'', t.name,
         CONCAT(i.is_unique,''|'',i.is_primary_key,''|'',i.type,''|'',i.is_disabled,''|'',REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LOWER(ISNULL(i.filter_definition,'''')),''['',''''),'']'',''''),''('',''''),'')'',''''),'' '',''''),''|'',
         (SELECT STRING_AGG(CONVERT(nvarchar(max),CONCAT(c.name,'':'',ic.key_ordinal,'':'',ic.is_descending_key,'':'',ic.is_included_column)),'','') WITHIN GROUP (ORDER BY ic.index_column_id)
         FROM sys.index_columns ic JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE ic.object_id=i.object_id AND ic.index_id=i.index_id))
        FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.indexes i ON i.object_id=t.object_id
        WHERE s.name IN (''dbo'',''lab03_expected'') AND t.name IN (''Games'',''GameDetails'',''GameGenres'',''Developers'',''Publishers'',''Genres'') AND i.index_id>0 AND i.is_hypothetical=0;
        INSERT @sig
        SELECT CASE WHEN s.name=''dbo'' THEN ''A'' ELSE ''E'' END, ''FK'', t.name,
         CONCAT(c.name,''|'',rt.name,''|'',rc.name,''|'',fk.delete_referential_action,''|'',fk.update_referential_action,''|'',fk.is_disabled,''|'',fk.is_not_trusted,''|'',CASE WHEN rs.name=s.name THEN ''same'' ELSE rs.name END)
        FROM sys.foreign_keys fk JOIN sys.tables t ON t.object_id=fk.parent_object_id JOIN sys.schemas s ON s.schema_id=t.schema_id
        JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=fk.object_id JOIN sys.columns c ON c.object_id=fc.parent_object_id AND c.column_id=fc.parent_column_id
        JOIN sys.tables rt ON rt.object_id=fc.referenced_object_id JOIN sys.schemas rs ON rs.schema_id=rt.schema_id JOIN sys.columns rc ON rc.object_id=fc.referenced_object_id AND rc.column_id=fc.referenced_column_id
        WHERE s.name IN (''dbo'',''lab03_expected'') AND t.name IN (''Games'',''GameDetails'',''GameGenres'',''Developers'',''Publishers'',''Genres'');
        INSERT @sig
        SELECT CASE WHEN s.name=''dbo'' THEN ''A'' ELSE ''E'' END, ''CHECK'', t.name,
         CONCAT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LOWER(ch.definition),''['',''''),'']'',''''),''('',''''),'')'',''''),'' '',''''),''|'',ch.is_disabled,''|'',ch.is_not_trusted)
        FROM sys.check_constraints ch JOIN sys.tables t ON t.object_id=ch.parent_object_id JOIN sys.schemas s ON s.schema_id=t.schema_id
        WHERE s.name IN (''dbo'',''lab03_expected'') AND t.name IN (''Games'',''GameDetails'',''GameGenres'',''Developers'',''Publishers'',''Genres'');
        IF EXISTS(SELECT Kind,TableName,Signature,COUNT(*) n FROM @sig WHERE Side=''A'' GROUP BY Kind,TableName,Signature EXCEPT SELECT Kind,TableName,Signature,COUNT(*) FROM @sig WHERE Side=''E'' GROUP BY Kind,TableName,Signature)
        OR EXISTS(SELECT Kind,TableName,Signature,COUNT(*) n FROM @sig WHERE Side=''E'' GROUP BY Kind,TableName,Signature EXCEPT SELECT Kind,TableName,Signature,COUNT(*) FROM @sig WHERE Side=''A'' GROUP BY Kind,TableName,Signature)
         THROW 51031, ''Legacy Catalog schema differs from Lab01. No baseline applied.'', 1;
        DROP TABLE lab03_expected.GameGenres, lab03_expected.GameDetails, lab03_expected.Games, lab03_expected.Genres, lab03_expected.Developers, lab03_expected.Publishers;
        DROP SCHEMA lab03_expected;
        -- Normalize key/check constraint names to the EF model without changing data.
        DECLARE @old sysname, @new sysname, @qualified nvarchar(520);
        DECLARE renames CURSOR LOCAL FAST_FORWARD FOR
         SELECT k.name, CONCAT(''PK_'',t.name) FROM sys.key_constraints k JOIN sys.tables t ON t.object_id=k.parent_object_id WHERE t.schema_id=SCHEMA_ID(''dbo'') AND t.name IN (''Games'',''GameDetails'',''GameGenres'',''Developers'',''Publishers'',''Genres'') AND k.type=''PK''
         UNION ALL SELECT fk.name, CONCAT(''FK_'',t.name,''_'',rt.name,''_'',c.name) FROM sys.foreign_keys fk JOIN sys.tables t ON t.object_id=fk.parent_object_id JOIN sys.tables rt ON rt.object_id=fk.referenced_object_id JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=fk.object_id JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=fc.parent_column_id WHERE t.schema_id=SCHEMA_ID(''dbo'') AND t.name IN (''Games'',''GameDetails'',''GameGenres'')
         UNION ALL SELECT ch.name,''CK_Games_Price'' FROM sys.check_constraints ch WHERE ch.parent_object_id=OBJECT_ID(''dbo.Games'');
        OPEN renames; FETCH NEXT FROM renames INTO @old,@new;
        WHILE @@FETCH_STATUS=0 BEGIN
         IF @old<>@new BEGIN SET @qualified=QUOTENAME(''dbo'')+''.''+QUOTENAME(@old); EXEC sys.sp_rename @qualified,@new,''OBJECT''; END;
         FETCH NEXT FROM renames INTO @old,@new;
        END;
        CLOSE renames; DEALLOCATE renames;

        SELECT @old=k.name FROM sys.key_constraints k WHERE k.parent_object_id=OBJECT_ID(''dbo.Developers'') AND k.type=''UQ'';
        IF @@ROWCOUNT=1 BEGIN EXEC(N''ALTER TABLE dbo.Developers DROP CONSTRAINT ''+QUOTENAME(@old)); CREATE UNIQUE INDEX IX_Developers_Name ON dbo.Developers(Name); END;

        SELECT @old=k.name FROM sys.key_constraints k WHERE k.parent_object_id=OBJECT_ID(''dbo.Publishers'') AND k.type=''UQ'';
        IF @@ROWCOUNT=1 BEGIN EXEC(N''ALTER TABLE dbo.Publishers DROP CONSTRAINT ''+QUOTENAME(@old)); CREATE UNIQUE INDEX IX_Publishers_Name ON dbo.Publishers(Name); END;

        SELECT @old=k.name FROM sys.key_constraints k WHERE k.parent_object_id=OBJECT_ID(''dbo.Genres'') AND k.type=''UQ'';
        IF @@ROWCOUNT=1 BEGIN EXEC(N''ALTER TABLE dbo.Genres DROP CONSTRAINT ''+QUOTENAME(@old)); CREATE UNIQUE INDEX IX_Genres_Name ON dbo.Genres(Name); END;
        ');
        END;
        EXEC(N'ALTER TABLE dbo.Games ADD Sku nvarchar(50) NULL;
        UPDATE dbo.Games SET Sku=CONCAT(''GS-'',CONVERT(varchar(20),Id));
        ALTER TABLE dbo.Games ALTER COLUMN Sku nvarchar(50) NOT NULL;
        CREATE UNIQUE INDEX IX_Games_Sku ON dbo.Games(Sku);');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Developers WHERE (Id=1 AND Name<>N''North Studio'') OR (Id<>1 AND Name=N''North Studio'')) THROW 51033, ''Reference seed identity conflict in Developers.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Developers WHERE (Id=2 AND Name<>N''Copper Fox'') OR (Id<>2 AND Name=N''Copper Fox'')) THROW 51033, ''Reference seed identity conflict in Developers.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Developers WHERE (Id=3 AND Name<>N''Blue Lake'') OR (Id<>3 AND Name=N''Blue Lake'')) THROW 51033, ''Reference seed identity conflict in Developers.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Publishers WHERE (Id=1 AND Name<>N''Vale Works'') OR (Id<>1 AND Name=N''Vale Works'')) THROW 51033, ''Reference seed identity conflict in Publishers.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Publishers WHERE (Id=2 AND Name<>N''Harbor Press'') OR (Id<>2 AND Name=N''Harbor Press'')) THROW 51033, ''Reference seed identity conflict in Publishers.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Genres WHERE (Id=1 AND Name<>N''RPG'') OR (Id<>1 AND Name=N''RPG'')) THROW 51033, ''Reference seed identity conflict in Genres.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Genres WHERE (Id=2 AND Name<>N''Strategy'') OR (Id<>2 AND Name=N''Strategy'')) THROW 51033, ''Reference seed identity conflict in Genres.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Genres WHERE (Id=3 AND Name<>N''Adventure'') OR (Id<>3 AND Name=N''Adventure'')) THROW 51033, ''Reference seed identity conflict in Genres.'', 1;');
        EXEC(N'IF EXISTS(SELECT 1 FROM dbo.Genres WHERE (Id=4 AND Name<>N''Simulation'') OR (Id<>4 AND Name=N''Simulation'')) THROW 51033, ''Reference seed identity conflict in Genres.'', 1;');
        EXEC(N'SET IDENTITY_INSERT dbo.Developers ON;
        INSERT dbo.Developers (Id, Name, CreatedAt, UpdatedAt, CreatedBy, UpdatedBy)
        SELECT v.Id, v.Name, CONVERT(datetime2,''2025-01-01''), CONVERT(datetime2,''2025-01-01''), N''seed'', N''seed''
        FROM (VALUES
                (1, N''North Studio''),
                (2, N''Copper Fox''),
                (3, N''Blue Lake'')
        ) AS v(Id, Name)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Developers AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.Id = v.Id);
        SET IDENTITY_INSERT dbo.Developers OFF;

        SET IDENTITY_INSERT dbo.Publishers ON;
        INSERT dbo.Publishers (Id, Name, CreatedAt, UpdatedAt, CreatedBy, UpdatedBy)
        SELECT v.Id, v.Name, CONVERT(datetime2,''2025-01-01''), CONVERT(datetime2,''2025-01-01''), N''seed'', N''seed''
        FROM (VALUES
                (1, N''Vale Works''),
                (2, N''Harbor Press'')
        ) AS v(Id, Name)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Publishers AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.Id = v.Id);
        SET IDENTITY_INSERT dbo.Publishers OFF;

        SET IDENTITY_INSERT dbo.Genres ON;
        INSERT dbo.Genres (Id, Name, CreatedAt, UpdatedAt, CreatedBy, UpdatedBy)
        SELECT v.Id, v.Name, CONVERT(datetime2,''2025-01-01''), CONVERT(datetime2,''2025-01-01''), N''seed'', N''seed''
        FROM (VALUES
                (1, N''RPG''),
                (2, N''Strategy''),
                (3, N''Adventure''),
                (4, N''Simulation'')
        ) AS v(Id, Name)
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Genres AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.Id = v.Id);
        SET IDENTITY_INSERT dbo.Genres OFF;

        ');
        """);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => throw new NotSupportedException("This migration adopts existing data; restore a backup to roll back safely.");
}
