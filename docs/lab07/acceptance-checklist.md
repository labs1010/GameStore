# Критерії автоперевірки (12)

Статус: реалізація в коді, структурна перевірка `python scripts/Test-Lab07Static.py`. Університетський checker та runtime не запускались.

| № | Критерій | Файл / клас / метод | Стан |
|---|---|---|---|
| 1 | Standard Resilience Handler без нашарування | Platform.ServiceDefaults/Extensions.cs AddServiceDefaults; Platform.Aggregator/Program.cs | код, статично |
| 2 | gRPC retry за статусами | Platform.Aggregator/Resilience/ClientPolicies.cs GrpcConfig, Program.cs ConfigureChannel | код, статично |
| 3 | Retry, breaker, timeout | ClientPolicies.cs ConfigureHttp, GrpcResilience.Build; Clients/GrpcClients.cs | код, статично |
| 4 | Різні політики | ClientPolicies.cs, кореневий README | код, статично |
| 5 | Redis graceful degradation | Platform.Caching/TwoLevelCache.cs GetOrCreateAsync, FlushAsync; Orders.Bll/Caching, Catalog.Bll/Caching, Reviews.Application/Caching ServiceCache.Create/CacheKeys; Aggregator/Services/OrderAggregator.cs | код; можливий ризик checker: спільний алгоритм у Platform.Caching |
| 6 | IMeterFactory і counters | Orders.Api/Metrics/OrderMetrics.cs, Catalog.Api/Metrics/CatalogMetrics.cs, Reviews.WebApi/Metrics/ReviewMetrics.cs; ServiceDefaults | код, статично |
| 7 | Histogram та gauge | ті самі класи, Begin/Operation.Dispose | код, статично |
| 8 | SQL/Mongo health | Orders.Api/HealthChecks/SqlReadiness.cs, Catalog.Api/HealthChecks/SqlReadiness.cs, Reviews.WebApi/HealthChecks/MongoReadiness.cs, Program.cs | код; власні IHealthCheck замість Xabaril |
| 9 | Redis Degraded | HealthChecks/RedisCacheHealthCheck.cs, Program.cs; ServiceDefaults/OptionalRedis.cs, Aggregator/Program.cs | код, статично |
| 10 | gRPC health protocol + Aggregator | Program.cs AddGrpcHealthChecks/MapGrpcHealthChecksService, Platform.Aggregator/HealthChecks/GrpcHealthChecks.cs | код, статично |
| 11 | liveness/readiness JSON | Platform.ServiceDefaults/Extensions.cs MapDefaultEndpoints/Options | код, статично |
| 12 | AppHost | Platform.AppHost/AppHost.cs WithHttpHealthCheck | код, статично; реальні стани Dashboard не підтверджені |

Повна відповідність методичці потребує runtime evidence: скриншоти, порівняння, фактичні переходи, робота при зупинці залежностей, Git remote. Не заявляти 12/12 балів до проходження checker.
