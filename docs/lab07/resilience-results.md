# Експеримент: до та після

Не виконано в середовищі підготовки: немає .NET, Docker і PowerShell. Порожні клітинки не є нульовими результатами.

Запуск: `./scripts/Start-Lab07.ps1 -EnableFaults` в одному PowerShell; в іншому `./scripts/Test-Lab07Resilience.ps1 -OrderId <id>`. Скрипт вмикає `once` (перша спроба на correlation ID повертає 503), порівнює HTTP без політики і з політикою за однакової кількості запитів, потім постійний збій, відновлення та затримку. Завжди намагається повернути режим off. CSV містить фактичні HTTP коди, warnings, тривалість, correlation IDs; summary — частки, середню і p95 (nearest-rank). Для повторів і переходів записати фактичні значення з Dashboard за часовим вікном і pipeline. Не змішувати native gRPC retries з Polly HTTP OnRetry. Повтори на кожну сторінку, кеш агрегатора обходиться; бізнес-кеш не вимикається автоматично.

| Сценарій | Запити | Повні 200 | Часткові 200 | Помилки | Retry | Середня, мс | p95, мс | Breaker |
|---|---|---|---|---|---|---|---|---|
| once / baseline | — | — | — | — | — | — | — | — |
| once / HTTP | — | — | — | — | — | — | — | — |
| fail / HTTP | — | — | — | — | — | — | — | — |
| recovery / HTTP | — | — | — | — | — | — | — | — |
| delay / HTTP | — | — | — | — | — | — | — | — |

Додатково: Dashboard Stop reviews-api 5–10 с, викликати `GET /api/aggregator/orders/{id}/full?bypassCache=true`; Start у finally вручну. Для відкриття gRPC breaker тримати сервіс вимкненим і зробити ≥5 логічних невдалих викликів Reviews в 30 с, потім Start, почекати 15 с і викликати знову. Не зупиняти чужі контейнери, не видаляти volumes. Для Redis/SQL/Mongo використовувати Dashboard Stop/Start і перевіряти endpoints безпосередньо, див. screenshots/README.md.
