# Захист лабораторної №7

## Контрольні питання (стор. 15)
1. **Які стратегії Standard Resilience Handler?** Rate limiter → total timeout → retry → circuit breaker → attempt timeout. Зовнішній обмежує весь запит, внутрішній — одну спробу.
2. **Exponential backoff та jitter?** Затримка між повторами зростає, випадкове зміщення розділяє клієнтів у часі, зменшує thundering herd — одночасну хвилю повторів.
3. **Стандартні налаштування breaker?** FailureRatio 0.1, MinimumThroughput 100, SamplingDuration 30 с, BreakDuration 5 с за методичкою. Для малого стенду зменшити throughput і налаштувати пороги відповідно до критичності та SLA.
4. **Три стани?** Closed пропускає запити; Open відхиляє без мережі; після BreakDuration Half-Open дозволяє пробу, успіх закриває, збій відкриває знову.
5. **Чому HTTP не повторює gRPC Unavailable?** HTTP може отримати 200, а статус помилки передано у trailers. Встановлюємо gRPC ServiceConfig/RetryPolicy з дозволеними кодами лише для read RPC; deadline спільний.
6. **Чому не додавати другий Standard Handler?** Вкладені стратегії множать повтори і таймаути. RemoveAllResilienceHandlers перед індивідуальним handler.
7. **Counter, Histogram, Gauge?** Counter накопичує події (створені замовлення), Histogram вимірює розподіл тривалостей (успіх і помилка), Gauge показує поточний стан (активні операції).
8. **Кардинальність?** Число унікальних комбінацій тегів. ID користувачів/запитів утворюють мільйони рядів, збільшують пам'ять і вартість. Теги operation/status обмежені; ID у logs/traces.
9. **Liveness vs readiness?** Liveness — процес живий, збій означає перезапуск. Readiness — здатність обробляти трафік, збій прибирає з маршрутизації без необхідності рестарту.
10. **Чому Redis Degraded?** Кеш не є джерелом істини; fallback до БД, сервіс готовий, HTTP 200. SQL/Mongo обов'язкові — Unhealthy/503.

## Виступ 3–5 хвилин
Мета — не допустити каскадних відмов GameStore та спостерігати стан сервісів. У попередній платформі було три мікросервіси, gateway, aggregator, gRPC і Redis. У Lab07 ми налаштували Polly у HTTP-клієнтах, окремий retry за gRPC статусами і логічний breaker, який зберігає стан між запитами. Orders обов'язковий, Catalog важливий, Reviews необов'язковий. При відмові Reviews Aggregator повертає замовлення з попередженням; при відмові Orders — 503. Redis fallback до БД.

Далі показати таблицю параметрів і `ClientPolicies.cs`, `GrpcClients.cs`, `OrderAggregator.cs`. Показати `OrderMetrics.cs` та виклик з OrdersController: після запису зростає counter, stopwatch вимірює і успіх, і помилку, gauge показує активні операції. У Dashboard знайти Polly та бізнес-метрики. Показати `SqlReadiness.cs`, `MongoReadiness.cs`, `OptionalRedis.cs`, `GrpcHealthChecks.cs`, `Extensions.cs` і AppHost. На живому стенді зупинити Redis: readiness Degraded, liveness 200. Зупинити SQL: readiness 503, liveness 200. Після відновлення — повторна перевірка. Не заявляти результати, які не виміряли.

## Файли для демонстрації
`Platform.Aggregator/Program.cs`, `Resilience/ClientPolicies.cs`, `Clients/GrpcClients.cs`, `Services/OrderAggregator.cs`, `HealthChecks/GrpcHealthChecks.cs`; `Services/Orders/Orders.Api/Metrics/OrderMetrics.cs`, `Controllers/OrdersController.cs`; `Platform.Caching/TwoLevelCache.cs`, `Platform.ServiceDefaults/Extensions.cs`, `OptionalRedis.cs`, `Platform.AppHost/AppHost.cs`.
