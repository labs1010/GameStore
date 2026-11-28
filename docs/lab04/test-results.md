# Фактичні результати перевірок ЛР №4

## Виконано у середовищі підготовки

| Перевірка | Фактичний результат |
|---|---|
| `python scripts/Test-Lab04Static.py <GameStore-Lab03.zip>` | Успішно: 5 графів ProjectReference, 16 проєктів рішення; XML/JSON читаються; внутрішні шари не використовують MongoDB.Driver; перевірено фікстури, посилання, схему |
| Побайтне порівняння з початковим ZIP | 148/148 файлів збережено; 139 без змін, 9 змінено навмисно; Orders, Catalog, SQL і вихідні JSON-фікстури не змінено |
| `node --check` | Успішно для db/p3/collections.js, seed.js, verify.js, scripts/access.js, reviews-init-access.js |
| Перевірка синтаксису трьох JS object expressions C# migration pipeline | Успішно в Node.js (не виконання в MongoDB) |
| `dotnet --info` | Не виконано: `dotnet: command not found`, exit 127 |
| `dotnet restore Platform.slnx` | Не виконано: `dotnet: command not found`, exit 127 |
| `dotnet build Platform.slnx` | Не виконано: `dotnet: command not found`, exit 127 |
| `dotnet test Platform.slnx` | Не виконано: `dotnet: command not found`, exit 127 |
| `docker --version` | Не виконано: `docker: command not found`, exit 127 |
| Доступ до api.nuget.org | DNS не резолвиться у середовищі підготовки; відновлення пакетів не виконано |

Статичні перевірки не доводять, що C# компілюється або драйвер MongoDB працює. Критерії покрито вихідним кодом, але університетська автоперевірка не запускалася. Реальних HTTP-логів, скриншотів, результатів MongoDB або пройдених xUnit тестів немає.

## Підготовлені тести

- DomainTests: Rating=10; рівність VO; атомарність доменної зміни стану; ліміт і незмінність коментарів; старий BSON і round trip; нормалізація без втрати полів.
- ApplicationTests: блокування handler і БД при Rating=10; асинхронний duplicate check; AutoMapper nested mapping; заборона залежностей внутрішніх шарів від зовнішніх.
- MongoIntegrationTests: один комплексний opt-in тест на реальній MongoDB в ізольованій випадковій БД: bootstrap, старі документи, HTTP 200/201/204/400/404/409, унікальність, пошук, пагінація, дві конкурентні зміни, schema validation (code 121), індекси та повторний seed. Не запускається без `GAMESTORE_REVIEWS_TEST_URI` (skip). У тестовій БД використано адміністративний URI, тому перевірку мінімальних дозволів виконує окремий реальний запуск через Prepare-Lab04.ps1.
- Verify-Lab04.ps1: HTTP smoke checks для реального API; перевіряє коди, Location, версії, дублікат, GET Discussion/Message. Створює лише окремий QA-відгук і прибирає його після перевірки.

## Залишилося підтвердити на Windows

1. NuGet restore, збірку всіх проєктів і xUnit; виправити будь-які помилки компіляції/пакетів, якщо виникнуть.
2. Живий MongoDB bootstrap з існуючим volume, role init/CRUD, JSON Schema, BSON, текстовий пошук, concurrency, повторний seed, реальні HTTP-відповіді.
3. Повну регресію попередніх робіт: `scripts/Verify.ps1`, `scripts/Verify-Lab02.ps1`, `scripts/Verify-Lab03.ps1` з відповідними запущеними сервісами (вказівки в старих розділах README), EF Core міграції та Aspire.
4. Випадок MongoDB offline / 503, фактичні логи PerformanceBehavior >500ms, реальні скриншоти, університетську перевірку.

## Відомі обмеження

- Повний If-Match, cursor pagination, caching, replica set transactions, повний CRUD Discussion/Message — додаткові або поза обов'язковим мінімумом. GET ETag + expectedVersion підтримуються.
- Старі документи з дубльованою парою gameId/author.userId потребують ручного розбору перед unique index; дані автоматично не видаляються. Розгортання передбачає використання збереженого .env при існуючих volumes.
- Старі потенційні проблеми Orders Generic Repository, EF migration та адміністративний Catalog в окремій гілці Aspire не змінювалися; runtime не перевірено.
- Custom IHealthCheck замість окремого NuGet пакета; MediatR 12.4.1 замість ліцензійної 13+. AutoMapper 15.1.4 залишено з можливістю передати справжній LuckyPenny__LicenseKey.
- API не має автентифікації авторів; їх ідентифікатори передаються клієнтом, legacy IDs синтетичні. Це навчальний API, не production-ready сервіс.
