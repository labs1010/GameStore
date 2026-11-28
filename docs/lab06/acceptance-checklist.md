# 14 критеріїв автоматичної перевірки

**Статус:** реалізація присутня у вихідному коді, структурні перевірки див. `static-checks.txt`. Жоден критерій не підтверджений університетським оцінювачем або фактичним запуском. Для 3, 6, 7, 14 основний алгоритм винесений у спільний Platform.Caching; можливе обмеження автоперевірки за шляхами, хоча адаптери лежать у Caching бізнес-шарів.

| № | Критерій | Файли / методи | Runtime доказ |
|---|---|---|---|
| 1 | Redis AppHost, persistent storage, references | `Platform.AppHost/AppHost.cs`: AddRedis/WithDataVolume/WaitFor | Redis Running |
| 2 | Protobuf Server/Client | 3 API `.csproj`, `Platform.Aggregator.csproj`, `Platform.slnx` | build/codegen |
| 3 | IMemoryCache, SizeLimit, eviction | `Platform.Caching/TwoLevelCache.cs`: StoreLocal; API Program.cs, бізнес Caching | CacheTests, health/cache |
| 4 | Cache-aside, predictable keys | `*/Caching/CacheKeys.cs`: ReadAsync; `TwoLevelCache.GetOrCreateAsync` | GET повторно |
| 5 | Інвалідація після запису | `GameService`, `OrderService`, 3 ReviewCommandHandler; `CacheKeys.InvalidateAsync` | PUT → GET |
| 6 | IDistributedCache + Aspire | Program.cs 4 застосунків; `TwoLevelCache` | Redis hit/fallback |
| 7 | L1 → L2 → DB | `TwoLevelCache.GetOrCreateAsync`, `*/Caching/CacheKeys.cs` | CacheTests |
| 8 | Доменні proto3 контракти | `Orders.Api/Protos/orders.proto`, `Catalog.Api/Protos/catalog.proto`, `Reviews.WebApi/Protos/reviews.proto` | GrpcMappingTests |
| 9 | gRPC adapters над BLL/CQRS | 3 `Grpc/*GrpcService.cs`, Program.cs AddGrpc/MapGrpcService | Catalog.Tests.GrpcTests |
| 10 | Typed gRPC + discovery | `Platform.Aggregator/Program.cs`, `Clients/GrpcClients.cs`, AppHost grpc endpoints | Dashboard trace |
| 11 | Task.WhenAll + partial | `Platform.Aggregator/Services/OrderAggregator.cs`: ReadAsync/SafeAsync | Verify -Failure Catalog/Reviews/Both |
| 12 | Redis агрегат короткий TTL | `OrderAggregator.GetFullOrderAsync`: 30 с, L1=0, warnings.Count==0 | benchmark cache |
| 13 | LoggingInterceptor | `Platform.ServiceDefaults/LoggingInterceptor.cs`; Program.cs | Structured logs |
| 14 | Meter hits/misses | `Platform.Caching/CacheMetrics.cs`; `Platform.ServiceDefaults/Extensions.cs`: AddMeter; бізнес Caching | CacheTests, Metrics |

Додатково: CorrelationIdHandler, client ActivitySource, `/health/cache`, логування, інструкції для скриншотів. Benchmark та докази в Dashboard не виконано в поточному середовищі.
