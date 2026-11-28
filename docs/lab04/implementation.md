# ЛР №4 — Clean Architecture, CQRS, MediatR та MongoDB

## Мета і межі

На основі GameStoreReviews з ЛР №1 розроблено окремий сервіс Reviews. Orders (ADO.NET/Dapper) та Catalog (EF Core) не переписувалися. Назви `gameId` і `gameName` зберігають схему GameStore, відповідаючи `ProductId` і `ProductName` у прикладі методички. Реалізовано три доменні сутності: Review, Discussion, Message; Comment є вкладеним об'єктом.

## 1. Архітектура

```mermaid
flowchart TD
  WebApi --> Application
  WebApi --> Infrastructure
  Infrastructure --> Application
  Infrastructure --> Domain
  Application --> Domain
  Infrastructure --> MongoDB[(GameStoreReviews)]
```

Domain залежить лише від MongoDB.Bson для ObjectId (дозволено методичкою, с. 5), а не від MongoDB.Driver. Application визначає сценарії, DTO та інтерфейс читання. Infrastructure реалізує внутрішні інтерфейси, налаштовує BSON, індекси та збереження. WebApi є композиційним коренем; контролери отримують ISender. Reviews.Tests — окремий тестовий проєкт, не п'ятий шар бізнес-архітектури.

## 2. Domain

BaseEntity: ObjectId, CreatedAt, UpdatedAt, Version. Review має приватні setter-и, захищений від зовнішньої зміни масив коментарів, Edit та AddComment. Author, ReviewRating і ReviewText — незмінні Value Objects з порівнянням за компонентами. Рейтинг і текст зберігаються як скалярні BSON-поля, але перевіряються через відповідні VO. Author зберігається вкладеним документом. Рейтинг 1–5, текст 1–2000 символів, позитивний Int64 gameId, максимум 20 коментарів. Ідентичність автора не перевіряється зовнішньою системою автентифікації (це не завдання ЛР №4).

## 3. CQRS та pipeline

```mermaid
flowchart LR
  HTTP[Controller / ISender] --> L[Logging]
  L --> E[ExceptionHandling]
  E --> V[Validation]
  V --> P[Performance]
  P --> H[Handler]
  H --> W[IReviewRepository]
  H --> R[IReviewQueries]
  W --> M[(MongoDB)]
  R --> M
```

Create/Update/Delete мають окремі handlers; GetById/GetList використовують IReviewQueries. Інші дві сутності мають мінімальні Create/GetById. FluentValidation запускається асинхронно перед handler; збирає всі помилки. Асинхронна перевірка дубліката виконується тільки для синтаксично валідної команди, повертає 409 через ConflictException, а унікальний індекс захищає від гонки. Logging фіксує тип, результат, ідентифікатор або кількість, не тіло запиту. Performance вимірює handler та його I/O, попереджає при >500 мс. ExceptionHandling фіксує тип на Debug і повторно кидає виняток; HTTP-обробник класифікує його без stack trace у відповіді.

## 4. MongoDB і зворотна сумісність

- Singleton MongoDbContext створює один MongoClient на процес. MongoMappings реєструє BsonClassMap до першої операції. Приватні `_comments`, `_screenshots` зберігаються як `comments`, `screenshots`, без внутрішніх імен .NET. VO створюються через конструктори.
- Схема з ЛР №1 збережена: BSON Int64 `gameId`, ObjectId, `gameName`, `author.alias`, `rating`, `text`, `comments`, `discussionId`, `screenshots`, `playtimeHours`. Додано `author.userId`, `author.displayName`, `version`, `updatedAt` (null для початкових документів). Для старих авторів без ID використовується **синтетичний** `legacy:<alias>`, не ID зовнішнього акаунту. Значення регістрозалежні. Коментарі оновлюються server-side `$map` із `$mergeObjects`.
- Bootstrap створює/оновлює JSON Schema, доповнює старі документи серверним update pipeline, створює індекси та виконує bulk upsert фікстур за незмінними ObjectId. Існуючі документи не замінюються. Якщо історичні відгуки мають однакову пару gameId/userId, створення unique-індексу зупинить bootstrap; необхідний ручний розбір, автоматичного видалення немає. Видалені демо-фікстури можуть з'явитися знову при bootstrap (навчальне наповнення). Не використовуйте seed у робочій БД із реальними користувачами.
- `reviews_game_date` (gameId, createdAt, _id) і `messages_thread_date` збережені. Нові `reviews_text` (default_language none, підтримує пошук слів без англомовного stemming), `reviews_game_author_unique`, `discussions_game_date`. `$match`, `$sort`, `$skip`, `$limit`, `$project`, `$count` виконуються на сервері. Для читання вибираються лише потрібні DTO поля.
- Оновлення використовує `UpdateOneAsync` з фільтром `_id + version`, `$set` rating/text/updatedAt та `$inc` version. Не замінює документ, тому зберігає невідомі поля та посилання. Видалення теж перевіряє очікувану версію. При нульовому збігу — 409 (або 404, якщо документа вже немає для DELETE). Вбудовані коментарі зберігаються, окремий API редагування коментарів не додавався.
- `gs_reviews` зберігає CRUD-дозволи для трьох колекцій. `gs_reviews_init` отримує find/insert/update/createCollection/createIndex/listIndexes/collMod лише для цих колекцій. Root виконує одноразове створення ролей, не обслуговує запити API. Bootstrap запускається окремим процесом `--initialize-only`, далі `MongoDb__Initialize=false`. Альтернативно можна ввімкнути hosted service на старті з обліковим записом ініціалізації. Production вимикає автоматичне наповнення за замовчуванням.
- Health check — власна реалізація `IHealthCheck` через реальний MongoDB `ping` тим самим клієнтом; сторонній пакет AspNetCore.HealthChecks.MongoDb не додано, функціональний еквівалент. Connection URI передається з локального .env через environment; параметри maxPoolSize=50, serverSelectionTimeoutMS=5000. Секрети відсутні в коді.

## 5. REST API

| Метод | Шлях | Успіх |
|---|---|---|
| GET | /api/reviews?gameId=1&page=1&pageSize=20&search=тактика | 200 |
| GET | /api/reviews/{id} | 200 + ETag |
| POST | /api/reviews | 201 + Location |
| PUT | /api/reviews/{id} | 204 |
| DELETE | /api/reviews/{id}?expectedVersion=1 | 204 |
| POST, GET | /api/discussions, /api/discussions/{id} | 201, 200 |
| POST, GET | /api/messages, /api/messages/{id} | 201, 200 |
| GET | /health | 200 або 503 |

Приклад POST:
```json
{"gameId":1,"gameName":"Ashen Vale","authorId":"demo-unique","authorName":"Demo","rating":5,"text":"Good game"}
```
Приклад PUT: `{"rating":4,"text":"Updated","expectedVersion":0}`. GET надає ETag, клієнт передає очікувану версію в тілі PUT або query DELETE; If-Match не реалізований як альтернативний транспорт. Невалідні/доменні помилки — 400, відсутній ID — 404, дублікати та конфлікти версій — 409, помилка з'єднання або таймаут — 503, інші необроблені — 500. FluentValidation повертає ValidationProblemDetails; Swagger доступний на `/swagger`.

## 6. Версії й рішення

Сервіси net8.0, SDK 9.0.308, Aspire 9.5.2 збережено. Reviews використовує MongoDB.Driver/Bson 3.4.0, MediatR 12.4.1 (вбудована DI, без окремої залежності MediatR.Extensions.Microsoft.DependencyInjection та без необхідності ключа MediatR 13), FluentValidation 11.11.0, AutoMapper 15.1.4, Serilog.AspNetCore 8.0.3, Swashbuckle 6.9.0. AutoMapper 15 потребує дотримання ліцензійних умов Lucky Penny; за наявності правомірного ключа передати `LuckyPenny__LicenseKey`. Ключ не вигадано, ліцензію автоматично не отримано. Відновлення NuGet у поточному середовищі недоступне.

Aspire використовує зовнішній ресурс рядка підключення ReviewsMongo та той самий Compose MongoDB, а не другий контейнер. Запуск лише Reviews: `scripts/Start-Lab04.ps1`. Спільний запуск: `scripts/Start-Platform-Lab04.ps1`. Додаткові cursor pagination, replica set/transaction, caching, повний If-Match та повний CRUD Discussion/Message не реалізовано; це поза обов'язковим мінімумом.

## 7. Зміни попередніх файлів

`Platform.slnx` та AppHost — інтеграція; `.env.example` — новий секрет bootstrap; `db/p3/collections.js`, `seed.js`, `verify.js` — розширення схеми, сумісний seed і унікальний QA-автор; `scripts/access.js` — ідемпотентне оновлення ролі CRUD. `docs/mongodb-examples.json` не змінено; початкові дані нормалізуються під час seed. Orders, Catalog, SQL, compose.yaml і попередні звіти залишено без змін. Кореневий README доповнено. Старі недоліки Orders Generic Repository, непідтверджених міграцій EF Core, адміністративного підключення Catalog в автономній гілці Aspire не рефакторилися; спільний рекомендований скрипт використовує наявний SQL та обмежений Catalog login.

Фактичні перевірки і неперевірені сценарії: [test-results.md](test-results.md). Критерії: [acceptance-checklist.md](acceptance-checklist.md).
