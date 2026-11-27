# Архітектура Orders

```mermaid
flowchart TD
    Client["Swagger або HTTP-клієнт"] --> Api["Orders.Api · MVC"]
    Api --> Bll["Orders.Bll · сервіси"]
    Bll --> Dal["Orders.Dal · IUnitOfWork"]
    Bll --> Domain["Orders.Domain"]
    Dal --> Domain
    Dal --> C["CustomerRepository · ADO.NET"]
    Dal --> O["OrderRepository і OrderItemRepository · Dapper"]
    Dal --> G["GameSnapshotRepository · Dapper"]
    C --> DB["GameStoreOrders"]
    O --> DB
    G --> DB
```

Program.cs пов'язує інтерфейси з реалізаціями. Контролер отримує сервіс через конструктор. Domain не залежить від драйвера БД. Адміністративні скрипти виконуються окремо від API. Дані Catalog і Reviews залишаються у власних базах.

```mermaid
sequenceDiagram
    participant B as OrderService
    participant U as UnitOfWork
    participant R as Репозиторії
    participant S as SQL Server
    B->>U: BeginTransactionAsync
    B->>R: Знайти активного покупця
    R->>S: SELECT Customers
    B->>R: Створити чернетку
    R->>S: usp_CreateOrder і OUTPUT Id
    loop Кожна позиція
        B->>R: Перевірити гру й прочитати версію
        R->>S: SELECT GameSnapshots та Orders
        opt Гру знайдено
            B->>R: Додати позицію
            R->>S: usp_AddOrderItem
        end
    end
    alt Усі позиції записано
        B->>R: Прочитати агрегат
        B->>U: CommitAsync
    else Виняток на будь-якому кроці
        B->>U: RollbackAsync
    end
```

Після помилки цикл негайно припиняється. У сценарії другої невідомої гри запис першої позиції вже існує в транзакції. Після відкату окреме з'єднання не бачить нового замовлення.
