# Захист Lab09
1. Access token надає доступ до API (15 хв); refresh token отримує нову пару (7 днів). Короткий строк обмежує наслідки викрадення access.
2. HttpOnly cookie не читається JavaScript; Secure і SameSite знижують ризики. CSRF потребує додаткового захисту.
3. Rotation: старий refresh відкликається, новий створюється атомарно; повторне використання сигналізує компрометацію.
4. Authentication — хто ти; authorization — що дозволено.
5. Authorization Code: браузер проходить login, клієнт отримує code й обмінює його на token. Для користувачів.
6. Client Credentials: сервіс ідентифікується client id + secret, без користувача.
7. PKCE: challenge і verifier зв'язують code з клієнтом, зменшують ризик перехоплення.
8. Role — група прав, permission — конкретна дія. Role зручно призначати користувачам, permission перевіряти на endpoint.
9. Keycloak централізовано керує ролями, policies і scopes; API перевіряє видані permissions локально.
10. Підписаний JWT дозволяє перевіряти claims без мережевого запиту на кожний виклик. Keycloak RPT містить дозволи конкретного ресурсу.
11. OpenID Connect додає до OAuth 2.0 ідентифікацію користувача, ID token та discovery.
12. Pulumi описує інфраструктуру декларативним кодом: повторюваність, review, версіонування.
13. Gateway перевіряє JWT і передає Authorization; мікросервіси перевіряють незалежно; IdP видає токени й публікує ключі.
14. Manager має orders:update, але не orders:delete; handler знаходить точний scope та resource.
15. Resource Server — захищений API; OAuth client — застосунок, що просить токен і викликає API.

## Сценарій 3–5 хвилин
Мета — захистити платформу трьома способами. Спочатку показую Auth.Api, окрему SQL-базу, реєстрацію, роль User, email verification та login. Демонструю, як JWT містить claims, а refresh token зберігається хешованим. Далі Duende IdentityServer: окреме EF-сховище конфігурації, authorization code + PKCE та Client Credentials для Aggregator. Нарешті Keycloak: Pulumi описує realm, clients, ролі та permissions; після звичайного login отримую RPT через UMA. Показую матрицю: manager має право змінити замовлення, але не видалити; user не має доступу до Payments. Gateway та кожен мікросервіс валідовують JWT, а Aggregator перевіряє ownership до повернення даних. Старі лабораторні доступні лише у явно обраному Development режимі.

Основні файли: Platform.AppHost/AppHost.cs, Auth.Api/Controllers/AuthController.cs, Auth.Api/Services/JwtTokenService.cs, Platform.IdentityServer/Configuration/OAuthConfig.cs, infra/keycloak/Program.cs, Platform.Security/Security.cs, OrdersController.cs, PaymentsController.cs, AggregatorController.cs. Демонструйте лише фактичні результати після локальної перевірки.
