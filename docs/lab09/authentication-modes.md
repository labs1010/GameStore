# Режими запуску
Передумови: Windows PowerShell, SDK 9.0.308 (також runtime .NET 8), Docker Desktop, Pulumi CLI для Keycloak. У корені GameStore:
```powershell
.\scripts\Start-Lab09.ps1 -Mode Identity
# або після зупинки попереднього режиму
.\scripts\Start-Lab09.ps1 -Mode IdentityServer
# або
.\scripts\Start-Lab09.ps1 -Mode Keycloak
```
У другому терміналі Keycloak: `.\scripts\Initialize-Keycloak.ps1`. CLI використовує локальний backend і зашифровані config secrets. Не видаляйте volumes. Auth має ручну initial migration і snapshot; для IdentityServer скрипт генерує три набори migrations локально через dotnet-ef. Перевірте та закомітьте згенеровані файли. Вбудована БД Keycloak лише для навчання.

Gateway HTTP 5000, HTTPS 5001; Orders 5082/5182, Catalog 5083/5183, Reviews 5084/5184, Aggregator 5085, Payments 5086, Auth HTTPS 5090, Duende HTTPS 5091, Keycloak HTTP 8080. Якщо HTTPS endpoint Aspire відрізняється, перевірте Dashboard та launch settings. Не вимикайте перевірку TLS. `dotnet dev-certs https --trust` потрібен для локального HTTPS.

Секрети створюються локально у User Secrets AppHost, не в Git. Щоб побачити лише потрібний пароль у приватному терміналі, використайте `. .\scripts\Lab09.Common.ps1; (Get-Lab09Secrets)['Parameters:keycloak-user']` (або lab09-admin, lab09-user, oauth-postman). Не копіюйте їх у звіт. Після першого входу Keycloak змініть тимчасовий пароль. Не запускайте три провайдери одночасно.

Старі лабораторні: `Start-Lab09.ps1 -Mode Development` або старі скрипти Start-Lab05–08. Режим дозволений лише Development; за замовчуванням Keycloak. Прямі localhost endpoints доступні для діагностики, але захищені JWT. Production не підтримується цим навчальним профілем.
