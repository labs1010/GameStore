# Підготовка до захисту ЛР №5

## Простими словами

Раніше магазин складався з трьох окремих програм: замовлення, каталог, відгуки. Тепер Aspire запускає їх разом, Gateway приймає всі зовнішні запити, а Aggregator збирає дані з кількох програм в одну відповідь. ServiceDefaults — спільні налаштування, щоб у всіх сервісах були однакові журнали та трасування. Якщо відгуки перестануть працювати, замовлення й каталог усе одно доступні.

## 11 контрольних питань (стор. 17 методички)

1. **Роль AppHost і ServiceDefaults, чому AppHost без бізнес-логіки?** AppHost описує ресурси, конфігурацію та порядок запуску. ServiceDefaults налаштовує спільні функції. Бізнес-логіка залишається у відповідному сервісі, інакше порушується незалежність і розділення відповідальностей.
2. **Як працює service discovery?** AppHost передає конфігурацію адрес ресурсів залежним застосункам. Клієнт звертається до логічного імені `orders-api`, а resolver знаходить актуальний endpoint. Не потрібно знати випадковий порт.
3. **WithReference і WaitFor?** WithReference передає адресу чи рядок підключення; WaitFor затримує запуск до готовності залежності. Обидва потрібні, бо знати адресу не означає мати готовий сервіс. WaitForCompletion додатково очікує завершення bootstrap.
4. **CorrelationId і TraceId?** CorrelationId — ідентифікатор звернення, який визначає застосунок і може надати клієнт. TraceId — технічний W3C ідентифікатор дерева spans. Перший зручний для пошуку логів та підтримки, другий — для відтворення технічної послідовності.
5. **Як передається CorrelationId?** Middleware Gateway читає/створює X-Correlation-Id, YARP пересилає заголовок, middleware інших сервісів його зберігає. CorrelationIdHandler додає його у вихідні HTTP-запити Aggregator.
6. **Чому console logs не є Structured logs?** Dashboard не перетворює вивід консолі в OTLP. Serilog передає записи провайдеру OpenTelemetry через writeToProviders, який експортує структуровані записи в Dashboard.
7. **Що таке span і trace?** Span — одна операція з початком, завершенням та атрибутами. Trace — пов'язане дерево таких операцій. HTTP traceparent містить контекст батьківського span, який продовжують інші сервіси; SQL/Mongo spans додаються інструментацією.
8. **Навіщо Task.WhenAll? Чому не WaitAll/Result?** Незалежні I/O-виклики перекриваються в часі; очікування не блокує потік. WaitAll і Result блокують потік та погіршують пропускну здатність. У GameStore спочатку отримуємо замовлення, а потім паралельно ігри та відгуки.
9. **Як діяти при недоступності одного сервісу?** Якщо це Catalog/Reviews — повертаємо доступні дані та warnings. Без Orders немає ключів для композиції: 404 для відсутнього замовлення, 503 для недоступності. Скасування клієнтом не приховується.
10. **Навіщо Gateway?** Одна точка входу, маршрути, централізована телеметрія й логічні адреси, незалежні від внутрішніх портів. Клієнт не мусить знати топологію мікросервісів.
11. **Що буде без обробки часткових відмов?** Виняток з одного завдання пошириться через await Task.WhenAll, і весь запит зазвичай завершиться помилкою, хоча інші дані могли бути доступні.

## Сценарій захисту (3–5 хвилин)

- 0:00–0:40: мета та схема GameStore. Показати `Platform.slnx` і структуру Services, підкреслити незалежні БД.
- 0:40–1:20: `Platform.AppHost/AppHost.cs`: AddSqlServer/AddMongoDB, volumes, WithReference, WaitForCompletion, WithHttpHealthCheck; `Platform.DatabaseInit/Program.cs` готує схеми.
- 1:20–2:00: `Platform.ServiceDefaults/Extensions.cs`, CorrelationIdMiddleware/Handler. Пояснити різницю correlation/trace.
- 2:00–2:40: `Platform.ApiGateway/appsettings.json`, показати конфлікт /api/games та transform, виконати GET через порт 5000.
- 2:40–3:30: `Platform.Aggregator/Services/OrderAggregator.cs`, показати Task.WhenAll та композит. `Verify-Lab05.ps1` для повної відповіді.
- 3:30–4:30: Dashboard → Traces/Structured logs, відфільтрувати ID. Stop reviews-api, повторити `Verify-Lab05.ps1 -ExpectPartial`, показати warnings; Start reviews-api, повторити повний запит. Відповісти на питання викладача.

## Команди для показу

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Start-Lab05.ps1
# У другому терміналі після Running/Healthy:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab05.ps1 -Crud
# Після Stop reviews-api в Dashboard:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab05.ps1 -ExpectPartial
# Після Start reviews-api:
powershell -ExecutionPolicy Bypass -File .\scripts\Verify-Lab05.ps1
```

Реальні знімки отримати за інструкцією `screenshots/README.md`. Не показувати очікувані результати як факти до виконання перевірки.
