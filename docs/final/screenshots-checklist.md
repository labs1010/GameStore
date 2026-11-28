# Чекліст реальних скриншотів

Не містить згенерованих доказів. Знімати після успішного виконання, приховувати токени, паролі, connection strings, персональні дані. Для ЛР02–10 збережені окремі `docs/labXX/screenshots/README.md`.

| ЛР | Що продемонструвати |
|---|---|
| 01 | ERD обох SQL БД, Mongo collections/indexes, повторний seed, виконання процедур і Verify.ps1 |
| 02 | Aspire, Swagger, CRUD, транзакційний rollback, 400/404/409 |
| 03 | EF migrations, SQL таблиці/constraints, paging/filter, eager/explicit/M:N, Swagger |
| 04 | Mongo documents, indices, Swagger, валідатор, 409 stale version, повторний seed |
| 05 | Aspire Dashboard, Gateway, full order, часткова відповідь, trace і CorrelationId |
| 06 | Redis, gRPC trace, L1/L2 метрики, повторний GET і PUT → GET |
| 07 | Retry, breaker, degraded Redis, live/ready, metrics |
| 08 | RabbitMQ Management exchanges/queues/DLQ, зміна ціни/назви, незмінна історична ціна, повтор події, trace |
| 09 | Identity register/login/refresh, OAuth Code та client credentials, Keycloak realm/roles, RPT (без самого токена), фактична матриця 52 HTTP, ownership і відмова 401/403 |
| 10 | Справжній aspirate output, pods/services/PVC/Job, manual deployment, 2 replicas, port-forward GET, recovery і readiness, ConfigMap без секретів |

Зберігати також реальні `dotnet build/test` логи. Не подавати статичний аналіз як скриншот працюючої системи.
