# Метрики та моніторинг

| Meter | Інструменти | Тип / теги |
|---|---|---|
| Orders.Api | orders.created, orders.confirmed, orders.completed, orders.cancelled | Counter, order.status (Draft, Submitted, Paid, Completed, Cancelled, unknown) |
| Catalog.Api | games.created, games.updated, games.deleted | Counter |
| Reviews.WebApi | reviews.created, reviews.updated, reviews.deleted | Counter |
| три бізнес-Meter | orders.operation.duration, catalog.operation.duration, reviews.operation.duration | Histogram, ms, operation, status (success/failure) |
| три бізнес-Meter | orders.operations.active, catalog.operations.active, reviews.operations.active | ObservableGauge, поточні активні операції запису |
| GameStore.Cache | cache.hits, cache.misses, cache.invalidations, cache.evictions, cache.local.size, cache.operation.duration | cache.level L1/L2 для hit/miss |
| Polly | resilience.polly.strategy.events, resilience.polly.strategy.attempt.duration, resilience.polly.pipeline.duration | pipeline.name, event.name, attempt.number де наявні |
| HTTP | http.client.request.duration (залежить від runtime/instrumentation) | HTTP client telemetry |

Інструменти Polly — очікувані назви методички, фактичний експорт ще не перевірено. `OnRetry`/`OnTimeout` — HTTP handler; `OnCircuitOpened`/`OnCircuitHalfOpened`/`OnCircuitClosed` — HTTP або логічний gRPC breaker. У Metrics фільтрувати pipeline.name, event.name, operation, status, order.status. У Structured logs шукати `Polly`, DownstreamService, CorrelationId і TraceId. Traces: Gateway → Aggregator → сервіс → БД, порівняти spans. Кореляційні ID залишаються в логах/трасах, не в metric tags. Лічильники бізнес-операцій зростають після успішного запису; невдала операція дає тільки histogram failure. Gauge читає Interlocked snapshot, не звертається до БД. Немає подвійного обліку переходу Submitted: Confirm і Status — альтернативні маршрути, конфлікт повторного переходу не збільшує counter.

Орієнтири навчального стенду (не вимірювання): у штатному стані retry/circuit events близькі до нуля, readiness Healthy (або Degraded для відсутнього Redis), активні операції після завершення — 0. Зростання помилок, p95, cache misses або постійний breaker Open потребує аналізу. Числові SLO визначити після вимірювання.
