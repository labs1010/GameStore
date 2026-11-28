# Lab10 — локальний Kubernetes (ручний сценарій)

Передумови: Docker Desktop у режимі Linux containers з Kubernetes, контекст `docker-desktop`, SDK 9.0.308 та runtime .NET 8, PowerShell, вільне місце для образів і PVC. Для локального кластера рекомендується 8–10 ГБ RAM для Docker; фактичне споживання треба виміряти. Не запускайте два профілі одночасно.

З кореня репозиторію:

```powershell
kubectl config use-context docker-desktop
powershell -ExecutionPolicy Bypass -File scripts/Deploy-Lab10Manual.ps1
powershell -ExecutionPolicy Bypass -File scripts/Verify-Lab10.ps1
```

Для повторного запуску після зупинки можна додати `-ReuseImages`, але після зміни коду перебудуйте образи без цього прапорця. Скрипт створює namespace `gamestore-lab10`, Secrets, SQL Server, MongoDB, Redis, RabbitMQ, чекає одноразового Job `database-init`, після чого розгортає 7 API-компонентів. Catalog і Gateway мають по дві репліки, Auth — одну (міграції та локальна пошта), SQL Server — один з окремими БД. Redis без пароля лише в ізольованому навчальному namespace; в production потрібна автентифікація й NetworkPolicy. RabbitMQ та MongoDB мають власні облікові дані. Auth використовує власного SQL-користувача з правами тільки у `GameStoreIdentity` (db_owner для міграцій). Ключі Data Protection зберігаються в окремому PVC. Не використовуйте HTTP-профіль з реальними обліковими даними.

## Secrets

`New-Lab10Secrets.ps1` створює випадкові значення один раз та читає їх із Secret `lab10-credentials` під час наступних запусків. Окремі Secrets містять тільки потрібні сервісам ключі; у Git, YAML та Dockerfile значень немає. Скрипт передає JSON через stdin без збереження файлу. У разі втрати секретів не генеруйте нові для існуючих PVC: відновіть відповідні облікові дані. Base64 — кодування, не шифрування; обмежуйте RBAC та шифруйте etcd у production.

Еквівалентні команди для ручного створення **лише в новому namespace** (не змішуйте їх із автоматичним створенням секретів):

```powershell
# CATALOG_DB і JWT_SECRET задаються безпечним способом поза репозиторієм.
kubectl -n gamestore-lab10 create secret generic catalog-secrets `
  --from-literal="ConnectionStrings__CatalogDb=$env:CATALOG_DB" `
  --from-literal="ConnectionStrings__messaging=$env:RABBIT_URI" `
  --from-literal="Jwt__SecretKey=$env:JWT_SECRET"
kubectl -n gamestore-lab10 create secret generic gateway-secrets `
  --from-literal="Jwt__SecretKey=$env:JWT_SECRET"
```

Ці команди демонстраційні; рекомендований скрипт не передає секрети в аргументах процесу. Значення не виводити. Для перевірки — `kubectl -n gamestore-lab10 get secret` без `-o yaml`.

## Перевірка

```powershell
kubectl -n gamestore-lab10 get pods,services
kubectl -n gamestore-lab10 get deployments,pvc,jobs
kubectl -n gamestore-lab10 logs job/database-init
kubectl -n gamestore-lab10 port-forward service/gateway 8080:80
```

Скрипт Verify сам запускає port-forward, авторизується через `/auth/login` і використовує отриманий JWT для `/api/products`, тому перед ним закрийте ручний port-forward. Без JWT очікується 401, з дійсним JWT адміністратора — 200 і непорожній каталог. Не знімайте login response, токен або пароль. Для контролю відмовостійкості:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Test-Lab10Recovery.ps1
powershell -ExecutionPolicy Bypass -File scripts/Test-Lab10Readiness.ps1
powershell -ExecutionPolicy Bypass -File scripts/Test-Lab10ConfigMap.ps1
powershell -ExecutionPolicy Bypass -File scripts/Stop-Lab10.ps1
```

Зупинка масштабує deployments до нуля, не видаляє PVC, Secrets чи образи. Відновлення — повторний Deploy. Якщо Job завершився помилкою, перегляньте його логи й виправте причину; тільки після цього видаліть конкретний Job `kubectl -n gamestore-lab10 delete job database-init`, запустіть Deploy. Не видаляйте namespace чи PVC. Для ручної діагностики: `kubectl -n gamestore-lab10 describe pod -l app=catalog-api`, `kubectl -n gamestore-lab10 logs deploy/gateway --tail=50`. Перед поширенням логів перевірте, що в них немає секретів.

## Порти та discovery

REST: Service 80 → Pod 8080. gRPC: Service 8081 → Pod 8081 (h2c, HTTP/2). DNS `catalog-api`, `orders-api`, `reviews-api`, `aggregator`, `auth-api`, `payments-api`. `services__...` — стандартний формат .NET, `Lab10__Grpc__...` — явний DNS override для ручного режиму. `http://localhost:8080/api/products` → Gateway → `/api/games` Catalog. Не використовуються IP Pod. Auth Development є тільки навчальним профілем з mock email; JWT перевіряється в усіх API, реєстрація/відновлення через mock mail не є production-функцією.
