# Матриця відповідності 14 критеріям
Усі скорочення шляхів Domain/Dal/Bll/Api означають `Services/Catalog/Catalog.<шар>/`. «Код наявний» не означає успішний runtime або автоперевірку університету.

| № | Критерій | Файл | Клас/метод | Перевірка | Фактичний стан |
|---:|---|---|---|---|---|
| 1 | Доменні інваріанти | Domain/Game.cs, AuditedEntity.cs | Game.ChangePrice, Rename, SoftDelete | DomainTests | Код наявний; виконання не перевірено |
| 2 | Окремі конфігурації | Dal/Configurations/*Configuration.cs, Dal/AppDbContext.cs | ApplyConfigurationsFromAssembly | модель, міграція | Код наявний; виконання не перевірено |
| 3 | 1:1, 1:N, M:N | Dal/Configurations/GameConfiguration.cs, GameGenreConfiguration.cs | HasOne/WithOne, HasMany, HasKey | CleanDatabaseAndQueries | Код наявний; виконання не перевірено |
| 4 | InitialCreate | Dal/Migrations/*, Platform.slnx, Catalog.Dal.csproj | InitialCreate.Up, Snapshot | CleanDatabaseAndQueries; LegacyMigrationPreservesIds | Код наявний; виконання не перевірено |
| 5 | Generic Repository та UoW | Dal/Repositories/GenericRepository.cs, UnitOfWork.cs | DbSet, SaveChangesAsync | ConstraintsAndConcurrency | Код наявний; виконання не перевірено |
| 6 | Три спеціальні репозиторії | Dal/Repositories/GameRepository.cs, GenreRepository.cs, GameGenreRepository.cs | GetWithDetailsAsync, GetWithGamesAsync, GetRecentlyAddedAsync | CleanDatabaseAndQueries (1/2 SQL) | Код наявний; виконання не перевірено |
| 7 | BLL/DTO/AutoMapper | Bll/GameService.cs, GenreService.cs, Dtos.cs, CatalogProfile.cs | CreateAsync, Mapper | DomainTests, RealApiLifecycle | Код наявний; виконання не перевірено |
| 8 | Async API, Swagger, статуси | Api/Controllers/*.cs, Api/Program.cs | CreatedAtAction, UseSwagger | ApiTests, RealApiLifecycle | Код наявний; виконання не перевірено |
| 9 | Два види сідінгу | Dal/Configurations/*, Dal/Seeding/DbInitializer.cs, Api/Program.cs | HasData, MigrateAsync, SeedAsync | CleanDatabaseAndQueries | Код наявний; виконання не перевірено |
| 10 | SQL paging/filter/sort | Bll/Specifications/GamesFilterSpec.cs, Dal/Repositories/GameRepository.cs | Where, OrderBy, Skip/Take, CountAsync | CleanDatabaseAndQueries | Код наявний; виконання не перевірено |
| 11 | DataAnnotations + FluentValidation | Bll/Dtos.cs, Validators.cs, Api/Controllers/GamesController.cs, Api/Program.cs | ValidateAsync, ValidationProblemDetails | ApiTests | Код наявний; виконання не перевірено |
| 12 | ProblemDetails | Api/GlobalExceptionHandler.cs, Dal/Repositories/UnitOfWork.cs | TryHandleAsync | ApiTests, ConstraintsAndConcurrency | Код наявний; виконання не перевірено |
| 13 | Serilog | Api/Program.cs, appsettings.json | UseSerilogRequestLogging, LogContext | перевірити консоль | Код наявний; виконання не перевірено |
| 14 | Specification pattern | Bll/Specifications/*.cs, Dal/Repositories/GameRepository.cs | WithSpecification, CountAsync | CleanDatabaseAndQueries, DomainTests | Код наявний; виконання не перевірено |

## Контрольні точки
- [ ] CleanDatabaseAndQueries: 6 таблиць, 10 ігор, 12 зв'язків, 1/2 SQL-запити, 2 специфікації, сторінки, фільтри.
- [ ] LegacyMigrationPreservesIds: перехід з ЛР №1, GS-1..GS-10, початкові ID.
- [ ] ConstraintsAndConcurrency: CHECK, unique SKU, відкат графа, rowversion.
- [ ] ApiTests + RealApiLifecycle + Verify-Lab03.ps1: 200/201/204/400/404/409, Location, ProblemDetails.
- [ ] Повторна ініціалізація: незмінна кількість записів.
- [ ] Orders: dotnet test і scripts/Test-Sql.ps1, ЛР №1 — Deploy/Verify.
- [ ] Swagger, реальні скриншоти та SQL-логи, GitHub PR.
