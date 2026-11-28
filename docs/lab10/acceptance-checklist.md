# Критерії приймання Lab10

| № | Критерій і шлях | Статус реалізації | Перевірка / обмеження |
|---|---|---|---|
| 1 | `Platform.AppHost/aspirate-output/`, `Lab10KubernetesProfile.cs`, `scripts/Generate-Lab10Aspirate.ps1` | Частково: модель і скрипт створені, реальних маніфестів немає | `aspirate init`, `generate`, `apply`; перевірити сумісність, усі ресурси, PVC, образи, probes, JWT та HTTP 200 |
| 2 | `Services/Catalog/Catalog.Api/Dockerfile`, `Platform.ApiGateway/Dockerfile` | Реалізовано в коді | Статично: повний граф restore, build/publish/runtime, USER app. Docker build не виконано |
| 3 | `deploy/k8s/catalog-api-deployment.yaml`, `gateway-deployment.yaml` | Реалізовано в YAML | Статично: 2 replicas, selectors, startup/liveness/readiness, resources, imagePullPolicy; кластер не перевірено |
| 4 | `deploy/k8s/catalog-api-service.yaml`, `gateway-service.yaml`, `infrastructure/` | Реалізовано в YAML | Статично: ClusterIP, selectors, targetPort, DNS конфігурація. DNS та HTTP у кластері не перевірено |
| 5 | `deploy/k8s/configmap.yaml`, `deploy/k8s/README.md`, `README.md`, `scripts/New-Lab10Secrets.ps1` | Реалізовано конфігурацію і скрипт | Статично: ConfigMap refs, відсутність Secret objects у YAML, Secret refs; реальне створення Secret не виконано |
| 6 | `Platform.ServiceDefaults/Extensions.cs`, `Program.cs` API | Реалізовано в коді | Статично: unconditional health mapping, anonymous, контейнерні порти; фактичні 200/503 та xUnit не перевірено |

Підсумок: 5 критеріїв мають реалізацію в коді/YAML; 1 частковий. Це не оцінка університетської автоперевірки. Для приймання потрібні фактичний `aspirate apply`, ручний деплой, три скриншоти стор. 7 методички, recovery, readiness і перевірка конфігурації.
