# Відповідність критеріям

Шляхи Orders.* наведено відносно Services/Orders/. Факт перевірки означає огляд вихідних файлів. Автоматична система курсу не запускалася.

| № | Критерій | Файли | Символ / розділ | Як відтворити | Фактичний результат і межа |
|---|---|---|---|---|---|
| 1 | Шари та DI | Platform.slnx, Orders.Api/Program.cs | AddScoped | Відновити залежності, build, API-тести | Реалізація присутня. Виконання не перевірено. |
| 2 | Спільний контракт | Orders.Dal/Contracts.cs | IGenericRepository<T> | Переглянути два похідні інтерфейси | Спільне читання підтверджено. Запис спеціалізований. |
| 3 | Чистий ADO.NET | Orders.Dal/CustomerRepository.cs | ReadAsync, AddAsync, ChangeAsync | Створити та прочитати O’Brien | Реалізація присутня. Виконання не перевірено. |
| 4 | Два Dapper-репозиторії | Orders.Dal/RepositoryBase.cs, OrderRepository.cs | GameSnapshotRepository, OrderRepository | GET games, GET orders, SQL-тести | Реалізація присутня. Виконання не перевірено. |
| 5 | Параметри і ресурси | Orders.Dal/CustomerRepository.cs, RepositoryBase.cs | SqlParameter, Command, DisposeAsync у UnitOfWork | SQL-тест апострофа та огляд using | Реалізація присутня. Виконання не перевірено. |
| 6 | Unit of Work | Orders.Dal/UnitOfWork.cs, Orders.Api/Program.cs | BeginTransactionAsync, CommitAsync, RollbackAsync | Test-Sql.ps1 | Реалізація присутня. Виконання не перевірено. |
| 7 | DTO і профіль | Orders.Bll/Dtos.cs, OrdersProfile.cs | OrdersProfile | MappingConfigurationIsValid | Реалізація присутня. Виконання не перевірено. |
| 8 | Транзакція | Orders.Bll/OrderService.cs | CreateAsync | Verify-Lab02.ps1 та Test-Sql.ps1 | Реалізація присутня. Виконання не перевірено. |
| 9 | Доменні винятки | Orders.Domain/Exceptions.cs, Orders.Dal/RepositoryBase.cs | TranslateAsync | 404, 409 у негативних тестах | Реалізація присутня. Виконання не перевірено. |
| 10 | Два рівні валідації | Orders.Bll/Dtos.cs, OrderService.cs | CreateOrderDto, CurrentAsync | Порожній список, відсутня гра, застаріла версія | Реалізація присутня. Виконання не перевірено. |
| 11 | Контролери, Swagger | Orders.Api/Controllers/, Orders.Api/Program.cs | CustomersController, OrdersController, GamesController | SwaggerListsApi та HTTP-запити | Реалізація присутня. Виконання не перевірено. |
| 12 | ProblemDetails | Orders.Api/DomainExceptionHandler.cs, Program.cs | TryHandleAsync, InvalidModelStateResponseFactory | ApiTests.ProblemAsync | Реалізація присутня. Виконання не перевірено. |
| 13 | Aspire | Platform.AppHost/AppHost.cs | AddSqlServer, AddDatabase, WaitForCompletion | Запуск AppHost, Dashboard і Swagger | Реалізація присутня. Виконання не перевірено. |
| 14 | README | README.md | Запуск і приклад POST /api/orders | Повторити інструкцію на Windows | Команди та приклади присутні. Локальний запуск очікує перевірки. |
