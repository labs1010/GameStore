# Міграції Auth

InitialIdentity, Designer і snapshot написані вручну для EF Core 8/SQL Server. Схема містить стандартні Identity таблиці, RefreshTokens, унікальні нормалізовані email та hash. CLI/SQL не доступні в середовищі підготовки; потрібно перевірити `dotnet ef migrations has-pending-model-changes` та реальне застосування. Не видаляйте існуючі БД.
