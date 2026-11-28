# RabbitMQ: топологія та життєвий цикл

```mermaid
flowchart LR
  C[Catalog publisher] --> E[catalog-events topic]
  E -->|game.*| Q1[orders.catalog-sync]
  E -->|game.*| Q2[reviews.catalog-sync]
  Q1 --> O[Orders consumer]
  Q2 --> R[Reviews consumer]
  Q1 -->|Nack false| D[catalog-events.dlx direct]
  Q2 -->|Nack false| D
  D -->|orders.catalog-sync.dlq| D1[Orders DLQ]
  D -->|reviews.catalog-sync.dlq| D2[Reviews DLQ]
  OP[Orders publisher] --> OE[orders-events topic]
```

Exchange/queues durable, autoDelete=false, exclusive=false, prefetch=10. DLX direct, окремий dead-letter routing key для кожної черги; retry йде через default exchange виключно до проблемної черги, а не всім підписникам. `orders-events` без binding за замовчуванням.

```mermaid
flowchart TD
  A[Deliver autoAck false] --> B[Deserialize validate and handle]
  B -->|Success| C[Commit / cache invalidation]
  C --> ACK[Ack]
  B -->|Permanent failure| N[Nack requeue false]
  B -->|Transient failure| T{retry count less than 3?}
  T -->|No| N
  T -->|Yes| P[Delay 1-3 s and republish to same queue]
  P --> F{Publisher confirm?}
  F -->|Yes| ACK
  F -->|No| X[Do not Ack; reopen channel]
  X --> A
  N --> D[DLX]
  D --> Q[Dedicated DLQ]
```

MaxRetries=3: одна початкова обробка + три повтори. Після помилки повторної публікації оригінал не підтверджується; після відновлення каналу можливе повторне доставлення з тим самим лічильником. Таким чином retry для бізнес-збою обмежений, а відмова брокера може подовжити доставку. EventId, тіло, тип, correlation та trace залишаються незмінними. Не очищати DLQ автоматично.

Ручний replay: у Management UI відкрийте відповідну DLQ, прочитайте повідомлення з requeue=true; перевірте x-death, тип та EventId, виправте причину. Якщо дані валідні, опублікуйте те саме тіло та метадані через default exchange (routing key = назва вихідної черги), встановіть x-retry-count=0. Лише після підтвердженого успіху видаліть конкретне повідомлення з DLQ. Не очищайте всю чергу. Для пошкодженого JSON виправлення погодьте з джерелом даних; не повторюйте його бездумно.
