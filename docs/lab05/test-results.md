# Фактичні результати перевірки

## Виконано

- Прочитано 18 сторінок методички та 15 критеріїв зі скриншотів; звірено контракти контролерів, DTO, версії SDK і AppHost.
- Запущено `scripts/Test-Lab05Static.py` з попереднім ZIP: результат у `static-checks.txt` (перевірки структури, XML/JSON, графа залежностей, маршрутів, збереження файлів). Це не компіляція і не університетська автоперевірка.
- Спроби `dotnet --info`, `dotnet tool restore`, `dotnet restore Platform.slnx`, `dotnet build Platform.slnx`, `dotnet test Platform.slnx`, `docker info` повернули exit 127: команди не знайдені. Лог `environment-checks.txt`. Мережевий доступ до api.nuget.org у контейнері не працює; SDK/пакети не встановлювалися.

## Тести, підготовлені до запуску

`Platform.Tests`: 15 тестових випадків (4 комбінації доступності, 404, 503, бар'єр паралельності, timeout, cancellation, неочікуваний виняток, 3 варіанти middleware, handler, DI). Підрахунок за атрибутами; фактичні pass/fail невідомі. Тести не використовують БД; попередні інтеграційні тести в Services залишаються доступними. Після відновлення пакетів виконати `dotnet test Platform.slnx` та окремо `dotnet test Platform.Tests`.

## Не підтверджено

- Restore/build/test, сумісність усіх транзитивних NuGet-залежностей, реальна DI-ініціалізація.
- Docker, readiness ресурсів, міграції EF Core, BSON round-trip та grants обмежених користувачів; повторний запуск на вже існуючих volumes.
- Живі маршрути YARP, CRUD, HTTP 404/503, часткові відмови, відновлення сервісів, correlation propagation, OTLP Structured logs і спільний trace з SQL/Mongo spans.
- Повнота Generic Repository Orders з попередньої роботи не перевірялася; рефакторинг поза обсягом ЛР5.
- Університетська автоматична перевірка, публікація GitHub і скриншоти Dashboard не виконані.

## Локальна перевірка

Запустити `Start-Lab05.ps1`, після Healthy/Running — `Verify-Lab05.ps1 -Crud`. У Dashboard перевірити /health кожного API, звичайну та часткову відповідь (див. `screenshots/README.md`). Для тесту з попередніми даними використати `-ExternalCompose` після зупинки AppHost. Не видаляти volumes.
