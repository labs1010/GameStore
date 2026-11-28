# Матриця 13 критеріїв автоперевірки

Статус «Код» означає знайдену реалізацію, не підтверджену збіркою/виконанням чи університетською перевіркою. «Частково» — відоме обмеження.

| № | Критерій | Файл / клас / метод | Статус |
|---|---|---|---|
|1|RabbitMQ, volume, Management UI|Platform.AppHost/AppHost.cs — AddRabbitMQ/WithDataVolume/WithManagementPlugin|Код|
|2|Aspire client / 7.x / health|Platform.EventBus.csproj; Program.cs трьох сервісів — AddRabbitMQClient; ServiceDefaults/Extensions.cs — наявний health|Код|
|3|Топологія|Platform.EventBus/Topology/Topology.cs — DeclareTopologyAsync; TopologyService|Код|
|4|Immutable events|Platform.EventBus/Events/IntegrationEvent.cs — records|Код|
|5|Persistent JSON publisher|Platform.EventBus/Publishing/RabbitMqEventPublisher.cs — PublishAsync; Catalog.Api/IntegrationEvents/PublishingRegistration.cs|Код|
|6|Після збереження|Catalog.Bll/GameService.cs — Create/Update/ChangePrice/Delete; Orders.Bll/OrderService.cs — ChangeStatusAsync|Код; без outbox (опційно)|
|7|BackgroundService, manual ack|Platform.EventBus/Consumers/CatalogEventsConsumer.cs — ExecuteAsync; API IntegrationEvents, Program.cs|Код|
|8|Ack/Nack|CatalogEventsConsumer.OnMessageAsync|Код|
|9|Idempotency|Orders.Api/IntegrationEvents/GameProjectionHandler.cs, Orders.Dal/UnitOfWork.cs, db/p1/lab08-events.sql; Reviews.WebApi/IntegrationEvents, GameNameProjection.cs, processedEvents|Частково: SQL і Mongo Replica Set мають транзакційну реалізацію; стандартний Lab08 запуск вимагає Replica Set; live не підтверджено, Aspirate standalone|
|10|Реплікація|Обидва GameProjectionHandler, UnitOfWork.ApplyGameSnapshotAsync, GameNameProjection.ApplyAsync|Код|
|11|Retry count/max|CatalogEventsConsumer, RetryPolicy.MaxRetries, confirm before Ack|Код|
|12|Trace|Tracing/TracePropagation.cs, publisher/consumer ActivitySource, ServiceDefaults.Extensions|Код|
|13|Логи|Publisher, CatalogEventsConsumer, GameProjectionHandler; ILogger/Serilog LogContext|Код|

Усі 13 критеріїв мають реалізацію в коді, 12 без відомої прямої прогалини у формулюванні критерію, один з обмеженням MongoDB. Жоден не підтверджений університетською автоперевіркою. Докази runtime — після локального запуску.
