# Захист Lab10

## Контрольні питання (стор. 7)

1. **Яку задачу розв’язує Aspir8?** Перетворює модель AppHost на маніфести Kubernetes, може збирати образи та застосовувати ресурси. Перевага — менше дублювання, недолік — залежність від сумісності генератора і потреба перевіряти результат.
2. **Deployment і Service.** Deployment підтримує задану кількість реплік та керує оновленнями. Service надає стабільну мережеву адресу для групи Pod, не створює Pod.
3. **Як Service знаходить Pod?** Selector збігається з labels Pod. EndpointSlice відображає доступні endpoints. ClusterIP — внутрішній доступ, NodePort — порт вузла, LoadBalancer — зовнішній балансувальник, ExternalName — DNS alias.
4. **Liveness і readiness.** Liveness контролює працездатність процесу; після заданої кількості збоїв kubelet перезапускає контейнер. Readiness визначає, чи можна направляти трафік; збій не перезапускає контейнер. Startup probe відтерміновує інші probes під час старту.
5. **ConfigMap і Secret.** ConfigMap містить відкриті налаштування, Secret — чутливі дані. Base64 не шифрує; потрібні RBAC, захист etcd та обмеження доступу.
6. **Service discovery.** CoreDNS у кластері резолвить `catalog-api` у ClusterIP в тому самому namespace; повне ім’я — `catalog-api.gamestore-lab10.svc.cluster.local`. Заміна Pod не змінює адресу Service.
7. **Чому Gateway не потребує змін маршрутів?** YARP та .NET Service Discovery читають адреси з конфігурації: `services__catalog-api__http__0`. Aspire і Kubernetes постачають різні адреси через той самий механізм. У Lab10 змінено readiness, але не маршрути бізнес-запитів.
8. **IfNotPresent.** Якщо образ з потрібним тегом уже доступний вузлу, kubelet не завантажує його з registry. Docker Desktop повинен використовувати спільне сховище образів; для іншого provisioner потрібне завантаження образу або registry. При повторному використанні тегу перевірте актуальність образу.
9. **Шлях запиту.** Клієнт → localhost:8080 → kubectl port-forward service/gateway → обраний Gateway Pod → YARP → DNS/ClusterIP catalog-api → Ready Catalog Pod → SQL Server. Bearer JWT перевіряється; Service port 80 відображається на 8080.

## Сценарій 3–5 хвилин

1. Показати AppHost та `Lab10KubernetesProfile.cs`; пояснити, що автоматичний і ручний профілі не запускаються одночасно. Показувати згенеровані файли лише після фактичної генерації.
2. Відкрити Dockerfile Catalog/Gateway; пояснити restore, build, publish, runtime і непривілейованого користувача.
3. Показати deployment, service, ConfigMap та імена Secrets без значень. Пояснити дві репліки і DNS.
4. Показати фактичні `kubectl get pods,services`, `get pvc,jobs`, потім Verify: 401 без JWT, 200 з JWT та каталог.
5. Показати відновлення Pod і відмову БД: readiness 503, liveness 200, Running/NotReady, відновлення після повернення SQL. Показати ConfigMap marker після rollout restart.

Якщо запуск не виконано, прямо зазначити, що демонстрація ще не підтверджена; не використовувати вигадані скриншоти.
