# 14 критеріїв автоматичної перевірки

Статус **Код** = наявна реалізація, перевірено структуру та вихідний текст; **не означає успішної компіляції або університетської автоперевірки**. Шляхи нижче відносно `Services/Reviews/`, якщо не зазначено інакше.

| № | Критерій | Файл / клас / метод | Статус | Локальна перевірка |
|---|---|---|---|---|
|1|4 шари і напрямок залежностей|`Platform.slnx`; `Reviews.*/*.csproj`|Код; XML перевірено|dotnet build, DomainAndApplicationDoNotReferenceOuterLayers|
|2|BaseEntity, інкапсуляція|`Reviews.Domain/Common/BaseEntity.cs`; `Entities/Review.cs` — Edit/AddComment; Discussion, Message|Код|DomainTests|
|3|ValueObject і 2–3 VO|`Reviews.Domain/Common/ValueObject.cs`; `ValueObjects/Author.cs` — Author, ReviewRating, ReviewText|Код|ValueObjectsCompareByValue|
|4|Внутрішні інтерфейси|`Reviews.Domain/Interfaces/IReviewRepository.cs`; `Reviews.Application/Common/Interfaces/IReviewQueries.cs`|Код|архітектурні перевірки|
|5|Create/Update/Delete та окремі handlers|`Reviews.Application/Reviews/Commands/*/*.cs` — відповідні CommandHandler.Handle|Код|MongoIntegrationTests|
|6|GetById/GetList, MongoDB пагінація|`Reviews.Application/Reviews/Queries/*/*.cs`; `Reviews.Infrastructure/Persistence/ReviewQueries.cs` — GetListAsync, GetByIdAsync|Код|live API test, сторінки 1/2|
|7|MediatR, scanning, порядок behaviors, DI|`Reviews.Application/DependencyInjection.cs` — AddApplication; `Reviews.Infrastructure/DependencyInjection.cs` — AddInfrastructure; WebApi Program.cs|Код|build та API тест|
|8|ValidationBehavior + FluentValidation|`Reviews.Application/Common/Behaviors/Behaviors.cs`; валідатори команд і запитів|Код|InvalidRatingStopsHandlerAndDatabase|
|9|LoggingBehavior, PerformanceBehavior|`Reviews.Application/Common/Behaviors/Behaviors.cs` — Handle|Код|лог локального API, warning >500ms|
|10|IOptions, BsonClassMap без атрибутів у Domain|`Reviews.Infrastructure/Persistence/MongoDbContext.cs`, `MongoMappings.cs` — Register|Код|LegacyBsonAndRoundTrip|
|11|MongoDB Driver, optimistic concurrency|`Reviews.Infrastructure/Persistence/ReviewRepository.cs` — UpdateAsync/DeleteAsync|Код|конкурентні PUT, stale 409|
|12|ISender, AutoMapper, Swagger|`Reviews.WebApi/Controllers/*.cs`, `Program.cs`; `Reviews.Application/Common/Models/ReviewProfile.cs`|Код|AutoMapperMapsNestedValues, Swagger, HTTP|
|13|ProblemDetails + MongoDB exceptions|`Reviews.WebApi/GlobalExceptionHandler.cs` — TryHandleAsync|Код|HTTP 400/404/409, окремо 503 при недоступній БД|
|14|Ідемпотентний seed, індекси, config|`Reviews.Infrastructure/Seeding/IndexCreationService.cs`, `LegacyCompatibility.cs`, `DataSeeders.cs`; `Reviews.WebApi/appsettings*.json`; scripts/Prepare-Lab04.ps1|Код|LiveApiLegacyCrudSearchConcurrencyAndSeed, повторний bootstrap|

Контрольні точки методички: с. 5 — збірка (не виконана); с. 7 — Rating=10 unit test (підготовлено); с. 12 — validation до handler (підготовлено); с. 14 — BSON Compass (потрібен запуск); с. 16 — 201 Location і Swagger (підготовлено); с. 17 — дублікат і 404 (підготовлено); с. 18 — індекси та повторний seed (підготовлено). С. 19 — реальні скриншоти: див. screenshots/README.md.
