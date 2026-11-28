# Історична матриця приймання лабораторних №1–10

**Актуальна офіційна матриця:** [Final-v3 — 126 критеріїв](official-criteria-audit-v3.md). Нижче збережено попередню версію як довідку.

126 критеріїв зі скриншотів і наявних acceptance-checklist. Для Лаб. 02 використано її checklist та методичку, оскільки окремого скриншота критеріїв не надано. Шляхи від кореня репозиторію; каталог означає групу пов’язаних файлів. Статус «Код» не є підтвердженням компіляції, виконання або університетського бала. Лаб. 10 №1 — відкрита вимога.

## Лабораторна 01 (11 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Предметна область і 3 незалежні контексти | `README.md`; `docs/bounded-contexts.md` | Код/документація наявні; виконання не перевірено |
| 2 | Політика дублювання | `docs/duplication-policy.md` | Код/документація наявні; виконання не перевірено |
| 3 | Три самостійні БД без міжбазових FK | `db/p1/schema.sql`; `db/p2/schema.sql`; `db/p3/collections.js` | Код/документація наявні; виконання не перевірено |
| 4 | Проєкт 1: ≥4 таблиць, 1:1, 1:N, M:N | `db/p1/schema.sql`; `docs/orders-erd.png` | Код/документація наявні; виконання не перевірено |
| 5 | Ключі, обмеження, індекси | `db/p1/schema.sql` | Код/документація наявні; виконання не перевірено |
| 6 | Аудит, soft delete, оптимістична конкурентність | `db/p1/schema.sql` | Код/документація наявні; виконання не перевірено |
| 7 | 4–6 процедур, транзакційна зміна статусу | `db/p1/procedures.sql` | Код/документація наявні; виконання не перевірено |
| 8 | Проєкт 2: 4–6 сутностей, M:N із полем | `db/p2/schema.sql`; `docs/catalog-erd.png` | Код/документація наявні; виконання не перевірено |
| 9 | MongoDB: 3–4 колекції та три підходи | `db/p3/collections.js`; `docs/mongodb-examples.json` | Код/документація наявні; виконання не перевірено |
| 10 | Ідемпотентний seed усіх БД | `db/p1/seed.sql`; `db/p2/seed.sql`; `db/p3/seed.js` | Код/документація наявні; виконання не перевірено |
| 11 | Розгортання, README, ERD | `scripts/Deploy.ps1`; `scripts/Verify.ps1`; `README.md` | Код/документація наявні; виконання не перевірено |

## Лабораторна 02 (14 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Шари та DI | `Platform.slnx`; `Services/Orders/Orders.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 2 | Спільний контракт | `Services/Orders/Orders.Dal/Contracts.cs`; `Services/Orders/Orders.Dal/OrderRepository.cs`; `Services/Orders/Orders.Dal/RepositoryBase.cs` | Частково: спільне читання, mutable-контракт Orders; проєкція лише для читання |
| 3 | Чистий ADO.NET | `Services/Orders/Orders.Dal/CustomerRepository.cs` | Код/документація наявні; виконання не перевірено |
| 4 | Два Dapper-репозиторії | `Services/Orders/Orders.Dal/RepositoryBase.cs`; `Services/Orders/Orders.Dal/OrderRepository.cs` | Код/документація наявні; виконання не перевірено |
| 5 | Параметри і ресурси | `Services/Orders/Orders.Dal/RepositoryBase.cs`; `Services/Orders/Orders.Dal/CustomerRepository.cs`; `Services/Orders/Orders.Dal/UnitOfWork.cs` | Код/документація наявні; виконання не перевірено |
| 6 | Unit of Work | `Services/Orders/Orders.Dal/UnitOfWork.cs`; `Services/Orders/Orders.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 7 | DTO і профіль | `Services/Orders/Orders.Bll/Dtos.cs`; `Services/Orders/Orders.Bll/OrdersProfile.cs` | Код/документація наявні; виконання не перевірено |
| 8 | Транзакція | `Services/Orders/Orders.Bll/OrderService.cs`; `Services/Orders/Orders.Dal/UnitOfWork.cs`; `db/p1/procedures.sql` | Код/документація наявні; виконання не перевірено |
| 9 | Доменні винятки | `Services/Orders/Orders.Domain/Exceptions.cs`; `Services/Orders/Orders.Dal/RepositoryBase.cs` | Код/документація наявні; виконання не перевірено |
| 10 | Два рівні валідації | `Services/Orders/Orders.Bll/Dtos.cs`; `Services/Orders/Orders.Bll/OrderService.cs` | Код/документація наявні; виконання не перевірено |
| 11 | Контролери, Swagger | `Services/Orders/Orders.Api/Controllers/`; `Services/Orders/Orders.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 12 | ProblemDetails | `Services/Orders/Orders.Api/DomainExceptionHandler.cs`; `Services/Orders/Orders.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 13 | Aspire | `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |
| 14 | README | `README.md`; `docs/lab02/acceptance-checklist.md` | Код/документація наявні; виконання не перевірено |

## Лабораторна 03 (14 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Доменні інваріанти | `Services/Catalog/Catalog.Domain/Game.cs`; `Services/Catalog/Catalog.Domain/AuditedEntity.cs` | Код/документація наявні; виконання не перевірено |
| 2 | Окремі конфігурації | `Services/Catalog/Catalog.Dal/Configurations/`; `Services/Catalog/Catalog.Dal/AppDbContext.cs` | Код/документація наявні; виконання не перевірено |
| 3 | 1:1, 1:N, M:N | `Services/Catalog/Catalog.Dal/Configurations/GameConfiguration.cs`; `Services/Catalog/Catalog.Dal/Configurations/GameGenreConfiguration.cs` | Код/документація наявні; виконання не перевірено |
| 4 | InitialCreate | `Services/Catalog/Catalog.Dal/Migrations/`; `Services/Catalog/Catalog.Dal/Catalog.Dal.csproj`; `Platform.slnx` | Міграції та snapshot наявні; EF model diff не виконано |
| 5 | Generic Repository та UoW | `Services/Catalog/Catalog.Dal/Repositories/GenericRepository.cs`; `Services/Catalog/Catalog.Dal/Repositories/UnitOfWork.cs` | Код/документація наявні; виконання не перевірено |
| 6 | Три спеціальні репозиторії | `Services/Catalog/Catalog.Dal/Repositories/GameRepository.cs`; `Services/Catalog/Catalog.Dal/Repositories/GenreRepository.cs`; `Services/Catalog/Catalog.Dal/Repositories/GameGenreRepository.cs` | Код/документація наявні; виконання не перевірено |
| 7 | BLL/DTO/AutoMapper | `Services/Catalog/Catalog.Bll/GameService.cs`; `Services/Catalog/Catalog.Bll/GenreService.cs`; `Services/Catalog/Catalog.Bll/Dtos.cs`; `Services/Catalog/Catalog.Bll/CatalogProfile.cs` | Код/документація наявні; виконання не перевірено |
| 8 | Async API, Swagger, статуси | `Services/Catalog/Catalog.Api/Controllers/`; `Services/Catalog/Catalog.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 9 | Два види сідінгу | `Services/Catalog/Catalog.Dal/Configurations/`; `Services/Catalog/Catalog.Dal/Seeding/DbInitializer.cs`; `Services/Catalog/Catalog.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 10 | SQL paging/filter/sort | `Services/Catalog/Catalog.Bll/Specifications/GamesFilterSpec.cs`; `Services/Catalog/Catalog.Dal/Repositories/GameRepository.cs` | Код/документація наявні; виконання не перевірено |
| 11 | DataAnnotations + FluentValidation | `Services/Catalog/Catalog.Bll/Dtos.cs`; `Services/Catalog/Catalog.Bll/Validators.cs`; `Services/Catalog/Catalog.Api/Program.cs` | Код/документація наявні; виконання не перевірено |
| 12 | ProblemDetails | `Services/Catalog/Catalog.Api/GlobalExceptionHandler.cs`; `Services/Catalog/Catalog.Dal/Repositories/UnitOfWork.cs` | Код/документація наявні; виконання не перевірено |
| 13 | Serilog | `Services/Catalog/Catalog.Api/Program.cs`; `Services/Catalog/Catalog.Api/appsettings.json`; `Platform.ServiceDefaults/Extensions.cs` | Код/документація наявні; виконання не перевірено |
| 14 | Specification pattern | `Services/Catalog/Catalog.Bll/Specifications/`; `Services/Catalog/Catalog.Dal/Repositories/GameRepository.cs` | Код/документація наявні; виконання не перевірено |

## Лабораторна 04 (14 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | 4 шари і напрямок залежностей | `Services/Reviews/Reviews.Domain/Reviews.Domain.csproj`; `Services/Reviews/Reviews.Application/Reviews.Application.csproj`; `Services/Reviews/Reviews.Infrastructure/Reviews.Infrastructure.csproj`; `Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj`; `Platform.slnx` | Статично: дозволено спільну бібліотеку кешу, не зовнішній шар |
| 2 | BaseEntity, інкапсуляція | `Services/Reviews/Reviews.Domain/Common/BaseEntity.cs`; `Services/Reviews/Reviews.Domain/Entities/` | Код/документація наявні; виконання не перевірено |
| 3 | ValueObject і 2–3 VO | `Services/Reviews/Reviews.Domain/Common/ValueObject.cs`; `Services/Reviews/Reviews.Domain/ValueObjects/Author.cs` | Код/документація наявні; виконання не перевірено |
| 4 | Внутрішні інтерфейси | `Services/Reviews/Reviews.Domain/Interfaces/IReviewRepository.cs`; `Services/Reviews/Reviews.Application/Common/Interfaces/IReviewQueries.cs` | Код/документація наявні; виконання не перевірено |
| 5 | Create/Update/Delete та окремі handlers | `Services/Reviews/Reviews.Application/Reviews/Commands/` | Код/документація наявні; виконання не перевірено |
| 6 | GetById/GetList, MongoDB пагінація | `Services/Reviews/Reviews.Application/Reviews/Queries/`; `Services/Reviews/Reviews.Infrastructure/Persistence/ReviewQueries.cs` | Код/документація наявні; виконання не перевірено |
| 7 | MediatR, scanning, порядок behaviors, DI | `Services/Reviews/Reviews.Application/DependencyInjection.cs`; `Services/Reviews/Reviews.Infrastructure/DependencyInjection.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
| 8 | ValidationBehavior + FluentValidation | `Services/Reviews/Reviews.Application/Common/Behaviors/Behaviors.cs`; `Services/Reviews/Reviews.Application/Reviews/Commands/`; `Services/Reviews/Reviews.Application/Reviews/Queries/` | Код/документація наявні; виконання не перевірено |
| 9 | LoggingBehavior, PerformanceBehavior | `Services/Reviews/Reviews.Application/Common/Behaviors/Behaviors.cs` | Код/документація наявні; виконання не перевірено |
| 10 | IOptions, BsonClassMap без атрибутів у Domain | `Services/Reviews/Reviews.Infrastructure/Persistence/MongoDbContext.cs`; `Services/Reviews/Reviews.Infrastructure/Persistence/MongoMappings.cs` | Код/документація наявні; виконання не перевірено |
| 11 | MongoDB Driver, optimistic concurrency | `Services/Reviews/Reviews.Infrastructure/Persistence/ReviewRepository.cs` | Код/документація наявні; виконання не перевірено |
| 12 | ISender, AutoMapper, Swagger | `Services/Reviews/Reviews.WebApi/Controllers/`; `Services/Reviews/Reviews.WebApi/Program.cs`; `Services/Reviews/Reviews.Application/Common/Models/ReviewProfile.cs` | Код/документація наявні; виконання не перевірено |
| 13 | ProblemDetails + MongoDB exceptions | `Services/Reviews/Reviews.WebApi/GlobalExceptionHandler.cs` | Код/документація наявні; виконання не перевірено |
| 14 | Ідемпотентний seed, індекси, config | `Services/Reviews/Reviews.Infrastructure/Seeding/`; `Services/Reviews/Reviews.WebApi/appsettings.json` | Код/документація наявні; виконання не перевірено |

## Лабораторна 05 (15 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Solution та references | `Platform.slnx`; `Platform.AppHost/Platform.AppHost.csproj` | Код/документація наявні; виконання не перевірено |
| 2 | SQL/Mongo та volumes | `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |
| 3 | WithReference, WaitFor | `Platform.AppHost/AppHost.cs` | Код: WaitFor за критичними залежностями; запуск не перевірено |
| 4 | Інтеграція сервісів | `Services/Orders/Orders.Api/Program.cs`; `Services/Catalog/Catalog.Api/Program.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
| 5 | Бізнес-логи і spans | `Services/Orders/Orders.Api/Controllers/OrdersController.cs`; `Services/Catalog/Catalog.Api/Controllers/GamesController.cs`; `Services/Reviews/Reviews.WebApi/Controllers/ReviewsController.cs` | Код/документація наявні; виконання не перевірено |
| 6 | Serilog → OTel | `Platform.ServiceDefaults/Extensions.cs` | Код/документація наявні; виконання не перевірено |
| 7 | CorrelationId | `Platform.ServiceDefaults/CorrelationIdMiddleware.cs`; `Platform.ServiceDefaults/CorrelationIdHandler.cs`; `Platform.ApiGateway/Program.cs` | Код/документація наявні; виконання не перевірено |
| 8 | HTTP/SQL/Mongo + OTLP | `Platform.ServiceDefaults/Extensions.cs`; `Services/Reviews/Reviews.Infrastructure/Persistence/MongoDbContext.cs` | Код/документація наявні; виконання не перевірено |
| 9 | YARP маршрути/кластери | `Platform.ApiGateway/appsettings.json`; `Platform.ApiGateway/Program.cs` | Код/документація наявні; виконання не перевірено |
| 10 | Gateway логи | `Platform.ApiGateway/Program.cs` | Код/документація наявні; виконання не перевірено |
| 11 | Typed clients | `Platform.Aggregator/Clients/Clients.cs`; `Platform.Aggregator/Program.cs` | Код/документація наявні; виконання не перевірено |
| 12 | Task.WhenAll | `Platform.Aggregator/Services/OrderAggregator.cs` | Код/документація наявні; виконання не перевірено |
| 13 | Часткові відмови | `Platform.Aggregator/Services/OrderAggregator.cs` | Код/документація наявні; виконання не перевірено |
| 14 | Композитний DTO | `Platform.Aggregator/DTOs/Contracts.cs` | Код/документація наявні; виконання не перевірено |
| 15 | README | `README.md`; `scripts/Start-Lab05.ps1`; `scripts/Verify-Lab05.ps1` | Код/документація наявні; виконання не перевірено |

## Лабораторна 06 (14 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Redis AppHost, persistent storage, references | `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |
| 2 | Protobuf Server/Client | `Services/Orders/Orders.Api/Orders.Api.csproj`; `Services/Catalog/Catalog.Api/Catalog.Api.csproj`; `Services/Reviews/Reviews.WebApi/Reviews.WebApi.csproj`; `Platform.Aggregator/Platform.Aggregator.csproj`; `Platform.slnx` | Код/документація наявні; виконання не перевірено |
| 3 | IMemoryCache, SizeLimit, eviction | `Platform.Caching/TwoLevelCache.cs`; `Services/Orders/Orders.Bll/Caching/`; `Services/Catalog/Catalog.Bll/Caching/`; `Services/Reviews/Reviews.Application/Caching/` | Код: реалізація у Platform.Caching, адаптери у Caching/ |
| 4 | Cache-aside, predictable keys | `Platform.Caching/TwoLevelCache.cs`; `Services/Orders/Orders.Bll/Caching/CacheKeys.cs`; `Services/Catalog/Catalog.Bll/Caching/CacheKeys.cs`; `Services/Reviews/Reviews.Application/Caching/CacheKeys.cs` | Код/документація наявні; виконання не перевірено |
| 5 | Інвалідація після запису | `Services/Orders/Orders.Bll/OrderService.cs`; `Services/Catalog/Catalog.Bll/GameService.cs`; `Services/Reviews/Reviews.Application/Reviews/Commands/` | Код/документація наявні; виконання не перевірено |
| 6 | IDistributedCache + Aspire | `Platform.ServiceDefaults/OptionalRedis.cs`; `Platform.Caching/TwoLevelCache.cs`; `Services/Orders/Orders.Api/Program.cs`; `Services/Catalog/Catalog.Api/Program.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
| 7 | L1 → L2 → DB | `Platform.Caching/TwoLevelCache.cs`; `Services/Orders/Orders.Bll/Caching/`; `Services/Catalog/Catalog.Bll/Caching/`; `Services/Reviews/Reviews.Application/Caching/` | Код: L1/L2 із перевіркою покоління Redis; runtime не перевірено |
| 8 | Доменні proto3 контракти | `Services/Orders/Orders.Api/Protos/orders.proto`; `Services/Catalog/Catalog.Api/Protos/catalog.proto`; `Services/Reviews/Reviews.WebApi/Protos/reviews.proto` | Код/документація наявні; виконання не перевірено |
| 9 | gRPC adapters над BLL/CQRS | `Services/Orders/Orders.Api/Grpc/OrdersGrpcService.cs`; `Services/Catalog/Catalog.Api/Grpc/CatalogGrpcService.cs`; `Services/Reviews/Reviews.WebApi/Grpc/ReviewsGrpcService.cs` | Код/документація наявні; виконання не перевірено |
| 10 | Typed gRPC + discovery | `Platform.Aggregator/Program.cs`; `Platform.Aggregator/Clients/GrpcClients.cs` | Код/документація наявні; виконання не перевірено |
| 11 | Task.WhenAll + partial | `Platform.Aggregator/Services/OrderAggregator.cs` | Код/документація наявні; виконання не перевірено |
| 12 | Redis агрегат короткий TTL | `Platform.Aggregator/Services/OrderAggregator.cs` | Код/документація наявні; виконання не перевірено |
| 13 | LoggingInterceptor | `Platform.ServiceDefaults/LoggingInterceptor.cs`; `Services/Orders/Orders.Api/Program.cs`; `Services/Catalog/Catalog.Api/Program.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
| 14 | Meter hits/misses | `Platform.Caching/CacheMetrics.cs`; `Platform.ServiceDefaults/Extensions.cs` | Код/документація наявні; виконання не перевірено |

## Лабораторна 07 (12 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Standard Resilience Handler без нашарування | `Platform.ServiceDefaults/Extensions.cs`; `Platform.Aggregator/Program.cs` | Код/документація наявні; виконання не перевірено |
| 2 | gRPC retry за статусами | `Platform.Aggregator/Resilience/ClientPolicies.cs`; `Platform.Aggregator/Program.cs` | Код/документація наявні; виконання не перевірено |
| 3 | Retry, breaker, timeout | `Platform.Aggregator/Resilience/ClientPolicies.cs`; `Platform.Aggregator/Clients/GrpcClients.cs` | Код/документація наявні; виконання не перевірено |
| 4 | Різні політики | `Platform.Aggregator/Resilience/ClientPolicies.cs`; `README.md` | Код/документація наявні; виконання не перевірено |
| 5 | Redis graceful degradation | `Platform.Caching/TwoLevelCache.cs`; `Services/Orders/Orders.Bll/Caching/`; `Services/Catalog/Catalog.Bll/Caching/`; `Services/Reviews/Reviews.Application/Caching/`; `Platform.Aggregator/Services/OrderAggregator.cs` | Код: fallback до БД; спільний алгоритм поза BLL |
| 6 | IMeterFactory і counters | `Services/Orders/Orders.Api/Metrics/OrderMetrics.cs`; `Services/Catalog/Catalog.Api/Metrics/CatalogMetrics.cs`; `Services/Reviews/Reviews.WebApi/Metrics/ReviewMetrics.cs` | Код/документація наявні; виконання не перевірено |
| 7 | Histogram та gauge | `Services/Orders/Orders.Api/Metrics/OrderMetrics.cs`; `Services/Catalog/Catalog.Api/Metrics/CatalogMetrics.cs`; `Services/Reviews/Reviews.WebApi/Metrics/ReviewMetrics.cs` | Код/документація наявні; виконання не перевірено |
| 8 | SQL/Mongo health | `Services/Orders/Orders.Api/HealthChecks/SqlReadiness.cs`; `Services/Catalog/Catalog.Api/HealthChecks/SqlReadiness.cs`; `Services/Reviews/Reviews.WebApi/HealthChecks/MongoReadiness.cs` | Код/документація наявні; виконання не перевірено |
| 9 | Redis Degraded | `Platform.ServiceDefaults/OptionalRedis.cs`; `Services/Orders/Orders.Api/HealthChecks/RedisCacheHealthCheck.cs`; `Services/Reviews/Reviews.WebApi/HealthChecks/RedisCacheHealthCheck.cs` | Код/документація наявні; виконання не перевірено |
| 10 | gRPC health protocol + Aggregator | `Platform.Aggregator/HealthChecks/GrpcHealthChecks.cs`; `Services/Orders/Orders.Api/Program.cs`; `Services/Catalog/Catalog.Api/Program.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
| 11 | liveness/readiness JSON | `Platform.ServiceDefaults/Extensions.cs` | Код/документація наявні; виконання не перевірено |
| 12 | AppHost | `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |

## Лабораторна 08 (13 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | RabbitMQ, volume, Management UI | `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |
| 2 | Aspire client / 7.x / health | `Platform.EventBus/Platform.EventBus.csproj`; `Services/Orders/Orders.Api/Program.cs`; `Services/Catalog/Catalog.Api/Program.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
| 3 | Топологія | `Platform.EventBus/Topology/Topology.cs` | Код/документація наявні; виконання не перевірено |
| 4 | Immutable events | `Platform.EventBus/Events/IntegrationEvent.cs` | Код/документація наявні; виконання не перевірено |
| 5 | Persistent JSON publisher | `Platform.EventBus/Publishing/RabbitMqEventPublisher.cs`; `Services/Catalog/Catalog.Api/IntegrationEvents/PublishingRegistration.cs` | Код/документація наявні; виконання не перевірено |
| 6 | Після збереження | `Services/Catalog/Catalog.Bll/GameService.cs`; `Services/Orders/Orders.Bll/OrderService.cs` | Код/документація наявні; виконання не перевірено |
| 7 | BackgroundService, manual ack | `Platform.EventBus/Consumers/CatalogEventsConsumer.cs`; `Services/Orders/Orders.Api/IntegrationEvents/`; `Services/Reviews/Reviews.WebApi/IntegrationEvents/` | Код/документація наявні; виконання не перевірено |
| 8 | Ack/Nack | `Platform.EventBus/Consumers/CatalogEventsConsumer.cs` | Код/документація наявні; виконання не перевірено |
| 9 | Idempotency | `Services/Orders/Orders.Api/IntegrationEvents/GameProjectionHandler.cs`; `Services/Orders/Orders.Dal/UnitOfWork.cs`; `db/p1/lab08-events.sql`; `Services/Reviews/Reviews.Infrastructure/Persistence/GameNameProjection.cs` | Частково: SQL транзакція; Mongo транзакція лише replica set/sharded, standalone replay-safe |
| 10 | Реплікація | `Services/Orders/Orders.Dal/UnitOfWork.cs`; `Services/Reviews/Reviews.Infrastructure/Persistence/GameNameProjection.cs` | Код/документація наявні; виконання не перевірено |
| 11 | Retry count/max | `Platform.EventBus/Consumers/CatalogEventsConsumer.cs` | Код/документація наявні; виконання не перевірено |
| 12 | Trace | `Platform.EventBus/Tracing/TracePropagation.cs`; `Platform.ServiceDefaults/Extensions.cs` | Код/документація наявні; виконання не перевірено |
| 13 | Логи | `Platform.EventBus/Publishing/RabbitMqEventPublisher.cs`; `Platform.EventBus/Consumers/CatalogEventsConsumer.cs` | Код/документація наявні; виконання не перевірено |

## Лабораторна 09 (13 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Auth Identity та окрема БД | `Services/Auth/Auth.Api/Program.cs`; `Services/Auth/Auth.Api/Migrations/`; `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |
| 2 | JWT 15 хв, refresh 7 днів, rotation | `Services/Auth/Auth.Api/Services/JwtTokenService.cs` | Код/документація наявні; виконання не перевірено |
| 3 | Register/login/refresh/revoke/logout | `Services/Auth/Auth.Api/Controllers/AuthController.cs` | Код/документація наявні; виконання не перевірено |
| 4 | Email і password flows | `Services/Auth/Auth.Api/Controllers/AuthController.cs`; `Services/Auth/Auth.Api/Services/EmailService.cs` | Код/документація наявні; виконання не перевірено |
| 5 | User/Admin, /users | `Services/Auth/Auth.Api/Controllers/UsersController.cs` | Код/документація наявні; виконання не перевірено |
| 6 | Gateway + JWT | `Platform.ApiGateway/appsettings.json`; `Platform.Security/Security.cs` | Код/документація наявні; виконання не перевірено |
| 7 | Duende + EF stores | `Platform.IdentityServer/Program.cs`; `Platform.IdentityServer/Data/Seeder.cs`; `scripts/Initialize-Lab09Migrations.ps1`; `Platform.AppHost/AppHost.cs` | Частково: EF stores є, 3 міграції Duende треба згенерувати |
| 8 | ApiResources, scopes, clients | `Platform.IdentityServer/Configuration/OAuthConfig.cs`; `Platform.IdentityServer/Configuration/RoleScopeValidator.cs` | Код/документація наявні; виконання не перевірено |
| 9 | Scope policies | `Platform.Security/Security.cs`; `Platform.Aggregator/Clients/ServiceTokenProvider.cs`; `Platform.IdentityServer/Configuration/RoleScopeValidator.cs` | Код: role-based обмеження видачі scope; OAuth runtime не перевірено |
| 10 | Keycloak Aspire | `Platform.AppHost/AppHost.cs` | Код/документація наявні; виконання не перевірено |
| 11 | Pulumi realm, scopes, roles | `infra/keycloak/Program.cs` | Код: composite roles додано; Pulumi preview/up не виконано |
| 12 | Pulumi clients/users | `infra/keycloak/Factories/ClientFactory.cs`; `infra/keycloak/Program.cs` | Код/документація наявні; виконання не перевірено |
| 13 | RequirePermission | `Platform.Security/Security.cs`; `Services/Orders/Orders.Api/Controllers/`; `Services/Catalog/Catalog.Api/Controllers/`; `Services/Payments/Payments.Api/Controllers/PaymentsController.cs`; `scripts/Test-Lab09Permissions.ps1`; `scripts/Check-FinalStatic.py` | Статично 52/52 очікуваних дозволів; HTTP не виконано |

## Лабораторна 10 (6 критеріїв)

| № | Критерій | Фактичні шляхи | Стан |
|---|---|---|---|
| 1 | Справжня генерація Aspirate | `Platform.AppHost/aspirate-output/`; `scripts/Generate-Lab10Aspirate.ps1`; `Platform.AppHost/Lab10KubernetesProfile.cs` | НЕ ЗАВЕРШЕНО: реальних згенерованих маніфестів немає |
| 2 | Багатоетапні Dockerfile Catalog/Gateway | `Services/Catalog/Catalog.Api/Dockerfile`; `Platform.ApiGateway/Dockerfile` | Код/документація наявні; виконання не перевірено |
| 3 | Deployment, replicas, probes | `deploy/k8s/catalog-api-deployment.yaml`; `deploy/k8s/gateway-deployment.yaml` | Код/документація наявні; виконання не перевірено |
| 4 | ClusterIP і DNS | `deploy/k8s/catalog-api-service.yaml`; `deploy/k8s/gateway-service.yaml`; `deploy/k8s/infrastructure/` | Код/документація наявні; виконання не перевірено |
| 5 | ConfigMap та Secrets поза Git | `deploy/k8s/configmap.yaml`; `deploy/k8s/README.md`; `scripts/New-Lab10Secrets.ps1` | Код/документація наявні; виконання не перевірено |
| 6 | Health endpoints у всіх середовищах | `Platform.ServiceDefaults/Extensions.cs`; `Services/Orders/Orders.Api/Program.cs`; `Services/Catalog/Catalog.Api/Program.cs`; `Services/Reviews/Reviews.WebApi/Program.cs` | Код/документація наявні; виконання не перевірено |
