# GameStore — Лабораторні №1–10

## Фінальний аудит

**Final-v3.** Для публікації без локальної збірки: [GitHub quickstart](docs/final/github-quickstart.md). [Офіційна матриця 126 критеріїв](docs/final/official-criteria-audit-v3.md), [звіт v3](docs/final/final-v3-report.md), [відкриті вимоги](docs/final/known-issues.md). Для фактичного запуску: [інструкція](docs/final/setup-guide.md), `scripts/Verify-AllLabs.ps1`. Історичні інструкції нижче збережено; їхні попередні результати не є доказами фінальної компіляції.

## Лабораторна №6: gRPC та дворівневе кешування

Потрібні .NET SDK 9.0.308 (також runtime 8.0), Docker Desktop та PowerShell. Зупиніть попередній AppHost перед запуском. Збережено попередні volumes SQL Server і MongoDB; додано один Redis. У корені:

```powershell
dotnet --info
dotnet tool restore
dotnet restore Platform.slnx
dotnet build Platform.slnx --no-restore
dotnet test Platform.slnx --no-build
.\scripts\Start-Lab06.ps1
```

В іншому вікні PowerShell:

```powershell
.\scripts\Verify-Lab06.ps1 -PutDemo
```

Gateway: `http://localhost:5000`; Dashboard: URL в консолі AppHost; gRPC (Development): окремі локальні HTTP/2 endpoints 5182–5184. REST 5082–5084, Aggregator 5085. `Start-Lab06.ps1 -ExternalCompose` використовує існуючі БД Compose. `-DisableCache` — контрольний benchmark; `-Transport http` — порівняльний режим Development (за замовчуванням gRPC).

Деталі: [реалізація](docs/lab06/implementation.md), [критерії](docs/lab06/acceptance-checklist.md), [захист](docs/lab06/defense.md), [тести](docs/lab06/test-results.md), [benchmark](docs/lab06/benchmark-results.md), [скриншоти](docs/lab06/screenshots/README.md). Статична перевірка виконана, запуск/компіляція та докази Dashboard ще потребують локального підтвердження. Git-історія — `GameStore-Lab06.bundle`.

---

# GameStore — ЛР 1–5 (.NET Aspire)

ЛР №5: єдина мікросервісна платформа цифрового магазину. Збережено попередні реалізації, SQL/Mongo-скрипти, міграції, тести й документацію. Підготовлений вихідний код; збірка та реальний запуск не підтверджені в середовищі без SDK і Docker.

## Швидкий запуск ЛР 5 (Windows PowerShell)

Потрібні .NET SDK 9.0.308 (або сумісний patch за global.json), .NET 8 runtime, Docker Desktop у режимі Linux containers. Відкрити термінал у корені GameStore. Перший запуск відновить NuGet-пакети та використає наявні образи SQL Server/MongoDB, якщо вони завантажені. Не запускати Compose та оркестровані БД одночасно.

```powershell
dotnet --info
dotnet tool restore
dotnet restore Platform.slnx
dotnet build Platform.slnx
dotnet test Platform.slnx
powershell -ExecutionPolicy Bypass -File .\scripts\Start-Lab05.ps1
```

Скрипт створює `.env` лише якщо його немає, записує Aspire user-secrets і зупиняє попередні Compose-контейнери без видалення даних. Після першого налаштування можна виконувати `dotnet run --project Platform.AppHost`, якщо Compose зупинений. У Dashboard дочекатися Running/Healthy; database-init має завершитися з кодом 0. Публічний Gateway: http://localhost:5000. Якщо порт зайнятий, звільнити його або змінити launchSettings і порт AppHost узгоджено.

**У другому PowerShell:**

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab05.ps1 -Crud
# Після Stop reviews-api у Dashboard:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab05.ps1 -ExpectPartial
# Після Start reviews-api та відновлення:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab05.ps1
```

Скрипт автоматично обирає наявне замовлення, перевіряє маршрути, CorrelationId, композит та, за -Crud, створює/змінює/видаляє тестового покупця. Окремо у Dashboard перевірити /health кожного API та Traces/Structured logs. Для одного trace виконати `curl.exe -i http://localhost:5000/api/aggregator/orders/1/full` (ID можна змінити). Для повторного використання існуючих даних ЛР 1–4: зупинити AppHost і виконати `powershell -ExecutionPolicy Bypass -File .\scripts\Start-Lab05.ps1 -ExternalCompose`. Цей режим підготує старі БД через попередні скрипти, а AppHost використає зовнішні рядки підключення. Жоден режим не видаляє volumes.

### Матеріали ЛР5

- [Реалізація та діаграми](docs/lab05/implementation.md)
- [15 критеріїв](docs/lab05/acceptance-checklist.md)
- [Підготовка до захисту / 11 питань](docs/lab05/defense.md)
- [Фактичні перевірки](docs/lab05/test-results.md)
- [Скриншоти — інструкція](docs/lab05/screenshots/README.md)
- `scripts/Lab05.http` — демонстраційні запити.

Git-історію містить `GameStore-Lab05.bundle` (локальний коміт у feature/lab05-microservices-platform). За потреби відновити Git у нову папку: `git clone -b feature/lab05-microservices-platform GameStore-Lab05.bundle GameStore-git`. Попередні bundle збережено. Публікація на GitHub не виконувалась.

---

# Попередні лабораторні роботи (збережена документація ЛР 1–4)

# GameStore — лабораторні роботи №1–4

## ЛР №4 — Reviews: Clean Architecture + CQRS + MongoDB

Реалізація: [опис](docs/lab04/implementation.md), [14 критеріїв](docs/lab04/acceptance-checklist.md), [захист і 10 контрольних питань](docs/lab04/defense.md), [фактичні перевірки](docs/lab04/test-results.md), [скриншоти](docs/lab04/screenshots/README.md).

```text
Reviews.WebApi → Reviews.Application → Reviews.Domain
       ↓                ↑                    ↑
       └────── Reviews.Infrastructure ──────┘ → MongoDB
```

### Швидкий запуск тільки Reviews (PowerShell, Windows)

Потрібні .NET SDK 9.0.308 або сумісний patch .NET 9.0.3xx, .NET 8 runtime/targeting pack, Docker Desktop з Compose. Запускайте з кореня GameStore. Якщо вже існують томи попередніх лабораторних, використайте **той самий локальний `.env`**, інакше старі паролі не збігатимуться. Не запускайте `docker compose down -v`.

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\Start-Lab04.ps1
```

Скрипт запускає лише MongoDB, готує схему, індекси й seed, запускає API з обмеженим CRUD-логіном. Swagger: http://localhost:5084/swagger; health: http://localhost:5084/health.

У другому PowerShell з того ж кореня:

```powershell
.\scripts\Verify-Lab04.ps1
```

Для повної перевірки збірки та тестів:

```powershell
dotnet --info
dotnet restore Platform.slnx
dotnet build Platform.slnx --no-restore
dotnet test Platform.slnx --no-build
.\scripts\Test-Lab04Mongo.ps1
```

Інтеграційний тест створює ізольовану випадкову тестову БД та видаляє лише її. Якщо змінна `GAMESTORE_REVIEWS_TEST_URI` відсутня, цей тест пропускається, а не позначається як успішний. Для спільного запуску трьох API в Aspire: `.\scripts\Start-Platform-Lab04.ps1` (також SQL Server, може потребувати більше дискового простору). Існуючий Compose volume MongoDB пере використовується. Якщо Docker недоступний, налаштуйте локальний MongoDB URI з правами init, запустіть `dotnet run --project Services/Reviews/Reviews.WebApi --no-launch-profile -- --initialize-only`, після чого вкажіть CRUD URI та `MongoDb__Initialize=false`.

Для AutoMapper 15 за наявності правомірного ключа Lucky Penny передайте локально `$env:LuckyPenny__LicenseKey`. Ключі не включено. MediatR 12.4.1 не використовує механізм ключа MediatR 13. Не публікуйте `.env`.

---

## Збережена документація ЛР №1–3

# GameStore · Лабораторна робота №3

**Тема:** ASP.NET. Тришарова архітектура на базі Entity Framework Core. Catalog реалізує каталог цифрових ігор на SQL Server; Orders (ADO.NET/Dapper) та Reviews (MongoDB) з ЛР №1–2 збережені. Див. [реалізацію](docs/lab03/implementation.md), [14 критеріїв](docs/lab03/acceptance-checklist.md), [захист](docs/lab03/defense.md), [фактичні перевірки](docs/lab03/test-results.md) та [скриншоти](docs/lab03/screenshots/README.md).

## Швидкий запуск на Windows 11 (лише SQL Server + Catalog)

Потрібні SDK 9.0.308 (global.json), .NET 8 runtime, Docker Desktop у режимі Linux containers. **Якщо вже є том Compose з попередніх робіт, скопіюйте старий `.env` локально в новий корінь або перенесіть нові файли в існуючий репозиторій, не замінюючи `.env`.** Не видаляйте томи; резервна копія перед міграцією. Для перевірки legacy-переходу спочатку виконайте SQL-тести на окремих тестових БД.

```powershell
# З кореня GameStore
Set-ExecutionPolicy -Scope Process Bypass
dotnet --info
dotnet tool restore
dotnet restore Platform.slnx
dotnet build Platform.slnx --no-restore
dotnet test Platform.slnx --no-build
.\scripts\Test-Lab03Sql.ps1
.\scripts\Start-Lab03.ps1 -Prepare
```

Відкрити http://localhost:5083/swagger/index.html. В іншому PowerShell з того самого кореня:

```powershell
.\scripts\Verify-Lab03.ps1
dotnet ef migrations script --idempotent --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api --output Services/Catalog/Catalog.Dal/Migrations/Generated.sql
```

Запуск усієї платформи (після зупинки окремого Catalog, Ctrl+C): `.\scripts\Start-Platform-Lab03.ps1`. Він використовує один SQL Server Compose для обох API; Aspire не дублює ресурси. Початковий Aspire з окремим власним томом також підтримується; не запускайте одночасно з Compose-режимом. Старі інструкції ЛР №2 нижче збережено як історичні; для external Aspire тепер потрібні обидва connection strings, рекомендовано новий скрипт. `Deploy.ps1` тепер за замовчуванням використовує EF для Catalog, `-LegacyCatalog` — лише незмінена ЛР №1. Для native legacy-режиму потрібна окрема незмінена БД; не застосовуйте старий seed до EF-керованої БД. `Verify.ps1` за замовчуванням перевіряє EF-схему, `-LegacyCatalog` — оригінальну.

## Ключові компоненти

- Шість сутностей: Game, GameDetail, Developer, Publisher, Genre, GameGenre. Зв'язки 1:1, 1:N, M:N з AddedAt. Сутності захищають бізнес-інваріанти. ERD: `docs/lab03/catalog-erd.png`.
- Code First, 6 IEntityTypeConfiguration, InitialCreate, Designer, Snapshot, SQL-скрипт. Міграція зберігає всі ID і перевіряє стару схему. SQL-скрипт ручний, генерація dotnet-ef наведена вище.
- Async Generic Repository, 3 спеціальні репозиторії, один scoped Unit of Work. Eager (1 запит), Explicit (2), LINQ M:N; ці числа очікувані, до запуску не підтверджені.
- Два BLL-сервіси, DTO і AutoMapper 15.1.4 (встановіть власний `AutoMapper__LicenseKey`, якщо потрібна Community-ліцензія). 13 REST-ендпоінтів, Swagger, 200/201/204/400/404/409. FluentValidation вручну + DataAnnotations, ProblemDetails, Serilog.
- Дві специфікації з фільтрами/пагінацією SQL, стабільна сортировка; 9 статичних довідникових записів, 10 demo-ігор та 12 зв'язків через ідемпотентний програмний seed. Seed відключений у Production.
- Dockerfile (з кореня `docker build -f Services/Catalog/Catalog.Api/Dockerfile -t gamestore-catalog .`). Перед запуском контейнера потрібні готова БД та `ConnectionStrings__CatalogDb` до SQL; не копіюйте паролі в образ.

**Стан:** код, тестові сценарії та документація підготовлені. SDK, Docker та SQL Server у середовищі підготовки відсутні; реальна компіляція й тести не виконані. Не заявляється проходження автоперевірки. Після локальної перевірки зберіть 5 скриншотів, завантажте Git branch `feature/lab03-efcore`, відкрийте PR.

---

# GameStore · Лабораторна робота №2

**ASP.NET. Тришарова архітектура на базі ADO.NET та Dapper**

Мета — виконати покупку цифрових ігор як одну транзакцію та показати результат через HTTP. У першій роботі створено бази й процедури. У другій клієнт отримує REST API для покупців, замовлень і локального довідника ігор. Нижче збережено оригінальний опис ЛР №1.

## Запуск через Aspire на Windows

Потрібні Docker Desktop (Linux containers), .NET SDK **9.0.308** або новіший патч 9.0.3xx, ASP.NET Core Runtime **8.0.x** та PowerShell 7 для HTTP-перевірки. AppHost працює на net9.0, проєкти Orders — на net8.0. Версії пакетів зафіксовано у csproj. Перед початком відкрийте PowerShell у каталозі GameStore.

```powershell
dotnet --info
dotnet restore Platform.slnx
dotnet build Platform.slnx --no-restore
dotnet test Platform.slnx --no-build
.\scripts\Prepare-Lab02.ps1
dotnet run --project Platform.AppHost
```

Prepare створює або повторно використовує локальний .env та передає обидва паролі в локальні user-secrets AppHost. Якщо маєте власний Community LicenseKey для AutoMapper, перед запуском задайте змінну середовища `AutoMapper__LicenseKey`. Ключ у файлах відсутній. Конфігурація мапінгу використовує профіль OrdersProfile.

Відкрийте посилання Dashboard із консолі. Одноразовий контейнер orders-init має успішно завершитись. Біля orders-api відкрийте HTTP endpoint, додайте **/swagger**. У другому терміналі виконайте:

```powershell
$api = Read-Host 'HTTP URL orders-api з Dashboard, без /swagger'
pwsh -File .\scripts\Verify-Lab02.ps1 -BaseUrl $api.TrimEnd('/')
```

Aspire повторно використовує образ SQL Server 2022 CU18 з Compose. Ініціалізатор використовує sqlcmd з того самого образу без запуску другого процесу SQL Server. Для окремого сервера Aspire створює іменований том gamestore-lab02-sql та призначає порт динамічно. Для цього режиму попередньо зупиніть SQL Compose командою `docker compose stop sql`, якщо він працює.

### Легкий режим для наявного тому ЛР №1

За браку місця цей варіант використовує наявний SQL і не створює окремий том Aspire. Завершіть попередній AppHost через Ctrl+C. У тому самому PowerShell:

```powershell
.\scripts\Prepare-Lab02.ps1 -Existing
dotnet run --project Platform.AppHost
```

Скрипт піднімає лише сервіс sql з Compose, застосовує схему, процедури, seed і дозволи Orders та задає ConnectionStrings__OrdersDb у поточному процесі PowerShell. AppHost передає його через WithReference. У цьому режимі Dashboard відображає зовнішнє підключення. Повний режим вище підходить для скриншота контейнера SQL. Запуск без AppHost після тієї самої підготовки: `dotnet run --project Services/Orders/Orders.Api`. Swagger буде на http://localhost:5082/swagger. Для реальної інтеграційної перевірки після підготовки Compose виконайте `.\scripts\Test-Sql.ps1`. Вона створює окрему навчальну БД GameStoreOrders_Lab02Test у тому самому контейнері. Повторні запуски залишають власні тестові замовлення в цій БД.

## Будова і перевірка

| Проєкт | Робота |
|---|---|
| Orders.Api | MVC-контролери, DI, Swagger, Serilog, ProblemDetails з traceId |
| Orders.Bll | Вхідні й вихідні DTO, DataAnnotations, AutoMapper, перевірки стану та оркестрація транзакції |
| Orders.Dal | ADO.NET для Customers, Dapper для Orders і проєкції GameSnapshots, зв'язаний репозиторій позицій та UnitOfWork |
| Orders.Domain | Шість моделей, п'ять статусів, аудит і винятки |
| Orders.Tests | xUnit, NSubstitute, WebApplicationFactory, SQL-тести під gs_orders |
| Platform.AppHost | Запуск SQL Server, застосування скриптів і запуск API |

**Приклад для Swagger.** POST /api/orders приймає ID активного покупця й позиції. Для початкового seed:

```json
{"customerId":1,"items":[{"gameId":1,"quantity":1},{"gameId":2,"quantity":2}]}
```

У відповіді 201 збережіть id і rowVersion. GET /api/orders/{id} повертає реквізити, позиції та історію. Для POST /api/orders/{id}/confirm передайте `{"rowVersion":"<Base64 із GET>"}`. Успішний перехід дає 204. Отримайте нову версію і повторіть підтвердження для демонстрації 409. Після кожного успішного запису потрібна свіжа версія.

У [Orders.Api.http](Services/Orders/Orders.Api/Orders.Api.http) наведено послідовні запити для REST Client у VS Code. Замініть @base на адресу API. Скрипт Verify-Lab02 створює власного покупця з унікальною поштою. Його замовлення зберігається як історія демонстрації. GET /api/games читає локальний довідник. API приймає кількість, а ціну та назву копіює SQL із GameSnapshots.

[Архітектура та діаграми](docs/lab02/architecture.md) · [Реалізація й дозволи](docs/lab02/implementation.md) · [14 критеріїв](docs/lab02/acceptance-checklist.md) · [Фактичні перевірки](docs/lab02/test-results.md) · [Захист](docs/lab02/defense.md) · [Скриншоти](docs/lab02/screenshots/README.md) · [Git і PR](docs/lab02/pull-request.md).

**Висновок.** Створення замовлення об'єднує зміни кількох таблиць. Процедури захищають переходи статусів і перевіряють RowVersion під блокуванням. Коректність вихідних контрактів перевірено статично. Компіляція, HTTP та виконання транзакцій у SQL потребують локального запуску за командами вище.

---

# GameStore · Лабораторна робота №1

**ASP.NET. Проєктування та розробка баз даних для мікросервісної архітектури**

Мета роботи — розділити предметну область на три незалежні моделі даних та перевірити їхню цілісність під час читання й зміни. Покупець переглядає каталог відеоігор, оформлює цифрове замовлення та публікує відгук. Каталог керує актуальними назвами й цінами, замовлення зберігає умови покупки, а відгуки та обговорення мають власний життєвий цикл.

## Запуск на Windows 11

Потрібен Docker Desktop у режимі Linux containers, архітектура x86-64 та Docker Compose v2 з підтримкою `up --wait`. Залиште вільними локальні порти 1433 і 27017. До першого запуску переконайтеся, що на диску образів Docker є кілька вільних ГБ і Docker має пам’ять для обох СУБД. За браку місця розмістіть дані Docker на іншому диску або скористайтеся вже встановленими СУБД.

Розпакуйте ZIP. Відкрийте PowerShell у каталозі **GameStore**, де лежить цей README. Виконайте:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Deploy.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Verify.ps1
```

Перша команда створює локальний `.env` із п’ятьма випадковими паролями, запускає два контейнери, чекає готовності, створює схеми, початкові дані та користувачів. SQL Server Developer містить дві окремі БД. MongoDB містить одну прикладну БД. Порти прив’язані до loopback, дані залишаються в іменованих томах. Збережіть згенерований `.env` для повторних запусків із тими самими томами. Файл виключений із Git.

Друга команда завершується повідомленням `PASS GameStore` лише після успіху трьох перевірок. Будь-яка необроблена помилка зупиняє скрипт. Запускайте перевірку на лабораторних даних без паралельних записів: вона порівнює вміст до/після повторного seed і короткочасно бере блокування схеми для тесту відкату.

```powershell
docker compose ps
docker compose stop
```

Після зупинки можна повторити Deploy. Для повторної перевірки достатньо Verify, доки обидва контейнери працюють.

### Якщо SQL Server та MongoDB вже встановлені

Потрібні SQL Server 2022, ODBC sqlcmd у PATH, MongoDB 8 і mongosh. Використовуйте окремий навчальний екземпляр, Windows-обліковий запис із правами розгортання SQL та MongoDB URI адміністратора. Для подальшого входу SQL-застосунків за паролем увімкніть змішану автентифікацію. Запускати з тієї самої папки:

```powershell
$env:GAMESTORE_MONGO_URI = Read-Host 'MongoDB URI адміністратора (authSource=admin)'
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Deploy.ps1 -Native -SqlServer localhost
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Verify.ps1 -Native -SqlServer localhost
```

Для іменованого екземпляра замініть localhost на його ім’я. Режим Native використовує Windows Integrated Authentication і згенеровані паролі застосунків. Імена БД та облікових записів зарезервовані для цієї роботи. Не спрямовуйте скрипти на сторонню БД з таким самим ім’ям.

## Карта репозиторію та порядок виконання

| Шлях | Призначення |
|---|---|
| [compose.yaml](compose.yaml), [.env.example](.env.example) | Версії образів, томи, локальні порти, перевірки готовності та перелік секретів. |
| [scripts/Deploy.ps1](scripts/Deploy.ps1), [scripts/Verify.ps1](scripts/Verify.ps1), [scripts/Common.ps1](scripts/Common.ps1) | Розгортання, перевірка, спільні виклики інструментів та контроль кодів завершення. |
| [db/p2/schema.sql](db/p2/schema.sql) → [seed.sql](db/p2/seed.sql) | Спочатку створюється каталог і 10 ігор зі стабільними ID 1–10. |
| [db/p1/schema.sql](db/p1/schema.sql) → [procedures.sql](db/p1/procedures.sql) → [seed.sql](db/p1/seed.sql) | Потім створюються замовлення, процедури та локальна проєкція каталогу. |
| [scripts/access.sql](scripts/access.sql) | Окремі SQL-логіни й дозволи. |
| [db/p3/collections.js](db/p3/collections.js) → [seed.js](db/p3/seed.js) → [scripts/access.js](scripts/access.js) | Валідатори, індекси, документи та роль Reviews. [mongo-run.sh](scripts/mongo-run.sh) підключає mongosh у контейнері. |
| [db/p1/verify.sql](db/p1/verify.sql), [db/p2/verify.sql](db/p2/verify.sql), [db/p3/verify.js](db/p3/verify.js) | Перевірки поведінки й повторного seed. SQL-файли виконуються через sqlcmd з кореня репозиторію, оскільки містять директиву `:r`. |
| [docs/bounded-contexts.md](docs/bounded-contexts.md), [duplication-policy.md](docs/duplication-policy.md) | Межі агрегатів, діаграма контекстів і політика копіювання. |
| [docs/mongodb-examples.json](docs/mongodb-examples.json) | Початкові документи у Extended JSON. Seed читає саме цей файл. |
| [docs/defense.md](docs/defense.md), [docs/checks.md](docs/checks.md) | Виступ, контрольні питання, відповідність критеріям і межі перевірки. |

## Контексти, агрегати й технології

| БД | Власні сутності | Межа зміни |
|---|---|---|
| GameStoreOrders · SQL Server | Customers, Orders, OrderDetails, OrderItems, GameSnapshots, OrderStatusHistory | Корінь Order змінює позиції, реквізити та історію. Customer має власний життєвий цикл. SQL-транзакція охоплює залежні записи. |
| GameStoreCatalog · SQL Server | Games, GameDetails, Developers, Publishers, Genres, GameGenres | Корінь Game керує деталями та призначеннями жанрів. Нормалізовані довідники спільні для ігор усередині каталогу. |
| GameStoreReviews · MongoDB | reviews, discussions, messages | Review містить автора й короткі коментарі. Дискусія має власний життєвий цикл. Довга розмова розбита на окремі повідомлення. |

## Реляційна модель

[ERD замовлень](docs/orders-erd.png) · [ERD каталогу](docs/catalog-erd.png) · редаговані вихідні файли [Orders](docs/orders-erd.dot) і [Catalog](docs/catalog-erd.dot).

| Зв’язок | Orders | Catalog |
|---|---|---|
| 1:1 | OrderDetails.OrderId одночасно PK і FK. Створення замовлення додає запис деталей у тій самій транзакції. | GameDetails.GameId одночасно PK і FK. Гра може тимчасово існувати без опису. |
| 1:N | Покупець має багато замовлень. Замовлення має багато змін статусу. | Розробник та видавець можуть мати багато ігор. |
| M:N | OrderItems зв’язує замовлення з GameSnapshots і зберігає кількість та історичну ціну. | GameGenres зв’язує гру з жанром, AddedAt фіксує час призначення. |

BIGINT IDENTITY генерує 8-байтовий ключ у БД власника. GUID (16 байтів) доречний для незалежної генерації на кількох вузлах. Копії зберігають вихідний ID. Складений PK забороняє двічі додати ту саму пару. UNIQUE захищає пошту покупця й назви довідників. CHECK відхиляє нульову ціну, непозитивну кількість та невідомий статус.

Каскад фізичного видалення діє від агрегату до його власних деталей і рядків зв’язку. Посилання на покупця, довідники та журнал обмежують фізичне видалення. Видалити покупця з історією замовлень одним DELETE неможливо. У ЛР №1 логін Orders мав лише EXECUTE на шість процедур. ЛР №2 додає обмежені дозволи для ADO.NET і читання через Dapper (див. scripts/orders-access.sql). Catalog отримує SELECT/INSERT/UPDATE для своїх таблиць і DELETE лише для залежних деталей та призначень жанрів. Роль Reviews має CRUD лише для трьох власних колекцій. Облікові записи адміністратора потрібні для розгортання та тестів обмежень.

### Які запити підтримують індекси

| Індекс | Запит |
|---|---|
| IX_Orders_Active | Список за CustomerId, Status та IsDeleted=0, від нових до старих. Фільтр виключає приховані рядки, INCLUDE(UpdatedAt) покриває перевірочну вибірку. |
| IX_History_Order | Хронологічне читання історії замовлення за OrderId та Id. |
| IX_OrderItems_Game | Зворотний пошук замовлень за грою. PK уже забезпечує пошук позицій за замовленням. |
| IX_Games_Name | Список активних ігор за префіксом назви з ціною. Id робить пагінацію однозначною, Price доступна в листі індексу. |
| IX_Games_Developer, IX_Games_Publisher | Добірки ігор конкретного розробника чи видавця. |
| IX_GameGenres_Genre | Пошук ігор за жанром. Складений PK покриває протилежний напрямок. |

## Запис замовлення, аудит і конкурентність

CreatedAt/CreatedBy фіксують створення, UpdatedAt/UpdatedBy — останню зміну. Час зберігається в UTC у DATETIME2. IsDeleted=1 приховує чернетку зі звичайних операцій без фізичного видалення її позицій. ROWVERSION — автоматичний двійковий токен SQL Server. Клієнт читає токен і передає його назад під час зміни. Після зміни позиції чи реквізитів також оновлюється рядок кореня.

| Процедура | Результат |
|---|---|
| usp_CreateOrder | Перевіряє покупця, створює Draft разом з контактними даними та повертає Id через OUTPUT. |
| usp_GetOrder | Повертає три набори результатів: заголовок з деталями й RowVersion, позиції, історія. |
| usp_UpdateOrder | Змінює email та коментар чернетки з актуальною версією. |
| usp_AddOrderItem | Копіює назву й ціну з локальної проєкції. Дублікат гри та непозитивна кількість відхиляються. |
| usp_SoftDeleteOrder | Приховує лише активну чернетку з актуальною версією. |
| usp_ChangeOrderStatus | Блокує рядок, перевіряє версію, статус та вміст. Записує статус та історію в одній транзакції. |

Дозволено Draft → Submitted → Paid → Completed, а також Draft → Cancelled і Submitted → Cancelled. Submitted потребує принаймні однієї позиції. Paid моделює факт оплати. У Completed і Cancelled подальших переходів немає. Помилка 51003 означає застарілий токен, 51011 — заборонений перехід, 51012 — спробу підтвердити порожнє замовлення. Після 51003 потрібно перечитати дані. При самостійному виклику процедура відкочує власну транзакцію. Коли транзакцію відкрив UnitOfWork, після помилки повний відкат виконує він.

## MongoDB

У reviews вкладений author та обмежений масив comments (до 20). Поле discussionId посилається на discussions._id. Це гібридна модель: разом з відгуком читаємо автора й коментарі, а повідомлення завантажуємо окремою сторінкою. Поля screenshots і playtimeHours необов’язкові. BSON Long та Extended JSON $numberLong зберігають точний BIGINT без перетворення через JavaScript Number. Індекс reviews_game_date починається з gameId і підтримує сортування за createdAt та _id, messages_thread_date аналогічно підтримує перегляд теми. Валідатор перевіряє структуру та цілі числа rating від 1 до 5.

## Політика дублювання
| Поле | Місце зберігання | Джерело / власник | Політика узгодженості |
|---|---|---|---|
| GameSnapshots.GameId | Orders | Catalog · Games.Id | Логічне посилання BIGINT. Ідентифікатор передається без повторної генерації. |
| GameSnapshots.Name | Orders | Catalog · Games.Name | Локальна модель читання. У ЛР №8 оновлюватиметься подіями каталогу. |
| GameSnapshots.Price | Orders | Catalog · Games.Price | Та сама модель читання. Після події нові позиції отримуватимуть нову ціну. |
| OrderItems.GameId | Orders | Catalog · Games.Id | Незмінна ідентичність гри в замовленні. Є локальний FK на GameSnapshots. |
| OrderItems.GameName | Orders | Catalog · Games.Name через GameSnapshots | Історичний знімок під час додавання позиції. Подальші події його не змінюють. |
| OrderItems.UnitPrice | Orders | Catalog · Games.Price через GameSnapshots | Історична ціна одиниці. Зберігається разом з кількістю. |
| reviews.gameId | Reviews | Catalog · Games.Id | Стабільне логічне посилання BSON Long, у .NET відповідає Int64. |
| discussions.gameId | Reviews | Catalog · Games.Id | Таке саме логічне посилання в обговоренні. |
| reviews.gameName | Reviews | Catalog · Games.Name | Модель читання для списку відгуків. Оновлення подіями у ЛР №8. |
| discussions.gameName | Reviews | Catalog · Games.Name | Модель читання для заголовка дискусії. Оновлення подіями у ЛР №8. |


Orders та Reviews напряму не обмінюються даними. Події оновлення проєкцій належать до ЛР №8. У цій версії приклади узгоджує початкове наповнення. Локальні FK існують лише в межах однієї SQL-БД.

## Перевірочні запити

У GameStoreOrders запит повертає історію разом з рештою замовлення:

```sql
EXEC dbo.usp_GetOrder @OrderId=3;
SELECT * FROM sys.foreign_keys;
```

У GameStoreCatalog приклад використовує фільтр активних ігор та стабільний порядок сторінок:

```sql
SELECT Name, Price FROM dbo.Games
WHERE IsDeleted=0 AND Name LIKE N'A%'
ORDER BY Name, Id OFFSET 0 ROWS FETCH NEXT 5 ROWS ONLY;
```

У mongosh для першої гри початкові оцінки 5 та 3 дають середнє 4:

```javascript
db.getSiblingDB("GameStoreReviews").reviews.aggregate([
  { $match: { gameId: Long("1") } },
  { $group: { _id: "$gameId", average: { $avg: "$rating" }, count: { $sum: 1 } } }
])
```

### Повторне наповнення й тести

Початкові SQL-ключі 1–10 зарезервовані для навчальних даних. INSERT з перевіркою існування зберігає раніше створені рядки. Історія, деталі та позиції початкового замовлення створюються тільки з самим замовленням. MongoDB використовує сталі ObjectId й upsert з $setOnInsert. Для обох SQL-БД Verify порівнює SHA-256 впорядкованого вмісту всіх таблиць до і після seed. Для MongoDB порівнюються впорядковані документи в канонічному Extended JSON. Так виявляються і дублікати, і зміни старих значень. Пропуски IDENTITY після тестових транзакцій є нормальними.

Orders перевіряє CRUD, конфлікт версій, дозволені й заборонені переходи та обмеження. Тест на помилку вставки історії перевіряє, що статус **і стара версія** залишилися попередніми. Тимчасове обмеження теж відкочується. Catalog перевіряє створення гри, зв’язки, пошук, зміну ціни, м’яке і фізичне видалення в транзакції з ROLLBACK. Reviews створює окремий відгук з новим ObjectId та прибирає його у finally. Негативні тести звіряють номер помилки.

### Перехід до наступних лабораторних

ЛР №2 зможе викликати процедури через ADO.NET/Dapper. Для ЛР №3 спочатку зіставте моделі Fluent API зі схемою, включно з rowversion, складеними ключами, DEFAULT й індексами. Для нової БД створіть початкову міграцію й перевірте її з нуля. Для вже розгорнутого каталогу порівняйте фактичну схему з результатом цієї міграції на чистій БД. Лише після підтвердження еквівалентності зареєструйте початкову міграцію як застосовану через скрипт створення таблиці історії та INSERT, згенеровані EF для тієї самої версії. Збережіть повну міграцію для нових БД. Подальші зміни вносить єдиний ланцюжок міграцій. Поточні schema.sql повторно створюють відсутні об’єкти й не оновлюють старі версії таблиць.

ЛР №4 додасть MongoDB Driver. Під час розширення збережіть поточні шляхи db та docs. Майбутні Services/, deploy/k8s/, Platform.* та суфікси .Api, .Bll, .Dal, .Domain, .Application, .Infrastructure, .WebApi належать відповідним наступним роботам.

## Якщо запуск перервався

| Симптом | Дія |
|---|---|
| Docker недоступний або команда не підтримує --wait | Запустіть Docker Desktop у режимі Linux containers і перевірте `docker compose version`. |
| Порт зайнятий | Зупиніть конфліктний локальний екземпляр або змініть тільки лівий номер порту в compose.yaml. |
| Контейнер unhealthy | Виконайте `docker compose logs --tail 60 sql mongo`. Перевірте вільне місце та ліміт пам’яті Docker. Після усунення причини повторіть Deploy. |
| Помилка входу після повторного запуску | Використайте початковий .env для наявних томів. Новий пароль у файлі самостійно не змінює пароль у БД. |
| Native не знаходить sqlcmd/mongosh або seed | Перевірте PATH і запускайте скрипти з розпакованого проєкту разом із docs та db. |

**Висновок.** Три БД дозволяють змінювати актуальний каталог, зберігати історію покупок і читати відгуки зі змінною структурою. Логічний gameId пов’язує ці моделі, а політика кожного поля визначає, коли зміна в каталозі має вплинути на локальну копію.

## Лабораторна робота №7 — Резильєнтність, метрики та Health Checks

Реалізація в існуючій платформі GameStore. Всі шість попередніх робіт збережено. SDK 9.0.308, сервіси net8.0, Aspire 9.5.2. Стан: вихідний код і статичні перевірки; збірка/тести/контейнери не підтверджені.

| Параметр | Orders | Catalog | Reviews |
|---|---:|---:|---:|
| HTTP Retry | 3 | 5 | 1 |
| Delay, мс | 500 | 500 | 500 |
| FailureRatio | 0.3 | 0.3 | 0.7 |
| MinimumThroughput | 10 | 10 | 5 |
| SamplingDuration, с | 30 | 30 | 30 |
| BreakDuration, с | 15 | 15 | 15 |
| AttemptTimeout, с | 3 | 3 | 2 |
| TotalRequestTimeout, с | 20 | 40 | 5 |
| gRPC MaxAttempts | 4 | 4 | 2 |
| gRPC deadline, с | 12 | 15 | 4 |

Orders обов'язковий, Catalog критичний для повноти (частковий результат можливий), Reviews необов'язковий. Для Catalog довший загальний бюджет, для Reviews швидка graceful degradation. Повтори HTTP тільки безпечних методів, gRPC тільки названих read RPC; логічний singleton breaker враховує gRPC статус. Для gRPC HTTP handler 65/70 с без повторів POST, deadline RPC обмежує загальну тривалість. Redis необов'язковий, `-WaitForRedis` повертає очікування Lab06. `-ExternalCompose` збережено.

```powershell
# У корені, окремі вікна PowerShell
powershell -ExecutionPolicy Bypass -File .\scripts\Start-Lab07.ps1 -EnableFaults
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab07.ps1 -RunTests
powershell -ExecutionPolicy Bypass -File .\scripts\Test-Lab07Resilience.ps1
```

Для експерименту потрібне замовлення з позиціями. Контрольні питання та сценарій захисту: [defense](docs/lab07/defense.md). [Реалізація](docs/lab07/implementation.md), [політики](docs/lab07/resilience-policies.md), [метрики](docs/lab07/metrics-reference.md), [критерії](docs/lab07/acceptance-checklist.md), [тести](docs/lab07/test-results.md), [експеримент](docs/lab07/resilience-results.md), [знімки](docs/lab07/screenshots/README.md). Не видаляйте volumes і бази. Секрети генеруються локально скриптом Start-Lab05.

## ЛР №8 — асинхронна подієва архітектура

Catalog після SaveChanges публікує повний знімок гри в RabbitMQ; Orders оновлює GameSnapshots транзакційно, Reviews — gameName у документах. Історичні OrderItems не змінюються. Використано Aspire.RabbitMQ.Client.v7 9.5.2, RabbitMQ.Client 7.1.2, durable topology, publisher confirms, manual Ack/Nack, 3 retry, DLQ, W3C propagation та метрики. MongoDB у стандартному запуску Lab08/09: автентифікований Replica Set через Compose та Aspire з зовнішніми БД; спільна транзакція для marker і бізнес-змін. `-Standalone` — лише режим сумісності без повної атомарності. Ручний Kubernetes-профіль також налаштовано на Replica Set; Aspirate-профіль поки використовує standalone. Реальні транзакції не перевірено. Transactional Outbox не додано.

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Start-Lab08.ps1
# Друге вікно PowerShell:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab08.ps1 -RunTests
powershell -ExecutionPolicy Bypass -File .\scripts\Test-Lab08Events.ps1 -KeepDemoData
```

Старий режим: `Start-Lab08.ps1 -DisableMessaging`. Документація: [реалізація](docs/lab08/implementation.md), [13 критеріїв](docs/lab08/acceptance-checklist.md), [події](docs/lab08/event-contracts.md), [топологія](docs/lab08/messaging-topology.md), [захист](docs/lab08/defense.md), [перевірки](docs/lab08/test-results.md), [скриншоти](docs/lab08/screenshots/README.md). Runtime і університетська автоперевірка не виконані.


## Lab09 — автентифікація та авторизація

Три профілі: `Identity`, `IdentityServer`, `Keycloak` (типовий). Запуск: `./scripts/Start-Lab09.ps1 -Mode Keycloak`; окремо `./scripts/Initialize-Keycloak.ps1`. Для старих Lab01–08 `-Mode Development` тільки локально. Документація, Postman, матриця та обмеження: [docs/lab09/authentication-modes.md](docs/lab09/authentication-modes.md), [acceptance-checklist](docs/lab09/acceptance-checklist.md), [test-results](docs/lab09/test-results.md). Код не зібрано в середовищі створення архіву (немає SDK/Docker/Pulumi).

## Lab10 — Kubernetes: Aspirate та ручний деплой

- Інструкція: [docs/lab10/deployment-guide.md](docs/lab10/deployment-guide.md).
- Ручні маніфести та створення Secrets поза Git: [deploy/k8s/README.md](deploy/k8s/README.md).
- Матриця приймання: [docs/lab10/acceptance-checklist.md](docs/lab10/acceptance-checklist.md).
- Обмеження: [docs/lab10/known-issues.md](docs/lab10/known-issues.md).

```powershell
kubectl config use-context docker-desktop
powershell -ExecutionPolicy Bypass -File scripts/Deploy-Lab10Manual.ps1
powershell -ExecutionPolicy Bypass -File scripts/Verify-Lab10.ps1
```

`New-Lab10Secrets.ps1` генерує локальні значення та створює Kubernetes Secrets без файлів із паролями. Еквівалентні команди `kubectl create secret generic catalog-secrets` і `kubectl create secret generic gateway-secrets` наведено в інструкції ручного деплою. Base64 не шифрує. Профілі запускати послідовно. Для зупинки — `scripts/Stop-Lab10.ps1` (збереження PVC). Реальна генерація Aspirate, збірка та Kubernetes-тести не виконані в середовищі підготовки архіву; не вважати роботу повністю прийнятою.
