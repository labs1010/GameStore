# ЛР №3 · Entity Framework Core

## Мета і завдання
Розробити окремий Catalog Web API на основі реляційної БД проєкту №2 ЛР №1. Зберегти Orders (ADO.NET/Dapper) і Reviews (MongoDB). Реалізувати Code First, Repository, Unit of Work, BLL/DTO, асинхронне REST API, валідацію, SQL-пагінацію, структуровані логи та специфікації.

## Архітектура
`Catalog.Api → Catalog.Bll → Catalog.Dal → Catalog.Domain`. Domain не має пакетів EF. BLL не використовує DbContext. API реєструє DI та виконує ініціалізацію лише в режимі підготовки. GenericRepository працює через DbSet, спеціальні репозиторії використовують LINQ EF Core. Усі репозиторії UnitOfWork мають спільний scoped DbContext. CreateAsync додає Game, GameDetail і GameGenre та викликає SaveChangesAsync лише один раз: EF зберігає граф атомарно. DbContext сам має властивості UoW, але тут виділено явний контракт відповідно до методички.

| Сутність | Призначення |
|---|---|
| Game | Id bigint, Name, Sku (унікальний), Price decimal(18,2), DeveloperId, PublisherId, аудит, RowVersion |
| GameDetail | GameId — одночасно PK/FK, Description, ReleaseDate (date) |
| Developer, Publisher | незалежні довідники, 1:N до Games |
| Genre | довідник жанрів |
| GameGenre | складений ключ GameId/GenreId та AddedAt; явна M:N |

ERD ЛР №1 збережено в `docs/catalog-erd.*`; оновлений ERD — `docs/lab03/catalog-erd.*`. Назви/ID десяти ігор і довідників узгоджені з оригінальним seed. FK між мікросервісами немає. Фізичний склад не потрібний для цифрових ігор. Домен перевіряє ціну, назву, SKU, допустимість зміни, змінює аудит; м'яке видалення виконує UPDATE, SKU залишається зарезервованим. Зміна ціни/даних використовує RowVersion із DTO та SQL-конкурентність; видалення використовує версію щойно завантаженої сутності. SKU незмінний після створення. Колекції захищені приватними полями.

## Code First та міграції
AppDbContext застосовує шість IEntityTypeConfiguration через ApplyConfigurationsFromAssembly. Fluent API задає довжини, decimal(18,2) (з розширенням у фінальному патчі), дату, CHECK, FK, індекси, defaults та rowversion. Фільтр IsDeleted застосовано для Games та пов'язаних GameGenres. Довідники фільтруються сервісом; API їх не редагує.

InitialCreate написано вручну, оскільки SDK відсутній у середовищі підготовки. Це EF Migration з атрибутом Migration, Designer, окремою зафіксованою моделлю та Snapshot. SQL-файл є ручним ідемпотентним еквівалентом, не результатом dotnet-ef. Перед здачею згенеруйте справжній SQL через команду нижче. Міграцію не перевірено виконанням на SQL Server.

**Чиста БД:** EF створює БД GameStoreCatalog (за наявності DDL-привілеїв), міграція створює шість таблиць, обмеження, SKU та початкові довідники. `Prepare-Lab03.ps1` виконує режим `--initialize-only` з адміністраторським з'єднанням, потім налаштовує gs_catalog для звичайних DML-запитів. Program.cs використовує MigrateAsync, не EnsureCreated.

**Перехід з ЛР №1:** збережіть резервну копію БД і старий `.env`, зупиніть інші процеси запису. Міграція перевіряє, що наявні всі шість таблиць або жодної. Для наявної схеми створює тимчасову еталонну схему lab03_expected, порівнює типи/nullable/identity/defaults, ключі та індекси, FK та їх delete action, CHECK; за відмінності відмовляється виконуватись. За збігу видаляє лише порожні еталонні таблиці, нормалізує назви PK/FK/CHECK, замінює унікальні constraints довідників еквівалентними unique indexes і додає SKU: nullable → GS-{Id} → NOT NULL → unique index. Перевіряє конфлікти фіксованих Id/Name довідників. EF фіксує історію лише після успіху транзакції. Користувацькі таблиці не видаляються, Id не змінюються. Навмисно заборонено Down для усиновленої схеми: відкат через резервну копію. Нестандартна/частково змінена схема, додаткові індекси, уже наявний SKU без історії — зупинка для ручного аналізу, а не примусова реєстрація baseline. Перед застосуванням до робочої БД виконайте Test-Lab03Sql.ps1.

```powershell
dotnet tool restore
dotnet ef migrations list --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api
dotnet ef migrations script --idempotent --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api --output Services/Catalog/Catalog.Dal/Migrations/Generated.sql
# З адміністраторським ConnectionStrings__CatalogDb:
dotnet ef database update --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api
# InitialCreate вже існує; НЕ додавайте його повторно.
```

HasData описує 3 developers, 2 publishers, 4 genres зі сталими датами. Для безпечного legacy-переходу їх вставлення в InitialCreate реалізовано умовним SQL замість безумовного InsertData. DbInitializer після MigrateAsync використовує транзакцію та SQL INSERT ... WHERE NOT EXISTS з IDENTITY_INSERT для 10 вихідних ігор і зв'язків. Збережено ID; змінені через API або видалені ігри не відновлюються. Demo seed вмикається лише в Development/не Production і потребує DDL/identity дозволів. Статичні довідники є частиною міграції та не вимикаються. Паралельний запуск міграцій кількома екземплярами не підтримується; міграції виконує один deployment process.

## Репозиторії та SQL
- GameRepository.GetWithDetailsAsync: Include/ThenInclude + AsSingleQuery; очікується 1 SQL-команда.
- GenreRepository.GetWithGamesAsync: спочатку відстежуваний Genre, потім Entry.Collection.Query.Include.LoadAsync; очікуються 2 SQL-команди.
- GameGenreRepository.GetRecentlyAddedAsync: Where по GenreId та AddedAt, OrderByDescending, Select Game, ToListAsync.
- GamesFilterSpec і GamesByGenreSpec описують критерії, Include, OrderBy/ThenBy, Skip/Take. Обидві виконуються одним механізмом WithSpecification. CountAsync використовує SpecificationEvaluator з evaluateCriteriaOnly; не враховує пагінацію. Список завантажує лише сторінку; DTO створюються після SQL. Кешування не додано: ЛР №2 не мала кешу, критерії №3 не вимагають, а кеш приховував би демонстраційні SQL-запити.

## API і контракти
Base URL: `http://localhost:5083` (Catalog), Orders: `http://localhost:5082`. Swagger: `/swagger`.

| Метод | URL | Успіх |
|---|---|---|
| GET | /api/games | 200 |
| GET | /api/games/{id} | 200 |
| GET | /api/games/{id}/details | 200 |
| POST | /api/games | 201 + Location |
| PUT | /api/games/{id} | 200 |
| PATCH | /api/games/{id}/price | 200 |
| DELETE | /api/games/{id} | 204 |
| GET | /api/games/recently-added?genreId=1&since=2020-01-01T00:00:00Z | 200 |
| GET | /api/games/by-genre/{id} | 200 |
| GET | /api/genres | 200 |
| GET | /api/genres/{id}/games | 200 |
| GET | /api/developers | 200 |
| GET | /api/publishers | 200 |

Список: page від 1 до 20 000 000 (запобігає переповненню Skip), pageSize 1..100, за замовчуванням 20; некоректні параметри → 400. search, minPrice, maxPrice, genreId, developerId, publisherId; sortBy = name/price; sortDir = asc/desc, регістр важливий. Вторинне сортування Id ASC. Метадані: items, totalCount, page, pageSize, totalPages, hasNext, hasPrevious (true для page>1). Порожня сторінка поза діапазоном дозволена. Невідомий genreId у списковому фільтрі — порожня колекція. Довідники містять лише кілька записів і повертаються без пагінації. RowVersion — Base64 у JSON; для PUT/PATCH передайте актуальне значення. POST не приймає RowVersion. SKU: 1..50 символів A-Z, 0-9, дефіс; після м'якого видалення не перевикористовується. Для перевірок є `Catalog.Api.http` та `Verify-Lab03.ps1`.

DataAnnotations перевіряють обов'язковість/довжину/діапазон; FluentValidation.ValidateAsync — формат SKU, узгодженість цін, точність, унікальність жанрів, сортування та дату. ValidationProblemDetails 400 для помилок полів. Глобальний IExceptionHandler: 404, 400, 409, 500; SQL 2601/2627 лише для індексу SKU перетворюється на ConflictException, інші DbUpdateException не маскуються. Конкурентність → 409. Serilog Console з CorrelationId, RequestPath, UserId (коли доступний), SQL категорією Information. Не ввімкнено sensitive data logging, не передаються stack trace чи секрети у 500. Відомі доменні помилки логуються як Warning; несподівані — Error. HTTP request logging є окремим підсумком.

AutoMapper 15.1.4 як в Orders. Для Community-ліцензії встановіть `AutoMapper__LicenseKey` (дійсний власний ключ); без ключа можливе попередження. Пакети зафіксовані; сервіси net8.0, global.json SDK 9.0.308, Aspire 9.5.2. Dockerfile використовує SDK/runtime 8.0, build context — корінь. Aspire може використовувати зовнішній Compose SQL (рекомендовано) або власний існуючий том gamestore-lab02-sql. Для власного локального Aspire Catalog використовує адміністративне з'єднання для міграцій, лише development; для звичайного запуску рекомендовано обмежений gs_catalog. Не запускайте два режими одночасно.

## Висновок
Підготовлено реалізацію всіх груп критеріїв ЛР №3 зі збереженням ADO.NET/Dapper та початкових SQL/MongoDB матеріалів. Фактичну компіляцію, виконання SQL, API і університетську оцінку потрібно підтвердити на Windows; див. test-results.md.
