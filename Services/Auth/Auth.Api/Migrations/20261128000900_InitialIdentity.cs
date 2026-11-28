using Microsoft.EntityFrameworkCore.Migrations;
namespace Auth.Api.Migrations;
public partial class InitialIdentity : Migration {
 protected override void Up(MigrationBuilder b)=>b.Sql("""
 CREATE TABLE dbo.AspNetRoles (Id nvarchar(450) NOT NULL CONSTRAINT PK_AspNetRoles PRIMARY KEY, Name nvarchar(256) NULL, NormalizedName nvarchar(256) NULL, ConcurrencyStamp nvarchar(max) NULL);
 CREATE UNIQUE INDEX RoleNameIndex ON dbo.AspNetRoles(NormalizedName) WHERE NormalizedName IS NOT NULL;
 CREATE TABLE dbo.AspNetUsers (Id nvarchar(450) NOT NULL CONSTRAINT PK_AspNetUsers PRIMARY KEY, UserName nvarchar(256) NULL, NormalizedUserName nvarchar(256) NULL, Email nvarchar(256) NULL, NormalizedEmail nvarchar(256) NULL, EmailConfirmed bit NOT NULL, PasswordHash nvarchar(max) NULL, SecurityStamp nvarchar(max) NULL, ConcurrencyStamp nvarchar(max) NULL, PhoneNumber nvarchar(max) NULL, PhoneNumberConfirmed bit NOT NULL, TwoFactorEnabled bit NOT NULL, LockoutEnd datetimeoffset NULL, LockoutEnabled bit NOT NULL, AccessFailedCount int NOT NULL);
 CREATE UNIQUE INDEX UserNameIndex ON dbo.AspNetUsers(NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
 CREATE UNIQUE INDEX EmailIndex ON dbo.AspNetUsers(NormalizedEmail) WHERE NormalizedEmail IS NOT NULL;
 CREATE TABLE dbo.AspNetRoleClaims (Id int IDENTITY NOT NULL CONSTRAINT PK_AspNetRoleClaims PRIMARY KEY, RoleId nvarchar(450) NOT NULL, ClaimType nvarchar(max) NULL, ClaimValue nvarchar(max) NULL, CONSTRAINT FK_AspNetRoleClaims_AspNetRoles_RoleId FOREIGN KEY(RoleId) REFERENCES dbo.AspNetRoles(Id) ON DELETE CASCADE);
 CREATE INDEX IX_AspNetRoleClaims_RoleId ON dbo.AspNetRoleClaims(RoleId);
 CREATE TABLE dbo.AspNetUserClaims (Id int IDENTITY NOT NULL CONSTRAINT PK_AspNetUserClaims PRIMARY KEY, UserId nvarchar(450) NOT NULL, ClaimType nvarchar(max) NULL, ClaimValue nvarchar(max) NULL, CONSTRAINT FK_AspNetUserClaims_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE);
 CREATE INDEX IX_AspNetUserClaims_UserId ON dbo.AspNetUserClaims(UserId);
 CREATE TABLE dbo.AspNetUserLogins (LoginProvider nvarchar(128) NOT NULL, ProviderKey nvarchar(128) NOT NULL, ProviderDisplayName nvarchar(max) NULL, UserId nvarchar(450) NOT NULL, CONSTRAINT PK_AspNetUserLogins PRIMARY KEY(LoginProvider,ProviderKey), CONSTRAINT FK_AspNetUserLogins_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE);
 CREATE INDEX IX_AspNetUserLogins_UserId ON dbo.AspNetUserLogins(UserId);
 CREATE TABLE dbo.AspNetUserRoles (UserId nvarchar(450) NOT NULL, RoleId nvarchar(450) NOT NULL, CONSTRAINT PK_AspNetUserRoles PRIMARY KEY(UserId,RoleId), CONSTRAINT FK_AspNetUserRoles_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE, CONSTRAINT FK_AspNetUserRoles_AspNetRoles_RoleId FOREIGN KEY(RoleId) REFERENCES dbo.AspNetRoles(Id) ON DELETE CASCADE);
 CREATE INDEX IX_AspNetUserRoles_RoleId ON dbo.AspNetUserRoles(RoleId);
 CREATE TABLE dbo.AspNetUserTokens (UserId nvarchar(450) NOT NULL, LoginProvider nvarchar(128) NOT NULL, Name nvarchar(128) NOT NULL, Value nvarchar(max) NULL, CONSTRAINT PK_AspNetUserTokens PRIMARY KEY(UserId,LoginProvider,Name), CONSTRAINT FK_AspNetUserTokens_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE);
 CREATE TABLE dbo.RefreshTokens (Id bigint IDENTITY NOT NULL CONSTRAINT PK_RefreshTokens PRIMARY KEY, Hash nvarchar(64) NOT NULL, UserId nvarchar(450) NOT NULL, FamilyId uniqueidentifier NOT NULL, CreatedAt datetimeoffset NOT NULL, ExpiresAt datetimeoffset NOT NULL, RevokedAt datetimeoffset NULL, RowVersion rowversion NOT NULL, CONSTRAINT FK_RefreshTokens_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE);
 CREATE UNIQUE INDEX IX_RefreshTokens_Hash ON dbo.RefreshTokens(Hash);
 CREATE INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens(UserId);
 CREATE INDEX IX_RefreshTokens_FamilyId ON dbo.RefreshTokens(FamilyId);
 """);
 protected override void Down(MigrationBuilder b)=>b.Sql("DROP TABLE dbo.RefreshTokens, dbo.AspNetUserTokens, dbo.AspNetUserRoles, dbo.AspNetUserLogins, dbo.AspNetUserClaims, dbo.AspNetRoleClaims, dbo.AspNetUsers, dbo.AspNetRoles;");
}
