# Лабораторна робота № 8 — реалізація

**Тема:** Асинхронна подієва мікросервісна архітектура з брокером повідомлень.

## Мета та вихідний стан

Збережено архітектуру GameStore ЛР №1–7: Orders (ADO.NET/Dapper, SQL Server), Catalog (EF Core, SQL Server), Reviews (CQRS/MongoDB), Gateway, Aggregator, gRPC, Redis, Polly, метрики та Health Checks. Джерело істини для назви та ціни — Catalog. Політика дублювання — `docs/duplication-policy.md`.

Методичка, с. 2–6: Aspire, декларативна топологія та публікація після збереження; с. 6–9: споживачі та реплікація; с. 9–13: трасування, retry, DLQ та ідемпотентність. На с. 3 зображено окремі черги для незалежних підписників. На с. 12 наведено гілки успіху/тимчасового/постійного збою. Реалізація використовує повторну публікацію (текст с. 10–11), а не requeue зі зміненими заголовками, бо requeue їх не змінює.

```mermaid
flowchart LR
  HTTP --> Catalog
  Catalog --> CDB[(Catalog SQL)]
  Catalog --> Publisher
  Publisher --> RabbitMQ
  RabbitMQ --> Orders
  RabbitMQ --> Reviews
  Orders --> ODB[(Orders SQL)]
  Reviews --> MDB[(MongoDB)]
  Orders --> Cache[Redis / L1-L2]
  Reviews --> Cache
  Cache --> Aggregator
```

## Технічні рішення

- SDK 9.0.308, Aspire 9.5.2, сервіси net8.0, AppHost net9.0. Пакет `Aspire.RabbitMQ.Client.v7` 9.5.2, `RabbitMQ.Client` 7.1.2: саме `.v7` відповідає асинхронному клієнту в цій версії Aspire. Джерело: https://www.nuget.org/packages/Aspire.RabbitMQ.Client.v7/9.5.2. Restore у середовищі підготовки недоступний.
- `Platform.EventBus` не залежить від сервісів. BLL залежить від загального контракту, а не API. Реєстрація — у Program.cs / IntegrationEvents.
- AppHost запускає один RabbitMQ із volume та Management UI. З'єднання singleton. Окремі канали для publish, consume та retry. Топологію оголошує фоновий сервіс і сам publisher до першої публікації; відсутність споживача не заважає накопиченню подій.
- SQL `rowversion` каталогу — 8 байтів, передається як 16 великих hex-символів; фіксована довжина дає однакове порядкування байтів/рядків. Початковий нуль у копії — стан до першої події. Два типи подій при одночасній зміні ціни/назви несуть однаковий повний знімок і версію. Перший застосовується, другий може бути позначено stale без втрати іншого поля.
- Orders: блокування ключів `UPDLOCK,HOLDLOCK`, INSERT EventId, зміна копії та COMMIT в існуючому UnitOfWork. Унікальний PK. Tombstone IsDeleted не руйнує FK та старі замовлення; процедура додавання позиції перевіряє IsDeleted під блокуванням. Дані OrderItems не оновлюються подіями.
- Reviews: у v3 стандартний Lab08/09 запуск налаштовано на Replica Set. На replica set бізнес-зміни та ProcessedEvents виконуються в одній WithTransactionAsync. Standalone залишено лише як режим сумісності; наведені далі застереження стосуються standalone. `gameNameSnapshots` зберігає останній стан; умовні UpdateMany за `catalogSourceVersion` захищають від регресу; `processedEvents` з унікальним `_id`/eventId записується після оновлень. Повторна доставка ремонтує незавершену проєкцію. CRUD редагує лише користувацькі поля; після вставки нового документа проєкція звіряється з канонічним локальним станом. У standalone повної атомарності між колекціями немає; можливий проміжний стан, а падіння між вставкою нового відгуку та його repair потребує наступної події/ручної звірки. Одночасна доставка різних payload з тим самим EventId не підтримується як валідний контракт.
- Існуючий L1/L2: `CacheKeys.InvalidateAsync` збільшує покоління scope та aggregator. Повторна доставка також інвалідує кеш. При відмові Redis pending invalidation повторюється фоновим процесом; pending у пам'яті може зникнути при аварійному рестарті, старі ключі мають TTL; L1 інших процесів не миттєво узгоджений (до TTL). Це не транзакційний кеш.
- Transactional Outbox не реалізовано (додатковий пункт). Commit передує publish. Якщо брокер недоступний, після commit publisher логує помилку, HTTP не повідомляє про фіктивний rollback; потрібна ручна звірка/повторна публікація актуального знімка. Публікації після commit не гарантують відсутність втрат у цьому вікні. `orders-events` навмисно не має обов'язкового підписника: факт зміни статусу доступний для майбутніх підписників, без binding він не зберігається.
- Відновлення: RabbitMQ automatic connection recovery, власний цикл повторної підписки з окремими каналами; publisher confirms, mandatory для подій каталогу і повторів. Не перевірено реальним перезапуском. Classic DLX не гарантує at-least-once пересилання у DLQ при відмові брокера під час dead-lettering; у нормальному режимі окремі DLQ durable.
- Окремий `TopologyService` опитує ready message count DLQ (`QueueDeclarePassiveAsync`) кожні 10 секунд; це не лічильник Nack і не кількість unacked повідомлень. За помилки вимір прибирається. Метрики не мають висококардинальних тегів.

## Попередні лабораторні

Відновлено Aspire Redis Distributed Caching (`AddRedisDistributedCache`) з відключеною автоактивацією та дублюючою health check, залишено власну degraded Redis-перевірку й fail-fast параметри. Перевірено існування Caching/ у BLL/Application. Generic Repository Orders має читання, CRUD специфічних агрегатів реалізований окремими репозиторіями; повний generic CRUD не додано, щоб не ламати stored procedures. Gateway readiness у вихідному проєкті має тільки self; збережено без змін, щоб не вводити каскадні відмови; потрібна окрема перевірка залежностей. gRPC retry/health, EF migrations і BSON mappings збережено, реальний запуск не перевірено. Нової EF-міграції не потрібно: ProcessedEvents належить Orders (Dapper), а не Catalog (EF).

## Запуск

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Start-Lab08.ps1
# В іншому вікні:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab08.ps1 -RunTests
powershell -ExecutionPolicy Bypass -File .\scripts\Test-Lab08Events.ps1 -KeepDemoData
```

Для старих лабораторних: `Start-Lab08.ps1 -DisableMessaging`, або `$env:Lab08__MessagingEnabled='false'` перед запуском старого AppHost. При прямому запуску API messaging активується за наявності connection string або явно заданого прапорця; AppHost за замовчуванням активує його. Не видаляйте volumes. Зовнішній Compose: `-ExternalCompose`, SQL/Mongo підготовлюються старими скриптами з новими змінами схеми. Облікові дані генеруються існуючим Common.ps1 та Aspire, секрети в репозиторій не додаються.
