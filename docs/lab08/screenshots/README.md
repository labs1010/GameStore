# Докази для здачі (не створені: середовище без Docker та SDK)

1. `01-rabbit-topology.png`: Aspire Dashboard → messaging → Management UI. Відкрити Exchanges/Queues, показати catalog-events, orders-events, catalog-events.dlx та дві основні й дві dead-letter черги. За необхідності зробити два знімки. Паролі/URI з секретами приховати.
2. `02-distributed-trace.png`: запустити Test-Lab08Events.ps1 -KeepDemoData, Dashboard → Traces → знайти PATCH /api/games/{id}/price; розгорнути publisher, Orders і Reviews, SQL/Mongo spans. Зафіксувати фактичний trace, не синтетичну діаграму.
3. `03-dlq.png`: у Management UI → Exchanges → default exchange → Publish message, routing key `orders.catalog-sync`, payload `{broken` (невалідний JSON). Дочекатися повідомлення в orders.catalog-sync.dlq; відкрити його з requeue=true та показати x-death. Не очищати чужі повідомлення.
4. Додатково: PowerShell з PASS результатами реального запуску, старий OrderItems.UnitPrice, новий GameSnapshots.Price, перейменовані review/discussion.

## Демонстрація відключення Orders / retry

З `-KeepDemoData` скрипт залишає окрему тестову гру та показує ID. У Aspire Dashboard зупинити лише orders-api, не RabbitMQ; через Catalog Swagger двічі змінити її ціну PATCH /api/games/{id}/price, кожного разу отримуючи актуальний RowVersion з GET. Management UI має показати накопичення. У Dashboard запустити orders-api, дочекатися Ready і перевірити GET http://localhost:5082/api/games — остання ціна. Повторна доставка: скопіювати коректне повідомлення з черги (requeue=true) і повторно опублікувати з тим самим EventId, MessageId, Type, x-schema-version (число 1), x-correlation-id та незмінним JSON. У логах знайти Duplicate.

Для retry: зупинити SQL Server лише після того, як valid message уже в черзі або готовий до обробки (Catalog теж використовує цей сервер). Зупинити Orders перед публікацією, змінити ціну, зупинити SQL, запустити Orders (якщо оркестратор дозволяє) або використати існуючий consumer і повторну доставку. Більш відтворюваний варіант: під час роботи брокера і споживача зупинити SQL, через Management UI надіслати попередньо збережений валідний payload у orders.catalog-sync; переглянути retry logs. Відновити SQL Server і Orders в Dashboard після експерименту. Через залежності Aspire зупинка SQL може зупинити застосунки, тому перевірити стан перед експериментом. Реальний сценарій не перевірено.
