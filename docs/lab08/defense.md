# Захист ЛР №8

## Сценарій на 3–5 хвилин

1. У ЛР №8 я додав RabbitMQ, щоб Catalog не викликав Orders і Reviews синхронно при кожній зміні гри. В AppHost брокер запускається з постійним volume та Management UI.
2. Catalog зберігає зміни у SQL Server і лише після успіху публікує immutable integration event. Подія містить EventId, CorrelationId, час, версію схеми та повний знімок гри. Orders і Reviews отримують незалежні копії повідомлення через topic exchange.
3. Orders в одній транзакції реєструє EventId та змінює GameSnapshots. Старі OrderItems зберігають назву і ціну моменту створення. Reviews оновлює gameName всіх відгуків і дискусій. MongoDB standalone має повторювані умовні оновлення, але не повну міжколекційну транзакцію.
4. Повторний EventId не застосовує бізнес-зміну вдруге. RowVersion захищає від старих подій. Успіх — Ack, тимчасова помилка — до 3 повторів, постійна — Nack без requeue до власної DLQ. Confirm повторної публікації перед Ack оригіналу.
5. OpenTelemetry переносить W3C trace context через RabbitMQ. У Dashboard має бути один trace з HTTP, publish, consume і DB spans. Redis кеш інвалідується після реплікації. Outbox не реалізовано: між commit і publish існує вікно втрати події.

## Контрольні питання (с. 14–15)

1. **Синхронний gRPC та асинхронна комунікація.** gRPC очікує відповідь від іншого сервісу; підходить для негайного запиту даних. Подія — повідомлення про факт; підходить для незалежної обробки, реплікації та роботи підписників після тимчасового відключення.
2. **Eventual consistency.** Копії узгоджуються не миттєво, а після доставки й обробки. Catalog — власник ціни/назви. Orders оновлює GameSnapshots, Reviews — gameName; історія замовлення незмінна.
3. **Чому immutable та самодостатні.** Подія є фактом, який уже відбувся. Вона не повинна змінюватися, а повний payload дозволяє обробити її навіть за недоступності Catalog.
4. **Publish-subscribe.** Exchange приймає повідомлення й визначає маршрути; queue зберігає для конкретного споживача; binding з'єднує exchange і queue за шаблоном. `game.*` доставляє всі події гри в обидві черги.
5. **Ідемпотентність.** Повторна обробка не змінює бізнес-стан удруге. RabbitMQ використовує at-least-once: після збою між commit та Ack можливий дублікат. EventId і унікальний ключ захищають від нього; версія джерела захищає від out-of-order.
6. **Публікація після збереження та Outbox.** SaveChanges/Commit → Publish. Це усуває подію при rollback, але не гарантує доставку при падінні між ними. Transactional Outbox записує подію в тій самій транзакції, фоновий publisher надсилає її з підтвердженням. Тут outbox не реалізовано.
7. **DLX та DLQ.** DLX — exchange для відхилених повідомлень, DLQ — черга ручного аналізу. Nack(requeue:false) маршрутизує постійний збій або вичерпані спроби до відповідної DLQ.
8. **Чому повторна публікація.** Requeue повертає оригінал без зміни заголовків, тому не можна збільшити x-retry-count. Републікуємо з новим лічильником у ту ж чергу; після confirm підтверджуємо старе повідомлення.
9. **Трасування.** Publisher через OpenTelemetry TextMapPropagator передає traceparent, tracestate і baggage. Consumer відновлює батьківський ActivityContext та створює Consumer span. CorrelationId окремо зв'язує бізнес-логи.
10. **Тимчасовий та постійний збій.** Недоступність БД або таймаут можуть минути — retry. Невалідний JSON/тип/версія/дані не виправляться повтором — DLQ. Усі помилки логуються зі stack trace.

## Що показати

- `Platform.AppHost/AppHost.cs` — брокер, volume, references.
- `Platform.EventBus/Topology/Topology.cs` — exchange, bindings, DLX/DLQ.
- `Platform.EventBus/Events/IntegrationEvent.cs` — контракти.
- `Platform.EventBus/Publishing/RabbitMqEventPublisher.cs` — persistent JSON та confirms.
- `Services/Catalog/Catalog.Bll/GameService.cs` — publish після SaveChanges.
- `Platform.EventBus/Consumers/CatalogEventsConsumer.cs` — manual Ack/Nack, retry.
- `Services/Orders/Orders.Dal/UnitOfWork.cs` і `db/p1/lab08-events.sql` — SQL idempotency.
- `Services/Reviews/Reviews.Infrastructure/Persistence/GameNameProjection.cs` — MongoDB update-many.
- `Platform.EventBus/Tracing/TracePropagation.cs` — W3C.
- Management UI, Aspire Traces, результат Test-Lab08Events.ps1.
