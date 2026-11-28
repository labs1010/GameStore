# Перевірки Lab06

## Фактично виконано

- Розпаковано Lab05; проаналізовано методичку (14 сторінок) та 14 критеріїв порталу.
- `scripts/Test-Lab06Static.py` — перевірка структури, XML/JSON, зв'язків проєктів, наявності інтеграцій та збереження вихідних файлів. Результат: 36/36 статичних тверджень. Це не компіляція і не результати університетської автоперевірки.
- Збережено 251/251 файл Lab05, з них 220 без змін, 31 змінено. БД-скрипти, міграції, BSON-маппінг і попередні test methods збережено.
- `git diff --check`, створення/перевірка Git bundle та тест цілісності ZIP виконуються під час фінального пакування.
- Команди dotnet --info, tool restore, restore, build, test, docker --version, pwsh --version виконано як спроби. Усі завершилися `command not found` (127); подробиці в `environment-checks.txt`.

## Додані тести (не виконано в цьому середовищі)

| Файл | Сценарії |
|---|---|
| Platform.Tests/CacheTests.cs | подвійний промах, L1 без Redis/БД, L2 без БД, інвалідація під час concurrent read, Redis outage/recovery, TTL, розмір, відмова кешувати partial, cancellation, Meter |
| Platform.Tests/GrpcMappingTests.cs | BIGINT, decimal, RowVersion, несумісність зміненого номера поля (ізольовані wire bytes) |
| Platform.Tests/GrpcAggregationTests.cs | 4 варіанти повної/часткової агрегації з RpcException, OrdersUnavailableException |
| Services/Catalog/Catalog.Tests/GrpcTests.cs | gRPC TestServer transport, InvalidArgument, NotFound, BIGINT і decimal, CorrelationId у response metadata |

Загалом додано 10 тестів Fact та одну Theory (4 випадки), тобто 14 сценаріїв xUnit. Точний discovery count залежить від успішного build. Попередні тести HTTP, overlap barrier, cancellation та regression збережені. Реальний Redis, Kestrel, Aspire, SQL Server, MongoDB і OTLP не перевірено. PUT→GET, повний trace та benchmark підготовлено як локальні скрипти.

## Відтворення

```powershell
dotnet --info
dotnet tool restore
dotnet restore Platform.slnx
dotnet build Platform.slnx --no-restore
dotnet test Platform.slnx --no-build
.\scripts\Start-Lab06.ps1
```

В іншому PowerShell: `.\scripts\Verify-Lab06.ps1 -PutDemo`. Перевірки відмов і докази — `screenshots/README.md`. Benchmark — `benchmark-results.md`. Немає підстав називати роботу повністю підтвердженою, поки не пройдуть ці перевірки.
