# GameStore Final-v3 — підготовка до публікації

## Підсумок

| Версія | Підтримано | Частково | Відсутні | Вага П |
|---|---:|---:|---:|---:|
| Final (за історичним аудитом v2) | 108 | 17 | 1 | 84,6 |
| Final-v2 (за історичним аудитом) | 119 | 6 | 1 | 93,6 |
| Final-v3 (консервативна статична оцінка) | 121 | 4 | 1 | 95,0 |

Це не оцінка університету. [Офіційна матриця всіх 126 критеріїв](official-criteria-audit-v3.md). Усі десять HTML повторно прочитано: 126 назв, описів, ваг та типів збігаються з v2 (100 балів). Приховані AST-патерни не збережені в HTML. Повторно знайдено 381 попередній текстовий маркер без урахування регістру; 364 з них належать незміненим критеріям і повторно прив'язані до актуальних рядків у матриці. Це перевірка регресій за ознаками, а не повний незалежний семантичний аудит 126 реалізацій.

## Сім цільових критеріїв

| № | Стан | Зміна |
|---|---|---|
| 3.12 | П | ProblemDetails 404/400/409/500, діагностика лише Development без тексту винятків, один безпечний запис логування; xUnit сценарії. |
| 4.3 | П | Rating/Text збережені як VO всередині сутностей, BSON і DTO лишаються скалярними; розширений round-trip тест. |
| 5.1 | Ч | Граф 28 проєктів без циклів і зворотного посилання на AppHost; прямі посилання на DAL/BLL/Security/EventBus/Caching збережені через вимоги інших робіт. |
| 8.9 | Ч | Lab08/09 за замовчуванням запускає authenticated Compose Replica Set + Aspire із зовнішніми БД; manual Kubernetes primary readiness, directConnection, унікальний EventId, транзакційний шлях; додано тест відкату і конкурентної доставки. Старі профілі та Aspirate залишаються standalone, runtime не підтверджено. |
| 9.7 | Ч | Ручна міграція ApplicationDbContext + Designer + Snapshot, EF Core 8.0.22; не згенеровано EF CLI. Seeder перевіряє всі три набори перед запуском. ConfigurationDbContext і PersistedGrantDbContext (Duende 7.0.8) відсутні. |
| 9.12 | Ч | UMA/RPT явно запитує назву ресурсу; існуючі Authorization Code/PKCE, Client Credentials, composite roles, audience mapper і тестові користувачі збережені. Додано outputs і порівняння отриманих permissions з матрицею до HTTP-тестів. Немає live перевірки; буквальна вимога mapper permissions лишається ризиком. |
| 10.1 | Н | Безпечні YAML можна додавати в Git, локальний стан і секрети ігноруються; справжній Aspirate output відсутній, ручні YAML не підміняють його. |

Keycloak: Authorization Services видає RPT після оцінки policies, а не через статичний mapper, що надає доступ. Джерело для поведінки UMA/RPT: [Keycloak Authorization Services Guide](https://www.keycloak.org/docs/26.7.5/authorization_services/). Проєкт зафіксовано на Keycloak 26.0.8 та Pulumi.Keycloak 6.0.0; сумісність конкретної версії API потрібно перевірити живим Pulumi preview/up.

## Реальні перевірки

- `python scripts/Run-StaticChecks.py`: exit 0, 8/8 скриптів, 371 рядок PASS. Повний stdout: [final-v3-static-results.txt](final-v3-static-results.txt). Існуючі статичні скрипти не змінено.
- 28 csproj, 63 прямі назви NuGet-пакетів, одна задекларована версія кожного пакета, references існують, циклів не виявлено. Транзитивний граф NuGet не відновлювався.
- 52/52 статичних відповідностей дозволів Pulumi і атрибутів API; 0/52 live HTTP. Не створено фіктивних результатів.
- 16 YAML файлів ручного Kubernetes, 35 об'єктів, успішний статичний parsing; Kubernetes API не перевірено.
- `bash -n` для 3 Mongo shell scripts, `git diff --check`: успішно. Перевірено, що Git не ігнорує звичайний generated deployment YAML, але ігнорує secret.yaml та aspirate-secrets.json.
- `dotnet`, `docker`, `podman`, `pwsh`, `pulumi`, `aspirate` не знайдено. Запити curl до dot.net та api.nuget.org завершилися помилкою DNS. Тому SDK 9.0.308, NuGet packages, EF CLI та Aspirate не встановлено. `restore/build/test`, pending model changes, runtime SQL/Mongo/Redis/RabbitMQ/gRPC/HTTP, Pulumi preview/up і Kubernetes не виконано; нові xUnit не запускалися. Не стверджується, що 28 проєктів компілюються.
- Git bundle відновлюється без build. Історія збережена, main оновлено fast-forward до v3. Старі bundles не є tracked файлами й не мають потрапити на GitHub. Перевірка секретів за назвами і типовими сигнатурами — евристична, не гарантує відсутність усіх можливих конфіденційних значень.

## Перед автоперевіркою

Для публікації поточного дерева жодної генерації, локальної БД чи секретів не потрібно: [github-quickstart.md](github-quickstart.md). Для виконання залишкових вимог перед спробою на максимальний бал на машині з достатнім диском згенеруйте `Platform.IdentityServer/Migrations/ConfigurationDbContext/` та `Platform.IdentityServer/Migrations/PersistedGrantDbContext/` (migration + Designer + ModelSnapshot) через `Initialize-Lab09Migrations.ps1 -Mode IdentityServer`; перевірте також ручну ApplicationDbContext. Згенеруйте справжній `Platform.AppHost/aspirate-output/` через `Generate-Lab10Aspirate.ps1`, не комітьте Secret або локальні параметри. Зробіть restore/build/test, перевірте транзакції, Pulumi і Kubernetes. Скріншоти лише реального запуску, якщо потрібні викладачу. Університетська автоперевірка не виконувалась.
