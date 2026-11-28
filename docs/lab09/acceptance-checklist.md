# 13 критеріїв

| № | Критерій | Файли | Стан |
|---|---|---|---|
| 1 | Auth Identity та окрема БД | `Services/Auth/Auth.Api/Program.cs; Platform.AppHost/AppHost.cs` | Код; ручна InitialIdentity migration + snapshot, не застосовано |
| 2 | JWT 15 хв, refresh 7 днів, rotation | `Services/Auth/Auth.Api/Services/JwtTokenService.cs` | Код; SQL конкурентність не перевірено |
| 3 | Register/login/refresh/revoke/logout | `Services/Auth/Auth.Api/Controllers/AuthController.cs` | Код |
| 4 | Email і password flows | `Services/Auth/Auth.Api/Controllers/AuthController.cs; Services/EmailService.cs` | Dev mock; реальні тести відсутні |
| 5 | User/Admin, /users | `Services/Auth/Auth.Api/Controllers/UsersController.cs` | Код |
| 6 | Gateway + JWT | `Platform.ApiGateway/appsettings.json; Platform.Security/Security.cs; Program.cs сервісів` | Код |
| 7 | Duende + EF stores | `Platform.IdentityServer/Program.cs; Data/Seeder.cs; Platform.AppHost/AppHost.cs` | Код; migrations локально |
| 8 | ApiResources, scopes, clients | `Platform.IdentityServer/Configuration/OAuthConfig.cs` | Код |
| 9 | Scope policies | `Platform.Security/Security.cs; Platform.Aggregator/Clients/ServiceTokenProvider.cs` | Код; видача scopes за ролями не перевірена/не обмежена на IdP |
| 10 | Keycloak Aspire | `Platform.AppHost/AppHost.cs` | Код; запуск не перевірено |
| 11 | Pulumi realm, scopes, roles | `infra/keycloak/Program.cs` | Код; preview/up не виконано |
| 12 | Pulumi clients/users | `infra/keycloak/Factories/ClientFactory.cs; Program.cs` | Код; API provider не перевірено |
| 13 | RequirePermission | `Platform.Security/Security.cs; Orders/Catalog/Payments controllers` | Код; 52 HTTP сценарії не виконано |

Жоден критерій не підтверджено університетським автогрейдером. Наявність коду не дорівнює успішній компіляції.
