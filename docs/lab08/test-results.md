# Результати перевірок ЛР №8

## Середовище

SDK dotnet, Docker, PowerShell відсутні. `curl` до api.nuget.org: DNS resolution failed. Тому dotnet --info, tool restore, restore, build, test, Aspire, SQL/Mongo/RabbitMQ та UI не виконані. Не створено штучних логів або скриншотів.

## Підготовлені xUnit сценарії (не запущені)

- Platform.Tests/Lab08EventTests.cs: 4 round-trip, malformed/missing ID/schema, 5 retry boundary, retry header, trace, version/routes.
- Catalog.Tests/Lab08PublishingTests.cs: успішний commit перед публікацією, конфлікт без публікації (mock UoW).
- Orders.Tests/Lab08SqlIntegrationTests.cs: реальні SQL transactions, конкурентний дублікат, stale, rollback, tombstone, окрема тестова БД через GAMESTORE_TEST_SQL.
- Reviews.Tests/Lab08MongoIntegrationTests.cs: реальні Mongo update-many, concurrent duplicate, stale, BSON Int64, довільні поля, окрема тестова БД через GAMESTORE_REVIEWS_TEST_URI.
- Попередні xUnit-тести збережено. Для реальних БД використовувати старі scripts/Test-Sql.ps1, Test-Lab03Sql.ps1, Test-Lab04Mongo.ps1.

## Що перевіряє Test-Lab08Events.ps1

Нову гру, локальну копію, ціну, одночасну зміну ціни та назви, відгук/обговорення, історію старого замовлення, ціну нового, tombstone (якщо без KeepDemoData). Polling з таймаутом, справжні ID та RowVersion; залишає тестові замовлення/відгуки як історію, не очищає БД.

## Що потребує реального запуску

Усі unit/integration tests, restore/build, брокерна доставка після рестарту, DLQ, retry при недоступності SQL, confirms та unroutable, RabbitMQ health, реальний OTLP trace, глибина DLQ, L1/L2 при відмові Redis, попередні лабораторні. Інструкції: screenshots/README.md. Не вважати статичну перевірку підтвердженням runtime.

## Фактично виконано: статичні перевірки

- Test-Lab08Static.py з початковим ZIP: 38/38. 23 csproj, граф посилань без циклів, JSON/XML, наявність реалізацій, 318/318 початкових файлів збережено (288 ідентичних, 30 змінених), початкові C# тести й EF migrations не змінено.
- Test-Lab07Static.py: 35/35 у вхідному та новому проєктах.
- Test-Lab05Static.py: 23/25 у вхідному та новому проєктах. Старі перевірки очікують лише два volume і незалежний ServiceDefaults, тоді як ЛР06–08 розширили платформу.
- Test-Lab06Static.py: 30/34 у вхідному, 29/34 у новому. Чотири старі невідповідності: Redis WaitFor (тепер опційний), прямі реєстрації Redis у Program.cs (винесено до OptionalRedis), старий шаблон L1/L2, кількість gRPC клієнтів. Додаткова статична невідповідність — буквальний шаблон `SaveChangesAsync(ct); if (cache ...` після додавання post-commit publisher; інвалідація в коді збережена. Це не доказ функціональної регресії.
- Test-Lab04Static.py: однакова зупинка на вимозі точного набору залежностей Reviews.Application (у ЛР06 додано Platform.Caching).
- node --check: db/p3/collections.js, scripts/access.js, scripts/reviews-init-access.js — успіх. git diff --check — без whitespace errors.

Додано Platform.Tests/Lab08RabbitIntegrationTests.cs: тест реального брокера у спеціальному vhost `gamestore-lab08-test` (не application vhost) перевіряє тимчасовий збій, успіх після retry, 4 спроби постійного тимчасового збою, malformed JSON, ізоляцію DLQ. Для запуску створити порожній окремий vhost та користувача з правами configure/write/read; передати URI через `$env:GAMESTORE_LAB08_TEST_AMQP` (без запису секрету в Git), виконати `dotnet test Platform.Tests --filter FullyQualifiedName~Lab08RabbitIntegrationTests`. DLQ тест не очищає. Не виконано тут. Confirm-before-Ack перевірено лише порядком викликів у коді, тест не моделює падіння між confirm та Ack.
