# 15 критеріїв автоперевірки

Позначення: **Код** — реалізація присутня; **Статично** — перевірено структуру/конфігурацію скриптом; **Runtime?** — потрібна збірка, запуск та фактична перевірка. Університетська система не запускалася.

| № | Критерій | Файли / символи | Стан |
|---|---|---|---|
| 1 | Solution та references | Platform.slnx, всі *.csproj | Статично |
| 2 | SQL/Mongo та volumes | Platform.AppHost/AppHost.cs: AddSqlServer, AddMongoDB, WithDataVolume | Статично, runtime? |
| 3 | WithReference, WaitFor | AppHost.cs; WaitForCompletion(init) | Статично, runtime? |
| 4 | Інтеграція сервісів | Services/*/*Api/Program.cs, appsettings*.json; MongoDbContext | Статично, runtime? |
| 5 | Бізнес-логи і spans | Orders.Api/Controllers/OrdersController.cs; Catalog.Api/Controllers/GamesController.cs; Reviews.WebApi/Controllers/ReviewsController.cs; BusinessTelemetry | Код, runtime? |
| 6 | Serilog → OTel | Platform.ServiceDefaults/Extensions.cs: AddServiceDefaults, ActivityEnricher | Статично, runtime? |
| 7 | CorrelationId | ServiceDefaults/CorrelationIdMiddleware.cs, CorrelationIdHandler.cs; Gateway/Program.cs | Код, xUnit підготовлено |
| 8 | HTTP/SQL/Mongo + OTLP | ServiceDefaults/Extensions.cs: ConfigureOpenTelemetry; Reviews.Infrastructure/Persistence/MongoDbContext.cs | Статично, runtime? |
| 9 | YARP маршрути/кластери | Platform.ApiGateway/appsettings.json, Program.cs | Статична модель маршрутів, runtime? |
| 10 | Gateway логи | Platform.ApiGateway/Program.cs: proxy pipeline, GatewayMetrics | Код, runtime? |
| 11 | Typed clients | Platform.Aggregator/Clients/Clients.cs, Program.cs: AddHttpClient | Код, xUnit підготовлено |
| 12 | Task.WhenAll | Platform.Aggregator/Services/OrderAggregator.cs: GetFullOrderAsync | Код, barrier-тест підготовлено |
| 13 | Часткові відмови | OrderAggregator.SafeAsync, AggregatorController.Full | Код, xUnit підготовлено |
| 14 | Композитний DTO | Platform.Aggregator/DTOs/Contracts.cs: FullOrderDto | Код, xUnit підготовлено |
| 15 | README | README.md, scripts/Start-Lab05.ps1, Verify-Lab05.ps1 | Код/документація |

Докази: `static-checks.txt`, `environment-checks.txt`, `test-results.md`. Перевірка текстових маркерів не є доказом поведінки коду.
