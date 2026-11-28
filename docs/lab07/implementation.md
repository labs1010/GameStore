# Реалізація Lab07

Розширено попередній GameStore, збережено REST, gRPC, YARP, SQL Server, MongoDB, Redis, DatabaseInit, міграції та всі попередні тести. Методичка: стор. 2–6 resilience; 7–9 бізнес-метрики; 9–12 health checks; 12–14 Dashboard і докази; 15 контрольні питання. Стан реалізації визначено статично, не підтверджено виконанням.

## Відмовостійкість
`Platform.Aggregator/Resilience/ClientPolicies.cs`: окремі HTTP політики та native gRPC retry, довгоживучі logical breakers. `Clients/GrpcClients.cs`: індивідуальний deadline; `OrderAggregator`: паралельні запити, 4 одночасні виклики на залежність у рамках одного агрегування, частковий результат без кешування, виключення програмування не маскуються як недоступність. HTTP-benchmark `transport=http-baseline` у Development без handler, `transport=http` з handler. `Lab07Faults` лише Development + явний прапорець, локальне керування; off/once/fail/delay. Fault injection лише для HTTP GET reviews; gRPC фізичний збій — зупинка ресурсу.

## Кеш
Єдиний `Platform.Caching/TwoLevelCache` з L1 SizeLimit 10000 KiB та політиками TTL/eviction, L2 IDistributedCache, cache-aside. `ServiceCache.Create` у трьох шарах формує реально використану конфігурацію. `CacheKeys` викликає кеш у бізнес-коді. Обмежено очікування Redis, обробляються RedisConnectionException/RedisTimeoutException, повтор інвалідації після запису. Відсутність Redis не блокує запуск за замовчуванням. Локальний L1 може бути короткочасно застарілим між репліками, pending invalidation в пам'яті не є durable outbox. RedisCache створює з'єднання ліниво; окремий multiplexer для PING. Міграція з Aspire Redis cache registration на AddStackExchangeRedisCache зроблена для контрольованих таймаутів, без додаткового контейнера.

## Health
SQL SELECT 1 + перевірка наявності таблиці з обмеженим SQL login, Mongo ping через існуючий IMongoClient, Redis ping зі статусом Degraded. Реалізовано власні IHealthCheck замість Xabaril (не додавалися невикористані пакети; поведінка еквівалентна за змістом, але якщо автоперевірка вимагає конкретні AddSqlServer/AddMongoDb/AddRedis, можливе незарахування). gRPC health стандартний, лише database checks. Aggregator: Orders Unhealthy, Catalog/Reviews Degraded; це статус агрегатора, не твердження про стан самих залежностей. Readiness JSON не містить секретів. Startup перевіряє критичні DB checks; Catalog migration / Mongo index setup відбуваються до відкриття сервера, зовнішній режим очікує підготовлені схеми. Gateway readiness перевіряє процес, не дублює downstream probes; AppHost очікує Orders та Aggregator, не чекає optional cache/reviews. HTTP 200 Degraded може відображатися Aspire як Healthy за HTTP-кодом — JSON є джерелом детального статусу; Dashboard потрібно перевірити реально.

```mermaid
flowchart LR
 O[Оркестратор] --> L[/health/live: self/]
 O --> R[/health/ready: self + DB + Redis + downstream/]
 O --> S[/health/startup: self + критична DB/]
 L -->|503| X[Перезапуск]
 R -->|503| Y[Виключити з трафіку]
 R -->|200 Degraded| Z[Продовжити роботу частково]
```

Попередні проблеми: покращено реєстрацію кешу та gRPC endpoints (опція Lab06:GrpcEndpoints поза Development, AppHost вмикає її); захист від повідомлення про rollback після commit у Orders. Generic Repository, EF migration і BSON serialization не переписано; потрібна перевірка на реальному стенді. Прив'язка Kestrel до localhost навмисна для локального стенду, не production/Kubernetes. Додаткові системи не встановлювались.
