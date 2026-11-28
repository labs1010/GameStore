# Захист ЛР №3

## Суть простими словами
У ЛР №2 ми самі писали SQL-запити й викликали процедури через ADO.NET/Dapper. У ЛР №3 описали таблиці як C# класи, а EF Core сам перетворює LINQ на SQL. Це як перекладач між об'єктами програми і таблицями. Catalog керує каталогом ігор, Orders залишився окремим сервісом замовлень.

## 11 контрольних питань
1. **Code First і Database First.** Code First: спочатку C# модель і конфігурації, за ними формується схема. Database First: схема вже є, інструмент створює класи. Міграція — версійована зміна схеми. Тут InitialCreate створює чисту схему або перевіряє й адаптує стару.
2. **IEntityTypeConfiguration.** Один клас на сутність: легше знайти ключ, довжину, індекс та зв'язок. AppDbContext підключає все однією командою ApplyConfigurationsFromAssembly.
3. **Явна M:N.** Гра має багато жанрів, жанр — багато ігор. GameGenre зберігає не лише два ключі, а й дату AddedAt. Неявний зв'язок без додаткової конфігурації не показує цю бізнес-інформацію окремою сутністю.
4. **Eager та Explicit Loading.** Eager Include одразу запитує гру з деталями, видавцем і жанрами; тут AsSingleQuery, очікуємо один SQL. Explicit спочатку читає жанр, потім окремо підвантажує ігри через Entry.Collection, очікуємо два SQL. Eager доречний, коли точно потрібні зв'язки; explicit — коли потрібність визначиться пізніше.
5. **Один SaveChangesAsync.** Репозиторії накопичують зміни в одному DbContext. Один SaveChanges фіксує граф у транзакції. Якщо FK не пройде, зміни всієї операції відкочуються. Інакше могла б залишитися гра без потрібних зв'язків.
6. **Методи замість setter.** Game.ChangePrice не дозволяє від'ємну ціну, Rename — порожню назву, SoftDelete не видаляє історію. Відкритий setter дозволив би обійти ці правила.
7. **До ToListAsync.** Where, OrderBy, Skip і Take стають частиною SQL; сервер повертає тільки потрібні рядки. Після ToListAsync дані вже завантажені в RAM, фільтрація в пам'яті марнує час і ресурси. CountAsync окремо рахує весь відфільтрований набір.
8. **DataAnnotations / FluentValidation.** Атрибути на DTO — прості вимоги (Required, Range). FluentValidation — складні правила, наприклад minPrice ≤ maxPrice, формат SKU, відсутність повторів жанрів. Обидва повертають 400 з переліком полів.
9. **Ручна валідація.** Старий FluentValidation.AspNetCore більше не підтримується; ручний ValidateAsync дозволяє асинхронні правила, контроль моменту валідації, CancellationToken та єдиний формат помилок.
10. **Ідемпотентний сідінг.** Повторний запуск не створює дублікати. HasData — версійовані довідники з фіксованими Id. DbInitializer вставляє лише відсутні записи; зберігає початкові ID, не перезаписує змінені ігри. У CI/CD можна безпечно повторити seed, а в Production demo seed вимкнено.
11. **Specification.** Замість великого LINQ у сервісі створюємо об'єкт із правилами відбору. GamesFilterSpec описує фільтри, сорт, сторінку; GamesByGenreSpec — інший критерій. Один репозиторій виконує обидві без змін. Зручно тестувати та повторно використовувати.

## Сценарій 3–5 хвилин (українською)
Мета роботи — реалізувати другий реляційний мікросервіс Catalog на EF Core. У першій лабораторній створили схему, у другій реалізували Orders з ADO.NET/Dapper, у третій описали сутності й зв'язки кодом. Покажу Game.cs: бізнес-правила захищені методами, а ціна має бути додатною. GameGenre має складений ключ і AddedAt, GameDetail — зв'язок один до одного. Fluent API окремо налаштовує кожну таблицю. InitialCreate підтримує чисту БД та перевірений за схемою перехід з ЛР №1. Далі GameRepository завантажує зв'язки одним запитом, GenreRepository — двома; третій репозиторій вибирає через GameGenre. UnitOfWork зберігає всі зміни один раз. BLL використовує DTO й AutoMapper, а API — асинхронні контролери. У Swagger покажу GET з пагінацією, сортуванням та фільтрацією, POST з 201 і дубль SKU з 409, некоректний POST з 400 та відсутній Id з 404. На консольних логах можна порівняти SQL для eager/explicit. Сервер виконує фільтри до ToListAsync, специфікації дозволяють повторно використати механізм відбору. Висновок: шари розділені, EF Core працює з SQL Server, попередні сервіси залишились незалежними. Фактичні результати демонструю після локального запуску, не заявляю неперевірених тестів.

## Які файли відкрити
1. Catalog.Domain/Game.cs, GameGenre.cs — бізнес-правила та M:N.
2. Catalog.Dal/AppDbContext.cs, Configurations/GameConfiguration.cs, Migrations/ — модель і міграції.
3. Catalog.Dal/Repositories/GameRepository.cs, GenreRepository.cs, GameGenreRepository.cs, UnitOfWork.cs.
4. Catalog.Bll/GameService.cs, CatalogProfile.cs, Dtos.cs, Validators.cs, Specifications/.
5. Catalog.Api/Controllers/GamesController.cs, GlobalExceptionHandler.cs, Program.cs, appsettings.json.
6. Catalog.Tests/SqlIntegrationTests.cs та Swagger/реальні логи.

## Демонстрація
Запустіть `scripts/Start-Lab03.ps1 -Prepare`, відкрийте Swagger. GET `/api/games?page=2&pageSize=5`; GET `/api/games?minPrice=10&maxPrice=30&sortBy=price&sortDir=desc`; GET `/api/games/by-genre/1`; GET `/api/games/1/details` (1 SQL); GET `/api/genres/1/games` (2 SQL). Створіть гру з нового uppercase SKU, 201; повторіть той самий JSON, 409; замініть name на порожнє, 400. GET id із Location, PATCH з RowVersion, DELETE, GET того самого Id 404. Використовуйте Verify-Lab03.ps1 для автоматичного сценарію.

## Шпаргалка
Entity — об'єкт, DbSet — доступ до таблиці, DbContext — сесія/ChangeTracker, ORM — перетворення об'єктів на SQL, migration — зміна схеми, FK — зовнішній ключ, UoW — спільна фіксація, DTO — контракт передачі даних, SKU — унікальний код, RowVersion — контроль паралельних змін, ProblemDetails — стандартна помилка, specification — опис запиту, Serilog — структуровані логи.
