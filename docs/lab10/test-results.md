# Результати перевірки

## Виконано в середовищі підготовки

`python scripts/Check-Lab10Static.py` — 185 статичних перевірок пройдено, 16 YAML-файлів, 34 Kubernetes-об'єкти. Перевірено парсинг YAML/JSON/XML, існування ProjectReference, transitively required csproj у Dockerfile, узгодженість Service/Deployment/PVC, ConfigMap refs, replicas, probes, health mappings та h2c/DNS. Це структурний аналіз, не Kubernetes schema validation, не компіляція.

Вхідний Git bundle клоновано, `git fsck --full` без помилок. Евристичний пошук поширених форматів приватних ключів та токенів у 12 вхідних комітах не дав збігів; це не повний secret audit. Попередні тести не послаблено. Усі попередні файли звірено з вхідним архівом; див. `static-results.txt` і `preservation.txt`.

## Не виконано

У середовищі відсутні `dotnet`, `docker`, `kubectl`, `aspirate`, `pwsh`, `pulumi`. Відповідно, restore/build/xUnit, перевірка синтаксису PowerShell, Docker build, Aspirate generate/apply, kubectl dry-run, Runtime HTTP/gRPC, RabbitMQ, Redis, SQL/Mongo, Pod recovery та реальні 200/503 не виконані. Немає підстав заявляти про успішну компіляцію чи автоперевірку.

## Локальне повторення

`python -m pip install pyyaml` (за потреби), `python scripts/Check-Lab10Static.py`, потім команди у deployment-guide.md. Зберегти реальні докази за screenshots/README.md.
