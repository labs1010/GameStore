USE master;
GO
IF DB_ID('GameStoreIdentity') IS NULL EXEC('CREATE DATABASE [GameStoreIdentity]');
GO
IF SUSER_ID('gs_auth') IS NULL CREATE LOGIN gs_auth WITH PASSWORD='$(AuthPassword)', DEFAULT_DATABASE=GameStoreIdentity;
GO
USE GameStoreIdentity;
GO
IF USER_ID('gs_auth') IS NULL CREATE USER gs_auth FOR LOGIN gs_auth;
IF IS_ROLEMEMBER('db_owner','gs_auth') = 0 ALTER ROLE db_owner ADD MEMBER gs_auth;
GO
