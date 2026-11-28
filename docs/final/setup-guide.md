# Запуск на Windows (16 ГБ RAM)

Для **публікації без збірки** використовуйте [github-quickstart.md](github-quickstart.md). Ця інструкція — лише для запуску та live перевірок.

## 1. Підготовка
Розпакувати у короткий шлях, наприклад `D:\GameStore`. Потрібні Git, PowerShell 7, Python 3 з PyYAML (`python -m pip install PyYAML`), .NET SDK 9.0.308 або сумісний patch 9.0.3xx за global.json, .NET 8 runtime/ASP.NET runtime. Docker Desktop — тільки для інтеграції; Pulumi лише для Keycloak; kubectl та Aspirate лише для ЛР 10. Не встановлювати/запускати все одночасно. Перевірити вільне місце на диску Docker/WSL; 10 ГіБ — лише попередження, не гарантія достатнього місця. Не видаляти БД або volumes.

```powershell
pwsh
.\scripts\Check-Environment.ps1
.\scripts\Verify-AllLabs.ps1
```

Почати без Docker. Окремо: `python scripts/Run-StaticChecks.py` або ` .\scripts\Verify-AllLabs.ps1 -StaticOnly`. Збірка обмежена двома MSBuild workers, тести одним. Звичайні тести можуть пропустити live інтеграцію (потрібні явні тестові URI). Для live використовувати ізольовані test DB/vhost та існуючі Test-Lab03Sql/Test-Lab04Mongo; `Test-All.ps1 -Live` тільки після їх налаштування. Не підставляти production DB.

## 2. Поетапний запуск
Завершити AppHost Ctrl+C перед переходом на інший режим; зупиняти контейнери без видалення томів. Не запускати Compose і Aspire з дубльованими портами. Вбудовані команди нижче запускаються окремо, а Verify — в іншому терміналі. Детальні параметри у README та docs/labXX.

| ЛР | Запуск | Доказ |
|---|---|---|
| 01 | `scripts/Deploy.ps1` | `scripts/Verify.ps1` (legacy/native тільки за інструкцією) |
| 02 | `scripts/Prepare-Lab02.ps1`, запуск AppHost за README ЛР02 | `scripts/Verify-Lab02.ps1` |
| 03 | `scripts/Prepare-Lab03.ps1`, `scripts/Start-Lab03.ps1` | `scripts/Verify-Lab03.ps1` |
| 04 | `scripts/Prepare-Lab04.ps1`, `scripts/Start-Lab04.ps1` | `scripts/Verify-Lab04.ps1` |
| 05 | `scripts/Start-Lab05.ps1` | `scripts/Verify-Lab05.ps1` |
| 06 | `scripts/Start-Lab06.ps1` | `scripts/Verify-Lab06.ps1`, benchmark за docs |
| 07 | `scripts/Start-Lab07.ps1` | `scripts/Verify-Lab07.ps1`, `scripts/Test-Lab07Resilience.ps1` |
| 08 | `scripts/Start-Lab08.ps1` | `scripts/Verify-Lab08.ps1`, `scripts/Test-Lab08Events.ps1` |
| 09 | див. нижче | три режими окремо |
| 10 | див. нижче | manual і Aspirate окремо |

З PowerShell викликати ` .\scripts\<назва>.ps1`. Перед запуском прочитати параметри скрипта та відповідний checklist; окремі старі сценарії потребують тестових записів або вибору режиму.

## 3. Lab09
```powershell
.\scripts\Build-All.ps1 -GenerateIdentityServerMigrations
.\scripts\Start-Lab09.ps1 -Mode Identity
# Інший термінал: .\scripts\Verify-Lab09Identity.ps1
# Зупинити AppHost перед наступним режимом
.\scripts\Start-Lab09.ps1 -Mode IdentityServer
# Інший термінал: .\scripts\Verify-Lab09OAuth.ps1
# Зупинити AppHost, потім:
.\scripts\Start-Lab09.ps1 -Mode Keycloak
# Інший термінал: .\scripts\Initialize-Keycloak.ps1
# .\scripts\Test-Lab09Permissions.ps1
```
Стандартний запуск Lab08/09 використовує Replica Set через Compose; `-Standalone` лише для сумісності. Переконатися, що всі три `Platform.IdentityServer/Migrations/<context>/` мають migration і snapshot, зберегти у Git після build. Секрети не додавати. Реальні access tokens/RPT передавати скриптам локально, не вставляти у звіт. Для ownership підготувати зв'язки через Set-Lab09Ownership.ps1 за docs/lab09. Використовувати лише тестові записи; permission script створює/змінює їх. Для Catalog перевірити `dotnet ef migrations has-pending-model-changes --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api` після tool restore.

## 4. Lab10
Зупинити Aspire/Compose, увімкнути Kubernetes Docker Desktop. Перевірити контекст `docker-desktop`. Послідовно:
```powershell
.\scripts\Check-Environment.ps1 -Profile Aspirate
.\scripts\Generate-Lab10Aspirate.ps1
.\scripts\Deploy-Lab10Aspirate.ps1
```
Перевірити `kubectl get pods,svc,pvc,jobs -A`, порт-forward за deploy/k8s/README.md, JWT і `/api/products`. Зупинити автоматичний профіль за docs/lab10/deployment-guide.md або scripts/Stop-Lab10.ps1 -Automatic. Далі ` .\scripts\Deploy-Lab10Manual.ps1`, ` .\scripts\Verify-Lab10.ps1`. Не видаляти PVC/volumes або namespace, якщо там потрібні дані. Перевірити реальні image builds, logs і стан pods. Генеровані маніфести перевірити на секрети перед Git. Див. [ручне розгортання](../../deploy/k8s/README.md).
