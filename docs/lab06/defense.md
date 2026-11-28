# Захист — Лаб. 06

## 10 контрольних питань (методичка, с. 13–14)

1. **Переваги gRPC над REST, роль HTTP/2?** gRPC має типізовані контракти, бінарний формат Protobuf і мультиплексування кількох потоків через одне HTTP/2-з'єднання до конкретного сервісу. REST зручний для браузера та зовнішніх клієнтів. gRPC не обов'язково швидший у кожному сценарії: це перевіряємо вимірюванням.
2. **Локальний і розподілений кеш?** L1 знаходиться в RAM процесу: дуже швидкий, але не спільний. Redis — мережевий, спільний для різних екземплярів; має додаткову затримку і залежить від доступності мережі.
3. **Дворівневий кеш і TTL?** Спочатку L1, потім Redis, потім БД. На промаху дані повертаються в кеші. L1 має коротший TTL, бо він не бачить автоматично змін інших реплік.
4. **Cache-aside та інвалідація?** Програма сама перевіряє кеш і завантажує дані з БД лише за промаху. Після успішного запису змінюємо покоління ключів: старі картки, списки та агрегат стають недоступними для нових читань.
5. **Сумісність Protobuf?** Бінарні поля визначаються номерами й wire type, а не іменами. Додавання нового поля зазвичай сумісне; заміна номера існуючого поля робить його невідомим старому клієнту. Окремий тест демонструє це без зміни виробничого контракту.
6. **Task.WhenAll?** Запускаємо незалежні запити до Catalog і Reviews, а потім асинхронно очікуємо їх усі. Час ближчий до найповільнішого незалежного запиту, а не до суми; обробляємо часткові відмови.
7. **CorrelationId у metadata?** Глобальний CorrelationIdHandler з Lab05 налаштований у HttpClientFactory. gRPC-клієнти створюються через ту саму фабрику, тому HTTP/2 header стає metadata; middleware читає його в цільовому сервісі.
8. **OpenTelemetry gRPC?** HttpClient/ASP.NET Core передають W3C trace context, client Activity і серверний span мають спільний TraceId; interceptor додає rpc.service/method/status. OTLP передає телеметрію Dashboard.
9. **Як обрати TTL?** Часто змінювані дані мають короткий TTL, стабільні довідники можуть жити довше. L1 60 с, L2 5 хв, агрегат 30 с; L1 не перевищує залишку L2. TTL не заміняє інвалідацію.
10. **Чому не кешуємо часткову відповідь?** Після відновлення сервісу клієнт інакше продовжить отримувати неповні дані. Кешуємо лише повну відповідь без warnings.

## Сценарій на 3–5 хвилин

1. У Lab05 сервіси спілкувалися HTTP REST. У Lab06 зовнішній API лишився REST, внутрішня агрегація працює через gRPC. Покажіть три `.proto` та типізовану реєстрацію в `Platform.Aggregator/Program.cs`.
2. Покажіть `AppHost.cs`: Redis з volume, references; окремі HTTP/2 endpoints. У Dashboard перевірте Redis Running.
3. Покажіть `Platform.Caching/TwoLevelCache.cs`: спочатку пам'ять, потім Redis, нарешті БД. В `GameService.cs` знайдіть `ReadAsync` і `InvalidateAsync` після `SaveChangesAsync`. Зробіть GET двічі; другий trace без SQL-span. PUT змінює ціну, GET отримує нову.
4. Покажіть `OrderAggregator.cs`, `GrpcClients.cs`: `Task.WhenAll`, дедлайни, partial warnings і Redis TTL 30 с. Запустіть GET з `bypassCache=true`; у Traces знайдіть client/server gRPC spans. Зупиніть Catalog і повторіть: order з warnings, без кешування часткової відповіді.
5. Покажіть `LoggingInterceptor.cs`, `CacheMetrics.cs` і ненульові cache.hits в Metrics. Поясніть фактичні результати `Benchmark-Lab06.ps1`. Якщо вони ще не отримані, прямо скажіть, що порівняння підготовлене, а вимірювання не виконано.

## Файли для демонстрації

- `Platform.AppHost/AppHost.cs`, `Platform.Aggregator/Program.cs`
- `Services/{Orders,Catalog,Reviews}/.../Protos/*.proto`, `Grpc/*GrpcService.cs`
- `Platform.Caching/TwoLevelCache.cs`, `Platform.Caching/CacheMetrics.cs`, `Platform.ServiceDefaults/LoggingInterceptor.cs`
- `Services/Catalog/Catalog.Bll/GameService.cs`, `Services/Reviews/Reviews.Application/Reviews/Queries/GetReviewsList/GetReviewsListQuery.cs`
- `Platform.Aggregator/Services/OrderAggregator.cs`, `Clients/GrpcClients.cs`
- `Platform.Tests/CacheTests.cs`, `Platform.Tests/GrpcMappingTests.cs`, `Services/Catalog/Catalog.Tests/GrpcTests.cs`
