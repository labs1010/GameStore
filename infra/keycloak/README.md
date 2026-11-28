# Keycloak IaC

Запустіть AppHost у Keycloak mode, далі `scripts/Initialize-Keycloak.ps1`. Використовуються `pulumi login --local`, `pulumi preview`, `pulumi up`, `pulumi stack output`. Паролі й client secrets з User Secrets, Pulumi secret config; не експортуйте state. Увійдіть в Admin Console http://localhost:8080/admin/ і перевірте DevRealmDrivers. Чотири тестові користувачі мають тимчасові паролі. Після першого входу змініть пароль. UMA RPT — див. docs/lab09/security-architecture.md. Провайдер і фактичний provisioning не перевірені. Не виконуйте destroy без свідомого рішення.
