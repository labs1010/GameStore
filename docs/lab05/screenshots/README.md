# Обов'язкові докази (методичка, стор. 16)

Знімки не створено: SDK та Docker недоступні в середовищі підготовки. Після запуску на Windows:

1. **01-resources.png** — Aspire Dashboard → Resources: sql, mongo, orders-api, catalog-api, reviews-api, aggregator, gateway Running/Healthy; database-init завершений успішно (Exited/Finished), логічні ресурси БД можуть мати інший статус. Не перезапускати bootstrap лише заради статусу Running.
2. **02-trace.png** — виконати один GET `/api/aggregator/orders/1/full` (або фактичний ID зі скрипта), відкрити Traces, розгорнути всі spans. Показати Gateway → Aggregator → Orders → SQL; паралельні Catalog → SQL та Reviews → MongoDB.
3. **03-structured-logs.png** — скопіювати X-Correlation-Id з відповіді, Structured logs → фільтр за властивістю CorrelationId, показати записи кількох сервісів, ServiceName та TraceId/SpanId. Не фотографувати секрети/вкладки Environment.
4. **04-partial-response.png** — Stop reviews-api у Dashboard, виконати Verify-Lab05.ps1 -ExpectPartial, показати HTTP 200, order/games/warnings. Після Start дочекатися health і повторити звичайний запит; circuit breaker може потребувати короткого часу на відновлення.
