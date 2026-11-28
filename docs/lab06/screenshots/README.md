# Докази виконання (реальні скриншоти ще не отримано)

Запустіть Docker Desktop і `./scripts/Start-Lab06.ps1`. Відкрийте Dashboard (URL з консолі, зазвичай http://localhost:15888). В іншому PowerShell `./scripts/Verify-Lab06.ps1 -PutDemo`.

1. `01-redis-running.png`: Resources, Redis Running.
2. `02-cache-hit-no-sql.png`: Traces, другий GET `/api/games/{id}` (з CorrelationId, що виводить скрипт), span кешу, відсутній SQL-span. Для гарантованого першого промаху: `Invoke-RestMethod -Method Post http://localhost:5083/health/cache/reset/catalog` перед Verify.
3. `03-grpc-trace.png`: GET агрегату з `bypassCache=true`, gateway → aggregator → gRPC client/server → БД. Перевірте `rpc.service`, `rpc.method`, CorrelationId, TraceId.
4. `04-cache-metrics.png`: Metrics → GameStore.Cache → cache.hits, cache.misses; обрати `cache.level` L1/L2. Structured logs — cache hit/miss.
5. `05-put-invalidation.png`: результат PUT → GET; логи Cache invalidated та нова ціна (скрипт відновлює попередню ціну в finally).
6. `06-redis-offline.png`: зупинити Redis через Dashboard; `./scripts/Verify-Lab06.ps1 -Failure Redis`; GET працює, `/health/cache` показує degraded (якщо відбувся Redis miss). Потім запустити Redis.
7. `07-partial-catalog.png`: зупинити Catalog через Dashboard; `./scripts/Verify-Lab06.ps1 -Failure Catalog`; order/reviews та warnings. `bypassCache=true` не дає старому агрегованому кешу приховати відмову. Потім запустити Catalog.
8. `08-protocol-benchmark.png`: результати benchmark без кешу та з кешем окремо (див. `benchmark-results.md`).

Не підміняти скриншоти схемами. Методичка вимагає 02, 03, 04 і порівняння HTTP/gRPC (08); інші — додаткові докази.
