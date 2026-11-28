USE master;
GO
IF DB_ID('GameStoreCatalog') IS NOT NULL
BEGIN
    IF COL_LENGTH('GameStoreCatalog.dbo.Games','Sku') IS NOT NULL
        THROW 51034, 'Catalog is EF-managed. Use Prepare-Lab03 instead of legacy seed.', 1;
END;
GO
