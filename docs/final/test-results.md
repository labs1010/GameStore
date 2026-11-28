# Фактичні результати попереднього фінального аудиту

Актуальний звіт v3: [final-v3-report.md](final-v3-report.md), [stdout](final-v3-static-results.txt). Нижче — історичний аудит.

Виконано Python-скрипти на ізольованій копії source tree (без локальних секретів та build artifacts). Повний stdout: [static-results.txt](static-results.txt).

| Перевірка | До | Після |
|---|---:|---:|
| Lab04 | FAIL (старі залежності/solution) | 9/9 груп PASS |
| Lab05 | 23/25 | 25/25 |
| Lab06 | 29/34 | 34/34 |
| Lab07 | 35/35 | 35/35 |
| Lab08 | 36/36 | 36/36 |
| Lab09 | 30/30 | 30/30 |
| Lab10 | 185 статичних перевірок | 185/185, 16 YAML, 34 об'єкти |
| FinalStatic | нова | 17/17, включно з 52/52 відповідностями permission model |

Усі 8 скриптів завершилися exit 0; разом 371 статична перевірка/група PASS. Виявлено 28 csproj та 63 прямі NuGet package names; конфліктів декларацій прямої версії одного пакета не виявлено. Це не перевірка NuGet restore/transitive graph. 126 критеріїв у матриці — не 126 підтверджених оцінок.

| Інша перевірка | Фактичний стан |
|---|---|
| dotnet --info, tool restore, restore/build/test | НЕ ВИКОНАНО: dotnet відсутній |
| PowerShell сценарії | НЕ ВИКОНАНО: pwsh відсутній |
| SQL, Mongo, Redis, RabbitMQ, REST/gRPC, HTTP матриця | НЕ ВИКОНАНО |
| Docker build, Aspire Dashboard | НЕ ВИКОНАНО: docker відсутній |
| Pulumi preview/up | НЕ ВИКОНАНО: pulumi відсутній |
| Aspirate generate/apply, kubectl | НЕ ВИКОНАНО: інструменти відсутні |
| Університетська автоперевірка | НЕ ВИКОНАНО |

Локальне відтворення: `python scripts/Run-StaticChecks.py` або `scripts/Verify-AllLabs.ps1 -StaticOnly`; для build/test — `scripts/Verify-AllLabs.ps1`. Історичні звіти збережено без підміни результатів. Нові C# тести включено, але не запускалися.
