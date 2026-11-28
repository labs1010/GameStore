# Послідовність розгортання

## 1. Передумови

```powershell
dotnet --info
dotnet tool restore
dotnet restore Platform.slnx
dotnet build Platform.slnx
dotnet test Platform.slnx
docker version
kubectl version --client
kubectl config use-context docker-desktop
dotnet tool install -g aspirate --version 9.1.0
```

Версія 9.1.0 опублікована в NuGet; сумісність із моделлю Aspire 9.5.2 не підтверджено виконанням. Не оновлюйте всі залежності без необхідності. Джерело: https://www.nuget.org/packages/aspirate/9.1.0 та https://github.com/prom3theu5/aspirational-manifests.

## 2. Автоматичний профіль (потребує реальної перевірки)

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Generate-Lab10Aspirate.ps1
```

Скрипт задає `Lab10__Kubernetes=true`, переходить у AppHost, виконує `aspirate init`, `aspirate generate`. Виберіть усі компоненти, не вимикайте керування секретами. У діалозі задайте різні випадкові паролі SQL, Mongo, користувачів застосунків (16–128 ASCII літер/цифр), JWT (32+ байти), Auth admin (також спецсимвол), mail key. Не комітьте стан Aspirate і `aspirate-secrets.json`. Якщо CLI не підтримує локальний build без push, можна використати `aspirate generate --skip-build` (підтримуваний параметр) та окремо зібрати/перетегувати локальні образи відповідно до фактичних імен у YAML. Не припускайте, що назви збігаються з ручними. Перевірте параметри `aspirate generate --help`.

Після генерації перевірте `aspirate-output`, реальний `kustomization.yaml`, усі проєкти, порти REST/gRPC, PVC, Secret refs, образи, namespace, probes та відсутність зовнішніх IP. Особливо перевірте named endpoint grpc, connection string expressions та database-init: різні версії генератора можуть потребувати адаптації. Автоматичний профіль тримає initializer живим після успіху, бо генератор може створювати Deployment замість Job. Перед прийманням перевірити логи initializer та факт завершення ініціалізації; за потреби змінити згенерований Deployment на Job (задокументувати ручну зміну, не видавати за оригінал). Якщо генератор пропускає ресурси чи не розв'язує expressions, критерій 1 не виконано до виправлення. Не застосовуйте неперевірені маніфести.

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Deploy-Lab10Aspirate.ps1
kubectl -n gamestore-lab10-auto get pods,services
kubectl -n gamestore-lab10-auto get deployments,pvc,jobs
# ServicePort відповідає фактичному порту Service gateway:
powershell -ExecutionPolicy Bypass -File scripts/Verify-Lab10.ps1 -Automatic -ServicePort 80
```

Перед `aspirate apply` оберіть лише контекст `gamestore-lab10-auto`. Скрипт створює його на базі `docker-desktop`, повертає початковий контекст. Зніміть докази роботи. Методичка вимагає `aspirate destroy` перед ручним розгортанням. Увага: він може видалити PVC. Безпечний варіант — `scripts/Stop-Lab10.ps1 -Automatic`, зберігає дані. Для буквального виконання методички після перевірки списку ресурсів, резервного копіювання та згоди на втрату лише тестових даних: `cd Platform.AppHost; aspirate destroy`, обрати тільки `gamestore-lab10-auto`. Не використовуйте default namespace.

## 3. Ручний профіль

Див. `deploy/k8s/README.md`. `Deploy-Lab10Manual.ps1` збирає власні Dockerfile, застосовує маніфести й очікує readiness. Це окремий namespace `gamestore-lab10`. Для перевірки YAML сервером після створення namespace та Secrets: `kubectl -n gamestore-lab10 apply --dry-run=server -f deploy/k8s/configmap.yaml -f deploy/k8s/catalog-api-deployment.yaml -f deploy/k8s/gateway-deployment.yaml`. Інші маніфести аналогічно.

Публікація: відновіть Git bundle (`git clone -b feature/lab10-kubernetes-deployment GameStore-Lab10.bundle GameStore`), перевірте `git log` і `git status`. Після фактичної генерації додайте лише перевірені безпечні YAML у `aspirate-output` (безпечні YAML дозволені правилами Git; секретні файли та локальний стан ігноруються; додавайте лише конкретні перевірені файли, не всю папку). Не додавайте секрети, навіть зашифровані, або параметри з паролями. Створіть коміт і запуште у власний GitHub remote. URL і PR не створені.
