# Лабораторна робота №6 — gRPC та дворівневе кешування

## Мета й реалізація

Розширено GameStore з Лаб. 05: зовнішні REST-маршрути YARP залишилися, внутрішня агрегація за замовчуванням використовує типізовані gRPC-клієнти. Існуючий HTTP-режим доступний для контрольного вимірювання в Development. Окремий спільний проєкт `Platform.Caching` не є мікросервісом; він містить реалізацію кешу та метрик, щоб не дублювати алгоритм у трьох сервісах. Специфічні ключі та виклики розміщено в `Caching/` відповідних бізнес-шарів.

SDK залишено 9.0.308; сервіси net8.0, AppHost net9.0; Aspire 9.5.2, gRPC 2.71.0. Відновлення пакетів і сумісність у реальному середовищі не підтверджено.

## Дворівневий cache-aside

```mermaid
flowchart TD
    A[GET / RPC] --> B{L1 IMemoryCache}
    B -->|hit| R[DTO]
    B -->|miss| C{L2 Redis}
    C -->|hit| D[Заповнити L1 до залишку TTL]
    D --> R
    C -->|miss або Redis недоступний| E[Запит до БД]
    E --> F[Серіалізувати DTO]
    F --> G[Заповнити L2 якщо доступний]
    G --> H[Заповнити L1]
    H --> R
```

- L1: окремий `MemoryCache` з `SizeLimit=10000`, одиниця — приблизно 1 KiB серіалізованого запису; sliding — половина абсолютного TTL, absolute — не більше 60 с; normal eviction priority. Спільний DI `IMemoryCache` не обмежений для сторонніх компонентів. Власний кеш має ліміт, встановлює `Size` для кожного запису; об'єкти більші за ліміт не зберігаються в L1.
- L2: `IDistributedCache` + Aspire Redis, 5 хв; зберігається JSON-конверт з абсолютним часом завершення. При L2 hit L1 не живе довше L2. Cache-aside не кешує null та винятки. Обмежена кількість striped semaphore запобігає лавинному заповненню в одному процесі; між репліками блокування немає.
- Catalog: картка гри та список жанрів. Деталі, специфікації, Eager/Explicit та перевірки RowVersion не кешуються. Orders: список локальних знімків ігор; актуальні транзакційні читання й замовлення не кешуються в Orders. Reviews: сторінки відгуків гри без пошуку; ключ включає page та pageSize. Aggregator: лише повна відповідь без попереджень у Redis 30 с, без L1.
- Ключі `catalog:game:{id}`, `catalog:genres`, `orders:games`, `reviews:game:{id}:page:{page}:size:{size}`, `aggregator:order:{id}:full` доповнюються версією схеми та поколінням простору. Не використовуються KEYS або SCAN.

## Інвалідація

```mermaid
sequenceDiagram
    participant W as BLL / CQRS
    participant DB as Database
    participant L1 as Local generation
    participant R as Redis generation
    W->>DB: SaveChanges / commit / acknowledged write
    DB-->>W: OK
    W->>L1: Нове покоління сервісу
    W->>R: Нове покоління сервісу
    W->>R: Нове покоління aggregator
    W-->>W: Повернути результат запису
```

Інвалідація логічна: старі ключі не доступні для нових читань, фізично записи видаляються за TTL. Запит, що почав читання до зміни покоління, може повернути старий результат саме своєму клієнту, але не має відновити запис у новому поколінні. Після невдалої інвалідації цей процес не використовує відповідний кеш і повторює інвалідацію в background service; успішний запис БД не оголошується відкаченим. Redis не є обов'язковим readiness check. Без Redis сервіс використовує L1/БД; при невдалій інвалідації — БД до відновлення.

Обмеження: не реалізовано pub/sub, тому інші репліки можуть читати старий L1 до його абсолютного TTL (60 с), Redis-відповідь Aggregator — до 30 с; під час аварії Redis та перезапуску процесу pending-інвалідації не є durable outbox. Після відновлення Redis короткочасна неузгодженість можлива, особливо при декількох репліках. Для production потрібні pub/sub/outbox і політика захисту персональних даних. Не кешувати агрегати довше 30 с.

## gRPC

```mermaid
sequenceDiagram
    participant C as Client REST
    participant G as YARP
    participant A as Aggregator
    participant O as Orders gRPC
    participant P as Catalog gRPC
    participant R as Reviews gRPC
    C->>G: GET /api/aggregator/orders/{id}/full
    G->>A: REST
    A->>O: GetOrder
    O-->>A: Order + items + historical prices
    par Catalog
        A->>P: GetGame for unique ids
        P-->>A: GameReply
    and Reviews
        A->>R: GetForGames (paginated)
        R-->>A: ReviewsReply
    end
    A-->>G: FullOrderDto / warnings
    G-->>C: JSON
```

Окремі контракти proto3, серверна/клієнтська генерація з того самого файла. BIGINT — int64, money — invariant decimal string (без втрати точності), RowVersion — bytes, ObjectId — string, дата — round-trip ISO 8601 (`O`), optional presence для nullable полів, repeated для колекцій. `GetGamesByIds` доступний, але основна агрегація використовує по одному `GetGame` для кожного унікального id, щоб зберегти гранулярні часткові відмови та порівнювати однакову кількість викликів з HTTP Lab05. Reviews `GetForGames` повертає окрему сторінку для кожної гри; Aggregator читає сторінки до кінця, без прихованого обрізання. `Task.WhenAll` працює паралельно між сервісами з лімітами 4 на групу; попередження збираються без конкурентного запису в спільний список.

У Development Kestrel має окремі loopback endpoints REST 5082/5083/5084 (HTTP/1.1) та gRPC 5182/5183/5184 (HTTP/2 h2c). Aspire називає внутрішній endpoint `grpc`, клієнт використовує `http://_grpc.<service>-api`. Порти не в бізнес-логіці. Fixed proxyless endpoints забезпечують стабільний локальний запуск; для кількох реплік/production потрібні TLS та інша конфігурація портів. TLS validation не вимикається. Окремий запуск без Aspire: Development, відповідні connection strings, у разі відсутності Redis — кеш L1/БД; standalone discovery адреси задані в `Platform.Aggregator/appsettings.json`. REST API та Swagger збережено. У production standalone потрібно явно налаштувати HTTPS/HTTP2.

## Спостережуваність

`LoggingInterceptor` додає rpc.service, rpc.method, status та структуровані логи з CorrelationId, peer, elapsed. `GrpcCall` створює client Activity, ASP.NET Core та HttpClient instrumentation з Lab05 зберігають trace context; `CorrelationIdHandler` входить у глобальні HttpClient defaults, у т.ч. gRPC factory. Перевірити фактичний зв'язок у Dashboard. `GameStore.Cache`: cache.hits/misses (cache.level), invalidations, evictions, operation.duration, local.size; окремий `/health/cache` у Development показує стан. Не додаємо ID у metric tags. Дані логів не містять тіло RPC.

## Збереження Lab01–05

SQL/Mongo scripts, міграції, ModelSnapshot, BSON mappings, db-init та обмежені акаунти збережено. `GenericRepository` у Orders обмежений спільним read-only контрактом, бо GameSnapshots — проєкція. `IOrderRepository` та `ICustomerRepository` уже підтримують допустимі create/read/update/delete через процедури або RowVersion; універсальні довільні UPDATE/DELETE не додано, щоб не порушувати інваріанти та дозволи. Потрібна runtime-перевірка міграцій/старих BSON і прав. EF command logs повернуто Information у Development; Dockerfile Catalog/Reviews доповнено копіюванням shared projects. Всі попередні тести залишено. Історичні static-check скрипти фіксують архітектуру попередніх етапів і можуть не проходити після навмисного розширення; новий `Test-Lab06Static.py` перевіряє актуальну структуру.

Джерела: методичка Lab06, с. 2–14; https://www.nuget.org/packages/Aspire.StackExchange.Redis.DistributedCaching/9.5.2 ; https://learn.microsoft.com/en-us/dotnet/core/extensions/service-discovery ; https://www.nuget.org/packages/Grpc.AspNetCore/2.71.0 .
