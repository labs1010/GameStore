# Контракти інтеграційних подій

| Тип | Exchange / routing key | Дані |
|---|---|---|
| GameCreatedEvent | catalog-events / game.created | GameId, Name, Price, SourceVersion, IsDeleted=false |
| GamePriceChangedEvent | catalog-events / game.price_changed | Повний знімок + OldPrice; Price = нова ціна |
| GameRenamedEvent | catalog-events / game.renamed | Повний актуальний знімок |
| GameDeletedEvent | catalog-events / game.deleted | Повний знімок з IsDeleted=true |
| OrderStatusChangedEvent | orders-events / order.status_changed | OrderId, OldStatus, NewStatus |

Спільні поля: EventId (Guid), OccurredAt (UTC), CorrelationId, SchemaVersion=1. Статуси: Draft, Submitted, Paid, Completed, Cancelled. JSON camelCase, дата UTC ISO 8601. Заголовки: x-correlation-id, x-schema-version (AMQP int), traceparent/tracestate/baggage за наявності контексту, x-retry-count під час повторів. MessageId = EventId, Type = ім'я record, ContentType=application/json, persistent=true.

SourceVersion — SQL Server RowVersion у hex (16 символів). Ціна у всіх подіях гри — актуальна. Контракт не потребує додаткового запиту до Catalog. Несумісна схема, невідомий тип, пошкоджений JSON і некоректні дані відхиляються.

```mermaid
sequenceDiagram
  participant C as Catalog
  participant DB as Catalog SQL
  participant R as RabbitMQ
  participant O as Orders
  participant M as Reviews
  C->>DB: SaveChangesAsync
  DB-->>C: Commit + RowVersion
  C->>R: Publish full snapshot
  R-->>C: Confirm
  par Orders
    R->>O: Deliver
    O->>O: SQL transaction + EventId
    O->>O: Invalidate cache
    O-->>R: Ack
  and Reviews
    R->>M: Deliver
    M->>M: Conditional document updates + EventId
    M->>M: Invalidate cache
    M-->>R: Ack
  end
```
