# GameStore

Навчальна мікросервісна платформа цифрового магазину ігор (.NET, лабораторні роботи №1–10).
Покупець переглядає каталог, оформлює замовлення й публікує відгуки.

## Структура рішення

- `Services/Orders/` — API, BLL, DAL (ADO.NET і Dapper), Domain та тести.
- `Services/Catalog/` — API, BLL, DAL (EF Core), Domain та тести.
- `Services/Reviews/` — WebApi, Application, Domain, Infrastructure (MongoDB, CQRS) та тести.
- `Platform.AppHost/` — оркестрація .NET Aspire; `Platform.ServiceDefaults/` — спільна інфраструктура.
- `Platform.ApiGateway/` — YARP; `Platform.Aggregator/` — агрегація REST/gRPC.
- `Platform.Caching/`, `Platform.EventBus/`, `Platform.Security/` — Redis, RabbitMQ та авторизація.
- `Services/Auth/`, `Services/Payments/`, `Platform.IdentityServer/`, `infra/keycloak/` — автентифікація, авторизація та Pulumi.
- `db/` — SQL/MongoDB схеми, процедури, seed і перевірки; `deploy/k8s/` — Kubernetes.

## ЛР 1 — бази даних

Потрібні Docker Desktop (Linux containers) і Docker Compose v2. Порти 1433 та 27017 мають бути вільні. З кореня репозиторію:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Deploy.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Verify.ps1
```

Deploy створює локальний `.env` із випадковими паролями, запускає SQL Server і MongoDB, застосовує схему, seed та дозволи. Verify перевіряє обмеження, транзакції та ідемпотентність. Порядок: `db/p2/schema.sql` → `db/p2/seed.sql` → `db/p1/schema.sql` → `db/p1/procedures.sql` → `db/p1/seed.sql` → `scripts/access.sql` → `db/p3/collections.js` → `db/p3/seed.js` → `scripts/access.js`.
Не видаляйте volumes; для повторного запуску зберігайте локальний `.env`.

Три незалежні БД: GameStoreOrders, GameStoreCatalog, GameStoreReviews. [Межі контекстів](docs/bounded-contexts.md), [політика дублювання](docs/duplication-policy.md) та [MongoDB fixtures](docs/mongodb-examples.json). Між БД немає FK.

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

## ЛР 2 — Orders (ADO.NET і Dapper)

Orders.Api → Orders.Bll → Orders.Dal; спільні моделі в Orders.Domain, тести в Orders.Tests. Потрібні SDK .NET 9.0.308 (сумісний patch 9.0.3xx), .NET/ASP.NET Core Runtime 8.0, Docker Desktop і PowerShell 7. Відновлення пакетів, збірка й тести:

```powershell
dotnet tool restore
dotnet restore Platform.slnx
dotnet build Platform.slnx --no-restore
dotnet test Platform.slnx --no-build
```

Для локальної демонстрації попередніх лабораторних використовуйте Development лише на loopback:

```powershell
.\scripts\Prepare-Lab02.ps1
$env:Authentication__Mode = 'Development'
dotnet run --project Platform.AppHost
```

Відкрийте Dashboard з консолі AppHost; дочекайтеся готовності ресурсів. Swagger Orders: `http://localhost:5082/swagger`. За потреби `Prepare-Lab02.ps1 -Existing` використовує існуючу SQL БД (зупиніть попередній AppHost).

Приклади запитів: [Orders.Api.http](Services/Orders/Orders.Api/Orders.Api.http). Через Gateway у Development:

```powershell
curl.exe -i http://localhost:5000/api/orders/1
curl.exe -i http://localhost:5000/api/orders/games
```

POST `/api/orders` (JSON): `{"customerId":1,"items":[{"gameId":1,"quantity":1}]}`. Створення повертає 201; для підтвердження використовуйте POST `/api/orders/{id}/confirm` з актуальним `rowVersion` із GET. Перевірка: `scripts/Verify-Lab02.ps1`.

## ЛР 3–4 — EF Core і MongoDB

Окремий запуск Catalog — `scripts/Start-Lab03.ps1`, Reviews — `scripts/Start-Lab04.ps1`. Приклади HTTP: [Catalog](Services/Catalog/Catalog.Api/Catalog.Api.http), [Reviews](Services/Reviews/Reviews.WebApi/Reviews.WebApi.http).

## ЛР 5 — платформа Aspire

```powershell
.\scripts\Start-Lab05.ps1
# В іншому терміналі:
.\scripts\Verify-Lab05.ps1
curl.exe -i http://localhost:5000/api/orders/1
curl.exe -i http://localhost:5000/api/products
curl.exe -i http://localhost:5000/api/reviews?page=1
curl.exe -i http://localhost:5000/api/aggregator/orders/1/full
```

Gateway: `http://localhost:5000`. Dashboard: адреса з консолі AppHost. Для запуску без повторного створення БД підтримується `Start-Lab05.ps1 -ExternalCompose`. Приклади REST-запитів: [Lab05.http](scripts/Lab05.http). Для часткової відмови зупиніть reviews-api у Dashboard, виконайте `Verify-Lab05.ps1 -ExpectPartial` і відновіть ресурс.

## ЛР 6–8 — gRPC, Redis, Polly, RabbitMQ

Запуск відповідної лабораторної: `scripts/Start-Lab06.ps1`, `scripts/Start-Lab07.ps1` або `scripts/Start-Lab08.ps1`. Для перевірки — відповідний `Verify-LabNN.ps1`. Не запускайте профілі паралельно. REST 5082–5084, gRPC 5182–5184, Aggregator 5085. Redis кешує дані; Gateway та Aggregator працюють через service discovery. [Політики стійкості й обґрунтування](docs/lab07/resilience-policies.md). Orders — обов'язковий; Catalog критичний для повноти, Reviews — некритичний. gRPC deadline обмежує загальну тривалість виклику. Liveness: `/health/live`, readiness: `/health/ready`.

Lab08/09 за замовчуванням демонструють транзакції MongoDB через Replica Set (`compose.replica.yaml`); `-Standalone` — режим сумісності без повної атомарності. `scripts/Test-Lab08Events.ps1`, `scripts/Test-Lab08ReplicaSet.ps1` перевіряють події та Replica Set. Реальний запуск транзакцій ще не підтверджено.

## ЛР 9 — автентифікація та авторизація

```powershell
.\scripts\Start-Lab09.ps1 -Mode Keycloak
# В іншому терміналі:
.\scripts\Initialize-Keycloak.ps1
```

Також доступні `-Mode Identity` та `-Mode IdentityServer`. Keycloak: `http://localhost:8080`; для Pulumi потрібен CLI. Тестові [Postman-запити](docs/lab09/postman/GameStore-Lab09.postman_collection.json) і [матриця доступу](docs/lab09/permission-results.csv) використовуються для перевірки дозволів. `scripts/Test-Lab09Permissions.ps1` потребує справжніх токенів. Секрети задаються локально. Не публікуйте JWT та паролі.

Міграції IdentityServer для ApplicationDbContext підготовлені вручну; для ConfigurationDbContext та PersistedGrantDbContext ще потрібна генерація `scripts/Initialize-Lab09Migrations.ps1 -Mode IdentityServer` і перевірка EF CLI. Pulumi provisioning та UMA/RPT не перевірені під час запуску.

## ЛР 10 — Kubernetes

[Ручне розгортання, ConfigMap та Secrets](deploy/k8s/README.md). Для автоматичного сценарію встановіть Aspirate (версія 9.1.0, сумісність потребує перевірки) та виконайте `scripts/Generate-Lab10Aspirate.ps1`. Справжні безпечні згенеровані маніфести потрібно додати в `Platform.AppHost/aspirate-output/`; вони ще відсутні. Автоматичний профіль поки використовує standalone MongoDB. Не публікуйте секрети та стан генератора.

Збірка, xUnit і фактичне розгортання всієї платформи ще не підтверджені. Для перевірки виконайте `scripts/Verify-AllLabs.ps1`. Не видаляйте бази й Docker volumes. Проєкт призначений для навчального локального середовища.
