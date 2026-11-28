# Реалізація Lab10

Збережено структуру Lab01–09, версії .NET SDK 9.0.308, Aspire 9.5.2, net8.0 бізнес-сервісів. Додано ізольований профіль `Lab10:Kubernetes` у `Platform.AppHost/Lab10KubernetesProfile.cs`, окремі ручні маніфести й скрипти. Попередній AppHost і три режими автентифікації збережені. У Kubernetes обрано ASP.NET Identity + JWT; інші IdP одночасно не запускаються.

Контейнерні зміни: HTTP/1.1 8080 і h2c 8081 у трьох API через ListenAnyIP тільки в контейнерному режимі; локальні порти 5082–5084/5182–5184 не змінені. Міграції Catalog виконує окремий Job. Ініціалізатор включає SQL-файли в publish, очікує доступність SQL/Mongo, створює обмежених користувачів, засіває дані попереднім кодом. Auth працює однією реплікою з окремим DB user, ключі Data Protection на PVC. Усі endpoint health явно AllowAnonymous, Gateway перевіряє downstream паралельно та Auth в режимі Identity. Redis є необов'язковим кешем; Degraded не є 503. JWT issuer/audience та ключ надходять через конфігурацію/Secret, перевірки не вимкнені.

Dockerfile генеровані з фактичного графа ProjectReference: окремий restore, build, publish, runtime, непривілейований app. SQL, Mongo, Redis, RabbitMQ мають PVC; вручну створено 2 репліки Gateway/Catalog. Немає додаткових бізнес-сервісів, Helm чи Argo CD.
